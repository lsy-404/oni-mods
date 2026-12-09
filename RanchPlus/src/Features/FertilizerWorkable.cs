using TUNING;
using UnityEngine;

namespace RanchPlus
{
    // A Crop Tending Duplicant tunes the Auto Fertilizer; every dose it applies for a while carries their bonus.
    public class FertilizerWorkable : Workable
    {
        // Half of the operator's Machinery plus half of their Agriculture, rounded down, never negative.
        public static int BonusFrom(WorkerBase worker)
        {
            var db = Db.Get().Attributes;
            float machinery = worker.GetAttributes().Get(db.Machinery).GetTotalValue();
            float agriculture = worker.GetAttributes().Get(db.Botanist).GetTotalValue();
            return Mathf.Max(0, Mathf.FloorToInt(machinery / 2f + agriculture / 2f));
        }

        // Vanilla Engie's Tune-Up duration: base effect duration scaled by the operator's Machinery.
        public static float DurationFrom(WorkerBase worker)
        {
            float machinery = worker.GetAttributes().Get(Db.Get().Attributes.Machinery).GetTotalValue();
            return Db.Get().effects.Get("PowerTinker").duration * (1f + machinery * MachineryDurationMultiplier);
        }

        private const float MachineryDurationMultiplier = 0.025f;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            overrideAnims = new[] { Assets.GetAnim("anim_interacts_planttender_kanim") };
            requiredSkillPerk = Db.Get().SkillPerks.CanFarmTinker.Id;
            attributeConverter = Db.Get().AttributeConverters.HarvestSpeed;
            attributeExperienceMultiplier = DUPLICANTSTATS.ATTRIBUTE_LEVELING.MOST_DAY_EXPERIENCE;
            skillExperienceSkillGroup = Db.Get().SkillGroups.Farming.Id;
            skillExperienceMultiplier = SKILLS.MOST_DAY_EXPERIENCE;
            workerStatusItem = Db.Get().DuplicantStatusItems.Tinkering;
            SetWorkTime(RanchPlusOptions.Instance.OperateWorkTime);
        }

        protected override void OnCompleteWork(WorkerBase worker)
        {
            base.OnCompleteWork(worker);
            GetComponent<AutoFertilizer>().ApplyOperatorBonus(BonusFrom(worker), DurationFrom(worker));
        }
    }
}
