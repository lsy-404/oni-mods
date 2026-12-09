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
            DefineVariants();
            DefineStation();
            DefineOptions();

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

        private static void DefineVariants()
        {
            string flydo = Link("Flydo", "FETCHDRONE");
            string liquid = Link("Liquid", "ELEMENTSLIQUID");
            Add("STRINGS.FLYDOUPGRADES.WATERPROOF.NAME", Link("Waterproof Flydo", "FETCHDRONE"));
            Add("STRINGS.FLYDOUPGRADES.WATERPROOF.DESC", "A " + flydo + " fitted with a rubber seal.\n\nDoes not drown, and flies faster while submerged in " + liquid + ".");
            Add("STRINGS.FLYDOUPGRADES.HEAVY.NAME", Link("Heavy-Load Flydo", "FETCHDRONE"));
            Add("STRINGS.FLYDOUPGRADES.HEAVY.DESC", "A " + flydo + " with a steel-reinforced frame and larger grippers.\n\nCarries several times as much per trip, but flies slower.");
            Add("STRINGS.FLYDOUPGRADES.FAST.NAME", Link("High-Speed Flydo", "FETCHDRONE"));
            Add("STRINGS.FLYDOUPGRADES.FAST.DESC", "A " + flydo + " with a lightweight aluminum frame and boosted rotors.\n\nFlies much faster, but carries less per trip.");
        }

        private static void DefineStation()
        {
            string id = PowerBankStationConfig.ID;
            string prefix = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            string bank = Link("Power Banks", "ELECTROBANK");
            string rail = Link("Conveyor Rail", "SOLIDCONDUIT");
            string flydo = Link("Flydos", "FETCHDRONE");
            Add(prefix + ".NAME", Link("Power Bank Loading Station", id));
            Add(prefix + ".DESC", "Flydos can change their own batteries, so Duplicants don't have to.");
            Add(prefix + ".EFFECT", "Stores charged " + bank + ", delivered by Duplicants or by " + rail + ".\n\n"
                + flydo + " whose battery runs low fly to the nearest station on their world and swap it for a charged one on their own.\n\n"
                + "Swapped-out banks are sent out through a " + rail + " when one is connected, otherwise they are dropped for Duplicants to take to a charger.\n\n"
                + "Only charged " + bank + " are accepted from the rail.");

            Add("STRINGS.FLYDOUPGRADES.STATION.HEADING.NAME", "Heading for a Loading Station");
            Add("STRINGS.FLYDOUPGRADES.STATION.HEADING.TOOLTIP", "This Flydo's power bank is running low, so it is flying to a Power Bank Loading Station to swap it for a charged one");
            Add("STRINGS.FLYDOUPGRADES.STATION.SWAPPING.NAME", "Swapping Power Bank");
            Add("STRINGS.FLYDOUPGRADES.STATION.SWAPPING.TOOLTIP", "This Flydo is installing a charged power bank from the loading station");
        }

        private static void Option(string key, string name, string tooltip)
        {
            Add("STRINGS.FLYDOUPGRADES.OPTIONS." + key + ".NAME", name);
            Add("STRINGS.FLYDOUPGRADES.OPTIONS." + key + ".TOOLTIP", tooltip);
        }

        private static void DefineOptions()
        {
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_GENERAL", "Enabled Content");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_WATERPROOF", "Waterproof Flydo");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_HEAVY", "Heavy-Load Flydo");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_FAST", "High-Speed Flydo");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.CAT_STATION", "Power Bank Loading Station");

            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_RECIPE.TOOLTIP", "Uncheck to remove this Flydo's recipe from the Soldering Station. Flydos you already have keep working.");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_WATERPROOF.NAME", "Waterproof Flydo");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_HEAVY.NAME", "Heavy-Load Flydo");
            Add("STRINGS.FLYDOUPGRADES.OPTIONS.ENABLE_FAST.NAME", "High-Speed Flydo");
            Option("ENABLE_STATION", "Power Bank Loading Station", "Uncheck to remove the station from the build menu and research, and stop Flydos from looking for one. Stations already built keep working.");

            Option("WATERPROOF_RUBBER", "Rubber needed (kg)", "Rubber consumed along with a Flydo to make a Waterproof Flydo.");
            Option("WATERPROOF_LIQUID_SPEED", "Speed multiplier in liquid", "Movement speed of the Waterproof Flydo is multiplied by this value while it is moving through liquid.");
            Option("HEAVY_STEEL", "Steel needed (kg)", "Steel consumed along with a Flydo to make a Heavy-Load Flydo.");
            Option("HEAVY_CARRY", "Carry capacity multiplier", "Carry capacity of the Heavy-Load Flydo compared with a normal Flydo.");
            Option("HEAVY_SPEED", "Speed multiplier", "Movement speed of the Heavy-Load Flydo compared with a normal Flydo.");
            Option("FAST_ALUMINUM", "Aluminum needed (kg)", "Aluminum consumed along with a Flydo to make a High-Speed Flydo.");
            Option("FAST_SPEED", "Speed multiplier", "Movement speed of the High-Speed Flydo compared with a normal Flydo.");
            Option("FAST_CARRY", "Carry capacity multiplier", "Carry capacity of the High-Speed Flydo compared with a normal Flydo.");
            Option("STATION_THRESHOLD", "Low battery threshold (%)", "A Flydo looks for a loading station once its power bank drops below this charge.");
            Option("STATION_CAPACITY", "Power banks per storage", "Number of power banks the station holds, both charged banks waiting and banks swapped out.");
        }
    }
}
