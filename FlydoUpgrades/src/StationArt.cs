using System.Collections.Generic;
using UnityEngine;

namespace FlydoUpgrades
{
    // The stations keep their vanilla anims; their own part art is laid over them as a symbol override build.
    public sealed class StationArt : KMonoBehaviour
    {
        private static readonly Dictionary<string, string> Builds = new Dictionary<string, string>
        {
            { RefuelStationConfig.ID, "flydoupgrades_refuel_kanim" },
            { PowerBankStationConfig.ID, "flydoupgrades_powerbank_kanim" },
            { RadboltStationConfig.ID, "flydoupgrades_radbolt_kanim" },
        };

        public string build;

        // Call from DoPostConfigureComplete, DoPostConfigurePreview and DoPostConfigureUnderConstruction.
        internal static void AddTo(GameObject go, string buildingId)
        {
            if (go.GetComponent<SymbolOverrideController>() == null)
                SymbolOverrideControllerUtil.AddToPrefab(go);
            go.AddOrGet<StationArt>().build = Builds[buildingId];
        }

        // Meters are drawn by a child controller that needs the same parts.
        internal static void ApplyTo(KBatchedAnimController controller, string buildingId)
        {
            KAnimFile file = Assets.GetAnim(Builds[buildingId]);
            if (controller != null && file != null)
                controller.SetupSymbolOverriding().AddBuildOverride(file.GetData(), 0);
        }

        internal static Sprite Icon(string prefabId)
        {
            if (prefabId == null || !Builds.TryGetValue(prefabId, out string name))
                return null;
            KAnimFile file = Assets.GetAnim(name);
            return file == null ? null : Def.GetUISpriteFromMultiObjectAnim(file);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            KAnimFile file = Assets.GetAnim(build);
            if (file != null && TryGetComponent(out SymbolOverrideController controller))
                controller.AddBuildOverride(file.GetData(), 0);
        }
    }
}
