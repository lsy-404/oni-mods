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
    public class AutoRanchMachine : KMonoBehaviour, ISim200ms, ISingleSliderControl, ICheckboxControl
    {
        private const string RanchedEffect = "Ranched";
        private const float MilkHeadroomKg = 100f;
        private static readonly HashedString[] WorkingAnims = { "working_loop", "on" };
        private static readonly HashedString[] IdleAnims = { "on", "idle" };
        private static readonly HashedString[] OffAnims = { "off", "on" };
        private static readonly KAnimHashedString MilkFx = new KAnimHashedString("gushfx");

        public RanchJob job;
        public bool aquatic;

        [Serialize] private int gear = 4;
        [Serialize] private bool spaceMode;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private KSelectable selectable;
        [MyCmpReq] private RoomTracker roomTracker;
        [MyCmpReq] private KBatchedAnimController anim;
        [MyCmpGet] private Storage storage;
        [MyCmpGet] private WorkFx fx;
        [MyCmpGet] private UnderwaterShearingStaion shearSymbol;

        private RanchStation.Instance station;
        private readonly Dictionary<KPrefabID, float> working = new Dictionary<KPrefabID, float>(IdentityComparer<KPrefabID>.Instance);
        private readonly List<KPrefabID> scratch = new List<KPrefabID>();
        private RanchedStates.Instance arrived;
        private float arrivalProgress;
        private int waiting;
        private bool wasRunning;
        private StatusSlot statusSlot;
        private HashedString currentAnim;
        private Tag shownShear = Tag.Invalid;

        private static StatusItem arrivalStatus;
        private static StatusItem spaceStatus;
        private static StatusItem noStableStatus;

        private static RanchPlusOptions Opt => RanchPlusOptions.Instance;

        public float WorkTime => job == RanchJob.Milk ? Opt.MilkTime : job == RanchJob.Shear ? Opt.ShearTime : Opt.GroomTime;

        private float WattsPerCritter => job == RanchJob.Milk ? Opt.MilkWattsPerCritter : job == RanchJob.Shear ? Opt.ShearWattsPerCritter : Opt.GroomWattsPerCritter;

        private int MaxGear => Mathf.Max(1, Opt.MaxConcurrent);

        protected override void OnSpawn()
        {
            base.OnSpawn();
            gear = Mathf.Clamp(gear, 1, MaxGear);
            station = gameObject.GetSMI<RanchStation.Instance>();
            energyConsumer.BaseWattageRating = Opt.RanchIdleWatts;
            PlayAnim(OffAnims);
        }

        public void Sim200ms(float dt)
        {
            bool inStable = roomTracker.IsInCorrectRoom();
            bool running = operational.IsOperational && inStable;
            if (!running)
            {
                if (wasRunning)
                    ReleaseStation();
                wasRunning = false;
                working.Clear();
                waiting = 0;
                energyConsumer.BaseWattageRating = Opt.RanchIdleWatts;
                operational.SetActive(false);
                statusSlot.Set(selectable, inStable ? null : noStableStatus, this);
                PlayAnim(OffAnims);
                anim.PlaySpeedMultiplier = 1f;
                Visuals.Apply(anim, MachineState.Off);
                fx?.Set(WorkFxState.Off);
                LogicOut.Send(this, false);
                HideShearSymbol();
                return;
            }
            wasRunning = true;

            int busy;
            if (spaceMode)
            {
                TickSpace(dt);
                busy = working.Count;
            }
            else
            {
                TickArrival(dt);
                busy = arrived != null ? 1 : 0;
            }

            float watts = Opt.RanchIdleWatts + WattsPerCritter * busy;
            if (spaceMode)
                watts *= Opt.TurboPowerMultiplier;
            energyConsumer.BaseWattageRating = watts;
            operational.SetActive(true);
            statusSlot.Set(selectable, spaceMode ? spaceStatus : arrivalStatus, this);
            UpdateVisuals(busy);
            LogicOut.Send(this, busy > 0);
        }

        // Critters only qualify by job; room and reachability are checked by the station or by TickSpace.
        public bool JobEligible(GameObject critter)
        {
            if (critter == null || critter.HasTag(GameTags.Dead) || critter.HasTag(GameTags.Stored))
                return false;
            if (critter.HasTag(GameTags.Creatures.Swimmer) != aquatic)
                return false;
            switch (job)
            {
                case RanchJob.Groom:
                    return critter.TryGetComponent(out Effects effects) && !effects.HasEffect(RanchedEffect);
                case RanchJob.Shear:
                    return critter.GetSMI<IShearable>()?.IsFullyGrown() ?? false;
                case RanchJob.Milk:
                    return (critter.GetSMI<IMilkable>()?.IsReadyToBeMilked() ?? false) && HasMilkRoom(1);
            }
            return false;
        }

        public bool CanArrive(GameObject critter) => !spaceMode && JobEligible(critter);

        private bool HasMilkRoom(int count) =>
            job != RanchJob.Milk || storage == null || storage.RemainingCapacity() >= MilkHeadroomKg * count;

        private void TickArrival(float dt)
        {
            if (station == null)
                station = gameObject.GetSMI<RanchStation.Instance>();
            if (station == null || !station.IsRunning())
                return;

            foreach (var queued in new List<RanchableMonitor.Instance>(station.DEBUG_GetTargetRanchables()))
            {
                if (queued.IsNullOrStopped() || queued.States.IsNullOrStopped() || !JobEligible(queued.gameObject))
                    station.Abandon(queued);
            }

            RanchedStates.Instance active = station.ActiveRanchable;
            if (active.IsNullOrStopped())
            {
                arrived = null;
                arrivalProgress = 0f;
                if (!station.IsRancherReady && station.DEBUG_GetTargetRanchables().Count > 0)
                    station.MessageRancherReady();
                return;
            }

            if (active != arrived)
            {
                arrived = active;
                arrivalProgress = 0f;
                active.AnimController.Play(station.def.RanchedPreAnim);
                active.AnimController.Queue(station.def.RanchedLoopAnim, KAnim.PlayMode.Loop);
            }

            arrivalProgress += dt;
            if (arrivalProgress >= WorkTime)
            {
                KBatchedAnimController critterAnim = active.AnimController;
                station.RanchCreature();
                critterAnim.Play(station.def.RanchedPstAnim);
                arrived = null;
                arrivalProgress = 0f;
            }
        }

        private void ReleaseStation()
        {
            if (arrived != null && !arrived.IsNullOrStopped() && station != null)
                arrived.AnimController.Play(station.def.RanchedAbortAnim);
            arrived = null;
            arrivalProgress = 0f;
            if (station != null && station.IsRunning())
                station.TriggerRanchStationNoLongerAvailable();
        }

        private void TickSpace(float dt)
        {
            CavityInfo cavity = Game.Instance.roomProber.GetCavityForCell(Grid.PosToCell(this));

            scratch.Clear();
            foreach (var critter in working.Keys)
                if (!SpaceEligible(critter, cavity))
                    scratch.Add(critter);
            foreach (var critter in scratch)
                working.Remove(critter);

            waiting = 0;
            if (cavity != null)
            {
                foreach (var critter in cavity.creatures)
                {
                    if (working.ContainsKey(critter) || !SpaceEligible(critter, cavity))
                        continue;
                    if (working.Count < gear && HasMilkRoom(working.Count + 1))
                        working.Add(critter, 0f);
                    else
                        waiting++;
                }
            }

            scratch.Clear();
            scratch.AddRange(working.Keys);
            foreach (var critter in scratch)
            {
                float progress = working[critter] + dt;
                if (progress >= WorkTime)
                {
                    Complete(critter.gameObject);
                    PlayRemoteFx(critter.gameObject);
                    working.Remove(critter);
                }
                else
                {
                    working[critter] = progress;
                }
            }
        }

        private bool SpaceEligible(KPrefabID critter, CavityInfo cavity) =>
            critter != null && critter.GetSMI<RanchableMonitor.Instance>() != null && JobEligible(critter.gameObject)
            && Game.Instance.roomProber.GetCavityForCell(Grid.PosToCell(critter)) == cavity;

        // Outcomes match the original stations operated by an unskilled rancher.
        public void Complete(GameObject critter)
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
                    if (shearable == null)
                        break;
                    var drop = shearable.GetItemDroppedOnShear();
                    DropItem(critter, drop.first, drop.second);
                    shearable.Shear();
                    PopFx(critter, Assets.GetPrefab(drop.first).GetProperName(), drop.second);
                    break;
                case RanchJob.Milk:
                    IMilkable milkable = critter.GetSMI<IMilkable>();
                    if (milkable == null)
                        break;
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
            if (storage != null && storage.RemainingCapacity() >= mass)
                storage.Store(go, true);
        }

        private static void PopFx(GameObject critter, string name, float mass)
        {
            if (mass > 0f)
                PopFXManager.Instance.SpawnFX(PopFXManager.Instance.sprite_Resource, name + " " + GameUtil.GetFormattedMass(mass), critter.transform);
        }

        // Small sparkle on the critter so remote work is visible.
        private static void PlayRemoteFx(GameObject critter)
        {
            Vector3 pos = critter.transform.GetPosition() + new Vector3(0f, 0.5f, -0.1f);
            KBatchedAnimController fx = FXHelpers.CreateEffect("recentlyhealed_fx_kanim", pos, critter.transform, false, Grid.SceneLayer.FXFront);
            fx.destroyOnAnimComplete = true;
            fx.Play("upgrade");
        }

        private void UpdateVisuals(int busy)
        {
            PlayAnim(busy > 0 ? WorkingAnims : IdleAnims);
            // Space mode runs visibly faster and blue; full slots show the limit colour.
            anim.PlaySpeedMultiplier = spaceMode && busy > 0 ? 2f : 1f;
            MachineState state = busy == 0 ? MachineState.Idle
                : spaceMode ? (busy >= gear || (job == RanchJob.Milk && !HasMilkRoom(1)) ? MachineState.AtLimit : MachineState.SpaceMode)
                : MachineState.Working;
            Visuals.Apply(anim, state);
            fx?.Set(busy > 0 ? WorkFxState.Working : WorkFxState.Idle);
            GameObject first = null;
            if (spaceMode)
            {
                foreach (var critter in working.Keys)
                {
                    first = critter.gameObject;
                    break;
                }
            }
            else if (arrived != null)
            {
                first = arrived.gameObject;
            }

            if (first == null)
            {
                HideShearSymbol();
                return;
            }
            if (job == RanchJob.Shear && shearSymbol != null)
            {
                var shearable = first.GetSMI<IShearable>();
                Tag item = shearable != null ? shearable.GetItemDroppedOnShear().first : Tag.Invalid;
                if (item.IsValid && item != shownShear)
                {
                    shownShear = item;
                    shearSymbol.UpdateShearableSymbol(item);
                }
            }
            else if (job == RanchJob.Milk)
            {
                var milkable = first.GetSMI<IMilkable>();
                if (milkable != null)
                {
                    Color color = ElementLoader.FindElementByHash(milkable.GetMilkElement()).substance.colour;
                    color.a = 1f;
                    anim.SetSymbolTint(MilkFx, color);
                }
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

        public string CheckboxTitleKey => "STRINGS.RANCHPLUS.SPACEMODE.TITLE";

        public string CheckboxLabel => ModStrings.Get("STRINGS.RANCHPLUS.SPACEMODE.LABEL");

        public string CheckboxTooltip => ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.SPACEMODE_TOOLTIP");

        public bool GetCheckboxValue() => spaceMode;

        public void SetCheckboxValue(bool active)
        {
            if (spaceMode == active)
                return;
            spaceMode = active;
            working.Clear();
            ReleaseStation();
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
            string.Format(ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.SLIDER_TOOLTIP"), gear);

        public static void CreateStatusItems()
        {
            string tooltip = ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.STATUS_TOOLTIP");
            arrivalStatus = new StatusItem("RanchPlusRancherArrival", ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.STATUS_ARRIVAL"), tooltip, "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            arrivalStatus.resolveStringCallback = (str, data) => string.Format(str, ((AutoRanchMachine)data).arrived != null ? 1 : 0);
            spaceStatus = new StatusItem("RanchPlusRancherSpace", ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.STATUS_SPACE"), tooltip, "", StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID);
            spaceStatus.resolveStringCallback = (str, data) =>
            {
                var m = (AutoRanchMachine)data;
                return string.Format(str, m.working.Count, m.gear, m.waiting);
            };
            spaceStatus.resolveTooltipCallback = (str, data) =>
            {
                var m = (AutoRanchMachine)data;
                var sb = new System.Text.StringBuilder(str);
                foreach (var pair in m.working)
                {
                    if (pair.Key == null)
                        continue;
                    sb.Append("\n    • ").Append(pair.Key.GetProperName()).Append("  ").Append(GameUtil.GetFormattedPercent(100f * pair.Value / m.WorkTime));
                }
                return sb.ToString();
            };
            noStableStatus = new StatusItem("RanchPlusNoStable", ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.NO_STABLE"), ModStrings.Get("STRINGS.RANCHPLUS.RANCHER.NO_STABLE"), "", StatusItem.IconType.Exclamation, NotificationType.BadMinor, false, OverlayModes.None.ID);
        }
    }
}
