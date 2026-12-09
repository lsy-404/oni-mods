using System.Collections.Generic;

namespace FlydoUpgrades
{
    internal interface IChargeStation
    {
        int World { get; }

        int Cell { get; }

        bool CanServe { get; }

        bool Covers(int cell);
    }

    // Asks for a Move To errand that carries a depleted Flydo to a station able to refill it.
    public sealed class FlydoRescueMonitor : GameStateMachine<FlydoRescueMonitor, FlydoRescueMonitor.Instance, IStateMachineTarget, FlydoRescueMonitor.Def>
    {
        public class Def : BaseDef
        {
            internal FlydoBase Kind;
        }

        public new class Instance : GameInstance
        {
            private readonly KPrefabID prefabId;
            private readonly Movable movable;
            private bool requested;
            private bool declined;

            public Instance(IStateMachineTarget master, Def def)
                : base(master, def)
            {
                prefabId = GetComponent<KPrefabID>();
                movable = GetComponent<Movable>();
            }

            private IEnumerable<IChargeStation> Stations()
            {
                switch (def.Kind)
                {
                    case FlydoBase.Fuel:
                        foreach (RefuelStation station in RefuelStation.All)
                            yield return station;
                        break;
                    case FlydoBase.Radbolt:
                        foreach (RadboltStation station in RadboltStation.All)
                            yield return station;
                        break;
                    default:
                        foreach (PowerBankStation station in PowerBankStation.All)
                            yield return station;
                        break;
                }
            }

            private static int Distance(int a, int b)
            {
                Grid.CellToXY(a, out int ax, out int ay);
                Grid.CellToXY(b, out int bx, out int by);
                return System.Math.Abs(ax - bx) + System.Math.Abs(ay - by);
            }

            internal void Update()
            {
                if (prefabId.HasTag(GameTags.Stored))
                    return;
                if (!prefabId.HasTag(GameTags.Robots.Behaviours.NoElectroBank))
                {
                    requested = false;
                    declined = false;
                    return;
                }
                int cell = Grid.PosToCell(master.gameObject);
                int world = master.gameObject.GetMyWorldId();
                IChargeStation best = null;
                int bestDistance = int.MaxValue;
                bool docked = false;
                bool targetValid = false;
                int proxyCell = movable.IsMarkedForMove && movable.StorageProxy != null ? Grid.PosToCell(movable.StorageProxy) : Grid.InvalidCell;
                MinionGroupProber prober = MinionGroupProber.Get();
                foreach (IChargeStation station in Stations())
                {
                    if (!station.CanServe || station.World != world)
                        continue;
                    if (station.Covers(cell))
                        docked = true;
                    if (station.Cell == proxyCell)
                        targetValid = true;
                    int distance = Distance(cell, station.Cell);
                    if (distance < bestDistance && prober.IsReachable(station.Cell, OffsetGroups.Standard))
                    {
                        best = station;
                        bestDistance = distance;
                    }
                }
                if (docked)
                {
                    requested = false;
                    return;
                }
                if (movable.IsMarkedForMove)
                {
                    if (!requested || targetValid)
                        return;
                    requested = false;
                    movable.OnClickCancel();
                }
                else if (requested)
                {
                    // The errand vanished without us cancelling it, so the player cancelled it.
                    requested = false;
                    declined = true;
                }
                if (declined || best == null || !prober.IsReachable(cell, OffsetGroups.Standard))
                    return;
                movable.MoveToLocation(best.Cell);
                requested = true;
            }
        }

        public State watching;

        public override void InitializeStates(out BaseState default_state)
        {
            default_state = watching;
            serializable = SerializeType.Never;
            watching.Update("CarryToStation", (smi, dt) => smi.Update(), UpdateRate.SIM_4000ms);
        }

        internal static bool Covers(int origin, IReadOnlyList<CellOffset> offsets, int cell)
        {
            for (int i = 0; i < offsets.Count; i++)
                if (Grid.OffsetCell(origin, offsets[i]) == cell)
                    return true;
            return false;
        }
    }
}
