using System.Collections.Generic;
using System.Text;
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

        [Serialize] private bool spaceMode;
        [Serialize] private int eggLimit;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private KSelectable selectable;
        [MyCmpReq] private KBatchedAnimController anim;
        [MyCmpReq] private Storage storage;
        [MyCmpReq] private TreeFilterable filter;

        private readonly List<GameObject> eggs = new List<GameObject>();
        private readonly List<KPrefabID> pullable = new List<KPrefabID>();
        private readonly List<FetchChore> orders = new List<FetchChore>();
        private MeterController meter;
        private HashedString currentAnim;
        private int incubating;
        private float averageProgress;
        private StatusSlot eggSlot;
        private StatusSlot filterSlot;

        private static StatusItem eggStatus;
        private static StatusItem noFilterStatus;

        private static RanchPlusOptions Opt => RanchPlusOptions.Instance;

        private int SlotCap => Mathf.Max(1, Mathf.RoundToInt(Opt.IncubatorMaxEggs));

        // A limit of 0 means it was never set, so new buildings start at the full slot count.
        private int MaxEggs => eggLimit <= 0 ? SlotCap : Mathf.Min(eggLimit, SlotCap);

        public bool HasFreeSlot
        {
            get
            {
                int count = 0;
                foreach (GameObject item in storage.items)
                    if (item != null && item.HasTag(GameTags.Egg))
                        count++;
                return count < MaxEggs;
            }
        }

        public static bool Holds(KPrefabID egg) =>
            egg != null && egg.transform.parent != null && egg.transform.parent.TryGetComponent(out AdvancedIncubator _);

        protected override void OnSpawn()
        {
            base.OnSpawn();
            anim.SetSymbolVisiblity("egg_target", false);
            meter = new MeterController(this, Meter.Offset.Infront, Grid.SceneLayer.NoLayer);
            energyConsumer.BaseWattageRating = Opt.RanchIdleWatts;
            Subscribe(-1697596308, OnStorageChange);
            filter.OnFilterChanged += OnFilterChanged;
            // Re-sends the stored event so eggs restored from a save see their incubator.
            storage.RenotifyAll();
            Visuals.Play(anim, ref currentAnim, OffAnims);
        }

        protected override void OnCleanUp()
        {
            filter.OnFilterChanged -= OnFilterChanged;
            CancelOrders();
            base.OnCleanUp();
        }

        public void Sim1000ms(float dt)
        {
            CollectEggs();
            bool on = operational.IsOperational;
            if (on && spaceMode && eggs.Count < MaxEggs)
                PullFromRoom();
            ReconcileOrders();

            incubating = 0;
            float progressSum = 0f;
            foreach (GameObject egg in eggs)
            {
                var smi = egg.GetSMI<IncubationMonitor.Instance>();
                if (smi == null)
                    continue;
                float max = smi.incubation.GetMax();
                progressSum += max > 0f ? smi.incubation.value / max : 1f;
                if (smi.incubation.value < max)
                    incubating++;
                // Replaces the duplicant song chore of the original incubator.
                if (on && !smi.HasSongBuff())
                    smi.ApplySongBuff();
            }
            averageProgress = eggs.Count > 0 ? progressSum / eggs.Count : 0f;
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

            MachineState state = !on ? MachineState.Off
                : eggs.Count >= MaxEggs ? MachineState.AtLimit
                : incubating > 0 ? (spaceMode ? MachineState.SpaceMode : MachineState.Working)
                : MachineState.Idle;
            Visuals.Apply(anim, state);
            Visuals.Play(anim, ref currentAnim, !on ? (eggs.Count > 0 ? UnpoweredAnims : OffAnims) : eggs.Count > 0 ? WorkingAnims : OffAnims);

            eggSlot.Set(selectable, eggStatus, this);
            filterSlot.Set(selectable, filter.AcceptedTags.Count == 0 && eggs.Count < MaxEggs ? noFilterStatus : null, this);
            LogicOut.Send(this, on && eggs.Count < MaxEggs);
        }

        private void CollectEggs()
        {
            eggs.Clear();
            foreach (GameObject item in storage.items)
                if (item != null && item.HasTag(GameTags.Egg))
                    eggs.Add(item);
        }

        private void PullFromRoom()
        {
            HashSet<Tag> accepted = filter.AcceptedTags;
            if (accepted.Count == 0)
                return;
            CavityInfo cavity = Game.Instance.roomProber.GetCavityForCell(Grid.PosToCell(this));
            if (cavity == null)
                return;
            pullable.Clear();
            pullable.AddRange(cavity.eggs);
            foreach (KPrefabID egg in pullable)
            {
                if (eggs.Count >= MaxEggs)
                    break;
                if (egg == null || egg.HasTag(GameTags.Stored) || egg.HasTag(GameTags.StoredPrivate) || egg.HasTag(GameTags.Entombed) || !accepted.Contains(egg.PrefabTag))
                    continue;
                if (!egg.TryGetComponent(out Pickupable pickupable) || pickupable.UnreservedFetchAmount <= 0f)
                    continue;
                storage.Store(egg.gameObject, true);
                eggs.Add(egg.gameObject);
            }
        }

        private void OnFilterChanged(HashSet<Tag> tags)
        {
            CancelOrders();
            ReconcileOrders();
        }

        private void CancelOrders()
        {
            FetchChore[] pending = orders.ToArray();
            orders.Clear();
            foreach (FetchChore order in pending)
                order.Cancel("Incubator changed");
        }

        // One fetch chore per free slot so duplicants never deliver more eggs than fit.
        private void ReconcileOrders()
        {
            orders.RemoveAll(order => order == null || order.isComplete);
            HashSet<Tag> accepted = filter.AcceptedTags;
            int wanted = accepted.Count == 0 ? 0 : Mathf.Max(0, MaxEggs - eggs.Count);
            for (int i = orders.Count - 1; i >= 0 && orders.Count > wanted; i--)
            {
                if (orders[i].driver != null)
                    continue;
                FetchChore surplus = orders[i];
                orders.RemoveAt(i);
                surplus.Cancel("Slot taken");
            }
            while (orders.Count < wanted)
                orders.Add(CreateOrder(accepted));
        }

        private FetchChore CreateOrder(HashSet<Tag> accepted)
        {
            float amount = float.MaxValue;
            foreach (Tag tag in accepted)
            {
                GameObject prefab = Assets.GetPrefab(tag);
                if (prefab != null && prefab.TryGetComponent(out PrimaryElement element))
                    amount = Mathf.Min(amount, element.MassPerUnit);
            }
            if (amount == float.MaxValue)
                amount = 1f;
            return new FetchChore(Db.Get().ChoreTypes.RanchingFetch, storage, amount, new HashSet<Tag>(accepted), FetchChore.MatchCriteria.MatchID, Tag.Invalid, null, null, true, OnOrderComplete, null, null, Operational.State.Functional);
        }

        private void OnOrderComplete(Chore chore) => orders.Remove(chore as FetchChore);

        private void OnStorageChange(object data)
        {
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
            ReconcileOrders();
        }

        public string GetSliderTooltipKey(int index) => "STRINGS.RANCHPLUS.INCUBATOR.SLIDER_TOOLTIP";

        public string GetSliderTooltip(int index) =>
            string.Format(ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.SLIDER_TOOLTIP"), MaxEggs);

        public static void CreateStatusItems()
        {
            eggStatus = new StatusItem("RanchPlusIncubatorEggs", ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.INCUBATOR.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            eggStatus.resolveStringCallback = (str, data) =>
            {
                var incubator = (AdvancedIncubator)data;
                return string.Format(str, incubator.eggs.Count, incubator.MaxEggs, GameUtil.GetFormattedPercent(incubator.averageProgress * 100f));
            };
            eggStatus.resolveTooltipCallback = (str, data) =>
            {
                var incubator = (AdvancedIncubator)data;
                var sb = new StringBuilder(str);
                foreach (GameObject egg in incubator.eggs)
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
