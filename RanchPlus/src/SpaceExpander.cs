using System;
using System.Collections.Generic;
using KSerialization;
using HarmonyLib;

namespace RanchPlus
{
    [HarmonyPatch(typeof(Game), "OnPrefabInit")]
    internal static class Game_OnPrefabInit
    {
        private static void Prefix()
        {
            CritterSpaceExpander.ClearRegistry();
            RoomSpaceExpander.ClearRegistry();
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public abstract class SpaceExpanderBase : KMonoBehaviour, ISim1000ms
    {
        [MyCmpReq] protected Operational operational;
        [MyCmpReq] protected EnergyConsumer energyConsumer;
        [MyCmpReq] protected KSelectable selectable;
        [MyCmpReq] private KBatchedAnimController anim;
        [MyCmpGet] private WorkFx fx;
        private HashedString currentAnim;

        private int cell;
        private bool providing;
        private StatusSlot statusSlot;
        protected float watts;

        protected static StatusItem standbyStatus;

        private static readonly Action<object, object> OnOperationalChangedDelegate = (c, _) => ((SpaceExpanderBase)c).Refresh();

        protected abstract List<SpaceExpanderBase> Registry { get; }

        protected abstract StatusItem ActiveStatus { get; }

        protected abstract float WattsPerCell { get; }

        protected abstract float MaxWatts { get; }

        // Returns how many cells this expander currently adjusts.
        protected abstract int UpdateNeed(CavityInfo cavity);

        protected virtual void OnProvidingChanged()
        {
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            cell = Grid.PosToCell(this);
            Registry.Add(this);
            Subscribe((int)GameHashes.OperationalChanged, OnOperationalChangedDelegate, this);
            Refresh();
        }

        protected override void OnCleanUp()
        {
            Registry.Remove(this);
            if (providing)
                OnProvidingChanged();
            base.OnCleanUp();
        }

        public void Sim1000ms(float dt) => Refresh();

        private void Refresh()
        {
            bool nowProviding = operational.IsOperational;
            if (nowProviding != providing)
            {
                providing = nowProviding;
                OnProvidingChanged();
            }

            RoomProber prober = Game.Instance != null ? Game.Instance.roomProber : null;
            CavityInfo cavity = prober?.GetCavityForCell(cell);
            bool primary = providing && cavity != null && Primary(Registry, cavity) == this;

            watts = 0f;
            StatusItem status = null;
            if (primary)
            {
                watts = Math.Min(MaxWatts, WattsPerCell * UpdateNeed(cavity));
                status = ActiveStatus;
            }
            else if (providing)
            {
                status = standbyStatus;
            }

            energyConsumer.BaseWattageRating = watts;
            operational.SetActive(primary && watts > 0f);
            statusSlot.Set(selectable, status, this);

            MachineState state = !providing ? MachineState.Off
                : watts <= 0f ? MachineState.Idle
                : watts >= MaxWatts ? MachineState.AtLimit
                : MachineState.Working;
            Visuals.Apply(anim, state);
            fx?.Set(state == MachineState.Off ? WorkFxState.Off : state == MachineState.Idle ? WorkFxState.Idle : WorkFxState.Working);
            if (state == MachineState.Off)
                Visuals.Play(anim, ref currentAnim, "off", "on");
            else
                Visuals.Play(anim, ref currentAnim, "on", "off");
        }

        protected void DirtyCavity()
        {
            if (Game.Instance != null && Game.Instance.roomProber != null && Grid.IsValidCell(cell))
                Game.Instance.roomProber.SolidChangedEvent(cell, false);
        }

        protected static SpaceExpanderBase Primary(List<SpaceExpanderBase> registry, CavityInfo cavity)
        {
            RoomProber prober = Game.Instance != null ? Game.Instance.roomProber : null;
            if (cavity == null || prober == null || registry.Count == 0)
                return null;
            foreach (var e in registry)
                if (e != null && e.providing && prober.GetCavityForCell(e.cell) == cavity)
                    return e;
            return null;
        }

        protected string WattsLabel => GameUtil.GetFormattedWattage(watts);

        public static void CreateStatusItems()
        {
            standbyStatus = new StatusItem("RanchPlusExpanderStandby", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STANDBY"), ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STANDBY"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public class CritterSpaceExpander : SpaceExpanderBase
    {
        private static readonly List<SpaceExpanderBase> All = new List<SpaceExpanderBase>();
        private static StatusItem activeStatus;

        internal static void ClearRegistry() => All.Clear();

        private int landBonus;
        private int waterBonus;

        protected override List<SpaceExpanderBase> Registry => All;

        protected override StatusItem ActiveStatus => activeStatus;

        protected override float WattsPerCell => RanchPlusOptions.Instance.CritterWattsPerCell;

        protected override float MaxWatts => RanchPlusOptions.Instance.CritterMaxWatts;

        protected override int UpdateNeed(CavityInfo cavity)
        {
            landBonus = LandNeed(cavity);
            waterBonus = MaxWaterNeed(cavity);
            return Math.Max(landBonus, waterBonus);
        }

        private static int LandNeed(CavityInfo cavity)
        {
            var occ = cavity.occupancy;
            return Math.Max(0, occ.OccupiedCellCount + occ.HatchedEggOccupiedCellCount - cavity.NumCells);
        }

        private static int PondNeed(FishOvercrowingManager.Pond pond)
        {
            var occ = pond.occupancy;
            return Math.Max(0, occ.OccupiedCellCount + occ.HatchedEggOccupiedCellCount - pond.cellCount);
        }

        private static int MaxWaterNeed(CavityInfo cavity)
        {
            var manager = FishOvercrowingManager.Instance;
            if (manager == null)
                return 0;
            int need = 0;
            foreach (var fish in cavity.fishes)
            {
                if (fish == null)
                    continue;
                var pond = manager.GetPond(Grid.PosToCell(fish));
                if (pond != null)
                    need = Math.Max(need, PondNeed(pond));
            }
            return need;
        }

        public static int LandBonus(CavityInfo cavity) => Primary(All, cavity) == null ? 0 : LandNeed(cavity);

        public static int WaterBonus(CavityInfo cavity, FishOvercrowingManager.Pond pond) =>
            pond == null || Primary(All, cavity) == null ? 0 : PondNeed(pond);

        public static new void CreateStatusItems()
        {
            activeStatus = new StatusItem("RanchPlusCritterExpander", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.CRITTER_STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            activeStatus.resolveStringCallback = (str, data) =>
            {
                var e = (CritterSpaceExpander)data;
                return string.Format(str, e.landBonus, e.waterBonus, e.WattsLabel);
            };
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public class RoomSpaceExpander : SpaceExpanderBase
    {
        private static readonly List<SpaceExpanderBase> All = new List<SpaceExpanderBase>();
        private static StatusItem activeStatus;

        internal static void ClearRegistry() => All.Clear();

        private int delta;
        private string targetRoom = "";

        protected override List<SpaceExpanderBase> Registry => All;

        protected override StatusItem ActiveStatus => activeStatus;

        protected override float WattsPerCell => RanchPlusOptions.Instance.RoomWattsPerCell;

        protected override float MaxWatts => RanchPlusOptions.Instance.RoomMaxWatts;

        protected override void OnProvidingChanged() => DirtyCavity();

        protected override int UpdateNeed(CavityInfo cavity)
        {
            int newDelta = RoomRules.ComputeRoomDelta(cavity, out RoomType target);
            targetRoom = target != null ? target.Name : "";
            if (newDelta != delta)
            {
                delta = newDelta;
                DirtyCavity();
            }
            return Math.Abs(delta);
        }

        public static bool Serves(CavityInfo cavity) => Primary(All, cavity) != null;

        public static int RoomDelta(CavityInfo cavity)
        {
            var e = (RoomSpaceExpander)Primary(All, cavity);
            return e == null ? 0 : e.delta;
        }

        public static new void CreateStatusItems()
        {
            activeStatus = new StatusItem("RanchPlusRoomExpander", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.ROOM_STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            activeStatus.resolveStringCallback = (str, data) =>
            {
                var e = (RoomSpaceExpander)data;
                string signed = e.delta > 0 ? "+" + e.delta : e.delta.ToString();
                return string.Format(str, signed, e.targetRoom, e.WattsLabel);
            };
        }
    }
}
