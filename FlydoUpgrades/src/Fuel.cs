using System.Collections.Generic;
using UnityEngine;

namespace FlydoUpgrades
{
    internal static class FuelTable
    {
        // Per kilogram of fuel burned, from the Petroleum Generator (2 kg/s in, 0.5 kg/s Carbon Dioxide and 0.75 kg/s water out).
        public const float CarbonDioxidePerKg = 0.25f;
        public const float WaterPerKg = 0.375f;
        public const float CarbonDioxideTemperature = 383.15f;
        public const float WaterTemperature = 313.15f;

        private static Dictionary<SimHashes, float> efficiencies;

        private static Dictionary<SimHashes, float> Efficiencies
        {
            get
            {
                if (efficiencies != null)
                    return efficiencies;
                FlydoUpgradesOptions o = FlydoUpgradesOptions.Instance;
                return efficiencies = new Dictionary<SimHashes, float>
                {
                    { SimHashes.Petroleum, o.PetroleumEfficiency },
                    { SimHashes.Ethanol, o.EthanolEfficiency },
                    { SimHashes.RefinedLipid, o.BiodieselEfficiency },
                    { SimHashes.Naphtha, o.NaphthaEfficiency },
                    { SimHashes.SugarWater, o.NectarEfficiency },
                    { SimHashes.PhytoOil, o.PhytoOilEfficiency },
                    { SimHashes.CrudeOil, o.CrudeOilEfficiency },
                    { SimHashes.LiquidGunk, o.GunkEfficiency },
                };
            }
        }

        // Elements of a DLC that is not active are never loaded, so they are not accepted either.
        public static bool Accepts(SimHashes element) =>
            Efficiencies.ContainsKey(element) && ElementLoader.FindElementByHash(element) != null;

        public static float Efficiency(SimHashes element) =>
            Efficiencies.TryGetValue(element, out float value) ? Mathf.Max(value, 0.05f) : 1f;
    }

    internal static class ExhaustEmitter
    {
        // Same emission as EnergyGenerator: gas into the cell, liquid as falling water.
        public static void Emit(SimHashes element, float mass, float temperature, int cell)
        {
            if (mass <= 0f || !Grid.IsValidCell(cell))
                return;
            if (ElementLoader.FindElementByHash(element).IsGas)
                SimMessages.ModifyMass(cell, mass, byte.MaxValue, 0, CellEventLogger.Instance.EnergyGeneratorModifyMass, temperature, element);
            else
                FallingWater.instance.AddParticle(cell, ElementLoader.GetElementIndex(element), mass, temperature, byte.MaxValue, 0, skip_sound: true);
        }
    }

    // Burns the fuel of a Fuel Flydo, the way RobotElectroBankMonitor drains a power bank.
    public sealed class FlydoFuelMonitor : GameStateMachine<FlydoFuelMonitor, FlydoFuelMonitor.Instance, IStateMachineTarget, FlydoFuelMonitor.Def>
    {
        private const float EmptyMass = 0.001f;

        private static readonly HashedString FullSymbol = "battery_full";
        private static readonly HashedString LowSymbol = "battery_low";
        private static readonly HashedString DeadSymbol = "battery_dead";
        private static readonly HashedString MeterSymbol = "meter_target";

        internal static readonly List<Instance> All = new List<Instance>();

        public class Def : BaseDef
        {
        }

        public class PoweredState : State
        {
            public State high;
            public State low;
        }

