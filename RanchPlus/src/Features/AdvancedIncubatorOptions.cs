using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace RanchPlus
{
    public sealed partial class RanchPlusOptions
    {
        private const string CatIncubator = Prefix + "CAT_INCUBATOR";

        [Option(Prefix + "INCUBATOR_LULLABY.NAME", Prefix + "INCUBATOR_LULLABY.TOOLTIP", CatIncubator)]
        [JsonProperty]
        public bool IncubatorLullaby { get; set; } = true;

        [Option(Prefix + "INCUBATOR_STASIS.NAME", Prefix + "INCUBATOR_STASIS.TOOLTIP", CatIncubator)]
        [JsonProperty]
        public bool IncubatorStasis { get; set; } = true;

        [Option(Prefix + "INCUBATOR_HIDE_EGGS.NAME", Prefix + "INCUBATOR_HIDE_EGGS.TOOLTIP", CatIncubator)]
        [JsonProperty]
        public bool IncubatorHideEggs { get; set; } = true;

        [Option(Prefix + "INCUBATOR_MAX_EGGS.NAME", Prefix + "INCUBATOR_MAX_EGGS.TOOLTIP", CatIncubator)]
        [Limit(1, 64)]
        [JsonProperty]
        public float IncubatorMaxEggs { get; set; } = 8f;

        [Option(Prefix + "INCUBATOR_STORAGE.NAME", Prefix + "INCUBATOR_STORAGE.TOOLTIP", CatIncubator, Format = "F0")]
        [Limit(10, 5000)]
        [JsonProperty]
        public float IncubatorStorageKg { get; set; } = 1000f;

        [Option(Prefix + "INCUBATOR_WATTS_PER_EGG.NAME", Prefix + "INCUBATOR_WATTS_PER_EGG.TOOLTIP", CatIncubator, Format = "F0")]
        [Limit(0, 2000)]
        [JsonProperty]
        public float IncubatorWattsPerEgg { get; set; } = 240f;
    }
}
