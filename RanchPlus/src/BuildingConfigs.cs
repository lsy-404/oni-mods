using TUNING;
using UnityEngine;

namespace RanchPlus
{
    [ModBuilding("Farm", "ranching", "RanchStation")]
    public class CritterSpaceExpanderConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusCritterSpaceExpander";

        public override BuildingDef CreateBuildingDef() => SpaceExpanderConfigs.CreateDef(ID, "critter_sensor_kanim");

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag) => go.AddOrGet<Operational>();

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<CritterSpaceExpander>();
            WorkFx.AddTo(go, ID);
        }
    }

    [ModBuilding("Base", "doors", "BunkerDoor", Tech = "RefinedObjects")]
    public class RoomSpaceExpanderConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusRoomSpaceExpander";

        public override BuildingDef CreateBuildingDef() => SpaceExpanderConfigs.CreateDef(ID, "presence_sensor_kanim");

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag) => go.AddOrGet<Operational>();

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<RoomSpaceExpander>();
            WorkFx.AddTo(go, ID);
        }
    }

    internal static class SpaceExpanderConfigs
    {
        public static BuildingDef CreateDef(string id, string anim)
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(id, 1, 1, anim, 30, 30f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER2, MATERIALS.REFINED_METALS, 1600f, BuildLocationRule.Anywhere, BUILDINGS.DECOR.PENALTY.TIER0, NOISE_POLLUTION.NONE);
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = 0f;
            def.SelfHeatKilowattsWhenActive = 0f;
            def.ExhaustKilowattsWhenActive = 0f;
            def.PowerInputOffset = new CellOffset(0, 0);
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(0, 0));
            def.ViewMode = OverlayModes.Rooms.ID;
            def.Floodable = false;
            def.Overheatable = false;
            def.AudioCategory = "Metal";
            return def;
        }
    }

    public abstract class AutoRanchConfigBase : IBuildingConfig
    {
        protected abstract string Id { get; }
        protected abstract string Anim { get; }
        protected abstract int Width { get; }
        protected abstract int Height { get; }
        protected abstract RanchJob Job { get; }
        protected abstract bool Aquatic { get; }
        protected abstract CellOffset PowerOffset { get; }
        protected abstract CellOffset LogicOffset { get; }

        public override BuildingDef CreateBuildingDef()
        {
            BuildLocationRule rule = Aquatic ? BuildLocationRule.OnBackWall : BuildLocationRule.OnFloor;
            BuildingDef def = BuildingTemplates.CreateBuildingDef(Id, Width, Height, Anim, 30, 30f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER4, MATERIALS.ALL_METALS, 1600f, rule, BUILDINGS.DECOR.NONE, NOISE_POLLUTION.NOISY.TIER0);
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = RanchPlusOptions.Instance.RanchIdleWatts;
            def.SelfHeatKilowattsWhenActive = 0.125f;
            def.ExhaustKilowattsWhenActive = 0f;
            def.PowerInputOffset = PowerOffset;
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(LogicOffset);
            def.LogicOutputPorts = new System.Collections.Generic.List<LogicPorts.Port> { LogicOut.Port(new CellOffset(PowerOffset.x, 1), "RANCHER") };
            def.ViewMode = OverlayModes.Rooms.ID;
            def.Floodable = false;
            def.Overheatable = false;
            def.DefaultAnimState = "off";
            def.AudioCategory = "Metal";
            def.AudioSize = "large";
            if (Job == RanchJob.Milk)
            {
                def.OutputConduitType = ConduitType.Liquid;
                def.UtilityOutputOffset = new CellOffset(1, 1);
            }
            else if (Job == RanchJob.Shear)
            {
                def.OutputConduitType = ConduitType.Solid;
                def.UtilityOutputOffset = new CellOffset(1, 1);
            }
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.RANCHING);
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.CRITTER);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            go.AddOrGet<Operational>();
            go.AddOrGet<LoopingSounds>();
            go.GetComponent<KPrefabID>().AddTag(RoomConstraints.ConstraintTags.RanchStationType);
            if (Job == RanchJob.Milk || Job == RanchJob.Shear)
            {
                Storage storage = go.AddOrGet<Storage>();
                storage.capacityKg = Job == RanchJob.Milk ? RanchPlusOptions.Instance.MilkStorageKg : RanchPlusOptions.Instance.ShearStorageKg;
                storage.showInUI = true;
                storage.SetDefaultStoredItemModifiers(Storage.StandardInsulatedStorage);
            }
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            RoomTracker tracker = go.AddOrGet<RoomTracker>();
            tracker.requiredRoomType = Db.Get().RoomTypes.CreaturePen.Id;
            tracker.requirement = RoomTracker.Requirement.Required;
            if (Aquatic)
                go.AddOrGet<BuildingSubmergable>();
            if (Job == RanchJob.Shear && Aquatic)
                go.AddOrGet<UnderwaterShearingStaion>();
            if (Job == RanchJob.Shear || Job == RanchJob.Milk)
                OptionalConduitOutput.Apply(go);
            if (Job == RanchJob.Shear)
                go.AddOrGet<SolidConduitDispenser>();
            if (Job == RanchJob.Milk)
            {
                ConduitDispenser dispenser = go.AddOrGet<ConduitDispenser>();
                dispenser.conduitType = ConduitType.Liquid;
                dispenser.alwaysDispense = true;
                dispenser.elementFilter = null;
            }
            AutoRanchMachine machine = go.AddOrGet<AutoRanchMachine>();
            machine.job = Job;
            machine.aquatic = Aquatic;
            WorkFx.AddTo(go, Id);
            Prioritizable.AddRef(go);
            ConfigureStation(go.AddOrGetDef<RanchStation.Def>());
        }

        // Normal mode reuses the original station flow so critters walk up and play their own animations.
        private void ConfigureStation(RanchStation.Def def)
        {
            def.IsCritterEligibleToBeRanchedCb = (critter, smi) => smi.GetComponent<AutoRanchMachine>().CanArrive(critter);
            def.OnRanchCompleteCb = (critter, worker) =>
                critter.GetSMI<RanchableMonitor.Instance>()?.TargetRanchStation?.GetComponent<AutoRanchMachine>()?.Complete(critter);
            def.WorkTime = WorkTimeFor(Job);
            def.RancherWipesBrowAnim = false;
            def.GetTargetRanchCell = TargetCell;
            switch (Job)
            {
                case RanchJob.Groom:
                    def.RanchedPreAnim = "grooming_pre";
                    def.RanchedLoopAnim = "grooming_loop";
                    def.RanchedPstAnim = "grooming_pst";
                    break;
                case RanchJob.Shear:
                    def.RanchedPreAnim = "shearing_pre";
                    def.RanchedLoopAnim = "shearing_loop";
                    def.RanchedPstAnim = "shearing_pst";
                    break;
                case RanchJob.Milk:
                    def.RanchedPreAnim = Aquatic ? "milking_pre" : "mooshake_pre";
                    def.RanchedLoopAnim = Aquatic ? "milking_loop" : "mooshake_loop";
                    def.RanchedPstAnim = Aquatic ? "milking_pst" : "mooshake_pst";
                    def.CreatureRanchingStatusItem = Db.Get().CreatureStatusItems.GettingMilked;
                    break;
            }
        }

        private static float WorkTimeFor(RanchJob job)
        {
            var o = RanchPlusOptions.Instance;
            return job == RanchJob.Milk ? o.MilkTime : job == RanchJob.Shear ? o.ShearTime : o.GroomTime;
        }

        protected virtual int TargetCell(RanchStation.Instance smi) =>
            smi.IsNullOrStopped() ? Grid.InvalidCell : Grid.PosToCell(smi.transform.GetPosition());
    }

    [ModBuilding("Farm", "ranching", "RanchStation")]
    public class AutoGroomerConfig : AutoRanchConfigBase
    {
        public const string ID = "RanchPlusAutoGroomer";
        protected override string Id => ID;
        protected override string Anim => "rancherstation_kanim";
        protected override int Width => 2;
        protected override int Height => 3;
        protected override RanchJob Job => RanchJob.Groom;
        protected override bool Aquatic => false;
        protected override CellOffset PowerOffset => new CellOffset(0, 0);
        protected override CellOffset LogicOffset => new CellOffset(1, 0);

        protected override int TargetCell(RanchStation.Instance smi) =>
            smi.IsNullOrStopped() ? Grid.InvalidCell : Grid.CellRight(Grid.PosToCell(smi.transform.GetPosition()));
    }

    [ModBuilding("Farm", "ranchingaquatic", "UnderwaterRanchStation")]
    public class AutoGroomerAquaticConfig : AutoRanchConfigBase
    {
        public const string ID = "RanchPlusAutoGroomerAquatic";
        protected override string Id => ID;
        protected override string Anim => "rancherstation_aquatic_kanim";
        protected override int Width => 2;
        protected override int Height => 3;
        protected override RanchJob Job => RanchJob.Groom;
        protected override bool Aquatic => true;
        protected override CellOffset PowerOffset => new CellOffset(0, 0);
        protected override CellOffset LogicOffset => new CellOffset(1, 0);
    }

    [ModBuilding("Farm", "ranching", "ShearingStation")]
    public class AutoShearerConfig : AutoRanchConfigBase
    {
        public const string ID = "RanchPlusAutoShearer";
        protected override string Id => ID;
        protected override string Anim => "shearing_station_kanim";
        protected override int Width => 3;
        protected override int Height => 3;
        protected override RanchJob Job => RanchJob.Shear;
        protected override bool Aquatic => false;
        protected override CellOffset PowerOffset => new CellOffset(-1, 0);
        protected override CellOffset LogicOffset => new CellOffset(1, 0);
    }

    [ModBuilding("Farm", "ranchingaquatic", "UnderwaterShearingStation")]
    public class AutoShearerAquaticConfig : AutoRanchConfigBase
    {
        // The station animations ship with the Aquatic Planet Pack.
        public override string[] GetRequiredDlcIds() => DlcManager.DLC5;

        public const string ID = "RanchPlusAutoShearerAquatic";
        protected override string Id => ID;
        protected override string Anim => "shearing_station_aquatic_kanim";
        protected override int Width => 3;
        protected override int Height => 3;
        protected override RanchJob Job => RanchJob.Shear;
        protected override bool Aquatic => true;
        protected override CellOffset PowerOffset => new CellOffset(-1, 0);
        protected override CellOffset LogicOffset => new CellOffset(1, 0);
    }

    [ModBuilding("Farm", "ranching", "MilkingStation")]
    public class AutoMilkerConfig : AutoRanchConfigBase
    {
        public const string ID = "RanchPlusAutoMilker";
        protected override string Id => ID;
        protected override string Anim => "milking_station_kanim";
        protected override int Width => 2;
        protected override int Height => 4;
        protected override RanchJob Job => RanchJob.Milk;
        protected override bool Aquatic => false;
        protected override CellOffset PowerOffset => new CellOffset(0, 0);
        protected override CellOffset LogicOffset => new CellOffset(1, 0);
    }

    [ModBuilding("Farm", "ranchingaquatic", "UnderwaterMilkingStation")]
    public class AutoMilkerAquaticConfig : AutoRanchConfigBase
    {
        // The station animations ship with the Aquatic Planet Pack.
        public override string[] GetRequiredDlcIds() => DlcManager.DLC5;

        public const string ID = "RanchPlusAutoMilkerAquatic";
        protected override string Id => ID;
        protected override string Anim => "milking_station_aquatic_kanim";
        protected override int Width => 3;
        protected override int Height => 3;
        protected override RanchJob Job => RanchJob.Milk;
        protected override bool Aquatic => true;
        protected override CellOffset PowerOffset => new CellOffset(-1, 0);
        protected override CellOffset LogicOffset => new CellOffset(1, 0);
    }

    [ModBuilding("Farm", "farming", "FarmStation")]
    public class AutoFertilizerConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusAutoFertilizer";

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(ID, 3, 1, "conveyor_transferarm_kanim", 10, 10f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER3, MATERIALS.REFINED_METALS, 1600f, BuildLocationRule.Anywhere, BUILDINGS.DECOR.PENALTY.TIER2, NOISE_POLLUTION.NOISY.TIER0);
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = RanchPlusOptions.Instance.CraftWatts;
            def.SelfHeatKilowattsWhenActive = 0.5f;
            def.ExhaustKilowattsWhenActive = 0f;
            def.PowerInputOffset = new CellOffset(0, 0);
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(-1, 0));
            def.LogicOutputPorts = new System.Collections.Generic.List<LogicPorts.Port> { LogicOut.Port(new CellOffset(1, 0), "FERTILIZER") };
            def.InputConduitType = ConduitType.Solid;
            def.UtilityInputOffset = new CellOffset(1, 0);
            def.PermittedRotations = PermittedRotations.R360;
            def.Floodable = false;
            def.Overheatable = false;
            def.AudioCategory = "Metal";
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.FARM);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            go.AddOrGet<Operational>();
            Storage storage = go.AddOrGet<Storage>();
            storage.capacityKg = RanchPlusOptions.Instance.FertilizerStorageKg + RanchPlusOptions.Instance.MaxDoses * FarmStationToolsConfig.MASS;
            storage.showInUI = true;
            storage.SetDefaultStoredItemModifiers(Storage.StandardInsulatedStorage);
            ManualDeliveryKG delivery = go.AddOrGet<ManualDeliveryKG>();
            delivery.SetStorage(storage);
            delivery.RequestedItemTag = GameTags.Fertilizer;
            delivery.capacity = RanchPlusOptions.Instance.FertilizerStorageKg;
            delivery.refillMass = RanchPlusOptions.Instance.FertilizerStorageKg * 0.2f;
            delivery.choreTypeIDHash = Db.Get().ChoreTypes.FarmFetch.IdHash;
            SolidConduitConsumer rail = go.AddOrGet<SolidConduitConsumer>();
            rail.storage = storage;
            rail.capacityTag = GameTags.Fertilizer;
            rail.capacityKG = RanchPlusOptions.Instance.FertilizerStorageKg;
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            Prioritizable.AddRef(go);
            go.AddOrGet<FertilizerWorkable>();
            go.AddOrGet<AutoFertilizer>();
            WorkFx.AddTo(go, ID);
        }
    }
}
