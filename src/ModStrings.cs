using System.Collections.Generic;
using System.IO;

namespace RanchPlus
{
    internal static class ModStrings
    {
        public static string ModPath;

        private static readonly List<KeyValuePair<string, string>> Defaults = new List<KeyValuePair<string, string>>();

        public static string Get(string key) => Strings.Get(key).String;

        public static void Register()
        {
            Defaults.Clear();
            DefineBuildings();
            DefineUi();
            DefineOptions();
            foreach (var type in typeof(ModStrings).Assembly.GetTypes())
            {
                if (System.Attribute.GetCustomAttribute(type, typeof(StringsProviderAttribute)) == null)
                    continue;
                var define = type.GetMethod("Define", new[] { typeof(System.Action<string, string>) });
                define?.Invoke(null, new object[] { (System.Action<string, string>)Add });
            }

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
            string code = locale.Code;
            string dir = Path.Combine(ModPath, "translations");
            if (!Directory.Exists(dir))
                return null;
            foreach (string candidate in new[] { code, code.Split('_')[0] })
            {
                // translations/<code>.po plus per-feature files translations/<code>.<feature>.po
                var files = new List<string>();
                string main = Path.Combine(dir, candidate + ".po");
                if (File.Exists(main))
                    files.Add(main);
                files.AddRange(Directory.GetFiles(dir, candidate + ".*.po"));
                if (files.Count == 0)
                    continue;
                var result = new Dictionary<string, string>();
                foreach (string file in files)
                    foreach (var pair in Localization.LoadStringsFile(file, false))
                        result[pair.Key] = pair.Value;
                return result;
            }
            return null;
        }

        internal static void Add(string key, string value) => Defaults.Add(new KeyValuePair<string, string>(key, value));

        private static void Building(string id, string name, string desc, string effect)
        {
            string prefix = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            Add(prefix + ".NAME", STRINGS.UI.FormatAsLink(name, id));
            Add(prefix + ".DESC", desc);
            Add(prefix + ".EFFECT", effect);
        }

        private static void DefineBuildings()
        {
            Building(CritterSpaceExpanderConfig.ID, "Ranch Space Instrument",
                "Bends the space checks of its cavity so critters feel they have room to spare.",
                "Grows the land and water space checks to exactly what the critters here need. Draws power per expanded cell (the larger of the two), up to a cap.");
            Building(RoomSpaceExpanderConfig.ID, "Elastic Space Instrument",
                "Stretches or squeezes how large a room is considered to be.",
                "If the room meets every requirement of a room type (or its upgrade) except size, the size check is grown or shrunk by the smallest amount that lets it form. Both directions draw power per cell, up to a cap.");

            const string rancherEffect = "Counts as a ranching building for the Stable. Standard mode: critters walk up and are handled one at a time. Space mode: critters anywhere in the stable (or pond) are handled remotely, several at once, at higher power. Draws a standby penalty plus the original station's power for each critter being handled. Logic output is on while working.";
            Building(AutoGroomerConfig.ID, "Auto Grooming Station", "Grooms land critters without a rancher.", rancherEffect);
            Building(AutoGroomerAquaticConfig.ID, "Auto Aquatic Grooming Station", "Grooms swimming critters without a rancher.", rancherEffect);
            Building(AutoShearerConfig.ID, "Auto Shearing Station", "Shears land critters without a rancher.", rancherEffect);
            Building(AutoShearerAquaticConfig.ID, "Auto Aquatic Shearing Station", "Shears swimming critters without a rancher.", rancherEffect);
            Building(AutoMilkerConfig.ID, "Auto Milking Station", "Milks land critters without a rancher.", rancherEffect);
            Building(AutoMilkerAquaticConfig.ID, "Auto Aquatic Milking Station", "Milks swimming critters without a rancher.", rancherEffect);

            Building(AutoFertilizerConfig.ID, "Auto Fertilizer",
                "Turns Fertilizer into Micronutrient Fertilizer and tends nearby plants through walls.",
                "Synthesizes Micronutrient Fertilizer from Fertilizer (delivered or by conveyor rail) and tends plants in range, ignoring walls. Tending power grows with distance and with tiles in the way. Logic output is on when Fertilizer runs low.");
        }

