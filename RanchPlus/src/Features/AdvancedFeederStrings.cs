namespace RanchPlus
{
    [StringsProvider]
    internal static class AdvancedFeederStrings
    {
        public static void Define(System.Action<string, string> add)
        {
            string critters = ModStrings.Link("Critters", "CREATURES");
            string tail = "\n\nAccepts food by " + ModStrings.Link("Conveyor Rail", "SOLIDCONDUIT") + ". Stored food is sealed, kept from spoiling and refrigerated like a " + ModStrings.Link("Refrigerator", "REFRIGERATOR") + " while powered.";
            Building(add, AdvancedCreatureFeederConfig.ID, "Advanced Critter Feeder",
                "Even tame critters appreciate a fresh meal.",
                "Automatically dispenses food for hungry " + critters + "." + tail);
            Building(add, AdvancedFishFeederConfig.ID, "Advanced Fish Feeder",
                "Build this feeder above a body of water to feed and tame the fish within.",
                "Automatically dispenses stored " + ModStrings.Link("Critter", "CREATURES") + " food into the area below." + tail);

            ModStrings.Logic(add, "FEEDER_LOW", "Food Low", "when stored food falls below the threshold");

            add("STRINGS.RANCHPLUS.OPTIONS.CAT_FEEDER", "Advanced Feeders");
            Option(add, "FEEDER_PRESERVE", "Food never spoils", "Stored food does not rot. When off, it spoils as usual unless kept cold by refrigeration.");
            Option(add, "FEEDER_CRITTER_STORAGE", "Critter feeder capacity (kg)", "Food capacity of the Advanced Critter Feeder.");
            Option(add, "FEEDER_FISH_STORAGE", "Fish feeder capacity (kg)", "Food capacity of the Advanced Fish Feeder.");
            Option(add, "FEEDER_COOLING_WATTS", "Refrigeration power, cooling (W)", "Power consumed while stored food is being cooled, in addition to standby power. The Refrigerator uses 120 W.");
            Option(add, "FEEDER_STEADY_WATTS", "Refrigeration power, steady (W)", "Power consumed once stored food is cold or the feeder is empty, in addition to standby power. The Refrigerator uses 20 W.");
            Option(add, "FEEDER_LOW_PERCENT", "Food low threshold (%)", "The automation output turns on when stored food falls below this share of the capacity.");
        }

        private static void Building(System.Action<string, string> add, string id, string name, string desc, string effect)
        {
            string prefix = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            add(prefix + ".NAME", ModStrings.Link(name, id));
            add(prefix + ".DESC", desc);
            add(prefix + ".EFFECT", effect);
        }

        private static void Option(System.Action<string, string> add, string key, string name, string tooltip)
        {
            add("STRINGS.RANCHPLUS.OPTIONS." + key + ".NAME", name);
            add("STRINGS.RANCHPLUS.OPTIONS." + key + ".TOOLTIP", tooltip);
        }
    }
}
