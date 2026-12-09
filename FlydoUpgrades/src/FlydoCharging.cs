using System.Collections.Generic;
using UnityEngine;

namespace FlydoUpgrades
{
    // Watches the battery of a Flydo and sends it to a loading station once the charge is low.
    public sealed class FlydoChargeMonitor : GameStateMachine<FlydoChargeMonitor, FlydoChargeMonitor.Instance, IStateMachineTarget, FlydoChargeMonitor.Def>
    {
        internal static readonly Tag Behaviour = new Tag("FlydoUpgradesSeekStation");

        internal static readonly List<Instance> All = new List<Instance>();

        public class Def : BaseDef
        {
        }

        public new class Instance : GameInstance
        {
            private readonly Storage batteries;
            private readonly Storage cargo;
            private readonly Navigator navigator;
            private readonly KPrefabID prefabId;
            private readonly ManualDeliveryKG delivery;
            private bool deliveryPaused;

            internal PowerBankStation Station;
            internal float ReservedCharge;

            public Instance(IStateMachineTarget master, Def def)
                : base(master, def)
            {
                foreach (Storage storage in master.gameObject.GetComponents<Storage>())
                {
                    if (storage.storageID == GameTags.ChargedPortableBattery)
                        batteries = storage;
                    else if (cargo == null)
                        cargo = storage;
                }
                navigator = GetComponent<Navigator>();
                prefabId = GetComponent<KPrefabID>();
                delivery = GetComponent<ManualDeliveryKG>();
            }

            // Duplicants would otherwise deliver a bank at 20% and the station would never be used.
            internal void UpdateDelivery()
            {
                if (delivery == null)
                    return;
                bool pause = Flying && StationAvailable();
                if (pause == deliveryPaused)
                    return;
                deliveryPaused = pause;
                delivery.Pause(pause, "Power bank loading station available");
            }

            private bool StationAvailable()
            {
                int world = master.gameObject.GetMyWorldId();
                foreach (PowerBankStation station in PowerBankStation.All)
                    if (station.HasFreeBank && station.gameObject.GetMyWorldId() == world && navigator.GetNavigationCost(station.Cell, station.ApproachOffsets) >= 0)
                        return true;
                return false;
            }

            internal Storage Batteries => batteries;

            internal float Charge
            {
                get
                {
                    float charge = 0f;
                    foreach (GameObject item in batteries.items)
                        if (item != null && item.TryGetComponent(out Electrobank bank))
                            charge += bank.Charge;
                    return charge;
                }
            }

            private bool Flying => !prefabId.HasTag(GameTags.Stored) && !prefabId.HasTag(GameTags.Robots.Behaviours.NoElectroBank);

            internal bool NeedsCharge()
            {
                float charge = Charge;
                return Flying && charge > 0f && charge < FlydoUpgradesOptions.Instance.StationThresholdPercent / 100f * PowerBankStation.BankJoules;
            }

            internal bool CargoEmpty => cargo == null || cargo.items.Count == 0;

            internal bool StationStillValid => Station != null && Station.InUse && Flying;

            // Reserves a bank at the nearest reachable station on this world.
            internal bool TryReserveStation()
            {
                float wanted = PowerBankStation.WantedCharge(Charge);
                int world = master.gameObject.GetMyWorldId();
                PowerBankStation best = null;
                int bestCost = int.MaxValue;
                foreach (PowerBankStation station in PowerBankStation.All)
                {
                    if (!station.InUse || station.gameObject.GetMyWorldId() != world)
                        continue;
                    int cost = navigator.GetNavigationCost(station.Cell, station.ApproachOffsets);
                    if (cost >= 0 && cost < bestCost && station.TryReserve(wanted))
                    {
                        best?.Release();
                        best = station;
                        bestCost = cost;
                    }
                }
                if (best == null)
                    return false;
                Station = best;
                ReservedCharge = wanted;
                return true;
            }

            internal void ReleaseStation()
            {
                if (Station != null)
                    Station.Release();
                Station = null;
            }
        }

        public State idle;
        public State seeking;
        public State cooldown;

        public override void InitializeStates(out BaseState default_state)
        {
            default_state = idle;
            serializable = SerializeType.Never;
            root.Enter(smi => All.Add(smi)).Exit(smi => All.Remove(smi));
            idle.Update("LookForStation", (smi, dt) =>
            {
                smi.UpdateDelivery();
                if (smi.NeedsCharge() && smi.CargoEmpty && smi.TryReserveStation())
                    smi.GoTo(seeking);
            }, UpdateRate.SIM_1000ms);
            seeking
                .ToggleBehaviour(Behaviour, smi => smi.StationStillValid && smi.CargoEmpty, smi => smi.GoTo(cooldown))
                .Transition(idle, smi => !smi.StationStillValid, UpdateRate.SIM_1000ms)
                .Exit(smi => smi.ReleaseStation());
            cooldown.ScheduleGoTo(10f, idle);
        }
    }

    // The behaviour itself: fly to the station, swap the bank and carry on.
    public sealed class FlydoSeekStationStates : GameStateMachine<FlydoSeekStationStates, FlydoSeekStationStates.Instance, IStateMachineTarget, FlydoSeekStationStates.Def>
    {
        public class Def : BaseDef
        {
        }

        public new class Instance : GameInstance
        {
            public Instance(Chore<Instance> chore, Def def)
                : base((IStateMachineTarget)chore, def)
            {
                chore.choreType.interruptPriority = Db.Get().ChoreTypes.Die.interruptPriority;
                chore.masterPriority.priority_class = PriorityScreen.PriorityClass.compulsory;
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition, FlydoChargeMonitor.Behaviour);
            }

            internal FlydoChargeMonitor.Instance Monitor => gameObject.GetSMI<FlydoChargeMonitor.Instance>();

            internal int StationCell
            {
                get
                {
                    PowerBankStation station = Monitor?.Station;
                    return station != null ? station.Cell : Grid.InvalidCell;
                }
            }

            internal IReadOnlyList<CellOffset> Offsets => Monitor.Station.ApproachOffsets;

            internal void Swap()
            {
                FlydoChargeMonitor.Instance monitor = Monitor;
                if (monitor != null && monitor.Station != null)
                    monitor.Station.Swap(gameObject, monitor.Batteries, monitor.ReservedCharge);
            }
        }

        public State approach;
        public State dock;
        public State takeoff;
        public State behaviourcomplete;

        public override void InitializeStates(out BaseState default_state)
        {
            default_state = approach;
            approach
                .ToggleStatusItem(ModStrings.Get("STRINGS.FLYDOUPGRADES.STATION.HEADING.NAME"), ModStrings.Get("STRINGS.FLYDOUPGRADES.STATION.HEADING.TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, default(HashedString), 129022, null, null, Db.Get().StatusItemCategories.Main)
                .MoveTo(smi => smi.StationCell, smi => smi.Offsets, dock, behaviourcomplete);
            dock
                .ToggleStatusItem(ModStrings.Get("STRINGS.FLYDOUPGRADES.STATION.SWAPPING.NAME"), ModStrings.Get("STRINGS.FLYDOUPGRADES.STATION.SWAPPING.TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, default(HashedString), 129022, null, null, Db.Get().StatusItemCategories.Main)
                .PlayAnim("battery_change_dead")
                .OnAnimQueueComplete(takeoff);
            takeoff
                .Enter(smi => smi.Swap())
                .PlayAnim("power_up")
                .OnAnimQueueComplete(behaviourcomplete);
            behaviourcomplete.BehaviourComplete(FlydoChargeMonitor.Behaviour);
        }
    }
}
