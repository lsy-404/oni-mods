
namespace RanchPlus
{
    internal static class ModStrings
    {
        private static bool chinese;

        public static void Register()
        {
            var locale = Localization.GetLocale();
            chinese = locale != null && locale.Code != null && locale.Code.StartsWith("zh");

            Building(CritterSpaceExpanderConfig.ID,
                "Auto Ranch Expander", "自动畜牧拓展器",
                "Bends the space checks of its cavity so critters feel they have room to spare.",
                "改写所在空腔的空间判定，让小动物感觉空间充裕。",
                "Grows the land space and water space checks to exactly what the critters here need, at 1.25 W per cell (the larger of the two). Unlimited mode draws a fixed 1000 W and removes both limits.",
                "按当前小动物所需，自动补足陆地空间和水域空间判定，按 1.25 W/格计费（取两者较大值）。无限模式固定 1000 W，两项判定均无上限。");

            Building(RoomSpaceExpanderConfig.ID,
                "Auto Room Expander", "自动房间拓展器",
                "Lets an oversized room count as the room it is meant to be.",
                "让超出面积的房间仍能被认作它应有的房间类型。",
                "If the room meets every requirement of a room type (or its upgrade) except the maximum size, the size check is expanded by the smallest amount that lets it form, at 1.25 W per cell. Unlimited mode draws a fixed 1000 W and ignores maximum size.",
                "若房间满足某种房间（或其升级房间）除面积上限外的全部条件，就把面积判定扩展到刚好满足的最小值，按 1.25 W/格计费。无限模式固定 1000 W，忽略面积上限。");

            Rancher(AutoGroomerConfig.ID, "Auto Groomer", "自动抚摸机", "land critters", "陆地小动物", "grooms", "照料", 40);
            Rancher(AutoGroomerAquaticConfig.ID, "Aquatic Auto Groomer", "水域自动抚摸机", "swimming critters", "水生小动物", "grooms", "照料", 40);
            Rancher(AutoShearerConfig.ID, "Auto Shearer", "自动剪毛机", "land critters", "陆地小动物", "shears", "剪毛", 60);
            Rancher(AutoShearerAquaticConfig.ID, "Aquatic Auto Shearer", "水域自动剪毛机", "swimming critters", "水生小动物", "shears", "剪毛", 60);
            Rancher(AutoMilkerConfig.ID, "Auto Milker", "自动挤奶机", "land critters", "陆地小动物", "milks", "挤奶", 40);
            Rancher(AutoMilkerAquaticConfig.ID, "Aquatic Auto Milker", "水域自动挤奶机", "swimming critters", "水生小动物", "milks", "挤奶", 40);

            Building(AutoFertilizerConfig.ID,
                "Auto Fertilizer", "自动施肥机",
                "Turns Fertilizer into Micronutrient Fertilizer and tends nearby plants through walls.",
                "把化肥合成微量营养肥，并隔墙为附近作物施肥。",
                "Synthesizes 1 Micronutrient Fertilizer from 6 kg Fertilizer every 5 s (120 W). Tends plants within a 21x21 area, ignoring walls: 60 W within 8 tiles, +20 W per further 8 tiles, +10 W per farm tile and +20 W per other solid tile in the way.",
                "每 5 秒用 6 kg 化肥合成 1 份微量营养肥（120 W）。为 21x21 范围内的作物施肥，无视墙体：8 格内 60 W，每远 8 格 +20 W，路径上每格农田 +10 W、其他实心墙 +20 W。");

            Add("STRINGS.RANCHPLUS.EXPANDER.CRITTER_STATUS", "Expanding: land +{0} / water +{1}", "拓展中：陆地 +{0} / 水域 +{1}");
            Add("STRINGS.RANCHPLUS.EXPANDER.ROOM_STATUS", "Expanding room +{0} ({1})", "房间拓展 +{0}（{1}）");
            Add("STRINGS.RANCHPLUS.EXPANDER.STATUS_TOOLTIP", "Power draw is 1.25 W per expanded cell.", "功耗 = 1.25 W × 拓展格数。");
            Add("STRINGS.RANCHPLUS.EXPANDER.UNLIMITED_STATUS", "Unlimited mode", "无限模式");
            Add("STRINGS.RANCHPLUS.EXPANDER.UNLIMITED_TOOLTIP", "Fixed 1000 W, no size limit.", "固定 1000 W，无空间上限。");
            Add("STRINGS.RANCHPLUS.EXPANDER.STANDBY", "Standby: another expander serves this cavity", "待机：本空腔已有同类拓展器生效");

            Add("STRINGS.RANCHPLUS.RANCHER.SLIDER_TITLE", "Critters handled at once", "同时处理数量");
            Add("STRINGS.RANCHPLUS.RANCHER.SLIDER_TOOLTIP", "Handle up to {0} critters at the same time (+{1} W each).", "最多同时处理 {0} 只（每只 +{1} W）。");
            Add("STRINGS.RANCHPLUS.RANCHER.STATUS", "Working on {0} / {1}, queued {2}", "处理中 {0} / {1}，排队 {2}");
            Add("STRINGS.RANCHPLUS.RANCHER.STATUS_TOOLTIP", "Critters being handled / gear limit; queued critters wait for a free slot.", "正在处理 / 挡位上限；排队的小动物等待空位。");
            Add("STRINGS.RANCHPLUS.RANCHER.NO_STABLE", "Needs a Stable", "需要位于畜舍");

            Add("STRINGS.RANCHPLUS.FERTILIZER.STATUS", "Micronutrient: {0} / {1}", "微量营养肥：{0} / {1}");
            Add("STRINGS.RANCHPLUS.FERTILIZER.STATUS_TOOLTIP", "Stored Micronutrient Fertilizer doses.", "已合成待用的微量营养肥份数。");
            Add("STRINGS.RANCHPLUS.FERTILIZER.TENDING", "Tending {0} ({1} W)", "正在施肥：{0}（{1} W）");
            Add("STRINGS.RANCHPLUS.FERTILIZER.TENDING_TOOLTIP", "60 W within 8 tiles, +20 W per further 8 tiles, +10 W per farm tile and +20 W per solid tile in the way.", "8 格内 60 W，每远 8 格 +20 W，路径上每格农田 +10 W、其他实心墙 +20 W。");
        }

        public static string Get(string key) => Strings.Get(key).String;

        private static void Rancher(string id, string nameEn, string nameZh, string targetEn, string targetZh, string verbEn, string verbZh, int watts)
        {
            Building(id, nameEn, nameZh,
                $"Remotely {verbEn} {targetEn} in its stable without a rancher.",
                $"无需复制人，远程{verbZh}畜舍内的{targetZh}。",
                $"Counts as a ranching building for the Stable. Remotely {verbEn} {targetEn} in the same stable. Idles at 20 W and draws +{watts} W for every critter being handled; handles 1 to 16 critters at once.",
                $"可满足畜舍的畜牧建筑要求。远程{verbZh}同一畜舍内的{targetZh}。待机 20 W，每同时处理一只 +{watts} W；同时处理数量 1-16。");
        }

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
