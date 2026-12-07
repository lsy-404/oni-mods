using TUNING;
using UnityEngine;

namespace RanchPlus
{
    public class CritterSpaceExpanderConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusCritterSpaceExpander";

        public override BuildingDef CreateBuildingDef() => SpaceExpanderConfigs.CreateDef(ID, "critter_sensor_kanim");

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag) => go.AddOrGet<Operational>();

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<CritterSpaceExpander>();
        }
    }

    public class RoomSpaceExpanderConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusRoomSpaceExpander";

        public override BuildingDef CreateBuildingDef() => SpaceExpanderConfigs.CreateDef(ID, "presence_sensor_kanim");

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag) => go.AddOrGet<Operational>();

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<RoomSpaceExpander>();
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
            def.EnergyConsumptionWhenActive = AutoRanchMachine.IdleWatts;
            def.SelfHeatKilowattsWhenActive = 0.125f;
            def.ExhaustKilowattsWhenActive = 0f;
            def.PowerInputOffset = PowerOffset;
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(LogicOffset);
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
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.RANCHING);
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.CRITTER);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            go.AddOrGet<Operational>();
            go.AddOrGet<LoopingSounds>();
            go.GetComponent<KPrefabID>().AddTag(RoomConstraints.ConstraintTags.RanchStationType);
            if (Job == RanchJob.Milk)
            {
                Storage storage = go.AddOrGet<Storage>();
                storage.capacityKg = 1000f;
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
        }
    }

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
    }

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

    public class AutoShearerAquaticConfig : AutoRanchConfigBase
    {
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

    public class AutoMilkerAquaticConfig : AutoRanchConfigBase
    {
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

    public class AutoFertilizerConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusAutoFertilizer";

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(ID, 3, 1, "conveyor_transferarm_kanim", 10, 10f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER3, MATERIALS.REFINED_METALS, 1600f, BuildLocationRule.Anywhere, BUILDINGS.DECOR.PENALTY.TIER2, NOISE_POLLUTION.NOISY.TIER0);
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = AutoFertilizer.CraftWatts;
            def.SelfHeatKilowattsWhenActive = 0.5f;
            def.ExhaustKilowattsWhenActive = 0f;
            def.PowerInputOffset = new CellOffset(0, 0);
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(0, 0));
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
            storage.capacityKg = AutoFertilizer.StorageCapacityKg;
            storage.showInUI = true;
            storage.SetDefaultStoredItemModifiers(Storage.StandardInsulatedStorage);
            ManualDeliveryKG delivery = go.AddOrGet<ManualDeliveryKG>();
            delivery.SetStorage(storage);
            delivery.RequestedItemTag = GameTags.Fertilizer;
            delivery.capacity = AutoFertilizer.StorageCapacityKg;
            delivery.refillMass = AutoFertilizer.StorageCapacityKg * 0.2f;
            delivery.choreTypeIDHash = Db.Get().ChoreTypes.FarmFetch.IdHash;
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<AutoFertilizer>();
        }
    }
}
