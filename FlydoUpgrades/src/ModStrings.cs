using System.Collections.Generic;
using System.IO;

namespace FlydoUpgrades
{
    internal static class ModStrings
    {
        public static string ModPath;

        private static readonly List<KeyValuePair<string, string>> Defaults = new List<KeyValuePair<string, string>>();

        public static string Get(string key) => Strings.Get(key).String;

        public static string Link(string text, string id) => STRINGS.UI.FormatAsLink(text, id);

        public static void Register()
        {
            Defaults.Clear();
            DefineFlydos();
            DefineCatalog();
            DefineStations();
            DefinePreference();
            DefineOptions();
            DefineMaterials();

            Dictionary<string, string> translated = LoadTranslation();
            foreach (var pair in Defaults)
            {
                string value = translated != null && translated.TryGetValue(pair.Key, out string t) && !string.IsNullOrEmpty(t) ? t : pair.Value;
                Strings.Add(pair.Key, value);
            }
        }

        private static Dictionary<string, string> LoadTranslation()
        {
            var locale = Localization.GetLocale();
            if (locale == null || string.IsNullOrEmpty(locale.Code) || string.IsNullOrEmpty(ModPath))
                return null;
            string dir = Path.Combine(ModPath, "translations");
            foreach (string candidate in new[] { locale.Code, locale.Code.Split('_')[0] })
            {
                string file = Path.Combine(dir, candidate + ".po");
                if (!File.Exists(file))
                    continue;
                var result = new Dictionary<string, string>();
                foreach (var pair in Localization.LoadStringsFile(file, false))
                    result[pair.Key] = pair.Value;
                return result;
            }
            return null;
        }

        private static void Add(string key, string value) => Defaults.Add(new KeyValuePair<string, string>(key, value));


        private static void DefineCatalog()
        {
            string flydo = Link("Flydo", "FETCHDRONE");
            Add("STRINGS.FLYDOUPGRADES.SANDBOX.FLYDO", "Flydo");

            Add("STRINGS.FLYDOUPGRADES.CODEX.FROM_MOD", "From the mod: Flydo Upgrades");
            Add("STRINGS.FLYDOUPGRADES.CODEX.STATS", "Stats");
            Add("STRINGS.FLYDOUPGRADES.CODEX.CARRY", "Carries up to {0} per trip");
            Add("STRINGS.FLYDOUPGRADES.CODEX.SPEED", "Flight speed: {0} tiles/s");
            Add("STRINGS.FLYDOUPGRADES.CODEX.LIQUID_SPEED", "Speed in liquid: {0} tiles/s");
            Add("STRINGS.FLYDOUPGRADES.CODEX.DIG", "Digging skill {0}, ore bin {1}");
            Add("STRINGS.FLYDOUPGRADES.CODEX.POWER_BATTERY", "Runs on " + Link("Power Banks", "ELECTROBANK") + ", drawing {0}");
            Add("STRINGS.FLYDOUPGRADES.CODEX.POWER_FUEL", "Fuel tank {0}, burns {1} per cycle at efficiency 1.0, exhaust tank {2}");
            Add("STRINGS.FLYDOUPGRADES.CODEX.POWER_RADBOLT", "Stores up to {0} radbolts, using {1} per cycle");
            Add("STRINGS.FLYDOUPGRADES.CODEX.NO_HAULING", "Takes no delivery errands");
            Add("STRINGS.FLYDOUPGRADES.CODEX.RECIPE", "Recipe");
            Add("STRINGS.FLYDOUPGRADES.CODEX.RESEARCH", "Unlocked by research: {0}");

            Add("STRINGS.FLYDOUPGRADES.CODEX.BATTERY.TITLE", "Battery Flydos");
            Add("STRINGS.FLYDOUPGRADES.CODEX.BATTERY.DESC", "The " + flydo + " runs on " + Link("Power Banks", "ELECTROBANK") + ". These are its upgraded versions.");
            Add("STRINGS.FLYDOUPGRADES.CODEX.FUEL.TITLE", "Fuel Flydos");
            Add("STRINGS.FLYDOUPGRADES.CODEX.FUEL.DESC", "Flydos that burn liquid fuel, refuelling at a " + Link("Refuelling Station", RefuelStationConfig.ID) + ", in their plain form and with each upgrade.");
            Add("STRINGS.FLYDOUPGRADES.CODEX.RADBOLT.TITLE", "Radbolt Flydos");
            Add("STRINGS.FLYDOUPGRADES.CODEX.RADBOLT.DESC", "Flydos that run on radbolts, recharging at a " + Link("Radbolt Charging Station", RadboltStationConfig.ID) + ", in their plain form and with each upgrade.");
        }

