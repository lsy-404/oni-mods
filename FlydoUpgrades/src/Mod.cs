using System.Collections.Generic;
using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;
using UnityEngine;
using RecipeElement = ComplexRecipe.RecipeElement;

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
            string after = "SolidTransferArm";
            if (options.EnableRefuelStation)
                after = Add(RefuelStationConfig.ID, after);
            if (FlydoContent.Bionic && options.EnablePowerStation)
                after = Add(PowerBankStationConfig.ID, after);
            if (DlcManager.IsContentSubscribed(Dlc.SpacedOut) && options.EnableRadboltStation)
                Add(RadboltStationConfig.ID, after);
        }

        private static string Add(string id, string after)
        {
            string subcategory = TUNING.BUILDINGS.PlanSubcategoryName.automated.ToString();
            ModUtil.AddBuildingToPlanScreen("Conveyance", id, subcategory, after);
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[id] = subcategory;
            return id;
        }
    }

    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    internal static class Db_Initialize
    {
        // Strings are read while entities, buildings and research are created inside Db.Initialize and later.
        private static void Prefix() => ModStrings.Register();

        private static void Postfix()
        {
            DroneDigAnims.Register();
            DiggerPerks.Register();
            FlydoUpgradesOptions options = FlydoUpgradesOptions.Instance;
            if (FlydoContent.Bionic && options.EnablePowerStation)
                Unlock(FlydoContent.RobotTech, PowerBankStationConfig.ID);
            if (options.EnableRefuelStation)
                Unlock(FlydoContent.RobotTech, RefuelStationConfig.ID);
            if (DlcManager.IsContentSubscribed(Dlc.SpacedOut) && options.EnableRadboltStation)
                Unlock(FlydoContent.RadboltTech, RadboltStationConfig.ID);
        }

        private static void Unlock(string tech, string buildingId) => Db.Get().Techs.TryGet(tech)?.unlockedItemIDs.Add(buildingId);
    }

    [HarmonyPatch(typeof(FetchDroneConfig), nameof(FetchDroneConfig.CreatePrefab))]
    internal static class FetchDroneConfig_CreatePrefab
    {
        // The vanilla Flydo is the battery base, marked with its own tag for the upgrade recipes.
        private static void Postfix(GameObject __result)
        {
            FlydoTags.Register();
            __result.GetComponent<KPrefabID>().AddTag(FlydoTags.BatteryBase);
            __result.AddOrGet<FlydoErrandSetting>();
            __result.AddOrGetDef<FlydoUpgradeMonitor.Def>();
        }
    }

    [HarmonyPatch(typeof(AdvancedCraftingTableConfig), "ConfigureRecipes")]
    internal static class AdvancedCraftingTableConfig_ConfigureRecipes
    {
        private static void Postfix() => FlydoRecipes.Register(AdvancedCraftingTableConfig.ID);
    }

    [HarmonyPatch(typeof(CraftingTableConfig), "ConfigureRecipes")]
    internal static class CraftingTableConfig_ConfigureRecipes
    {
        private static void Postfix() => FlydoRecipes.Register(CraftingTableConfig.ID);
    }

    internal static class FlydoRecipes
    {
        private const float UpgradeTime = 4f;

        private static readonly string[] BionicOnly = { Dlc.Bionic };

        // The Soldering Station serves saves with the Bionic Booster Pack: less material plus a booster.
        // The Crafting Station serves all other saves: full material plus microchips.
        public static void Register(string fabricator)
        {
            bool soldering = fabricator == AdvancedCraftingTableConfig.ID;
            FlydoTags.Register();
            RegisterIngredientSprite(FlydoTags.BatteryBase, FetchDroneConfig.ID);
            RegisterIngredientSprite(FlydoTags.FuelBase, FlydoSpec.FuelBaseId);
            RegisterIngredientSprite(FlydoTags.RadboltBase, FlydoSpec.RadboltBaseId);
            FlydoUpgradesOptions options = FlydoUpgradesOptions.Instance;
            float scale = soldering ? options.BionicMaterialPercent / 100f : 1f;
            int order = 3;

            foreach (FlydoSpec spec in FlydoSpec.All)
            {
                if (!spec.Available || (!soldering && spec.Base == FlydoBase.Battery))
                    continue;
                var ingredients = new List<RecipeElement>();
                var names = new List<string>();
                if (spec.Upgrade != null)
                {
                    if (!spec.Upgrade.Enabled)
                        continue;
                    Add(ingredients, names, spec.BaseTag, 1f);
                    Add(ingredients, names, spec.Upgrade.Material, Scaled(spec.Upgrade.MaterialKg, scale));
                }
                else if (spec.IsFuel && options.EnableFuelFlydo)
                {
                    Add(ingredients, names, MaterialChoice.Plastic, options.FuelFlydoPlasticKg);
                    Add(ingredients, names, MaterialChoice.SteelClass, options.FuelFlydoSteelKg);
                }
                else if (spec.IsRadbolt && options.EnableRadboltFlydo)
                {
                    Add(ingredients, names, MaterialChoice.Plastic, options.RadboltFlydoPlasticKg);
                    Add(ingredients, names, SimHashes.Lead.CreateTag(), options.RadboltFlydoLeadKg);
                }
                else
                {
                    continue;
                }
                if (spec.Upgrade != null)
                {
                    if (soldering)
                        Add(ingredients, names, spec.Booster.ToTag(), 1f);
                    else
                        Add(ingredients, names, PowerStationToolsConfig.tag, spec.Microchips);
                }
                string[] required = soldering && spec.Base != FlydoBase.Battery ? Dlc.Combine(spec.RequiredDlc, BionicOnly) : spec.RequiredDlc;
                AddRecipe(ingredients.ToArray(), string.Join(" + ", names), spec, fabricator, required, soldering ? null : BionicOnly, order++);
            }
        }

        private static float Scaled(float kg, float scale) => Mathf.Max(1f, Mathf.Round(kg * scale));

        private static void Add(List<RecipeElement> ingredients, List<string> names, Tag tag, float amount)
        {
            ingredients.Add(Ingredient(tag, amount));
            names.Add(NameOf(tag));
        }

        // A class of materials becomes one recipe with a material choice.
        private static void Add(List<RecipeElement> ingredients, List<string> names, MaterialChoice material, float amount)
        {
            ingredients.Add(new RecipeElement(material.Options(), amount, ComplexRecipe.RecipeElement.TemperatureOperation.AverageTemperature, ""));
            names.Add(material.Name);
        }

        private static RecipeElement Ingredient(Tag tag, float amount) =>
            new RecipeElement(tag, amount, ComplexRecipe.RecipeElement.TemperatureOperation.AverageTemperature);

        private static void AddRecipe(RecipeElement[] ingredients, string from, FlydoSpec spec, string fabricator, string[] requiredDlc, string[] forbiddenDlc, int order)
        {
            var results = new[] { Ingredient(spec.Id.ToTag(), 1f) };
            new ComplexRecipe(ComplexRecipeManager.MakeRecipeID(fabricator, ingredients, results), ingredients, results, requiredDlc, forbiddenDlc)
            {
                time = TUNING.INDUSTRIAL.RECIPES.STANDARD_FABRICATION_TIME * UpgradeTime,
                description = string.Format(STRINGS.BUILDINGS.PREFABS.ADVANCEDCRAFTINGTABLE.GENERIC_RECIPE_DESCRIPTION, from, spec.Name) + "\n\n" + FlydoContent.ResearchLine(spec.Base),
                nameDisplay = ComplexRecipe.RecipeNameDisplay.Result,
                fabricators = new List<Tag> { fabricator },
                requiredTech = FlydoContent.TechFor(spec.Base),
                sortOrder = order,
            };
        }

        // Recipes are built before entity prefabs exist, so item names come from the string tables.
        private static string NameOf(Tag tag)
        {
            if (tag == PowerStationToolsConfig.tag)
                return STRINGS.UI.StripLinkFormatting(STRINGS.ITEMS.INDUSTRIAL_PRODUCTS.POWER_STATION_TOOLS.NAME);
            if (tag.Name.StartsWith("Booster_"))
                return STRINGS.UI.StripLinkFormatting(Strings.Get("STRINGS.ITEMS.BIONIC_BOOSTERS." + tag.Name.ToUpperInvariant() + ".NAME"));
            return tag.ProperNameStripLink();
        }

        // The recipe screen looks sprites up by tag name; a base tag has no prefab of its own.
        private static void RegisterIngredientSprite(Tag tag, Tag prefabTag)
        {
            GameObject prefab = Assets.TryGetPrefab(prefabTag);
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
            prefab.AddOrGetDef<FlydoRescueMonitor.Def>().Kind = FlydoBase.Battery;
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
