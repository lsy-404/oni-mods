using System.Collections.Generic;
using UnityEngine;

namespace FlydoUpgrades
{
    // The Flydo prefabs of one base type that the sandbox spawner and the codex list.
    internal static class FlydoVariants
    {
        public static readonly FlydoBase[] Bases = { FlydoBase.Battery, FlydoBase.Fuel, FlydoBase.Radbolt };

        public static string BaseName(FlydoBase flydoBase) => ModStrings.Get("STRINGS.FLYDOUPGRADES.BASE_" + flydoBase.ToString().ToUpperInvariant());

        // Enabled variants whose DLCs are active in the current save; the vanilla Flydo is the battery base.
        public static List<GameObject> Prefabs(FlydoBase flydoBase, bool includeVanilla)
        {
            var result = new List<GameObject>();
            if (includeVanilla && flydoBase == FlydoBase.Battery)
                Add(result, Assets.TryGetPrefab(FetchDroneConfig.ID));
            foreach (FlydoSpec spec in FlydoSpec.All)
                if (spec.Base == flydoBase && spec.Enabled)
                    Add(result, Assets.TryGetPrefab(spec.Id));
            return result;
        }

        private static void Add(List<GameObject> list, GameObject prefab)
        {
            if (prefab != null && Game.IsCorrectDlcActiveForCurrentSave(prefab.GetComponent<KPrefabID>()))
                list.Add(prefab);
        }
    }
}