        private static void DefineFlydos()
        {
            Add("STRINGS.FLYDOUPGRADES.BASE_BATTERY", "Battery Flydo");
            Add("STRINGS.FLYDOUPGRADES.BASE_FUEL", "Fuel Flydo");
            Add("STRINGS.FLYDOUPGRADES.BASE_RADBOLT", "Radbolt Flydo");

            string flydo = Link("Flydo", "FETCHDRONE");
            string liquid = Link("Liquid", "ELEMENTSLIQUID");
            string fuelNote = "\n\nBurns liquid fuel instead of power banks, and refuels at a " + Link("Refuelling Station", RefuelStationConfig.ID) + ".";
            string radboltNote = "\n\nRuns on radbolts instead of power banks, and recharges at a " + Link("Radbolt Charging Station", RadboltStationConfig.ID) + ".";

            Add("STRINGS.FLYDOUPGRADES.FUEL.NAME", Link("Fuel Flydo", "FETCHDRONE"));
            Add("STRINGS.FLYDOUPGRADES.FUEL.DESC", "A " + flydo + " that burns liquid fuel instead of power banks.\n\nBurning fills its exhaust tank with " + Link("Carbon Dioxide", "CARBONDIOXIDE") + " and " + Link("Water", "WATER")
                + ". A " + Link("Refuelling Station", RefuelStationConfig.ID) + " tops up the fuel and empties the exhaust.");

            Add("STRINGS.FLYDOUPGRADES.RADBOLT.NAME", Link("Radbolt Flydo", "FETCHDRONE"));
            Add("STRINGS.FLYDOUPGRADES.RADBOLT.DESC", "A " + flydo + " that runs on radbolts instead of power banks.\n\nIt drains its stored radbolts over time and flies to a " + Link("Radbolt Charging Station", RadboltStationConfig.ID) + " to fill up again.");

            Upgrade("WATERPROOF", "Waterproof", "A " + flydo + " built for underwater work: fully sealed in rubber, with extra thrusters for moving through " + liquid + ".\n\nDoes not drown, and moves twice as fast while submerged in " + liquid + ".\n\nPrefers errands that start or end in " + liquid + ".", fuelNote, radboltNote);
            Upgrade("HEAVY", "Heavy-Load", "A " + flydo + " with a steel-reinforced frame and larger grippers.\n\nCarries several times as much per trip, but flies slower.\n\nPrefers large deliveries.", fuelNote, radboltNote);
            Upgrade("FAST", "High-Speed", "A " + flydo + " with a lightweight metal frame and boosted rotors.\n\nFlies much faster, but carries less per trip.\n\nPrefers small jobs.", fuelNote, radboltNote);
            Upgrade("INSULATED", "Insulated", "A " + flydo + " wrapped in " + Link("Reed Fiber", "BASICFABRIC") + " insulation.\n\nWhat it carries is insulated, and the Flydo itself barely exchanges heat with its surroundings, so it neither warms nor cools them. Does not drown or take damage while submerged in " + liquid + ", but is no faster there.\n\nPrefers very hot and very cold items.", fuelNote, radboltNote);
            Upgrade("ARMOURED", "Armoured", "A " + flydo + " plated with steel or a hardened alloy.\n\nMeteor impacts only knock it down for a few seconds instead of damaging it, and it can dig tiles that need no digging skill.\n\nPrefers digging and errands under an open sky.", fuelNote, radboltNote);
            Upgrade("DIGGER", "Digging", "A " + flydo + " fitted with a hardened mining laser and a large ore bin.\n\nDigs fast and can dig every material a fully trained Duplicant can, but flies slower. Dug ore goes straight into its sealed, insulated bin instead of onto the floor, so ice does not melt and sublimating ores do not off-gas; only its own digging fills the bin. It takes no delivery errands, so Duplicants or other Flydos move the ore into storage bins. Once the bin is full, ore drops as usual.\n\nPrefers digging.", fuelNote, radboltNote);

            Add("STRINGS.FLYDOUPGRADES.FUEL.LOW.NAME", "Low Fuel");
            Add("STRINGS.FLYDOUPGRADES.FUEL.LOW.TOOLTIP", "This Flydo's fuel tank is running low");
            Add("STRINGS.FLYDOUPGRADES.FUEL.EMPTY.NAME", "Out of Fuel");
            Add("STRINGS.FLYDOUPGRADES.FUEL.EMPTY.TOOLTIP", "This Flydo has run out of fuel. Use the Move To tool to have a Duplicant carry it onto a Refuelling Station");
            Add("STRINGS.FLYDOUPGRADES.RADBOLT.LOW.NAME", "Low Radbolts");
            Add("STRINGS.FLYDOUPGRADES.RADBOLT.LOW.TOOLTIP", "This Flydo is running low on radbolts");
            Add("STRINGS.FLYDOUPGRADES.RADBOLT.EMPTY.NAME", "Out of Radbolts");
            Add("STRINGS.FLYDOUPGRADES.RADBOLT.EMPTY.TOOLTIP", "This Flydo has run out of radbolts. Use the Move To tool to have a Duplicant carry it onto a Radbolt Charging Station");
        }

