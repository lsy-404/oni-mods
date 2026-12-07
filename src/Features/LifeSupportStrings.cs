namespace RanchPlus
{
    [StringsProvider]
    internal static class LifeSupportStrings
    {
        public static void Define(System.Action<string, string> add)
        {
            string prefix = "STRINGS.BUILDINGS.PREFABS." + LifeSupportConfig.ID.ToUpperInvariant();
            add(prefix + ".NAME", STRINGS.UI.FormatAsLink("Vital Signs Sustainer", LifeSupportConfig.ID));
            add(prefix + ".DESC", "Keeps nearby plants, critters and Duplicants alive through temperature extremes.");
            add(prefix + ".EFFECT", "Plants, critters and Duplicants within 10 tiles of the building edges (measured like the auto-sweeper, blocked by walls) take no lethal temperature damage, plants included, and gain Vital Signs Stabilized (+25 HP per cycle). Entities outside their comfort range (livable range shrunk on each side) are slowly nudged back toward it, the heat being moved into or out of the liquid (preferred) or gas passing through, or the building itself when nothing flows. Space mode covers the whole room at higher power.");

            add("STRINGS.RANCHPLUS.LIFESUPPORT.STATUS", "Sustaining {0} ({1}), heat {2}");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.STATUS_TOOLTIP", "Entities in reach take no lethal temperature damage. Power grows with the number of sustained entities.");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.STABILIZED", "Vital Signs Stabilized");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.STABILIZED_TOOLTIP", "Kept alive by a Vital Signs Sustainer: slowly regains health and takes no lethal temperature damage.");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.STABILIZED_STATUS_TOOLTIP", "A Vital Signs Sustainer protects this from lethal temperature damage and restores {0} HP per cycle.");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_SELF", "via building");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_NONE", "idle");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_LIQUID", "via liquid");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.VIA_GAS", "via gas");
            add("STRINGS.RANCHPLUS.LIFESUPPORT.SPACEMODE_TOOLTIP", "Sustain everything in this room instead of within the radius. Total power is multiplied.");

            add("STRINGS.RANCHPLUS.LOGIC.LIFESUPPORT.DESC", "Sustaining status");
            add("STRINGS.RANCHPLUS.LOGIC.LIFESUPPORT.ACTIVE", "Green when at least one entity is being sustained");
            add("STRINGS.RANCHPLUS.LOGIC.LIFESUPPORT.INACTIVE", "Red when nothing is being sustained");

            add("STRINGS.RANCHPLUS.OPTIONS.CAT_LIFESUPPORT", "Vital Signs Sustainer");
            Option(add, "LIFE_RADIUS", "Sustainer range (tiles)", "Reach in standard mode from the edges of the building, measured like the auto-sweeper and blocked by walls.");
            Option(add, "LIFE_WATTS", "Sustainer W per entity", "Power per sustained entity on top of the standby penalty.");
            Option(add, "LIFE_HEAL", "Heal per cycle", "Hit points restored per cycle by Vital Signs Stabilized.");
            Option(add, "LIFE_TEMP_RATE", "Temperature adjust rate (K/s)", "Largest temperature change per second applied to each entity; needs flowing fluid.");
            Option(add, "LIFE_MARGIN", "Comfort margin (K)", "The livable range is shrunk by this much on each side to form the target band.");
        }

        private static void Option(System.Action<string, string> add, string key, string name, string tooltip)
        {
            add("STRINGS.RANCHPLUS.OPTIONS." + key + ".NAME", name);
            add("STRINGS.RANCHPLUS.OPTIONS." + key + ".TOOLTIP", tooltip);
        }
    }
}
