using UnityEngine;

namespace FlydoUpgrades
{
    // One specialised Flydo: its prefab, stats and the recipe that upgrades a normal Flydo into it.
    internal sealed class FlydoVariant
    {
        public const string WaterproofId = "FlydoUpgradesWaterproof";
        public const string HeavyId = "FlydoUpgradesHeavy";
        public const string FastId = "FlydoUpgradesFast";

        private static FlydoVariant[] all;

        public string Id;
        public string Key;
        public Color32 Tint;
        public float CarryMultiplier = 1f;
        public float SpeedMultiplier = 1f;
        public float LiquidSpeedMultiplier = 1f;
        public bool Waterproof;
        public string[] RequiredDlc;
        public bool RecipeEnabled;
        public SimHashes Material;
        public float MaterialKg;
        public float RecipeTimeMultiplier = 4f;

        public string Name => ModStrings.Get("STRINGS.FLYDOUPGRADES." + Key + ".NAME");
        public string Description => ModStrings.Get("STRINGS.FLYDOUPGRADES." + Key + ".DESC");

        public static FlydoVariant[] All => all ?? (all = Build());

        public static bool IsVariant(Tag prefabTag)
        {
            foreach (FlydoVariant variant in All)
                if (prefabTag == variant.Id)
                    return true;
            return false;
        }

        private static FlydoVariant[] Build()
        {
            FlydoUpgradesOptions o = FlydoUpgradesOptions.Instance;
            return new[]
            {
                new FlydoVariant
                {
                    Id = WaterproofId,
                    Key = "WATERPROOF",
                    Tint = new Color32(150, 215, 255, 255),
                    LiquidSpeedMultiplier = o.WaterproofLiquidSpeed,
                    Waterproof = true,
                    RequiredDlc = new[] { "DLC3_ID", "DLC5_ID" },
                    RecipeEnabled = o.EnableWaterproof,
                    Material = SimHashes.Rubber,
                    MaterialKg = o.WaterproofRubberKg,
                },
                new FlydoVariant
                {
                    Id = HeavyId,
                    Key = "HEAVY",
                    Tint = new Color32(255, 190, 140, 255),
                    CarryMultiplier = o.HeavyCarry,
                    SpeedMultiplier = o.HeavySpeed,
                    RequiredDlc = DlcManager.DLC3,
                    RecipeEnabled = o.EnableHeavy,
                    Material = SimHashes.Steel,
                    MaterialKg = o.HeavySteelKg,
                },
                new FlydoVariant
                {
                    Id = FastId,
                    Key = "FAST",
                    Tint = new Color32(255, 150, 160, 255),
                    CarryMultiplier = o.FastCarry,
                    SpeedMultiplier = o.FastSpeed,
                    RequiredDlc = DlcManager.DLC3,
                    RecipeEnabled = o.EnableFast,
                    Material = SimHashes.Aluminum,
                    MaterialKg = o.FastAluminumKg,
                },
            };
        }
    }
}
