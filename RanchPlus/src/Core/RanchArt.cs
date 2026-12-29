using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RanchPlus
{
    // The buildings keep the vanilla anims they borrow; their own part art is laid over them as a symbol override build.
    public sealed class RanchArt : KMonoBehaviour
    {
        private static readonly Dictionary<string, string> Builds = new Dictionary<string, string>
        {
            { CritterSpaceExpanderConfig.ID, "ranchplus_critter_sensor_kanim" },
            { RoomSpaceExpanderConfig.ID, "ranchplus_presence_sensor_kanim" },
            { AutoGroomerConfig.ID, "ranchplus_rancherstation_kanim" },
            { AutoGroomerAquaticConfig.ID, "ranchplus_rancherstation_aquatic_kanim" },
            { AutoShearerConfig.ID, "ranchplus_shearing_station_kanim" },
            { AutoShearerAquaticConfig.ID, "ranchplus_shearing_station_aquatic_kanim" },
            { AutoMilkerConfig.ID, "ranchplus_milking_station_kanim" },
            { AutoMilkerAquaticConfig.ID, "ranchplus_milking_station_aquatic_kanim" },
            { AutoFertilizerConfig.ID, "ranchplus_conveyor_transferarm_kanim" },
            { AutoHarvesterConfig.ID, "ranchplus_harvester_kanim" },
            { AdvancedCreatureFeederConfig.ID, "ranchplus_feeder_kanim" },
            { AdvancedFishFeederConfig.ID, "ranchplus_fishfeeder_kanim" },
            { AdvancedIncubatorConfig.ID, "ranchplus_incubator_kanim" },
            { LifeSupportConfig.ID, "ranchplus_co2scrubber_kanim" },
        };

        public string build;

        private static KAnimFile File(string prefabId) =>
            prefabId != null && Builds.TryGetValue(prefabId, out string name) ? Assets.GetAnim(name) : null;

        internal static void AddTo(GameObject go, string prefabId)
        {
            if (go == null || !Builds.TryGetValue(prefabId, out string name))
                return;
            if (go.GetComponent<SymbolOverrideController>() == null)
                SymbolOverrideControllerUtil.AddToPrefab(go);
            go.AddOrGet<RanchArt>().build = name;
        }

        // Child controllers (the transfer arm) draw the same symbols and need the same parts.
        internal static void ApplyTo(KBatchedAnimController controller, string prefabId)
        {
            KAnimFile file = File(prefabId);
            if (controller != null && file != null)
                controller.SetupSymbolOverriding().AddBuildOverride(file.GetData(), 0);
        }

        internal static Sprite Icon(string prefabId)
        {
            KAnimFile file = File(prefabId);
            return file == null ? null : Def.GetUISpriteFromMultiObjectAnim(file);
        }

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            // Vanilla controllers do not clear overridden sprites when they inherit a batch slot.
            GetComponent<KBatchedAnimController>().SetBatchGroupOverride(new HashedString(build));
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            KAnimFile file = Assets.GetAnim(build);
            if (file != null && TryGetComponent(out SymbolOverrideController controller))
                controller.AddBuildOverride(file.GetData(), 0);
        }
    }

    [HarmonyPatch(typeof(BuildingConfigManager), nameof(BuildingConfigManager.RegisterBuilding))]
    internal static class BuildingConfigManager_RegisterBuilding
    {
        private static void Postfix(IBuildingConfig config, Dictionary<IBuildingConfig, BuildingDef> ___configTable)
        {
            if (!___configTable.TryGetValue(config, out BuildingDef def))
                return;
            RanchArt.AddTo(def.BuildingComplete, def.PrefabID);
            RanchArt.AddTo(def.BuildingPreview, def.PrefabID);
            RanchArt.AddTo(def.BuildingUnderConstruction, def.PrefabID);
        }
    }

    [HarmonyPatch(typeof(Def), nameof(Def.GetUISprite), typeof(object), typeof(string), typeof(bool))]
    internal static class Def_GetUISprite
    {
        private static void Postfix(object item, ref Tuple<Sprite, Color> __result)
        {
            Sprite own = RanchArt.Icon(item is GameObject go ? go.PrefabID().Name : (item as BuildingDef)?.PrefabID);
            if (own != null && __result != null)
                __result = new Tuple<Sprite, Color>(own, __result.second);
        }
    }

    [HarmonyPatch(typeof(BuildingDef), nameof(BuildingDef.GetUISprite))]
    internal static class BuildingDef_GetUISprite
    {
        private static void Postfix(BuildingDef __instance, ref Sprite __result) => __result = RanchArt.Icon(__instance.PrefabID) ?? __result;
    }

    // A mod that replaces a borrowed anim can add foreground-layer symbols, which would draw its art over the parts.
    [HarmonyPatch(typeof(KAnimLayering), nameof(KAnimLayering.HideSymbols))]
    internal static class KAnimLayering_HideSymbols
    {
        private static readonly AccessTools.FieldRef<KAnimLayering, KAnimControllerBase> Controller =
            AccessTools.FieldRefAccess<KAnimLayering, KAnimControllerBase>("controller");
        private static readonly AccessTools.FieldRef<KAnimLayering, Dictionary<KAnim.SymbolFlags, KAnimControllerBase>> Layers =
            AccessTools.FieldRefAccess<KAnimLayering, Dictionary<KAnim.SymbolFlags, KAnimControllerBase>>("layerControllers");

        private static void Postfix(KAnimLayering __instance)
        {
            Dictionary<KAnim.SymbolFlags, KAnimControllerBase> layers = Layers(__instance);
            KAnimControllerBase controller = Controller(__instance);
            if (layers == null || controller == null || !controller.TryGetComponent(out RanchArt _))
                return;
            foreach (KAnimControllerBase layer in layers.Values)
            {
                if (layer == null || layer.AnimFiles == null)
                    continue;
                foreach (KAnimFile file in layer.AnimFiles)
                {
                    KAnim.Build build = file?.GetData().build;
                    if (build == null)
                        continue;
                    foreach (KAnim.Build.Symbol symbol in build.symbols)
                        layer.SetSymbolVisiblity(symbol.hash, false);
                }
            }
        }
    }
}