        private static void DefineUi()
        {
            Add("STRINGS.RANCHPLUS.EXPANDER.CRITTER_STATUS", "Expanding: land +{0} / water +{1} ({2})");
            Add("STRINGS.RANCHPLUS.EXPANDER.ROOM_STATUS", "Room size {0} ({1}, {2})");
            Add("STRINGS.RANCHPLUS.EXPANDER.STATUS_TOOLTIP", "Power is charged per expanded cell and capped.");
            Add("STRINGS.RANCHPLUS.EXPANDER.STANDBY", "Standby: another expander serves this cavity");

            Add("STRINGS.RANCHPLUS.RANCHER.SLIDER_TITLE", "Critters handled at once (space mode)");
            Add("STRINGS.RANCHPLUS.RANCHER.SLIDER_TOOLTIP", "In space mode, handle up to {0} critters at the same time.");
            Add("STRINGS.RANCHPLUS.RANCHER.STATUS_ARRIVAL", "Waiting for critters: {0} at station");
            Add("STRINGS.RANCHPLUS.RANCHER.STATUS_SPACE", "Space mode: working on {0} / {1}, queued {2}");
            Add("STRINGS.RANCHPLUS.RANCHER.STATUS_TOOLTIP", "Standard mode handles one critter that walked up to the station. Space mode handles critters anywhere in the stable remotely.");
            Add("STRINGS.RANCHPLUS.RANCHER.NO_STABLE", "Needs a Stable");
            Add("STRINGS.RANCHPLUS.SPACEMODE.TITLE", "Space Mode");
            Add("STRINGS.RANCHPLUS.SPACEMODE.LABEL", "Space mode");
            Add("STRINGS.RANCHPLUS.RANCHER.SPACEMODE_TOOLTIP", "Handle critters anywhere in this stable or pond remotely, several at once, without them walking up. Total power is multiplied.");
            Logic("RANCHER", "Working", "Green Signal while handling a critter", "Red Signal while idle");
            Logic("FERTILIZER", "Fertilizer low", "Green Signal when stored Fertilizer is below 20%", "Red Signal otherwise");

            Add("STRINGS.RANCHPLUS.FERTILIZER.STATUS", "Micronutrient: {0} / {1}");
            Add("STRINGS.RANCHPLUS.FERTILIZER.STATUS_TOOLTIP", "Stored Micronutrient Fertilizer doses.");
            Add("STRINGS.RANCHPLUS.FERTILIZER.TENDING", "Tending {0} ({1} W)");
            Add("STRINGS.RANCHPLUS.FERTILIZER.TENDING_TOOLTIP", "Base power within the base distance, extra power per further step and per tile in the way.");
        }

        private static void Logic(string key, string desc, string active, string inactive)
        {
            Add("STRINGS.RANCHPLUS.LOGIC." + key + ".DESC", desc);
            Add("STRINGS.RANCHPLUS.LOGIC." + key + ".ACTIVE", active);
            Add("STRINGS.RANCHPLUS.LOGIC." + key + ".INACTIVE", inactive);
        }

        private static void Option(string key, string name, string tooltip)
        {
            Add("STRINGS.RANCHPLUS.OPTIONS." + key + ".NAME", name);
            Add("STRINGS.RANCHPLUS.OPTIONS." + key + ".TOOLTIP", tooltip);
        }

