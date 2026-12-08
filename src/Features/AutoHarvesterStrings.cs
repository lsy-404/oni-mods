namespace RanchPlus
{
    [StringsProvider]
    internal static class AutoHarvesterStrings
    {
        public static void Define(System.Action<string, string> add)
        {
            string id = AutoHarvesterConfig.ID;
            string prefix = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            add(prefix + ".NAME", ModStrings.Link("Auto Harvester", id));
            add(prefix + ".DESC", "An auto harvester's range can be viewed at any time by selecting the building.");
            add(prefix + ".EFFECT", "Harvests " + ModStrings.Link("Plants", "PLANTS") + " in range that are ready and marked for harvest.\n\n"
                + "Reaches through walls. " + ModStrings.Link("Power", "POWER") + " use rises with distance and with every tile in the way.\n\n"
                + "Produce is sealed and refrigerated in internal storage and sent out through a " + ModStrings.Link("Conveyor Rail", "SOLIDCONDUIT") + " when one is connected. Produce drops on the floor when storage is full.");

            add("STRINGS.RANCHPLUS.HARVESTER.WORKING", "Harvesting {0}: {1} W");
            add("STRINGS.RANCHPLUS.HARVESTER.WORKING_TOOLTIP", "Power use rises with distance and with every tile between the building and the plant");
            add("STRINGS.RANCHPLUS.HARVESTER.FULL", "Storage Full");
            add("STRINGS.RANCHPLUS.HARVESTER.FULL_TOOLTIP", "Produce drops on the floor until storage is emptied");

            ModStrings.Logic(add, "HARVESTER_FULL", "Full/Not Full", "when internal storage is full");

            add("STRINGS.RANCHPLUS.OPTIONS.CAT_HARVESTER", "Auto Harvester");
            Option(add, "HARV_TIME", "Harvesting time (s)", "Time needed to harvest one plant.");
            Option(add, "HARV_RANGE", "Range (tiles)", "Reach in every direction. A range of 10 covers a 21x21 area.");
            Option(add, "HARV_BASE_WATTS", "Base harvesting power (W)", "Harvesting power within the base distance.");
            Option(add, "HARV_BASE_DISTANCE", "Base distance (tiles)", "Distance covered by the base power, and the length of each further step.");
            Option(add, "HARV_STEP_WATTS", "Power per step (W)", "Extra power for each further step of distance.");
            Option(add, "HARV_FARM_TILE_WATTS", "Power per Farm Tile in the way (W)", "Extra power for each Farm Tile between the building and the plant.");
            Option(add, "HARV_SOLID_TILE_WATTS", "Power per solid tile in the way (W)", "Extra power for each other solid tile between the building and the plant.");
            Option(add, "HARV_STORAGE", "Capacity (kg)", "Capacity of the refrigerated internal storage.");
            Option(add, "HARV_COOLING_WATTS", "Refrigeration power, cooling (W)", "Power consumed while stored produce is being cooled. The Refrigerator uses 120 W.");
            Option(add, "HARV_STEADY_WATTS", "Refrigeration power, steady (W)", "Power consumed once stored produce is cold or storage is empty. The Refrigerator uses 20 W.");
        }

        private static void Option(System.Action<string, string> add, string key, string name, string tooltip)
        {
            add("STRINGS.RANCHPLUS.OPTIONS." + key + ".NAME", name);
            add("STRINGS.RANCHPLUS.OPTIONS." + key + ".TOOLTIP", tooltip);
        }
    }
}
