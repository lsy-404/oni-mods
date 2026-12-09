using System;
using System.Collections.Generic;
using Database;
using HarmonyLib;
using UnityEngine;

namespace RanchPlus
{
    // Adds the mod's own research after Agriculture and Ranching.
    [HarmonyPatch(typeof(Techs), nameof(Techs.Load))]
    public static class ModTech
    {
        public const string ID = "RanchPlusAutomation";
        public static readonly List<string> Unlocks = new List<string>();

        private static readonly AccessTools.FieldRef<Techs, List<List<Tuple<string, float>>>> TechTiers =
            AccessTools.FieldRefAccess<Techs, List<List<Tuple<string, float>>>>("TECH_TIERS");

        private static void Postfix(Techs __instance)
        {
            Tech agriculture = __instance.TryGet("Agriculture");
            Tech ranching = __instance.TryGet("Ranching");
            if (agriculture == null || ranching == null)
            {
                Debug.LogWarning("[RanchPlus] Agriculture or Ranching research missing, mod research not added");
                return;
            }

            var tech = new Tech(ID, Unlocks, __instance);
            tech.SetNode(CreateNode(__instance, ranching), ranching.category);
            tech.requiredTech.Add(agriculture);
            tech.requiredTech.Add(ranching);
            agriculture.unlockedTech.Add(tech);
            ranching.unlockedTech.Add(tech);
            tech.tier = Tier;

            var tiers = TechTiers(__instance);
            foreach (var cost in tiers[Math.Min(tech.tier, tiers.Count - 1)])
                tech.costsByResearchTypeID[cost.first] = cost.second;
            if (DlcManager.IsExpansion1Active())
            {
                float nuclear = RanchPlusOptions.Instance.NuclearResearchCost;
                if (!tech.costsByResearchTypeID.TryGetValue("nuclear", out float current) || current < nuclear)
                    tech.costsByResearchTypeID["nuclear"] = nuclear;
            }
            Debug.Log($"[RanchPlus] Added research {ID} at tier {tech.tier}");
        }

        // Column of the fourth research tier, sixth row from the top of the tree.
        private const int Tier = 4;
        private const int Row = 6;

        private static ResourceTreeNode CreateNode(Techs techs, Tech ranching)
        {
            float columnX = 0f;
            int inColumn = 0;
            var rows = new List<float>();
            foreach (Tech other in techs.resources)
            {
                if (other.Id == ID || !other.FoundNode)
                    continue;
                if (Techs.GetTier(other) == Tier)
                {
                    columnX += other.center.x;
                    inColumn++;
                }
                float y = Mathf.Round(other.center.y);
                if (!rows.Contains(y))
                    rows.Add(y);
            }
            rows.Sort((a, b) => b.CompareTo(a));
            float step = float.MaxValue;
            for (int i = 1; i < rows.Count; i++)
                if (rows[i - 1] - rows[i] > 1f)
                    step = Mathf.Min(step, rows[i - 1] - rows[i]);
            if (inColumn == 0 || rows.Count < 2)
                columnX = ranching.center.x + ranching.width * 1.6f;
            else
                columnX /= inColumn;
            float rowY = rows.Count < 2 ? ranching.center.y : rows[0] - (Row - 1) * step;

            var node = new ResourceTreeNode
            {
                width = ranching.width,
                height = ranching.height,
                nodeX = columnX - ranching.width / 2f,
                nodeY = rowY + ranching.height / 2f,
            };
            if (Overlaps(techs, node))
                Debug.LogWarning($"[RanchPlus] Research {ID} overlaps another research at tier {Tier}, row {Row}");
            return node;
        }

        private static bool Overlaps(Techs techs, ResourceTreeNode node)
        {
            Vector2 c = node.center;
            foreach (Tech other in techs.resources)
            {
                if (other.Id == ID || !other.FoundNode)
                    continue;
                if (Mathf.Abs(other.center.x - c.x) < (other.width + node.width) / 2f + 10f &&
                    Mathf.Abs(other.center.y - c.y) < (other.height + node.height) / 2f + 10f)
                    return true;
            }
            return false;
        }
    }
}
