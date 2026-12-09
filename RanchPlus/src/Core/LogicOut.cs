namespace RanchPlus
{
    public static class LogicOut
    {
        public static readonly HashedString PortId = "RanchPlusStatusOut";

        // Single status output port; texts come from STRINGS.RANCHPLUS.LOGIC.<key>.{DESC,ACTIVE,INACTIVE}.
        public static LogicPorts.Port Port(CellOffset offset, string key) =>
            LogicPorts.Port.OutputPort(PortId, offset,
                ModStrings.Get("STRINGS.RANCHPLUS.LOGIC." + key + ".DESC"),
                ModStrings.Get("STRINGS.RANCHPLUS.LOGIC." + key + ".ACTIVE"),
                ModStrings.Get("STRINGS.RANCHPLUS.LOGIC." + key + ".INACTIVE"));

        public static void Send(UnityEngine.Component component, bool value)
        {
            if (component.TryGetComponent(out LogicPorts ports))
                ports.SendSignal(PortId, value ? 1 : 0);
        }
    }
}
