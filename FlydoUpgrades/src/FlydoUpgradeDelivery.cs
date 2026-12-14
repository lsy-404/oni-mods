using System.Collections.Generic;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace FlydoUpgrades
{
    // Upgrade recipes take a whole Flydo, but robots are left out of the inventory and of fetch errands,
    // so a plain Flydo flies into the station itself when an upgrade order needs one.
    public sealed class FlydoUpgradeMonitor : GameStateMachine<FlydoUpgradeMonitor, FlydoUpgradeMonitor.Instance, IStateMachineTarget, FlydoUpgradeMonitor.Def>
    {
        public class Def : BaseDef
        {
        }

        private static readonly List<Instance> All = new List<Instance>();
        private static readonly Tag[] BaseTags = { FlydoTags.BatteryBase, FlydoTags.FuelBase, FlydoTags.RadboltBase };

        public new class Instance : GameInstance
        {
            private const float RetryDelay = 30f;

            private readonly KPrefabID prefabId;
            private readonly Navigator navigator;
            private MoveToLocationMonitor.Instance mover;
            private ComplexFabricator target;
            private bool flying;
            private float retryAt;

            public Instance(IStateMachineTarget master, Def def)
                : base(master, def)
            {
                prefabId = GetComponent<KPrefabID>();
                navigator = GetComponent<Navigator>();
            }

            internal Tag BaseTag
            {
                get
                {
                    foreach (Tag tag in BaseTags)
                        if (prefabId.HasTag(tag))
                            return tag;
                    return Tag.Invalid;
                }
            }

            internal int World => master.gameObject.GetMyWorldId();

            internal bool Free => !prefabId.HasTag(GameTags.Stored) && !prefabId.HasTag(GameTags.Dead)
                && (mover = mover ?? master.gameObject.GetSMI<MoveToLocationMonitor.Instance>()) != null && !mover.HasInvalidTagsToMove();

            internal bool Heading(ComplexFabricator fabricator) => target == fabricator;

            public override void StartSM()
            {
                base.StartSM();
                All.Add(this);
            }

            public override void StopSM(string reason)
            {
                All.Remove(this);
                base.StopSM(reason);
            }

            internal void Update()
            {
                if (target != null)
                {
                    Follow();
                    return;
                }
                Tag tag = BaseTag;
                if (!tag.IsValid || !Free || Time.time < retryAt)
                    return;
                int world = World;
                foreach (ComplexFabricator fabricator in Components.ComplexFabricators.Items)
                {
                    if (fabricator == null || fabricator.GetMyWorldId() != world || Missing(fabricator, tag) <= 0)
                        continue;
                    int cell = Grid.PosToCell(fabricator);
                    if (!navigator.CanReach(cell))
                        continue;
                    target = fabricator;
                    flying = true;
                    mover.MoveToLocation(cell);
                    return;
                }
            }

            private void Follow()
            {
                Tag tag = BaseTag;
                if (target == null || !Free || Missing(target, tag) < 0)
                {
                    Release(true);
                    return;
                }
                if (target.TryGetComponent(out Building building) && building.PlacementCellsContainCell(Grid.PosToCell(master.gameObject)))
                {
                    ComplexFabricator fabricator = target;
                    Release(true);
                    GetComponent<Storage>()?.DropAll();
                    fabricator.inStorage.Store(master.gameObject, hide_popups: true);
                    return;
                }
                if (!mover.IsInsideState(mover.sm.moving))
                {
                    // The trip ended away from the station: unreachable, or the player gave another order.
                    Release(false);
                    retryAt = Time.time + RetryDelay;
                }
            }

            private void Release(bool stopMoving)
            {
                if (stopMoving && flying && mover != null && mover.IsInsideState(mover.sm.moving))
                    mover.GoTo(mover.sm.satisfied);
                target = null;
                flying = false;
            }
        }

        public State watching;

        public override void InitializeStates(out BaseState default_state)
        {
            default_state = watching;
            serializable = SerializeType.Never;
            watching.Update("FlyToUpgrade", (smi, dt) => smi.Update(), UpdateRate.SIM_1000ms);
        }

        internal static bool IsBaseTag(Tag tag) => tag == FlydoTags.BatteryBase || tag == FlydoTags.FuelBase || tag == FlydoTags.RadboltBase;

        // How many more Flydos of this base the station's queued upgrades need, counting those on their way; negative when it has too many.
        private static int Missing(ComplexFabricator fabricator, Tag tag)
        {
            if (!tag.IsValid)
                return -1;
            bool wanted = false;
            foreach (ComplexRecipe recipe in fabricator.GetRecipes())
            {
                if (fabricator.GetRecipeQueueCount(recipe) == 0)
                    continue;
                foreach (ComplexRecipe.RecipeElement ingredient in recipe.ingredients)
                    if (ingredient.material == tag)
                        wanted = true;
            }
            int have = Mathf.RoundToInt(fabricator.inStorage.GetAmountAvailable(tag) + fabricator.buildStorage.GetAmountAvailable(tag));
            foreach (Instance flydo in All)
                if (flydo.Heading(fabricator) && flydo.BaseTag == tag)
                    have++;
            return (wanted ? 1 : 0) - have;
        }

        // Free Flydos of a base, for the recipe screens' availability checks.
        internal static int CountFree(Tag tag, int world)
        {
            int count = 0;
            foreach (Instance flydo in All)
                if (flydo.BaseTag == tag && flydo.World == world && flydo.Free)
                    count++;
            return count;
        }

        internal static bool IsNeededBy(ComplexFabricator fabricator, GameObject item)
        {
            if (item == null || !item.TryGetComponent(out KPrefabID id))
                return false;
            foreach (ComplexRecipe recipe in fabricator.GetRecipes())
            {
                if (!fabricator.IsRecipeQueued(recipe))
                    continue;
                foreach (ComplexRecipe.RecipeElement ingredient in recipe.ingredients)
                    if (IsBaseTag(ingredient.material) && id.HasTag(ingredient.material))
                        return true;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(WorldInventory), nameof(WorldInventory.GetTotalAmount))]
    internal static class WorldInventory_GetTotalAmount
    {
        private static void Postfix(WorldInventory __instance, Tag tag, ref float __result)
        {
            if (FlydoUpgradeMonitor.IsBaseTag(tag) && __instance.TryGetComponent(out WorldContainer world))
                __result += FlydoUpgradeMonitor.CountFree(tag, world.id);
        }
    }

    [HarmonyPatch(typeof(WorldInventory), nameof(WorldInventory.GetAmountWithoutTag))]
    internal static class WorldInventory_GetAmountWithoutTag
    {
        // Without forbidden tags the call goes through GetTotalAmount, which already counts them.
        private static void Postfix(WorldInventory __instance, Tag tag, Tag[] forbiddenTags, ref float __result)
        {
            if (forbiddenTags != null && FlydoUpgradeMonitor.IsBaseTag(tag) && __instance.TryGetComponent(out WorldContainer world))
                __result += FlydoUpgradeMonitor.CountFree(tag, world.id);
        }
    }

    // The upgraded Flydo keeps the power banks, fuel, exhaust, radbolts, charge and errand choice of the one it was made from.
    [HarmonyPatch(typeof(ComplexFabricator), "SpawnOrderProduct")]
    internal static class ComplexFabricator_SpawnOrderProduct
    {
        internal sealed class Carried
        {
            internal readonly List<KeyValuePair<Tag, GameObject>> Items = new List<KeyValuePair<Tag, GameObject>>();
            internal float Particles;
            internal float Charge = -1f;
            internal int Choice = int.MinValue;
        }

        private static void Prefix(ComplexFabricator __instance, ComplexRecipe recipe, out Carried __state)
        {
            __state = null;
            GameObject old = null;
            foreach (ComplexRecipe.RecipeElement ingredient in recipe.ingredients)
                if (FlydoUpgradeMonitor.IsBaseTag(ingredient.material))
                    old = __instance.buildStorage.FindFirst(ingredient.material);
            if (old == null)
                return;
            __state = new Carried();
            foreach (Storage storage in old.GetComponents<Storage>())
            {
                if (storage.storageID != GameTags.ChargedPortableBattery && storage.storageID != FlydoEntities.FuelStorageId && storage.storageID != FlydoEntities.ExhaustStorageId)
                    continue;
                for (int i = storage.items.Count - 1; i >= 0; i--)
                {
                    GameObject item = storage.items[i];
                    if (item == null)
                        continue;
                    storage.Transfer(item, __instance.buildStorage, block_events: true, hide_popups: true);
                    __state.Items.Add(new KeyValuePair<Tag, GameObject>(storage.storageID, item));
                }
            }
            if (old.TryGetComponent(out HighEnergyParticleStorage tank))
                __state.Particles = tank.ConsumeAndGet(tank.Particles);
            AmountInstance charge = Db.Get().Amounts.InternalElectroBank.Lookup(old);
            if (charge != null)
                __state.Charge = charge.value;
            if (old.TryGetComponent(out FlydoErrandSetting setting))
                __state.Choice = setting.Choice;
        }

        private static void Postfix(ComplexFabricator __instance, List<GameObject> __result, Carried __state)
        {
            if (__state == null || __result == null)
                return;
            GameObject flydo = __result.Find(go => go != null && FlydoSpec.Find(go.PrefabID()) != null);
            if (flydo == null)
                return;
            Storage[] storages = flydo.GetComponents<Storage>();
            foreach (KeyValuePair<Tag, GameObject> carried in __state.Items)
            {
                if (carried.Value == null)
                    continue;
                Storage target = System.Array.Find(storages, s => s.storageID == carried.Key);
                if (target != null)
                    __instance.buildStorage.Transfer(carried.Value, target, block_events: true, hide_popups: true);
            }
            if (__state.Particles > 0f && flydo.TryGetComponent(out HighEnergyParticleStorage tank))
                tank.Store(__state.Particles);
            AmountInstance charge = Db.Get().Amounts.InternalElectroBank.Lookup(flydo);
            if (__state.Charge >= 0f && charge != null)
                charge.SetValue(__state.Charge);
            if (__state.Choice != int.MinValue && flydo.TryGetComponent(out FlydoErrandSetting setting))
                setting.Choice = __state.Choice;
        }
    }

    // The station drops stored items whose prefab is not an ingredient; a Flydo matches its recipe by tag instead.
    [HarmonyPatch(typeof(ComplexFabricator), "DropExcessIngredients")]
    internal static class ComplexFabricator_DropExcessIngredients
    {
        private static void Prefix(ComplexFabricator __instance, Storage storage, out List<GameObject> __state)
        {
            __state = null;
            for (int i = storage.items.Count - 1; i >= 0; i--)
            {
                GameObject item = storage.items[i];
                if (!FlydoUpgradeMonitor.IsNeededBy(__instance, item))
                    continue;
                (__state = __state ?? new List<GameObject>()).Add(item);
                storage.items.RemoveAt(i);
            }
        }

        private static void Postfix(Storage storage, List<GameObject> __state)
        {
            if (__state != null)
                storage.items.AddRange(__state);
        }
    }
}
