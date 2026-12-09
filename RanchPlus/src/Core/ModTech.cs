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
            tech.SetNode(CreateNode(__instance, agriculture, ranching), ranching.category);
            tech.requiredTech.Add(agriculture);
            tech.requiredTech.Add(ranching);
            agriculture.unlockedTech.Add(tech);
            ranching.unlockedTech.Add(tech);
            tech.tier = Techs.GetTier(tech);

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

        private static ResourceTreeNode CreateNode(Techs techs, Tech agriculture, Tech ranching)
        {
            float width = ranching.width;
            float height = ranching.height;
            float step = width * 1.6f;
            foreach (var child in ranching.unlockedTech)
                if (child.FoundNode && child.center.x > ranching.center.x)
                {
                    step = child.center.x - ranching.center.x;
                    break;
                }

            var node = new ResourceTreeNode
            {
                width = width,
                height = height,
                nodeX = Mathf.Max(agriculture.center.x, ranching.center.x) + step - width / 2f,
                nodeY = ranching.center.y + height / 2f,
            };
            // Walk downwards until the node no longer overlaps an existing research.
            for (int i = 0; i < 40 && Overlaps(techs, node); i++)
                node.nodeY -= height * 1.25f;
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
