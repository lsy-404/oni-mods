using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace RanchPlus
{
    // Duplicants: scalding/scolding is the only temperature path that damages health.
    [HarmonyPatch(typeof(ScaldingMonitor.Instance), nameof(ScaldingMonitor.Instance.TemperatureDamage))]
    internal static class ScaldingMonitor_TemperatureDamage
    {
        private static bool Prefix(ScaldingMonitor.Instance __instance) => !VitalProtection.IsProtected(__instance.gameObject);
    }

    // Critters: damage while the surroundings are deadly.
    [HarmonyPatch(typeof(CritterTemperatureMonitor.Instance), nameof(CritterTemperatureMonitor.Instance.TryDamage))]
    internal static class CritterTemperatureMonitor_TryDamage
    {
        private static bool Prefix(CritterTemperatureMonitor.Instance __instance) => !VitalProtection.IsProtected(__instance.gameObject);
    }

    // Plants: the lethal states kill through DeathMonitor, so the temperature fed to the state machine stays just inside them.
    [HarmonyPatch(typeof(TemperatureVulnerable), nameof(TemperatureVulnerable.SlicedSim1000ms))]
    internal static class TemperatureVulnerable_SlicedSim1000ms
    {
        private const float LethalMargin = 0.1f;

        private static readonly AccessTools.FieldRef<TemperatureVulnerable, AmountInstance> DisplayTemperature =
            AccessTools.FieldRefAccess<TemperatureVulnerable, AmountInstance>("displayTemperatureAmount");

        private static bool Prefix(TemperatureVulnerable __instance)
        {
            if (!VitalProtection.IsProtected(__instance.gameObject))
                return true;
            if (!Grid.IsValidCell(Grid.PosToCell(__instance)))
                return false;
            float temperature = __instance.InternalTemperature;
            float safe = Mathf.Clamp(temperature, __instance.TemperatureLethalLow + LethalMargin, __instance.TemperatureLethalHigh - LethalMargin);
            __instance.smi.sm.internalTemp.Set(safe, __instance.smi);
            DisplayTemperature(__instance).value = temperature;
            return false;
        }
    }
}
