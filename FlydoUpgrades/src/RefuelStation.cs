using System.Collections.Generic;
using HarmonyLib;
using TUNING;
using UnityEngine;

namespace FlydoUpgrades
{
    public class RefuelStationConfig : IBuildingConfig
    {
        public const string ID = "FlydoUpgradesRefuelStation";

        private const float ExhaustKg = 100f;

        private static readonly ConduitPortInfo GasOutput = new ConduitPortInfo(ConduitType.Gas, new CellOffset(1, 1));

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(ID, 2, 2, "electrolyzer_kanim", 30, 30f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER2, MATERIALS.REFINED_METALS, 1600f, BuildLocationRule.OnFloor, BUILDINGS.DECOR.PENALTY.TIER1, NOISE_POLLUTION.NONE);
            def.InputConduitType = ConduitType.Liquid;
            def.UtilityInputOffset = new CellOffset(0, 0);
            def.OutputConduitType = ConduitType.Liquid;
            def.UtilityOutputOffset = new CellOffset(1, 0);
            def.ViewMode = OverlayModes.LiquidConduits.ID;
            def.AudioCategory = "Metal";
            def.Floodable = false;
            def.Overheatable = false;
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.ROBOT);
            GeneratedBuildings.RegisterWithOverlay(OverlayScreen.LiquidVentIDs, ID);
            GeneratedBuildings.RegisterWithOverlay(OverlayScreen.GasVentIDs, ID);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            go.AddOrGet<Operational>();
            Prioritizable.AddRef(go);
            float fuelKg = FlydoUpgradesOptions.Instance.RefuelStationKg;

            Storage fuel = go.AddComponent<Storage>();
            fuel.storageID = RefuelStation.FuelId;
            fuel.capacityKg = fuelKg;
            fuel.showInUI = true;
            fuel.showCapacityStatusItem = true;
            fuel.showCapacityAsMainStatus = true;
            fuel.SetDefaultStoredItemModifiers(Storage.StandardSealedStorage);

            Storage exhaust = go.AddComponent<Storage>();
            exhaust.storageID = RefuelStation.ExhaustId;
            exhaust.capacityKg = ExhaustKg;
            exhaust.showInUI = true;
            exhaust.SetDefaultStoredItemModifiers(Storage.StandardSealedStorage);

            ConduitConsumer consumer = go.AddComponent<ConduitConsumer>();
            consumer.conduitType = ConduitType.Liquid;
            consumer.consumptionRate = 10f;
            consumer.capacityKG = fuelKg;
            consumer.alwaysConsume = true;
            consumer.storage = fuel;

            ConduitDispenser water = go.AddComponent<ConduitDispenser>();
            water.conduitType = ConduitType.Liquid;
            water.elementFilter = new[] { SimHashes.Water };
            water.alwaysDispense = true;
            water.storage = exhaust;

            ConduitDispenser gas = go.AddComponent<ConduitDispenser>();
            gas.conduitType = ConduitType.Gas;
            gas.useSecondaryOutput = true;
            gas.elementFilter = new[] { SimHashes.CarbonDioxide };
            gas.alwaysDispense = true;
            gas.storage = exhaust;

