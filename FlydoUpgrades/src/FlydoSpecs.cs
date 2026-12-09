using System.Collections.Generic;
using UnityEngine;

namespace FlydoUpgrades
{
    internal enum FlydoBase
    {
        Battery,
        Fuel,
        Radbolt,
    }

    // The errands a Flydo can be set to prefer; the values are stored in saves, so None stays first.
    internal enum FlydoPreferenceKind
    {
        None,
        Temperature,
        HeavyLoad,
        SmallJob,
        Liquid,
        Danger,
        Digging,
    }

    internal static class Dlc
    {
        public const string SpacedOut = "EXPANSION1_ID";
        public const string Bionic = "DLC3_ID";
        public const string Prehistoric = "DLC4_ID";
        public const string Aquatic = "DLC5_ID";

        public static readonly string[] None = new string[0];

        public static bool All(string[] ids)
        {
            foreach (string id in ids)
                if (!DlcManager.IsContentSubscribed(id))
                    return false;
            return true;
        }

        public static string[] Combine(string[] a, string[] b)
        {
            var ids = new List<string>(a);
            ids.AddRange(b);
            return ids.ToArray();
        }
    }

    // A recipe ingredient: one exact material, or any element of a class, offered as a choice in the recipe.
    internal sealed class MaterialChoice
    {
        // Chemical Processing - Industrial Overhaul tags its steel substitutes with this.
        private static readonly Tag HardenedAlloy = new Tag("AIO_HardenedAlloy");

        public static readonly MaterialChoice RefinedMetal = new MaterialChoice(Tag.Invalid, "REFINED_METAL", e => e.HasTag(GameTags.RefinedMetal));
        public static readonly MaterialChoice SteelClass = new MaterialChoice(Tag.Invalid, "STEEL", e => e.id == SimHashes.Steel || e.HasTag(HardenedAlloy));
        public static readonly MaterialChoice Plastic = new MaterialChoice(Tag.Invalid, "PLASTIC", e => e.HasTag(GameTags.Plastic));

        private readonly Tag single;
        private readonly string nameKey;
        private readonly System.Func<Element, bool> match;

        private MaterialChoice(Tag single, string nameKey, System.Func<Element, bool> match)
        {
            this.single = single;
            this.nameKey = nameKey;
            this.match = match;
        }

        public static MaterialChoice Of(Tag material) => new MaterialChoice(material, null, null);

        public string Name => nameKey == null ? single.ProperNameStripLink() : ModStrings.Get("STRINGS.FLYDOUPGRADES.MATERIAL." + nameKey);

        // Call once elements are loaded; the recipe manager later drops options without a prefab.
        public Tag[] Options()
        {
            if (match == null)
                return new[] { single };
            var options = new List<Tag>();
            if (match(ElementLoader.FindElementByHash(SimHashes.Steel)))
                options.Add(SimHashes.Steel.CreateTag());
            foreach (Element element in ElementLoader.elements)
                if (element.IsSolid && !element.disabled && element.id != SimHashes.Steel && match(element))
                    options.Add(element.tag);
            return options.ToArray();
        }
    }

    // One upgrade that can be applied to every base Flydo.
    internal sealed class FlydoUpgrade
    {
        public string Key;
        public string IdSuffix;
        public Color32 Tint;
        public FlydoPreferenceKind Preference;
        public float CarryMultiplier = 1f;
        public float SpeedMultiplier = 1f;
        public float LiquidSpeedMultiplier = 1f;
        public bool Submersible;
        public bool Armoured;
        public bool Insulated;
        public bool Digger;
        public string[] RequiredDlc = Dlc.None;
        public bool Enabled;
        public MaterialChoice Material;
        public float MaterialKg;
        public int Microchips;
        public string Booster;

        private static FlydoUpgrade[] all;

        public static FlydoUpgrade[] All => all ?? (all = Build());

