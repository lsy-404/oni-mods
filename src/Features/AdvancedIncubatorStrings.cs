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

            add("STRINGS.RANCHPLUS.INCUBATOR.STATUS", "Incubating {0} / {1}, waiting {2} (progress {3}, {4})");
            add("STRINGS.RANCHPLUS.INCUBATOR.STATUS_TOOLTIP", "Eggs in incubating slots:");
            add("STRINGS.RANCHPLUS.INCUBATOR.NO_FILTER", "No egg type selected");
            add("STRINGS.RANCHPLUS.INCUBATOR.NO_FILTER_TOOLTIP", "Select egg types in the filter so duplicants deliver them and space mode collects them. The conveyor input accepts any egg.");
            add("STRINGS.RANCHPLUS.INCUBATOR.STASIS", "Kept in incubator");
            add("STRINGS.RANCHPLUS.INCUBATOR.STASIS_TOOLTIP", "Waiting for a free incubating slot; viability does not drop.");
            add("STRINGS.RANCHPLUS.INCUBATOR.MODE_ROOM", "room");
            add("STRINGS.RANCHPLUS.INCUBATOR.MODE_WATER", "water");
            add("STRINGS.RANCHPLUS.INCUBATOR.SLIDER_TITLE", "Eggs to incubate");
            add("STRINGS.RANCHPLUS.INCUBATOR.SLIDER_TOOLTIP", "Incubate up to {0} eggs at once. Other stored eggs wait without losing viability.");
            add("STRINGS.RANCHPLUS.INCUBATOR.SPACEMODE_TOOLTIP", "Collect eggs matching the filter from this room, or from this pond while the incubator is submerged, until storage is full. Total power is multiplied.");

            add("STRINGS.RANCHPLUS.LOGIC.INCUBATOR.DESC", "Free egg slot");
            add("STRINGS.RANCHPLUS.LOGIC.INCUBATOR.ACTIVE", "Green Signal while at least one incubating slot is free");
            add("STRINGS.RANCHPLUS.LOGIC.INCUBATOR.INACTIVE", "Red Signal while every slot is full or the building is off");

            add("STRINGS.RANCHPLUS.OPTIONS.CAT_INCUBATOR", "Advanced Incubator");
            add("STRINGS.RANCHPLUS.OPTIONS.INCUBATOR_MAX_EGGS.NAME", "Incubator egg slots");
            add("STRINGS.RANCHPLUS.OPTIONS.INCUBATOR_MAX_EGGS.TOOLTIP", "Upper limit of the egg count slider on each Advanced Incubator.");
            add("STRINGS.RANCHPLUS.OPTIONS.INCUBATOR_STORAGE.NAME", "Incubator storage (kg)");
            add("STRINGS.RANCHPLUS.OPTIONS.INCUBATOR_STORAGE.TOOLTIP", "Egg storage of the Advanced Incubator, including eggs waiting for a slot.");
            add("STRINGS.RANCHPLUS.OPTIONS.INCUBATOR_WATTS_PER_EGG.NAME", "Incubator W per egg");
            add("STRINGS.RANCHPLUS.OPTIONS.INCUBATOR_WATTS_PER_EGG.TOOLTIP", "Power per incubating egg (original incubator: 240 W), on top of the standby power.");
        }
    }
}
