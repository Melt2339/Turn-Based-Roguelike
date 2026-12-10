using System.Collections.Generic;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.AI
{
    /// <summary>
    /// 적이 다음 턴에 할 공격 예고. 칸이 아니라 "방향(+거리)"으로 저장하므로,
    /// 적이 밀려나면 공격 위치도 함께 움직인다. 적이 죽으면 BattleState가 예고를 지운다.
    /// </summary>
    public sealed class EnemyIntent
    {
        public Unit Unit { get; }
        public GridPos Direction { get; }

        /// <summary>곡사 스킬의 거리. 근접·투사체는 사용하지 않는다(0).</summary>
        public int Distance { get; }

        public SkillData Skill => Unit.Skill;

        internal EnemyIntent(Unit unit, GridPos direction, int distance)
        {
            Unit = unit;
            Direction = direction;
            Distance = distance;
        }

        /// <summary>지금 상태에서 실행하면 효과가 일어날 칸.</summary>
        public GridPos? FindImpact(BattleState state) =>
            SkillTargeting.FindImpact(state, Skill, Unit.Pos, Direction, Distance, null);

        /// <summary>지금 상태 기준으로 화면에 위험 표시할 칸.</summary>
        public List<GridPos> GetDangerTiles(BattleState state) =>
            SkillTargeting.GetDangerTiles(state, Skill, Unit.Pos, Direction, Distance);

        public override string ToString() => $"{Unit.Name}#{Unit.Id} → {Direction} (거리 {Distance})";
    }
}
