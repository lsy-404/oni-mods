using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace RanchPlus
{
    public static class RoomRules
    {
        // Stable (CreaturePen) upper limit; satisfying it also satisfies the 128-cell room limit.
        public const int TargetMaxSize = 96;

        private static readonly MethodInfo NumCellsGetter = AccessTools.PropertyGetter(typeof(CavityInfo), nameof(CavityInfo.NumCells));
        private static readonly MethodInfo EffectiveGetter = AccessTools.Method(typeof(RoomRules), nameof(EffectiveNumCells));

        public static int EffectiveNumCells(CavityInfo cavity)
        {
            int cells = cavity.NumCells;
            if (cells <= 0)
                return cells;
            return Math.Max(1, cells - SpaceExpander.RoomBonus(cavity));
        }

        public static void WrapMaximumSizeConstraints()
        {
            Wrap(RoomConstraints.MAXIMUM_SIZE_64, 64);
            Wrap(RoomConstraints.MAXIMUM_SIZE_96, 96);
            Wrap(RoomConstraints.MAXIMUM_SIZE_120, 120);
        }

        private static void Wrap(RoomConstraints.Constraint constraint, int max)
        {
            constraint.room_criteria = room => EffectiveNumCells(room.cavity) <= max;
        }

        public static IEnumerable<CodeInstruction> ReplaceNumCells(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var ins in instructions)
            {
                if ((ins.opcode == OpCodes.Callvirt || ins.opcode == OpCodes.Call) && ins.operand is MethodInfo m && m == NumCellsGetter)
                    yield return new CodeInstruction(OpCodes.Call, EffectiveGetter).WithLabels(ins.labels).WithBlocks(ins.blocks);
                else
                    yield return ins;
            }
        }
    }
}
