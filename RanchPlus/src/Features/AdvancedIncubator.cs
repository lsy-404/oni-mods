using System.Collections.Generic;
using System.Text;
using Klei.AI;
using KSerialization;
using UnityEngine;

namespace RanchPlus
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public class AdvancedIncubator : KMonoBehaviour, ISim1000ms, ICheckboxControl, ISingleSliderControl
    {
        private static readonly HashedString[] WorkingAnims = { "working_loop", "on" };
        private static readonly HashedString[] UnpoweredAnims = { "no_power_loop", "off" };
        private static readonly HashedString[] OffAnims = { "off", "on" };

        // Cancels the viability loss of the vanilla "incubation suppressed" effect (-1/60 per second).
        private const float SuppressedViabilityDelta = 1f / 60f;

        [Serialize] private bool spaceMode;
        [Serialize] private int eggLimit;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private KSelectable selectable;
        [MyCmpReq] private KBatchedAnimController anim;
        [MyCmpGet] private WorkFx fx;
        [MyCmpReq] private Storage storage;
        [MyCmpReq] private TreeFilterable filter;

        private readonly List<GameObject> eggs = new List<GameObject>();
        private readonly HashSet<GameObject> active = new HashSet<GameObject>(new IdentityComparer<GameObject>());
        private readonly List<GameObject> scratch = new List<GameObject>();
        private FilteredStorage filteredStorage;
        private MeterController meter;
        private HashedString currentAnim;
        private int incubating;
        private float averageProgress;
        private bool submerged;
        private StatusSlot eggSlot;
        private StatusSlot filterSlot;

        private static StatusItem eggStatus;
        private static StatusItem noFilterStatus;
        private static Effect stasisEffect;

        private static RanchPlusOptions Opt => RanchPlusOptions.Instance;

        private int SlotCap => Mathf.Max(1, Mathf.RoundToInt(Opt.IncubatorMaxEggs));

        // A limit of 0 means it was never set, so new buildings start at the full slot count.
        private int MaxEggs => eggLimit <= 0 ? SlotCap : Mathf.Min(eggLimit, SlotCap);

        public bool CanAccept(Pickupable egg) =>
            egg != null && egg.HasTag(GameTags.Egg) && storage.RemainingCapacity() >= egg.TotalAmount;

        public bool IsIncubating(GameObject egg) => active.Contains(egg);

        public static bool Holds(KPrefabID egg) =>
            egg != null && egg.transform.parent != null && egg.transform.parent.TryGetComponent(out AdvancedIncubator _);

        // Held eggs are left out of critter space and egg guarding unless that option is off.
        public static bool HidesFromCritters(KPrefabID egg) => RanchPlusOptions.Instance.IncubatorHideEggs && Holds(egg);

        protected override void OnSpawn()
        {
            base.OnSpawn();
            anim.SetSymbolVisiblity("egg_target", false);
            meter = new MeterController(this, Meter.Offset.Infront, Grid.SceneLayer.NoLayer);
            energyConsumer.BaseWattageRating = Opt.RanchIdleWatts;
            Subscribe(-1697596308, OnStorageChange);
            filteredStorage = new FilteredStorage(this, null, null, false, Db.Get().ChoreTypes.RanchingFetch);
            filteredStorage.FilterChanged();
            CollectEggs();
            AssignSlots();
            Visuals.Play(anim, ref currentAnim, OffAnims);
        }

        protected override void OnCleanUp()
        {
            filteredStorage?.CleanUp();
            base.OnCleanUp();
        }

        public void Sim1000ms(float dt)
        {
            bool on = operational.IsOperational;
            submerged = Grid.IsSubstantialLiquid(Grid.PosToCell(this));
            if (on && spaceMode)
                PullNearbyEggs();
            CollectEggs();
            AssignSlots();

            incubating = 0;
            float progressSum = 0f;
            foreach (GameObject egg in active)
            {
                var smi = egg.GetSMI<IncubationMonitor.Instance>();
                if (smi == null)
                    continue;
                float max = smi.incubation.GetMax();
                progressSum += max > 0f ? smi.incubation.value / max : 1f;
                if (smi.incubation.value < max)
                    incubating++;
                // Replaces the duplicant song chore of the original incubator.
                if (on && RanchPlusOptions.Instance.IncubatorLullaby && !smi.HasSongBuff())
                    smi.ApplySongBuff();
            }
            averageProgress = active.Count > 0 ? progressSum / active.Count : 0f;
            meter.SetPositionPercent(averageProgress);

            float watts = Opt.RanchIdleWatts;
            if (on)
            {
                watts += Opt.IncubatorWattsPerEgg * incubating;
                if (spaceMode)
                    watts *= Opt.TurboPowerMultiplier;
            }
            energyConsumer.BaseWattageRating = watts;
            operational.SetActive(on);

            bool full = storage.RemainingCapacity() <= 0f;
            bool slotsFull = active.Count >= MaxEggs;
            MachineState state = !on ? MachineState.Off
                : full ? MachineState.AtLimit
                : incubating > 0 ? (spaceMode ? MachineState.SpaceMode : MachineState.Working)
                : MachineState.Idle;
            Visuals.Apply(anim, state);
            fx?.Set(!on ? WorkFxState.Off : incubating > 0 ? WorkFxState.Working : WorkFxState.Idle);
            Visuals.Play(anim, ref currentAnim, !on ? (eggs.Count > 0 ? UnpoweredAnims : OffAnims) : active.Count > 0 ? WorkingAnims : OffAnims);

            eggSlot.Set(selectable, eggStatus, this);
            filterSlot.Set(selectable, filter.AcceptedTags.Count == 0 && !full ? noFilterStatus : null, this);
            LogicOut.Send(this, on && !slotsFull);
        }

        private void CollectEggs()
        {
            eggs.Clear();
            foreach (GameObject item in storage.items)
                if (item != null && item.HasTag(GameTags.Egg))
                    eggs.Add(item);
        }

        // The first eggs up to the slot limit incubate; the rest wait in stasis, losing no viability.
        private void AssignSlots()
        {
            scratch.Clear();
            foreach (GameObject egg in active)
                if (egg == null || !eggs.Contains(egg))
                    scratch.Add(egg);
            foreach (GameObject egg in scratch)
                active.Remove(egg);

            int limit = MaxEggs;
            while (active.Count > limit)
                SetIncubating(Pick(true, false), false);
            while (active.Count < limit)
            {
                GameObject next = Pick(false, true);
                if (next == null)
                    break;
                SetIncubating(next, true);
            }
            foreach (GameObject egg in eggs)
                SetStasis(egg, !active.Contains(egg));
        }

        // Promotes the most advanced waiting egg, or demotes the least advanced incubating one.
        private GameObject Pick(bool fromActive, bool highest)
        {
            GameObject best = null;
            float bestProgress = highest ? float.MinValue : float.MaxValue;
            foreach (GameObject egg in eggs)
            {
                if (active.Contains(egg) != fromActive)
                    continue;
                var smi = egg.GetSMI<IncubationMonitor.Instance>();
                float progress = smi != null ? smi.incubation.value : 0f;
                if (highest ? progress > bestProgress : progress < bestProgress)
                {
                    best = egg;
                    bestProgress = progress;
                }
            }
            return best;
        }

        private void SetIncubating(GameObject egg, bool on)
        {
            if (on)
                active.Add(egg);
            else
                active.Remove(egg);
            egg.GetSMI<IncubationMonitor.Instance>()?.OnOperationalChanged();
        }

        private static void SetStasis(GameObject egg, bool on)
        {
            if (egg == null || !egg.TryGetComponent(out Effects effects))
                return;
            on &= RanchPlusOptions.Instance.IncubatorStasis;
            bool has = effects.HasEffect(stasisEffect.Id);
            if (on && !has)
                effects.Add(stasisEffect, false);
            else if (!on && has)
                effects.Remove(stasisEffect);
        }

        // Submerged buildings gather from their pond, otherwise from their room.
        private void PullNearbyEggs()
        {
            HashSet<Tag> accepted = filter.AcceptedTags;
            if (accepted.Count == 0 || storage.RemainingCapacity() <= 0f)
                return;
            int origin = Grid.PosToCell(this);
            int world = gameObject.GetMyWorldId();
            CavityInfo cavity = Game.Instance.roomProber.GetCavityForCell(origin);
            FishOvercrowingManager.Pond pond = submerged ? FishOvercrowingManager.Instance.GetPond(origin) : null;

            foreach (IncubationMonitor.Instance smi in Components.IncubationMonitors.Items)
            {
                if (smi == null || smi.gameObject == null)
                    continue;
                KPrefabID egg = smi.GetComponent<KPrefabID>();
                if (egg.HasTag(GameTags.Stored) || egg.HasTag(GameTags.StoredPrivate) || egg.HasTag(GameTags.Entombed) || !accepted.Contains(egg.PrefabTag))
                    continue;
                if (egg.GetMyWorldId() != world || !InReach(Grid.PosToCell(egg), cavity, pond))
                    continue;
                if (!egg.TryGetComponent(out Pickupable pickupable) || pickupable.UnreservedFetchAmount <= 0f || !CanAccept(pickupable))
                    continue;
                storage.Store(egg.gameObject, true);
                if (storage.RemainingCapacity() <= 0f)
                    break;
            }
        }

        private bool InReach(int cell, CavityInfo cavity, FishOvercrowingManager.Pond pond)
        {
            if (!Grid.IsValidCell(cell))
                return false;
            if (submerged)
                return (pond != null && FishOvercrowingManager.Instance.GetPond(cell) == pond)
                    || (cavity != null && Grid.IsLiquid(cell) && Game.Instance.roomProber.GetCavityForCell(cell) == cavity);
            return cavity != null && Game.Instance.roomProber.GetCavityForCell(cell) == cavity;
        }

        private void OnStorageChange(object data)
        {
            if (data is GameObject item && item.HasTag(GameTags.Egg) && !storage.items.Contains(item))
            {
                active.Remove(item);
                SetStasis(item, false);
            }
            CavityInfo cavity = Game.Instance.roomProber.GetCavityForCell(Grid.PosToCell(this));
            if (cavity != null)
                cavity.occupancy.dirty = true;
        }

        public string CheckboxTitleKey => "STRINGS.RANCHPLUS.SPACEMODE.TITLE";

        public string CheckboxLabel => ModStrings.Get("STRINGS.RANCHPLUS.SPACEMODE.LABEL");

        public string CheckboxTooltip => ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.SPACEMODE_TOOLTIP");

        public bool GetCheckboxValue() => spaceMode;

        public void SetCheckboxValue(bool active) => spaceMode = active;

        public string SliderTitleKey => "STRINGS.RANCHPLUS.INCUBATOR.SLIDER_TITLE";

        public string SliderUnits => "";

        public int SliderDecimalPlaces(int index) => 0;

        public float GetSliderMin(int index) => 1f;

        public float GetSliderMax(int index) => SlotCap;

        public float GetSliderValue(int index) => MaxEggs;

        public void SetSliderValue(float value, int index)
        {
            eggLimit = Mathf.Clamp(Mathf.RoundToInt(value), 1, SlotCap);
            CollectEggs();
            AssignSlots();
        }

        public string GetSliderTooltipKey(int index) => "STRINGS.RANCHPLUS.INCUBATOR.SLIDER_TOOLTIP";

        public string GetSliderTooltip(int index) =>
            string.Format(ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.SLIDER_TOOLTIP"), MaxEggs);

        public static void CreateStatusItems()
        {
            stasisEffect = new Effect("RanchPlusEggStasis", ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.STASIS"), ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.STASIS_TOOLTIP"), 0f, true, false, false);
            stasisEffect.Add(new AttributeModifier(Db.Get().Amounts.Viability.deltaAttribute.Id, SuppressedViabilityDelta, ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.STASIS")));

            eggStatus = new StatusItem("RanchPlusIncubatorEggs", ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            eggStatus.resolveStringCallback = (str, data) =>
            {
                var incubator = (AdvancedIncubator)data;
                return string.Format(str, incubator.active.Count, incubator.MaxEggs, incubator.eggs.Count - incubator.active.Count,
                    GameUtil.GetFormattedPercent(incubator.averageProgress * 100f), incubator.submerged ? ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.MODE_WATER") : ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.MODE_ROOM"));
            };
            eggStatus.resolveTooltipCallback = (str, data) =>
            {
                var incubator = (AdvancedIncubator)data;
                var sb = new StringBuilder(str);
                foreach (GameObject egg in incubator.active)
                {
                    var smi = egg.GetSMI<IncubationMonitor.Instance>();
                    float max = smi != null ? smi.incubation.GetMax() : 0f;
                    float progress = smi != null && max > 0f ? smi.incubation.value / max : 0f;
                    sb.Append("\n").Append(STRINGS.UI.PRE_KEYWORD).Append(egg.GetProperName()).Append(STRINGS.UI.PST_KEYWORD)
                      .Append(": ").Append(GameUtil.GetFormattedPercent(progress * 100f));
                }
                return sb.ToString();
            };
            noFilterStatus = new StatusItem("RanchPlusIncubatorNoFilter", ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.NO_FILTER"), ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.NO_FILTER_TOOLTIP"), "status_item_need_supply_in", StatusItem.IconType.Custom, NotificationType.Neutral, false, OverlayModes.None.ID);
        }
    }
}