        public new class Instance : GameInstance
        {
            private readonly SymbolOverrideController symbols;
            private readonly KBatchedAnimController anim;
            private HashedString currentSymbol;

            internal readonly Storage Fuel;
            internal readonly Storage Exhaust;

            public Instance(IStateMachineTarget master, Def def)
                : base(master, def)
            {
                foreach (Storage storage in master.gameObject.GetComponents<Storage>())
                {
                    if (storage.storageID == FlydoEntities.FuelStorageId)
                        Fuel = storage;
                    else if (storage.storageID == FlydoEntities.ExhaustStorageId)
                        Exhaust = storage;
                }
                symbols = GetComponent<SymbolOverrideController>();
                anim = GetComponent<KBatchedAnimController>();
            }

            internal float FuelMass => Fuel.MassStored();

            internal bool HasFuel => FuelMass > EmptyMass;

            internal float FuelFraction => FuelMass / Fuel.capacityKg;

            internal bool LowFuel => FuelFraction < FlydoUpgradesOptions.Instance.FuelThresholdPercent / 100f;

            internal bool ExhaustNearlyFull => Exhaust.MassStored() >= Exhaust.capacityKg * FlydoRefuelMonitor.ExhaustTrigger;

            internal void SetMeter(HashedString symbol)
            {
                if (currentSymbol.IsValid)
                    symbols.RemoveSymbolOverride(currentSymbol);
                KAnim.Build.Symbol replacement = anim.AnimFiles[0].GetData().build.GetSymbol(symbol);
                symbols.AddSymbolOverride(MeterSymbol, replacement);
                currentSymbol = symbol;
            }

            internal void Burn(float dt)
            {
                if (HasTag(GameTags.Stored))
                    return;
                float reference = FlydoUpgradesOptions.Instance.FuelBurnKgPerCycle / 600f * dt;
                float burned = 0f;
                foreach (GameObject item in new List<GameObject>(Fuel.items))
                {
                    if (reference <= 0f)
                        break;
                    if (item == null || !item.TryGetComponent(out PrimaryElement fuel))
                        continue;
                    float efficiency = FuelTable.Efficiency(fuel.ElementID);
                    float take = Mathf.Min(reference / efficiency, fuel.Mass);
                    Fuel.ConsumeIgnoringDisease(fuel.Element.tag, take);
                    reference -= take * efficiency;
                    burned += take;
                }
                Store(SimHashes.CarbonDioxide, burned * FuelTable.CarbonDioxidePerKg, FuelTable.CarbonDioxideTemperature);
                Store(SimHashes.Water, burned * FuelTable.WaterPerKg, FuelTable.WaterTemperature);
            }

            // Exhaust that does not fit is vented where the Flydo is flying.
            private void Store(SimHashes element, float mass, float temperature)
            {
                if (mass <= 0f)
                    return;
                float stored = Mathf.Min(mass, Mathf.Max(0f, Exhaust.RemainingCapacity()));
                if (stored > 0f)
                    Exhaust.AddElement(element, stored, temperature, byte.MaxValue, 0, keep_zero_mass: false, do_disease_transfer: false);
                Emit(element, mass - stored, temperature);
            }

            private void Emit(SimHashes element, float mass, float temperature) =>
                ExhaustEmitter.Emit(element, mass, temperature, Grid.PosToCell(smi.master.gameObject));
        }

        public PoweredState powered;
        public State powerdown;
        public State deceased;
        public BoolParameter hasFuel;

        public override void InitializeStates(out BaseState default_state)
        {
            default_state = powered;
            serializable = SerializeType.Never;
            root.Enter(smi =>
            {
                smi.sm.hasFuel.Set(smi.HasFuel, smi);
                All.Add(smi);
            }).Exit(smi => All.Remove(smi))
                .EventHandler(GameHashes.OnStorageChange, smi => smi.sm.hasFuel.Set(smi.HasFuel, smi))
                .TagTransition(GameTags.Dead, deceased).TagTransition(GameTags.Creatures.Die, deceased);
            powered.DefaultState(powered.high).ParamTransition(hasFuel, powerdown, IsFalse).Update((smi, dt) =>
            {
                smi.Burn(dt);
                smi.sm.hasFuel.Set(smi.HasFuel, smi);
            }, UpdateRate.SIM_200ms);
            powered.high.Transition(powered.low, smi => smi.LowFuel).Enter(smi => smi.SetMeter(FullSymbol));
            powered.low
                .ToggleStatusItem(ModStrings.Get("STRINGS.FLYDOUPGRADES.FUEL.LOW.NAME"), ModStrings.Get("STRINGS.FLYDOUPGRADES.FUEL.LOW.TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, default(HashedString), 129022, null, null, null)
                .Transition(powered.high, smi => !smi.LowFuel)
                .Enter(smi => smi.SetMeter(LowSymbol));
            powerdown
                .Enter(smi => smi.SetMeter(DeadSymbol))
                .ToggleBehaviour(GameTags.Robots.Behaviours.NoElectroBank, smi => true, smi => smi.GoTo(powered));
            deceased.DoNothing();
        }
    }
}

namespace FlydoUpgrades
{
    // FuelDeadStates mirrors RobotElectroBankDeadStates: the Flydo drops and waits until fuel arrives again.
    public sealed class FuelDeadStates : GameStateMachine<FuelDeadStates, FuelDeadStates.Instance, IStateMachineTarget, FuelDeadStates.Def>
    {
        public class Def : BaseDef
        {
        }

