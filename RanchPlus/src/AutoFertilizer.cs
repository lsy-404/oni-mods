using System;
using HarmonyLib;
using Klei.AI;
using KSerialization;
using UnityEngine;

namespace RanchPlus
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public class AutoFertilizer : KMonoBehaviour, ISim1000ms, IRenderEveryTick, ICheckboxControl
    {
        private static RanchPlusOptions Opt => RanchPlusOptions.Instance;

        private const string FarmTinkerEffect = "FarmTinker";

        private static readonly AccessTools.FieldRef<Tinkerable, bool> UserMenuAllowed =
            AccessTools.FieldRefAccess<Tinkerable, bool>("userMenuAllowed");
        private static readonly Action<Tinkerable> UpdateChore =
            AccessTools.MethodDelegate<Action<Tinkerable>>(AccessTools.Method(typeof(Tinkerable), "UpdateChore"));
        private static readonly Action<Tinkerable> UpdateVisual =
            AccessTools.MethodDelegate<Action<Tinkerable>>(AccessTools.Method(typeof(Tinkerable), "UpdateVisual"));

        [Serialize] private float craftProgress;
        [Serialize] private bool allowOperator = true;
        [Serialize] private int operatorBonus;
        [Serialize] private float bonusRemaining;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private KSelectable selectable;
        [MyCmpReq] private Storage storage;
        [MyCmpReq] private FertilizerWorkable workable;
        private Chore operatorChore;

        private Tinkerable target;
        private float tendProgress;
        private float tendWatts;
        private StatusSlot doseSlot;
        private ArmVisual arm;
        [MyCmpReq] private KBatchedAnimController anim;
        [MyCmpGet] private WorkFx fx;
        private HashedString currentAnim;
        private StatusSlot tendSlot;

        private static StatusItem doseStatus;
        private static StatusItem tendStatus;
        private static StatusItem bonusStatus;
        private StatusSlot bonusSlot;

        // Same scaling as the vanilla crop tend.
        private const float EffectMultiplierPerPoint = 0.1f;

        private static Tag Tools => FarmStationToolsConfig.tag;

        // Micronutrient Fertilizer is a unit-mass item; one unit tends one crop.
        private static int Units(GameObject item) =>
            item.TryGetComponent(out PrimaryElement element) ? Mathf.FloorToInt(element.Units + 0.001f) : 0;

        private int Doses
        {
            get
            {
                int count = 0;
                foreach (GameObject item in storage.items)
                    if (item != null && item.HasTag(Tools))
                        count += Units(item);
                return count;
            }
        }

        private bool BonusActive => bonusRemaining > 0f;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            arm = new ArmVisual(this);
        }

        protected override void OnCleanUp()
        {
            CancelOperatorChore();
            arm?.Destroy();
            base.OnCleanUp();
        }

        public void RenderEveryTick(float dt)
        {
            bool working = operational.IsOperational && target != null;
            arm?.Update(dt, target != null ? target.transform.GetPosition() : (UnityEngine.Vector3?)null, working);
        }

        public void Sim1000ms(float dt)
        {
            EjectForeignItems();
            bool lowFertilizer = storage.GetAmountAvailable(GameTags.Fertilizer) < Opt.FertilizerStorageKg * 0.2f;
            LogicOut.Send(this, lowFertilizer);
            bonusRemaining = Mathf.Max(0f, bonusRemaining - dt);
            bonusSlot.Set(selectable, BonusActive ? bonusStatus : null, this);
            UpdateOperatorChore();
            if (!operational.IsOperational)
            {
                target = null;
                tendProgress = 0f;
                operational.SetActive(false);
                tendSlot.Set(selectable, null, this);
                doseSlot.Set(selectable, doseStatus, this);
                Visuals.Apply(anim, MachineState.Off);
                fx?.Set(WorkFxState.Off);
                arm?.SetTint(Visuals.For(MachineState.Off));
                Visuals.Play(anim, ref currentAnim, "off", "on");
                return;
            }

            float watts = Opt.RanchIdleWatts;
            bool crafting = Craft(dt);
            if (crafting)
                watts += Opt.CraftWatts;
            bool tending = Tend(dt);
            if (tending)
                watts += tendWatts;

            energyConsumer.BaseWattageRating = watts;
            operational.SetActive(true);
            doseSlot.Set(selectable, doseStatus, this);
            tendSlot.Set(selectable, target != null ? tendStatus : null, this);

            MachineState state = tending ? MachineState.Working : Doses >= Opt.MaxDoses ? MachineState.AtLimit : MachineState.Idle;
            Visuals.Apply(anim, state);
            fx?.Set(crafting || tending ? WorkFxState.Working : WorkFxState.Idle);
            arm?.SetTint(Visuals.For(state));
            Visuals.Play(anim, ref currentAnim, crafting || tending ? new HashedString[] { "working_loop", "on" } : new HashedString[] { "on" });
        }

        // The rail can deliver anything; keep only fertilizer and Micronutrient Fertilizer.
        private void EjectForeignItems()
        {
            for (int i = storage.items.Count - 1; i >= 0; i--)
            {
                var item = storage.items[i];
                if (item != null && !item.HasTag(GameTags.Fertilizer) && !item.HasTag(Tools))
                    storage.Drop(item, true);
            }
        }

        private bool Craft(float dt)
        {
            if (Doses >= Opt.MaxDoses || storage.GetAmountAvailable(GameTags.Fertilizer) < Opt.FertilizerPerDose)
            {
                craftProgress = 0f;
                return false;
            }
            craftProgress += dt;
            if (craftProgress >= Opt.CraftTime)
            {
                craftProgress = 0f;
                storage.ConsumeIgnoringDisease(GameTags.Fertilizer, Opt.FertilizerPerDose);
                GameObject tools = GameUtil.KInstantiate(Assets.GetPrefab(Tools), transform.GetPosition(), Grid.SceneLayer.Ore);
                tools.SetActive(true);
                storage.Store(tools, true);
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
                if (Doses <= 0)
                    return false;
                target = FindTarget();
                if (target == null)
                    return false;
                tendProgress = 0f;
                tendWatts = TendCost(Grid.PosToCell(this), Grid.PosToCell(target));
            }

            tendProgress += dt;
            if (tendProgress >= Opt.TendTime)
            {
                TakeDose();
                Fertilize(target, BonusActive ? 1f + operatorBonus * EffectMultiplierPerPoint : 1f);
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
                if (distance > Opt.Range || distance >= bestDistance)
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

        private void TakeDose()
        {
            foreach (GameObject item in storage.items)
            {
                if (item == null || !item.HasTag(Tools) || Units(item) <= 0)
                    continue;
                if (Units(item) <= 1)
                {
                    storage.Remove(item);
                    Util.KDestroyGameObject(item);
                }
                else
                {
                    item.GetComponent<PrimaryElement>().Mass -= FarmStationToolsConfig.MASS;
                    storage.Trigger((int)GameHashes.OnStorageChange, item);
                }
                return;
            }
        }

        private static void Fertilize(Tinkerable tinkerable, float durationMultiplier)
        {
            EffectInstance effect = tinkerable.GetComponent<Effects>().Add(FarmTinkerEffect, true);
            if (effect != null)
                effect.timeRemaining *= durationMultiplier;
            UpdateVisual(tinkerable);
            UpdateChore(tinkerable);
        }

        private bool WantsOperator =>
            allowOperator && operational.IsOperational && !BonusActive;

        private void UpdateOperatorChore()
        {
            bool want = WantsOperator;
            if (want && operatorChore == null)
                operatorChore = new WorkChore<FertilizerWorkable>(Db.Get().ChoreTypes.FarmingFabricate, workable, on_end: OnOperatorChoreEnd, only_when_operational: true);
            else if (!want && operatorChore != null && operatorChore.driver == null)
                CancelOperatorChore();
        }

        private void OnOperatorChoreEnd(Chore chore)
        {
            if (operatorChore == chore)
                operatorChore = null;
        }

        private void CancelOperatorChore()
        {
            Chore chore = operatorChore;
            operatorChore = null;
            chore?.Cancel("Auto Fertilizer operator not needed");
        }

        public void ApplyOperatorBonus(int bonus, float duration)
        {
            operatorBonus = bonus;
            bonusRemaining = duration;
            bonusSlot.Set(selectable, BonusActive ? bonusStatus : null, this);
        }

        public string CheckboxTitleKey => "STRINGS.RANCHPLUS.FERTILIZER.OPERATOR_TITLE";

        public string CheckboxLabel => ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.OPERATOR_LABEL");

        public string CheckboxTooltip => ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.OPERATOR_TOOLTIP");

        public bool GetCheckboxValue() => allowOperator;

        public void SetCheckboxValue(bool value)
        {
            allowOperator = value;
            UpdateOperatorChore();
        }

        public static float TendCost(int from, int to)
        {
            Grid.CellToXY(from, out int x0, out int y0);
            Grid.CellToXY(to, out int x1, out int y1);
            int dx = Math.Abs(x1 - x0), dy = Math.Abs(y1 - y0);
            int distance = Math.Max(dx, dy);
            float watts = Opt.TendBaseWatts;
            if (distance > Opt.TendBaseDistance)
                watts += Opt.TendWattsPerStep * Mathf.CeilToInt((distance - Opt.TendBaseDistance) / (float)Opt.TendBaseDistance);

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
                watts += farmTile ? Opt.FarmTileWatts : Opt.SolidTileWatts;
            }
            return watts;
        }

        public static void CreateStatusItems()
        {
            doseStatus = new StatusItem("RanchPlusDoses", ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.STATUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            doseStatus.resolveStringCallback = (str, data) => string.Format(str, ((AutoFertilizer)data).Doses, Opt.MaxDoses);
            bonusStatus = new StatusItem("RanchPlusOperatorBonus", ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.BONUS_STATUS"), ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.BONUS_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Good, false, OverlayModes.None.ID);
            bonusStatus.resolveStringCallback = (str, data) =>
            {
                var f = (AutoFertilizer)data;
                return string.Format(str, f.operatorBonus, GameUtil.GetFormattedCycles(f.bonusRemaining));
            };
            bonusStatus.resolveTooltipCallback = (str, data) =>
            {
                var f = (AutoFertilizer)data;
                return string.Format(str, f.operatorBonus, GameUtil.GetFormattedPercent(f.operatorBonus * EffectMultiplierPerPoint * 100f));
            };
            tendStatus = new StatusItem("RanchPlusTending", ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.TENDING"), ModStrings.Get("STRINGS.RANCHPLUS.FERTILIZER.TENDING_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            tendStatus.resolveStringCallback = (str, data) =>
            {
                var f = (AutoFertilizer)data;
                return f.target == null ? str : string.Format(str, f.target.GetProperName(), f.tendWatts);
            };
        }
    }
}
