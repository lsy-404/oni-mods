namespace RanchPlus
{
    [StringsProvider]
    internal static class AdvancedIncubatorStrings
    {
        public static void Define(System.Action<string, string> add)
        {
            string prefix = "STRINGS.BUILDINGS.PREFABS." + AdvancedIncubatorConfig.ID.ToUpperInvariant();
            string critter = ModStrings.Link("Critter", "CREATURES");
            add(prefix + ".NAME", ModStrings.Link("Advanced Incubator", AdvancedIncubatorConfig.ID));
            add(prefix + ".DESC", "A whole clutch of eggs, kept warm without a single lullaby.");
            add(prefix + ".EFFECT", "Incubates several " + critter + " eggs at once until ready to hatch, with the effect of a lullaby always applied.\n\n"
                + "Eggs waiting for a free slot are kept without losing viability. Eggs inside do not count toward " + critter + " space and are not guarded by adults.\n\n"
                + "Accepts eggs by Duplicant delivery or " + ModStrings.Link("Conveyor Rail", "SOLIDCONDUIT") + ". In Space Mode, collects eggs from this room, or from this pond while submerged.");

            add("STRINGS.RANCHPLUS.INCUBATOR.STATUS", "Incubating: {0} / {1}, {2} Waiting ({3}, {4})");
            add("STRINGS.RANCHPLUS.INCUBATOR.STATUS_TOOLTIP", "Eggs being incubated:");
            add("STRINGS.RANCHPLUS.INCUBATOR.NO_FILTER", "No Egg Type Selected");
            add("STRINGS.RANCHPLUS.INCUBATOR.NO_FILTER_TOOLTIP", "Select egg types in the filter so Duplicants deliver them and Space Mode collects them\n\nThe Conveyor Rail input accepts any egg");
            add("STRINGS.RANCHPLUS.INCUBATOR.STASIS", "Preserved in Incubator");
            add("STRINGS.RANCHPLUS.INCUBATOR.STASIS_TOOLTIP", "This egg is waiting for a free incubation slot\n\nIts viability will not decrease");
            add("STRINGS.RANCHPLUS.INCUBATOR.MODE_ROOM", "Room");
            add("STRINGS.RANCHPLUS.INCUBATOR.MODE_WATER", "Pond");
            add("STRINGS.RANCHPLUS.INCUBATOR.SLIDER_TITLE", "Eggs Incubated at Once");
            add("STRINGS.RANCHPLUS.INCUBATOR.SLIDER_TOOLTIP", "Up to <b>{0}</b> eggs are incubated at the same time\n\nOther stored eggs wait without losing viability");
            add("STRINGS.RANCHPLUS.INCUBATOR.SPACEMODE_TOOLTIP", "Collect eggs matching the filter from this room, or from this pond while submerged, until storage is full\n\nTotal power consumption is increased");

            ModStrings.Logic(add, "INCUBATOR", "Slot Available", "while at least one incubation slot is free");

            add("STRINGS.RANCHPLUS.OPTIONS.CAT_INCUBATOR", "Advanced Incubator");
            Option(add, "INCUBATOR_LULLABY", "Permanent lullaby", "Incubating eggs always have the lullaby effect, as if a Duplicant had sung to them.");
            Option(add, "INCUBATOR_STASIS", "Waiting eggs keep viability", "Eggs waiting for a free incubation slot lose no viability.");
            Option(add, "INCUBATOR_HIDE_EGGS", "Hide stored eggs from critters", "Stored eggs do not count toward critter space and are not guarded by adult critters.");
            Option(add, "INCUBATOR_MAX_EGGS", "Incubation slots", "Maximum value of the Eggs Incubated at Once slider.");
            Option(add, "INCUBATOR_STORAGE", "Egg capacity (kg)", "Egg storage of the Advanced Incubator, including eggs waiting for a slot.");
            Option(add, "INCUBATOR_WATTS_PER_EGG", "Power per egg (W)", "Power consumed for each egg being incubated, in addition to standby power. The Incubator uses 240 W.");
        }

        private static void Option(System.Action<string, string> add, string key, string name, string tooltip)
        {
            add("STRINGS.RANCHPLUS.OPTIONS." + key + ".NAME", name);
            add("STRINGS.RANCHPLUS.OPTIONS." + key + ".TOOLTIP", tooltip);
        }
    }
}
