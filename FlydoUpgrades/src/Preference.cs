using HarmonyLib;
using UnityEngine;

namespace FlydoUpgrades
{
    // Upgraded Flydos rate the errands their upgrade suits as a little cheaper. The cost is compared only after
    // every priority, so Duplicant priorities and errand types always decide first.
    internal static class FlydoPreference
    {
        // Navigation cost of roughly forty cells of flying.
        private const int LongTripCost = 100;
        private const float HeavyLoadKg = 200f;
        private const float HotKelvin = 348.15f;
        private const float ColdKelvin = 268.15f;

        // Runs after IsFetchTargetAvailable, which sets the errand's pickup target and travel cost.
        public static readonly Chore.Precondition Condition = new Chore.Precondition
        {
            id = "FlydoUpgradesPreference",
            description = "Flydo upgrade preference",
            sortOrder = 5000,
            canExecuteOnAnyThread = false,
            fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                KPrefabID flydo = context.consumerState.prefabid;
                if (flydo == null || !flydo.HasTag(FlydoTags.Upgraded))
                    return true;
                int bonus = FlydoUpgradesOptions.Instance.PreferenceBonus;
                FlydoUpgrade upgrade = FlydoSpec.Find(flydo.PrefabTag)?.Upgrade;
                if (bonus > 0 && upgrade != null && Suits(upgrade.Preference, ref context))
                    context.cost -= bonus;
                return true;
            },
        };

        private static bool Suits(FlydoPreferenceKind kind, ref Chore.Precondition.Context context)
        {
            if (kind == FlydoPreferenceKind.Danger && context.chore.choreType == Db.Get().ChoreTypes.Dig)
                return true;
            if (!(context.chore is FetchChore fetch) || !(context.data is Pickupable pickup))
                return false;
            int from = Grid.PosToCell(pickup);
            int to = Grid.PosToCell(fetch.destination);
            switch (kind)
            {
                case FlydoPreferenceKind.Liquid:
                    return IsLiquid(from) || IsLiquid(to);
                case FlydoPreferenceKind.HeavyLoad:
                    return fetch.smi.sm.requestedamount.Get(fetch.smi) >= HeavyLoadKg;
                case FlydoPreferenceKind.LongTrip:
                    return context.cost >= LongTripCost;
                case FlydoPreferenceKind.Temperature:
                    float temperature = pickup.GetComponent<PrimaryElement>().Temperature;
                    return temperature >= HotKelvin || temperature <= ColdKelvin;
                default:
                    return IsExposed(from) || IsExposed(to);
            }
        }

        private static bool IsLiquid(int cell) => Grid.IsValidCell(cell) && Grid.Element[cell].IsLiquid;

        // Meteors fall wherever the sky is open.
        private static bool IsExposed(int cell) => Grid.IsValidCell(cell) && Grid.ExposedToSunlight[cell] > 0;
    }

    [HarmonyPatch(typeof(StandardChoreBase), MethodType.Constructor, typeof(ChoreType), typeof(IStateMachineTarget), typeof(ChoreProvider), typeof(bool), typeof(System.Action<Chore>), typeof(System.Action<Chore>), typeof(System.Action<Chore>), typeof(PriorityScreen.PriorityClass), typeof(int), typeof(bool), typeof(bool), typeof(int), typeof(bool), typeof(ReportManager.ReportType))]
    internal static class StandardChoreBase_Constructor
    {
        // Only fetch and dig errands are rated; other errands never carry the precondition.
        private static void Postfix(StandardChoreBase __instance, ChoreType chore_type)
        {
            if (__instance is FetchChore || chore_type == Db.Get().ChoreTypes.Dig)
                __instance.AddPrecondition(FlydoPreference.Condition);
        }
    }
}
