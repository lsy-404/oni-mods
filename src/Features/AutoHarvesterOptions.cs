using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace RanchPlus
{
    public sealed partial class RanchPlusOptions
    {
        private const string CatHarvester = Prefix + "CAT_HARVESTER";

        [Option(Prefix + "HARV_TIME.NAME", Prefix + "HARV_TIME.TOOLTIP", CatHarvester)]
        [Limit(0.5, 60)]
        [JsonProperty]
        public float HarvesterTime { get; set; } = 8f;

        [Option(Prefix + "HARV_RANGE.NAME", Prefix + "HARV_RANGE.TOOLTIP", CatHarvester)]
        [Limit(1, 64)]
        [JsonProperty]
        public int HarvesterRange { get; set; } = 10;

        [Option(Prefix + "HARV_BASE_WATTS.NAME", Prefix + "HARV_BASE_WATTS.TOOLTIP", CatHarvester, Format = "F0")]
        [Limit(0, 1000)]
        [JsonProperty]
        public float HarvesterBaseWatts { get; set; } = 60f;

        [Option(Prefix + "HARV_BASE_DISTANCE.NAME", Prefix + "HARV_BASE_DISTANCE.TOOLTIP", CatHarvester)]
        [Limit(1, 64)]
        [JsonProperty]
        public int HarvesterBaseDistance { get; set; } = 8;

        [Option(Prefix + "HARV_STEP_WATTS.NAME", Prefix + "HARV_STEP_WATTS.TOOLTIP", CatHarvester, Format = "F0")]
        [Limit(0, 200)]
        [JsonProperty]
        public float HarvesterWattsPerStep { get; set; } = 20f;

        [Option(Prefix + "HARV_FARM_TILE_WATTS.NAME", Prefix + "HARV_FARM_TILE_WATTS.TOOLTIP", CatHarvester, Format = "F0")]
        [Limit(0, 200)]
        [JsonProperty]
        public float HarvesterFarmTileWatts { get; set; } = 10f;

        [Option(Prefix + "HARV_SOLID_TILE_WATTS.NAME", Prefix + "HARV_SOLID_TILE_WATTS.TOOLTIP", CatHarvester, Format = "F0")]
        [Limit(0, 200)]
        [JsonProperty]
        public float HarvesterSolidTileWatts { get; set; } = 20f;

        [Option(Prefix + "HARV_STORAGE.NAME", Prefix + "HARV_STORAGE.TOOLTIP", CatHarvester, Format = "F0")]
        [Limit(10, 5000)]
        [JsonProperty]
        public float HarvesterStorageKg { get; set; } = 400f;

        [Option(Prefix + "HARV_COOLING_WATTS.NAME", Prefix + "HARV_COOLING_WATTS.TOOLTIP", CatHarvester, Format = "F0")]
        [Limit(0, 1000)]
        [JsonProperty]
        public float HarvesterCoolingWatts { get; set; } = 120f;

        [Option(Prefix + "HARV_STEADY_WATTS.NAME", Prefix + "HARV_STEADY_WATTS.TOOLTIP", CatHarvester, Format = "F0")]
        [Limit(0, 1000)]
        [JsonProperty]
        public float HarvesterSteadyWatts { get; set; } = 20f;
    }
}
