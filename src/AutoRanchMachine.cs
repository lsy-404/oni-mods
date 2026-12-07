using System.Collections.Generic;
using Klei.AI;
using KSerialization;
using UnityEngine;

namespace RanchPlus
{
    public enum RanchJob
    {
        Groom,
        Shear,
        Milk,
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public class AutoRanchMachine : KMonoBehaviour, ISim1000ms, ISingleSliderControl
    {
        public const float IdleWatts = 20f;
        public const int MaxGear = 16;
        private const string RanchedEffect = "Ranched";
        private const float MilkHeadroomKg = 100f;
        private static readonly HashedString[] WorkingAnims = { "working_loop", "on" };
        private static readonly HashedString[] IdleAnims = { "on", "idle" };
        private static readonly HashedString[] OffAnims = { "off", "on" };
        private static readonly KAnimHashedString MilkFx = new KAnimHashedString("gushfx");

        public RanchJob job;
        public bool aquatic;

        [Serialize]
        private int gear = 4;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private KSelectable selectable;
        [MyCmpReq] private RoomTracker roomTracker;
        [MyCmpReq] private KBatchedAnimController anim;
        [MyCmpGet] private Storage storage;
        [MyCmpGet] private UnderwaterShearingStaion shearSymbol;

        private readonly Dictionary<KPrefabID, float> working = new Dictionary<KPrefabID, float>();
        private readonly List<KPrefabID> scratch = new List<KPrefabID>();
        private StatusSlot statusSlot;
        private HashedString currentAnim;
        private Tag shownShear = Tag.Invalid;
        private int waiting;

        private static StatusItem workingStatus;
        private static StatusItem noStableStatus;

        public static float WattsPerCritter(RanchJob job) => job == RanchJob.Shear ? 60f : 40f;

        public static float WorkTime(RanchJob job) => job == RanchJob.Milk ? 20f : 12f;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            gear = Mathf.Clamp(gear, 1, MaxGear);
            energyConsumer.BaseWattageRating = IdleWatts;
            PlayAnim(OffAnims);
        }

        public void Sim1000ms(float dt)
        {
            bool inStable = roomTracker.IsInCorrectRoom();
            if (!operational.IsOperational || !inStable)
            {
                working.Clear();
                waiting = 0;
                energyConsumer.BaseWattageRating = IdleWatts;
                operational.SetActive(false);
                statusSlot.Set(selectable, inStable ? null : noStableStatus, this);
                PlayAnim(OffAnims);
                HideShearSymbol();
                return;
            }

            CavityInfo cavity = Game.Instance.roomProber.GetCavityForCell(Grid.PosToCell(this));
            DropInvalid(cavity);
            Fill(cavity);

            scratch.Clear();
            scratch.AddRange(working.Keys);
            float workTime = WorkTime(job);
            foreach (var critter in scratch)
            {
                float progress = working[critter] + dt;
                if (progress >= workTime)
                {
                    Complete(critter.gameObject);
                    working.Remove(critter);
                }
                else
                {
                    working[critter] = progress;
                }
            }

            energyConsumer.BaseWattageRating = IdleWatts + WattsPerCritter(job) * working.Count;
            operational.SetActive(true);
            statusSlot.Set(selectable, workingStatus, this);
            UpdateWorkingVisuals();
        }

        private bool Eligible(KPrefabID critter, CavityInfo cavity)
        {
            if (critter == null || critter.HasTag(GameTags.Dead) || critter.HasTag(GameTags.Stored))
                return false;
            if (critter.HasTag(GameTags.Creatures.Swimmer) != aquatic)
                return false;
            if (critter.GetSMI<RanchableMonitor.Instance>() == null)
                return false;
            switch (job)
            {
                case RanchJob.Groom:
                    if (!critter.TryGetComponent(out Effects effects) || effects.HasEffect(RanchedEffect))
                        return false;
                    break;
                case RanchJob.Shear:
                    if (!(critter.GetSMI<IShearable>()?.IsFullyGrown() ?? false))
                        return false;
                    break;
                case RanchJob.Milk:
                    if (!(critter.GetSMI<IMilkable>()?.IsReadyToBeMilked() ?? false))
                        return false;
                    break;
            }
            return Game.Instance.roomProber.GetCavityForCell(Grid.PosToCell(critter)) == cavity;
        }

        private void DropInvalid(CavityInfo cavity)
        {
            scratch.Clear();
            foreach (var critter in working.Keys)
                if (!Eligible(critter, cavity))
                    scratch.Add(critter);
            foreach (var critter in scratch)
                working.Remove(critter);
        }

        private void Fill(CavityInfo cavity)
        {
            waiting = 0;
            if (cavity == null)
                return;
            foreach (var critter in cavity.creatures)
            {
                if (working.ContainsKey(critter) || !Eligible(critter, cavity))
                    continue;
                bool full = working.Count >= gear
                    || (job == RanchJob.Milk && storage != null && storage.RemainingCapacity() < MilkHeadroomKg * (working.Count + 1));
                if (full)
                    waiting++;
                else
                    working.Add(critter, 0f);
            }
        }