        public class PowerDown : State
        {
            public State pre;
            public State fall;
            public State landed;
            public State dead;
        }

        public class PowerUp : State
        {
            public State grounded;
            public State takeoff;
        }

        public new class Instance : GameInstance
        {
            public Instance(Chore<Instance> chore, Def def)
                : base((IStateMachineTarget)chore, def)
            {
                chore.choreType.interruptPriority = Db.Get().ChoreTypes.Die.interruptPriority;
                chore.masterPriority.priority_class = PriorityScreen.PriorityClass.compulsory;
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition, GameTags.Robots.Behaviours.NoElectroBank);
            }
        }

        public PowerDown powerdown;
        public PowerUp powerup;
        public State behaviourcomplete;

        public override void InitializeStates(out BaseState default_state)
        {
            default_state = powerdown;
            powerdown.DefaultState(powerdown.pre)
                .ToggleStatusItem(ModStrings.Get("STRINGS.FLYDOUPGRADES.FUEL.EMPTY.NAME"), ModStrings.Get("STRINGS.FLYDOUPGRADES.FUEL.EMPTY.TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, default(HashedString), 129022, null, null, Db.Get().StatusItemCategories.Main)
                .EventTransition(GameHashes.OnStorageChange, powerup.grounded, smi => HasFuel(smi))
                .Exit(smi =>
                {
                    if (GameComps.Fallers.Has(smi.gameObject))
                        GameComps.Fallers.Remove(smi.gameObject);
                });
            powerdown.pre.PlayAnim("power_down_pre").OnAnimQueueComplete(powerdown.fall);
            powerdown.fall.PlayAnim("power_down_loop", KAnim.PlayMode.Loop)
                .Enter(smi =>
                {
                    if (!GameComps.Fallers.Has(smi.gameObject))
                        GameComps.Fallers.Add(smi.gameObject, Vector2.zero);
                })
                .Update((smi, dt) =>
                {
                    if (!GameComps.Gravities.Has(smi.gameObject))
                        smi.GoTo(powerdown.landed);
                })
                .EventTransition(GameHashes.Landed, powerdown.landed);
            powerdown.landed.PlayAnim("power_down_pst")
                .Enter(smi => smi.GetComponent<LoopingSounds>().PauseSound(GlobalAssets.GetSound("Flydo_flying_LP"), paused: true))
                .OnAnimQueueComplete(powerdown.dead);
            powerdown.dead.PlayAnim("dead_battery").EventTransition(GameHashes.OnStorageChange, powerup.grounded, smi => HasFuel(smi));
            powerup.Exit(smi =>
            {
                smi.GetComponent<LoopingSounds>().PauseSound(GlobalAssets.GetSound("Flydo_flying_LP"), paused: false);
                smi.Get<Brain>().Resume("power up");
            });
            powerup.grounded.PlayAnim("battery_change_dead").OnAnimQueueComplete(powerup.takeoff);
            powerup.takeoff.PlayAnim("power_up").OnAnimQueueComplete(behaviourcomplete);
            behaviourcomplete.BehaviourComplete(GameTags.Robots.Behaviours.NoElectroBank);
        }

        private static bool HasFuel(Instance smi)
        {
            foreach (Storage storage in smi.gameObject.GetComponents<Storage>())
                if (storage.storageID == FlydoEntities.FuelStorageId)
                    return storage.MassStored() > 0.001f;
            return false;
        }
    }
}
