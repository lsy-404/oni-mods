using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace FlydoUpgrades
{
    // Holds charged power banks and swaps them into battery Flydos that fly in on their own.
    public sealed class PowerBankStation : KMonoBehaviour, ISim1000ms, IChargeStation
    {
        internal const float BankJoules = 120000f;

        internal static readonly Tag InputId = new Tag("FlydoUpgradesBankInput");
        internal static readonly Tag OutputId = new Tag("FlydoUpgradesBankOutput");
        internal static readonly List<PowerBankStation> All = new List<PowerBankStation>();

        // Every cell of the 2x2 footprint plus its surroundings, so the Flydo may stop wherever it fits.
        private static readonly CellOffset[] Approach =
        {
            new CellOffset(0, 0), new CellOffset(1, 0), new CellOffset(0, 1), new CellOffset(1, 1),
            new CellOffset(-1, 0), new CellOffset(2, 0), new CellOffset(-1, 1), new CellOffset(2, 1),
            new CellOffset(0, 2), new CellOffset(1, 2), new CellOffset(0, -1), new CellOffset(1, -1),
        };

        [MyCmpReq]
        private Operational operational;

        private Storage input;
        private Storage output;
        private SolidConduitDispenser dispenser;
        private KBatchedAnimController anim;
        private bool? lit;
        private int reserved;

        internal IReadOnlyList<CellOffset> ApproachOffsets => Approach;

        internal int Cell => Grid.PosToCell(this);

        internal bool InUse => isSpawned && operational.IsOperational;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            foreach (Storage storage in GetComponents<Storage>())
            {
                if (storage.storageID == InputId)
                    input = storage;
                else if (storage.storageID == OutputId)
                    output = storage;
            }
            GetComponent<SolidConduitConsumer>().storage = input;
            dispenser = GetComponent<SolidConduitDispenser>();
            dispenser.storage = output;
            anim = GetComponent<KBatchedAnimController>();
            Subscribe((int)GameHashes.OnStorageChange, data => UpdateVisuals());
            Subscribe((int)GameHashes.OperationalChanged, data => UpdateVisuals());
            UpdateVisuals();
            All.Add(this);
        }

        int IChargeStation.World => gameObject.GetMyWorldId();

        int IChargeStation.Cell => Cell;

        bool IChargeStation.CanServe => HasFreeBank;

        bool IChargeStation.Covers(int cell) => FlydoRescueMonitor.Covers(Cell, Approach, cell);

        // A Flydo that ran dry cannot fly in; a Duplicant can carry it onto the station.
        public void Sim1000ms(float dt)
        {
            UpdateVisuals();
            if (!HasFreeBank)
                return;
            int world = gameObject.GetMyWorldId();
            foreach (FlydoChargeMonitor.Instance flydo in new List<FlydoChargeMonitor.Instance>(FlydoChargeMonitor.All))
            {
                GameObject go = flydo.master.gameObject;
                if (!go.HasTag(GameTags.Robots.Behaviours.NoElectroBank) || go.HasTag(GameTags.Stored) || go.GetMyWorldId() != world)
                    continue;
                if (FlydoRescueMonitor.Covers(Cell, Approach, Grid.PosToCell(go)) && Swap(go, flydo.Batteries, 0f) && !HasFreeBank)
                    break;
            }
        }

        // The "on" anim shows the loading slot occupied while charged banks are stored.
        private void UpdateVisuals()
        {
            bool shouldLight = InUse && CountBanks(0f) > 0;
            if (lit != shouldLight)
            {
                lit = shouldLight;
                anim.Play(shouldLight ? "on" : "off", shouldLight ? KAnim.PlayMode.Loop : KAnim.PlayMode.Once);
            }
        }

        protected override void OnCleanUp()
        {
            All.Remove(this);
            base.OnCleanUp();
        }

        internal static float WantedCharge(float currentCharge) =>
            Mathf.Min(currentCharge + 0.2f * BankJoules, 0.95f * BankJoules);

        private GameObject BestBank(float minCharge)
        {
            GameObject best = null;
            float bestCharge = minCharge;
            foreach (GameObject item in input.items)
            {
                if (item != null && item.TryGetComponent(out Electrobank bank) && bank.Charge > bestCharge)
                {
                    best = item;
                    bestCharge = bank.Charge;
                }
            }
            return best;
        }

        private int CountBanks(float minCharge)
        {
            int count = 0;
            foreach (GameObject item in input.items)
                if (item != null && item.TryGetComponent(out Electrobank bank) && bank.Charge > minCharge)
                    count++;
            return count;
        }

        internal bool TryReserve(float minCharge)
        {
            if (!InUse || CountBanks(minCharge) <= reserved)
                return false;
            reserved++;
            return true;
        }

        internal bool HasFreeBank => InUse && CountBanks(0f) > reserved;

        internal void Release() => reserved = Mathf.Max(0, reserved - 1);

        // Installs the fullest bank; the banks the Flydo carried are emptied through Electrobank's own conversion.
        internal bool Swap(GameObject flydo, Storage batteries, float minCharge)
        {
            GameObject fresh = BestBank(minCharge);
            if (fresh == null)
                return false;
            input.Transfer(fresh, batteries, hide_popups: true);
            foreach (GameObject old in new List<GameObject>(batteries.items))
            {
                if (old == null || old == fresh)
                    continue;
                // Without a rail the empty bank goes on the floor so Duplicants can take it to a charger.
                bool toRail = dispenser.IsConnected && output.RemainingCapacity() >= old.GetComponent<PrimaryElement>().Mass;
                if (toRail)
                    batteries.Transfer(old, output, hide_popups: true);
                else
                    batteries.Drop(old);
                if (old.TryGetComponent(out Electrobank bank))
                    bank.RemovePower(bank.Charge, dropWhenEmpty: !toRail);
            }
            // The monitor keeps its own reference to the bank in use.
            RobotElectroBankMonitor.Instance monitor = flydo.GetSMI<RobotElectroBankMonitor.Instance>();
            if (monitor != null)
            {
                monitor.electrobank = null;
                monitor.ElectroBankStorageChange();
            }
            return true;
        }
    }

    internal static class RailPorts
    {
        // Call from DoPostConfigureComplete, after BuildingLoader added the vanilla port requirements.
        public static void MakeOptional(GameObject go)
        {
            if (go.TryGetComponent(out RequireOutputs outputs))
                Object.DestroyImmediate(outputs, true);
            if (go.TryGetComponent(out RequireInputs inputs))
                inputs.SetRequirements(inputs.RequiresPower, false);
        }
    }

    [HarmonyPatch(typeof(SolidConduitDispenser), "ConduitUpdate")]
    internal static class SolidConduitDispenser_ConduitUpdate
    {
        // Skipping the update avoids the vanilla "output_conduit" flag that disables the building.
        private static bool Prefix(SolidConduitDispenser __instance) =>
            __instance.IsConnected || __instance.GetComponent<PowerBankStation>() == null;
    }

    [HarmonyPatch(typeof(SolidConduitConsumer), "ConduitUpdate")]
    internal static class SolidConduitConsumer_ConduitUpdate
    {
        private static readonly AccessTools.FieldRef<SolidConduitConsumer, int> UtilityCell =
            AccessTools.FieldRefAccess<SolidConduitConsumer, int>("utilityCell");

        // The rail only delivers charged power banks, anything else stays on the conveyor.
        private static bool Prefix(SolidConduitConsumer __instance)
        {
            if (__instance.GetComponent<PowerBankStation>() == null)
                return true;
            SolidConduitFlow flow = Game.Instance.solidConduitFlow;
            SolidConduitFlow.ConduitContents contents = flow.GetContents(UtilityCell(__instance));
            if (!contents.pickupableHandle.IsValid())
                return true;
            return flow.GetPickupable(contents.pickupableHandle).HasTag(GameTags.ChargedPortableBattery);
        }
    }
}
