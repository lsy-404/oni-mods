
namespace RanchPlus
{
    internal static class ModStrings
    {
        private static bool chinese;

        public static void Register()
        {
            var locale = Localization.GetLocale();
            chinese = locale != null && locale.Code != null && locale.Code.StartsWith("zh");

            Building(SpaceExpanderConfig.ID,
                "Space Expander", "空间拓展器",
                "Bends the room checks of its cavity so critters and rooms feel larger than they are.",
                "改写所在空腔的判定，让小动物和房间感觉空间比实际更大。",
                "Auto mode grows the land space, water space and room size checks to exactly what the critters here need, at 1.25 W per cell (the largest of the three). Overload mode draws a fixed 1000 W and makes all three unlimited.",
                "自动模式：按当前小动物所需，自动补足陆地空间、水域空间和房间大小判定，按 1.25 W/格计费（取三者最大值）。过载模式：固定 1000 W，三项判定均无限。");

            Building(AutoGroomerConfig.ID,
                "Auto Groomer", "自动抚摸机",
                "Grooms critters in its stable without a rancher.",
                "无需复制人即可照料畜舍内的小动物。",
                "Grooms land critters in the same stable remotely. Idles at 20 W and draws +40 W for every critter being groomed. The number of critters groomed at once is adjustable from 1 to 16, or unlimited.",
                "远程照料同一畜舍内的陆地小动物。待机 20 W，每同时照料一只 +40 W。同时照料数量可设为 1-16 或无限。");

            Building(AutoGroomerAquaticConfig.ID,
                "Aquatic Auto Groomer", "水域自动抚摸机",
                "Grooms swimming critters in its stable without a rancher.",
                "无需复制人即可照料畜舍内的水生小动物。",
                "Grooms swimming critters in the same stable remotely. Idles at 20 W and draws +40 W for every critter being groomed. The number of critters groomed at once is adjustable from 1 to 16, or unlimited.",
                "远程照料同一畜舍内的水生小动物。待机 20 W，每同时照料一只 +40 W。同时照料数量可设为 1-16 或无限。");

            Building(AutoFertilizerConfig.ID,
                "Auto Fertilizer", "自动施肥机",
                "Turns Fertilizer into Micronutrient Fertilizer and tends nearby plants through walls.",
                "把化肥合成微量营养肥，并隔墙为附近作物施肥。",
                "Synthesizes 1 Micronutrient Fertilizer from 6 kg Fertilizer every 5 s (120 W). Tends plants within a 21x21 area, ignoring walls: 60 W within 8 tiles, +20 W per further 8 tiles, +10 W per farm tile and +20 W per other solid tile in the way.",
                "每 5 秒用 6 kg 化肥合成 1 份微量营养肥（120 W）。为 21x21 范围内的作物施肥，无视墙体：8 格内 60 W，每远 8 格 +20 W，路径上每格农田 +10 W、其他实心墙 +20 W。");

            Add("STRINGS.RANCHPLUS.EXPANDER.STATUS", "Expanding: land +{0} / water +{1} / room +{2}", "拓展中：陆地 +{0} / 水域 +{1} / 房间 +{2}");
            Add("STRINGS.RANCHPLUS.EXPANDER.STATUS_TOOLTIP", "Power draw is 1.25 W per cell of the largest bonus.", "功耗 = 1.25 W × 三项中最大的加成格数。");
            Add("STRINGS.RANCHPLUS.EXPANDER.OVERLOAD_STATUS", "Overload: unlimited space", "过载：空间无限");
            Add("STRINGS.RANCHPLUS.EXPANDER.STANDBY", "Standby: another expander serves this cavity", "待机：本空腔已有其他拓展器生效");
            Add("STRINGS.RANCHPLUS.EXPANDER.OVERLOAD_ON", "Overload Mode", "过载模式");
            Add("STRINGS.RANCHPLUS.EXPANDER.OVERLOAD_OFF", "Auto Mode", "自动模式");
            Add("STRINGS.RANCHPLUS.EXPANDER.OVERLOAD_ON_TOOLTIP", "Switch to overload: fixed 1000 W, unlimited space.", "切换到过载模式：固定 1000 W，空间无限。");
            Add("STRINGS.RANCHPLUS.EXPANDER.OVERLOAD_OFF_TOOLTIP", "Switch back to auto: 1.25 W per needed cell.", "切回自动模式：按所需格数 1.25 W/格。");
            Add("STRINGS.RANCHPLUS.UNLIMITED", "Unlimited", "无限");

            Add("STRINGS.RANCHPLUS.GROOMER.SLIDER_TITLE", "Critters groomed at once", "同时照料数量");
            Add("STRINGS.RANCHPLUS.GROOMER.SLIDER_UNITS", "", "");
            Add("STRINGS.RANCHPLUS.GROOMER.SLIDER_TOOLTIP", "Groom up to {0} critters at the same time (+40 W each). The far right is unlimited.", "最多同时照料 {0} 只（每只 +40 W）。最右端为无限。");
            Add("STRINGS.RANCHPLUS.GROOMER.STATUS", "Grooming {0} / {1}", "照料中 {0} / {1}");
            Add("STRINGS.RANCHPLUS.GROOMER.STATUS_TOOLTIP", "Critters currently being groomed / gear limit.", "当前照料数量 / 挡位上限。");
            Add("STRINGS.RANCHPLUS.GROOMER.NO_STABLE", "Needs a Stable", "需要位于畜舍");

            Add("STRINGS.RANCHPLUS.FERTILIZER.STATUS", "Micronutrient: {0} / {1}", "微量营养肥：{0} / {1}");
            Add("STRINGS.RANCHPLUS.FERTILIZER.STATUS_TOOLTIP", "Stored Micronutrient Fertilizer doses.", "已合成待用的微量营养肥份数。");
            Add("STRINGS.RANCHPLUS.FERTILIZER.TENDING", "Tending {0} ({1} W)", "正在施肥：{0}（{1} W）");
            Add("STRINGS.RANCHPLUS.FERTILIZER.TENDING_TOOLTIP", "60 W within 8 tiles, +20 W per further 8 tiles, +10 W per farm tile and +20 W per solid tile in the way.", "8 格内 60 W，每远 8 格 +20 W，路径上每格农田 +10 W、其他实心墙 +20 W。");
        }

        public static string Get(string key) => Strings.Get(key).String;

        private static void Building(string id, string nameEn, string nameZh, string descEn, string descZh, string effectEn, string effectZh)
        {
            string prefix = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            Add(prefix + ".NAME", STRINGS.UI.FormatAsLink(nameEn, id), STRINGS.UI.FormatAsLink(nameZh, id));
            Add(prefix + ".DESC", descEn, descZh);
            Add(prefix + ".EFFECT", effectEn, effectZh);
        }

        private static void Add(string key, string en, string zh)
        {
            Strings.Add(key, chinese ? zh : en);
        }
    }
}
