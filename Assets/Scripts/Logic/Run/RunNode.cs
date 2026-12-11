using System;
using System.Collections.Generic;
using System.Linq;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Run
{
    public enum RunNodeType
    {
        Battle,
        Rest
    }

    /// <summary>적 배치 하나.</summary>
    public sealed class UnitPlacement
    {
        public UnitData Data { get; }
        public GridPos Pos { get; }

        public UnitPlacement(UnitData data, GridPos pos)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            Pos = pos;
        }
    }

    /// <summary>
    /// 전투 하나의 구성: 맵, 아군 시작 위치, 적 배치, 승리 조건, 건물, 중요 인물, 증원.
    /// 증원의 UnitData는 기본 수치이며, 카드 효과(적 강화)는 RunState가 전투를 만들 때 적용한다.
    /// </summary>
    public sealed class BattleSetup
    {
        public IReadOnlyList<string> MapRows { get; }
        public IReadOnlyList<GridPos> PlayerStarts { get; }
        public IReadOnlyList<UnitPlacement> Enemies { get; }
        public BattleObjective Objective { get; }
        /// <summary>건물 배치 (층수는 UnitData 체력 = RunRules.CreateBuilding).</summary>
        public IReadOnlyList<UnitPlacement> Buildings { get; }

        /// <summary>호위 전투의 중요 인물. 없으면 null.</summary>
        public UnitPlacement Vip { get; }

        public IReadOnlyList<Reinforcement> Reinforcements { get; }

        /// <summary>폭발 통 위치.</summary>
        public IReadOnlyList<GridPos> Barrels { get; }

        public IReadOnlyList<Rockfall> Rockfalls { get; }

        public BattleSetup(IReadOnlyList<string> mapRows, IReadOnlyList<GridPos> playerStarts, IReadOnlyList<UnitPlacement> enemies,
            BattleObjective objective = null, IReadOnlyList<UnitPlacement> buildings = null,
            UnitPlacement vip = null, IReadOnlyList<Reinforcement> reinforcements = null,
            IReadOnlyList<GridPos> barrels = null, IReadOnlyList<Rockfall> rockfalls = null)
        {
            MapRows = mapRows ?? throw new ArgumentNullException(nameof(mapRows));
            PlayerStarts = playerStarts ?? throw new ArgumentNullException(nameof(playerStarts));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            Objective = objective ?? BattleObjective.Eliminate();
            Buildings = buildings ?? Array.Empty<UnitPlacement>();
            Vip = vip;
            Reinforcements = reinforcements ?? Array.Empty<Reinforcement>();
            Barrels = barrels ?? Array.Empty<GridPos>();
            Rockfalls = rockfalls ?? Array.Empty<Rockfall>();

            if (Objective.Type == ObjectiveType.Eliminate && enemies.Count == 0)
                throw new ArgumentException("적 전멸 전투인데 적이 없습니다.", nameof(enemies));
            if (Objective.Type == ObjectiveType.Survive && enemies.Count == 0 && Reinforcements.Count == 0)
                throw new ArgumentException("버티기 전투인데 적도 증원도 없습니다.", nameof(enemies));
            if (Objective.Type == ObjectiveType.Escort && vip == null)
                throw new ArgumentException("호위 전투에는 중요 인물이 필요합니다.", nameof(vip));
            if (vip != null && !vip.Data.IsVip)
                throw new ArgumentException($"{vip.Data.Name}: 중요 인물 자리에는 역할이 Vip인 유닛만 둘 수 있습니다.", nameof(vip));
            if (Buildings.Any(b => !b.Data.IsBuilding))
                throw new ArgumentException("건물 자리에는 역할이 Building인 유닛만 둘 수 있습니다.", nameof(buildings));
            if (Buildings.Select(b => b.Pos).Distinct().Count() != Buildings.Count)
                throw new ArgumentException("같은 칸에 건물이 두 개 있습니다.", nameof(buildings));
        }
    }

    /// <summary>한 판을 이루는 칸 하나 (전투 또는 회복소).</summary>
    public sealed class RunNode
    {
        public RunNodeType Type { get; }

        /// <summary>전투 칸일 때만 있다.</summary>
        public BattleSetup Battle { get; }

        private RunNode(RunNodeType type, BattleSetup battle)
        {
            Type = type;
            Battle = battle;
        }

        public static RunNode ForBattle(BattleSetup setup) =>
            new RunNode(RunNodeType.Battle, setup ?? throw new ArgumentNullException(nameof(setup)));

        public static RunNode ForRest() => new RunNode(RunNodeType.Rest, null);
    }
}
