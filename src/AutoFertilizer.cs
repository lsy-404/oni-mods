using System;
using HarmonyLib;
using Klei.AI;
using KSerialization;
using UnityEngine;

namespace RanchPlus
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public class AutoFertilizer : KMonoBehaviour, ISim1000ms
    {
        public const float FertilizerPerDose = 6f;
        public const float CraftTime = 5f;
        public const float CraftWatts = 120f;
        public const float TendTime = 10f;
        public const float StorageCapacityKg = 60f;
        public const int MaxDoses = 10;
        public const int Range = 10;
        public const float TendBaseWatts = 60f;
        public const int TendBaseDistance = 8;
        public const float TendWattsPerStep = 20f;
        public const float FarmTileWatts = 10f;
        public const float SolidTileWatts = 20f;
        private const string FarmTinkerEffect = "FarmTinker";

        private static readonly AccessTools.FieldRef<Tinkerable, bool> UserMenuAllowed =
            AccessTools.FieldRefAccess<Tinkerable, bool>("userMenuAllowed");
        private static readonly Action<Tinkerable> UpdateChore =
            AccessTools.MethodDelegate<Action<Tinkerable>>(AccessTools.Method(typeof(Tinkerable), "UpdateChore"));
        private static readonly Action<Tinkerable> UpdateVisual =
            AccessTools.MethodDelegate<Action<Tinkerable>>(AccessTools.Method(typeof(Tinkerable), "UpdateVisual"));

        [Serialize] private int doses;
        [Serialize] private float craftProgress;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private KSelectable selectable;
        [MyCmpReq] private Storage storage;

        private Tinkerable target;
        private float tendProgress;
        private float tendWatts;
        private StatusSlot doseSlot;
        private StatusSlot tendSlot;

        private static StatusItem doseStatus;
        private static StatusItem tendStatus;

        public void Sim1000ms(float dt)
        {
            if (!operational.IsOperational)
            {
                target = null;
                tendProgress = 0f;
                operational.SetActive(false);
                tendSlot.Set(selectable, null, this);
                doseSlot.Set(selectable, doseStatus, this);
                return;
            }

            float watts = 0f;
            if (Craft(dt))
                watts += CraftWatts;
            if (Tend(dt))
                watts += tendWatts;

            energyConsumer.BaseWattageRating = watts;
            operational.SetActive(watts > 0f);
            doseSlot.Set(selectable, doseStatus, this);
            tendSlot.Set(selectable, target != null ? tendStatus : null, this);
        }

        private bool Craft(float dt)
        {
            if (doses >= MaxDoses || storage.GetAmountAvailable(GameTags.Fertilizer) < FertilizerPerDose)
            {
                craftProgress = 0f;
                return false;
            }
            craftProgress += dt;
            if (craftProgress >= CraftTime)
            {
                craftProgress = 0f;
                storage.ConsumeIgnoringDisease(GameTags.Fertilizer, FertilizerPerDose);
                doses++;
            }
            return true;
        }

        private bool Tend(float dt)
        {
            if (target != null && !NeedsTending(target))
            {
                target = null;
                tendProgress = 0f;
            }
            if (target == null)
            {
                if (doses <= 0)
                    return false;
                target = FindTarget();
                if (target == null)
                    return false;
                tendProgress = 0f;
                tendWatts = TendCost(Grid.PosToCell(this), Grid.PosToCell(target));
            }

            tendProgress += dt;
            if (tendProgress >= TendTime)
            {
                Fertilize(target);
                doses--;
                target = null;
                tendProgress = 0f;
            }
            return true;
        }

        private Tinkerable FindTarget()
        {
            int origin = Grid.PosToCell(this);
            Grid.CellToXY(origin, out int ox, out int oy);
            int world = gameObject.GetMyWorldId();
            Tinkerable best = null;
            int bestDistance = int.MaxValue;
            foreach (Crop crop in Components.Crops.Items)
            {
                if (crop == null || crop.GetMyWorldId() != world)
                    continue;
                Grid.CellToXY(Grid.PosToCell(crop), out int x, out int y);
                int distance = Math.Max(Math.Abs(x - ox), Math.Abs(y - oy));
                if (distance > Range || distance >= bestDistance)
                    continue;
                if (!crop.TryGetComponent(out Tinkerable tinkerable) || !NeedsTending(tinkerable))
                    continue;
                best = tinkerable;
                bestDistance = distance;
            }
            return best;
        }

        private static bool NeedsTending(Tinkerable tinkerable)
        {
            if (tinkerable == null || tinkerable.addedEffect != FarmTinkerEffect || !UserMenuAllowed(tinkerable))
                return false;
            return tinkerable.TryGetComponent(out Effects effects) && !effects.HasEffect(FarmTinkerEffect);
        }

        // Same outcome as a crop tend by a duplicant with no Agriculture bonus.
        private static void Fertilize(Tinkerable tinkerable)
        {
            tinkerable.GetComponent<Effects>().Add(FarmTinkerEffect, true);
            UpdateVisual(tinkerable);
            UpdateChore(tinkerable);
        }

        public static float TendCost(int from, int to)
        {
            Grid.CellToXY(from, out int x0, out int y0);
            Grid.CellToXY(to, out int x1, out int y1);
            int dx = Math.Abs(x1 - x0), dy = Math.Abs(y1 - y0);
            int distance = Math.Max(dx, dy);
            float watts = TendBaseWatts;
            if (distance > TendBaseDistance)
                watts += TendWattsPerStep * Mathf.CeilToInt((distance - TendBaseDistance) / (float)TendBaseDistance);

            if (distance == 0)
                return watts;
            int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            int cx = x0, cy = y0;
            while (true)
            {
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; cx += sx; }
                if (e2 < dx) { err += dx; cy += sy; }
                if (cx == x1 && cy == y1)
                    break;
                int cell = Grid.XYToCell(cx, cy);
                if (!Grid.IsValidCell(cell) || !Grid.Solid[cell])
                    continue;
                GameObject building = Grid.Objects[cell, (int)ObjectLayer.Building];
                bool farmTile = building != null && building.TryGetComponent(out KPrefabID id) && id.HasTag(GameTags.FarmTiles);
                watts += farmTile ? FarmTileWatts : SolidTileWatts;
            }
            return watts;
        }

        public static void CreateStatusItems()
        {
            doseStatus = new StatusItem("RanchPlusDoses", ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            doseStatus.resolveStringCallback = (str, data) => string.Format(str, ((AutoFertilizer)data).doses, MaxDoses);
            tendStatus = new StatusItem("RanchPlusTending", ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.TENDING"), ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.TENDING_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            tendStatus.resolveStringCallback = (str, data) =>
            {
                var f = (AutoFertilizer)data;
                return f.target == null ? str : string.Format(str, f.target.GetProperName(), f.tendWatts);
            };
        }
    }
}
