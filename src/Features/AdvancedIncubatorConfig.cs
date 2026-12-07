using System.Collections.Generic;
using TUNING;
using UnityEngine;

namespace RanchPlus
{
    [ModBuilding("Farm", "ranching", "EggIncubator")]
    public class AdvancedIncubatorConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusAdvancedIncubator";

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(ID, 2, 3, "incubator_kanim", 30, 120f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER3, MATERIALS.REFINED_METALS, 1600f, BuildLocationRule.OnFloor, BUILDINGS.DECOR.BONUS.TIER0, NOISE_POLLUTION.NONE);
            def.AudioCategory = "Metal";
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = RanchPlusOptions.Instance.RanchIdleWatts;
            def.ExhaustKilowattsWhenActive = 0.5f;
            def.SelfHeatKilowattsWhenActive = 4f;
            def.OverheatTemperature = 363.15f;
            def.SceneLayer = Grid.SceneLayer.Building;
            def.ForegroundLayer = Grid.SceneLayer.BuildingFront;
            def.DefaultAnimState = "off";
            def.PowerInputOffset = new CellOffset(0, 0);
            def.InputConduitType = ConduitType.Solid;
            def.UtilityInputOffset = new CellOffset(1, 1);
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(0, 2));
            def.LogicOutputPorts = new List<LogicPorts.Port> { LogicOut.Port(new CellOffset(1, 2), "INCUBATOR") };
            def.RequiredSkillPerkID = Db.Get().SkillPerks.CanWrangleCreatures.Id;
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.CRITTER);
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.RANCHING);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<Operational>();

            // Slot count is enforced by AdvancedIncubator, so mass capacity only needs to be out of the way.
            Storage storage = go.AddOrGet<Storage>();
            storage.capacityKg = 100000f;
            storage.showInUI = false;
            storage.allowItemRemoval = false;
            storage.storageFilters = new List<Tag> { GameTags.Egg };
            storage.SetDefaultStoredItemModifiers(new List<Storage.StoredItemModifier> { Storage.StoredItemModifier.Hide, Storage.StoredItemModifier.Preserve });

            TreeFilterable filter = go.AddOrGet<TreeFilterable>();
            filter.dropIncorrectOnFilterChange = false;
            filter.tintOnNoFiltersSet = false;

            SolidConduitConsumer rail = go.AddOrGet<SolidConduitConsumer>();
            rail.storage = storage;
            rail.capacityTag = GameTags.Egg;
            rail.capacityKG = float.PositiveInfinity;
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<AdvancedIncubator>();
        }
    }
}
