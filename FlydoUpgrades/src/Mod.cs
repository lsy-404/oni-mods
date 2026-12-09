using System.Collections.Generic;
using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;

namespace FlydoUpgrades
{
    public sealed class FlydoUpgradesMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            PUtil.InitLibrary();
            new POptions().RegisterOptions(this, typeof(FlydoUpgradesOptions));
            FlydoUpgradesOptions.Load();
            ModStrings.ModPath = path;
            base.OnLoad(harmony);
        }
    }

    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class GeneratedBuildings_LoadGeneratedBuildings
    {
        private static void Prefix()
        {
            if (!FlydoUpgradesOptions.Instance.EnableStation)
                return;
            string subcategory = TUNING.BUILDINGS.PlanSubcategoryName.electrobankbuildings.ToString();
            ModUtil.AddBuildingToPlanScreen("Power", PowerBankStationConfig.ID, subcategory, "ElectrobankCharger");
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[PowerBankStationConfig.ID] = subcategory;
        }
    }

    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    internal static class Db_Initialize
    {
        // Strings are read while entities, buildings and research are created inside Db.Initialize and later.
        private static void Prefix() => ModStrings.Register();

        private static void Postfix()
        {
            if (!FlydoUpgradesOptions.Instance.EnableStation)
                return;
            string tech = Db.Get().TechItems.fetchDrone?.parentTechId;
            if (tech != null)
                Db.Get().Techs.TryGet(tech)?.unlockedItemIDs.Add(PowerBankStationConfig.ID);
        }
    }

    [HarmonyPatch(typeof(AdvancedCraftingTableConfig), "ConfigureRecipes")]
    internal static class AdvancedCraftingTableConfig_ConfigureRecipes
    {
        private static void Postfix()
        {
            string tech = Db.Get().TechItems.fetchDrone.parentTechId;
            int order = 3;
            foreach (FlydoVariant variant in FlydoVariant.All)
            {
                if (!variant.RecipeEnabled || !DlcManager.IsAllContentSubscribed(variant.RequiredDlc))
                    continue;
                var ingredients = new[]
                {
                    new ComplexRecipe.RecipeElement(FetchDroneConfig.ID.ToTag(), 1f, ComplexRecipe.RecipeElement.TemperatureOperation.AverageTemperature),
                    new ComplexRecipe.RecipeElement(variant.Material.CreateTag(), variant.MaterialKg, ComplexRecipe.RecipeElement.TemperatureOperation.AverageTemperature),
                };
                var results = new[]
                {
                    new ComplexRecipe.RecipeElement(variant.Id.ToTag(), 1f, ComplexRecipe.RecipeElement.TemperatureOperation.AverageTemperature),
                };
                string from = STRINGS.ROBOTS.MODELS.FLYDO.NAME + " + " + ElementLoader.FindElementByHash(variant.Material).name;
                new ComplexRecipe(ComplexRecipeManager.MakeRecipeID("AdvancedCraftingTable", ingredients, results), ingredients, results)
                {
                    time = TUNING.INDUSTRIAL.RECIPES.STANDARD_FABRICATION_TIME * variant.RecipeTimeMultiplier,
                    description = string.Format(STRINGS.BUILDINGS.PREFABS.ADVANCEDCRAFTINGTABLE.GENERIC_RECIPE_DESCRIPTION, from, variant.Name),
                    nameDisplay = ComplexRecipe.RecipeNameDisplay.Result,
                    fabricators = new List<Tag> { "AdvancedCraftingTable" },
                    requiredTech = tech,
                    sortOrder = order++,
                };
            }
        }
    }

    [HarmonyPatch(typeof(EntityTemplates), nameof(EntityTemplates.AddCreatureBrain))]
    internal static class EntityTemplates_AddCreatureBrain
    {
        // Every Flydo gets the station behaviour; the vanilla Flydo and the variants share the model tag.
        private static void Prefix(UnityEngine.GameObject prefab, ChoreTable.Builder chore_table, Tag species)
        {
            if (species != GameTags.Robots.Models.FetchDrone || !FlydoUpgradesOptions.Instance.EnableStation)
                return;
            prefab.AddOrGetDef<FlydoChargeMonitor.Def>();
            chore_table.Add(new FlydoSeekStationStates.Def(), condition: true, Db.Get().ChoreTypes.Die.priority);
        }
    }

    [HarmonyPatch(typeof(RobotPathFinderAbilities), MethodType.Constructor, typeof(Navigator))]
    internal static class RobotPathFinderAbilities_Constructor
    {
        private static readonly AccessTools.FieldRef<RobotPathFinderAbilities, Tag> PrefabTag =
            AccessTools.FieldRefAccess<RobotPathFinderAbilities, Tag>("prefabTag");

        // Door permissions are stored per robot model, and a variant is a Flydo.
        private static void Postfix(RobotPathFinderAbilities __instance, Navigator navigator)
        {
            if (FlydoVariant.IsVariant(navigator.GetComponent<KPrefabID>().PrefabTag))
                PrefabTag(__instance) = GameTags.Robots.Models.FetchDrone;
        }
    }
}
