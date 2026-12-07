using System;
using System.Collections.Generic;
using KSerialization;

namespace RanchPlus
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public abstract class SpaceExpanderBase : KMonoBehaviour, ISim1000ms, ITurboModeControl
    {
        public const float WattsPerCell = 1.25f;
        public const float UnlimitedWatts = 1000f;
        public const int Unlimited = 1_000_000;

        [Serialize]
        protected bool unlimited;

        [MyCmpReq] protected Operational operational;
        [MyCmpReq] protected EnergyConsumer energyConsumer;
        [MyCmpReq] protected KSelectable selectable;

        private int cell;
        private bool providing;
        private StatusSlot statusSlot;

        protected static StatusItem unlimitedStatus;
        protected static StatusItem standbyStatus;

        private static readonly Action<object, object> OnOperationalChangedDelegate = (c, _) => ((SpaceExpanderBase)c).Refresh();

        protected abstract List<SpaceExpanderBase> Registry { get; }

        protected abstract StatusItem ActiveStatus { get; }

        // Returns the cell bonus this expander must currently supply.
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

            CavityInfo cavity = Game.Instance.roomProber.GetCavityForCell(cell);
            bool primary = providing && cavity != null && Primary(Registry, cavity) == this;

            float watts = 0f;
            StatusItem status = null;
            if (primary)
            {
                if (unlimited)
                {
                    watts = UnlimitedWatts;
                    status = unlimitedStatus;
                }
                else
                {
                    watts = WattsPerCell * UpdateNeed(cavity);
                    status = ActiveStatus;
                }
            }
            else if (providing)
            {
                status = standbyStatus;
            }

            energyConsumer.BaseWattageRating = watts;
            operational.SetActive(primary && watts > 0f);
            statusSlot.Set(selectable, status, this);
        }

        protected void DirtyCavity()
        {
            if (Game.Instance != null && Game.Instance.roomProber != null && Grid.IsValidCell(cell))
                Game.Instance.roomProber.SolidChangedEvent(cell, false);
        }

        // Unlimited expanders win so a single building serves the whole cavity.
        protected static SpaceExpanderBase Primary(List<SpaceExpanderBase> registry, CavityInfo cavity)
        {
            if (cavity == null || registry.Count == 0)
                return null;
            SpaceExpanderBase first = null;
            foreach (var e in registry)
            {
                if (!e.providing || Game.Instance.roomProber.GetCavityForCell(e.cell) != cavity)
                    continue;
                if (e.unlimited)
                    return e;
                if (first == null)
                    first = e;
            }
            return first;
        }

        public bool IsTurboModeAvailable => true;

        public bool IsTurboModeActive => unlimited;

        public void SetTurboModeActive(bool active)
        {
            if (unlimited == active)
                return;
            unlimited = active;
            if (providing)
                OnProvidingChanged();
            Refresh();
        }

        public static void CreateSharedStatusItems()
        {
            unlimitedStatus = new StatusItem("RanchPlusExpanderUnlimited", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.UNLIMITED_STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.UNLIMITED_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            standbyStatus = new StatusItem("RanchPlusExpanderStandby", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STANDBY"), ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STANDBY"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public class CritterSpaceExpander : SpaceExpanderBase
    {
        private static readonly List<SpaceExpanderBase> All = new List<SpaceExpanderBase>();
        private static StatusItem activeStatus;

        private int landBonus;
        private int waterBonus;

        protected override List<SpaceExpanderBase> Registry => All;

        protected override StatusItem ActiveStatus => activeStatus;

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

        public static int LandBonus(CavityInfo cavity)
        {
            var e = Primary(All, cavity);
            if (e == null)
                return 0;
            return e.IsTurboModeActive ? Unlimited : LandNeed(cavity);
        }

        public static int WaterBonus(CavityInfo cavity, FishOvercrowingManager.Pond pond)
        {
            if (pond == null)
                return 0;
            var e = Primary(All, cavity);
            if (e == null)
                return 0;
            return e.IsTurboModeActive ? Unlimited : PondNeed(pond);
        }

        public static void CreateStatusItems()
        {
            activeStatus = new StatusItem("RanchPlusCritterExpander", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.CRITTER_STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            activeStatus.resolveStringCallback = (str, data) =>
            {
                var e = (CritterSpaceExpander)data;
                return string.Format(str, e.landBonus, e.waterBonus);
            };
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public class RoomSpaceExpander : SpaceExpanderBase
    {
        private static readonly List<SpaceExpanderBase> All = new List<SpaceExpanderBase>();
        private static StatusItem activeStatus;

        private int need;
        private string targetRoom = "";

        protected override List<SpaceExpanderBase> Registry => All;

        protected override StatusItem ActiveStatus => activeStatus;

        protected override void OnProvidingChanged() => DirtyCavity();

        protected override int UpdateNeed(CavityInfo cavity)
        {
            int newNeed = RoomRules.ComputeRoomNeed(cavity, out RoomType target);
            targetRoom = target != null ? target.Name : "";
            if (newNeed != need)
            {
                need = newNeed;
                DirtyCavity();
            }
            return need;
        }

        public static bool Serves(CavityInfo cavity) => Primary(All, cavity) != null;

        public static int RoomBonus(CavityInfo cavity)
        {
            var e = (RoomSpaceExpander)Primary(All, cavity);
            if (e == null)
                return 0;
            return e.IsTurboModeActive ? Unlimited : e.need;
        }

        public static void CreateStatusItems()
        {
            activeStatus = new StatusItem("RanchPlusRoomExpander", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.ROOM_STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            activeStatus.resolveStringCallback = (str, data) =>
            {
                var e = (RoomSpaceExpander)data;
                return string.Format(str, e.need, e.targetRoom);
            };
        }
    }
}
