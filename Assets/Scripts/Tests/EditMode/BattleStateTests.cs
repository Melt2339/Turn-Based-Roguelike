using System;
using NUnit.Framework;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Tests
{
    public class BattleStateTests
    {
        private static BattleState Make(params string[] rows) => new BattleState(BattleGrid.FromRows(rows));

        [Test]
        public void 설_수_없는_칸이나_겹치는_칸에는_배치_불가()
        {
            var state = Make(".#_.");
            state.SpawnUnit("A", Team.Player, 1, 1, new GridPos(0, 0));

            Assert.Throws<InvalidOperationException>(() => state.SpawnUnit("B", Team.Player, 1, 1, new GridPos(0, 0)));
            Assert.Throws<InvalidOperationException>(() => state.SpawnUnit("B", Team.Player, 1, 1, new GridPos(1, 0)));
            Assert.Throws<InvalidOperationException>(() => state.SpawnUnit("B", Team.Player, 1, 1, new GridPos(2, 0)));
            Assert.Throws<InvalidOperationException>(() => state.SpawnUnit("B", Team.Player, 1, 1, new GridPos(9, 0)));
        }

        [Test]
        public void 이동하면_위치와_점유가_바뀌고_이벤트가_발생()
        {
            var state = Make("....");
            Unit unit = state.SpawnUnit("A", Team.Player, 1, 3, new GridPos(0, 0));
            int pathLength = -1;
            state.UnitMoved += (u, path) => pathLength = path.Count;

            Assert.IsTrue(state.TryMove(unit, new GridPos(3, 0)));

            Assert.AreEqual(new GridPos(3, 0), unit.Pos);
            Assert.IsNull(state.GetUnitAt(new GridPos(0, 0)));
            Assert.AreSame(unit, state.GetUnitAt(new GridPos(3, 0)));
            Assert.IsTrue(unit.HasMoved);
            Assert.AreEqual(3, pathLength);
        }

        [Test]
        public void 범위_밖이나_이미_이동한_유닛은_이동_실패하고_상태가_그대로()
        {
            var state = Make(".....");
            Unit unit = state.SpawnUnit("A", Team.Player, 1, 2, new GridPos(0, 0));

            Assert.IsFalse(state.TryMove(unit, new GridPos(4, 0)), "이동력 초과");
            Assert.AreEqual(new GridPos(0, 0), unit.Pos);
            Assert.IsFalse(unit.HasMoved);

            Assert.IsTrue(state.TryMove(unit, new GridPos(1, 0)));
            Assert.IsFalse(state.TryMove(unit, new GridPos(2, 0)), "한 턴에 한 번만 이동");
            Assert.AreEqual(new GridPos(1, 0), unit.Pos);
        }
    }
}
