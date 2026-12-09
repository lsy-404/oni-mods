using System;
using System.Collections.Generic;
using HarmonyLib;
using TUNING;
using UnityEngine;

namespace RanchPlus
{
    [ModBuilding("Farm", "ranching", "CreatureFeeder")]
    public class AdvancedCreatureFeederConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusAdvancedCreatureFeeder";

        // Reused for the vanilla diet filter and forbidden prey tags.
        private readonly CreatureFeederConfig vanilla = new CreatureFeederConfig();

        public override BuildingDef CreateBuildingDef() =>
            AdvancedFeederConfigs.CreateDef(ID, 2, "feeder_kanim", BuildLocationRule.OnFloor, new CellOffset(0, 0), new CellOffset(0, 1), new CellOffset(0, 1));

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<Operational>();
            Storage storage = go.AddOrGet<Storage>();
            storage.capacityKg = RanchPlusOptions.Instance.CritterFeederStorageKg;
            AdvancedFeederConfigs.ConfigureStorage(storage, true);
            storage.storageFullMargin = STORAGE.STORAGE_LOCKER_FILLED_MARGIN;
            go.AddOrGet<StorageLocker>().choreTypeID = Db.Get().ChoreTypes.RanchingFetch.Id;
            go.AddOrGet<UserNameable>();
            go.AddOrGet<TreeFilterable>();
            go.AddOrGet<CreatureFeeder>().effectId = "AteFromFeeder";
            AdvancedFeederConfigs.AddRailInput(go, storage);
            AdvancedFeederConfigs.BindPrefabInit(go, vanilla);
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGetDef<StorageController.Def>();
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<AdvancedFeeder>();
            WorkFx.AddTo(go, ID);
        }

        public override void ConfigurePost(BuildingDef def) => vanilla.ConfigurePost(def);
    }

    [ModBuilding("Farm", "ranchingaquatic", "FishFeeder")]
    public class AdvancedFishFeederConfig : IBuildingConfig
    {
        public const string ID = "RanchPlusAdvancedFishFeeder";

        private readonly FishFeederConfig vanilla = new FishFeederConfig();

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = AdvancedFeederConfigs.CreateDef(ID, 3, "fishfeeder_kanim", BuildLocationRule.Anywhere, new CellOffset(0, 1), new CellOffset(0, 2), new CellOffset(0, 2));
            def.Entombable = true;
            def.ForegroundLayer = Grid.SceneLayer.TileMain;
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<Operational>();
            Storage top = go.AddOrGet<Storage>();
            top.capacityKg = RanchPlusOptions.Instance.FishFeederStorageKg;
            AdvancedFeederConfigs.ConfigureStorage(top, true);
            top.dropOffset = Vector2.up * 1f;
            top.storageID = new Tag("FishFeederTop");
            Storage bottom = go.AddComponent<Storage>();
            bottom.capacityKg = 200f;
            AdvancedFeederConfigs.ConfigureStorage(bottom, false);
            bottom.dropOffset = Vector2.up * 3.5f;
            bottom.storageID = new Tag("FishFeederBot");
            go.AddOrGet<StorageLocker>().choreTypeID = Db.Get().ChoreTypes.RanchingFetch.Id;
            go.AddOrGet<UserNameable>();
            go.AddOrGet<TreeFilterable>().filterAllStoragesOnBuilding = true;
            CreatureFeeder feeder = go.AddOrGet<CreatureFeeder>();
            feeder.effectId = "AteFromFeeder";
            feeder.feederOffset = new CellOffset(0, -2);
            AdvancedFeederConfigs.AddRailInput(go, top);
            AdvancedFeederConfigs.BindPrefabInit(go, vanilla);
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGetDef<StorageController.Def>();
            go.AddOrGetDef<FishFeeder.Def>();
            go.AddOrGetDef<MakeBaseSolid.Def>().solidOffsets = new[] { new CellOffset(0, 0) };
            SymbolOverrideControllerUtil.AddToPrefab(go);
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<AdvancedFeeder>();
            WorkFx.AddTo(go, ID);
        }

        public override void ConfigurePost(BuildingDef def) => vanilla.ConfigurePost(def);
    }

    internal static class AdvancedFeederConfigs
    {
        public static BuildingDef CreateDef(string id, int height, string anim, BuildLocationRule rule, CellOffset logicIn, CellOffset logicOut, CellOffset rail)
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(id, 1, height, anim, 100, 120f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER3, MATERIALS.REFINED_METALS, 1600f, rule, noise: NOISE_POLLUTION.NONE, decor: BUILDINGS.DECOR.PENALTY.TIER2);
            def.AudioCategory = "Metal";
            def.Floodable = false;
            def.RequiresPowerInput = true;
            def.AddLogicPowerPort = false;
            def.EnergyConsumptionWhenActive = RanchPlusOptions.Instance.RanchIdleWatts + RanchPlusOptions.Instance.FeederCoolingWatts;
            def.SelfHeatKilowattsWhenActive = 0.125f;
            def.ExhaustKilowattsWhenActive = 0f;
            def.PowerInputOffset = new CellOffset(0, 0);
            def.InputConduitType = ConduitType.Solid;
            def.UtilityInputOffset = rail;
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(logicIn);
            def.LogicOutputPorts = new List<LogicPorts.Port> { LogicOut.Port(logicOut, "FEEDER_LOW") };
            def.ViewMode = OverlayModes.SolidConveyor.ID;
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.RANCHING);
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.CRITTER);
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.FRIDGE);
            return def;
        }

        // Preserve keeps food from rotting, Seal stops off-gassing and sublimation.
        public static void ConfigureStorage(Storage storage, bool main)
        {
            storage.showInUI = true;
            storage.showDescriptor = true;
            storage.allowItemRemoval = false;
            storage.allowSettingOnlyFetchMarkedItems = false;
            var modifiers = new List<Storage.StoredItemModifier> { Storage.StoredItemModifier.Hide, Storage.StoredItemModifier.Seal };
            if (RanchPlusOptions.Instance.FeederPreserve)
                modifiers.Add(Storage.StoredItemModifier.Preserve);
            storage.SetDefaultStoredItemModifiers(modifiers);
            if (main)
            {
                storage.showCapacityStatusItem = true;
                storage.showCapacityAsMainStatus = true;
            }
        }

        public static void AddRailInput(GameObject go, Storage storage)
        {
            SolidConduitConsumer consumer = go.AddOrGet<SolidConduitConsumer>();
            consumer.storage = storage;
            consumer.capacityKG = storage.capacityKg;
        }

        // The vanilla configs register their prefab init handler privately; call it on this prefab as well.
        public static void BindPrefabInit(GameObject go, object vanillaConfig)
        {
            var init = AccessTools.MethodDelegate<Action<GameObject>>(AccessTools.Method(vanillaConfig.GetType(), "OnPrefabInit"), vanillaConfig);
            go.GetComponent<KPrefabID>().prefabInitFn += instance => init(instance);
        }
    }
}
