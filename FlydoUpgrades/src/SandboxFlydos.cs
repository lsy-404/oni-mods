using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Filter = SandboxToolParameterMenu.SelectorValue.SearchFilter;

namespace FlydoUpgrades
{
    // Lists the Flydos of this mod in the sandbox spawner: Special > Flydo > one category per base type.
    [HarmonyPatch(typeof(SandboxToolParameterMenu), "ConfigureEntitySelector")]
    internal static class SandboxToolParameterMenu_ConfigureEntitySelector
    {
        private static void Postfix(SandboxToolParameterMenu __instance)
        {
            var selector = __instance.entitySelector;
            var filters = new List<Filter>(selector.filters);
            var options = new List<object>(selector.options);

            Filter special = filters.Find(f => f.parentFilter == null && f.Name == (string)STRINGS.UI.SANDBOXTOOLS.FILTERS.ENTITIES.SPECIAL);
            Filter flydo = null;
            foreach (FlydoBase flydoBase in FlydoVariants.Bases)
            {
                List<GameObject> prefabs = FlydoVariants.Prefabs(flydoBase, true);
                if (prefabs.Count == 0)
                    continue;
                if (flydo == null)
                {
                    flydo = new Filter(ModStrings.Get("STRINGS.FLYDOUPGRADES.SANDBOX.FLYDO"), entity => false, special, Def.GetUISprite(prefabs[0]));
                    filters.Add(flydo);
                }
                var ids = new HashSet<Tag>();
                foreach (GameObject prefab in prefabs)
                {
                    ids.Add(prefab.PrefabID());
                    KPrefabID id = prefab.GetComponent<KPrefabID>();
                    if (!options.Contains(id))
                        options.Add(id);
                }
                filters.Add(new Filter(FlydoVariants.BaseName(flydoBase), entity => ids.Contains(((KPrefabID)entity).PrefabTag), flydo, Def.GetUISprite(prefabs[0])));
            }
            selector.filters = filters.ToArray();
            selector.options = options.ToArray();
        }
    }
}
