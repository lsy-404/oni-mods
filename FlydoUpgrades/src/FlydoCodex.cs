using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace FlydoUpgrades
{
    // Codex pages for the Flydos and stations of this mod; vanilla robots live in the Creatures category.
    internal static class FlydoCodex
    {
        private const string CreaturesCategory = "CREATURES";

        private static readonly HashSet<string> Stations = new HashSet<string>
        {
            RefuelStationConfig.ID,
            PowerBankStationConfig.ID,
            RadboltStationConfig.ID,
        };

        public static bool IsStation(string buildingId) => Stations.Contains(buildingId);

        // One page per base type, with one sub-entry for each variant of that base.
        public static List<CodexEntry> Generate()
        {
            var entries = new List<CodexEntry>();
            foreach (FlydoBase flydoBase in FlydoVariants.Bases)
            {
                List<GameObject> prefabs = FlydoVariants.Prefabs(flydoBase, false);
                if (prefabs.Count == 0)
                    continue;
                string key = "STRINGS.FLYDOUPGRADES.CODEX." + flydoBase.ToString().ToUpperInvariant();
                string title = ModStrings.Get(key + ".TITLE");
                var containers = new List<ContentContainer>();
                CodexEntryGenerator.GenerateTitleContainers(title, containers);
                CodexEntryGenerator.GenerateImageContainers(Def.GetUISprite(prefabs[0]).first, containers);
                containers.Add(Text(STRINGS.CODEX.FETCHDRONE.SUBTITLE, CodexTextStyle.Subtitle));
                containers.Add(Text(ModStrings.Get(key + ".DESC"), CodexTextStyle.Body));
                containers.Add(FromMod());

                var entry = new CodexEntry(CreaturesCategory, containers, title)
                {
                    id = "FlydoUpgradesGroup" + flydoBase,
                    parentId = CreaturesCategory,
                    icon = Def.GetUISprite(prefabs[0]).first,
                };
                for (int i = 0; i < prefabs.Count; i++)
                    entry.subEntries.Add(Variant(entry.id, prefabs[i], i));
                entries.Add(entry);
            }
            return entries;
        }

        public static void AppendFromMod(CodexEntry entry) => entry.contentContainers.Add(FromMod());

        private static SubEntry Variant(string parentId, GameObject prefab, int order)
        {
            FlydoSpec spec = FlydoSpec.Find(prefab.PrefabID());
            string name = STRINGS.UI.StripLinkFormatting(prefab.GetProperName());
            Sprite icon = Def.GetUISprite(prefab).first;
            var containers = new List<ContentContainer>();
            CodexEntryGenerator.GenerateTitleContainers(name, containers);
            CodexEntryGenerator.GenerateImageContainers(icon, containers);
            containers.Add(Text(prefab.GetComponent<InfoDescription>().description, CodexTextStyle.Body));

            var stats = new List<ICodexWidget>
            {
                new CodexSpacer(),
                new CodexText(Codex("STATS"), CodexTextStyle.Subtitle),
            };
            foreach (string line in Stats(spec))
                stats.Add(new CodexText("    • " + line));
            containers.Add(new ContentContainer(stats, ContentContainer.ContentLayout.Vertical));
            containers.Add(FromMod());
            return new SubEntry(prefab.PrefabID().ToString(), parentId, containers, name) { icon = icon, layoutPriority = order };
        }

        private static IEnumerable<string> Stats(FlydoSpec spec)
        {
            FlydoUpgrade upgrade = spec.Upgrade;
            FlydoUpgradesOptions options = FlydoUpgradesOptions.Instance;
            float carry = TUNING.ROBOTS.FETCHDRONE.CARRY_CAPACITY * (upgrade?.CarryMultiplier ?? 1f);
            yield return string.Format(Codex("CARRY"), GameUtil.GetFormattedMass(carry));
            yield return string.Format(Codex("SPEED"), upgrade?.SpeedMultiplier ?? 1f);
            if (upgrade != null && upgrade.LiquidSpeedMultiplier != 1f)
                yield return string.Format(Codex("LIQUID_SPEED"), upgrade.LiquidSpeedMultiplier);
            if (upgrade != null && upgrade.Digger)
                yield return string.Format(Codex("DIG"), options.DiggerDigging, GameUtil.GetFormattedMass(options.DiggerBinKg));
            switch (spec.Base)
            {
                case FlydoBase.Fuel:
                    yield return string.Format(Codex("POWER_FUEL"), GameUtil.GetFormattedMass(options.FuelTankKg), GameUtil.GetFormattedMass(options.ExhaustTankKg));
                    break;
                case FlydoBase.Radbolt:
                    yield return string.Format(Codex("POWER_RADBOLT"), options.RadboltTank);
                    break;
                default:
                    yield return Codex("POWER_BATTERY");
                    break;
            }
        }

        private static string Codex(string key) => ModStrings.Get("STRINGS.FLYDOUPGRADES.CODEX." + key);

        private static ContentContainer Text(string text, CodexTextStyle style) =>
            new ContentContainer(new List<ICodexWidget> { new CodexText(text, style) }, ContentContainer.ContentLayout.Vertical);

        private static ContentContainer FromMod() =>
            new ContentContainer(new List<ICodexWidget> { new CodexSpacer(), new CodexText(Codex("FROM_MOD")) }, ContentContainer.ContentLayout.Vertical);
    }

    [HarmonyPatch(typeof(CodexEntryGenerator_Creatures), nameof(CodexEntryGenerator_Creatures.GenerateEntries))]
    internal static class CodexEntryGenerator_Creatures_GenerateEntries
    {
        // Entries added here are listed on the category page, which is built from this dictionary.
        private static void Postfix(Dictionary<string, CodexEntry> __result)
        {
            foreach (CodexEntry entry in FlydoCodex.Generate())
            {
                CodexCache.AddEntry(entry.id, entry);
                __result.Add(entry.id, entry);
            }
        }
    }

    [HarmonyPatch(typeof(CodexEntryGenerator), "GenerateSingleBuildingEntry")]
    internal static class CodexEntryGenerator_GenerateSingleBuildingEntry
    {
        // The stations already get a page from the build menu; it only needs the origin line.
        private static void Postfix(BuildingDef def, CodexEntry __result)
        {
            if (__result != null && FlydoCodex.IsStation(def.PrefabID))
                FlydoCodex.AppendFromMod(__result);
        }
    }
}
