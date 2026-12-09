using TUNING;
using UnityEngine;

namespace RanchPlus
{
    [ModBuilding("Medical", "medical", "MedicalCot")]
    public class LifeSupportConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusLifeSupport";

        internal static readonly Tag LiquidStorageId = new Tag("RanchPlusLifeSupportLiquid");
        internal static readonly Tag GasStorageId = new Tag("RanchPlusLifeSupportGas");

        private const float LiquidRate = 10f;
        private const float GasRate = 1f;

        private static readonly ConduitPortInfo GasInput = new ConduitPortInfo(ConduitType.Gas, new CellOffset(0, 1));
        private static readonly ConduitPortInfo GasOutput = new ConduitPortInfo(ConduitType.Gas, new CellOffset(1, 1));

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(ID, 2, 2, "co2scrubber_kanim", 100, 30f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER3, MATERIALS.REFINED_METALS, 1600f, BuildLocationRule.OnFloor, BUILDINGS.DECOR.PENALTY.TIER0, NOISE_POLLUTION.NONE);
            BuildingTemplates.CreateElectricalBuildingDef(def);
            def.EnergyConsumptionWhenActive = RanchPlusOptions.Instance.RanchIdleWatts;
            def.SelfHeatKilowattsWhenActive = 0f;
            def.ExhaustKilowattsWhenActive = 0f;
            def.InputConduitType = ConduitType.Liquid;
            def.OutputConduitType = ConduitType.Liquid;
            def.UtilityInputOffset = new CellOffset(0, 0);
            def.UtilityOutputOffset = new CellOffset(1, 0);
            def.PowerInputOffset = new CellOffset(0, 1);
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(0, 0));
            def.LogicOutputPorts = new System.Collections.Generic.List<LogicPorts.Port> { LogicOut.Port(new CellOffset(1, 1), "LIFESUPPORT") };
            def.Floodable = false;
            def.Overheatable = false;
            def.AudioCategory = "Metal";
            def.ViewMode = OverlayModes.Power.ID;
            GeneratedBuildings.RegisterWithOverlay(OverlayScreen.LiquidVentIDs, ID);
            GeneratedBuildings.RegisterWithOverlay(OverlayScreen.GasVentIDs, ID);
            return def;
        }

        private static void AttachPorts(GameObject go)
        {
            go.AddComponent<ConduitSecondaryInput>().portInfo = GasInput;
            go.AddComponent<ConduitSecondaryOutput>().portInfo = GasOutput;
        }

        private static Storage AddStorage(GameObject go, Tag id, float capacity)
        {
            Storage storage = go.AddComponent<Storage>();
            storage.storageID = id;
            storage.capacityKg = capacity;
            storage.showInUI = true;
            storage.SetDefaultStoredItemModifiers(Storage.StandardInsulatedStorage);
            return storage;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            go.AddOrGet<Operational>();
            go.AddOrGet<LoopingSounds>();
            AddStorage(go, LiquidStorageId, LiquidRate * 2f);
            AddStorage(go, GasStorageId, GasRate * 2f);

            ConduitConsumer liquid = go.AddComponent<ConduitConsumer>();
            liquid.conduitType = ConduitType.Liquid;
            liquid.consumptionRate = LiquidRate;
            liquid.capacityKG = LiquidRate * 2f;

            ConduitConsumer gas = go.AddComponent<ConduitConsumer>();
            gas.conduitType = ConduitType.Gas;
            gas.useSecondaryInput = true;
            gas.consumptionRate = GasRate;
            gas.capacityKG = GasRate * 2f;

            AttachPorts(go);
        }

        // Wall-blocked square reach like the auto-sweeper, measured from the edges of the 2x2 footprint.
        private static void AddRangeVisualizer(GameObject go)
        {
            int range = Mathf.RoundToInt(RanchPlusOptions.Instance.LifeSupportRadius);
            RangeVisualizer visualizer = go.AddOrGet<RangeVisualizer>();
            visualizer.OriginOffset = new Vector2I(0, 0);
            visualizer.RangeMin = new Vector2I(-range, -range);
            visualizer.RangeMax = new Vector2I(range + 1, range + 1);
            visualizer.BlockingTileVisible = true;
        }

        public override void DoPostConfigurePreview(BuildingDef def, GameObject go)
        {
            base.DoPostConfigurePreview(def, go);
            AttachPorts(go);
            AddRangeVisualizer(go);
        }

        public override void DoPostConfigureUnderConstruction(GameObject go)
        {
            base.DoPostConfigureUnderConstruction(go);
            AttachPorts(go);
            AddRangeVisualizer(go);
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<LifeSupport>();
            WorkFx.AddTo(go, ID);
            OptionalConduitOutput.Apply(go);
            AddRangeVisualizer(go);
            go.GetComponent<KPrefabID>().AddTag(GameTags.OverlayBehindConduits);
        }
    }
}
