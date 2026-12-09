using System.Collections.Generic;
using TUNING;
using UnityEngine;

namespace FlydoUpgrades
{
    public class PowerBankStationConfig : IBuildingConfig
    {
        public const string ID = "FlydoUpgradesPowerBankStation";

        private const float BankMass = 20f;

        internal static readonly Color32 Tint = new Color32(110, 255, 170, 255);

        public override string[] GetRequiredDlcIds() => DlcManager.DLC3;

        public override BuildingDef CreateBuildingDef()
        {
            BuildingDef def = BuildingTemplates.CreateBuildingDef(ID, 2, 2, "electrobank_charger_small_kanim", 30, 30f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER2, MATERIALS.REFINED_METALS, 1600f, BuildLocationRule.OnFloor, BUILDINGS.DECOR.PENALTY.TIER1, NOISE_POLLUTION.NONE);
            def.InputConduitType = ConduitType.Solid;
            def.UtilityInputOffset = new CellOffset(1, 1);
            def.OutputConduitType = ConduitType.Solid;
            def.UtilityOutputOffset = new CellOffset(1, 0);
            def.ViewMode = OverlayModes.SolidConveyor.ID;
            def.AudioCategory = "HollowMetal";
            def.AudioSize = "small";
            def.Floodable = false;
            def.Overheatable = false;
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.BATTERY);
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.ROBOT);
            GeneratedBuildings.RegisterWithOverlay(OverlayScreen.SolidConveyorIDs, ID);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<Operational>();
            float capacity = BankMass * FlydoUpgradesOptions.Instance.StationBankSlots;

            Storage input = go.AddComponent<Storage>();
            ConfigureStorage(input, PowerBankStation.InputId, capacity);
            input.storageFilters = new List<Tag> { GameTags.ChargedPortableBattery };
            input.showCapacityStatusItem = true;
            input.showCapacityAsMainStatus = true;

            Storage output = go.AddComponent<Storage>();
            ConfigureStorage(output, PowerBankStation.OutputId, capacity);

            ManualDeliveryKG delivery = go.AddOrGet<ManualDeliveryKG>();
            delivery.SetStorage(input);
            delivery.RequestedItemTag = GameTags.ChargedPortableBattery;
            delivery.capacity = capacity;
            delivery.refillMass = capacity - BankMass + 1f;
            delivery.MinimumMass = BankMass;
            delivery.choreTypeIDHash = Db.Get().ChoreTypes.PowerFetch.IdHash;
        }

        public override void DoPostConfigurePreview(BuildingDef def, GameObject go)
        {
            base.DoPostConfigurePreview(def, go);
            Tints.Set(go, Tint);
            StationArt.AddTo(go, ID);
        }

        public override void DoPostConfigureUnderConstruction(GameObject go)
        {
            base.DoPostConfigureUnderConstruction(go);
            Tints.Set(go, Tint);
            StationArt.AddTo(go, ID);
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            RailPorts.MakeOptional(go);
            go.AddOrGet<SolidConduitConsumer>().capacityTag = GameTags.ChargedPortableBattery;
            go.AddOrGet<SolidConduitDispenser>();
            go.AddOrGet<PowerBankStation>();
            StationArt.AddTo(go, ID);
        }

        private static void ConfigureStorage(Storage storage, Tag id, float capacity)
        {
            storage.storageID = id;
            storage.capacityKg = capacity;
            storage.showInUI = true;
            storage.showDescriptor = true;
            storage.allowItemRemoval = true;
            storage.SetDefaultStoredItemModifiers(new List<Storage.StoredItemModifier>
            {
                Storage.StoredItemModifier.Hide,
                Storage.StoredItemModifier.Insulate,
            });
        }
    }
}
