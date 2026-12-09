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
            foreach (var (type, attr) in ModBuildings.Enabled())
            {
                string id = (string)type.GetField("ID").GetValue(null);
                AddToPlan(attr.Category, id, attr.Subcategory, attr.After);
            }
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
        // Research names are read when the research tree loads inside Db.Initialize.
        private static void Prefix()
        {
            ModStrings.Register();
            foreach (var (type, attr) in ModBuildings.Enabled())
                if (attr.Tech == ModTech.ID)
                    ModTech.Unlocks.Add((string)type.GetField("ID").GetValue(null));
        }

        private static void Postfix()
        {
            Db db = Db.Get();
            foreach (var (type, attr) in ModBuildings.Enabled())
            {
                if (attr.Tech == ModTech.ID)
                    continue;
                Tech tech = db.Techs.TryGet(attr.Tech) ?? db.Techs.TryGet(ModTech.ID);
                tech?.unlockedItemIDs.Add((string)type.GetField("ID").GetValue(null));
            }

            RoomRules.WrapSizeConstraints();
            foreach (var type in typeof(RanchPlusMod).Assembly.GetTypes())
            {
                var method = AccessTools.DeclaredMethod(type, "CreateStatusItems");
                if (method != null && method.IsStatic)
                    method.Invoke(null, null);
            }
        }
    }

    internal static class ModBuildings
    {
        public static IEnumerable<(System.Type, ModBuildingAttribute)> Enabled()
        {
            foreach (var (type, attr) in All())
                if (RanchPlusOptions.Instance.IsBuildingEnabled((string)type.GetField("ID").GetValue(null)))
                    yield return (type, attr);
        }

        public static IEnumerable<(System.Type, ModBuildingAttribute)> All()
        {
            foreach (var type in typeof(RanchPlusMod).Assembly.GetTypes())
            {
                var attr = (ModBuildingAttribute)System.Attribute.GetCustomAttribute(type, typeof(ModBuildingAttribute));
                if (attr != null)
                    yield return (type, attr);
            }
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
