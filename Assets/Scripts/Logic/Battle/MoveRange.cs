using System.Collections.Generic;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Battle
{
    /// <summary>
    /// 유닛이 이번 턴에 이동할 수 있는 칸과 경로. BFS(너비 우선 탐색)로 계산한다.
    /// 칸마다 이동 비용이 1로 같으므로 BFS가 곧 최단 경로다.
    /// 규칙: 벽/낭떠러지는 통과 불가, 아군은 통과 가능하지만 멈출 수 없음, 적은 통과 불가.
    /// </summary>
    public sealed class MoveRange
    {
        private readonly Dictionary<GridPos, GridPos> cameFrom = new Dictionary<GridPos, GridPos>();
        private readonly Dictionary<GridPos, int> costs = new Dictionary<GridPos, int>();
        private readonly HashSet<GridPos> destinations = new HashSet<GridPos>();

        public GridPos Origin { get; }
        public IReadOnlyCollection<GridPos> Destinations => destinations;

        private MoveRange(GridPos origin)
        {
            Origin = origin;
        }

        public bool CanReach(GridPos pos) => destinations.Contains(pos);

        public int CostTo(GridPos pos) => costs.TryGetValue(pos, out int cost) ? cost : -1;

        /// <summary>출발 칸을 제외하고 도착 칸을 포함한 경로. 도달할 수 없으면 빈 목록.</summary>
        public IReadOnlyList<GridPos> GetPath(GridPos destination)
        {
            var path = new List<GridPos>();
            if (!CanReach(destination))
                return path;

            GridPos current = destination;
            while (current != Origin)
            {
                path.Add(current);
                current = cameFrom[current];
            }

            path.Reverse();
            return path;
        }

        public static MoveRange Calculate(BattleState state, Unit unit)
        {
            var range = new MoveRange(unit.Pos);
            range.costs[unit.Pos] = 0;

            var queue = new Queue<GridPos>();
            queue.Enqueue(unit.Pos);

            while (queue.Count > 0)
            {
                GridPos current = queue.Dequeue();
                int nextCost = range.costs[current] + 1;
                if (nextCost > unit.MoveRange)
                    continue;

                foreach (GridPos next in state.Grid.GetNeighbors(current))
                {
                    if (range.costs.ContainsKey(next))
                        continue;
                    if (!state.Grid.GetTile(next).IsWalkable)
                        continue;

                    Unit occupant = state.GetUnitAt(next);
                    if (occupant != null && occupant.Team != unit.Team)
                        continue;

                    range.costs[next] = nextCost;
                    range.cameFrom[next] = current;
                    queue.Enqueue(next);

                    if (occupant == null)
                        range.destinations.Add(next);
                }
            }

            return range;
        }
    }
}
