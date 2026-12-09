using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace FlydoUpgrades
{
    [JsonObject(MemberSerialization.OptIn)]
    [ConfigFile("config.json", true, true)]
    [RestartRequired]
    public sealed class FlydoUpgradesOptions
    {
        internal const string Prefix = "STRINGS.FLYDOUPGRADES.OPTIONS.";
        private const string CatGeneral = Prefix + "CAT_GENERAL";
        private const string CatWaterproof = Prefix + "CAT_WATERPROOF";
        private const string CatHeavy = Prefix + "CAT_HEAVY";
        private const string CatFast = Prefix + "CAT_FAST";
        private const string CatStation = Prefix + "CAT_STATION";

        private static FlydoUpgradesOptions instance;

        public static FlydoUpgradesOptions Instance => instance ?? (instance = new FlydoUpgradesOptions());

        public static void Load() => instance = POptions.ReadSettings<FlydoUpgradesOptions>() ?? new FlydoUpgradesOptions();

        [Option(Prefix + "ENABLE_WATERPROOF.NAME", Prefix + "ENABLE_RECIPE.TOOLTIP", CatGeneral)]
        [RequireDLC("DLC5_ID")]
        [JsonProperty]
        public bool EnableWaterproof { get; set; } = true;

        [Option(Prefix + "ENABLE_HEAVY.NAME", Prefix + "ENABLE_RECIPE.TOOLTIP", CatGeneral)]
        [JsonProperty]
        public bool EnableHeavy { get; set; } = true;

        [Option(Prefix + "ENABLE_FAST.NAME", Prefix + "ENABLE_RECIPE.TOOLTIP", CatGeneral)]
        [JsonProperty]
        public bool EnableFast { get; set; } = true;

        [Option(Prefix + "ENABLE_STATION.NAME", Prefix + "ENABLE_STATION.TOOLTIP", CatGeneral)]
        [JsonProperty]
        public bool EnableStation { get; set; } = true;

        [Option(Prefix + "WATERPROOF_RUBBER.NAME", Prefix + "WATERPROOF_RUBBER.TOOLTIP", CatWaterproof)]
        [RequireDLC("DLC5_ID")]
        [Limit(1, 1000)]
        [JsonProperty]
        public float WaterproofRubberKg { get; set; } = 100f;

        [Option(Prefix + "WATERPROOF_LIQUID_SPEED.NAME", Prefix + "WATERPROOF_LIQUID_SPEED.TOOLTIP", CatWaterproof)]
        [RequireDLC("DLC5_ID")]
        [Limit(0.25, 5)]
        [JsonProperty]
        public float WaterproofLiquidSpeed { get; set; } = 1.5f;

        [Option(Prefix + "HEAVY_STEEL.NAME", Prefix + "HEAVY_STEEL.TOOLTIP", CatHeavy)]
        [Limit(1, 1000)]
        [JsonProperty]
        public float HeavySteelKg { get; set; } = 200f;

        [Option(Prefix + "HEAVY_CARRY.NAME", Prefix + "HEAVY_CARRY.TOOLTIP", CatHeavy)]
        [Limit(0.25, 20)]
        [JsonProperty]
        public float HeavyCarry { get; set; } = 3f;

        [Option(Prefix + "HEAVY_SPEED.NAME", Prefix + "HEAVY_SPEED.TOOLTIP", CatHeavy)]
        [Limit(0.1, 5)]
        [JsonProperty]
        public float HeavySpeed { get; set; } = 0.8f;

        [Option(Prefix + "FAST_ALUMINUM.NAME", Prefix + "FAST_ALUMINUM.TOOLTIP", CatFast)]
        [Limit(1, 1000)]
        [JsonProperty]
        public float FastAluminumKg { get; set; } = 150f;

        [Option(Prefix + "FAST_SPEED.NAME", Prefix + "FAST_SPEED.TOOLTIP", CatFast)]
        [Limit(0.1, 10)]
        [JsonProperty]
        public float FastSpeed { get; set; } = 2f;

        [Option(Prefix + "FAST_CARRY.NAME", Prefix + "FAST_CARRY.TOOLTIP", CatFast)]
        [Limit(0.05, 5)]
        [JsonProperty]
        public float FastCarry { get; set; } = 0.5f;

        [Option(Prefix + "STATION_THRESHOLD.NAME", Prefix + "STATION_THRESHOLD.TOOLTIP", CatStation)]
        [Limit(5, 90)]
        [JsonProperty]
        public int StationThresholdPercent { get; set; } = 30;

        [Option(Prefix + "STATION_CAPACITY.NAME", Prefix + "STATION_CAPACITY.TOOLTIP", CatStation)]
        [Limit(1, 100)]
        [JsonProperty]
        public int StationBankSlots { get; set; } = 10;
    }
}
