using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace RanchPlus
{
    public sealed partial class RanchPlusOptions
    {
        private const string CatFeeder = Prefix + "CAT_FEEDER";

        [Option(Prefix + "FEEDER_PRESERVE.NAME", Prefix + "FEEDER_PRESERVE.TOOLTIP", CatFeeder)]
        [JsonProperty]
        public bool FeederPreserve { get; set; } = true;

        [Option(Prefix + "FEEDER_CRITTER_STORAGE.NAME", Prefix + "FEEDER_CRITTER_STORAGE.TOOLTIP", CatFeeder, Format = "F0")]
        [Limit(100, 10000)]
        [JsonProperty]
        public float CritterFeederStorageKg { get; set; } = 2000f;

        [Option(Prefix + "FEEDER_FISH_STORAGE.NAME", Prefix + "FEEDER_FISH_STORAGE.TOOLTIP", CatFeeder, Format = "F0")]
        [Limit(50, 2000)]
        [JsonProperty]
        public float FishFeederStorageKg { get; set; } = 200f;

        [Option(Prefix + "FEEDER_COOLING_WATTS.NAME", Prefix + "FEEDER_COOLING_WATTS.TOOLTIP", CatFeeder, Format = "F0")]
        [Limit(0, 1000)]
        [JsonProperty]
        public float FeederCoolingWatts { get; set; } = 120f;

        [Option(Prefix + "FEEDER_STEADY_WATTS.NAME", Prefix + "FEEDER_STEADY_WATTS.TOOLTIP", CatFeeder, Format = "F0")]
        [Limit(0, 1000)]
        [JsonProperty]
        public float FeederSteadyWatts { get; set; } = 20f;

        [Option(Prefix + "FEEDER_LOW_PERCENT.NAME", Prefix + "FEEDER_LOW_PERCENT.TOOLTIP", CatFeeder)]
        [Limit(1, 100)]
        [JsonProperty]
        public float FeederLowPercent { get; set; } = 10f;
    }
}
