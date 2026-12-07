namespace RanchPlus
{
    [StringsProvider]
    internal static class AutoHarvesterStrings
    {
        public static void Define(System.Action<string, string> add)
        {
            string id = AutoHarvesterConfig.ID;
            string prefix = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            add(prefix + ".NAME", STRINGS.UI.FormatAsLink("Auto Harvester", id));
            add(prefix + ".DESC", "Harvests ripe plants through walls and keeps the produce chilled.");
            add(prefix + ".EFFECT", "Harvests plants in range that are marked for harvest, ignoring walls, and stores the produce in a refrigerated, airtight storage that empties onto a solid conveyor rail. When the storage is full the produce is dropped on the floor. Harvest power grows with distance and with tiles in the way; refrigeration draws power while the storage holds produce.");

            add("STRINGS.RANCHPLUS.HARVESTER.WORKING", "Harvesting {0} ({1} W)");
            add("STRINGS.RANCHPLUS.HARVESTER.WORKING_TOOLTIP", "Base power within the base distance, extra power per further step and per tile in the way.");
            add("STRINGS.RANCHPLUS.HARVESTER.FULL", "Storage full");
            add("STRINGS.RANCHPLUS.HARVESTER.FULL_TOOLTIP", "Produce is dropped on the floor until the storage is emptied.");

            add("STRINGS.RANCHPLUS.LOGIC.HARVESTER_FULL.DESC", "Storage status");
            add("STRINGS.RANCHPLUS.LOGIC.HARVESTER_FULL.ACTIVE", "Sends a green signal while the internal storage is full");
            add("STRINGS.RANCHPLUS.LOGIC.HARVESTER_FULL.INACTIVE", "Otherwise sends a red signal");

            const string p = "STRINGS.RANCHPLUS.OPTIONS.";
            add(p + "CAT_HARVESTER", "Auto Harvester");
            Option(add, p, "HARV_TIME", "Harvest time (s)", "Seconds to harvest one plant.");
            Option(add, p, "HARV_RANGE", "Range (tiles)", "Harvest reach in every direction; 10 means a 21x21 area.");
            Option(add, p, "HARV_BASE_WATTS", "Harvest base W", "Harvesting power within the base distance.");
            Option(add, p, "HARV_BASE_DISTANCE", "Base distance (tiles)", "Distance covered by the base power, and the size of each further step.");
            Option(add, p, "HARV_STEP_WATTS", "W per further step", "Extra power per further step of distance.");
            Option(add, p, "HARV_FARM_TILE_WATTS", "W per farm tile in the way", "Extra power for each farm tile between the machine and the plant.");
            Option(add, p, "HARV_SOLID_TILE_WATTS", "W per solid tile in the way", "Extra power for each other solid tile between the machine and the plant.");
            Option(add, p, "HARV_STORAGE", "Harvester storage (kg)", "Capacity of the internal refrigerated storage.");
            Option(add, p, "HARV_COOLING_WATTS", "Refrigeration W (cooling)", "Power while stored produce is being cooled (Refrigerator: 120 W).");
            Option(add, p, "HARV_STEADY_WATTS", "Refrigeration W (steady)", "Power while stored produce is already cold (Refrigerator: 20 W).");
        }

        private static void Option(System.Action<string, string> add, string prefix, string key, string name, string tooltip)
        {
            add(prefix + key + ".NAME", name);
            add(prefix + key + ".TOOLTIP", tooltip);
        }
    }
}
