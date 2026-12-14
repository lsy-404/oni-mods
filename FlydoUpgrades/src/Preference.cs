using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace FlydoUpgrades
{
    // A Flydo rates the errands it prefers as a little cheaper. The cost is compared only after every priority,
    // so Duplicant priorities and errand types always decide first.
    internal static class FlydoPreference
    {
        // Runs after IsFetchTargetAvailable, which sets the errand's pickup target and travel cost.
        public static readonly Chore.Precondition Condition = new Chore.Precondition
        {
            id = "FlydoUpgradesPreference",
            description = "Flydo errand preference",
            sortOrder = 5000,
            canExecuteOnAnyThread = false,
            fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                KPrefabID flydo = context.consumerState.prefabid;
                if (flydo == null || !flydo.HasTag(GameTags.Robots.Models.FetchDrone))
                    return true;
                // A Digging Flydo only digs; its ore bin is emptied by others.
                if (flydo.HasTag(FlydoTags.Digger) && context.chore is FetchChore)
                    return false;
                int bonus = FlydoUpgradesOptions.Instance.PreferenceBonus;
                FlydoErrandSetting setting = flydo.GetComponent<FlydoErrandSetting>();
                if (bonus > 0 && setting != null && Suits(setting.Kind, ref context))
                    context.cost -= bonus;
                return true;
            },
        };

        private static bool Suits(FlydoPreferenceKind kind, ref Chore.Precondition.Context context)
        {
            if (kind == FlydoPreferenceKind.None)
                return false;
            if ((kind == FlydoPreferenceKind.Danger || kind == FlydoPreferenceKind.Digging) && context.chore.choreType == Db.Get().ChoreTypes.Dig)
                return true;
            if (!(context.chore is FetchChore fetch) || !(context.data is Pickupable pickup))
                return false;
            FlydoUpgradesOptions options = FlydoUpgradesOptions.Instance;
            switch (kind)
            {
                case FlydoPreferenceKind.Liquid:
                    return IsLiquid(Grid.PosToCell(pickup)) || IsLiquid(Grid.PosToCell(fetch.destination));
                case FlydoPreferenceKind.HeavyLoad:
                    return fetch.smi.sm.requestedamount.Get(fetch.smi) >= options.HeavyLoadKg;
                case FlydoPreferenceKind.SmallJob:
                    return fetch.smi.sm.requestedamount.Get(fetch.smi) <= options.SmallJobKg;
                case FlydoPreferenceKind.Temperature:
                    float temperature = pickup.GetComponent<PrimaryElement>().Temperature;
                    return temperature >= options.HotCelsius + 273.15f || temperature <= options.ColdCelsius + 273.15f;
                case FlydoPreferenceKind.Danger:
                    return IsExposed(Grid.PosToCell(pickup)) || IsExposed(Grid.PosToCell(fetch.destination));
                default:
                    return false;
            }
        }

        private static bool IsLiquid(int cell) => Grid.IsValidCell(cell) && Grid.Element[cell].IsLiquid;

        // Meteors fall wherever the sky is open.
        private static bool IsExposed(int cell) => Grid.IsValidCell(cell) && Grid.ExposedToSunlight[cell] > 0;
    }

    // The errand a Flydo prefers, chosen with a button in its menu; the default follows its upgrade.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class FlydoErrandSetting : KMonoBehaviour
    {
        private const int UseUpgrade = -1;
        private const int Last = (int)FlydoPreferenceKind.Digging;

        [Serialize]
        private int choice = UseUpgrade;

        internal int Choice
        {
            get => choice;
            set => choice = value;
        }

        [MyCmpReq]
        private KPrefabID prefabId;

        internal FlydoPreferenceKind Kind => choice >= 0 && choice <= Last ? (FlydoPreferenceKind)choice : UpgradeKind;

        private FlydoPreferenceKind UpgradeKind => FlydoSpec.Find(prefabId.PrefabTag)?.Upgrade?.Preference ?? FlydoPreferenceKind.None;

        private string Label => choice == UseUpgrade ? ModStrings.Get("STRINGS.FLYDOUPGRADES.PREFERENCE.DEFAULT") : KindName(Kind);

        internal static string KindName(FlydoPreferenceKind kind) => ModStrings.Get("STRINGS.FLYDOUPGRADES.PREFERENCE." + kind.ToString().ToUpperInvariant());

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Subscribe((int)GameHashes.RefreshUserMenu, OnRefreshUserMenu);
            Subscribe((int)GameHashes.CopySettings, OnCopySettings);
        }

        private void OnRefreshUserMenu(object data)
        {
            string name = ModStrings.Get("STRINGS.FLYDOUPGRADES.PREFERENCE.BUTTON");
            string tooltip = ModStrings.Get("STRINGS.FLYDOUPGRADES.PREFERENCE.TOOLTIP");
            Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo("action_control", string.Format(name, Label), Cycle, Action.NumActions, null, null, null, string.Format(tooltip, Label, KindName(UpgradeKind))));
        }

        // Default, then every kind in order, then back to the default.
        private void Cycle()
        {
            choice = choice >= Last ? UseUpgrade : choice + 1;
        }

        private void OnCopySettings(object data)
        {
            if (data is GameObject source && source.TryGetComponent(out FlydoErrandSetting other))
                choice = other.choice;
        }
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
