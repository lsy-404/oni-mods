using System.Collections.Generic;
using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;
using UnityEngine;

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
            FlydoUpgradesOptions options = FlydoUpgradesOptions.Instance;
            string subcategory = TUNING.BUILDINGS.PlanSubcategoryName.electrobankbuildings.ToString();
            string after = "ElectrobankCharger";
            if (options.EnablePowerStation)
            {
                Add(PowerBankStationConfig.ID, subcategory, after);
                after = PowerBankStationConfig.ID;
            }
            if (options.EnableRefuelStation)
                Add(RefuelStationConfig.ID, subcategory, after);
        }

        private static void Add(string id, string subcategory, string after)
        {
            ModUtil.AddBuildingToPlanScreen("Power", id, subcategory, after);
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[id] = subcategory;
        }
    }

    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    internal static class Db_Initialize
    {
        // Strings are read while entities, buildings and research are created inside Db.Initialize and later.
        private static void Prefix() => ModStrings.Register();

        private static void Postfix()
        {
            string tech = Db.Get().TechItems.fetchDrone?.parentTechId;
            if (tech == null)
                return;
            Tech flydoTech = Db.Get().Techs.TryGet(tech);
            FlydoUpgradesOptions options = FlydoUpgradesOptions.Instance;
            if (options.EnablePowerStation)
                flydoTech?.unlockedItemIDs.Add(PowerBankStationConfig.ID);
            if (options.EnableRefuelStation)
                flydoTech?.unlockedItemIDs.Add(RefuelStationConfig.ID);
        }
    }

    [HarmonyPatch(typeof(FetchDroneConfig), nameof(FetchDroneConfig.CreatePrefab))]
    internal static class FetchDroneConfig_CreatePrefab
    {
        // The vanilla Flydo is the battery base, marked with its own tag for the upgrade recipes.
        private static void Postfix(GameObject __result)
        {
            FlydoTags.Register();
            __result.GetComponent<KPrefabID>().AddTag(FlydoTags.BatteryBase);
        }
    }

    [HarmonyPatch(typeof(AdvancedCraftingTableConfig), "ConfigureRecipes")]
    internal static class AdvancedCraftingTableConfig_ConfigureRecipes
    {
        private const float UpgradeTime = 4f;

        private static void Postfix()
        {
            string tech = Db.Get().TechItems.fetchDrone.parentTechId;
            FlydoTags.Register();
            RegisterIngredientSprite(FlydoTags.BatteryBase, FetchDroneConfig.ID);
            RegisterIngredientSprite(FlydoTags.FuelBase, FlydoSpec.FuelBaseId);
            FlydoUpgradesOptions options = FlydoUpgradesOptions.Instance;
            int order = 3;

            if (options.EnableFuelFlydo)
            {
                var ingredients = new[]
                {
                    new ComplexRecipe.RecipeElement(SimHashes.Polypropylene.CreateTag(), options.FuelFlydoPlasticKg, ComplexRecipe.RecipeElement.TemperatureOperation.AverageTemperature),
                    new ComplexRecipe.RecipeElement(SimHashes.Steel.CreateTag(), options.FuelFlydoSteelKg, ComplexRecipe.RecipeElement.TemperatureOperation.AverageTemperature),
                };
                string from = ElementLoader.FindElementByHash(SimHashes.Polypropylene).name + " + " + ElementLoader.FindElementByHash(SimHashes.Steel).name;
                AddRecipe(ingredients, FlydoSpec.FuelBaseId, from, FlydoSpec.Find(FlydoSpec.FuelBaseId).Name, tech, order++);
            }

            foreach (FlydoSpec spec in FlydoSpec.All)
            {
                FlydoUpgrade upgrade = spec.Upgrade;
                if (upgrade == null || !upgrade.Enabled || !DlcManager.IsAllContentSubscribed(spec.RequiredDlc))
                    continue;
                Tag baseTag = spec.IsFuel ? FlydoTags.FuelBase : FlydoTags.BatteryBase;
                var ingredients = new[]
                {
                    new ComplexRecipe.RecipeElement(baseTag, 1f, ComplexRecipe.RecipeElement.TemperatureOperation.AverageTemperature),
                    new ComplexRecipe.RecipeElement(upgrade.Material, upgrade.MaterialKg, ComplexRecipe.RecipeElement.TemperatureOperation.AverageTemperature),
                };
                string from = TagManager.GetProperName(baseTag) + " + " + TagManager.GetProperName(upgrade.Material);
                AddRecipe(ingredients, spec.Id, from, spec.Name, tech, order++);
            }
        }

        private static void AddRecipe(ComplexRecipe.RecipeElement[] ingredients, string resultId, string from, string resultName, string tech, int order)
        {
            var results = new[]
            {
                new ComplexRecipe.RecipeElement(resultId.ToTag(), 1f, ComplexRecipe.RecipeElement.TemperatureOperation.AverageTemperature),
            };
            new ComplexRecipe(ComplexRecipeManager.MakeRecipeID("AdvancedCraftingTable", ingredients, results), ingredients, results)
            {
                time = TUNING.INDUSTRIAL.RECIPES.STANDARD_FABRICATION_TIME * UpgradeTime,
                description = string.Format(STRINGS.BUILDINGS.PREFABS.ADVANCEDCRAFTINGTABLE.GENERIC_RECIPE_DESCRIPTION, from, resultName),
                nameDisplay = ComplexRecipe.RecipeNameDisplay.Result,
                fabricators = new List<Tag> { "AdvancedCraftingTable" },
                requiredTech = tech,
                sortOrder = order,
            };
        }

        // The recipe screen looks sprites up by tag name; a base tag has no prefab of its own.
        private static void RegisterIngredientSprite(Tag tag, Tag prefabTag)
        {
            GameObject prefab = Assets.GetPrefab(prefabTag);
            if (prefab != null && Assets.GetSprite(tag.Name) == null)
                Assets.Sprites[tag.Name] = Def.GetUISprite(prefab).first;
        }
    }

    [HarmonyPatch(typeof(EntityTemplates), nameof(EntityTemplates.AddCreatureBrain))]
    internal static class EntityTemplates_AddCreatureBrain
    {
        // Only the vanilla Flydo gets here; the Flydos of this mod are assembled with their own chores.
        private static void Prefix(GameObject prefab, ChoreTable.Builder chore_table, Tag species)
        {
            if (FlydoEntities.Building || species != GameTags.Robots.Models.FetchDrone || !FlydoUpgradesOptions.Instance.EnablePowerStation)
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

        // Door permissions are stored per robot model, and every Flydo of this mod is a Flydo.
        private static void Postfix(RobotPathFinderAbilities __instance, Navigator navigator)
        {
            if (FlydoSpec.Find(navigator.GetComponent<KPrefabID>().PrefabTag) != null)
                PrefabTag(__instance) = GameTags.Robots.Models.FetchDrone;
        }
    }
}
