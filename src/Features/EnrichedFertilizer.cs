using System.Collections.Generic;
using KSerialization;
using TUNING;
using UnityEngine;

namespace RanchPlus
{
    // Micronutrient Fertilizer made by a skilled Duplicant at the Auto Fertilizer; carries the maker's Agriculture.
    public class EnrichedFertilizerConfig : IEntityConfig
    {
        public const string ID = "RanchPlusEnrichedFertilizer";
        public static readonly Tag TAG = TagManager.Create(ID);
        public const float MASS = 5f;
        private static readonly Color32 Tint = new Color32(255, 220, 140, 255);

        public GameObject CreatePrefab()
        {
            string key = "STRINGS.ITEMS.INDUSTRIAL_PRODUCTS." + ID.ToUpperInvariant();
            GameObject go = EntityTemplates.CreateLooseEntity(ID, Strings.Get(key + ".NAME"), Strings.Get(key + ".DESC"), MASS, true,
                Assets.GetAnim("kit_planttender_kanim"), "object", Grid.SceneLayer.Front, EntityTemplates.CollisionShape.RECTANGLE, 0.8f, 0.6f, true, 0,
                SimHashes.Creature, new List<Tag> { GameTags.MiscPickupable });
            // No EntitySplitter: each dose keeps its own potency instead of merging into a stack.
            go.AddOrGet<FertilizerPotency>();
            return go;
        }

        // net48 has no default interface methods; null means available in every content set.
        public string[] GetDlcIds() => null;

        public void OnPrefabInit(GameObject inst)
        {
        }

        public void OnSpawn(GameObject inst)
        {
            if (inst.TryGetComponent(out KBatchedAnimController anim))
                anim.TintColour = Tint;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public class FertilizerPotency : KMonoBehaviour
    {
        // Same scaling as a Duplicant tending a plant by hand.
        public const float EffectMultiplierPerPoint = 0.1f;

        [Serialize] public float agriculture;

        private static StatusItem potencyStatus;

        public float DurationMultiplier => 1f + Mathf.Max(0f, agriculture) * EffectMultiplierPerPoint;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            if (TryGetComponent(out KSelectable selectable))
                selectable.AddStatusItem(potencyStatus, this);
        }

        public static void CreateStatusItems()
        {
            potencyStatus = new StatusItem("RanchPlusFertilizerPotency", ModStrings.Get("STRINGS.RANCHPLUS.ENRICHED.STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.ENRICHED.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            potencyStatus.resolveStringCallback = (str, data) => string.Format(str, GameUtil.GetFormattedPercent((((FertilizerPotency)data).DurationMultiplier - 1f) * 100f));
            potencyStatus.resolveTooltipCallback = (str, data) => string.Format(str, ((FertilizerPotency)data).agriculture);
        }
    }

    public class FertilizerWorkable : Workable
    {
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            overrideAnims = new[] { Assets.GetAnim("anim_interacts_planttender_kanim") };
            requiredSkillPerk = Db.Get().SkillPerks.CanFarmTinker.Id;
            attributeConverter = Db.Get().AttributeConverters.HarvestSpeed;
            attributeExperienceMultiplier = DUPLICANTSTATS.ATTRIBUTE_LEVELING.MOST_DAY_EXPERIENCE;
            skillExperienceSkillGroup = Db.Get().SkillGroups.Farming.Id;
            skillExperienceMultiplier = SKILLS.MOST_DAY_EXPERIENCE;
            workerStatusItem = Db.Get().DuplicantStatusItems.Fabricating;
            SetWorkTime(RanchPlusOptions.Instance.EnrichWorkTime);
        }

        protected override void OnCompleteWork(WorkerBase worker)
        {
            base.OnCompleteWork(worker);
            GetComponent<AutoFertilizer>().CompleteEnrichedDose(worker);
        }
    }
}
