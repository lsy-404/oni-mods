using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace RanchPlus
{
    public sealed partial class RanchPlusOptions
    {
        [Option(Prefix + "LIFE_PREVENT_LETHAL.NAME", Prefix + "LIFE_PREVENT_LETHAL.TOOLTIP", Prefix + "CAT_LIFESUPPORT")]
        [JsonProperty]
        public bool LifeSupportPreventLethal { get; set; } = true;

        [Option(Prefix + "LIFE_RADIUS.NAME", Prefix + "LIFE_RADIUS.TOOLTIP", Prefix + "CAT_LIFESUPPORT")]
        [Limit(1, 60)]
        [JsonProperty]
        public float LifeSupportRadius { get; set; } = 10f;

        [Option(Prefix + "LIFE_WATTS.NAME", Prefix + "LIFE_WATTS.TOOLTIP", Prefix + "CAT_LIFESUPPORT")]
        [Limit(0, 200)]
        [JsonProperty]
        public float LifeSupportWattsPerEntity { get; set; } = 5f;

        [Option(Prefix + "LIFE_HEAL.NAME", Prefix + "LIFE_HEAL.TOOLTIP", Prefix + "CAT_LIFESUPPORT")]
        [Limit(0, 200)]
        [JsonProperty]
        public float LifeSupportHealPerCycle { get; set; } = 25f;

        [Option(Prefix + "LIFE_TEMP_RATE.NAME", Prefix + "LIFE_TEMP_RATE.TOOLTIP", Prefix + "CAT_LIFESUPPORT")]
        [Limit(0, 5)]
        [JsonProperty]
        public float LifeSupportTemperatureRate { get; set; } = 0.1f;

        [Option(Prefix + "LIFE_MARGIN.NAME", Prefix + "LIFE_MARGIN.TOOLTIP", Prefix + "CAT_LIFESUPPORT")]
        [Limit(0, 20)]
        [JsonProperty]
        public float LifeSupportComfortMargin { get; set; } = 5f;
    }
}
