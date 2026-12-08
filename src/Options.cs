using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace RanchPlus
{
    [JsonObject(MemberSerialization.OptIn)]
    [ConfigFile("config.json", true, true)]
    [RestartRequired]
    public sealed partial class RanchPlusOptions
    {
        internal const string Prefix = "STRINGS.RANCHPLUS.OPTIONS.";
        private const string CatExpander = Prefix + "CAT_EXPANDER";
        private const string CatRancher = Prefix + "CAT_RANCHER";
        private const string CatFertilizer = Prefix + "CAT_FERTILIZER";
        private const string CatGeneral = Prefix + "CAT_GENERAL";

        private static RanchPlusOptions instance;

        public static RanchPlusOptions Instance => instance ?? (instance = new RanchPlusOptions());

        public static void Load() => instance = POptions.ReadSettings<RanchPlusOptions>() ?? new RanchPlusOptions();

        [Option(Prefix + "NUCLEAR_COST.NAME", Prefix + "NUCLEAR_COST.TOOLTIP", CatGeneral)]
        [RequireDLC(DlcManager.EXPANSION1_ID)]
        [Limit(0, 1000)]
        [JsonProperty]
        public float NuclearResearchCost { get; set; } = 20f;

        [Option(Prefix + "CRITTER_WATTS_PER_CELL.NAME", Prefix + "CRITTER_WATTS_PER_CELL.TOOLTIP", CatExpander)]
        [Limit(0, 100)]
        [JsonProperty]
        public float CritterWattsPerCell { get; set; } = 1.25f;

        [Option(Prefix + "CRITTER_MAX_WATTS.NAME", Prefix + "CRITTER_MAX_WATTS.TOOLTIP", CatExpander)]
        [Limit(0, 100000)]
        [JsonProperty]
        public float CritterMaxWatts { get; set; } = 1000f;

        [Option(Prefix + "ROOM_WATTS_PER_CELL.NAME", Prefix + "ROOM_WATTS_PER_CELL.TOOLTIP", CatExpander)]
        [Limit(0, 100)]
        [JsonProperty]
        public float RoomWattsPerCell { get; set; } = 2.5f;

        [Option(Prefix + "ROOM_MAX_WATTS.NAME", Prefix + "ROOM_MAX_WATTS.TOOLTIP", CatExpander)]
        [Limit(0, 100000)]
        [JsonProperty]
        public float RoomMaxWatts { get; set; } = 200f;

        [Option(Prefix + "RANCH_IDLE_WATTS.NAME", Prefix + "RANCH_IDLE_WATTS.TOOLTIP", CatRancher)]
        [Limit(0, 10000)]
        [JsonProperty]
        public float RanchIdleWatts { get; set; } = 20f;

        [Option(Prefix + "GROOM_WATTS.NAME", Prefix + "GROOM_WATTS.TOOLTIP", CatRancher)]
        [Limit(0, 10000)]
        [JsonProperty]
        public float GroomWattsPerCritter { get; set; } = 0f;

        [Option(Prefix + "SHEAR_WATTS.NAME", Prefix + "SHEAR_WATTS.TOOLTIP", CatRancher)]
        [Limit(0, 10000)]
        [JsonProperty]
        public float ShearWattsPerCritter { get; set; } = 60f;

        [Option(Prefix + "MILK_WATTS.NAME", Prefix + "MILK_WATTS.TOOLTIP", CatRancher)]
        [Limit(0, 10000)]
        [JsonProperty]
        public float MilkWattsPerCritter { get; set; } = 0f;

        [Option(Prefix + "TURBO_MULTIPLIER.NAME", Prefix + "TURBO_MULTIPLIER.TOOLTIP", CatRancher)]
        [Limit(1, 10)]
        [JsonProperty]
        public float TurboPowerMultiplier { get; set; } = 1.5f;

        [Option(Prefix + "MAX_CONCURRENT.NAME", Prefix + "MAX_CONCURRENT.TOOLTIP", CatRancher)]
        [Limit(1, 64)]
        [JsonProperty]
        public int MaxConcurrent { get; set; } = 16;

        [Option(Prefix + "GROOM_TIME.NAME", Prefix + "GROOM_TIME.TOOLTIP", CatRancher)]
        [Limit(1, 600)]
        [JsonProperty]
        public float GroomTime { get; set; } = 12f;

        [Option(Prefix + "SHEAR_TIME.NAME", Prefix + "SHEAR_TIME.TOOLTIP", CatRancher)]
        [Limit(1, 600)]
        [JsonProperty]
        public float ShearTime { get; set; } = 12f;

        [Option(Prefix + "MILK_TIME.NAME", Prefix + "MILK_TIME.TOOLTIP", CatRancher)]
        [Limit(1, 600)]
        [JsonProperty]
        public float MilkTime { get; set; } = 20f;

        [Option(Prefix + "MILK_STORAGE.NAME", Prefix + "MILK_STORAGE.TOOLTIP", CatRancher)]
        [Limit(100, 100000)]
        [JsonProperty]
        public float MilkStorageKg { get; set; } = 1000f;

        [Option(Prefix + "SHEAR_STORAGE.NAME", Prefix + "SHEAR_STORAGE.TOOLTIP", CatRancher)]
        [Limit(10, 100000)]
        [JsonProperty]
        public float ShearStorageKg { get; set; } = 200f;

        [Option(Prefix + "FERT_PER_DOSE.NAME", Prefix + "FERT_PER_DOSE.TOOLTIP", CatFertilizer)]
        [Limit(0.1, 100)]
        [JsonProperty]
        public float FertilizerPerDose { get; set; } = 6f;

        [Option(Prefix + "FERT_CRAFT_TIME.NAME", Prefix + "FERT_CRAFT_TIME.TOOLTIP", CatFertilizer)]
        [Limit(0.5, 600)]
        [JsonProperty]
        public float CraftTime { get; set; } = 5f;

        [Option(Prefix + "FERT_CRAFT_WATTS.NAME", Prefix + "FERT_CRAFT_WATTS.TOOLTIP", CatFertilizer)]
        [Limit(0, 10000)]
        [JsonProperty]
        public float CraftWatts { get; set; } = 120f;

        [Option(Prefix + "FERT_TEND_TIME.NAME", Prefix + "FERT_TEND_TIME.TOOLTIP", CatFertilizer)]
        [Limit(0.5, 600)]
        [JsonProperty]
        public float TendTime { get; set; } = 10f;

        [Option(Prefix + "FERT_MAX_DOSES.NAME", Prefix + "FERT_MAX_DOSES.TOOLTIP", CatFertilizer)]
        [Limit(1, 1000)]
        [JsonProperty]
        public int MaxDoses { get; set; } = 10;

        [Option(Prefix + "FERT_OPERATE_TIME.NAME", Prefix + "FERT_OPERATE_TIME.TOOLTIP", CatFertilizer)]
        [Limit(1, 600)]
        [JsonProperty]
        public float OperateWorkTime { get; set; } = 15f;

        [Option(Prefix + "FERT_BONUS_CYCLES.NAME", Prefix + "FERT_BONUS_CYCLES.TOOLTIP", CatFertilizer)]
        [Limit(0.1, 10)]
        [JsonProperty]
        public float OperatorBonusCycles { get; set; } = 1f;

        [Option(Prefix + "FERT_STORAGE.NAME", Prefix + "FERT_STORAGE.TOOLTIP", CatFertilizer)]
        [Limit(10, 10000)]
        [JsonProperty]
        public float FertilizerStorageKg { get; set; } = 60f;

        [Option(Prefix + "FERT_RANGE.NAME", Prefix + "FERT_RANGE.TOOLTIP", CatFertilizer)]
        [Limit(1, 64)]
        [JsonProperty]
        public int Range { get; set; } = 10;

        [Option(Prefix + "FERT_BASE_WATTS.NAME", Prefix + "FERT_BASE_WATTS.TOOLTIP", CatFertilizer)]
        [Limit(0, 10000)]
        [JsonProperty]
        public float TendBaseWatts { get; set; } = 60f;

        [Option(Prefix + "FERT_BASE_DISTANCE.NAME", Prefix + "FERT_BASE_DISTANCE.TOOLTIP", CatFertilizer)]
        [Limit(1, 64)]
        [JsonProperty]
        public int TendBaseDistance { get; set; } = 8;

        [Option(Prefix + "FERT_STEP_WATTS.NAME", Prefix + "FERT_STEP_WATTS.TOOLTIP", CatFertilizer)]
        [Limit(0, 10000)]
        [JsonProperty]
        public float TendWattsPerStep { get; set; } = 20f;

        [Option(Prefix + "FERT_FARM_TILE_WATTS.NAME", Prefix + "FERT_FARM_TILE_WATTS.TOOLTIP", CatFertilizer)]
        [Limit(0, 10000)]
        [JsonProperty]
        public float FarmTileWatts { get; set; } = 10f;

        [Option(Prefix + "FERT_SOLID_TILE_WATTS.NAME", Prefix + "FERT_SOLID_TILE_WATTS.TOOLTIP", CatFertilizer)]
        [Limit(0, 10000)]
        [JsonProperty]
        public float SolidTileWatts { get; set; } = 20f;
    }
}
