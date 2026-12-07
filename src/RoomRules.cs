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

        private static int VanillaMaxRoomSize => TuningData<RoomProber.Tuning>.Get().maxRoomSize;

        public static int EffectiveNumCells(CavityInfo cavity)
        {
            int cells = cavity.NumCells;
            if (cells <= 0)
                return cells;
            return Math.Max(1, cells - RoomSpaceExpander.RoomBonus(cavity));
        }

        // Oversized cavities with a room expander still need their buildings registered so room types can be evaluated.
        public static int ContentsNumCells(CavityInfo cavity)
        {
            int cells = cavity.NumCells;
            if (cells > 0 && RoomSpaceExpander.Serves(cavity))
                return 1;
            return cells;
        }

        public static void WrapMaximumSizeConstraints()
        {
            Wrap(RoomConstraints.MAXIMUM_SIZE_64, 64);
            Wrap(RoomConstraints.MAXIMUM_SIZE_96, 96);
            Wrap(RoomConstraints.MAXIMUM_SIZE_120, 120);
        }

        private static void Wrap(RoomConstraints.Constraint constraint, int max)
        {
            MaxSizeConstraints[constraint] = max;
            constraint.room_criteria = room => EffectiveNumCells(room.cavity) <= max;
        }

        // Picks the best room type that fails only on maximum size and returns the smallest bonus that lets it form.
        public static int ComputeRoomNeed(CavityInfo cavity, out RoomType target)
        {
            target = null;
            int cells = cavity.NumCells;
            if (cells <= 0)
                return 0;

            Room room = cavity.room ?? new Room { cavity = cavity };
            Database.RoomTypes types = Db.Get().RoomTypes;
            int bestNeed = 0;
            foreach (RoomType type in types.resources)
            {
                if (type == types.Neutral)
                    continue;
                if (type.primary_constraint != null && !type.primary_constraint.isSatisfied(room))
                    continue;

                int limit = VanillaMaxRoomSize;
                bool satisfied = true;
                if (type.additional_constraints != null)
                {
                    foreach (var constraint in type.additional_constraints)
                    {
                        if (MaxSizeConstraints.TryGetValue(constraint, out int max))
                            limit = Math.Min(limit, max);
                        else if (!constraint.isSatisfied(room))
                        {
                            satisfied = false;
                            break;
                        }
                    }
                }
                if (!satisfied)
                    continue;

                int need = Math.Max(0, cells - limit);
                if (target == null || Better(type, need, target, bestNeed))
                {
                    target = type;
                    bestNeed = need;
                }
            }
            return bestNeed;
        }

        private static bool Better(RoomType a, int needA, RoomType b, int needB)
        {
            if (b.upgrade_paths != null && Array.IndexOf(b.upgrade_paths, a) >= 0)
                return true;
            if (a.upgrade_paths != null && Array.IndexOf(a.upgrade_paths, b) >= 0)
                return false;
            if (a.priority != b.priority)
                return a.priority > b.priority;
            return needA < needB;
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
