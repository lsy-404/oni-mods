using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RanchPlus
{
    // Hidden eggs have their anim controller disabled, so the egg leaves storage before the hatching anim plays.
    [HarmonyPatch(typeof(IncubationMonitor), "DropSelfFromStorage")]
    internal static class IncubationMonitor_DropSelfFromStorage
    {
        private static void Prefix(IncubationMonitor.Instance smi)
        {
            Storage holder = smi.GetStorage();
            if (holder == null || !holder.TryGetComponent(out AdvancedIncubator _))
                return;
            holder.Drop(smi.gameObject);
            smi.gameObject.AddTag(GameTags.StoredPrivate);
        }
    }

    // Eggs in an incubating slot count as being in an incubator; the others are suppressed and kept in stasis.
    [HarmonyPatch(typeof(IncubationMonitor.Instance), "UpdateIncubationState")]
    internal static class IncubationMonitor_UpdateIncubationState
    {
        private static bool Prefix(IncubationMonitor.Instance __instance, bool stored)
        {
            if (!stored)
                return true;
            Storage holder = __instance.GetStorage();
            if (holder == null || !holder.TryGetComponent(out AdvancedIncubator incubator))
                return true;
            bool incubating = incubator.IsIncubating(__instance.gameObject);
            IncubationMonitor sm = __instance.sm;
            sm.inIncubator.Set(incubating, __instance);
            sm.isSuppressed.Set(!incubating, __instance);
            sm.incubatorIsActive.Set(incubating && holder.TryGetComponent(out Operational operational) && operational.IsOperational, __instance);
            return false;
        }
    }

    // Held eggs are left out of the critter space calculation of their cavity and pond.
    [HarmonyPatch(typeof(OvercrowdingMonitor.Occupancy), nameof(OvercrowdingMonitor.Occupancy.Analyze))]
    internal static class Occupancy_Analyze
    {
        private static void Prefix(ref List<KPrefabID> eggs)
        {
            if (eggs.Exists(AdvancedIncubator.Holds))
                eggs = eggs.FindAll(egg => !AdvancedIncubator.Holds(egg));
        }
    }

    // Held eggs are not guarded: dropped from the candidate list and from guards already assigned to one.
    [HarmonyPatch]
    internal static class EggProtectionMonitor_FindEggsTask_Finish
    {
        private static FieldInfo eggObject;

        private static MethodBase TargetMethod()
        {
            var task = AccessTools.Inner(typeof(EggProtectionMonitor.Instance), "FindEggsTask");
            eggObject = AccessTools.Field(AccessTools.Inner(typeof(EggProtectionMonitor.Instance), "Egg"), "game_object");
            return AccessTools.Method(task, "Finish");
        }

        // Second argument is the list of private Egg structs the guards choose from.
        private static void Postfix(object[] __args)
        {
            var found = (IList)__args[1];
            for (int i = found.Count - 1; i >= 0; i--)
            {
                var egg = (GameObject)eggObject.GetValue(found[i]);
                if (egg != null && egg.TryGetComponent(out KPrefabID id) && AdvancedIncubator.Holds(id))
                    found.RemoveAt(i);
            }
        }
    }

    [HarmonyPatch(typeof(EggProtectionMonitor.Instance), nameof(EggProtectionMonitor.Instance.CanProtectEgg))]
    internal static class EggProtectionMonitor_CanProtectEgg
    {
        private static void Postfix(EggProtectionMonitor.Instance __instance)
        {
            GameObject egg = __instance.eggToProtect;
            if (egg != null && egg.TryGetComponent(out KPrefabID id) && AdvancedIncubator.Holds(id))
                __instance.SetEggToGuard(null);
        }
    }

    // The conveyor input takes eggs only, and only while they fit in storage.
    [HarmonyPatch(typeof(SolidConduitConsumer), "ConduitUpdate")]
    internal static class SolidConduitConsumer_ConduitUpdate
    {
        private static readonly AccessTools.FieldRef<SolidConduitConsumer, int> UtilityCell =
            AccessTools.FieldRefAccess<SolidConduitConsumer, int>("utilityCell");

        private static bool Prefix(SolidConduitConsumer __instance)
        {
            if (!__instance.TryGetComponent(out AdvancedIncubator incubator))
                return true;
            SolidConduitFlow flow = Game.Instance.solidConduitFlow;
            SolidConduitFlow.ConduitContents contents = flow.GetContents(UtilityCell(__instance));
            if (!contents.pickupableHandle.IsValid())
                return true;
            Pickupable item = flow.GetPickupable(contents.pickupableHandle);
            return incubator.CanAccept(item);
        }
    }
}