        private static FlydoUpgrade[] Build()
        {
            FlydoUpgradesOptions o = FlydoUpgradesOptions.Instance;
            return new[]
            {
                new FlydoUpgrade
                {
                    Key = "WATERPROOF", IdSuffix = "Waterproof", Tint = new Color32(40, 255, 255, 255), Preference = FlydoPreferenceKind.Liquid,
                    LiquidSpeedMultiplier = o.WaterproofLiquidSpeed, Submersible = true,
                    RequiredDlc = new[] { Dlc.Aquatic }, Enabled = o.EnableWaterproof,
                    Material = MaterialChoice.Of(SimHashes.Rubber.CreateTag()), MaterialKg = o.WaterproofRubberKg,
                    Microchips = 1, Booster = BionicUpgradeComponentConfig.Booster_Mod_Swim,
                },
                new FlydoUpgrade
                {
                    Key = "HEAVY", IdSuffix = "Heavy", Tint = new Color32(251, 111, 43, 255), Preference = FlydoPreferenceKind.HeavyLoad,
                    CarryMultiplier = o.HeavyCarry, SpeedMultiplier = o.HeavySpeed,
                    Enabled = o.EnableHeavy, Material = MaterialChoice.SteelClass, MaterialKg = o.HeavySteelKg,
                    Microchips = 1, Booster = BionicUpgradeComponentConfig.Booster_Carry1,
                },
                new FlydoUpgrade
                {
                    Key = "FAST", IdSuffix = "Fast", Tint = new Color32(255, 67, 131, 255), Preference = FlydoPreferenceKind.SmallJob,
                    CarryMultiplier = o.FastCarry, SpeedMultiplier = o.FastSpeed,
                    Enabled = o.EnableFast, Material = MaterialChoice.RefinedMetal, MaterialKg = o.FastMetalKg,
                    Microchips = 1, Booster = BionicUpgradeComponentConfig.Booster_Carry1,
                },
                new FlydoUpgrade
                {
                    Key = "INSULATED", IdSuffix = "Insulated", Tint = new Color32(82, 239, 65, 255), Preference = FlydoPreferenceKind.Temperature,
                    Submersible = true, Insulated = true, Enabled = o.EnableInsulated,
                    Material = MaterialChoice.Of(new Tag("BasicFabric")), MaterialKg = o.InsulatedFiberKg,
                    Microchips = 1, Booster = BionicUpgradeComponentConfig.Booster_Suits1,
                },
                new FlydoUpgrade
                {
                    Key = "ARMOURED", IdSuffix = "Armoured", Tint = new Color32(167, 172, 189, 255), Preference = FlydoPreferenceKind.Danger,
                    Armoured = true, RequiredDlc = new[] { Dlc.Prehistoric }, Enabled = o.EnableArmoured,
                    Material = MaterialChoice.Of(SimHashes.Iridium.CreateTag()), MaterialKg = o.ArmouredIridiumKg,
                    Microchips = 1, Booster = BionicUpgradeComponentConfig.Booster_Dig1,
                },
                new FlydoUpgrade
                {
                    Key = "DIGGER", IdSuffix = "Digger", Tint = new Color32(70, 110, 255, 255), Preference = FlydoPreferenceKind.Digging,
                    Digger = true, SpeedMultiplier = o.DiggerSpeed, Enabled = o.EnableDigger,
                    Material = MaterialChoice.SteelClass, MaterialKg = o.DiggerSteelKg,
                    Microchips = 1, Booster = BionicUpgradeComponentConfig.Booster_Dig2,
                },
            };
        }
    }

    // A Flydo prefab this mod creates: the fuel or radbolt base, or an upgraded version of any base.
    internal sealed class FlydoSpec
    {
        public const string FuelBaseId = "FlydoUpgradesFuel";
        public const string RadboltBaseId = "FlydoUpgradesRadbolt";

        private const float UpgradeShare = 0.55f;

        private static readonly Color32 FuelTint = new Color32(250, 231, 64, 255);
        private static readonly Color32 RadboltTint = new Color32(178, 40, 198, 255);

        // Fuel and radbolt Flydos darken their upgrade colour so the three bases never share a shade.
        private const float FuelShade = 0.86f;
        private const float RadboltShade = 0.78f;

        private static FlydoSpec[] all;
        private static Dictionary<Tag, FlydoSpec> byId;

