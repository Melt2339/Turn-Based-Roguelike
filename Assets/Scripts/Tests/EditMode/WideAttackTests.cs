using System.Linq;
using NUnit.Framework;
using TBR.Logic.AI;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using static TBR.Tests.TestData;

namespace TBR.Tests
{
    /// <summary>6-4b-2: 넓은 범위 공격 (휩쓸기·관통 광선).</summary>
    public class WideAttackTests
    {
        private static readonly SkillData Sweep = new SkillData("휩쓸기", SkillShape.Sweep, 3, 1, 1);
        private static readonly SkillData Beam = new SkillData("관통 광선", SkillShape.Beam, 2, 1, 6);

        private static BattleState Field() => Battle(
            ".....",
            ".....",
            ".....");

        [Test]
        public void 휩쓸기는_앞_칸과_양옆을_때리고_모두_공격_방향으로_밀어낸다()
        {
            BattleState state = Field();
            Unit golem = Spawn(state, Team.Enemy, 2, 0, Sweep, move: 0);
            Unit left = Spawn(state, Team.Player, 1, 1, hp: 9);
            Unit right = Spawn(state, Team.Player, 3, 1, hp: 9);
            Unit outside = Spawn(state, Team.Player, 0, 1, hp: 9);
            state.SetIntent(golem, GridPos.Up);

            state.ResolveIntents();

            Assert.AreEqual(9 - Sweep.Damage, left.Hp);
            Assert.AreEqual(9 - Sweep.Damage, right.Hp);
            Assert.AreEqual(new GridPos(1, 2), left.Pos);
            Assert.AreEqual(new GridPos(3, 2), right.Pos);
            Assert.AreEqual(9, outside.Hp, "범위 밖은 맞지 않는다");
        }

        [Test]
        public void 광선은_유닛을_꿰뚫고_벽에서_멈추며_밀지_않는다()
        {
            var state = Battle("....#.");
            Unit wisp = Spawn(state, Team.Enemy, 0, 0, Beam, move: 0);
            Unit first = Spawn(state, Team.Player, 1, 0, hp: 9);
            Unit second = Spawn(state, Team.Player, 2, 0, hp: 9);
            Unit behindWall = Spawn(state, Team.Player, 5, 0, hp: 9);
            state.SetIntent(wisp, GridPos.Right);

            state.ResolveIntents();

            Assert.AreEqual(9 - Beam.Damage, first.Hp);
            Assert.AreEqual(9 - Beam.Damage, second.Hp);
            Assert.AreEqual(new GridPos(1, 0), first.Pos, "광선은 밀지 않는다");
            Assert.AreEqual(9, behindWall.Hp, "벽 너머는 안전");
        }

        [Test]
        public void 넓은_공격의_예고_칸은_범위_전체다()
        {
            var state = Battle("......", "....#."); // 위 줄(y=1)은 뻥 뚫려 있고, 아래 줄(y=0)에 벽
            Unit golem = Spawn(state, Team.Enemy, 1, 0, Sweep, move: 0);
            Unit wisp = Spawn(state, Team.Enemy, 0, 1, Beam, move: 0);
            state.SetIntent(golem, GridPos.Right);
            state.SetIntent(wisp, GridPos.Right);

            CollectionAssert.AreEquivalent(
                new[] { new GridPos(2, 0), new GridPos(2, 1) }, // 아래쪽 옆칸은 맵 밖
                state.GetIntent(golem).GetDangerTiles(state));
            CollectionAssert.AreEqual(
                Enumerable.Range(1, 5).Select(x => new GridPos(x, 1)),
                state.GetIntent(wisp).GetDangerTiles(state));
        }

        [Test]
        public void AI는_휩쓸기로_가장_많은_대상을_맞히는_방향을_고른다()
        {
            // 골렘(2,0): 위로 휩쓸면 (1,1)·(3,1) 둘, 왼쪽·오른쪽은 하나씩
            BattleState state = Field();
            Unit golem = Spawn(state, Team.Enemy, 2, 0, Sweep, move: 0);
            Spawn(state, Team.Player, 1, 1, hp: 9);
            Spawn(state, Team.Player, 3, 1, hp: 9);

            EnemyAI.PlanTurn(state, allowMove: false);

            Assert.AreEqual(GridPos.Up, state.GetIntent(golem).Direction);
        }

        [Test]
        public void AI는_광선이_자기편만_맞는_방향은_고르지_않는다()
        {
            // 정령(0,0): 오른쪽 줄에는 자기편만, 위쪽 줄에는 플레이어
            BattleState state = Field();
            Unit wisp = Spawn(state, Team.Enemy, 0, 0, Beam, move: 0);
            Spawn(state, Team.Enemy, 2, 0, hp: 9, move: 0);
            Spawn(state, Team.Player, 0, 2, hp: 9);

            EnemyAI.PlanTurn(state, allowMove: false);

            Assert.AreEqual(GridPos.Up, state.GetIntent(wisp).Direction);
        }

        [Test]
        public void 플레이어가_쓸_때는_범위에_누군가_있는_방향만_고를_수_있다()
        {
            BattleState state = Field();
            Unit golem = Spawn(state, Team.Player, 2, 0, Sweep);
            Spawn(state, Team.Enemy, 3, 1, hp: 9);

            var targets = SkillTargeting.GetTargets(state, golem, Sweep);

            // 위로 휩쓸면 (3,1)이 옆칸이라 맞고, 오른쪽으로 휩쓸면 (3,1)이 옆칸이라 맞는다
            CollectionAssert.AreEquivalent(new[] { new GridPos(2, 1), new GridPos(3, 0) }, targets);
        }
    }
}
