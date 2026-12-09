using System.Collections.Generic;
using KSerialization;

namespace RanchPlus
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public class AdvancedFeeder : KMonoBehaviour, ISim200ms
    {
        private static RanchPlusOptions Opt => RanchPlusOptions.Instance;

        // Same internal temperature model as the vanilla Refrigerator.
        private const float FridgeTemperature = 274.15f;
        private const float FridgeHeatCapacity = 400f;
        private const float FridgeConductivity = 1000f;
        private const float StartCoolingBuffer = 2f;
        private const float StopCoolingBuffer = 0.1f;
        private const float CoolingHeatKW = 0.375f;
        private const float RefreshInterval = 4f;
        private const float FedFxSeconds = 5f;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private Storage storage;
        [MyCmpReq] private TreeFilterable filter;
        [MyCmpReq] private KBatchedAnimController anim;
        [MyCmpGet] private WorkFx fx;

        private readonly List<SimulatedTemperatureAdjuster> adjusters = new List<SimulatedTemperatureAdjuster>();
        private readonly List<Storage> allStorages = new List<Storage>();
        private readonly List<UnityEngine.GameObject> rejected = new List<UnityEngine.GameObject>();
        private HandleVector<int>.Handle structureTemperature;
        private float sinceRefresh;
        private bool cooling;
        private bool lowSent;
        private bool lowKnown;
        private float fedFor;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            structureTemperature = GameComps.StructureTemperatures.GetHandle(gameObject);
            GetComponents(allStorages);
            foreach (Storage s in allStorages)
                adjusters.Add(new SimulatedTemperatureAdjuster(FridgeTemperature, FridgeHeatCapacity, FridgeConductivity, s) { CoolingOnly = true });
            energyConsumer.BaseWattageRating = Opt.RanchIdleWatts;
            Subscribe((int)GameHashes.AteFromStorage, OnFed);
        }

        private void OnFed(object data) => fedFor = FedFxSeconds;

        protected override void OnCleanUp()
        {
            foreach (var adjuster in adjusters)
                adjuster.CleanUp();
            adjusters.Clear();
            base.OnCleanUp();
        }

        public void Sim200ms(float dt)
        {
            bool on = operational.IsOperational;
            float watts = Opt.RanchIdleWatts + (on ? Refrigerate(dt) : 0f);
            if (energyConsumer.BaseWattageRating != watts)
                energyConsumer.BaseWattageRating = watts;
            operational.SetActive(on);

            sinceRefresh += dt;
            if (sinceRefresh >= RefreshInterval)
            {
                sinceRefresh = 0f;
                foreach (var adjuster in adjusters)
                    adjuster.RefreshItems();
            }

            EjectRejected();
            UpdateLogic();

            MachineState state = !on ? MachineState.Off : storage.IsFull() ? MachineState.AtLimit : MachineState.Working;
            Visuals.Apply(anim, state);
            fedFor = UnityEngine.Mathf.Max(0f, fedFor - dt);
            fx?.Set(!on ? WorkFxState.Off : fedFor > 0f ? WorkFxState.Working : WorkFxState.Idle);
        }

        // Like the Refrigerator: full power while any food is warm, energy saver once all of it is cold.
        private float Refrigerate(float dt)
        {
            cooling = cooling ? AnyFoodAbove(StopCoolingBuffer) : AnyFoodAbove(StartCoolingBuffer);
            if (!cooling)
                return Opt.FeederSteadyWatts;
            GameComps.StructureTemperatures.ProduceEnergy(structureTemperature, CoolingHeatKW * dt, STRINGS.BUILDING.STATUSITEMS.OPERATINGENERGY.FOOD_TRANSFER, dt);
            return Opt.FeederCoolingWatts;
        }

        private bool AnyFoodAbove(float buffer)
        {
            foreach (Storage s in allStorages)
                foreach (var item in s.items)
                    if (item != null && item.TryGetComponent(out PrimaryElement element) && element.Temperature >= FridgeTemperature + buffer)
                        return true;
            return false;
        }

        // The rail consumer ignores the storage filter, and a feeder storage cannot be emptied by hand.
        private void EjectRejected()
        {
            rejected.Clear();
            foreach (var item in storage.items)
            {
                if (item != null && item.TryGetComponent(out KPrefabID id) && !filter.ContainsTag(id.PrefabTag))
                    rejected.Add(item);
            }
            foreach (var item in rejected)
                storage.Drop(item);
        }

        private void UpdateLogic()
        {
            bool low = storage.MassStored() < storage.capacityKg * Opt.FeederLowPercent / 100f;
            if (lowKnown && low == lowSent)
                return;
            lowKnown = true;
            lowSent = low;
            LogicOut.Send(this, low);
        }
    }
}
