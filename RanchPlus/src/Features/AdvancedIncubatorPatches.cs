using System.Collections.Generic;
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

    // Eggs in an incubating slot count as being in an incubator; the others are not suppressed and develop at the normal rate.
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
            sm.isSuppressed.Set(false, __instance);
            sm.incubatorIsActive.Set(incubating && holder.TryGetComponent(out Operational operational) && operational.IsOperational, __instance);
            return false;
        }
    }

    // Held eggs leave their cavity entirely, so room counts, sensors and critter space all ignore them.
    [HarmonyPatch(typeof(OvercrowdingMonitor), "UpdateRegion")]
    internal static class OvercrowdingMonitor_UpdateRegion
    {
        private static bool Prefix(OvercrowdingMonitor.Instance smi)
        {
            if (!smi.IsEgg || !AdvancedIncubator.HidesFromCritters(smi.kpid))
                return true;
            if (smi.cavity != null)
            {
                CavityInfo cavity = smi.cavity;
                smi.RemoveFromCavity();
                smi.cavity = null;
                Game.Instance.roomProber.UpdateRoom(cavity);
                smi.regionAnalysis.ForceDirty();
            }
            if (smi.pond != null)
            {
                smi.pond = null;
                smi.regionAnalysis.ForceDirty();
            }
            return false;
        }
    }

    // Ponds are rebuilt every second from all aquatic entities, stored fish eggs included.
    [HarmonyPatch(typeof(FishOvercrowingManager), nameof(FishOvercrowingManager.Sim1000ms))]
    internal static class FishOvercrowingManager_Sim1000ms
    {
        private static readonly AccessTools.FieldRef<FishOvercrowingManager, List<FishOvercrowingManager.Pond>> Ponds =
            AccessTools.FieldRefAccess<FishOvercrowingManager, List<FishOvercrowingManager.Pond>>("ponds");

        private static void Postfix(FishOvercrowingManager __instance)
        {
            foreach (FishOvercrowingManager.Pond pond in Ponds(__instance))
                if (pond.eggs.RemoveAll(AdvancedIncubator.HidesFromCritters) > 0)
                    pond.occupancy.dirty = true;
        }
    }

    // Critters never pick a held egg to guard.
    [HarmonyPatch(typeof(EggProtectionMonitor.Instance), nameof(EggProtectionMonitor.Instance.SetEggToGuard))]
    internal static class EggProtectionMonitor_SetEggToGuard
    {
        private static void Prefix(ref GameObject egg)
        {
            if (egg != null && egg.TryGetComponent(out KPrefabID id) && AdvancedIncubator.HidesFromCritters(id))
                egg = null;
        }
    }

    [HarmonyPatch(typeof(EggProtectionMonitor.Instance), nameof(EggProtectionMonitor.Instance.CanProtectEgg))]
    internal static class EggProtectionMonitor_CanProtectEgg
    {
        private static void Postfix(EggProtectionMonitor.Instance __instance)
        {
            GameObject egg = __instance.eggToProtect;
            if (egg != null && egg.TryGetComponent(out KPrefabID id) && AdvancedIncubator.HidesFromCritters(id))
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