        private static void Upgrade(string key, string adjective, string description, string fuelNote, string radboltNote)
        {
            Add("STRINGS.FLYDOUPGRADES." + key + ".NAME", Link(adjective + " Flydo", "FETCHDRONE"));
            Add("STRINGS.FLYDOUPGRADES." + key + ".DESC", description);
            Add("STRINGS.FLYDOUPGRADES.FUEL_" + key + ".NAME", Link(adjective + " Fuel Flydo", "FETCHDRONE"));
            Add("STRINGS.FLYDOUPGRADES.FUEL_" + key + ".DESC", description + fuelNote);
            Add("STRINGS.FLYDOUPGRADES.RADBOLT_" + key + ".NAME", Link(adjective + " Radbolt Flydo", "FETCHDRONE"));
            Add("STRINGS.FLYDOUPGRADES.RADBOLT_" + key + ".DESC", description + radboltNote);
        }

        private static void DefineStations()
        {
            string bank = Link("Power Banks", "ELECTROBANK");
            string rail = Link("Conveyor Rail", "SOLIDCONDUIT");
            string flydo = Link("Flydos", "FETCHDRONE");

            string id = PowerBankStationConfig.ID;
            string prefix = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            Add(prefix + ".NAME", Link("Power Bank Loading Station", id));
            Add(prefix + ".DESC", "Flydos can change their own batteries, so Duplicants don't have to.");
            Add(prefix + ".EFFECT", "Stores charged " + bank + ", delivered by Duplicants or by " + rail + ".\n\n"
                + "Battery " + flydo + " whose power bank is nearly depleted fly to the nearest station on their world and swap it for a charged one on their own.\n\n"
                + "The bank they give up is emptied and kept in the station, and sent out through a " + rail + " when one is connected. Without a rail the empty bank is dropped on the floor.\n\n"
                + "Only charged " + bank + " are accepted from the rail.");

            Add("STRINGS.FLYDOUPGRADES.STATION.HEADING.NAME", "Heading for a Loading Station");
            Add("STRINGS.FLYDOUPGRADES.STATION.HEADING.TOOLTIP", "This Flydo's power bank is nearly depleted, so it is flying to a Power Bank Loading Station to swap it for a charged one");
            Add("STRINGS.FLYDOUPGRADES.STATION.SWAPPING.NAME", "Swapping Power Bank");
            Add("STRINGS.FLYDOUPGRADES.STATION.SWAPPING.TOOLTIP", "This Flydo is installing a charged power bank from the loading station");

            string refuel = RefuelStationConfig.ID;
            string refuelPrefix = "STRINGS.BUILDINGS.PREFABS." + refuel.ToUpperInvariant();
            string fuelFlydos = Link("Fuel Flydos", "FETCHDRONE");
            Add(refuelPrefix + ".NAME", Link("Refuelling Station", refuel));
            Add(refuelPrefix + ".DESC", "A pit stop for Flydos that burn fuel.");
            Add(refuelPrefix + ".EFFECT", "Takes in liquid fuel through a " + Link("Liquid Pipe", "LIQUIDPIPING") + ": " + FuelList() + ". Other liquids are not accepted.\n\n"
                + fuelFlydos + " that run low on fuel, or whose exhaust tank is nearly full, fly to the nearest station on their world. There they hand over their exhaust and are topped up with the most efficient fuel in stock.\n\n"
                + "Exhaust " + Link("Water", "WATER") + " leaves through the liquid output and " + Link("Carbon Dioxide", "CARBONDIOXIDE") + " through the gas output. An output that is not connected releases its exhaust into the room.\n\n"
                + "A Flydo that ran dry can be carried onto the station with the Move To tool.");

            string radbolt = "radbolts";
            string radboltFlydos = Link("Radbolt Flydos", "FETCHDRONE");
            string radboltId = RadboltStationConfig.ID;
            string radboltPrefix = "STRINGS.BUILDINGS.PREFABS." + radboltId.ToUpperInvariant();
            Add(radboltPrefix + ".NAME", Link("Radbolt Charging Station", radboltId));
            Add(radboltPrefix + ".DESC", "A recharging stop for Flydos that run on radbolts.");
            Add(radboltPrefix + ".EFFECT", "Receives " + radbolt + " through its input port and stores them, like a " + Link("Radbolt Chamber", "HEPBATTERY") + ". Needs no power.\n\n"
                + radboltFlydos + " that run low on radbolts fly to the nearest station on their world that holds some, and fill their tank from it.\n\n"
                + "A " + STRINGS.UI.FormatAsAutomationState("Red Signal", STRINGS.UI.AutomationState.Standby) + " on its logic input stops charging; radbolts keep arriving and stay stored. Sends a " + STRINGS.UI.FormatAsAutomationState("Green Signal", STRINGS.UI.AutomationState.Active) + " when full.\n\n"
                + "A Flydo that ran dry can be carried onto the station with the Move To tool.");

            Add("STRINGS.FLYDOUPGRADES.RADBOLT_STATION.HEADING.NAME", "Heading for a Charging Station");
            Add("STRINGS.FLYDOUPGRADES.RADBOLT_STATION.HEADING.TOOLTIP", "This Flydo is low on radbolts, so it is flying to a Radbolt Charging Station");
            Add("STRINGS.FLYDOUPGRADES.RADBOLT_STATION.CHARGING.NAME", "Charging Radbolts");
            Add("STRINGS.FLYDOUPGRADES.RADBOLT_STATION.CHARGING.TOOLTIP", "This Flydo is filling its tank with radbolts from the charging station");

            Add("STRINGS.FLYDOUPGRADES.REFUEL.HEADING.NAME", "Heading for a Refuelling Station");
            Add("STRINGS.FLYDOUPGRADES.REFUEL.HEADING.TOOLTIP", "This Flydo is low on fuel or full of exhaust, so it is flying to a Refuelling Station");
            Add("STRINGS.FLYDOUPGRADES.REFUEL.SERVICING.NAME", "Refuelling");
            Add("STRINGS.FLYDOUPGRADES.REFUEL.SERVICING.TOOLTIP", "This Flydo is handing over its exhaust and filling its fuel tank");
        }

