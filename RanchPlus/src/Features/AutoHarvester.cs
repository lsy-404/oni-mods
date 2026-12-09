using System;
using System.Collections.Generic;
using KSerialization;
using UnityEngine;

namespace RanchPlus
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public class AutoHarvester : KMonoBehaviour, ISim200ms, IRenderEveryTick
    {
        private static RanchPlusOptions Opt => RanchPlusOptions.Instance;

        // Same figures as the vanilla Refrigerator.
        private const float FridgeTemperature = 274.15f;
        private const float FridgeHeatCapacity = 400f;
        private const float FridgeConductivity = 1000f;
        private const float StartCoolingBuffer = 2f;
        private const float StopCoolingBuffer = 0.1f;
        private const float CoolingHeatKW = 0.375f;
        private const float RefreshInterval = 4f;
        private const float AimSeconds = 1f;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private KSelectable selectable;
        [MyCmpReq] private Storage storage;
        [MyCmpReq] private KBatchedAnimController anim;
        [MyCmpGet] private WorkFx fx;

        private ArmVisual arm;
        private SimulatedTemperatureAdjuster adjuster;
        private HandleVector<int>.Handle structureTemperature;
        private HashedString currentAnim;
        private MachineState state = MachineState.Off;
        private MachineState appliedState = (MachineState)(-1);
        private Harvestable target;
        private Vector3 targetPoint;
        private float progress;
        private float harvestWatts;
        private float refreshTimer;
        private bool cooling;
        private StatusSlot statusSlot;

        private static StatusItem workingStatus;
        private static StatusItem fullStatus;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            arm = new ArmVisual(this);
            structureTemperature = GameComps.StructureTemperatures.GetHandle(gameObject);
            adjuster = new SimulatedTemperatureAdjuster(FridgeTemperature, FridgeHeatCapacity, FridgeConductivity, storage) { CoolingOnly = true };
            energyConsumer.BaseWattageRating = Opt.RanchIdleWatts;
            Visuals.Play(anim, ref currentAnim, "off");
        }

        protected override void OnCleanUp()
        {
            arm?.Destroy();
            adjuster?.CleanUp();
            base.OnCleanUp();
        }

        public void Sim200ms(float dt)
        {
            bool full = storage.IsFull();
            LogicOut.Send(this, full);

            if (!operational.IsOperational)
            {
                ResetTarget();
                cooling = false;
                energyConsumer.BaseWattageRating = Opt.RanchIdleWatts;
                operational.SetActive(false);
                statusSlot.Set(selectable, null, this);
                SetState(MachineState.Off, "off");
                return;
            }

            float watts = Opt.RanchIdleWatts + Refrigerate(dt);
            if (Harvest(dt))
                watts += harvestWatts;

            energyConsumer.BaseWattageRating = watts;
            operational.SetActive(true);
            statusSlot.Set(selectable, full ? fullStatus : target != null ? workingStatus : null, this);

            if (full)
                SetState(MachineState.AtLimit, "on");
            else if (target != null)
                SetState(MachineState.Working, "working", "on");
            else
                SetState(MachineState.Idle, "on");
        }

        public void RenderEveryTick(float dt)
        {
            bool hasTarget = target != null;
            arm.Update(dt, hasTarget ? targetPoint : (Vector3?)null, hasTarget && progress >= AimSeconds);
            if (state == appliedState)
                return;
            appliedState = state;
            Visuals.Apply(anim, state);
            arm.SetTint(Visuals.For(state));
        }

        private void SetState(MachineState next, params HashedString[] anims)
        {
            state = next;
            fx?.Set(next == MachineState.Off ? WorkFxState.Off : next == MachineState.Working ? WorkFxState.Working : WorkFxState.Idle);
            Visuals.Play(anim, ref currentAnim, anims);
        }

        private float Refrigerate(float dt)
        {
            if (storage.items.Count == 0)
            {
                cooling = false;
                return Opt.HarvesterSteadyWatts;
            }
            refreshTimer += dt;
            if (refreshTimer >= RefreshInterval)
            {
                refreshTimer = 0f;
                adjuster.RefreshItems();
            }
            cooling = cooling ? !AllFoodCool() : AnyWarmFood();
            if (!cooling)
                return Opt.HarvesterSteadyWatts;
            GameComps.StructureTemperatures.ProduceEnergy(structureTemperature, CoolingHeatKW * dt, STRINGS.BUILDING.STATUSITEMS.OPERATINGENERGY.FOOD_TRANSFER, dt);
            return Opt.HarvesterCoolingWatts;
        }

        private bool AnyWarmFood()
        {
            foreach (GameObject item in storage.items)
                if (item != null && item.TryGetComponent(out PrimaryElement element) && element.Temperature >= FridgeTemperature + StartCoolingBuffer)
                    return true;
            return false;
        }

        private bool AllFoodCool()
        {
            foreach (GameObject item in storage.items)
                if (item != null && item.TryGetComponent(out PrimaryElement element) && element.Temperature >= FridgeTemperature + StopCoolingBuffer)
                    return false;
            return true;
        }

        private bool Harvest(float dt)
        {
            if (target != null && !IsReady(target))
                ResetTarget();
            if (target == null)
            {
                target = FindTarget();
                if (target == null)
                    return false;
                progress = 0f;
                targetPoint = target.transform.GetPosition() + new Vector3(0f, 0.5f, 0f);
                harvestWatts = HarvestCost(Grid.PosToCell(this), Grid.PosToCell(target));
            }

            progress += dt;
            if (progress >= Opt.HarvesterTime)
            {
                Collect(target);
                ResetTarget();
            }
            return true;
        }

        private void ResetTarget()
        {
            target = null;
            progress = 0f;
        }

        private Harvestable FindTarget()
        {
            int origin = Grid.PosToCell(this);
            Grid.CellToXY(origin, out int ox, out int oy);
            int world = gameObject.GetMyWorldId();
            Harvestable best = null;
            int bestDistance = int.MaxValue;
            foreach (Harvestable plant in Components.Harvestables.Items)
            {
                if (plant == null || plant.GetMyWorldId() != world)
                    continue;
                Grid.CellToXY(Grid.PosToCell(plant), out int x, out int y);
                int distance = Math.Max(Math.Abs(x - ox), Math.Abs(y - oy));
                if (distance > Opt.HarvesterRange || distance >= bestDistance || !IsReady(plant))
                    continue;
                best = plant;
                bestDistance = distance;
            }
            return best;
        }

        // Plants with a harvest toggle are only taken while the player has it switched on.
        private static bool IsReady(Harvestable plant)
        {
            if (plant == null || !plant.CanBeHarvested || plant.worker != null || !plant.TryGetComponent(out Crop _))
                return false;
            return plant.harvestDesignatable == null || plant.harvestDesignatable.HarvestWhenReady;
        }

        // Harvests the plant and routes the fruit its crop spawns into storage, or onto the floor when full.
        private void Collect(Harvestable plant)
        {
            var fruit = new List<GameObject>();
            Crop crop = plant.GetComponent<Crop>();
            int handle = crop.Subscribe((int)GameHashes.CropSpawned, data =>
            {
                if (data is GameObject spawned)
                    fruit.Add(spawned);
            });
            try
            {
                // Passing a true flag cancels the duplicant chore without clearing the player's harvest toggle.
                plant.ForceCancelHarvest(BoxedBools.True);
                plant.Harvest();
            }
            finally
            {
                crop.Unsubscribe(ref handle);
            }

            foreach (GameObject item in fruit)
            {
                if (item == null)
                    continue;
                if (storage.IsFull())
                    item.transform.SetPosition(Grid.CellToPosCCC(Grid.PosToCell(this), Grid.SceneLayer.Ore));
                else
                    storage.Store(item, true);
            }
        }

        public static float HarvestCost(int from, int to)
        {
            Grid.CellToXY(from, out int x0, out int y0);
            Grid.CellToXY(to, out int x1, out int y1);
            int dx = Math.Abs(x1 - x0), dy = Math.Abs(y1 - y0);
            int distance = Math.Max(dx, dy);
            float watts = Opt.HarvesterBaseWatts;
            if (distance > Opt.HarvesterBaseDistance)
                watts += Opt.HarvesterWattsPerStep * Mathf.CeilToInt((distance - Opt.HarvesterBaseDistance) / (float)Opt.HarvesterBaseDistance);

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
                watts += farmTile ? Opt.HarvesterFarmTileWatts : Opt.HarvesterSolidTileWatts;
            }
            return watts;
        }

        public static void CreateStatusItems()
        {
            workingStatus = new StatusItem("RanchPlusHarvesting", ModStrings.Get("STRINGS.RANCHPLUS.HARVESTER.WORKING"), ModStrings.Get("STRINGS.RANCHPLUS.HARVESTER.WORKING_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            workingStatus.resolveStringCallback = (str, data) =>
            {
                var h = (AutoHarvester)data;
                return h.target == null ? str : string.Format(str, h.target.GetProperName(), h.harvestWatts);
            };
            fullStatus = new StatusItem("RanchPlusHarvesterFull", ModStrings.Get("STRINGS.RANCHPLUS.HARVESTER.FULL"), ModStrings.Get("STRINGS.RANCHPLUS.HARVESTER.FULL_TOOLTIP"), "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
        }
    }
}
