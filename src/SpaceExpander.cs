using System;
using System.Collections.Generic;
using KSerialization;
using UnityEngine;

namespace RanchPlus
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public class SpaceExpander : KMonoBehaviour, ISim1000ms
    {
        public const float WattsPerCell = 1.25f;
        public const float OverloadWatts = 1000f;
        public const int Unlimited = 1_000_000;

        private static readonly List<SpaceExpander> All = new List<SpaceExpander>();

        [Serialize]
        private bool overload;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private KSelectable selectable;

        private int cell;
        private bool providing;
        private StatusSlot statusSlot;
        private int landBonus;
        private int waterBonus;
        private int roomBonus;

        private static StatusItem activeStatus;
        private static StatusItem overloadStatus;
        private static StatusItem standbyStatus;

        private static readonly Action<object, object> OnRefreshUserMenuDelegate = (c, _) => ((SpaceExpander)c).OnRefreshUserMenu();

        private static readonly Action<object, object> OnOperationalChangedDelegate = (c, _) => ((SpaceExpander)c).Refresh();

        public bool Overload => overload;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            cell = Grid.PosToCell(this);
            All.Add(this);
            Subscribe((int)GameHashes.RefreshUserMenu, OnRefreshUserMenuDelegate, this);
            Subscribe((int)GameHashes.OperationalChanged, OnOperationalChangedDelegate, this);
            Refresh();
        }

        protected override void OnCleanUp()
        {
            All.Remove(this);
            if (providing)
                DirtyCavity();
            base.OnCleanUp();
        }

        public void Sim1000ms(float dt) => Refresh();

        private void Refresh()
        {
            bool nowProviding = operational.IsOperational;
            if (nowProviding != providing)
            {
                providing = nowProviding;
                DirtyCavity();
            }

            CavityInfo cavity = Game.Instance.roomProber.GetCavityForCell(cell);
            bool primary = providing && cavity != null && Primary(cavity) == this;

            float watts = 0f;
            StatusItem status = null;
            if (primary)
            {
                if (overload)
                {
                    watts = OverloadWatts;
                    status = overloadStatus;
                }
                else
                {
                    landBonus = LandNeed(cavity);
                    waterBonus = MaxWaterNeed(cavity);
                    roomBonus = RoomNeed(cavity);
                    watts = WattsPerCell * Math.Max(landBonus, Math.Max(waterBonus, roomBonus));
                    status = activeStatus;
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

        private void DirtyCavity()
        {
            if (Game.Instance != null && Game.Instance.roomProber != null && Grid.IsValidCell(cell))
                Game.Instance.roomProber.SolidChangedEvent(cell, false);
        }

        private void ToggleOverload()
        {
            overload = !overload;
            Refresh();
        }

        private void OnRefreshUserMenu()
        {
            var button = overload
                ? new KIconButtonMenu.ButtonInfo("action_switch_toggle", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.OVERLOAD_OFF"), ToggleOverload, Action.NumActions, null, null, null, ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.OVERLOAD_OFF_TOOLTIP"))
                : new KIconButtonMenu.ButtonInfo("action_switch_toggle", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.OVERLOAD_ON"), ToggleOverload, Action.NumActions, null, null, null, ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.OVERLOAD_ON_TOOLTIP"));
            Game.Instance.userMenu.AddButton(gameObject, button);
        }

        // Overload expanders win so the cavity gets unlimited space from a single building.
        private static SpaceExpander Primary(CavityInfo cavity)
        {
            SpaceExpander first = null;
            foreach (var e in All)
            {
                if (!e.providing || Game.Instance.roomProber.GetCavityForCell(e.cell) != cavity)
                    continue;
                if (e.overload)
                    return e;
                if (first == null)
                    first = e;
            }
            return first;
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

        private static int RoomNeed(CavityInfo cavity) => Math.Max(0, cavity.NumCells - RoomRules.TargetMaxSize);

        public static int LandBonus(CavityInfo cavity)
        {
            if (cavity == null || All.Count == 0)
                return 0;
            var e = Primary(cavity);
            if (e == null)
                return 0;
            return e.overload ? Unlimited : LandNeed(cavity);
        }

        public static int WaterBonus(CavityInfo cavity, FishOvercrowingManager.Pond pond)
        {
            if (cavity == null || pond == null || All.Count == 0)
                return 0;
            var e = Primary(cavity);
            if (e == null)
                return 0;
            return e.overload ? Unlimited : PondNeed(pond);
        }

        public static int RoomBonus(CavityInfo cavity)
        {
            if (cavity == null || All.Count == 0)
                return 0;
            var e = Primary(cavity);
            if (e == null)
                return 0;
            return e.overload ? Unlimited : RoomNeed(cavity);
        }

        public static void CreateStatusItems()
        {
            activeStatus = new StatusItem("RanchPlusExpanderActive", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            activeStatus.resolveStringCallback = (str, data) =>
            {
                var e = (SpaceExpander)data;
                return string.Format(str, e.landBonus, e.waterBonus, e.roomBonus);
            };
            overloadStatus = new StatusItem("RanchPlusExpanderOverload", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.OVERLOAD_STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.OVERLOAD_ON_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            standbyStatus = new StatusItem("RanchPlusExpanderStandby", ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STANDBY"), ModStrings.Get("STRINGS.RANCHPLUS.EXPANDER.STANDBY"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
        }
    }
}
