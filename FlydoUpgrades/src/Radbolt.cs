using System;
using System.Collections.Generic;
using KSerialization;
using TUNING;
using UnityEngine;

namespace FlydoUpgrades
{
    public class RadboltStationConfig : IBuildingConfig
    {
        public const string ID = "FlydoUpgradesRadboltStation";

        internal static readonly Color32 Tint = new Color32(200, 120, 255, 255);

        internal static readonly HashedString EmitPort = "FlydoUpgradesRadboltEmit";
        private const string FullPort = "FlydoUpgradesRadboltFull";

        public override string[] GetRequiredDlcIds() => DlcManager.EXPANSION1;

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(ID, 3, 3, "radbolt_battery_kanim", 30, 30f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER3, MATERIALS.REFINED_METALS, 800f, BuildLocationRule.OnFloor, BUILDINGS.DECOR.PENALTY.TIER2, NOISE_POLLUTION.NONE);
            def.AudioCategory = "Metal";
            def.AudioSize = "large";
            def.Floodable = false;
            def.Overheatable = false;
            def.ViewMode = OverlayModes.Radiation.ID;
            def.UseHighEnergyParticleInputPort = true;
            def.HighEnergyParticleInputOffset = new CellOffset(0, 1);
            def.UseHighEnergyParticleOutputPort = true;
            def.HighEnergyParticleOutputOffset = new CellOffset(0, 2);
            def.LogicInputPorts = new List<LogicPorts.Port> { LogicPorts.Port.InputPort(EmitPort, new CellOffset(-1, 1), STRINGS.BUILDINGS.PREFABS.HEPBATTERY.LOGIC_PORT, STRINGS.BUILDINGS.PREFABS.HEPBATTERY.LOGIC_PORT_ACTIVE, STRINGS.BUILDINGS.PREFABS.HEPBATTERY.LOGIC_PORT_INACTIVE) };
            def.LogicOutputPorts = new List<LogicPorts.Port> { LogicPorts.Port.OutputPort(FullPort, new CellOffset(1, 1), STRINGS.BUILDINGS.PREFABS.HEPBATTERY.LOGIC_PORT_STORAGE, STRINGS.BUILDINGS.PREFABS.HEPBATTERY.LOGIC_PORT_STORAGE_ACTIVE, STRINGS.BUILDINGS.PREFABS.HEPBATTERY.LOGIC_PORT_STORAGE_INACTIVE) };
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.ROBOT);
            GeneratedBuildings.RegisterWithOverlay(OverlayScreen.RadiationIDs, ID);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<Operational>();
            go.AddOrGet<LoopingSounds>();
            go.AddOrGet<CopyBuildingSettings>();
            HighEnergyParticleStorage storage = go.AddOrGet<HighEnergyParticleStorage>();
            storage.capacity = FlydoUpgradesOptions.Instance.RadboltStationCapacity;
            storage.autoStore = true;
            storage.PORT_ID = FullPort;
            storage.showCapacityStatusItem = true;
            storage.showCapacityAsMainStatus = true;
        }

        public override void DoPostConfigurePreview(BuildingDef def, GameObject go)
        {
            base.DoPostConfigurePreview(def, go);
            Tints.Set(go, Tint);
        }

        public override void DoPostConfigureUnderConstruction(GameObject go)
        {
            base.DoPostConfigureUnderConstruction(go);
            Tints.Set(go, Tint);
        }

        public override void DoPostConfigureComplete(GameObject go) => go.AddOrGet<RadboltStation>();
    }

    // Chamber-style radbolt storage that also fills docked Radbolt Flydos; only the output port honours the logic input.
    public sealed class RadboltStation : KMonoBehaviour, ISim1000ms, ISingleSliderControl
    {
        private const float DecayPerSecond = 0.05f;

        internal static readonly List<RadboltStation> All = new List<RadboltStation>();

        // The whole 3x3 footprint plus a ring around it, so the Flydo may stop wherever it fits.
        private static readonly CellOffset[] Approach = BuildApproach();

        [MyCmpReq]
        private Operational operational;

        private HighEnergyParticleStorage storage;
        private KBatchedAnimController anim;
        private MeterController meter;
        private bool? lit;
        private Guid decayStatus = Guid.Empty;

        [Serialize]
        private float threshold = 50f;

        internal IReadOnlyList<CellOffset> ApproachOffsets => Approach;

        internal int Cell => Grid.PosToCell(this);

        internal bool InUse => isSpawned && operational.IsOperational;

        internal bool HasRadbolts => storage.Particles >= 1f;

        private static CellOffset[] BuildApproach()
        {
            var offsets = new List<CellOffset>();
            for (int y = -1; y <= 3; y++)
                for (int x = -2; x <= 2; x++)
                    offsets.Add(new CellOffset(x, y));
            return offsets.ToArray();
        }

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            Subscribe((int)GameHashes.CopySettings, OnCopySettings);
        }

        private void OnCopySettings(object data)
        {
            if (data is GameObject source && source.TryGetComponent(out RadboltStation other))
                threshold = other.threshold;
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            storage = GetComponent<HighEnergyParticleStorage>();
            anim = GetComponent<KBatchedAnimController>();
            anim.TintColour = RadboltStationConfig.Tint;
            meter = new MeterController(anim, "meter_target", "meter", Meter.Offset.Infront, Grid.SceneLayer.NoLayer);
            meter.meterController.TintColour = RadboltStationConfig.Tint;
            UpdateVisuals();
            All.Add(this);
        }

        // The Radbolt Chamber's "on" loop plays while the station is operational and holds radbolts.
        private void UpdateVisuals()
        {
            bool shouldLight = InUse && HasRadbolts;
            if (lit != shouldLight)
            {
                lit = shouldLight;
                anim.Play(shouldLight ? "on" : "off", shouldLight ? KAnim.PlayMode.Loop : KAnim.PlayMode.Once);
            }
            meter.SetPositionPercent(storage.Particles / storage.capacity);
        }

        protected override void OnCleanUp()
        {
            All.Remove(this);
            base.OnCleanUp();
        }

        // A Flydo that ran dry cannot fly in; a Duplicant can move it onto the station with the Move To tool.
        public void Sim1000ms(float dt)
        {
            UpdateDecay(dt);
            UpdateVisuals();
            if (!InUse || !HasRadbolts)
                return;
            Emit();
            int world = gameObject.GetMyWorldId();
            foreach (FlydoRadboltMonitor.Instance flydo in new List<FlydoRadboltMonitor.Instance>(FlydoRadboltMonitor.All))
            {
                GameObject go = flydo.master.gameObject;
                if (flydo.HasRadbolts || go.GetMyWorldId() != world || !go.HasTag(GameTags.Robots.Behaviours.NoElectroBank))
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

        // A disabled station loses radbolts like a disabled Radbolt Chamber.
        private void UpdateDecay(float dt)
        {
            bool decaying = !operational.IsOperational && storage.Particles > 0f;
            if (decaying)
                storage.ConsumeAndGet(dt * DecayPerSecond);
            if (decaying != (decayStatus != Guid.Empty))
            {
                KSelectable selectable = GetComponent<KSelectable>();
                decayStatus = decaying ? selectable.AddStatusItem(Db.Get().BuildingStatusItems.LosingRadbolts) : selectable.RemoveStatusItem(decayStatus);
            }
        }

        // Fires one radbolt of the threshold's size whenever the wired logic input is green and storage holds that much.
        private void Emit()
        {
            LogicPorts ports = GetComponent<LogicPorts>();
            if (!InUse || threshold <= 0f || storage.Particles < threshold || !ports.IsPortConnected(RadboltStationConfig.EmitPort) || ports.GetInputValue(RadboltStationConfig.EmitPort) == 0)
                return;
            int cell = GetComponent<Building>().GetHighEnergyParticleOutputCell();
            GameObject bolt = GameUtil.KInstantiate(Assets.GetPrefab("HighEnergyParticle"), Grid.CellToPosCCC(cell, Grid.SceneLayer.FXFront2), Grid.SceneLayer.FXFront2);
            bolt.SetActive(true);
            HighEnergyParticle particle = bolt.GetComponent<HighEnergyParticle>();
            particle.payload = storage.ConsumeAndGet(threshold);
            particle.SetDirection(EightDirection.Up);
        }

        public string SliderTitleKey => "STRINGS.UI.UISIDESCREENS.RADBOLTTHRESHOLDSIDESCREEN.TITLE";

        public string SliderUnits => STRINGS.UI.UNITSUFFIXES.HIGHENERGYPARTICLES.PARTRICLES;

        public int SliderDecimalPlaces(int index) => 0;

        public float GetSliderMin(int index) => 0f;

        public float GetSliderMax(int index) => 100f;

        public float GetSliderValue(int index) => threshold;

        public void SetSliderValue(float value, int index) => threshold = value;

        public string GetSliderTooltipKey(int index) => "STRINGS.UI.UISIDESCREENS.RADBOLTTHRESHOLDSIDESCREEN.TOOLTIP";

        public string GetSliderTooltip(int index) => string.Format(Strings.Get("STRINGS.UI.UISIDESCREENS.RADBOLTTHRESHOLDSIDESCREEN.TOOLTIP"), threshold);

        internal void Service(FlydoRadboltMonitor.Instance flydo)
        {
            float amount = Mathf.Min(flydo.Tank.RemainingCapacity(), storage.Particles);
            if (amount > 0f)
                flydo.Tank.Store(storage.ConsumeAndGet(amount));
        }
    }

    // Burns the radbolts of a Radbolt Flydo the way FlydoFuelMonitor burns fuel.
    public sealed class FlydoRadboltMonitor : GameStateMachine<FlydoRadboltMonitor, FlydoRadboltMonitor.Instance, IStateMachineTarget, FlydoRadboltMonitor.Def>
    {
        private const float EmptyAmount = 0.01f;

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
            private readonly PowerMeter meter;

            internal readonly HighEnergyParticleStorage Tank;

            public Instance(IStateMachineTarget master, Def def)
                : base(master, def)
            {
                Tank = master.gameObject.GetComponent<HighEnergyParticleStorage>();
                meter = new PowerMeter(master.gameObject);
            }

            internal bool HasRadbolts => Tank.Particles > EmptyAmount;

            internal bool Low => Tank.Particles / Tank.capacity < FlydoUpgradesOptions.Instance.RadboltThresholdPercent / 100f;

            internal void SetMeter(HashedString symbol) => meter.Show(symbol);

            internal void Burn(float dt)
            {
                if (HasTag(GameTags.Stored))
                    return;
                Tank.ConsumeAndGet(FlydoUpgradesOptions.Instance.RadboltBurnPerCycle / 600f * dt);
            }
        }

        public PoweredState powered;
        public State powerdown;
        public State deceased;
        public BoolParameter hasRadbolts;

        public override void InitializeStates(out BaseState default_state)
        {
            default_state = powered;
            serializable = SerializeType.Never;
            root.Enter(smi =>
            {
                smi.sm.hasRadbolts.Set(smi.HasRadbolts, smi);
                All.Add(smi);
            }).Exit(smi => All.Remove(smi))
                .EventHandler(GameHashes.OnParticleStorageChanged, smi => smi.sm.hasRadbolts.Set(smi.HasRadbolts, smi))
                .TagTransition(GameTags.Dead, deceased).TagTransition(GameTags.Creatures.Die, deceased);
            powered.DefaultState(powered.high).ParamTransition(hasRadbolts, powerdown, IsFalse).Update((smi, dt) =>
            {
                smi.Burn(dt);
                smi.sm.hasRadbolts.Set(smi.HasRadbolts, smi);
            }, UpdateRate.SIM_1000ms);
            powered.high.Transition(powered.low, smi => smi.Low).Enter(smi => smi.SetMeter(PowerMeter.Full));
            powered.low
                .ToggleStatusItem(ModStrings.Get("STRINGS.FLYDOUPGRADES.RADBOLT.LOW.NAME"), ModStrings.Get("STRINGS.FLYDOUPGRADES.RADBOLT.LOW.TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, default(HashedString), 129022, null, null, null)
                .Transition(powered.high, smi => !smi.Low)
                .Enter(smi => smi.SetMeter(PowerMeter.Low));
            powerdown
                .Enter(smi => smi.SetMeter(PowerMeter.Dead))
                .ToggleBehaviour(GameTags.Robots.Behaviours.NoElectroBank, smi => true, smi => smi.GoTo(powered));
            deceased.DoNothing();
        }
    }

    // Sends a Radbolt Flydo to a charging station once its radbolts run low.
    public sealed class FlydoRadboltSeekMonitor : GameStateMachine<FlydoRadboltSeekMonitor, FlydoRadboltSeekMonitor.Instance, IStateMachineTarget, FlydoRadboltSeekMonitor.Def>
    {
        internal static readonly Tag Behaviour = new Tag("FlydoUpgradesSeekRadbolts");

        public class Def : BaseDef
        {
        }

        public new class Instance : GameInstance
        {
            private readonly Navigator navigator;
            private readonly KPrefabID prefabId;

            internal RadboltStation Station;

            public Instance(IStateMachineTarget master, Def def)
                : base(master, def)
            {
                navigator = GetComponent<Navigator>();
                prefabId = GetComponent<KPrefabID>();
            }

            internal FlydoRadboltMonitor.Instance Radbolts => gameObject.GetSMI<FlydoRadboltMonitor.Instance>();

            private bool Flying => !prefabId.HasTag(GameTags.Stored) && !prefabId.HasTag(GameTags.Robots.Behaviours.NoElectroBank);

            internal bool NeedsRadbolts
            {
                get
                {
                    FlydoRadboltMonitor.Instance radbolts = Radbolts;
                    return Flying && radbolts != null && radbolts.HasRadbolts && radbolts.Low;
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
                int world = master.gameObject.GetMyWorldId();
                RadboltStation best = null;
                int bestCost = int.MaxValue;
                foreach (RadboltStation station in RadboltStation.All)
                {
                    if (!station.InUse || !station.HasRadbolts || station.gameObject.GetMyWorldId() != world)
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
                if (smi.NeedsRadbolts && smi.CargoEmpty && smi.TryPickStation())
                    smi.GoTo(seeking);
            }, UpdateRate.SIM_1000ms);
            seeking
                .ToggleBehaviour(Behaviour, smi => smi.StationStillValid && smi.CargoEmpty, smi => smi.GoTo(cooldown))
                .Transition(idle, smi => !smi.StationStillValid, UpdateRate.SIM_1000ms);
            cooldown.ScheduleGoTo(10f, idle);
        }
    }

    public sealed class FlydoRadboltSeekStates : GameStateMachine<FlydoRadboltSeekStates, FlydoRadboltSeekStates.Instance, IStateMachineTarget, FlydoRadboltSeekStates.Def>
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
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition, FlydoRadboltSeekMonitor.Behaviour);
            }

            internal FlydoRadboltSeekMonitor.Instance Monitor => gameObject.GetSMI<FlydoRadboltSeekMonitor.Instance>();

            internal int StationCell
            {
                get
                {
                    RadboltStation station = Monitor?.Station;
                    return station != null ? station.Cell : Grid.InvalidCell;
                }
            }

            internal IReadOnlyList<CellOffset> Offsets => Monitor.Station.ApproachOffsets;

            internal void Charge()
            {
                RadboltStation station = Monitor?.Station;
                FlydoRadboltMonitor.Instance radbolts = gameObject.GetSMI<FlydoRadboltMonitor.Instance>();
                if (station != null && radbolts != null)
                    station.Service(radbolts);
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
                .ToggleStatusItem(ModStrings.Get("STRINGS.FLYDOUPGRADES.RADBOLT_STATION.HEADING.NAME"), ModStrings.Get("STRINGS.FLYDOUPGRADES.RADBOLT_STATION.HEADING.TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, default(HashedString), 129022, null, null, Db.Get().StatusItemCategories.Main)
                .MoveTo(smi => smi.StationCell, smi => smi.Offsets, dock, behaviourcomplete);
            dock
                .ToggleStatusItem(ModStrings.Get("STRINGS.FLYDOUPGRADES.RADBOLT_STATION.CHARGING.NAME"), ModStrings.Get("STRINGS.FLYDOUPGRADES.RADBOLT_STATION.CHARGING.TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, default(HashedString), 129022, null, null, Db.Get().StatusItemCategories.Main)
                .PlayAnim("battery_change_dead")
                .OnAnimQueueComplete(takeoff);
            takeoff
                .Enter(smi => smi.Charge())
                .PlayAnim("power_up")
                .OnAnimQueueComplete(behaviourcomplete);
            behaviourcomplete.BehaviourComplete(FlydoRadboltSeekMonitor.Behaviour);
        }
    }
}
