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

        internal const string Green = "<b><style=\"logic_on\">Green Signal</style></b>";
        internal const string Red = "<b><style=\"logic_off\">Red Signal</style></b>";

        internal static string Link(string text, string id) => STRINGS.UI.FormatAsLink(text, id);

        private static void Building(string id, string name, string desc, string effect)
        {
            string prefix = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            Add(prefix + ".NAME", Link(name, id));
            Add(prefix + ".DESC", desc);
            Add(prefix + ".EFFECT", effect);
        }

        internal static void Logic(System.Action<string, string> add, string key, string desc, string whenActive)
        {
            add("STRINGS.RANCHPLUS.LOGIC." + key + ".DESC", desc);
            add("STRINGS.RANCHPLUS.LOGIC." + key + ".ACTIVE", "Sends a " + Green + " " + whenActive);
            add("STRINGS.RANCHPLUS.LOGIC." + key + ".INACTIVE", "Otherwise, sends a " + Red);
        }

        private static void DefineBuildings()
        {
            string critters = Link("Critters", "CREATURES");
            string power = Link("Power", "POWER");
            string stable = Link("Stable", "CREATUREPEN");

            Building(CritterSpaceExpanderConfig.ID, "Ranch Space Instrument",
                "Critters never notice that the walls are closer than they seem.",
                "Expands the space that " + critters + " perceive in this room and pond until they no longer feel " + Link("Cramped", "CREATURES") + ".\n\n"
                + "Consumes " + power + " for every cell of space added, up to a limit.");
            Building(RoomSpaceExpanderConfig.ID, "Elastic Space Instrument",
                "A room's size is a matter of perspective.",
                "When a room meets every requirement of a room type or its upgrade except size, adjusts its measured size to the nearest size that qualifies.\n\n"
                + "Consumes " + power + " for every cell added or removed, up to a limit.");

            string standard = "\n\n<b>Standard Mode:</b> " + critters + " visit the station and are handled one at a time.\n<b>Space Mode:</b> handles several " + critters + " anywhere in the " + stable + " or pond at once, at a higher " + power + " cost.";
            string footer = "\n\nCounts as a ranching building for the " + stable + ". Does not require a Duplicant.";
            Building(AutoGroomerConfig.ID, "Auto Grooming Station",
                "A groomed critter is a happy, healthy, productive critter, whoever does the grooming.",
                "Grooms and gradually tames " + critters + " without a " + Link("Rancher", "RANCHER") + "." + standard + footer);
            Building(AutoGroomerAquaticConfig.ID, "Auto Aquatic Grooming Station",
                "No Duplicant has to get wet to keep the fish content.",
                "Grooms and gradually tames aquatic " + critters + " without a " + Link("Rancher", "RANCHER") + "." + standard + footer);
            Building(AutoShearerConfig.ID, "Auto Shearing Station",
                "Those critters still aren't gonna shear themselves, but now nobody else has to either.",
                "Shears eligible " + critters + " for useful raw materials. Products are kept in internal storage and sent out through a " + Link("Conveyor Rail", "SOLIDCONDUIT") + " when one is connected." + standard + footer);
            Building(AutoShearerAquaticConfig.ID, "Auto Aquatic Shearing Station",
                "Shearing underwater, without holding anyone's breath.",
                "Shears eligible aquatic " + critters + " for useful raw materials. Products are kept in internal storage and sent out through a " + Link("Conveyor Rail", "SOLIDCONDUIT") + " when one is connected." + standard + footer);
            Building(AutoMilkerConfig.ID, "Auto Milking Station",
                "Moos are surprisingly cooperative with machines.",
                "Milks eligible " + critters + " and stores the " + Link("Liquid", "ELEMENTSLIQUID") + ", which is pumped out through a " + Link("Liquid Pipe", "LIQUIDPIPING") + " when one is connected." + standard + footer);
            Building(AutoMilkerAquaticConfig.ID, "Auto Aquatic Milking Station",
                "Collecting a critter's unfertilized eggs may slow down their reproduction.",
                "Extracts " + Link("Liquid", "ELEMENTSLIQUID") + " from eligible aquatic " + critters + " and stores it, pumping it out through a " + Link("Liquid Pipe", "LIQUIDPIPING") + " when one is connected." + standard + footer);

            Building(AutoFertilizerConfig.ID, "Auto Fertilizer",
                "An auto fertilizer's range can be viewed at any time by selecting the building.",
                "Produces " + Link("Micronutrient Fertilizer", "FARMSTATIONTOOLS") + " from " + Link("Fertilizer", "FERTILIZER") + " and applies it to " + Link("Plants", "PLANTS") + " in range to increase their growth rate.\n\n"
                + "Reaches through walls. " + power + " use rises with distance and with every tile in the way.\n\n"
                + "A Duplicant with the " + Link("Crop Tending", "FARMING2") + " skill can operate it once to grant an operator bonus equal to half their Machinery plus half their Agriculture, rounded down. Like an Engie's Tune-Up, the bonus lasts longer the higher the operator's Machinery. Each dose applied during that time counts as a tend with that much extra Agriculture.\n\n"
                + "Accepts " + Link("Fertilizer", "FERTILIZER") + " and " + Link("Micronutrient Fertilizer", "FARMSTATIONTOOLS") + " by " + Link("Conveyor Rail", "SOLIDCONDUIT") + ".");

        }

        private static void DefineUi()
        {
            Add("STRINGS.RANCHPLUS.EXPANDER.CRITTER_STATUS", "Expanding Space: Land +{0}, Water +{1} ({2})");
            Add("STRINGS.RANCHPLUS.EXPANDER.ROOM_STATUS", "Room Size: {0} ({1}, {2})");
            Add("STRINGS.RANCHPLUS.EXPANDER.STATUS_TOOLTIP", "Power is consumed for every cell of space adjusted, up to a limit");
            Add("STRINGS.RANCHPLUS.EXPANDER.STANDBY", "Standby: Another Instrument Serves This Room");

            Add("STRINGS.RANCHPLUS.RANCHER.SLIDER_TITLE", "Critters Handled at Once");
            Add("STRINGS.RANCHPLUS.RANCHER.SLIDER_TOOLTIP", "In Space Mode, up to <b>{0}</b> critters are handled at the same time");
            Add("STRINGS.RANCHPLUS.RANCHER.STATUS_ARRIVAL", "Awaiting Critters: {0} at Station");
            Add("STRINGS.RANCHPLUS.RANCHER.STATUS_SPACE", "Space Mode: Handling {0} / {1}, {2} Queued");
            Add("STRINGS.RANCHPLUS.RANCHER.STATUS_TOOLTIP", "Standard Mode handles one critter that has come to the station\n\nSpace Mode handles critters anywhere in the Stable or pond");
            Add("STRINGS.RANCHPLUS.RANCHER.NO_STABLE", "Requires a Stable");
            Add("STRINGS.RANCHPLUS.SPACEMODE.TITLE", "Space Mode");
            Add("STRINGS.RANCHPLUS.SPACEMODE.LABEL", "Enable Space Mode");
            Add("STRINGS.RANCHPLUS.RANCHER.SPACEMODE_TOOLTIP", "Handle several critters anywhere in this Stable or pond at once, without them visiting the station\n\nTotal power consumption is increased");
            Logic(Add, "RANCHER", "Working/Idle", "while handling a critter");
            Logic(Add, "FERTILIZER", "Fertilizer Low", "when stored Fertilizer falls below 20%");

            Add("STRINGS.RANCHPLUS.FERTILIZER.STATUS", "Micronutrient Fertilizer: {0} / {1}");
            Add("STRINGS.RANCHPLUS.FERTILIZER.OPERATOR_TITLE", "Duplicant Operation");
            Add("STRINGS.RANCHPLUS.FERTILIZER.OPERATOR_LABEL", "Allow Duplicant Operation");
            Add("STRINGS.RANCHPLUS.FERTILIZER.OPERATOR_TOOLTIP", "Duplicants with the Crop Tending skill operate this building whenever its operator bonus runs out\n\nBonus: half the operator's Machinery plus half their Agriculture, rounded down");
            Add("STRINGS.RANCHPLUS.FERTILIZER.BONUS_STATUS", "Operator Bonus: +{0} Agriculture ({1})");
            Add("STRINGS.RANCHPLUS.FERTILIZER.BONUS_TOOLTIP", "A Duplicant has operated this building\n\nEach dose applied adds <b>{0}</b> Agriculture to the tend, so Farmer's Touch lasts <b>{1}</b> longer");
            Add("STRINGS.RANCHPLUS.FERTILIZER.STATUS_TOOLTIP", "Micronutrient Fertilizer produced here or delivered by Conveyor Rail\n\nEach dose tends one plant");
            Add("STRINGS.RANCHPLUS.FERTILIZER.TENDING", "Tending {0}: {1} W");
            Add("STRINGS.RANCHPLUS.FERTILIZER.TENDING_TOOLTIP", "Power use rises with distance and with every tile between the building and the plant");
        }

        private static void Option(string key, string name, string tooltip)
        {
            Add("STRINGS.RANCHPLUS.OPTIONS." + key + ".NAME", name);
            Add("STRINGS.RANCHPLUS.OPTIONS." + key + ".TOOLTIP", tooltip);
        }

        private static void DefineOptions()
        {
            Add("STRINGS.RANCHPLUS.OPTIONS.CAT_GENERAL", "General");
            Add("STRINGS.RANCHPLUS.OPTIONS.CAT_BUILDINGS", "Buildings");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_BUILDING.TOOLTIP", "Uncheck to remove this building from the build menu and research. Buildings already placed keep working.");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_CRITTER_EXPANDER.NAME", "Ranch Space Instrument");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_ROOM_EXPANDER.NAME", "Elastic Space Instrument");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_GROOMER.NAME", "Auto Grooming Station");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_GROOMER_AQUATIC.NAME", "Auto Aquatic Grooming Station");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_SHEARER.NAME", "Auto Shearing Station");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_SHEARER_AQUATIC.NAME", "Auto Aquatic Shearing Station");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_MILKER.NAME", "Auto Milking Station");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_MILKER_AQUATIC.NAME", "Auto Aquatic Milking Station");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_FERTILIZER.NAME", "Auto Fertilizer");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_CRITTER_FEEDER.NAME", "Advanced Critter Feeder");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_FISH_FEEDER.NAME", "Advanced Fish Feeder");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_INCUBATOR.NAME", "Advanced Incubator");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_HARVESTER.NAME", "Auto Harvester");
            Add("STRINGS.RANCHPLUS.OPTIONS.ENABLE_LIFESUPPORT.NAME", "Vital Signs Sustainer");
            Add("STRINGS.RANCHPLUS.OPTIONS.CAT_EXPANDER", "Space Instruments");
            Add("STRINGS.RANCHPLUS.OPTIONS.CAT_RANCHER", "Auto Ranching Stations");
            Add("STRINGS.RANCHPLUS.OPTIONS.CAT_FERTILIZER", "Auto Fertilizer");

            Add("STRINGS.RESEARCH.TECHS.RANCHPLUSAUTOMATION.NAME", Link("Automated Husbandry", ModTech.ID));
            Add("STRINGS.RESEARCH.TECHS.RANCHPLUSAUTOMATION.DESC", "Let machines groom, shear, milk, feed, incubate and tend so Duplicants can get on with other work.");

            Option("NUCLEAR_COST", "Applied Sciences Research cost", "Applied Sciences Research points required by Automated Husbandry. Spaced Out only.");
            Option("RANCH_IDLE_WATTS", "Standby power (W)", "Power consumed by every building in this mod while it is enabled.");
            Option("TURBO_MULTIPLIER", "Space Mode power multiplier", "Total power consumption is multiplied by this value in Space Mode.");
            Option("CRITTER_WATTS_PER_CELL", "Ranch instrument power per cell (W)", "Power consumed for each cell of critter space added.");
            Option("CRITTER_MAX_WATTS", "Ranch instrument power limit (W)", "Maximum power consumption of the Ranch Space Instrument.");
            Option("ROOM_WATTS_PER_CELL", "Elastic instrument power per cell (W)", "Power consumed for each cell of room size added or removed.");
            Option("ROOM_MAX_WATTS", "Elastic instrument power limit (W)", "Maximum power consumption of the Elastic Space Instrument.");
            Option("GROOM_WATTS", "Grooming power per critter (W)", "Power consumed for each critter being groomed. The Grooming Station uses 0 W.");
            Option("SHEAR_WATTS", "Shearing power per critter (W)", "Power consumed for each critter being sheared. The Shearing Station uses 60 W.");
            Option("MILK_WATTS", "Milking power per critter (W)", "Power consumed for each critter being milked. The Milking Station uses 0 W.");
            Option("MAX_CONCURRENT", "Space Mode critter limit", "Maximum value of the Critters Handled at Once slider.");
            Option("GROOM_TIME", "Grooming time (s)", "Time needed to groom one critter.");
            Option("SHEAR_TIME", "Shearing time (s)", "Time needed to shear one critter.");
            Option("MILK_TIME", "Milking time (s)", "Time needed to milk one critter.");
            Option("SHEAR_STORAGE", "Shearing station capacity (kg)", "Internal storage of the auto shearing stations. Products drop on the floor when it is full.");
            Option("MILK_STORAGE", "Milking station capacity (kg)", "Liquid storage of the auto milking stations.");
            Option("FERT_PER_DOSE", "Fertilizer per dose (kg)", "Fertilizer consumed to produce one dose of Micronutrient Fertilizer.");
            Option("FERT_CRAFT_TIME", "Production time (s)", "Time needed to produce one dose of Micronutrient Fertilizer.");
            Option("FERT_CRAFT_WATTS", "Production power (W)", "Power consumed while producing Micronutrient Fertilizer.");
            Option("FERT_TEND_TIME", "Tending time (s)", "Time needed to tend one plant.");
            Option("FERT_MAX_DOSES", "Stored doses", "Doses of Micronutrient Fertilizer kept ready.");
            Option("FERT_OPERATE_TIME", "Operation time (s)", "Base time a Duplicant needs to operate the building. Faster with higher Agriculture.");
            Option("FERT_STORAGE", "Fertilizer capacity (kg)", "Fertilizer storage capacity.");
            Option("FERT_RANGE", "Range (tiles)", "Reach in every direction. A range of 10 covers a 21x21 area.");
            Option("FERT_BASE_WATTS", "Base tending power (W)", "Tending power within the base distance.");
            Option("FERT_BASE_DISTANCE", "Base distance (tiles)", "Distance covered by the base power, and the length of each further step.");
            Option("FERT_STEP_WATTS", "Power per step (W)", "Extra power for each further step of distance.");
            Option("FERT_FARM_TILE_WATTS", "Power per Farm Tile in the way (W)", "Extra power for each Farm Tile between the building and the plant.");
            Option("FERT_SOLID_TILE_WATTS", "Power per solid tile in the way (W)", "Extra power for each other solid tile between the building and the plant.");
        }
    }
}
