using System;
using System.Collections.Generic;
using System.Linq;
using TBR.Logic.Grid;

namespace TBR.Logic.Battle
{
    public enum ObjectiveType
    {
        /// <summary>적을 모두 쓰러뜨리면 승리.</summary>
        Eliminate,

        /// <summary>정해진 턴 수의 적 턴이 끝날 때까지 버티면 승리. 적을 다 잡아도 증원이 계속 온다.</summary>
        Survive,

        /// <summary>중요 인물이 목표 칸에 도착하면 승리.</summary>
        Escort
    }

    /// <summary>
    /// 전투 승리 조건. 패배 조건은 공통: 파티 전멸, 방어선 0, 중요 인물 사망.
    /// </summary>
    public sealed class BattleObjective
    {
        public ObjectiveType Type { get; }

        /// <summary>Survive일 때 버텨야 하는 턴 수.</summary>
        public int SurviveTurns { get; }

        /// <summary>Escort일 때 중요 인물이 도착해야 하는 칸.</summary>
        public IReadOnlyList<GridPos> GoalTiles { get; }

        private BattleObjective(ObjectiveType type, int surviveTurns, IReadOnlyList<GridPos> goalTiles)
        {
            Type = type;
            SurviveTurns = surviveTurns;
            GoalTiles = goalTiles;
        }

        public static BattleObjective Eliminate() =>
            new BattleObjective(ObjectiveType.Eliminate, 0, Array.Empty<GridPos>());

        public static BattleObjective Survive(int turns) =>
            turns > 0
                ? new BattleObjective(ObjectiveType.Survive, turns, Array.Empty<GridPos>())
                : throw new ArgumentOutOfRangeException(nameof(turns), "버틸 턴 수는 1 이상이어야 합니다.");

        public static BattleObjective Escort(IEnumerable<GridPos> goalTiles)
        {
            GridPos[] goals = goalTiles?.Distinct().ToArray() ?? Array.Empty<GridPos>();
            if (goals.Length == 0)
                throw new ArgumentException("호위 전투에는 목표 칸이 필요합니다.", nameof(goalTiles));
            return new BattleObjective(ObjectiveType.Escort, 0, goals);
        }

        public bool IsGoal(GridPos pos) => GoalTiles.Contains(pos);

        public string Describe()
        {
            switch (Type)
            {
                case ObjectiveType.Survive: return $"{SurviveTurns}턴 동안 버티기";
                case ObjectiveType.Escort: return "중요 인물을 초록 칸까지 데려가기";
                default: return "적 전멸";
            }
        }
    }
}
