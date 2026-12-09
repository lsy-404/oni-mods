using HarmonyLib;
using UnityEngine;

namespace FlydoUpgrades
{
    // The ore bin of a Digging Flydo. Only its own digging fills it; it is sealed and insulated so dug ice and
    // sublimating ores keep until fetch errands move them into storage, usually with the Flydo itself as the closest fetcher.
    public sealed class DiggerBin : KMonoBehaviour
    {
        internal static readonly Tag StorageId = new Tag("FlydoUpgradesOreBin");

        private Storage bin;

        internal Storage Bin
        {
            get
            {
                if (bin == null)
                    foreach (Storage storage in GetComponents<Storage>())
                        if (storage.storageID == StorageId)
                            bin = storage;
                return bin;
            }
        }

        internal static void AddTo(GameObject go)
        {
            Storage storage = go.AddComponent<Storage>();
            storage.storageID = StorageId;
            storage.capacityKg = FlydoUpgradesOptions.Instance.DiggerBinKg;
            storage.showInUI = true;
            storage.allowItemRemoval = true;
            storage.ignoreSourcePriority = true;
            storage.SetDefaultStoredItemModifiers(Storage.StandardInsulatedStorage);
            go.AddOrGet<DiggerBin>();
        }

        internal bool TryStore(GameObject ore)
        {
            Storage storage = Bin;
            if (storage == null || ore == null || storage.RemainingCapacity() <= 0f)
                return false;
            storage.Store(ore, hide_popups: true);
            return true;
        }
    }

    // Routes the ore of cells a Digging Flydo breaks into its bin. Breaking a cell happens inside the dig tick,
    // and the sim spawns the ore a few frames later, so the cell is remembered in between.
    internal static class DiggerOre
    {
        private static readonly System.Collections.Generic.Dictionary<int, DiggerBin> pending = new System.Collections.Generic.Dictionary<int, DiggerBin>();

        internal static DiggerBin Working;
        internal static DiggerBin Spawning;

        public static void CellBroken(int cell)
        {
            if (Working != null)
                pending[cell] = Working;
        }

        public static void OreSpawning(int cell)
        {
            if (pending.TryGetValue(cell, out DiggerBin bin))
            {
                pending.Remove(cell);
                Spawning = bin;
            }
        }
    }

    [HarmonyPatch(typeof(Diggable), "OnWorkTick")]
    internal static class Diggable_OnWorkTick
    {
        private static void Prefix(WorkerBase worker) =>
            DiggerOre.Working = worker != null && worker.TryGetComponent(out DiggerBin bin) ? bin : null;

        private static void Postfix() => DiggerOre.Working = null;
    }

    [HarmonyPatch(typeof(WorldDamage), nameof(WorldDamage.DestroyCell))]
    internal static class WorldDamage_DestroyCell
    {
        private static void Prefix(int cell) => DiggerOre.CellBroken(cell);
    }

    [HarmonyPatch(typeof(WorldDamage), nameof(WorldDamage.OnDigComplete))]
    internal static class WorldDamage_OnDigComplete
    {
        private static void Prefix(int cell) => DiggerOre.OreSpawning(cell);

        private static void Postfix() => DiggerOre.Spawning = null;
    }

    [HarmonyPatch(typeof(Substance), nameof(Substance.SpawnResource))]
    internal static class Substance_SpawnResource
    {
        // A fresh chunk, so only the dug ore goes into the bin and not a pile already lying there.
        private static void Prefix(ref bool prevent_merge)
        {
            if (DiggerOre.Spawning != null && DiggerOre.Spawning.Bin != null && DiggerOre.Spawning.Bin.RemainingCapacity() > 0f)
                prevent_merge = true;
        }

        private static void Postfix(GameObject __result)
        {
            if (DiggerOre.Spawning != null)
                DiggerOre.Spawning.TryStore(__result);
        }
    }

    // A Flydo moves with its bin, so the stored ore must follow it for fetch errands to find it.
    [HarmonyPatch(typeof(Pickupable), nameof(Pickupable.UpdateCachedCell))]
    internal static class Pickupable_UpdateCachedCell
    {
        private static void Postfix(Pickupable __instance)
        {
            if (__instance.KPrefabID != null && __instance.KPrefabID.HasTag(FlydoTags.Digger) && __instance.TryGetComponent(out DiggerBin bin))
                bin.Bin?.UpdateStoredItemCachedCells();
        }
    }

    // A dead robot drops only its first Storage.
    [HarmonyPatch(typeof(RobotAi), nameof(RobotAi.DeleteOnDeath))]
    internal static class RobotAi_DeleteOnDeath
    {
        private static void Prefix(RobotAi.Instance smi)
        {
            if (smi.gameObject.TryGetComponent(out DiggerBin bin))
                bin.Bin?.DropAll();
        }
    }

    // Diggable asks for a skill perk on hard materials; a Flydo has no resume, so Digging Flydos pass every digging perk.
    internal static class DiggerPerks
    {
        public static void Register()
        {
            Chore.Precondition precondition = ChorePreconditions.instance.HasSkillPerk;
            Chore.PreconditionFn original = precondition.fn;
            precondition.fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                KPrefabID consumer = context.consumerState.prefabid;
                if (consumer != null && consumer.HasTag(FlydoTags.Digger) && IsDigPerk(data))
                    return true;
                return original(ref context, data);
            };
            ChorePreconditions.instance.HasSkillPerk = precondition;
        }

        private static bool IsDigPerk(object data)
        {
            HashedString id;
            if (data is Database.SkillPerk perk)
                id = perk.IdHash;
            else if (data is HashedString hashed)
                id = hashed;
            else if (data is string text)
                id = text;
            else
                return false;
            Database.SkillPerks perks = Db.Get().SkillPerks;
            return id == perks.CanDigVeryFirm.IdHash || id == perks.CanDigNearlyImpenetrable.IdHash
                || id == perks.CanDigSuperDuperHard.IdHash || id == perks.CanDigRadioactiveMaterials.IdHash
                || id == perks.CanDigUnobtanium.IdHash;
        }
    }
}
