using System.Collections.Generic;
using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;

namespace RanchPlus
{
    public sealed class RanchPlusMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            PUtil.InitLibrary();
            new POptions().RegisterOptions(this, typeof(RanchPlusOptions));
            RanchPlusOptions.Load();
            ModStrings.ModPath = path;
            base.OnLoad(harmony);
        }
    }

    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class GeneratedBuildings_LoadGeneratedBuildings
    {
        private static void Prefix()
        {
            AddToPlan("Farm", CritterSpaceExpanderConfig.ID, "ranching", "RanchStation");
            AddToPlan("Farm", AutoGroomerConfig.ID, "ranching", "RanchStation");
            AddToPlan("Farm", AutoShearerConfig.ID, "ranching", "ShearingStation");
            AddToPlan("Farm", AutoMilkerConfig.ID, "ranching", "MilkingStation");
            AddToPlan("Farm", AutoGroomerAquaticConfig.ID, "ranchingaquatic", "UnderwaterRanchStation");
            AddToPlan("Farm", AutoShearerAquaticConfig.ID, "ranchingaquatic", "UnderwaterShearingStation");
            AddToPlan("Farm", AutoMilkerAquaticConfig.ID, "ranchingaquatic", "UnderwaterMilkingStation");
            AddToPlan("Farm", AutoFertilizerConfig.ID, "farming", "FarmStation");
            AddToPlan("Base", RoomSpaceExpanderConfig.ID, "doors", "BunkerDoor");
        }

        private static void AddToPlan(string category, string id, string subcategory, string after)
        {
            ModUtil.AddBuildingToPlanScreen(category, id, subcategory, after);
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[id] = subcategory;
        }
    }

    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    internal static class Db_Initialize
    {
        private static void Postfix()
        {
            ModStrings.Register();
            var unlocks = ResearchTech().unlockedItemIDs;
            unlocks.Add(CritterSpaceExpanderConfig.ID);
            unlocks.Add(RoomSpaceExpanderConfig.ID);
            unlocks.Add(AutoGroomerConfig.ID);
            unlocks.Add(AutoGroomerAquaticConfig.ID);
            unlocks.Add(AutoShearerConfig.ID);
            unlocks.Add(AutoShearerAquaticConfig.ID);
            unlocks.Add(AutoMilkerConfig.ID);
            unlocks.Add(AutoMilkerAquaticConfig.ID);
            unlocks.Add(AutoFertilizerConfig.ID);

            RoomRules.WrapSizeConstraints();
            SpaceExpanderBase.CreateSharedStatusItems();
            CritterSpaceExpander.CreateStatusItems();
            RoomSpaceExpander.CreateStatusItems();
            AutoRanchMachine.CreateStatusItems();
            AutoFertilizer.CreateStatusItems();
        }

        // The research of the configured tier on the Ranching line, searching its successors first.
        private static Tech ResearchTech()
        {
            Tech root = Db.Get().Techs.Get("Ranching");
            int tier = RanchPlusOptions.Instance.TechTier;
            Tech found = Search(root, tier, t => t.unlockedTech) ?? Search(root, tier, t => t.requiredTech);
            if (found != null)
            {
                Debug.Log($"[RanchPlus] Unlocking with research {found.Id} (tier {found.tier})");
                return found;
            }
            Debug.LogWarning($"[RanchPlus] No tier {tier} research on the Ranching line, using Ranching (tier {root.tier})");
            return root;
        }

        private static Tech Search(Tech root, int tier, System.Func<Tech, List<Tech>> next)
        {
            var seen = new HashSet<Tech> { root };
            var queue = new Queue<Tech>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                Tech tech = queue.Dequeue();
                if (tech.tier == tier)
                    return tech;
                foreach (Tech n in next(tech))
                    if (seen.Add(n))
                        queue.Enqueue(n);
            }
            return null;
        }
    }

    [HarmonyPatch(typeof(RanchStation.Instance), nameof(RanchStation.Instance.CreateChore))]
    internal static class RanchStation_CreateChore
    {
        private static readonly Chore.Precondition Never = new Chore.Precondition
        {
            id = "RanchPlusNoRancher",
            description = "",
            fn = (ref Chore.Precondition.Context context, object data) => false,
        };

        // Machines run their station themselves, so the rancher chore must never be taken.
        private static bool Prefix(RanchStation.Instance __instance, ref Chore __result)
        {
            if (__instance.GetComponent<AutoRanchMachine>() == null)
                return true;
            var workable = __instance.GetComponent<RancherChore.RancherWorkable>();
            var chore = new WorkChore<RancherChore.RancherWorkable>(Db.Get().ChoreTypes.Ranch, workable, allow_in_context_menu: false, allow_prioritization: false, add_to_daily_report: false);
            chore.AddPrecondition(Never);
            __result = chore;
            return false;
        }
    }

    [HarmonyPatch(typeof(OvercrowdingMonitor.Instance), nameof(OvercrowdingMonitor.Instance.RegionSize), MethodType.Getter)]
    internal static class OvercrowdingMonitor_RegionSize
    {
        private static void Postfix(OvercrowdingMonitor.Instance __instance, ref int __result)
        {
            if (__instance.cavity == null)
                return;
            if (__instance.IsFish)
            {
                if (__instance.pond != null)
                    __result += CritterSpaceExpander.WaterBonus(__instance.cavity, __instance.pond);
            }
            else
            {
                __result += CritterSpaceExpander.LandBonus(__instance.cavity);
            }
        }
    }

    [HarmonyPatch(typeof(RoomProber), "RefreshRooms")]
    internal static class RoomProber_RefreshRooms
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
            RoomRules.ReplaceNumCells(instructions);
    }

    [HarmonyPatch]
    internal static class RoomProber_AddRoomContentsToCavities
    {
        private static System.Reflection.MethodBase TargetMethod() =>
            AccessTools.Method(AccessTools.Inner(typeof(RoomProber), "RefreshModule"), "AddRoomContentsToCavities");

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
            RoomRules.ReplaceNumCellsForContents(instructions);
    }
}
