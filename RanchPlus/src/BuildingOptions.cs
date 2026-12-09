using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace RanchPlus
{
    public sealed partial class RanchPlusOptions
    {
        private const string CatBuildings = Prefix + "CAT_BUILDINGS";

        [Option(Prefix + "ENABLE_CRITTER_EXPANDER.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableCritterSpaceExpander { get; set; } = true;

        [Option(Prefix + "ENABLE_ROOM_EXPANDER.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableRoomSpaceExpander { get; set; } = true;

        [Option(Prefix + "ENABLE_GROOMER.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableAutoGroomer { get; set; } = true;

        [Option(Prefix + "ENABLE_GROOMER_AQUATIC.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableAutoGroomerAquatic { get; set; } = true;

        [Option(Prefix + "ENABLE_SHEARER.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableAutoShearer { get; set; } = true;

        [Option(Prefix + "ENABLE_SHEARER_AQUATIC.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableAutoShearerAquatic { get; set; } = true;

        [Option(Prefix + "ENABLE_MILKER.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableAutoMilker { get; set; } = true;

        [Option(Prefix + "ENABLE_MILKER_AQUATIC.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableAutoMilkerAquatic { get; set; } = true;

        [Option(Prefix + "ENABLE_FERTILIZER.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableAutoFertilizer { get; set; } = true;

        [Option(Prefix + "ENABLE_CRITTER_FEEDER.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableAdvancedCreatureFeeder { get; set; } = true;

        [Option(Prefix + "ENABLE_FISH_FEEDER.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableAdvancedFishFeeder { get; set; } = true;

        [Option(Prefix + "ENABLE_INCUBATOR.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableAdvancedIncubator { get; set; } = true;

        [Option(Prefix + "ENABLE_HARVESTER.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableAutoHarvester { get; set; } = true;

        [Option(Prefix + "ENABLE_LIFESUPPORT.NAME", Prefix + "ENABLE_BUILDING.TOOLTIP", CatBuildings)]
        [JsonProperty]
        public bool EnableLifeSupport { get; set; } = true;

        // A disabled building is left out of the build menu and research; ones already built keep working.
        public bool IsBuildingEnabled(string id)
        {
            switch (id)
            {
                case CritterSpaceExpanderConfig.ID: return EnableCritterSpaceExpander;
                case RoomSpaceExpanderConfig.ID: return EnableRoomSpaceExpander;
                case AutoGroomerConfig.ID: return EnableAutoGroomer;
                case AutoGroomerAquaticConfig.ID: return EnableAutoGroomerAquatic;
                case AutoShearerConfig.ID: return EnableAutoShearer;
                case AutoShearerAquaticConfig.ID: return EnableAutoShearerAquatic;
                case AutoMilkerConfig.ID: return EnableAutoMilker;
                case AutoMilkerAquaticConfig.ID: return EnableAutoMilkerAquatic;
                case AutoFertilizerConfig.ID: return EnableAutoFertilizer;
                case AdvancedCreatureFeederConfig.ID: return EnableAdvancedCreatureFeeder;
                case AdvancedFishFeederConfig.ID: return EnableAdvancedFishFeeder;
                case AdvancedIncubatorConfig.ID: return EnableAdvancedIncubator;
                case AutoHarvesterConfig.ID: return EnableAutoHarvester;
                case LifeSupportConfig.ID: return EnableLifeSupport;
                default: return true;
            }
        }
    }
}
