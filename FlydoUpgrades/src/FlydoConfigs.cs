using System.Collections.Generic;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace FlydoUpgrades
{
    public abstract class FlydoVariantConfig : IEntityConfig, IHasDlcRestrictions
    {
        private const float BaseSpeed = 2f;

        private static readonly System.Action<GameObject> SetupLaserEffects =
            AccessTools.MethodDelegate<System.Action<GameObject>>(AccessTools.Method(typeof(FetchDroneConfig), "SetupLaserEffects"));

        internal abstract FlydoVariant Variant { get; }

        public string[] GetRequiredDlcIds() => Variant.RequiredDlc;

        public string[] GetForbiddenDlcIds() => null;

        // Required because this compiler target cannot inherit the interfaces' default members.
        public string[] GetAnyRequiredDlcIds() => null;

        public string[] GetDlcIds() => null;

        // Mirrors FetchDroneConfig.CreatePrefab, except for the stats of the variant and the drowning handling.
        public GameObject CreatePrefab()
        {
            FlydoVariant v = Variant;
            string name = v.Name;
            var tags = new List<Tag>
            {
                GameTags.Robots.Behaviours.HasDoorPermissions,
                GameTags.Experimental,
                GameTags.Robots.Models.FetchDrone,
            };
            GameObject go = EntityTemplates.CreateBasicEntity(v.Id, name, v.Description, 200f, unitMass: true, Assets.GetAnim("swoopy_bot_kanim"), "idle_loop", Grid.SceneLayer.Move, SimHashes.Creature, tags);
            KBatchedAnimController anim = go.GetComponent<KBatchedAnimController>();
            anim.isMovable = true;
            anim.TintColour = v.Tint;
            go.AddOrGet<LoopingSounds>();
            KBoxCollider2D collider = go.AddOrGet<KBoxCollider2D>();
            collider.size = new Vector2(1f, 1f);
            collider.offset = new Vector2f(0f, 0.5f);
            Modifiers modifiers = go.AddOrGet<Modifiers>();
            modifiers.initialAmounts.Add(Db.Get().Amounts.HitPoints.Id);
            modifiers.initialAttributes.Add(Db.Get().Attributes.CarryAmount.Id);
            modifiers.initialAmounts.Add(Db.Get().Amounts.InternalElectroBank.Id);
            string traitId = v.Id + "BaseTrait";
            go.AddOrGet<Traits>();
            Trait trait = Db.Get().CreateTrait(traitId, name, name, null, should_save: false, null, positive_trait: true, is_valid_starter_trait: true);
            trait.Add(new AttributeModifier(Db.Get().Attributes.CarryAmount.Id, TUNING.ROBOTS.FETCHDRONE.CARRY_CAPACITY * v.CarryMultiplier, name));
            trait.Add(new AttributeModifier(Db.Get().Amounts.InternalElectroBank.maxAttribute.Id, 120000f, name));
            trait.Add(new AttributeModifier(Db.Get().Amounts.InternalElectroBank.deltaAttribute.Id, -50f, name));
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
            Storage cargo = go.AddComponent<Storage>();
            cargo.fxPrefix = Storage.FXPrefix.PickedUp;
            cargo.dropOnLoad = true;
            cargo.SetDefaultStoredItemModifiers(Storage.StandardSealedStorage);
            go.AddOrGetDef<DebugGoToMonitor.Def>();
            Deconstructable deconstructable = go.AddOrGet<Deconstructable>();
            deconstructable.enabled = false;
            deconstructable.audioSize = "medium";
            deconstructable.looseEntityDeconstructable = true;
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
            go.AddOrGetDef<RobotAi.Def>().DeleteOnDead = true;
            ChoreTable.Builder choreTable = new ChoreTable.Builder()
                .Add(new RobotDeathStates.Def { deathAnim = "idle_dead" }, condition: true, Db.Get().ChoreTypes.Die.priority)
                .Add(new RobotElectroBankDeadStates.Def(), condition: true, Db.Get().ChoreTypes.Die.priority)
                .Add(new DebugGoToStates.Def())
                .Add(new DrowningStates.Def(), !v.Waterproof)
                .Add(new IdleStates.Def { priorityClass = PriorityScreen.PriorityClass.idle }, condition: true, Db.Get().ChoreTypes.Idle.priority);
            EntityTemplates.AddCreatureBrain(go, choreTable, GameTags.Robots.Models.FetchDrone, null);
            KPrefabID kPrefabID = go.AddOrGet<KPrefabID>();
            kPrefabID.RemoveTag(GameTags.CreatureBrain);
            kPrefabID.AddTag(GameTags.DupeBrain);
            kPrefabID.AddTag(GameTags.Robot);
            Navigator navigator = go.AddOrGet<Navigator>();
            navigator.NavGridName = "RobotFlyerGrid1x1";
            navigator.CurrentNavType = NavType.Hover;
            navigator.defaultSpeed = BaseSpeed * v.SpeedMultiplier;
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
            if (!v.Waterproof)
                go.AddOrGet<DrowningMonitor>();
            go.AddOrGetDef<SubmergedMonitor.Def>();
            go.AddOrGet<Health>();
            go.AddOrGetDef<MoveToLocationMonitor.Def>().invalidTagsForMoveTo = new Tag[1] { GameTags.Robots.Behaviours.NoElectroBank };
            SymbolOverrideControllerUtil.AddToPrefab(go);
            go.AddOrGet<CopyBuildingSettings>();
            return go;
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
            inst.GetComponent<LoopingSounds>().StartSound(GlobalAssets.GetSound("Flydo_flying_LP"));
            Movable movable = inst.GetComponent<Movable>();
            movable.tagRequiredForMove = GameTags.Robots.Behaviours.NoElectroBank;
            movable.onDeliveryComplete = go => go.GetComponent<KBatchedAnimController>().Play("dead_battery");
            movable.onPickupComplete = go => go.GetComponent<KBatchedAnimController>().Play("in_storage");
            Navigator navigator = inst.AddOrGet<Navigator>();
            navigator.transitionDriver.overrideLayers.Add(new DoorTransitionLayer(navigator));
            navigator.reportOccupation = true;
            if (Variant.LiquidSpeedMultiplier != 1f)
                navigator.transitionDriver.overrideLayers.Add(new LiquidSpeedLayer(navigator, Variant.LiquidSpeedMultiplier));
        }
    }

    public sealed class WaterproofFlydoConfig : FlydoVariantConfig
    {
        internal override FlydoVariant Variant => FlydoVariant.All[0];
    }

    public sealed class HeavyFlydoConfig : FlydoVariantConfig
    {
        internal override FlydoVariant Variant => FlydoVariant.All[1];
    }

    public sealed class FastFlydoConfig : FlydoVariantConfig
    {
        internal override FlydoVariant Variant => FlydoVariant.All[2];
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
