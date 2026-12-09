using TUNING;
using UnityEngine;

namespace RanchPlus
{
    [ModBuilding("Farm", "farming", "FarmStation")]
    public class AutoHarvesterConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusAutoHarvester";

        public static readonly CellOffset LogicInputOffset = new CellOffset(-1, 0);
        public static readonly CellOffset LogicOutputOffset = new CellOffset(1, 0);

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(ID, 3, 1, "conveyor_transferarm_kanim", 10, 10f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER3, MATERIALS.REFINED_METALS, 1600f, BuildLocationRule.Anywhere, BUILDINGS.DECOR.PENALTY.TIER2, NOISE_POLLUTION.NOISY.TIER0);
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = RanchPlusOptions.Instance.RanchIdleWatts;
            def.SelfHeatKilowattsWhenActive = 0.5f;
            def.ExhaustKilowattsWhenActive = 0f;
            def.PowerInputOffset = new CellOffset(0, 0);
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(LogicInputOffset);
            def.LogicOutputPorts = new System.Collections.Generic.List<LogicPorts.Port> { LogicOut.Port(LogicOutputOffset, "HARVESTER_FULL") };
            def.OutputConduitType = ConduitType.Solid;
            def.UtilityOutputOffset = new CellOffset(0, 0);
            def.ViewMode = OverlayModes.SolidConveyor.ID;
            def.PermittedRotations = PermittedRotations.R360;
            def.Floodable = false;
            def.Overheatable = false;
            def.AudioCategory = "Metal";
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.FARM);
            GeneratedBuildings.RegisterWithOverlay(OverlayScreen.SolidConveyorIDs, ID);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            go.AddOrGet<Operational>();
            Storage storage = go.AddOrGet<Storage>();
            storage.capacityKg = RanchPlusOptions.Instance.HarvesterStorageKg;
            storage.showInUI = true;
            storage.showDescriptor = true;
            storage.allowItemRemoval = true;
            storage.showCapacityStatusItem = true;
            storage.SetDefaultStoredItemModifiers(Storage.StandardSealedStorage);
        }

        public override void DoPostConfigurePreview(BuildingDef def, GameObject go) => AddRange(go);

        public override void DoPostConfigureUnderConstruction(GameObject go) => AddRange(go);

        public override void DoPostConfigureComplete(GameObject go)
        {
            AddRange(go);
            go.AddOrGet<LogicOperationalController>();
            Prioritizable.AddRef(go);
            OptionalConduitOutput.Apply(go);
            go.AddOrGet<SolidConduitDispenser>();
            go.AddOrGet<AutoHarvester>();
            WorkFx.AddTo(go, ID);
        }

        private static void AddRange(GameObject go)
        {
            int range = Mathf.Min(RanchPlusOptions.Instance.HarvesterRange, 31);
            RangeVisualizer visualizer = go.AddOrGet<RangeVisualizer>();
            visualizer.OriginOffset = new Vector2I(0, 0);
            visualizer.RangeMin = new Vector2I(-range, -range);
            visualizer.RangeMax = new Vector2I(range, range);
            visualizer.TestLineOfSight = false;
            visualizer.BlockingTileVisible = false;
        }
    }
}