        private static string FuelList() =>
            Link("Petroleum", "PETROLEUM") + ", " + Link("Ethanol", "ETHANOL") + ", " + Link("Biodiesel", "REFINEDLIPID") + ", " + Link("Liquid Naphtha", "NAPHTHA")
            + ", " + Link("Nectar", "SUGARWATER") + ", " + Link("Phyto Oil", "PHYTOOIL") + ", " + Link("Crude Oil", "CRUDEOIL") + " and " + Link("Gunk", "LIQUIDGUNK");

        private static void Option(string key, string name, string tooltip)
        {
            Add("STRINGS.FLYDOUPGRADES.OPTIONS." + key + ".NAME", name);
            Add("STRINGS.FLYDOUPGRADES.OPTIONS." + key + ".TOOLTIP", tooltip);
        }

        private static void DefineMaterials()
        {
            Add("STRINGS.FLYDOUPGRADES.MATERIAL.REFINED_METAL", "Refined Metal");
            Add("STRINGS.FLYDOUPGRADES.MATERIAL.STEEL", "Steel or hardened alloy");
            Add("STRINGS.FLYDOUPGRADES.MATERIAL.PLASTIC", "Plastic");
        }

        private static void DefinePreference()
        {
            string prefix = "STRINGS.FLYDOUPGRADES.PREFERENCE.";
            Add(prefix + "DEFAULT", "Default");
            Add(prefix + "NONE", "None");
            Add(prefix + "TEMPERATURE", "Hot & cold materials");
            Add(prefix + "HEAVYLOAD", "Large hauls");
            Add(prefix + "SMALLJOB", "Small jobs");
            Add(prefix + "LIQUID", "Liquid areas");
            Add(prefix + "DANGER", "Digging & open sky");
            Add(prefix + "DIGGING", "Digging");
            Add(prefix + "BUTTON", "Prefers: {0}");
            Add(prefix + "TOOLTIP", "The errands this Flydo rates as a little cheaper, so it takes them first among errands of equal priority.\n\nCurrently: {0}. The default follows the upgrade ({1}).\n\nClick to change. Digging only helps a Flydo that can dig.");
        }

