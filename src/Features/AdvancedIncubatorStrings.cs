namespace RanchPlus
{
    [StringsProvider]
    internal static class AdvancedIncubatorStrings
    {
        public static void Define(System.Action<string, string> add)
        {
            string prefix = "STRINGS.BUILDINGS.PREFABS." + AdvancedIncubatorConfig.ID.ToUpperInvariant();
            add(prefix + ".NAME", STRINGS.UI.FormatAsLink("Advanced Incubator", AdvancedIncubatorConfig.ID));
            add(prefix + ".DESC", "Incubates many eggs at once without a duplicant singing to them.");
            add(prefix + ".EFFECT", "Holds several eggs and gives each the original incubator's song bonus automatically. Eggs arrive by duplicant delivery (egg filter) or any egg by solid conveyor rail. Eggs inside do not count toward critter space and are not guarded by nearby adults. Space mode collects filtered eggs lying anywhere in the room or pond, submerged ones included. Draws a standby penalty plus the original incubator's power for each incubating egg. Logic output is on while an egg slot is free.");

            add("STRINGS.RANCHPLUS.INCUBATOR.STATUS", "Eggs: {0} / {1} (progress {2})");
            add("STRINGS.RANCHPLUS.INCUBATOR.STATUS_TOOLTIP", "Eggs incubating inside:");
            add("STRINGS.RANCHPLUS.INCUBATOR.NO_FILTER", "No egg type selected");
            add("STRINGS.RANCHPLUS.INCUBATOR.NO_FILTER_TOOLTIP", "Select egg types in the filter so duplicants deliver them and space mode collects them. The conveyor input accepts any egg.");
            add("STRINGS.RANCHPLUS.INCUBATOR.SLIDER_TITLE", "Eggs to incubate");
            add("STRINGS.RANCHPLUS.INCUBATOR.SLIDER_TOOLTIP", "Hold up to {0} eggs at once.");
            add("STRINGS.RANCHPLUS.INCUBATOR.SPACEMODE_TOOLTIP", "Collect eggs matching the filter from anywhere in this room or pond, submerged ones included, until every slot is full. Total power is multiplied.");

            add("STRINGS.RANCHPLUS.LOGIC.INCUBATOR.DESC", "Free egg slot");
            add("STRINGS.RANCHPLUS.LOGIC.INCUBATOR.ACTIVE", "Green Signal while at least one egg slot is free");
            add("STRINGS.RANCHPLUS.LOGIC.INCUBATOR.INACTIVE", "Red Signal while every slot is full or the building is off");

            add("STRINGS.RANCHPLUS.OPTIONS.CAT_INCUBATOR", "Advanced Incubator");
            add("STRINGS.RANCHPLUS.OPTIONS.INCUBATOR_MAX_EGGS.NAME", "Incubator egg slots");
            add("STRINGS.RANCHPLUS.OPTIONS.INCUBATOR_MAX_EGGS.TOOLTIP", "Upper limit of the egg count slider on each Advanced Incubator.");
            add("STRINGS.RANCHPLUS.OPTIONS.INCUBATOR_WATTS_PER_EGG.NAME", "Incubator W per egg");
            add("STRINGS.RANCHPLUS.OPTIONS.INCUBATOR_WATTS_PER_EGG.TOOLTIP", "Power per incubating egg (original incubator: 240 W), on top of the standby power.");
        }
    }
}
