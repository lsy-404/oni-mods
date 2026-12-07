using System;
using System.Collections.Generic;
using Klei.AI;
using KSerialization;
using UnityEngine;

namespace RanchPlus
{
    // Entities currently shielded from lethal temperature damage by an operational sustainer.
    internal static class VitalProtection
    {
        private static readonly Dictionary<GameObject, int> Counts = new Dictionary<GameObject, int>(IdentityComparer<GameObject>.Instance);

        public static bool IsProtected(GameObject go) => go != null && Counts.ContainsKey(go);

        public static void Add(GameObject go)
        {
            Counts.TryGetValue(go, out int n);
            Counts[go] = n + 1;
        }

        public static void Remove(GameObject go)
        {
            if (!Counts.TryGetValue(go, out int n))
                return;
            if (n <= 1)
                Counts.Remove(go);
            else
                Counts[go] = n - 1;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public class LifeSupport : KMonoBehaviour, ISim200ms, ISim1000ms, ICheckboxControl
    {
        private enum Kind
        {
            Duplicant,
            Critter,
            Plant,
        }

        private enum Medium
        {
            None,
            Liquid,
            Gas,
            Self,
        }

        private sealed class Entry
        {
            public GameObject go;
            public Kind kind;
            public PrimaryElement element;
            public Health health;
            public bool adjustable;
            public float comfortLow;
            public float comfortHigh;
            public float delta;
        }

        private const float MinFluidKg = 0.01f;
        private const float FlowTimeout = 2f;
        private const float MaxFluidStep = 20f;
        private const float DuplicantLow = 307.15f;
        private const float DuplicantHigh = 313.15f;
        private const float MaxLivableKelvin = 100000f;

        private static readonly HashedString[] WorkingAnims = { "working_loop", "on" };
        private static readonly HashedString[] IdleAnims = { "on", "idle" };
        private static readonly HashedString[] OffAnims = { "off", "on" };

        private static StatusItem activeStatus;
        private static Effect stabilizedEffect;
        private static StatusItem stabilizedStatus;

        [Serialize] private bool spaceMode;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private KSelectable selectable;
        [MyCmpReq] private KBatchedAnimController anim;

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<GameObject> protectedNow = new List<GameObject>();
        private readonly List<GameObject> stabilizedNow = new List<GameObject>();
        private Storage liquidStorage;
        private Storage gasStorage;
        private float liquidFlowAge = float.MaxValue;
        private float gasFlowAge = float.MaxValue;
        private Medium medium;
        private float watts;
        private int cell;
        private HandleVector<int>.Handle structureTemperature;
        private StatusSlot activeSlot;
        private HashedString currentAnim;
        private int loggedCount = -1;
        private bool loggedOperational = true;

        private static RanchPlusOptions Opt => RanchPlusOptions.Instance;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            cell = Grid.PosToCell(this);
            structureTemperature = GameComps.StructureTemperatures.GetHandle(gameObject);
            foreach (Storage storage in GetComponents<Storage>())
            {
                if (storage.storageID == LifeSupportConfig.LiquidStorageId)
                    liquidStorage = storage;
                else if (storage.storageID == LifeSupportConfig.GasStorageId)
                    gasStorage = storage;
            }
            foreach (ConduitConsumer consumer in GetComponents<ConduitConsumer>())
                consumer.storage = consumer.conduitType == ConduitType.Liquid ? liquidStorage : gasStorage;

            Game.Instance.liquidConduitFlow.AddConduitUpdater(DispenseLiquid, ConduitFlowPriority.Dispense);
            Game.Instance.gasConduitFlow.AddConduitUpdater(DispenseGas, ConduitFlowPriority.Dispense);
            energyConsumer.BaseWattageRating = Opt.RanchIdleWatts;
        }

        protected override void OnCleanUp()
        {
            ReleaseProtection();
            ReleaseStabilized();
            Game.Instance.liquidConduitFlow.RemoveConduitUpdater(DispenseLiquid);
            Game.Instance.gasConduitFlow.RemoveConduitUpdater(DispenseGas);
            base.OnCleanUp();
        }

        public void Sim1000ms(float dt)
        {
            if (!operational.IsOperational)
            {
                if (loggedOperational)
                    Debug.Log($"[RanchPlus] Vital Signs Sustainer at cell {cell} is not operational");
                loggedOperational = false;
                loggedCount = -1;
                ReleaseProtection();
                ReleaseStabilized();
                entries.Clear();
                medium = Medium.None;
                watts = Opt.RanchIdleWatts;
                energyConsumer.BaseWattageRating = watts;
                operational.SetActive(false);
                activeSlot.Set(selectable, null, this);
                Visuals.Apply(anim, MachineState.Off);
                Visuals.Play(anim, ref currentAnim, OffAnims);
                LogicOut.Send(this, false);
                return;
            }

            loggedOperational = true;
            Gather();
            Protect();
            Stabilize();
            if (entries.Count != loggedCount)
            {
                loggedCount = entries.Count;
                int critters = entries.FindAll(e => e.kind == Kind.Critter).Count;
                int stabilized = stabilizedNow.FindAll(go => go != null && go.TryGetComponent(out Effects fx) && fx.HasEffect(stabilizedEffect.Id)).Count;
                Debug.Log($"[RanchPlus] Vital Signs Sustainer at cell {cell}: {entries.Count} in reach ({critters} critters), {stabilized} with Vital Signs Stabilized");
            }

            watts = Opt.RanchIdleWatts + Opt.LifeSupportWattsPerEntity * entries.Count;
            if (spaceMode)
                watts *= Opt.TurboPowerMultiplier;
            energyConsumer.BaseWattageRating = watts;
            operational.SetActive(true);

            bool working = entries.Count > 0;
            activeSlot.Set(selectable, activeStatus, this);
            MachineState state = !working ? MachineState.Idle
                : spaceMode ? MachineState.SpaceMode
                : MachineState.Working;
            Visuals.Apply(anim, state);
            Visuals.Play(anim, ref currentAnim, working ? WorkingAnims : IdleAnims);
            LogicOut.Send(this, working);
        }

        public void Sim200ms(float dt)
        {
            liquidFlowAge += dt;
            gasFlowAge += dt;
            if (!operational.IsOperational || entries.Count == 0)
            {
                medium = Medium.None;
                return;
            }
            ExchangeHeat(dt);
        }

        private void Gather()
        {
            entries.Clear();
            int world = gameObject.GetMyWorldId();
            CavityInfo cavity = spaceMode ? Game.Instance.roomProber.GetCavityForCell(cell) : null;
            Grid.CellToXY(cell, out int ox, out int oy);
            int radius = Mathf.RoundToInt(Opt.LifeSupportRadius);

            foreach (MinionIdentity minion in Components.LiveMinionIdentities.Items)
                if (minion != null && InReach(minion.gameObject, world, cavity, ox, oy, radius))
                    AddDuplicant(minion.gameObject);

            foreach (Brain brain in Components.Brains.Items)
                if (brain != null && brain.HasTag(GameTags.Creature) && InReach(brain.gameObject, world, cavity, ox, oy, radius))
                    AddCritter(brain.gameObject);

            foreach (Uprootable plant in Components.Uprootables.Items)
                if (plant != null && InReach(plant.gameObject, world, cavity, ox, oy, radius))
                    AddPlant(plant.gameObject);
        }

        private bool InReach(GameObject go, int world, CavityInfo cavity, int ox, int oy, int radius)
        {
            if (go.GetMyWorldId() != world || go.HasTag(GameTags.Dead) || go.HasTag(GameTags.Stored))
                return false;
            int target = Grid.PosToCell(go);
            if (!Grid.IsValidCell(target))
                return false;
            if (spaceMode)
                return cavity != null && Game.Instance.roomProber.GetCavityForCell(target) == cavity;
            Grid.CellToXY(target, out int x, out int y);
            // Reach is measured from the edges of the 2x2 footprint, from the nearest building cell.
            int bx = Mathf.Clamp(x, ox, ox + 1);
            int by = Mathf.Clamp(y, oy, oy + 1);
            return Math.Abs(x - bx) <= radius && Math.Abs(y - by) <= radius
                && Grid.IsPhysicallyAccessible(bx, by, x, y, true);
        }

        private void AddDuplicant(GameObject go)
        {
            var monitor = go.GetSMI<TemperatureMonitor.Instance>();
            float low = monitor != null ? monitor.HypothermiaThreshold : DuplicantLow;
            float high = monitor != null ? monitor.HyperthermiaThreshold : DuplicantHigh;
            AddEntry(go, Kind.Duplicant, low, high);
        }

        private void AddCritter(GameObject go)
        {
            var monitor = go.GetSMI<CritterTemperatureMonitor.Instance>();
            if (monitor == null)
                AddEntry(go, Kind.Critter, 0f, MaxLivableKelvin * 2f);
            else
                AddEntry(go, Kind.Critter, monitor.def.temperatureColdUncomfortable, monitor.def.temperatureHotUncomfortable);
        }

        private void AddPlant(GameObject go)
        {
            if (go.HasTag(GameTags.Uprooted) || !go.TryGetComponent(out TemperatureVulnerable vulnerable))
                return;
            AddEntry(go, Kind.Plant, vulnerable.TemperatureWarningLow, vulnerable.TemperatureWarningHigh);
        }

        private void AddEntry(GameObject go, Kind kind, float low, float high)
        {
            if (!go.TryGetComponent(out PrimaryElement element))
                return;
            var entry = new Entry { go = go, kind = kind, element = element };
            if (kind != Kind.Plant)
                go.TryGetComponent(out entry.health);
            if (low > 0f && high < MaxLivableKelvin && high > low)
            {
                // Narrow livable ranges (duplicant body temperature) only give up a quarter per side.
                float margin = Mathf.Min(Opt.LifeSupportComfortMargin, (high - low) * 0.25f);
                entry.adjustable = true;
                entry.comfortLow = low + margin;
                entry.comfortHigh = high - margin;
            }
            entries.Add(entry);
        }

        private void Protect()
        {
            ReleaseProtection();
            foreach (Entry entry in entries)
            {
                VitalProtection.Add(entry.go);
                protectedNow.Add(entry.go);
            }
        }

        private void ReleaseProtection()
        {
            foreach (GameObject go in protectedNow)
                VitalProtection.Remove(go);
            protectedNow.Clear();
        }

        // Fluid is only needed for temperature adjustment, so stabilizing works with empty pipes.
        private void Stabilize()
        {
            ReleaseStabilized();
            foreach (Entry entry in entries)
            {
                if (entry.go.TryGetComponent(out KSelectable target) && !target.HasStatusItem(stabilizedStatus))
                    target.AddStatusItem(stabilizedStatus, this);
                if (entry.health != null && entry.health.State != Health.HealthState.Dead && entry.go.TryGetComponent(out Effects effects) && !effects.HasEffect(stabilizedEffect.Id))
                    effects.Add(stabilizedEffect, false);
                stabilizedNow.Add(entry.go);
            }
        }

        private void ReleaseStabilized()
        {
            foreach (GameObject go in stabilizedNow)
            {
                if (go == null || VitalProtection.IsProtected(go))
                    continue;
                if (go.TryGetComponent(out KSelectable target))
                    target.RemoveStatusItem(stabilizedStatus);
                if (go.TryGetComponent(out Effects effects))
                    effects.Remove(stabilizedEffect);
            }
            stabilizedNow.Clear();
        }

        // Moves heat between the entities and the passing fluid so the total energy is conserved.
        private void ExchangeHeat(float dt)
        {
            float maxStep = Opt.LifeSupportTemperatureRate * dt;
            float entityHeat = 0f;
            foreach (Entry entry in entries)
            {
                entry.delta = 0f;
                if (!entry.adjustable || maxStep <= 0f || entry.element == null)
                    continue;
                float t = entry.element.Temperature;
                if (t < entry.comfortLow)
                    entry.delta = Mathf.Min(maxStep, entry.comfortLow - t);
                else if (t > entry.comfortHigh)
                    entry.delta = -Mathf.Min(maxStep, t - entry.comfortHigh);
                entityHeat += entry.delta * entry.element.Mass * entry.element.Element.specificHeatCapacity;
            }

            if (Mathf.Abs(entityHeat) < 1e-6f)
            {
                medium = Medium.None;
                return;
            }

            Storage source = null;
            if (liquidFlowAge < FlowTimeout && Capacity(liquidStorage, true) > 0f)
            {
                source = liquidStorage;
                medium = Medium.Liquid;
            }
            else if (gasFlowAge < FlowTimeout && Capacity(gasStorage, false) > 0f)
            {
                source = gasStorage;
                medium = Medium.Gas;
            }
            if (source == null)
            {
                // Without flowing fluid the building body absorbs or supplies the heat.
                medium = Medium.Self;
                foreach (Entry entry in entries)
                    if (entry.delta != 0f && entry.element != null)
                        entry.element.Temperature += entry.delta;
                GameComps.StructureTemperatures.ProduceEnergy(structureTemperature, -entityHeat, ModStrings.Get("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_SELF"), dt);
                return;
            }

            bool liquid = medium == Medium.Liquid;
            float capacity = 0f;
            float lowestRoom = float.NegativeInfinity;
            float highestRoom = float.PositiveInfinity;
            foreach (PrimaryElement item in FluidItems(source, liquid))
            {
                capacity += item.Mass * item.Element.specificHeatCapacity;
                lowestRoom = Mathf.Max(lowestRoom, Mathf.Max(1f, item.Element.lowTemp + 1f) - item.Temperature);
                highestRoom = Mathf.Min(highestRoom, item.Element.highTemp - 1f - item.Temperature);
            }

            // The fluid must not drop below 1 K or change phase inside the building.
            float wanted = -entityHeat / capacity;
            float fluidDelta = Mathf.Clamp(wanted, Mathf.Max(-MaxFluidStep, Mathf.Min(lowestRoom, 0f)), Mathf.Min(MaxFluidStep, Mathf.Max(highestRoom, 0f)));
            float scale = fluidDelta / wanted;
            if (scale <= 0f)
                return;

            foreach (Entry entry in entries)
                if (entry.delta != 0f && entry.element != null)
                    entry.element.Temperature += entry.delta * scale;
            foreach (PrimaryElement item in FluidItems(source, liquid))
                item.Temperature += fluidDelta;
        }

        private static float Capacity(Storage storage, bool liquid)
        {
            float mass = 0f;
            foreach (PrimaryElement item in FluidItems(storage, liquid))
                mass += item.Mass;
            return mass >= MinFluidKg ? mass : 0f;
        }

        private static IEnumerable<PrimaryElement> FluidItems(Storage storage, bool liquid)
        {
            if (storage == null)
                yield break;
            foreach (GameObject item in storage.items)
            {
                if (item == null || !item.TryGetComponent(out PrimaryElement element) || element.Mass <= 0f)
                    continue;
                if (liquid ? element.Element.IsLiquid : element.Element.IsGas)
                    yield return element;
            }
        }

        private void DispenseLiquid(float dt)
        {
            if (Dispense(liquidStorage, true, Game.Instance.liquidConduitFlow, GetComponent<Building>().GetUtilityOutputCell()))
                liquidFlowAge = 0f;
        }

        private void DispenseGas(float dt)
        {
            Building building = GetComponent<Building>();
            int target = Grid.OffsetCell(building.NaturalBuildingCell(), GetComponent<ConduitSecondaryOutput>().GetSecondaryConduitOffset(ConduitType.Gas));
            if (Dispense(gasStorage, false, Game.Instance.gasConduitFlow, target))
                gasFlowAge = 0f;
        }

        private static bool Dispense(Storage storage, bool liquid, ConduitFlow flow, int outputCell)
        {
            bool moved = false;
            foreach (PrimaryElement item in FluidItems(storage, liquid))
            {
                item.KeepZeroMassObject = true;
                float amount = flow.AddElement(outputCell, item.ElementID, item.Mass, item.Temperature, item.DiseaseIdx, item.DiseaseCount);
                if (amount <= 0f)
                    break;
                int disease = (int)(amount / item.Mass * item.DiseaseCount);
                item.ModifyDiseaseCount(-disease, "LifeSupport.Dispense");
                item.Mass -= amount;
                storage.Trigger((int)GameHashes.OnStorageChange, item.gameObject);
                moved = true;
            }
            return moved;
        }

        public string CheckboxTitleKey => "STRINGS.RANCHPLUS.SPACEMODE.TITLE";

        public string CheckboxLabel => ModStrings.Get("STRINGS.RANCHPLUS.SPACEMODE.LABEL");

        public string CheckboxTooltip => ModStrings.Get("STRINGS.RANCHPLUS.LIFESUPPORT.SPACEMODE_TOOLTIP");

        public bool GetCheckboxValue() => spaceMode;

        public void SetCheckboxValue(bool value) => spaceMode = value;

        private string MediumLabel
        {
            get
            {
                switch (medium)
                {
                    case Medium.Liquid: return ModStrings.Get("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_LIQUID");
                    case Medium.Gas: return ModStrings.Get("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_GAS");
                    case Medium.Self: return ModStrings.Get("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_SELF");
                    default: return ModStrings.Get("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_NONE");
                }
            }
        }

        public static void CreateStatusItems()
        {
            string name = ModStrings.Get("STRINGS.RANCHPLUS.LIFESUPPORT.STABILIZED");
            stabilizedEffect = new Effect("RanchPlusVitalStabilized", name, ModStrings.Get("STRINGS.RANCHPLUS.LIFESUPPORT.STABILIZED_TOOLTIP"), 0f, true, false, false);
            stabilizedEffect.Add(new AttributeModifier(Db.Get().Amounts.HitPoints.deltaAttribute.Id, Opt.LifeSupportHealPerCycle / 600f, name));
            Db.Get().effects.Add(stabilizedEffect);
            stabilizedStatus = new StatusItem("RanchPlusVitalStabilized", name, ModStrings.Get("STRINGS.RANCHPLUS.LIFESUPPORT.STABILIZED_STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Good, false, OverlayModes.None.ID);
            stabilizedStatus.resolveTooltipCallback = (str, data) => string.Format(str, Opt.LifeSupportHealPerCycle);

            activeStatus = new StatusItem("RanchPlusLifeSupportActive", ModStrings.Get("STRINGS.RANCHPLUS.LIFESUPPORT.STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.LIFESUPPORT.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            activeStatus.resolveStringCallback = (str, data) =>
            {
                var s = (LifeSupport)data;
                return string.Format(str, s.entries.Count, GameUtil.GetFormattedWattage(s.watts), s.MediumLabel);
            };
        }
    }
}
