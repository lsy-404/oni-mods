using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace FlydoUpgrades
{
    [JsonObject(MemberSerialization.OptIn)]
    [ConfigFile("config.json", true, true)]
    [RestartRequired]
    public sealed class FlydoUpgradesOptions
    {
        internal const string Prefix = "STRINGS.FLYDOUPGRADES.OPTIONS.";
        private const string CatGeneral = Prefix + "CAT_GENERAL";
        private const string CatPreference = Prefix + "CAT_PREFERENCE";
        private const string CatFuel = Prefix + "CAT_FUEL";
        private const string CatRadbolt = Prefix + "CAT_RADBOLT";
        private const string CatRadboltStation = Prefix + "CAT_RADBOLT_STATION";
        private const string CatEfficiency = Prefix + "CAT_EFFICIENCY";
        private const string CatWaterproof = Prefix + "CAT_WATERPROOF";
        private const string CatHeavy = Prefix + "CAT_HEAVY";
        private const string CatFast = Prefix + "CAT_FAST";
        private const string CatInsulated = Prefix + "CAT_INSULATED";
        private const string CatArmoured = Prefix + "CAT_ARMOURED";
        private const string CatDigger = Prefix + "CAT_DIGGER";
        private const string CatPowerStation = Prefix + "CAT_POWER_STATION";
        private const string CatRefuelStation = Prefix + "CAT_REFUEL_STATION";

        private static FlydoUpgradesOptions instance;

        public static FlydoUpgradesOptions Instance => instance ?? (instance = new FlydoUpgradesOptions());

        public static void Load() => instance = POptions.ReadSettings<FlydoUpgradesOptions>() ?? new FlydoUpgradesOptions();

        [Option(Prefix + "ENABLE_FUEL.NAME", Prefix + "ENABLE_RECIPE.TOOLTIP", CatGeneral)]
        [JsonProperty]
        public bool EnableFuelFlydo { get; set; } = true;

        [Option(Prefix + "ENABLE_RADBOLT.NAME", Prefix + "ENABLE_RECIPE.TOOLTIP", CatGeneral)]
        [RequireDLC("EXPANSION1_ID")]
        [JsonProperty]
        public bool EnableRadboltFlydo { get; set; } = true;

        [Option(Prefix + "ENABLE_WATERPROOF.NAME", Prefix + "ENABLE_RECIPE.TOOLTIP", CatGeneral)]
        [RequireDLC("DLC5_ID")]
        [JsonProperty]
        public bool EnableWaterproof { get; set; } = true;

        [Option(Prefix + "ENABLE_HEAVY.NAME", Prefix + "ENABLE_RECIPE.TOOLTIP", CatGeneral)]
        [JsonProperty]
        public bool EnableHeavy { get; set; } = true;

        [Option(Prefix + "ENABLE_FAST.NAME", Prefix + "ENABLE_RECIPE.TOOLTIP", CatGeneral)]
        [JsonProperty]
        public bool EnableFast { get; set; } = true;

        [Option(Prefix + "ENABLE_INSULATED.NAME", Prefix + "ENABLE_RECIPE.TOOLTIP", CatGeneral)]
        [JsonProperty]
        public bool EnableInsulated { get; set; } = true;

        [Option(Prefix + "ENABLE_ARMOURED.NAME", Prefix + "ENABLE_RECIPE.TOOLTIP", CatGeneral)]
        [RequireDLC("DLC4_ID")]
        [JsonProperty]
        public bool EnableArmoured { get; set; } = true;

        [Option(Prefix + "ENABLE_DIGGER.NAME", Prefix + "ENABLE_RECIPE.TOOLTIP", CatGeneral)]
        [JsonProperty]
        public bool EnableDigger { get; set; } = true;

        [Option(Prefix + "ENABLE_POWER_STATION.NAME", Prefix + "ENABLE_STATION.TOOLTIP", CatGeneral)]
        [RequireDLC("DLC3_ID")]
        [JsonProperty]
        public bool EnablePowerStation { get; set; } = true;

        [Option(Prefix + "ENABLE_REFUEL_STATION.NAME", Prefix + "ENABLE_STATION.TOOLTIP", CatGeneral)]
        [JsonProperty]
        public bool EnableRefuelStation { get; set; } = true;

        [Option(Prefix + "ENABLE_RADBOLT_STATION.NAME", Prefix + "ENABLE_STATION.TOOLTIP", CatGeneral)]
        [RequireDLC("EXPANSION1_ID")]
        [JsonProperty]
        public bool EnableRadboltStation { get; set; } = true;

        [Option(Prefix + "BIONIC_MATERIAL.NAME", Prefix + "BIONIC_MATERIAL.TOOLTIP", CatGeneral)]
        [RequireDLC("DLC3_ID")]
        [Limit(10, 100)]
        [JsonProperty]
        public int BionicMaterialPercent { get; set; } = 50;

        [Option(Prefix + "PREFERENCE_BONUS.NAME", Prefix + "PREFERENCE_BONUS.TOOLTIP", CatPreference)]
        [Limit(0, 500)]
        [JsonProperty]
        public int PreferenceBonus { get; set; } = 150;

        [Option(Prefix + "HEAVY_LOAD.NAME", Prefix + "HEAVY_LOAD.TOOLTIP", CatPreference, Format = "F0")]
        [Limit(1, 10000)]
        [JsonProperty]
        public float HeavyLoadKg { get; set; } = 200f;

        [Option(Prefix + "SMALL_JOB.NAME", Prefix + "SMALL_JOB.TOOLTIP", CatPreference, Format = "F0")]
        [Limit(1, 10000)]
        [JsonProperty]
        public float SmallJobKg { get; set; } = 20f;

        [Option(Prefix + "HOT_ITEM.NAME", Prefix + "HOT_ITEM.TOOLTIP", CatPreference, Format = "F0")]
        [Limit(-200, 2000)]
        [JsonProperty]
        public float HotCelsius { get; set; } = 75f;

        [Option(Prefix + "COLD_ITEM.NAME", Prefix + "COLD_ITEM.TOOLTIP", CatPreference, Format = "F0")]
        [Limit(-200, 2000)]
        [JsonProperty]
        public float ColdCelsius { get; set; } = -5f;

        [Option(Prefix + "FUEL_PLASTIC.NAME", Prefix + "FUEL_PLASTIC.TOOLTIP", CatFuel)]
        [Limit(1, 1000)]
        [JsonProperty]
        public float FuelFlydoPlasticKg { get; set; } = 100f;

        [Option(Prefix + "FUEL_STEEL.NAME", Prefix + "FUEL_STEEL.TOOLTIP", CatFuel)]
        [Limit(1, 1000)]
        [JsonProperty]
        public float FuelFlydoSteelKg { get; set; } = 50f;

        [Option(Prefix + "FUEL_TANK.NAME", Prefix + "FUEL_TANK.TOOLTIP", CatFuel)]
        [Limit(1, 200)]
        [JsonProperty]
        public float FuelTankKg { get; set; } = 20f;

        [Option(Prefix + "FUEL_BURN.NAME", Prefix + "FUEL_BURN.TOOLTIP", CatFuel)]
        [Limit(0.1, 100)]
        [JsonProperty]
        public float FuelBurnKgPerCycle { get; set; } = 5f;

        [Option(Prefix + "EXHAUST_TANK.NAME", Prefix + "EXHAUST_TANK.TOOLTIP", CatFuel)]
        [Limit(1, 200)]
        [JsonProperty]
        public float ExhaustTankKg { get; set; } = 8f;

        [Option(Prefix + "FUEL_THRESHOLD.NAME", Prefix + "FUEL_THRESHOLD.TOOLTIP", CatFuel)]
        [Limit(5, 90)]
        [JsonProperty]
        public int FuelThresholdPercent { get; set; } = 25;

        [Option(Prefix + "RADBOLT_PLASTIC.NAME", Prefix + "RADBOLT_PLASTIC.TOOLTIP", CatRadbolt)]
        [RequireDLC("EXPANSION1_ID")]
        [Limit(1, 1000)]
        [JsonProperty]
        public float RadboltFlydoPlasticKg { get; set; } = 100f;

        [Option(Prefix + "RADBOLT_LEAD.NAME", Prefix + "RADBOLT_LEAD.TOOLTIP", CatRadbolt)]
        [RequireDLC("EXPANSION1_ID")]
        [Limit(1, 1000)]
        [JsonProperty]
        public float RadboltFlydoLeadKg { get; set; } = 50f;

        [Option(Prefix + "RADBOLT_TANK.NAME", Prefix + "RADBOLT_TANK.TOOLTIP", CatRadbolt, Format = "F0")]
        [RequireDLC("EXPANSION1_ID")]
        [Limit(10, 5000)]
        [JsonProperty]
        public float RadboltTank { get; set; } = 50f;

        [Option(Prefix + "RADBOLT_BURN.NAME", Prefix + "RADBOLT_BURN.TOOLTIP", CatRadbolt, Format = "F0")]
        [RequireDLC("EXPANSION1_ID")]
        [Limit(1, 2000)]
        [JsonProperty]
        public float RadboltBurnPerCycle { get; set; } = 5f;

        [Option(Prefix + "RADBOLT_THRESHOLD.NAME", Prefix + "RADBOLT_THRESHOLD.TOOLTIP", CatRadbolt)]
        [RequireDLC("EXPANSION1_ID")]
        [Limit(5, 90)]
        [JsonProperty]
        public int RadboltThresholdPercent { get; set; } = 25;

        [Option(Prefix + "RADBOLT_STATION_CAPACITY.NAME", Prefix + "RADBOLT_STATION_CAPACITY.TOOLTIP", CatRadboltStation, Format = "F0")]
        [RequireDLC("EXPANSION1_ID")]
        [Limit(50, 10000)]
        [JsonProperty]
        public float RadboltStationCapacity { get; set; } = 1000f;

        [Option(Prefix + "EFF_PETROLEUM.NAME", Prefix + "EFFICIENCY.TOOLTIP", CatEfficiency)]
        [Limit(0.05, 5)]
        [JsonProperty]
        public float PetroleumEfficiency { get; set; } = 1f;

        [Option(Prefix + "EFF_ETHANOL.NAME", Prefix + "EFFICIENCY.TOOLTIP", CatEfficiency)]
        [Limit(0.05, 5)]
        [JsonProperty]
        public float EthanolEfficiency { get; set; } = 1f;

        [Option(Prefix + "EFF_BIODIESEL.NAME", Prefix + "EFFICIENCY.TOOLTIP", CatEfficiency)]
        [Limit(0.05, 5)]
        [JsonProperty]
        public float BiodieselEfficiency { get; set; } = 1f;

        [Option(Prefix + "EFF_NAPHTHA.NAME", Prefix + "EFFICIENCY.TOOLTIP", CatEfficiency)]
        [Limit(0.05, 5)]
        [JsonProperty]
        public float NaphthaEfficiency { get; set; } = 1f;

        [Option(Prefix + "EFF_NECTAR.NAME", Prefix + "EFFICIENCY.TOOLTIP", CatEfficiency)]
        [Limit(0.05, 5)]
        [JsonProperty]
        public float NectarEfficiency { get; set; } = 0.5f;

        [Option(Prefix + "EFF_PHYTO.NAME", Prefix + "EFFICIENCY.TOOLTIP", CatEfficiency)]
        [Limit(0.05, 5)]
        [JsonProperty]
        public float PhytoOilEfficiency { get; set; } = 0.8f;

        [Option(Prefix + "EFF_CRUDE.NAME", Prefix + "EFFICIENCY.TOOLTIP", CatEfficiency)]
        [Limit(0.05, 5)]
        [JsonProperty]
        public float CrudeOilEfficiency { get; set; } = 0.4f;

        [Option(Prefix + "EFF_GUNK.NAME", Prefix + "EFFICIENCY.TOOLTIP", CatEfficiency)]
        [Limit(0.05, 5)]
        [JsonProperty]
        public float GunkEfficiency { get; set; } = 0.3f;

        [Option(Prefix + "WATERPROOF_RUBBER.NAME", Prefix + "WATERPROOF_RUBBER.TOOLTIP", CatWaterproof)]
        [RequireDLC("DLC5_ID")]
        [Limit(1, 1000)]
        [JsonProperty]
        public float WaterproofRubberKg { get; set; } = 50f;

        [Option(Prefix + "WATERPROOF_LIQUID_SPEED.NAME", Prefix + "WATERPROOF_LIQUID_SPEED.TOOLTIP", CatWaterproof)]
        [RequireDLC("DLC5_ID")]
        [Limit(0.25, 5)]
        [JsonProperty]
        public float WaterproofLiquidSpeed { get; set; } = 1.5f;

        [Option(Prefix + "HEAVY_STEEL.NAME", Prefix + "HEAVY_STEEL.TOOLTIP", CatHeavy)]
        [Limit(1, 1000)]
        [JsonProperty]
        public float HeavySteelKg { get; set; } = 100f;

        [Option(Prefix + "HEAVY_CARRY.NAME", Prefix + "HEAVY_CARRY.TOOLTIP", CatHeavy)]
        [Limit(0.25, 20)]
        [JsonProperty]
        public float HeavyCarry { get; set; } = 3f;

        [Option(Prefix + "HEAVY_SPEED.NAME", Prefix + "HEAVY_SPEED.TOOLTIP", CatHeavy)]
        [Limit(0.1, 5)]
        [JsonProperty]
        public float HeavySpeed { get; set; } = 0.8f;

        [Option(Prefix + "FAST_METAL.NAME", Prefix + "FAST_METAL.TOOLTIP", CatFast)]
        [Limit(1, 1000)]
        [JsonProperty]
        public float FastMetalKg { get; set; } = 50f;

        [Option(Prefix + "FAST_SPEED.NAME", Prefix + "FAST_SPEED.TOOLTIP", CatFast)]
        [Limit(0.1, 10)]
        [JsonProperty]
        public float FastSpeed { get; set; } = 2f;

        [Option(Prefix + "FAST_CARRY.NAME", Prefix + "FAST_CARRY.TOOLTIP", CatFast)]
        [Limit(0.05, 5)]
        [JsonProperty]
        public float FastCarry { get; set; } = 0.5f;

        [Option(Prefix + "INSULATED_FIBER.NAME", Prefix + "INSULATED_FIBER.TOOLTIP", CatInsulated)]
        [Limit(1, 1000)]
        [JsonProperty]
        public float InsulatedFiberKg { get; set; } = 10f;

        [Option(Prefix + "ARMOURED_IRIDIUM.NAME", Prefix + "ARMOURED_IRIDIUM.TOOLTIP", CatArmoured)]
        [RequireDLC("DLC4_ID")]
        [Limit(1, 1000)]
        [JsonProperty]
        public float ArmouredIridiumKg { get; set; } = 25f;

        [Option(Prefix + "ARMOURED_KNOCKDOWN.NAME", Prefix + "ARMOURED_KNOCKDOWN.TOOLTIP", CatArmoured)]
        [RequireDLC("DLC4_ID")]
        [Limit(1, 120)]
        [JsonProperty]
        public float ArmouredKnockdownSeconds { get; set; } = 8f;

        [Option(Prefix + "DIGGER_STEEL.NAME", Prefix + "DIGGER_STEEL.TOOLTIP", CatDigger)]
        [Limit(1, 1000)]
        [JsonProperty]
        public float DiggerSteelKg { get; set; } = 50f;

        [Option(Prefix + "DIGGER_SPEED.NAME", Prefix + "DIGGER_SPEED.TOOLTIP", CatDigger)]
        [Limit(0.1, 10)]
        [JsonProperty]
        public float DiggerSpeed { get; set; } = 0.7f;

        [Option(Prefix + "DIGGER_SKILL.NAME", Prefix + "DIGGER_SKILL.TOOLTIP", CatDigger)]
        [Limit(1, 50)]
        [JsonProperty]
        public int DiggerDigging { get; set; } = 10;

        [Option(Prefix + "DIGGER_BIN.NAME", Prefix + "DIGGER_BIN.TOOLTIP", CatDigger, Format = "F0")]
        [Limit(0, 5000)]
        [JsonProperty]
        public float DiggerBinKg { get; set; } = 1000f;

        [Option(Prefix + "STATION_THRESHOLD.NAME", Prefix + "STATION_THRESHOLD.TOOLTIP", CatPowerStation)]
        [RequireDLC("DLC3_ID")]
        [Limit(1, 50)]
        [JsonProperty]
        public int StationThresholdPercent { get; set; } = 5;

        [Option(Prefix + "STATION_CAPACITY.NAME", Prefix + "STATION_CAPACITY.TOOLTIP", CatPowerStation)]
        [RequireDLC("DLC3_ID")]
        [Limit(1, 100)]
        [JsonProperty]
        public int StationBankSlots { get; set; } = 10;

        [Option(Prefix + "REFUEL_CAPACITY.NAME", Prefix + "REFUEL_CAPACITY.TOOLTIP", CatRefuelStation, Format = "F0")]
        [Limit(20, 2000)]
        [JsonProperty]
        public float RefuelStationKg { get; set; } = 400f;
    }
}