        private static void DefineOptions()
        {
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_GENERAL", "Enabled Content");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_PREFERENCE", "Errand Preference");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_FUEL", "Fuel Flydo");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_EFFICIENCY", "Fuel Efficiency");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_WATERPROOF", "Waterproof Upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_HEAVY", "Heavy-Load Upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_FAST", "High-Speed Upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_INSULATED", "Insulated Upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_ARMOURED", "Armoured Upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_DIGGER", "Digging Upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_POWER_STATION", "Power Bank Loading Station");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_REFUEL_STATION", "Refuelling Station");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_RADBOLT", "Radbolt Flydo");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_RADBOLT_STATION", "Radbolt Charging Station");

            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_RECIPE.TOOLTIP", "Uncheck to remove this recipe from the Soldering Station, or the Crafting Station without the Bionic Booster Pack. Flydos you already have keep working.");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_STATION.TOOLTIP", "Uncheck to remove the station from the build menu and research, and stop Flydos from looking for one. Stations already built keep working.");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_FUEL.NAME", "Fuel Flydo");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_RADBOLT.NAME", "Radbolt Flydo");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_RADBOLT_STATION.NAME", "Radbolt Charging Station");
            Option("BIONIC_MATERIAL", "Bionic recipe material (%)", "With the Bionic Booster Pack, Flydos are made at the Soldering Station from this share of the upgrade material amounts in these options plus a booster. Without it, the Crafting Station takes the full amounts plus a microchip. Base Flydos cost the same at both stations.");
            Option("PREFERENCE_BONUS", "Errand preference strength", "How much cheaper a Flydo rates the errands it prefers, in navigation cost (about 2 to 3 per cell flown). Only breaks ties between errands of equal priority. 0 turns the preference off.");
            Option("HEAVY_LOAD", "Large haul from (kg)", "Errands requesting at least this much count as large hauls.");
            Option("SMALL_JOB", "Small job up to (kg)", "Errands requesting at most this much count as small jobs.");
            Option("HOT_ITEM", "Hot materials from (°C)", "Items at or above this temperature count as hot materials.");
            Option("COLD_ITEM", "Cold materials up to (°C)", "Items at or below this temperature count as cold materials.");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_WATERPROOF.NAME", "Waterproof upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_HEAVY.NAME", "Heavy-Load upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_FAST.NAME", "High-Speed upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_INSULATED.NAME", "Insulated upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_ARMOURED.NAME", "Armoured upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_DIGGER.NAME", "Digging upgrade");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_POWER_STATION.NAME", "Power Bank Loading Station");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_REFUEL_STATION.NAME", "Refuelling Station");

            Option("FUEL_PLASTIC", "Plastic needed (kg)", "Any plastic consumed to make a Fuel Flydo.");
            Option("FUEL_STEEL", "Steel needed (kg)", "Steel or a hardened alloy consumed to make a Fuel Flydo.");
            Option("FUEL_TANK", "Fuel tank (kg)", "Fuel a Fuel Flydo carries.");
            Option("FUEL_BURN", "Fuel burned per cycle (kg)", "Fuel a Fuel Flydo burns each cycle at an efficiency of 1.");
            Option("EXHAUST_TANK", "Exhaust tank (kg)", "Exhaust a Fuel Flydo stores. Exhaust that does not fit is released where it flies.");
            Option("FUEL_THRESHOLD", "Low fuel threshold (%)", "A Fuel Flydo looks for a refuelling station once its tank falls below this level.");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.EFFICIENCY.TOOLTIP", "How far a kilogram of this fuel goes compared with Petroleum. Fuels below 1 are burned faster.");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.EFF_PETROLEUM.NAME", "Petroleum");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.EFF_ETHANOL.NAME", "Ethanol");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.EFF_BIODIESEL.NAME", "Biodiesel");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.EFF_NAPHTHA.NAME", "Liquid Naphtha");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.EFF_NECTAR.NAME", "Nectar");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.EFF_PHYTO.NAME", "Phyto Oil");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.EFF_CRUDE.NAME", "Crude Oil");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.EFF_GUNK.NAME", "Gunk");

            Option("RADBOLT_PLASTIC", "Plastic needed (kg)", "Any plastic consumed to make a Radbolt Flydo.");
            Option("RADBOLT_LEAD", "Lead needed (kg)", "Lead consumed to make a Radbolt Flydo.");
            Option("RADBOLT_TANK", "Radbolt tank", "Radbolts a Radbolt Flydo carries.");
            Option("RADBOLT_BURN", "Radbolts used per cycle", "Radbolts a Radbolt Flydo uses up each cycle.");
            Option("RADBOLT_THRESHOLD", "Low radbolt threshold (%)", "A Radbolt Flydo looks for a charging station once its tank falls below this level.");
            Option("RADBOLT_STATION_CAPACITY", "Radbolt storage", "Radbolts the Radbolt Charging Station holds.");

            Option("WATERPROOF_RUBBER", "Rubber needed (kg)", "Rubber consumed along with a Flydo to make a Waterproof Flydo.");
            Option("WATERPROOF_LIQUID_SPEED", "Speed multiplier in liquid", "Movement speed of Waterproof Flydos is multiplied by this value while they move through liquid.");
            Option("HEAVY_STEEL", "Steel needed (kg)", "Steel or a hardened alloy consumed along with a Flydo to make a Heavy-Load Flydo.");
            Option("HEAVY_CARRY", "Carry capacity multiplier", "Carry capacity of Heavy-Load Flydos compared with a normal Flydo.");
            Option("HEAVY_SPEED", "Speed multiplier", "Movement speed of Heavy-Load Flydos compared with a normal Flydo.");
            Option("FAST_METAL", "Refined metal needed (kg)", "Any refined metal consumed along with a Flydo to make a High-Speed Flydo.");
            Option("FAST_SPEED", "Speed multiplier", "Movement speed of High-Speed Flydos compared with a normal Flydo.");
            Option("FAST_CARRY", "Carry capacity multiplier", "Carry capacity of High-Speed Flydos compared with a normal Flydo.");
            Option("INSULATED_FIBER", "Reed Fiber needed (kg)", "Reed Fiber consumed along with a Flydo to make an Insulated Flydo.");
            Option("ARMOURED_STEEL", "Steel needed (kg)", "Steel or hardened alloy consumed along with a Flydo to make an Armoured Flydo.");
            Option("ARMOURED_KNOCKDOWN", "Knock-down time (s)", "How long an Armoured Flydo stays down after a meteor hits it.");
            Option("DIGGER_STEEL", "Steel needed (kg)", "Steel or a hardened alloy consumed along with a Flydo to make a Digging Flydo.");
            Option("DIGGER_SPEED", "Speed multiplier", "Flying speed of a Digging Flydo relative to a Flydo.");
            Option("DIGGER_SKILL", "Digging attribute", "The Digging attribute of a Digging Flydo. Higher digs faster.");
            Option("DIGGER_BIN", "Ore bin capacity (kg)", "How much dug ore a Digging Flydo holds in its bin. 0 turns the bin off.");
            Option("STATION_THRESHOLD", "Low battery threshold (%)", "A battery Flydo looks for a loading station once its power bank drops below this charge.");
            Option("STATION_CAPACITY", "Power banks per storage", "Number of power banks the station holds, both charged banks waiting and empty banks given up.");
            Option("REFUEL_CAPACITY", "Fuel storage (kg)", "Fuel the Refuelling Station holds.");
        }
    }
}
