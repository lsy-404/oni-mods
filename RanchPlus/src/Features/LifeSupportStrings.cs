namespace RanchPlus
{
    [StringsProvider]
    internal static class LifeSupportStrings
    {
        public static void Define(System.Action<string, string> add)
        {
            string prefix = "STRINGS.BUILDINGS.PREFABS." + LifeSupportConfig.ID.ToUpperInvariant();
            add(prefix + ".NAME", ModStrings.Link("Vital Signs Sustainer", LifeSupportConfig.ID));
            add(prefix + ".DESC", "Whatever the thermometer says, nobody in range is going anywhere.");
            add(prefix + ".EFFECT", "Protects " + ModStrings.Link("Plants", "PLANTS") + ", " + ModStrings.Link("Critters", "CREATURES") + " and Duplicants in range from lethal " + ModStrings.Link("Temperature", "HEAT") + " damage and slowly restores their " + ModStrings.Link("Health", "HEALTH") + ". Attacks and drowning are not prevented.\n\n"
                + "Gradually brings body temperatures back into a comfortable range, moving the " + ModStrings.Link("Heat", "HEAT") + " into or out of the " + ModStrings.Link("Liquid", "ELEMENTSLIQUID") + " or " + ModStrings.Link("Gas", "ELEMENTSGAS") + " piped through it, or the building itself when nothing flows.\n\n"
                + "Range is measured from the building's edges and blocked by walls. In Space Mode, covers the whole room at a higher " + ModStrings.Link("Power", "POWER") + " cost.");

            add("STRINGS.RANCHPLUS.LIFESUPPORT.STATUS", "Sustaining: {0} ({1}, Heat {2})");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.STATUS_TOOLTIP", "Everything in range is protected from lethal temperature damage\n\nPower consumption rises with the number of sustained entities");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.STABILIZED", "Vital Signs Stabilized");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.STABILIZED_TOOLTIP", "A Vital Signs Sustainer is keeping this alive\n\nIt slowly regains health and takes no lethal temperature damage");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.STABILIZED_STATUS_TOOLTIP", "Protected from lethal temperature damage by a Vital Signs Sustainer\n\nRegains <b>{0}</b> HP per cycle");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_SELF", "via Building");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_NONE", "Idle");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_LIQUID", "via Liquid");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_GAS", "via Gas");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.SPACEMODE_TOOLTIP", "Sustain everything in this room instead of within range\n\nTotal power consumption is increased");

            ModStrings.Logic(add, "LIFESUPPORT", "Sustaining/Idle", "while sustaining at least one entity");

            add("STRINGS.RANCHPLUS.OPTIONS.CAT_LIFESUPPORT", "Vital Signs Sustainer");
            Option(add, "LIFE_PREVENT_LETHAL", "Prevent lethal temperature damage", "Sustained plants, critters and Duplicants take no damage from deadly temperatures.");
            Option(add, "LIFE_RADIUS", "Range (tiles)", "Reach in Standard Mode, measured from the building's edges. Blocked by walls.");
            Option(add, "LIFE_WATTS", "Power per entity (W)", "Power consumed for each sustained entity, in addition to standby power.");
            Option(add, "LIFE_HEAL", "Health per cycle", "Health restored per cycle by Vital Signs Stabilized.");
            Option(add, "LIFE_TEMP_RATE", "Temperature adjustment rate (K/s)", "Largest body temperature change applied to each entity per second.");
            Option(add, "LIFE_MARGIN", "Comfort margin (K)", "The livable temperature range is narrowed by this much on each side to form the target range.");
        }

        private static void Option(System.Action<string, string> add, string key, string name, string tooltip)
        {
            add("STRINGS.RANCHPLUS.OPTIONS." + key + ".NAME", name);
            add("STRINGS.RANCHPLUS.OPTIONS." + key + ".TOOLTIP", tooltip);
        }
    }
}
