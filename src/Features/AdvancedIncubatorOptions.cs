using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace RanchPlus
{
    public sealed partial class RanchPlusOptions
    {
        private const string CatIncubator = Prefix + "CAT_INCUBATOR";

        [Option(Prefix + "INCUBATOR_MAX_EGGS.NAME", Prefix + "INCUBATOR_MAX_EGGS.TOOLTIP", CatIncubator)]
        [Limit(1, 64)]
        [JsonProperty]
        public float IncubatorMaxEggs { get; set; } = 8f;

        [Option(Prefix + "INCUBATOR_STORAGE.NAME", Prefix + "INCUBATOR_STORAGE.TOOLTIP", CatIncubator)]
        [Limit(10, 100000)]
        [JsonProperty]
        public float IncubatorStorageKg { get; set; } = 1000f;

        [Option(Prefix + "INCUBATOR_WATTS_PER_EGG.NAME", Prefix + "INCUBATOR_WATTS_PER_EGG.TOOLTIP", CatIncubator)]
        [Limit(0, 10000)]
        [JsonProperty]
        public float IncubatorWattsPerEgg { get; set; } = 240f;
    }
}
