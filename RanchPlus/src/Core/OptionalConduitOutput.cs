using HarmonyLib;
using UnityEngine;

namespace RanchPlus
{
    // Marks conduit ports as optional: the building keeps working when nothing is attached.
    public sealed class OptionalConduitOutput : KMonoBehaviour
    {
        // Call from DoPostConfigureComplete, after BuildingLoader added the vanilla port requirements.
        public static void Apply(GameObject go)
        {
            go.AddOrGet<OptionalConduitOutput>();
            if (go.TryGetComponent(out RequireOutputs outputs))
                Object.DestroyImmediate(outputs, true);
            if (go.TryGetComponent(out RequireInputs inputs))
                inputs.SetRequirements(inputs.RequiresPower, false);
        }
    }

    [HarmonyPatch(typeof(ConduitDispenser), "ConduitUpdate")]
    internal static class ConduitDispenser_ConduitUpdate
    {
        // Skipping the update avoids the vanilla "output_conduit" flag that disables the building.
        private static bool Prefix(ConduitDispenser __instance) =>
            __instance.IsConnected || __instance.GetComponent<OptionalConduitOutput>() == null;
    }

    [HarmonyPatch(typeof(SolidConduitDispenser), "ConduitUpdate")]
    internal static class SolidConduitDispenser_ConduitUpdate
    {
        private static bool Prefix(SolidConduitDispenser __instance) =>
            __instance.IsConnected || __instance.GetComponent<OptionalConduitOutput>() == null;
    }
}
