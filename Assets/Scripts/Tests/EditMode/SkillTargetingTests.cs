using NUnit.Framework;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using static TBR.Tests.TestData;

namespace TBR.Tests
{
    public class SkillTargetingTests
    {
        [Test]
        public void 근접은_옆칸의_유닛만_대상()
        {
            var state = Battle(
                "...",
                "...",
                "...");
            var knight = Spawn(state, Team.Player, 1, 1, Bash);
            Spawn(state, Team.Enemy, 1, 2);
            Spawn(state, Team.Player, 0, 1);   // 아군도 칠 수 있다
            Spawn(state, Team.Enemy, 2, 2);    // 대각선은 안 됨

            var targets = state.GetSkillTargets(knight);

            Assert.AreEqual(2, targets.Count);
            Assert.IsTrue(targets.Contains(new GridPos(1, 2)));
            Assert.IsTrue(targets.Contains(new GridPos(0, 1)));
        }

        [Test]
        public void 화살은_처음_만나는_유닛만_맞힌다()
        {
            var state = Battle("......");
            var archer = Spawn(state, Team.Player, 0, 0, Arrow);
            Spawn(state, Team.Enemy, 3, 0);
            Spawn(state, Team.Enemy, 5, 0);

            var targets = state.GetSkillTargets(archer);

            Assert.AreEqual(1, targets.Count);
            Assert.IsTrue(targets.Contains(new GridPos(3, 0)));
        }

        [Test]
        public void 화살은_벽에_막히고_바로_옆은_쏠_수_없다()
        {
            var state = Battle(
                "..#..",
                ".....");
            var archer = Spawn(state, Team.Player, 0, 0, Arrow);
            Spawn(state, Team.Enemy, 1, 0);   // 바로 옆 → 그 방향 막힘
            var archer2 = Spawn(state, Team.Player, 0, 1, Arrow);
            Spawn(state, Team.Enemy, 4, 1);   // 벽 너머

            Assert.AreEqual(0, state.GetSkillTargets(archer).Count);
            Assert.AreEqual(0, state.GetSkillTargets(archer2).Count);
        }

        [Test]
        public void 충격파는_장애물을_넘어_사거리_안의_직선_칸을_모두_지정()
        {
            var state = Battle(".#.....");
            var mage = Spawn(state, Team.Player, 0, 0, Shockwave);

            var targets = state.GetSkillTargets(mage);

            // (2,0) (3,0) (4,0) → 3칸. 위아래는 맵 밖
            Assert.AreEqual(3, targets.Count);
            Assert.IsTrue(targets.Contains(new GridPos(2, 0)));
            Assert.IsTrue(targets.Contains(new GridPos(4, 0)));
            Assert.IsFalse(targets.Contains(new GridPos(5, 0)));
        }

        [Test]
        public void 스킬이_없으면_공격_불가()
        {
            var state = Battle("..");
            var unit = Spawn(state, Team.Player, 0, 0);
            Spawn(state, Team.Enemy, 1, 0);

            Assert.IsFalse(state.CanAct(unit));
            Assert.AreEqual(0, state.GetSkillTargets(unit).Count);
        }
    }
}
