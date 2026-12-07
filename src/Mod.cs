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
            ModUtil.AddBuildingToPlanScreen("Food", CritterSpaceExpanderConfig.ID, "ranching", "RanchStation");
            ModUtil.AddBuildingToPlanScreen("Base", RoomSpaceExpanderConfig.ID, "doors", "BunkerDoor");
            ModUtil.AddBuildingToPlanScreen("Food", AutoGroomerConfig.ID, "ranching", "RanchStation");
            ModUtil.AddBuildingToPlanScreen("Food", AutoGroomerAquaticConfig.ID, "ranching", "UnderwaterRanchStation");
            ModUtil.AddBuildingToPlanScreen("Food", AutoShearerConfig.ID, "ranching", "ShearingStation");
            ModUtil.AddBuildingToPlanScreen("Food", AutoShearerAquaticConfig.ID, "ranching", "UnderwaterShearingStation");
            ModUtil.AddBuildingToPlanScreen("Food", AutoMilkerConfig.ID, "ranching", "MilkingStation");
            ModUtil.AddBuildingToPlanScreen("Food", AutoMilkerAquaticConfig.ID, "ranching", "UnderwaterMilkingStation");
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
            ranching.Add(CritterSpaceExpanderConfig.ID);
            ranching.Add(RoomSpaceExpanderConfig.ID);
            ranching.Add(AutoGroomerConfig.ID);
            ranching.Add(AutoGroomerAquaticConfig.ID);
            ranching.Add(AutoShearerConfig.ID);
            ranching.Add(AutoShearerAquaticConfig.ID);
            var dairy = (db.Techs.resources.Find(t => t.Id == "DairyOperation")?.unlockedItemIDs) ?? ranching;
            dairy.Add(AutoMilkerConfig.ID);
            dairy.Add(AutoMilkerAquaticConfig.ID);
            ranching.Add(AutoFertilizerConfig.ID);

            RoomRules.WrapMaximumSizeConstraints();
            SpaceExpanderBase.CreateSharedStatusItems();
            CritterSpaceExpander.CreateStatusItems();
            RoomSpaceExpander.CreateStatusItems();
            AutoRanchMachine.CreateStatusItems();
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
