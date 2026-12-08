using HarmonyLib;
using KSerialization;
using TUNING;
using UnityEngine;

namespace RanchPlus
{
    // Bonus Agriculture carried by a stack of vanilla Micronutrient Fertilizer made by an operator.
    [SerializationConfig(MemberSerialization.OptIn)]
    public class FertilizerBonus : KMonoBehaviour
    {
        // Same scaling as the vanilla crop tend.
        public const float EffectMultiplierPerPoint = 0.1f;

        [Serialize] private int bonus;

        [MyCmpGet] private KSelectable selectable;

        private static StatusItem bonusStatus;
        private System.Guid statusHandle;

        public int Bonus => bonus;

        public float DurationMultiplier => 1f + bonus * EffectMultiplierPerPoint;

        // Half of the operator's Machinery plus half of their Agriculture, rounded down, never negative.
        public static int FromOperator(WorkerBase worker)
        {
            var db = Db.Get().Attributes;
            float machinery = worker.GetAttributes().Get(db.Machinery).GetTotalValue();
            float agriculture = worker.GetAttributes().Get(db.Botanist).GetTotalValue();
            return Mathf.Max(0, Mathf.FloorToInt(machinery / 2f + agriculture / 2f));
        }

        public static int Of(GameObject go) => go != null && go.TryGetComponent(out FertilizerBonus b) ? b.bonus : 0;

        public void Set(int value)
        {
            bonus = Mathf.Max(0, value);
            RefreshStatus();
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            // Stacks only merge with stacks of the same bonus, so a bonus is never diluted.
            if (TryGetComponent(out Pickupable pickupable))
            {
                var original = pickupable.CanAbsorb;
                pickupable.CanAbsorb = other => original(other) && Of(other.gameObject) == bonus;
            }
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (selectable == null || bonusStatus == null)
                return;
            statusHandle = selectable.ToggleStatusItem(bonusStatus, statusHandle, bonus > 0, this);
        }

        public static void CreateStatusItems()
        {
            bonusStatus = new StatusItem("RanchPlusFertilizerBonus", ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZERBONUS.STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZERBONUS.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Good, false, OverlayModes.None.ID);
            bonusStatus.resolveStringCallback = (str, data) => string.Format(str, ((FertilizerBonus)data).bonus);
            bonusStatus.resolveTooltipCallback = (str, data) => string.Format(str, ((FertilizerBonus)data).bonus, GameUtil.GetFormattedPercent(((FertilizerBonus)data).bonus * EffectMultiplierPerPoint * 100f));
        }
    }

    [HarmonyPatch(typeof(FarmStationToolsConfig), nameof(FarmStationToolsConfig.CreatePrefab))]
    internal static class FarmStationToolsConfig_CreatePrefab
    {
        private static void Postfix(GameObject __result) => __result.AddOrGet<FertilizerBonus>();
    }

    // A split-off piece keeps the bonus of the stack it came from.
    [HarmonyPatch(typeof(EntitySplitter), nameof(EntitySplitter.Split))]
    internal static class EntitySplitter_Split
    {
        private static void Postfix(Pickupable pickupable, Pickupable __result)
        {
            if (__result != null && __result != pickupable && __result.TryGetComponent(out FertilizerBonus piece))
                piece.Set(FertilizerBonus.Of(pickupable.gameObject));
        }
    }

    // A Duplicant tending with a bonus dose adds the dose's bonus to their own Agriculture.
    [HarmonyPatch(typeof(Tinkerable), "OnCompleteWork")]
    internal static class Tinkerable_OnCompleteWork
    {
        private static void Prefix(Tinkerable __instance, WorkerBase worker, out float __state)
        {
            __state = 0f;
            if (__instance.tinkerMaterialTag != FarmStationToolsConfig.tag || !__instance.TryGetComponent(out Storage storage))
                return;
            int best = 0;
            foreach (GameObject item in storage.items)
                if (item != null && item.HasTag(FarmStationToolsConfig.tag))
                    best = Mathf.Max(best, FertilizerBonus.Of(item));
            if (best <= 0)
                return;
            float agriculture = worker.GetAttributes().Get(Db.Get().Attributes.Get(__instance.effectAttributeId)).GetTotalValue();
            float baseline = 1f + agriculture * __instance.effectMultiplier;
            __state = baseline > 0f ? (baseline + best * __instance.effectMultiplier) / baseline : 0f;
        }

        private static void Postfix(Tinkerable __instance, float __state)
        {
            if (__state <= 0f || !__instance.TryGetComponent(out Klei.AI.Effects effects))
                return;
            Klei.AI.EffectInstance effect = effects.Get(__instance.addedEffect);
            if (effect != null)
                effect.timeRemaining *= __state;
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
            GetComponent<AutoFertilizer>().CompleteOperatedDose(worker);
        }
    }
}
