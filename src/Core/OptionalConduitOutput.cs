using HarmonyLib;

namespace RanchPlus
{
    // Marks a conduit output as optional: the building keeps working when nothing is attached.
    public sealed class OptionalConduitOutput : KMonoBehaviour
    {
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
