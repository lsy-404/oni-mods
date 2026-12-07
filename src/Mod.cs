using System.Collections.Generic;
using HarmonyLib;
using KMod;

namespace RanchPlus
{
    public sealed class RanchPlusMod : UserMod2
    {
    }

    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class GeneratedBuildings_LoadGeneratedBuildings
    {
        private static void Prefix()
        {
            ModUtil.AddBuildingToPlanScreen("Food", SpaceExpanderConfig.ID, "ranching", "RanchStation");
            ModUtil.AddBuildingToPlanScreen("Food", AutoGroomerConfig.ID, "ranching", "RanchStation");
            ModUtil.AddBuildingToPlanScreen("Food", AutoGroomerAquaticConfig.ID, "ranching", "UnderwaterRanchStation");
            ModUtil.AddBuildingToPlanScreen("Food", AutoFertilizerConfig.ID, "farming", "FarmStation");
        }
    }

    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    internal static class Db_Initialize
    {
        private static void Postfix()
        {
            ModStrings.Register();
            Db db = Db.Get();
            var ranching = db.Techs.Get("Ranching").unlockedItemIDs;
            ranching.Add(SpaceExpanderConfig.ID);
            ranching.Add(AutoGroomerConfig.ID);
            ranching.Add(AutoGroomerAquaticConfig.ID);
            db.Techs.Get("Agriculture").unlockedItemIDs.Add(AutoFertilizerConfig.ID);

            RoomRules.WrapMaximumSizeConstraints();
            SpaceExpander.CreateStatusItems();
            AutoGroomer.CreateStatusItems();
            AutoFertilizer.CreateStatusItems();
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
                    __result += SpaceExpander.WaterBonus(__instance.cavity, __instance.pond);
            }
            else
            {
                __result += SpaceExpander.LandBonus(__instance.cavity);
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
            RoomRules.ReplaceNumCells(instructions);
    }
}
