using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace RanchPlus
{
    public sealed partial class RanchPlusOptions
    {
        private const string CatFeeder = Prefix + "CAT_FEEDER";

        [Option(Prefix + "FEEDER_CRITTER_STORAGE.NAME", Prefix + "FEEDER_CRITTER_STORAGE.TOOLTIP", CatFeeder)]
        [Limit(100, 100000)]
        [JsonProperty]
        public float CritterFeederStorageKg { get; set; } = 2000f;

        [Option(Prefix + "FEEDER_FISH_STORAGE.NAME", Prefix + "FEEDER_FISH_STORAGE.TOOLTIP", CatFeeder)]
        [Limit(50, 100000)]
        [JsonProperty]
        public float FishFeederStorageKg { get; set; } = 200f;

        [Option(Prefix + "FEEDER_FRIDGE_WATTS.NAME", Prefix + "FEEDER_FRIDGE_WATTS.TOOLTIP", CatFeeder)]
        [Limit(0, 10000)]
        [JsonProperty]
        public float FeederFridgeWatts { get; set; } = 120f;

        [Option(Prefix + "FEEDER_LOW_PERCENT.NAME", Prefix + "FEEDER_LOW_PERCENT.TOOLTIP", CatFeeder)]
        [Limit(1, 100)]
        [JsonProperty]
        public float FeederLowPercent { get; set; } = 10f;
    }
}
