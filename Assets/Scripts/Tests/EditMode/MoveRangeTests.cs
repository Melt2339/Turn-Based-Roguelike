using System.Linq;
using NUnit.Framework;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Tests
{
    public class MoveRangeTests
    {
        private static BattleState Make(params string[] rows) => new BattleState(BattleGrid.FromRows(rows));

        [Test]
        public void 빈_맵에서는_이동력_안의_모든_칸()
        {
            var state = Make(
                ".....",
                ".....",
                ".....",
                ".....",
                ".....");
            Unit unit = state.SpawnUnit("A", Team.Player, 1, 2, new GridPos(2, 2));

            MoveRange range = state.GetMoveRange(unit);

            // 맨해튼 거리 1~2 칸 = 4 + 8 = 12칸
            Assert.AreEqual(12, range.Destinations.Count);
            Assert.IsTrue(range.Destinations.All(p => p.ManhattanDistance(unit.Pos) <= 2));
            Assert.IsFalse(range.CanReach(unit.Pos), "제자리는 이동 대상이 아니다");
        }

        [Test]
        public void 벽은_돌아가야_한다()
        {
            // 유닛(0,0) 오른쪽이 벽 → (2,0)까지는 위로 돌아서 4칸
            var state = Make(
                "...",
                "...",
                ".#.");
            Unit unit = state.SpawnUnit("A", Team.Player, 1, 3, new GridPos(0, 0));

            MoveRange range = state.GetMoveRange(unit);

            Assert.IsFalse(range.CanReach(new GridPos(1, 0)), "벽 칸");
            Assert.IsFalse(range.CanReach(new GridPos(2, 0)), "돌아가면 4칸이라 이동력 3으로 불가");
            Assert.AreEqual(3, range.CostTo(new GridPos(2, 1)));
        }

        [Test]
        public void 낭떠러지는_건널_수_없다()
        {
            var state = Make("._.");
            Unit unit = state.SpawnUnit("A", Team.Player, 1, 5, new GridPos(0, 0));

            Assert.AreEqual(0, state.GetMoveRange(unit).Destinations.Count);
        }

        [Test]
        public void 아군은_통과하지만_그_칸에_멈출_수는_없다()
        {
            var state = Make("....");
            Unit unit = state.SpawnUnit("A", Team.Player, 1, 3, new GridPos(0, 0));
            state.SpawnUnit("B", Team.Player, 1, 3, new GridPos(1, 0));

            MoveRange range = state.GetMoveRange(unit);

            Assert.IsFalse(range.CanReach(new GridPos(1, 0)));
            Assert.IsTrue(range.CanReach(new GridPos(2, 0)));
        }

        [Test]
        public void 적은_통과할_수_없다()
        {
            var state = Make("....");
            Unit unit = state.SpawnUnit("A", Team.Player, 1, 3, new GridPos(0, 0));
            state.SpawnUnit("E", Team.Enemy, 1, 3, new GridPos(1, 0));

            Assert.AreEqual(0, state.GetMoveRange(unit).Destinations.Count);
        }

        [Test]
        public void 경로는_출발칸_제외_도착칸_포함_인접칸으로_이어진다()
        {
            var state = Make(
                "...",
                "...",
                ".#.");
            Unit unit = state.SpawnUnit("A", Team.Player, 1, 4, new GridPos(0, 0));

            var path = state.GetMoveRange(unit).GetPath(new GridPos(2, 0));

            Assert.AreEqual(4, path.Count);
            Assert.AreEqual(new GridPos(2, 0), path[path.Count - 1]);
            Assert.AreEqual(1, path[0].ManhattanDistance(unit.Pos));
            for (int i = 1; i < path.Count; i++)
                Assert.AreEqual(1, path[i].ManhattanDistance(path[i - 1]));
        }
    }
}
