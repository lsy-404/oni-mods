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

    public class AutoGroomerConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusAutoGroomer";

        public override BuildingDef CreateBuildingDef() => AutoGroomerConfigs.CreateDef(ID, "rancherstation_kanim", BuildLocationRule.OnFloor);

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag) => go.AddOrGet<Operational>();

        public override void DoPostConfigureComplete(GameObject go) => AutoGroomerConfigs.Complete(go, aquatic: false);
    }

    public class AutoGroomerAquaticConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusAutoGroomerAquatic";

        public override BuildingDef CreateBuildingDef() => AutoGroomerConfigs.CreateDef(ID, "rancherstation_aquatic_kanim", BuildLocationRule.OnBackWall);

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag) => go.AddOrGet<Operational>();

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<BuildingSubmergable>();
            AutoGroomerConfigs.Complete(go, aquatic: true);
        }
    }

    internal static class AutoGroomerConfigs
    {
        public static BuildingDef CreateDef(string id, string anim, BuildLocationRule rule)
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(id, 2, 3, anim, 30, 30f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER4, MATERIALS.ALL_METALS, 1600f, rule, BUILDINGS.DECOR.NONE, NOISE_POLLUTION.NOISY.TIER0);
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = AutoGroomer.IdleWatts;
            def.SelfHeatKilowattsWhenActive = 0.125f;
            def.ExhaustKilowattsWhenActive = 0f;
            def.PowerInputOffset = new CellOffset(0, 0);
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(1, 0));
            def.ViewMode = OverlayModes.Rooms.ID;
            def.Floodable = false;
            def.Overheatable = false;
            def.AudioCategory = "Metal";
            def.AudioSize = "large";
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.RANCHING);
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.CRITTER);
            return def;
        }

        public static void Complete(GameObject go, bool aquatic)
        {
            go.AddOrGet<LogicOperationalController>();
            RoomTracker tracker = go.AddOrGet<RoomTracker>();
            tracker.requiredRoomType = Db.Get().RoomTypes.CreaturePen.Id;
            tracker.requirement = RoomTracker.Requirement.Required;
            go.AddOrGet<AutoGroomer>().aquatic = aquatic;
        }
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