        public string Id;
        public string Key;
        public FlydoBase Base;
        public FlydoUpgrade Upgrade;
        public Color32 Tint;
        public string[] RequiredDlc;
        public int Microchips;
        public string Booster;

        public string Name => ModStrings.Get("STRINGS.FLYDOUPGRADES." + Key + ".NAME");
        public string Description => ModStrings.Get("STRINGS.FLYDOUPGRADES." + Key + ".DESC");

        public bool IsFuel => Base == FlydoBase.Fuel;

        public bool IsRadbolt => Base == FlydoBase.Radbolt;

        public bool Available => Dlc.All(RequiredDlc);

        public Tag BaseTag => TagOf(Base);

        public static FlydoSpec[] All => all ?? (all = Build());

        public static string[] BaseDlc(FlydoBase flydoBase)
        {
            switch (flydoBase)
            {
                case FlydoBase.Battery:
                    return new[] { Dlc.Bionic };
                case FlydoBase.Radbolt:
                    return new[] { Dlc.SpacedOut };
                default:
                    return Dlc.None;
            }
        }

        public static Tag TagOf(FlydoBase flydoBase)
        {
            switch (flydoBase)
            {
                case FlydoBase.Battery:
                    return FlydoTags.BatteryBase;
                case FlydoBase.Radbolt:
                    return FlydoTags.RadboltBase;
                default:
                    return FlydoTags.FuelBase;
            }
        }

        public static FlydoSpec Find(Tag prefabTag)
        {
            if (byId == null)
            {
                byId = new Dictionary<Tag, FlydoSpec>();
                foreach (FlydoSpec spec in All)
                    byId[spec.Id] = spec;
            }
            byId.TryGetValue(prefabTag, out FlydoSpec found);
            return found;
        }

        private static FlydoSpec[] Build()
        {
            var list = new List<FlydoSpec>
            {
                new FlydoSpec { Id = FuelBaseId, Key = "FUEL", Base = FlydoBase.Fuel, Tint = FuelTint, RequiredDlc = BaseDlc(FlydoBase.Fuel) },
                new FlydoSpec { Id = RadboltBaseId, Key = "RADBOLT", Base = FlydoBase.Radbolt, Tint = RadboltTint, RequiredDlc = BaseDlc(FlydoBase.Radbolt) },
            };
            foreach (FlydoUpgrade upgrade in FlydoUpgrade.All)
            {
                list.Add(Upgraded(upgrade, FlydoBase.Battery, "FlydoUpgradesBattery", "", upgrade.Tint, 1f));
                list.Add(Upgraded(upgrade, FlydoBase.Fuel, "FlydoUpgradesFuel", "FUEL_", FuelTint, FuelShade));
                list.Add(Upgraded(upgrade, FlydoBase.Radbolt, "FlydoUpgradesRadbolt", "RADBOLT_", RadboltTint, RadboltShade));
            }
            return list.ToArray();
        }

        private static FlydoSpec Upgraded(FlydoUpgrade upgrade, FlydoBase flydoBase, string idPrefix, string keyPrefix, Color32 baseTint, float shade) => new FlydoSpec
        {
            Id = idPrefix + upgrade.IdSuffix,
            Key = keyPrefix + upgrade.Key,
            Base = flydoBase,
            Upgrade = upgrade,
            Tint = Blend(upgrade.Tint, baseTint, shade),
            RequiredDlc = Dlc.Combine(BaseDlc(flydoBase), upgrade.RequiredDlc),
            Microchips = upgrade.Microchips,
            Booster = upgrade.Booster,
        };

        private static Color32 Blend(Color32 upgrade, Color32 baseTint, float shade) => new Color32(
            Channel(upgrade.r, baseTint.r, shade), Channel(upgrade.g, baseTint.g, shade), Channel(upgrade.b, baseTint.b, shade), 255);

        private static byte Channel(byte upgrade, byte baseTint, float shade) =>
            (byte)Mathf.Min(255, Mathf.FloorToInt(shade * (upgrade * UpgradeShare + baseTint * (1f - UpgradeShare)) + 0.5f));
    }
}