        private static void DefineOptions()
        {
            Add("STRINGS.RANCHPLUS.OPTIONS.CAT_GENERAL", "General");
            Add("STRINGS.RANCHPLUS.OPTIONS.CAT_EXPANDER", "Space Instruments");
            Add("STRINGS.RANCHPLUS.OPTIONS.CAT_RANCHER", "Ranching Machines");
            Add("STRINGS.RANCHPLUS.OPTIONS.CAT_FERTILIZER", "Auto Fertilizer");

            Option("NUCLEAR_COST", "Applied research cost", "Applied Sciences research points required by the mod research (Spaced Out only).");
            Add("STRINGS.RESEARCH.TECHS.RANCHPLUSAUTOMATION.NAME", STRINGS.UI.FormatAsLink("Automated Husbandry", ModTech.ID));
            Add("STRINGS.RESEARCH.TECHS.RANCHPLUSAUTOMATION.DESC", "Machines that groom, shear, milk, feed, hatch and farm without a duplicant.");
            Option("CRITTER_WATTS_PER_CELL", "Ranch instrument W per cell", "Power per expanded land/water cell.");
            Option("CRITTER_MAX_WATTS", "Ranch instrument max W", "Power cap of the Ranch Space Instrument.");
            Option("ROOM_WATTS_PER_CELL", "Elastic instrument W per cell", "Power per grown or shrunk room cell.");
            Option("ROOM_MAX_WATTS", "Elastic instrument max W", "Power cap of the Elastic Space Instrument.");
            Option("RANCH_IDLE_WATTS", "Standby penalty (W)", "Power drawn by every automated building while switched on.");
            Option("GROOM_WATTS", "Groomer W per critter", "Power per critter being groomed (original station: 0 W).");
            Option("SHEAR_WATTS", "Shearer W per critter", "Power per critter being sheared (original station: 60 W).");
            Option("MILK_WATTS", "Milker W per critter", "Power per critter being milked (original station: 0 W).");
            Option("TURBO_MULTIPLIER", "Space mode power multiplier", "Total power is multiplied by this in space mode.");
            Option("MAX_CONCURRENT", "Space mode max critters", "Upper limit of the critters-at-once slider.");
            Option("SHEAR_STORAGE", "Shearing storage (kg)", "Internal storage of the shearing stations; overflow drops on the floor.");
            Option("GROOM_TIME", "Groom time (s)", "Seconds to groom one critter.");
            Option("SHEAR_TIME", "Shear time (s)", "Seconds to shear one critter.");
            Option("MILK_TIME", "Milk time (s)", "Seconds to milk one critter.");
            Option("MILK_STORAGE", "Milker storage (kg)", "Liquid storage of the milkers.");
            Option("FERT_PER_DOSE", "Fertilizer per dose (kg)", "Fertilizer used for one Micronutrient Fertilizer.");
            Option("FERT_CRAFT_TIME", "Synthesis time (s)", "Seconds to synthesize one dose.");
            Option("FERT_CRAFT_WATTS", "Synthesis W", "Power while synthesizing.");
            Option("FERT_TEND_TIME", "Tend time (s)", "Seconds to tend one plant.");
            Option("FERT_MAX_DOSES", "Max stored doses", "Doses kept ready.");
            Option("FERT_STORAGE", "Fertilizer storage (kg)", "Fertilizer storage capacity.");
            Option("FERT_RANGE", "Range (tiles)", "Tending reach in every direction; 10 means a 21x21 area.");
            Option("FERT_BASE_WATTS", "Tend base W", "Tending power within the base distance.");
            Option("FERT_BASE_DISTANCE", "Base distance (tiles)", "Distance covered by the base power, and the size of each further step.");
            Option("FERT_STEP_WATTS", "W per further step", "Extra power per further step of distance.");
            Option("FERT_FARM_TILE_WATTS", "W per farm tile in the way", "Extra power for each farm tile between the machine and the plant.");
            Option("FERT_SOLID_TILE_WATTS", "W per solid tile in the way", "Extra power for each other solid tile between the machine and the plant.");
        }
    }
}
