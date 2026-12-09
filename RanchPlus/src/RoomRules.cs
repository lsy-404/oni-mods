using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace RanchPlus
{
    public static class RoomRules
    {
        private static readonly MethodInfo NumCellsGetter = AccessTools.PropertyGetter(typeof(CavityInfo), nameof(CavityInfo.NumCells));
        private static readonly MethodInfo EffectiveGetter = AccessTools.Method(typeof(RoomRules), nameof(EffectiveNumCells));
        private static readonly MethodInfo ContentsGetter = AccessTools.Method(typeof(RoomRules), nameof(ContentsNumCells));

        private static readonly Dictionary<RoomConstraints.Constraint, int> MaxSizeConstraints = new Dictionary<RoomConstraints.Constraint, int>();
        private static readonly Dictionary<RoomConstraints.Constraint, int> MinSizeConstraints = new Dictionary<RoomConstraints.Constraint, int>();

        private static int VanillaMaxRoomSize => TuningData<RoomProber.Tuning>.Get().maxRoomSize;

        public static int EffectiveNumCells(CavityInfo cavity)
        {
            int cells = cavity.NumCells;
            if (cells <= 0)
                return cells;
            return Math.Max(1, cells + RoomSpaceExpander.RoomDelta(cavity));
        }

        // Oversized cavities with a room expander still need their buildings registered so room types can be evaluated.
        public static int ContentsNumCells(CavityInfo cavity)
        {
            int cells = cavity.NumCells;
            if (cells > 0 && RoomSpaceExpander.Serves(cavity))
                return 1;
            return cells;
        }

        public static void WrapSizeConstraints()
        {
            WrapMax(RoomConstraints.MAXIMUM_SIZE_64, 64);
            WrapMax(RoomConstraints.MAXIMUM_SIZE_96, 96);
            WrapMax(RoomConstraints.MAXIMUM_SIZE_120, 120);
            WrapMin(RoomConstraints.MINIMUM_SIZE_12, 12);
            WrapMin(RoomConstraints.MINIMUM_SIZE_24, 24);
            WrapMin(RoomConstraints.MINIMUM_SIZE_32, 32);
        }

        private static void WrapMax(RoomConstraints.Constraint constraint, int max)
        {
            MaxSizeConstraints[constraint] = max;
            constraint.room_criteria = room => EffectiveNumCells(room.cavity) <= max;
        }

        private static void WrapMin(RoomConstraints.Constraint constraint, int min)
        {
            MinSizeConstraints[constraint] = min;
            constraint.room_criteria = room => EffectiveNumCells(room.cavity) >= min;
        }

        // Picks the best room type that fails only on size and returns the smallest signed size change that lets it form.
        public static int ComputeRoomDelta(CavityInfo cavity, out RoomType target)
        {
            target = null;
            int cells = cavity.NumCells;
            if (cells <= 0)
                return 0;

            Room room = cavity.room ?? new Room { cavity = cavity };
            Database.RoomTypes types = Db.Get().RoomTypes;
            int bestDelta = 0;
            foreach (RoomType type in types.resources)
            {
                if (type == types.Neutral)
                    continue;
                if (type.primary_constraint != null && !type.primary_constraint.isSatisfied(room))
                    continue;

                int lo = 1;
                int hi = VanillaMaxRoomSize;
                bool satisfied = true;
                if (type.additional_constraints != null)
                {
                    foreach (var constraint in type.additional_constraints)
                    {
                        if (MaxSizeConstraints.TryGetValue(constraint, out int max))
                            hi = Math.Min(hi, max);
                        else if (MinSizeConstraints.TryGetValue(constraint, out int min))
                            lo = Math.Max(lo, min);
                        else if (!constraint.isSatisfied(room))
                        {
                            satisfied = false;
                            break;
                        }
                    }
                }
                if (!satisfied || lo > hi)
                    continue;

                int delta = Math.Min(Math.Max(cells, lo), hi) - cells;
                if (target == null || Better(type, delta, target, bestDelta))
                {
                    target = type;
                    bestDelta = delta;
                }
            }
            return bestDelta;
        }

        private static bool Better(RoomType a, int deltaA, RoomType b, int deltaB)
        {
            if (b.upgrade_paths != null && Array.IndexOf(b.upgrade_paths, a) >= 0)
                return true;
            if (a.upgrade_paths != null && Array.IndexOf(a.upgrade_paths, b) >= 0)
                return false;
            if (a.priority != b.priority)
                return a.priority > b.priority;
            return Math.Abs(deltaA) < Math.Abs(deltaB);
        }

        public static IEnumerable<CodeInstruction> ReplaceNumCells(IEnumerable<CodeInstruction> instructions) =>
            Replace(instructions, EffectiveGetter);

        public static IEnumerable<CodeInstruction> ReplaceNumCellsForContents(IEnumerable<CodeInstruction> instructions) =>
            Replace(instructions, ContentsGetter);

        private static IEnumerable<CodeInstruction> Replace(IEnumerable<CodeInstruction> instructions, MethodInfo replacement)
        {
            foreach (var ins in instructions)
            {
                if ((ins.opcode == OpCodes.Callvirt || ins.opcode == OpCodes.Call) && ins.operand is MethodInfo m && m == NumCellsGetter)
                    yield return new CodeInstruction(OpCodes.Call, replacement).WithLabels(ins.labels).WithBlocks(ins.blocks);
                else
                    yield return ins;
            }
        }
    }
}
