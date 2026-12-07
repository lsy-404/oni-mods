using System.Collections.Generic;
using Klei.AI;
using KSerialization;
using UnityEngine;

namespace RanchPlus
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public class AutoGroomer : KMonoBehaviour, ISim1000ms, ISingleSliderControl
    {
        public const float IdleWatts = 20f;
        public const float WattsPerCritter = 40f;
        public const float GroomTime = 12f;
        public const int MaxGear = 16;
        // Slider position past MaxGear means unlimited.
        public const int UnlimitedGear = MaxGear + 1;
        private const string RanchedEffect = "Ranched";

        public bool aquatic;

        [Serialize]
        private int gear = 4;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private KSelectable selectable;
        [MyCmpReq] private RoomTracker roomTracker;

        private readonly Dictionary<KPrefabID, float> grooming = new Dictionary<KPrefabID, float>();
        private readonly List<KPrefabID> scratch = new List<KPrefabID>();
        private StatusSlot statusSlot;

        private static StatusItem groomingStatus;
        private static StatusItem noStableStatus;

        private int Capacity => gear >= UnlimitedGear ? int.MaxValue : gear;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            gear = Mathf.Clamp(gear, 1, UnlimitedGear);
            energyConsumer.BaseWattageRating = IdleWatts;
        }

        public void Sim1000ms(float dt)
        {
            bool inStable = roomTracker.IsInCorrectRoom();
            if (!operational.IsOperational || !inStable)
            {
                grooming.Clear();
                operational.SetActive(false);
                statusSlot.Set(selectable, inStable ? null : noStableStatus, this);
                return;
            }

            CavityInfo cavity = Game.Instance.roomProber.GetCavityForCell(Grid.PosToCell(this));
            DropInvalid(cavity);
            Fill(cavity);

            scratch.Clear();
            scratch.AddRange(grooming.Keys);
            foreach (var critter in scratch)
            {
                float progress = grooming[critter] + dt;
                if (progress >= GroomTime)
                {
                    Groom(critter.gameObject);
                    grooming.Remove(critter);
                }
                else
                {
                    grooming[critter] = progress;
                }
            }

            energyConsumer.BaseWattageRating = IdleWatts + WattsPerCritter * grooming.Count;
            operational.SetActive(true);
            statusSlot.Set(selectable, groomingStatus, this);
        }

        private bool Eligible(KPrefabID critter, CavityInfo cavity)
        {
            if (critter == null || critter.HasTag(GameTags.Dead) || critter.HasTag(GameTags.Stored))
                return false;
            if (critter.HasTag(GameTags.Creatures.Swimmer) != aquatic)
                return false;
            if (critter.GetSMI<RanchableMonitor.Instance>() == null)
                return false;
            if (!critter.TryGetComponent(out Effects effects) || effects.HasEffect(RanchedEffect))
                return false;
            return Game.Instance.roomProber.GetCavityForCell(Grid.PosToCell(critter)) == cavity;
        }

        private void DropInvalid(CavityInfo cavity)
        {
            scratch.Clear();
            foreach (var critter in grooming.Keys)
                if (!Eligible(critter, cavity))
                    scratch.Add(critter);
            foreach (var critter in scratch)
                grooming.Remove(critter);
        }

        private void Fill(CavityInfo cavity)
        {
            if (cavity == null)
                return;
            int capacity = Capacity;
            foreach (var critter in cavity.creatures)
            {
                if (grooming.Count >= capacity)
                    break;
                if (!grooming.ContainsKey(critter) && Eligible(critter, cavity))
                    grooming.Add(critter, 0f);
            }
        }

        // Same outcome as a Grooming Station with an unskilled rancher.
        private static void Groom(GameObject critter)
        {
            critter.GetComponent<Effects>().Add(RanchedEffect, true);
            AmountInstance hp = Db.Get().Amounts.HitPoints.Lookup(critter);
            hp?.ApplyDelta(hp.GetMax() - hp.value + 1f);
        }

        public string SliderTitleKey => "STRINGS.RANCHPLUS.GROOMER.SLIDER_TITLE";

        public string SliderUnits => "";

        public int SliderDecimalPlaces(int index) => 0;

        public float GetSliderMin(int index) => 1f;

        public float GetSliderMax(int index) => UnlimitedGear;

        public float GetSliderValue(int index) => gear;

        public void SetSliderValue(float value, int index)
        {
            gear = Mathf.Clamp(Mathf.RoundToInt(value), 1, UnlimitedGear);
        }

        public string GetSliderTooltipKey(int index) => "STRINGS.RANCHPLUS.GROOMER.SLIDER_TOOLTIP";

        public string GetSliderTooltip(int index) =>
            string.Format(ModStrings.Get("STRINGS.RANCHPLUS.GROOMER.SLIDER_TOOLTIP"), GearLabel());

        private string GearLabel() => gear >= UnlimitedGear ? ModStrings.Get("STRINGS.RANCHPLUS.UNLIMITED") : gear.ToString();

        public static void CreateStatusItems()
        {
            groomingStatus = new StatusItem("RanchPlusGrooming", ModStrings.Get("STRINGS.RANCHPLUS.GROOMER.STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.GROOMER.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            groomingStatus.resolveStringCallback = (str, data) =>
            {
                var g = (AutoGroomer)data;
                return string.Format(str, g.grooming.Count, g.GearLabel());
            };
            noStableStatus = new StatusItem("RanchPlusNoStable", ModStrings.Get("STRINGS.RANCHPLUS.GROOMER.NO_STABLE"), ModStrings.Get("STRINGS.RANCHPLUS.GROOMER.NO_STABLE"), "", StatusItem.IconType.Exclamation, NotificationType.BadMinor, false, OverlayModes.None.ID);
        }
    }
}
