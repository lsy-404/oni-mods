using System.Collections.Generic;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace FlydoUpgrades
{
    public static class FlydoTags
    {
        public static readonly Tag BatteryBase = new Tag("FlydoUpgradesBatteryBase");
        public static readonly Tag FuelBase = new Tag("FlydoUpgradesFuelBase");
        public static readonly Tag RadboltBase = new Tag("FlydoUpgradesRadboltBase");
        public static readonly Tag FuelPowered = new Tag("FlydoUpgradesFuelPowered");
        public static readonly Tag RadboltPowered = new Tag("FlydoUpgradesRadboltPowered");
        public static readonly Tag Upgraded = new Tag("FlydoUpgradesUpgraded");
        public static readonly Tag Armoured = new Tag("FlydoUpgradesArmoured");
        public static readonly Tag Digger = new Tag("FlydoUpgradesDigger");
        public static readonly Tag KnockedDown = new Tag("FlydoUpgradesKnockedDown");

        private static bool registered;

        // Gives the base tags a display name for the recipe screens; call once strings are loaded.
        internal static void Register()
        {
            if (registered)
                return;
            registered = true;
            TagManager.Create(BatteryBase.Name, ModStrings.Get("STRINGS.FLYDOUPGRADES.BASE_BATTERY"));
            TagManager.Create(FuelBase.Name, ModStrings.Get("STRINGS.FLYDOUPGRADES.BASE_FUEL"));
            TagManager.Create(RadboltBase.Name, ModStrings.Get("STRINGS.FLYDOUPGRADES.BASE_RADBOLT"));
            GameTags.DisplayAsUnits.Add(BatteryBase);
            GameTags.DisplayAsUnits.Add(FuelBase);
            GameTags.DisplayAsUnits.Add(RadboltBase);
        }
    }

    // Builds every Flydo this mod adds, mirroring FetchDroneConfig.CreatePrefab.
    public sealed class FlydoEntities : IMultiEntityConfig
    {
        internal static readonly Tag FuelStorageId = new Tag("FlydoUpgradesFuelStorage");
        internal static readonly Tag ExhaustStorageId = new Tag("FlydoUpgradesExhaustStorage");

        private const float InsulatedSurfaceArea = 0.1f;
        private const float InsulatedThickness = 1f;

        private const float BaseSpeed = 2f;
        private const float DiggingSkill = 1f;

        // Set while this mod builds a prefab so the AddCreatureBrain patch leaves it alone.
        internal static bool Building;

        private static readonly System.Action<GameObject> SetupLaserEffects =
            AccessTools.MethodDelegate<System.Action<GameObject>>(AccessTools.Method(typeof(FetchDroneConfig), "SetupLaserEffects"));

        public List<GameObject> CreatePrefabs()
        {
            FlydoTags.Register();
            var prefabs = new List<GameObject>();
            Building = true;
            try
            {
                foreach (FlydoSpec spec in FlydoSpec.All)
                {
                    if (!spec.Available)
                        continue;
                    GameObject go = Create(spec);
                    go.GetComponent<KPrefabID>().requiredDlcIds = spec.RequiredDlc.Length > 0 ? spec.RequiredDlc : null;
                    prefabs.Add(go);
                }
            }
            finally
            {
                Building = false;
            }
            return prefabs;
        }

        private static GameObject Create(FlydoSpec spec)
        {
            FlydoUpgrade upgrade = spec.Upgrade;
            bool battery = spec.Base == FlydoBase.Battery;
            string name = spec.Name;
            var tags = new List<Tag>
            {
                GameTags.Robots.Behaviours.HasDoorPermissions,
                GameTags.Experimental,
                GameTags.Robots.Models.FetchDrone,
            };
            if (spec.IsFuel)
                tags.Add(FlydoTags.FuelPowered);
            if (spec.IsRadbolt)
                tags.Add(FlydoTags.RadboltPowered);
            tags.Add(upgrade == null ? spec.BaseTag : FlydoTags.Upgraded);
            if (upgrade != null && upgrade.Armoured)
                tags.Add(FlydoTags.Armoured);
            bool digger = upgrade != null && upgrade.Digger;
            if (digger)
                tags.Add(FlydoTags.Digger);

            GameObject go = EntityTemplates.CreateBasicEntity(spec.Id, name, spec.Description, 200f, unitMass: true, FlydoContent.Anim, "idle_loop", Grid.SceneLayer.Move, SimHashes.Creature, tags);
            KBatchedAnimController anim = go.GetComponent<KBatchedAnimController>();
            anim.isMovable = true;
            anim.TintColour = spec.Tint;
            go.AddOrGet<LoopingSounds>();
            KBoxCollider2D collider = go.AddOrGet<KBoxCollider2D>();
            collider.size = new Vector2(1f, 1f);
            collider.offset = new Vector2f(0f, 0.5f);

            Modifiers modifiers = go.AddOrGet<Modifiers>();
            modifiers.initialAmounts.Add(Db.Get().Amounts.HitPoints.Id);
            modifiers.initialAttributes.Add(Db.Get().Attributes.CarryAmount.Id);
            if (battery)
                modifiers.initialAmounts.Add(Db.Get().Amounts.InternalElectroBank.Id);
            if (upgrade != null && (upgrade.Armoured || digger))
                modifiers.initialAttributes.Add(Db.Get().Attributes.Digging.Id);
            string traitId = spec.Id + "BaseTrait";
            go.AddOrGet<Traits>();
            Trait trait = Db.Get().CreateTrait(traitId, name, name, null, should_save: false, null, positive_trait: true, is_valid_starter_trait: true);
            float carryMultiplier = upgrade?.CarryMultiplier ?? 1f;
            trait.Add(new AttributeModifier(Db.Get().Attributes.CarryAmount.Id, TUNING.ROBOTS.FETCHDRONE.CARRY_CAPACITY * carryMultiplier, name));
            if (battery)
            {
                trait.Add(new AttributeModifier(Db.Get().Amounts.InternalElectroBank.maxAttribute.Id, 120000f, name));
                trait.Add(new AttributeModifier(Db.Get().Amounts.InternalElectroBank.deltaAttribute.Id, -50f, name));
            }
            if (upgrade != null && (upgrade.Armoured || digger))
                trait.Add(new AttributeModifier(Db.Get().Attributes.Digging.Id, digger ? FlydoUpgradesOptions.Instance.DiggerDigging : DiggingSkill, name));
            trait.Add(new AttributeModifier(Db.Get().Amounts.HitPoints.maxAttribute.Id, TUNING.ROBOTS.FETCHDRONE.HIT_POINTS, name));
            modifiers.initialTraits.Add(traitId);

            go.AddOrGet<AttributeConverters>();
            GridVisibility visibility = go.AddOrGet<GridVisibility>();
            visibility.radius = 30;
            visibility.innerRadius = 20f;
            go.AddOrGet<StandardWorker>().isFetchDrone = true;
            go.AddOrGet<Effects>();
            go.AddOrGet<AnimEventHandler>();
            MoverLayerOccupier occupier = go.AddOrGet<MoverLayerOccupier>();
            occupier.objectLayers = new ObjectLayer[2] { ObjectLayer.Rover, ObjectLayer.Mover };
            occupier.cellOffsets = new CellOffset[2] { CellOffset.none, new CellOffset(0, 1) };
            go.AddOrGet<FetchDrone>();

            // The cargo storage must stay the first Storage: FetchDrone and RobotAi pick it by position.
            Storage cargo = go.AddComponent<Storage>();
            cargo.fxPrefix = Storage.FXPrefix.PickedUp;
            cargo.dropOnLoad = true;
            bool insulated = upgrade != null && upgrade.Insulated;
            cargo.SetDefaultStoredItemModifiers(insulated ? Storage.StandardInsulatedStorage : Storage.StandardSealedStorage);
            go.AddOrGetDef<DebugGoToMonitor.Def>();
            Deconstructable deconstructable = go.AddOrGet<Deconstructable>();
            deconstructable.enabled = false;
            deconstructable.audioSize = "medium";
            deconstructable.looseEntityDeconstructable = true;

            if (insulated)
            {
                SimTemperatureTransfer transfer = go.AddOrGet<SimTemperatureTransfer>();
                transfer.SurfaceArea = InsulatedSurfaceArea;
                transfer.Thickness = InsulatedThickness;
                transfer.GroundTransferScale = 0f;
            }

            switch (spec.Base)
            {
                case FlydoBase.Fuel:
                    AddFuelSystem(go);
                    break;
                case FlydoBase.Radbolt:
                    AddRadboltSystem(go);
                    break;
                default:
                    AddBatterySystem(go);
                    break;
            }
            if (digger)
                DiggerBin.AddTo(go);

            go.AddOrGetDef<RobotAi.Def>().DeleteOnDead = true;
            FlydoUpgradesOptions options = FlydoUpgradesOptions.Instance;
            bool submersible = upgrade != null && upgrade.Submersible;
            bool seeksStation;
            StateMachine.BaseDef depleted;
            StateMachine.BaseDef seek;
            switch (spec.Base)
            {
                case FlydoBase.Fuel:
                    seeksStation = options.EnableRefuelStation;
                    depleted = new DepletedStates.Def();
                    seek = new FlydoRefuelStates.Def();
                    break;
                case FlydoBase.Radbolt:
                    seeksStation = options.EnableRadboltStation;
                    depleted = new DepletedStates.Def();
                    seek = new FlydoRadboltSeekStates.Def();
                    break;
                default:
                    seeksStation = options.EnablePowerStation;
                    depleted = new RobotElectroBankDeadStates.Def();
                    seek = new FlydoSeekStationStates.Def();
                    break;
            }
            ChoreTable.Builder choreTable = new ChoreTable.Builder()
                .Add(new RobotDeathStates.Def { deathAnim = "idle_dead" }, condition: true, Db.Get().ChoreTypes.Die.priority)
                .Add(depleted, condition: true, Db.Get().ChoreTypes.Die.priority)
                .Add(new DebugGoToStates.Def())
                .Add(new DrowningStates.Def(), !submersible)
                .Add(new IdleStates.Def { priorityClass = PriorityScreen.PriorityClass.idle }, condition: true, Db.Get().ChoreTypes.Idle.priority)
                .Add(seek, seeksStation, Db.Get().ChoreTypes.Die.priority)
                .Add(new FlydoKnockdownStates.Def(), upgrade != null && upgrade.Armoured, Db.Get().ChoreTypes.Die.priority);
            if (seeksStation)
            {
                switch (spec.Base)
                {
                    case FlydoBase.Fuel:
                        go.AddOrGetDef<FlydoRefuelMonitor.Def>();
                        go.AddOrGetDef<FlydoRescueMonitor.Def>().Kind = FlydoBase.Fuel;
                        break;
                    case FlydoBase.Radbolt:
                        go.AddOrGetDef<FlydoRadboltSeekMonitor.Def>();
                        go.AddOrGetDef<FlydoRescueMonitor.Def>().Kind = FlydoBase.Radbolt;
                        break;
                    default:
                        go.AddOrGetDef<FlydoChargeMonitor.Def>();
                        go.AddOrGetDef<FlydoRescueMonitor.Def>().Kind = FlydoBase.Battery;
                        break;
                }
            }
            EntityTemplates.AddCreatureBrain(go, choreTable, GameTags.Robots.Models.FetchDrone, null);

            KPrefabID kPrefabID = go.AddOrGet<KPrefabID>();
            kPrefabID.RemoveTag(GameTags.CreatureBrain);
            kPrefabID.AddTag(GameTags.DupeBrain);
            kPrefabID.AddTag(GameTags.Robot);
            Navigator navigator = go.AddOrGet<Navigator>();
            navigator.NavGridName = "RobotFlyerGrid1x1";
            navigator.CurrentNavType = NavType.Hover;
            navigator.defaultSpeed = BaseSpeed * (upgrade?.SpeedMultiplier ?? 1f);
            navigator.updateProber = true;
            navigator.executePathProbeTaskAsync = true;
            navigator.sceneLayer = Grid.SceneLayer.Creatures;
            go.AddOrGet<Sensors>();
            Pickupable pickupable = go.AddOrGet<Pickupable>();
            pickupable.handleFallerComponents = false;
            pickupable.SetWorkTime(5f);
            go.AddOrGet<Clearable>().isClearable = false;
            go.AddOrGet<SnapOn>();
            go.AddOrGet<Movable>();
            SetupLaserEffects(go);
            anim.SetSymbolVisiblity("snapto_pivot", is_visible: false);
            anim.SetSymbolVisiblity("snapto_thing", is_visible: false);
            anim.SetSymbolVisiblity("snapTo_chest", is_visible: false);
            go.AddOrGet<EntombVulnerable>();
            go.AddComponent<OccupyArea>().SetCellOffsets(new CellOffset[1] { CellOffset.none });
            if (!submersible)
                go.AddOrGet<DrowningMonitor>();
            go.AddOrGetDef<SubmergedMonitor.Def>();
            go.AddOrGet<Health>();
            go.AddOrGetDef<MoveToLocationMonitor.Def>().invalidTagsForMoveTo = new Tag[1] { GameTags.Robots.Behaviours.NoElectroBank };
            SymbolOverrideControllerUtil.AddToPrefab(go);
            go.AddOrGet<CopyBuildingSettings>();
            go.AddOrGet<FlydoErrandSetting>();
            if (upgrade == null)
                go.AddOrGetDef<FlydoUpgradeMonitor.Def>();
            return go;
        }

        private static void AddBatterySystem(GameObject go)
        {
            Storage batteries = go.AddComponent<Storage>();
            batteries.storageID = GameTags.ChargedPortableBattery;
            batteries.showInUI = true;
            batteries.storageFilters = new List<Tag> { GameTags.ChargedPortableBattery };
            batteries.SetDefaultStoredItemModifiers(new List<Storage.StoredItemModifier>
            {
                Storage.StoredItemModifier.Hide,
                Storage.StoredItemModifier.Insulate,
            });
            TreeFilterable filter = go.AddOrGet<TreeFilterable>();
            filter.storageToFilterTag = batteries.storageID;
            filter.dropIncorrectOnFilterChange = false;
            filter.tintOnNoFiltersSet = false;
            ManualDeliveryKG delivery = go.AddOrGet<ManualDeliveryKG>();
            delivery.SetStorage(batteries);
            delivery.RequestedItemTag = GameTags.ChargedPortableBattery;
            delivery.capacity = 21f;
            delivery.refillMass = 21f;
            delivery.MinimumMass = 1f;
            delivery.choreTypeIDHash = Db.Get().ChoreTypes.RepairFetch.IdHash;
            go.AddOrGetDef<RobotElectroBankMonitor.Def>().lowBatteryWarningPercent = 0.2f;
        }

        private static void AddFuelSystem(GameObject go)
        {
            FlydoUpgradesOptions options = FlydoUpgradesOptions.Instance;
            var modifiers = new List<Storage.StoredItemModifier>
            {
                Storage.StoredItemModifier.Hide,
                Storage.StoredItemModifier.Seal,
            };
            Storage fuel = go.AddComponent<Storage>();
            fuel.storageID = FuelStorageId;
            fuel.capacityKg = options.FuelTankKg;
            fuel.showInUI = true;
            fuel.SetDefaultStoredItemModifiers(modifiers);
            Storage exhaust = go.AddComponent<Storage>();
            exhaust.storageID = ExhaustStorageId;
            exhaust.capacityKg = options.ExhaustTankKg;
            exhaust.showInUI = true;
            exhaust.SetDefaultStoredItemModifiers(modifiers);
            go.AddOrGetDef<FlydoFuelMonitor.Def>();
        }

        private static void AddRadboltSystem(GameObject go)
        {
            FlydoUpgradesOptions options = FlydoUpgradesOptions.Instance;
            HighEnergyParticleStorage tank = go.AddOrGet<HighEnergyParticleStorage>();
            tank.capacity = options.RadboltTank;
            tank.showInUI = false;
            tank.showCapacityStatusItem = true;
            go.AddOrGetDef<FlydoRadboltMonitor.Def>();
        }

        public void OnPrefabInit(GameObject inst)
        {
            ChoreConsumer consumer = inst.GetComponent<ChoreConsumer>();
            if (consumer != null)
                consumer.AddProvider(GlobalChoreProvider.Instance);
        }

        public void OnSpawn(GameObject inst)
        {
            Sensors sensors = inst.GetComponent<Sensors>();
            sensors.Add(new PathProberSensor(sensors));
            sensors.Add(new PickupableSensor(sensors));
            inst.GetComponent<LoopingSounds>().StartSound(FlydoContent.FlyingLoop);
            Movable movable = inst.GetComponent<Movable>();
            movable.tagRequiredForMove = GameTags.Robots.Behaviours.NoElectroBank;
            movable.onDeliveryComplete = go => go.GetComponent<KBatchedAnimController>().Play("dead_battery");
            movable.onPickupComplete = go => go.GetComponent<KBatchedAnimController>().Play("in_storage");
            Navigator navigator = inst.AddOrGet<Navigator>();
            navigator.transitionDriver.overrideLayers.Add(new DoorTransitionLayer(navigator));
            navigator.reportOccupation = true;
            FlydoSpec spec = FlydoSpec.Find(inst.PrefabID());
            if (spec?.Upgrade != null && spec.Upgrade.LiquidSpeedMultiplier != 1f)
                navigator.transitionDriver.overrideLayers.Add(new LiquidSpeedLayer(navigator, spec.Upgrade.LiquidSpeedMultiplier));
        }
    }

    // Swim transitions are the only ones that run inside liquid.
    internal sealed class LiquidSpeedLayer : TransitionDriver.OverrideLayer
    {
        private readonly float multiplier;

        public LiquidSpeedLayer(Navigator navigator, float multiplier)
            : base(navigator)
        {
            this.multiplier = multiplier;
        }

        public override void BeginTransition(Navigator navigator, Navigator.ActiveTransition transition)
        {
            if (transition.start == NavType.Swim && transition.end == NavType.Swim)
                transition.speed *= multiplier;
        }
    }
}