            AttachPorts(go);
        }

        private static void AttachPorts(GameObject go) => go.AddComponent<ConduitSecondaryOutput>().portInfo = GasOutput;

        public override void DoPostConfigurePreview(BuildingDef def, GameObject go)
        {
            base.DoPostConfigurePreview(def, go);
            AttachPorts(go);
            StationArt.AddTo(go, ID);
        }

        public override void DoPostConfigureUnderConstruction(GameObject go)
        {
            base.DoPostConfigureUnderConstruction(go);
            AttachPorts(go);
            StationArt.AddTo(go, ID);
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            RailPorts.MakeOptional(go);
            go.AddOrGet<RefuelStation>();
            StationArt.AddTo(go, ID);
            go.GetComponent<KPrefabID>().AddTag(GameTags.OverlayBehindConduits);
        }
    }

    // Takes in fuel and refuels Fuel Flydos, which hand over their exhaust here.
    public sealed class RefuelStation : KMonoBehaviour, ISim1000ms, IChargeStation
    {
        internal static readonly Tag FuelId = new Tag("FlydoUpgradesStationFuel");
        internal static readonly Tag ExhaustId = new Tag("FlydoUpgradesStationExhaust");
        private const float ServiceGlowSeconds = 3f;

        internal static readonly List<RefuelStation> All = new List<RefuelStation>();

        private static readonly CellOffset[] Approach =
        {
            new CellOffset(0, 0), new CellOffset(1, 0), new CellOffset(0, 1), new CellOffset(1, 1),
            new CellOffset(-1, 0), new CellOffset(2, 0), new CellOffset(-1, 1), new CellOffset(2, 1),
            new CellOffset(0, 2), new CellOffset(1, 2), new CellOffset(0, -1), new CellOffset(1, -1),
        };

        [MyCmpReq]
        private Operational operational;

        private Storage fuel;
        private Storage exhaust;
        private ConduitDispenser water;
        private ConduitDispenser gas;
        private KBatchedAnimController anim;
        private MeterController meter;
        private bool? lit;
        private float servicingUntil;

        internal IReadOnlyList<CellOffset> ApproachOffsets => Approach;

        internal int Cell => Grid.PosToCell(this);

        internal bool InUse => isSpawned && operational.IsOperational;

        internal bool HasFuel
        {
            get
            {
                foreach (GameObject item in fuel.items)
                    if (item != null && item.TryGetComponent(out PrimaryElement pe) && pe.Mass > 0f && FuelTable.Accepts(pe.ElementID))
                        return true;
                return false;
            }
        }

        int IChargeStation.World => gameObject.GetMyWorldId();

        int IChargeStation.Cell => Cell;

        bool IChargeStation.CanServe => InUse && HasFuel;

        bool IChargeStation.Covers(int cell) => FlydoRescueMonitor.Covers(Cell, Approach, cell);

        protected override void OnSpawn()
        {
            base.OnSpawn();
            foreach (Storage storage in GetComponents<Storage>())
            {
                if (storage.storageID == FuelId)
                    fuel = storage;
                else if (storage.storageID == ExhaustId)
                    exhaust = storage;
            }
            GetComponent<ConduitConsumer>().storage = fuel;
            foreach (ConduitDispenser dispenser in GetComponents<ConduitDispenser>())
            {
                dispenser.storage = exhaust;
                if (dispenser.conduitType == ConduitType.Liquid)
                    water = dispenser;
                else
                    gas = dispenser;
            }
            anim = GetComponent<KBatchedAnimController>();
            meter = new MeterController(anim, "U2H_meter_target", "meter", Meter.Offset.Behind, Grid.SceneLayer.NoLayer, new Vector3(-0.4f, 0.5f, -0.1f), "U2H_meter_target", "U2H_meter_tank", "U2H_meter_waterbody", "U2H_meter_level");
            StationArt.ApplyTo(meter.meterController, RefuelStationConfig.ID);
            Subscribe((int)GameHashes.OnStorageChange, data => UpdateVisuals());
            Subscribe((int)GameHashes.OperationalChanged, data => UpdateVisuals());
            UpdateVisuals();
            All.Add(this);
        }

        // The "on" loop plays while the station is operational and has fuel, exhaust or a Flydo to service.
        private void UpdateVisuals()
        {
            bool shouldLight = InUse && (Time.time < servicingUntil || fuel.MassStored() > 0f || exhaust.MassStored() > 0f);
            if (lit != shouldLight)
            {
                lit = shouldLight;
                anim.Play(shouldLight ? "on" : "off", shouldLight ? KAnim.PlayMode.Loop : KAnim.PlayMode.Once);
            }
            meter.SetPositionPercent(Mathf.Clamp01(fuel.MassStored() / fuel.capacityKg));
        }

        protected override void OnCleanUp()
        {
            All.Remove(this);
            base.OnCleanUp();
        }

        // A Flydo that ran dry cannot fly in; a Duplicant can move it onto the station with the Move To tool.
        public void Sim1000ms(float dt)
        {
            UpdateVisuals();
            if (!InUse)
                return;
            int world = gameObject.GetMyWorldId();
            foreach (FlydoFuelMonitor.Instance flydo in new List<FlydoFuelMonitor.Instance>(FlydoFuelMonitor.All))
            {
                GameObject go = flydo.master.gameObject;
                if (flydo.HasFuel || go.GetMyWorldId() != world || !go.HasTag(GameTags.Robots.Behaviours.NoElectroBank))
                    continue;
                int cell = Grid.PosToCell(go);
                foreach (CellOffset offset in Approach)
                {
                    if (Grid.OffsetCell(Cell, offset) == cell)
                    {
                        Service(flydo);
                        break;
                    }
                }
            }
        }

        // Hands over the exhaust, then tops the tank up with the most efficient fuel in stock.
        internal void Service(FlydoFuelMonitor.Instance flydo)
        {
            servicingUntil = Time.time + ServiceGlowSeconds;
            foreach (GameObject item in new List<GameObject>(flydo.Exhaust.items))
            {
                if (item == null || !item.TryGetComponent(out PrimaryElement pe))
                    continue;
                SimHashes element = pe.ElementID;
                float mass = pe.Mass;
                float temperature = pe.Temperature;
                bool connected = (pe.Element.IsGas ? gas : water).IsConnected;
                flydo.Exhaust.ConsumeIgnoringDisease(item);
                if (connected && exhaust.RemainingCapacity() >= mass)
                    exhaust.AddElement(element, mass, temperature, byte.MaxValue, 0, keep_zero_mass: false, do_disease_transfer: false);
                else
                    ExhaustEmitter.Emit(element, mass, temperature, Cell);
            }

            float space = flydo.Fuel.capacityKg - flydo.Fuel.MassStored();
            while (space > 0.001f)
            {
                PrimaryElement best = null;
                foreach (GameObject item in fuel.items)
                {
                    if (item != null && item.TryGetComponent(out PrimaryElement pe) && pe.Mass > 0f && FuelTable.Accepts(pe.ElementID)
                        && (best == null || FuelTable.Efficiency(pe.ElementID) > FuelTable.Efficiency(best.ElementID)))
                        best = pe;
                }
                if (best == null)
                    break;
                SimHashes element = best.ElementID;
                fuel.ConsumeAndGetDisease(best.Element.tag, Mathf.Min(space, best.Mass), out float consumed, out Klei.SimUtil.DiseaseInfo disease, out float temperature);
                if (consumed <= 0f)
                    break;
                flydo.Fuel.AddLiquid(element, consumed, temperature, disease.idx, disease.count);
                space -= consumed;
            }
        }
    }

    [HarmonyPatch(typeof(ConduitConsumer), "Consume")]
    internal static class ConduitConsumer_Consume
    {
        private static readonly AccessTools.FieldRef<ConduitConsumer, int> UtilityCell =
            AccessTools.FieldRefAccess<ConduitConsumer, int>("utilityCell");

        // The station's pipe only takes accepted fuels; anything else stays in the pipe.
        private static bool Prefix(ConduitConsumer __instance, ConduitFlow conduit_mgr)
        {
            if (__instance.GetComponent<RefuelStation>() == null)
                return true;
            ConduitFlow.ConduitContents contents = conduit_mgr.GetContents(UtilityCell(__instance));
            return contents.mass <= 0f || FuelTable.Accepts(contents.element);
        }
    }

    [HarmonyPatch(typeof(ConduitDispenser), "ConduitUpdate")]
    internal static class ConduitDispenser_ConduitUpdate
    {
        // Skipping the update avoids the vanilla "output_conduit" flag that disables the building.
        private static bool Prefix(ConduitDispenser __instance) =>
            __instance.IsConnected || __instance.GetComponent<RefuelStation>() == null;
    }

    // Sends a Fuel Flydo to a station when fuel runs low or its exhaust tank is nearly full.
    public sealed class FlydoRefuelMonitor : GameStateMachine<FlydoRefuelMonitor, FlydoRefuelMonitor.Instance, IStateMachineTarget, FlydoRefuelMonitor.Def>
    {
        internal const float ExhaustTrigger = 0.8f;

        internal static readonly Tag Behaviour = new Tag("FlydoUpgradesSeekRefuel");

        public class Def : BaseDef
        {
        }

        public new class Instance : GameInstance
        {
            private readonly Navigator navigator;
            private readonly KPrefabID prefabId;

            internal RefuelStation Station;

            public Instance(IStateMachineTarget master, Def def)
                : base(master, def)
            {
                navigator = GetComponent<Navigator>();
                prefabId = GetComponent<KPrefabID>();
            }

            internal FlydoFuelMonitor.Instance Fuel => gameObject.GetSMI<FlydoFuelMonitor.Instance>();

            private bool Flying => !prefabId.HasTag(GameTags.Stored) && !prefabId.HasTag(GameTags.Robots.Behaviours.NoElectroBank);

            internal bool NeedsService
            {
                get
                {
                    FlydoFuelMonitor.Instance fuel = Fuel;
                    return Flying && fuel != null && fuel.HasFuel && (fuel.LowFuel || fuel.ExhaustNearlyFull);
                }
            }

            internal bool CargoEmpty
            {
                get
                {
                    // The first Storage of a Flydo is its cargo.
                    Storage cargo = gameObject.GetComponent<Storage>();
                    return cargo == null || cargo.items.Count == 0;
                }
            }

            internal bool StationStillValid => Station != null && Station.InUse && Flying;

            internal bool TryPickStation()
            {
                FlydoFuelMonitor.Instance fuel = Fuel;
                int world = master.gameObject.GetMyWorldId();
                RefuelStation best = null;
                int bestCost = int.MaxValue;
                foreach (RefuelStation station in RefuelStation.All)
                {
                    if (!station.InUse || station.gameObject.GetMyWorldId() != world)
                        continue;
                    if (fuel.LowFuel && !station.HasFuel)
                        continue;
                    int cost = navigator.GetNavigationCost(station.Cell, station.ApproachOffsets);
                    if (cost >= 0 && cost < bestCost)
                    {
                        best = station;
                        bestCost = cost;
                    }
                }
                Station = best;
                return best != null;
            }
        }

        public State idle;
        public State seeking;
        public State cooldown;

        public override void InitializeStates(out BaseState default_state)
        {
            default_state = idle;
            serializable = SerializeType.Never;
            idle.Update("LookForStation", (smi, dt) =>
            {
                if (smi.NeedsService && smi.CargoEmpty && smi.TryPickStation())
                    smi.GoTo(seeking);
            }, UpdateRate.SIM_1000ms);
            seeking
                .ToggleBehaviour(Behaviour, smi => smi.StationStillValid && smi.CargoEmpty, smi => smi.GoTo(cooldown))
                .Transition(idle, smi => !smi.StationStillValid, UpdateRate.SIM_1000ms);
            cooldown.ScheduleGoTo(10f, idle);
        }
    }

    public sealed class FlydoRefuelStates : GameStateMachine<FlydoRefuelStates, FlydoRefuelStates.Instance, IStateMachineTarget, FlydoRefuelStates.Def>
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
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition, FlydoRefuelMonitor.Behaviour);
            }

            internal FlydoRefuelMonitor.Instance Monitor => gameObject.GetSMI<FlydoRefuelMonitor.Instance>();

            internal int StationCell
            {
                get
                {
                    RefuelStation station = Monitor?.Station;
                    return station != null ? station.Cell : Grid.InvalidCell;
                }
            }

            internal IReadOnlyList<CellOffset> Offsets => Monitor.Station.ApproachOffsets;

            internal void Refuel()
            {
                RefuelStation station = Monitor?.Station;
                FlydoFuelMonitor.Instance fuel = gameObject.GetSMI<FlydoFuelMonitor.Instance>();
                if (station != null && fuel != null)
                    station.Service(fuel);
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
                .ToggleStatusItem(ModStrings.Get("STRINGS.FLYDOUPGRADES.REFUEL.HEADING.NAME"), ModStrings.Get("STRINGS.FLYDOUPGRADES.REFUEL.HEADING.TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, default(HashedString), 129022, null, null, Db.Get().StatusItemCategories.Main)
                .MoveTo(smi => smi.StationCell, smi => smi.Offsets, dock, behaviourcomplete);
            dock
                .ToggleStatusItem(ModStrings.Get("STRINGS.FLYDOUPGRADES.REFUEL.SERVICING.NAME"), ModStrings.Get("STRINGS.FLYDOUPGRADES.REFUEL.SERVICING.TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, default(HashedString), 129022, null, null, Db.Get().StatusItemCategories.Main)
                .PlayAnim("battery_change_dead")
                .OnAnimQueueComplete(takeoff);
            takeoff
                .Enter(smi => smi.Refuel())
                .PlayAnim("power_up")
                .OnAnimQueueComplete(behaviourcomplete);
            behaviourcomplete.BehaviourComplete(FlydoRefuelMonitor.Behaviour);
        }
    }
}
