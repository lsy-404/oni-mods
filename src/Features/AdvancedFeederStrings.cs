namespace RanchPlus
{
    [StringsProvider]
    internal static class AdvancedFeederStrings
    {
        public static void Define(System.Action<string, string> add)
        {
            const string effect = "Works as the original feeder: critters eat from it. Also accepts solid conveyor rails, keeps its food refrigerated, preserved and sealed, and cannot be entered by gases. Draws a standby penalty plus a Refrigerator's power while enabled. Logic output is active when the stored food runs low.";
            Building(add, AdvancedCreatureFeederConfig.ID, "Advanced Critter Feeder", "A critter feeder with conveyor input and a built-in refrigerator.", effect);
            Building(add, AdvancedFishFeederConfig.ID, "Advanced Fish Feeder", "A fish feeder with conveyor input and a built-in refrigerator.", effect);

            add("STRINGS.RANCHPLUS.LOGIC.FEEDER_LOW.DESC", "Food level");
            add("STRINGS.RANCHPLUS.LOGIC.FEEDER_LOW.ACTIVE", "Sends a green signal while the stored food is low");
            add("STRINGS.RANCHPLUS.LOGIC.FEEDER_LOW.INACTIVE", "Sends a red signal otherwise");

            add("STRINGS.RANCHPLUS.OPTIONS.CAT_FEEDER", "Advanced Feeders");
            add("STRINGS.RANCHPLUS.OPTIONS.FEEDER_CRITTER_STORAGE.NAME", "Critter feeder capacity (kg)");
            add("STRINGS.RANCHPLUS.OPTIONS.FEEDER_CRITTER_STORAGE.TOOLTIP", "Food capacity of the Advanced Critter Feeder.");
            add("STRINGS.RANCHPLUS.OPTIONS.FEEDER_FISH_STORAGE.NAME", "Fish feeder capacity (kg)");
            add("STRINGS.RANCHPLUS.OPTIONS.FEEDER_FISH_STORAGE.TOOLTIP", "Food capacity of the Advanced Fish Feeder.");
            add("STRINGS.RANCHPLUS.OPTIONS.FEEDER_FRIDGE_WATTS.NAME", "Fridge power (W)");
            add("STRINGS.RANCHPLUS.OPTIONS.FEEDER_FRIDGE_WATTS.TOOLTIP", "Power drawn for refrigeration while enabled, on top of the standby power.");
            add("STRINGS.RANCHPLUS.OPTIONS.FEEDER_LOW_PERCENT.NAME", "Low food threshold (%)");
            add("STRINGS.RANCHPLUS.OPTIONS.FEEDER_LOW_PERCENT.TOOLTIP", "The logic output turns on when the stored food falls below this share of the capacity.");
        }

        private static void Building(System.Action<string, string> add, string id, string name, string desc, string effect)
        {
            string prefix = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            add(prefix + ".NAME", STRINGS.UI.FormatAsLink(name, id));
            add(prefix + ".DESC", desc);
            add(prefix + ".EFFECT", effect);
        }
    }
}
