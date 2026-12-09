using System.Collections.Generic;
using UnityEngine;

namespace FlydoUpgrades
{
    internal enum FlydoBase
    {
        Battery,
        Fuel,
    }

    // One upgrade that can be applied to either base Flydo.
    internal sealed class FlydoUpgrade
    {
        public string Key;
        public string IdSuffix;
        public Color32 Tint;
        public float CarryMultiplier = 1f;
        public float SpeedMultiplier = 1f;
        public float LiquidSpeedMultiplier = 1f;
        public bool Submersible;
        public bool Armoured;
        public string[] RequiredDlc;
        public bool Enabled;
        public Tag Material;
        public float MaterialKg;
        public string MaterialName;

        private static FlydoUpgrade[] all;

        public static FlydoUpgrade[] All => all ?? (all = Build());

        private static FlydoUpgrade[] Build()
        {
            FlydoUpgradesOptions o = FlydoUpgradesOptions.Instance;
            return new[]
            {
                new FlydoUpgrade
                {
                    Key = "WATERPROOF", IdSuffix = "Waterproof", Tint = new Color32(150, 215, 255, 255),
                    LiquidSpeedMultiplier = o.WaterproofLiquidSpeed, Submersible = true,
                    RequiredDlc = DlcManager.DLC5, Enabled = o.EnableWaterproof,
                    Material = SimHashes.Rubber.CreateTag(), MaterialKg = o.WaterproofRubberKg,
                },
                new FlydoUpgrade
                {
                    Key = "HEAVY", IdSuffix = "Heavy", Tint = new Color32(255, 190, 140, 255),
                    CarryMultiplier = o.HeavyCarry, SpeedMultiplier = o.HeavySpeed,
                    Enabled = o.EnableHeavy, Material = SimHashes.Steel.CreateTag(), MaterialKg = o.HeavySteelKg,
                },
                new FlydoUpgrade
                {
                    Key = "FAST", IdSuffix = "Fast", Tint = new Color32(255, 150, 160, 255),
                    CarryMultiplier = o.FastCarry, SpeedMultiplier = o.FastSpeed,
                    Enabled = o.EnableFast, Material = SimHashes.Aluminum.CreateTag(), MaterialKg = o.FastAluminumKg,
                },
                new FlydoUpgrade
                {
                    Key = "INSULATED", IdSuffix = "Insulated", Tint = new Color32(200, 235, 170, 255),
                    Submersible = true, Enabled = o.EnableInsulated,
                    Material = new Tag("BasicFabric"), MaterialKg = o.InsulatedFiberKg,
                },
                new FlydoUpgrade
                {
                    Key = "ARMOURED", IdSuffix = "Armoured", Tint = new Color32(190, 190, 215, 255),
                    Armoured = true, RequiredDlc = DlcManager.DLC4, Enabled = o.EnableArmoured,
                    Material = SimHashes.Iridium.CreateTag(), MaterialKg = o.ArmouredIridiumKg,
                },
            };
        }
    }

    // A Flydo prefab this mod creates: the fuel base or an upgraded version of either base.
    internal sealed class FlydoSpec
    {
        public const string FuelBaseId = "FlydoUpgradesFuel";

        private static readonly Color32 FuelTint = new Color32(255, 225, 150, 255);

        private static FlydoSpec[] all;

        public string Id;
        public string Key;
        public FlydoBase Base;
        public FlydoUpgrade Upgrade;
        public Color32 Tint;
        public string[] RequiredDlc;

        public string Name => ModStrings.Get("STRINGS.FLYDOUPGRADES." + Key + ".NAME");
        public string Description => ModStrings.Get("STRINGS.FLYDOUPGRADES." + Key + ".DESC");

        public bool IsFuel => Base == FlydoBase.Fuel;

        public static FlydoSpec[] All => all ?? (all = Build());

        public static FlydoSpec Find(Tag prefabTag)
        {
            foreach (FlydoSpec spec in All)
                if (prefabTag == spec.Id)
                    return spec;
            return null;
        }

        private static FlydoSpec[] Build()
        {
            var list = new List<FlydoSpec>
            {
                new FlydoSpec { Id = FuelBaseId, Key = "FUEL", Base = FlydoBase.Fuel, Tint = FuelTint, RequiredDlc = DlcManager.DLC3 },
            };
            foreach (FlydoUpgrade upgrade in FlydoUpgrade.All)
            {
                list.Add(new FlydoSpec
                {
                    Id = "FlydoUpgradesBattery" + upgrade.IdSuffix,
                    Key = upgrade.Key,
                    Base = FlydoBase.Battery,
                    Upgrade = upgrade,
                    Tint = upgrade.Tint,
                    RequiredDlc = Dlcs(upgrade),
                });
                list.Add(new FlydoSpec
                {
                    Id = "FlydoUpgradesFuel" + upgrade.IdSuffix,
                    Key = "FUEL_" + upgrade.Key,
                    Base = FlydoBase.Fuel,
                    Upgrade = upgrade,
                    Tint = Multiply(upgrade.Tint, FuelTint),
                    RequiredDlc = Dlcs(upgrade),
                });
            }
            return list.ToArray();
        }

        private static string[] Dlcs(FlydoUpgrade upgrade)
        {
            if (upgrade.RequiredDlc == null)
                return DlcManager.DLC3;
            var ids = new List<string>(DlcManager.DLC3);
            ids.AddRange(upgrade.RequiredDlc);
            return ids.ToArray();
        }

        private static Color32 Multiply(Color32 a, Color32 b) =>
            new Color32((byte)(a.r * b.r / 255), (byte)(a.g * b.g / 255), (byte)(a.b * b.b / 255), 255);
    }
}
