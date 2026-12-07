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
        private const float RefreshInterval = 4f;

        [MyCmpReq] private Operational operational;
        [MyCmpReq] private EnergyConsumer energyConsumer;
        [MyCmpReq] private Storage storage;
        [MyCmpReq] private TreeFilterable filter;
        [MyCmpReq] private KBatchedAnimController anim;

        private readonly List<SimulatedTemperatureAdjuster> adjusters = new List<SimulatedTemperatureAdjuster>();
        private readonly List<Storage> allStorages = new List<Storage>();
        private readonly List<UnityEngine.GameObject> rejected = new List<UnityEngine.GameObject>();
        private float sinceRefresh;
        private bool lowSent;
        private bool lowKnown;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            GetComponents(allStorages);
            foreach (Storage s in allStorages)
                adjusters.Add(new SimulatedTemperatureAdjuster(FridgeTemperature, FridgeHeatCapacity, FridgeConductivity, s) { CoolingOnly = true });
            energyConsumer.BaseWattageRating = Opt.RanchIdleWatts;
        }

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
            float watts = Opt.RanchIdleWatts + (on ? Opt.FeederFridgeWatts : 0f);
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
