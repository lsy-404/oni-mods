using UnityEngine;

namespace RanchPlus
{
    public enum MachineState
    {
        Off,
        Idle,
        Working,
        SpaceMode,
        AtLimit,
    }

    // Building tints: a light family tint on top of the original look, shifted per state.
    public static class Visuals
    {
        public static readonly Color32 Family = new Color32(220, 255, 230, 255);
        public static readonly Color32 Working = new Color32(200, 255, 200, 255);
        public static readonly Color32 SpaceMode = new Color32(190, 225, 255, 255);
        public static readonly Color32 AtLimit = new Color32(255, 215, 160, 255);
        public static readonly Color32 Off = new Color32(170, 170, 170, 255);

        public static Color32 For(MachineState state)
        {
            switch (state)
            {
                case MachineState.Off: return Off;
                case MachineState.Working: return Working;
                case MachineState.SpaceMode: return SpaceMode;
                case MachineState.AtLimit: return AtLimit;
                default: return Family;
            }
        }

        public static void Apply(KBatchedAnimController anim, MachineState state)
        {
            Color32 tint = For(state);
            if (!anim.TintColour.Equals(tint))
                anim.TintColour = tint;
        }

        // Plays the first animation the kanim actually has, without restarting it every tick.
        public static void Play(KBatchedAnimController anim, ref HashedString current, params HashedString[] candidates)
        {
            foreach (var name in candidates)
            {
                if (!anim.HasAnimation(name))
                    continue;
                if (name != current)
                {
                    current = name;
                    anim.Play(name, KAnim.PlayMode.Loop);
                }
                return;
            }
        }
    }
}