        // Outcomes match the vanilla stations operated by an unskilled rancher.
        private void Complete(GameObject critter)
        {
            switch (job)
            {
                case RanchJob.Groom:
                    critter.GetComponent<Effects>().Add(RanchedEffect, true);
                    AmountInstance hp = Db.Get().Amounts.HitPoints.Lookup(critter);
                    hp?.ApplyDelta(hp.GetMax() - hp.value + 1f);
                    break;
                case RanchJob.Shear:
                    IShearable shearable = critter.GetSMI<IShearable>();
                    var drop = shearable.GetItemDroppedOnShear();
                    DropItem(critter, drop.first, drop.second);
                    shearable.Shear();
                    PopFx(critter, Assets.GetPrefab(drop.first).GetProperName(), drop.second);
                    break;
                case RanchJob.Milk:
                    IMilkable milkable = critter.GetSMI<IMilkable>();
                    float before = storage.MassStored();
                    milkable.MilkingComplete(storage);
                    PopFx(critter, ElementLoader.FindElementByHash(milkable.GetMilkElement()).name, storage.MassStored() - before);
                    break;
            }
        }

        private void DropItem(GameObject critter, Tag item, float mass)
        {
            PrimaryElement source = critter.GetComponent<PrimaryElement>();
            GameObject go = Util.KInstantiate(Assets.GetPrefab(item));
            go.transform.SetPosition(Grid.CellToPosCCC(Grid.PosToCell(this), Grid.SceneLayer.Ore));
            PrimaryElement element = go.GetComponent<PrimaryElement>();
            element.Temperature = source.Temperature;
            element.Mass = mass;
            element.AddDisease(source.DiseaseIdx, source.DiseaseCount, "Shearing");
            go.SetActive(true);
        }

        private static void PopFx(GameObject critter, string name, float mass)
        {
            if (mass > 0f)
                PopFXManager.Instance.SpawnFX(PopFXManager.Instance.sprite_Resource, name + " " + GameUtil.GetFormattedMass(mass), critter.transform);
        }

        private void UpdateWorkingVisuals()
        {
            PlayAnim(working.Count > 0 ? WorkingAnims : IdleAnims);
            if (working.Count == 0)
            {
                HideShearSymbol();
                return;
            }

            KPrefabID first = null;
            foreach (var critter in working.Keys)
            {
                first = critter;
                break;
            }
            if (job == RanchJob.Shear && shearSymbol != null)
            {
                Tag item = first.GetSMI<IShearable>().GetItemDroppedOnShear().first;
                if (item != shownShear)
                {
                    shownShear = item;
                    shearSymbol.UpdateShearableSymbol(item);
                }
            }
            else if (job == RanchJob.Milk)
            {
                Color color = ElementLoader.FindElementByHash(first.GetSMI<IMilkable>().GetMilkElement()).substance.colour;
                color.a = 1f;
                anim.SetSymbolTint(MilkFx, color);
            }
        }

        private void HideShearSymbol()
        {
            if (shearSymbol == null || shownShear == Tag.Invalid)
                return;
            shownShear = Tag.Invalid;
            shearSymbol.HideShearableSymbol();
        }

        private void PlayAnim(HashedString[] candidates)
        {
            foreach (var name in candidates)
            {
                if (!anim.HasAnimation(name))
                    continue;
                if (name != currentAnim)
                {
                    currentAnim = name;
                    anim.Play(name, KAnim.PlayMode.Loop);
                }
                return;
            }
        }

        public string SliderTitleKey => "STRINGS.RANCHPLUS.RANCHER.SLIDER_TITLE";

        public string SliderUnits => "";

        public int SliderDecimalPlaces(int index) => 0;

        public float GetSliderMin(int index) => 1f;

        public float GetSliderMax(int index) => MaxGear;

        public float GetSliderValue(int index) => gear;

        public void SetSliderValue(float value, int index)
        {
            gear = Mathf.Clamp(Mathf.RoundToInt(value), 1, MaxGear);
        }

        public string GetSliderTooltipKey(int index) => "STRINGS.RANCHPLUS.RANCHER.SLIDER_TOOLTIP";

        public string GetSliderTooltip(int index) =>
            string.Format(ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.SLIDER_TOOLTIP"), gear, WattsPerCritter(job));

        public static void CreateStatusItems()
        {
            workingStatus = new StatusItem("RanchPlusRancherWorking", ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            workingStatus.resolveStringCallback = (str, data) =>
            {
                var m = (AutoRanchMachine)data;
                return string.Format(str, m.working.Count, m.gear, m.waiting);
            };
            workingStatus.resolveTooltipCallback = (str, data) =>
            {
                var m = (AutoRanchMachine)data;
                var sb = new System.Text.StringBuilder(str);
                float workTime = WorkTime(m.job);
                foreach (var pair in m.working)
                {
                    if (pair.Key == null)
                        continue;
                    sb.Append("\n    • ").Append(pair.Key.GetProperName()).Append("  ").Append(GameUtil.GetFormattedPercent(100f * pair.Value / workTime));
                }
                return sb.ToString();
            };
            noStableStatus = new StatusItem("RanchPlusNoStable", ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.NO_STABLE"), ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.NO_STABLE"), "", StatusItem.IconType.Exclamation, NotificationType.BadMinor, false, OverlayModes.None.ID);
        }
    }
}
