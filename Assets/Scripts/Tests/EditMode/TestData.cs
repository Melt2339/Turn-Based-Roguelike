using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Tests
{
    /// <summary>테스트에서 공통으로 쓰는 스킬과 유닛 데이터.</summary>
    internal static class TestData
    {
        public static readonly SkillData Bash = new SkillData("방패 밀치기", SkillShape.Melee, 2, 1, 1);
        public static readonly SkillData Arrow = new SkillData("화살", SkillShape.Projectile, 1, 2, 8);
        public static readonly SkillData Shockwave = new SkillData("충격파", SkillShape.Artillery, 1, 2, 4);
        public static readonly SkillData Tackle = new SkillData("몸통 박치기", SkillShape.Melee, 1, 1, 1);
        public static readonly SkillData Sonic = new SkillData("초음파", SkillShape.Projectile, 1, 1, 8);

        public static BattleState Battle(params string[] rows) => new BattleState(BattleGrid.FromRows(rows));

        public static Unit Spawn(BattleState state, Team team, int x, int y, SkillData skill = null, int hp = 3, int move = 3)
        {
            return state.SpawnUnit(new UnitData(team == Team.Player ? "P" : "E", hp, move, skill), team, new GridPos(x, y));
        }
    }
}
