using System;
using System.Collections.Generic;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Battle
{
    /// <summary>
    /// 전투 한 판의 전체 상태(격자 + 유닛). 상태 변경은 모두 이 클래스를 통하고,
    /// 바뀔 때마다 이벤트를 발생시켜 View가 따라 그리게 한다.
    /// </summary>
    public sealed class BattleState
    {
        private readonly List<Unit> units = new List<Unit>();
        private readonly Dictionary<GridPos, Unit> occupancy = new Dictionary<GridPos, Unit>();
        private int nextUnitId = 1;

        public BattleGrid Grid { get; }
        public IReadOnlyList<Unit> Units => units;

        public event Action<Unit> UnitAdded;

        /// <summary>유닛이 이동했을 때. 경로는 출발 칸 제외, 도착 칸 포함.</summary>
        public event Action<Unit, IReadOnlyList<GridPos>> UnitMoved;

        public BattleState(BattleGrid grid)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
        }

        public Unit SpawnUnit(string name, Team team, int maxHp, int moveRange, GridPos pos)
        {
            if (!Grid.InBounds(pos))
                throw new InvalidOperationException($"{name}: {pos}는 격자 밖입니다.");
            if (!Grid.GetTile(pos).IsWalkable)
                throw new InvalidOperationException($"{name}: {pos}는 설 수 없는 칸입니다.");
            if (occupancy.ContainsKey(pos))
                throw new InvalidOperationException($"{name}: {pos}에 이미 유닛이 있습니다.");

            var unit = new Unit(nextUnitId++, name, team, maxHp, moveRange, pos);
            units.Add(unit);
            occupancy[pos] = unit;
            UnitAdded?.Invoke(unit);
            return unit;
        }

        public Unit GetUnitAt(GridPos pos)
        {
            return occupancy.TryGetValue(pos, out Unit unit) ? unit : null;
        }

        public bool IsOccupied(GridPos pos) => occupancy.ContainsKey(pos);

        public MoveRange GetMoveRange(Unit unit) => MoveRange.Calculate(this, unit);

        public bool CanMove(Unit unit) => unit.IsAlive && !unit.HasMoved;

        /// <summary>규칙상 가능한 이동이면 실행하고 true. 불가능하면 아무것도 바꾸지 않고 false.</summary>
        public bool TryMove(Unit unit, GridPos destination)
        {
            if (!CanMove(unit))
                return false;

            MoveRange range = GetMoveRange(unit);
            if (!range.CanReach(destination))
                return false;

            IReadOnlyList<GridPos> path = range.GetPath(destination);

            occupancy.Remove(unit.Pos);
            unit.Pos = destination;
            occupancy[destination] = unit;
            unit.HasMoved = true;

            UnitMoved?.Invoke(unit, path);
            return true;
        }

        internal void ResetTurnFlags(Team team)
        {
            foreach (Unit unit in units)
                if (unit.Team == team)
                    unit.HasMoved = false;
        }
    }
}
