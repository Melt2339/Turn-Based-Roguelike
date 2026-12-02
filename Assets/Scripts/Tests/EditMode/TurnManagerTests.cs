using System;
using NUnit.Framework;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Tests
{
    public class TurnManagerTests
    {
        [Test]
        public void 플레이어_적_플레이어_순서로_진행하고_턴_번호가_오른다()
        {
            var turns = new TurnManager(new BattleState(new BattleGrid(3, 3)));

            turns.StartBattle();
            Assert.AreEqual(TurnPhase.Player, turns.Phase);
            Assert.AreEqual(1, turns.TurnNumber);

            turns.EndPlayerTurn();
            Assert.AreEqual(TurnPhase.Enemy, turns.Phase);
            Assert.AreEqual(1, turns.TurnNumber);

            turns.EndEnemyTurn();
            Assert.AreEqual(TurnPhase.Player, turns.Phase);
            Assert.AreEqual(2, turns.TurnNumber);
        }

        [Test]
        public void 잘못된_순서로_턴을_끝내면_예외()
        {
            var turns = new TurnManager(new BattleState(new BattleGrid(3, 3)));

            Assert.Throws<InvalidOperationException>(() => turns.EndPlayerTurn());
            turns.StartBattle();
            Assert.Throws<InvalidOperationException>(() => turns.EndEnemyTurn());
            Assert.Throws<InvalidOperationException>(() => turns.StartBattle());
        }

        [Test]
        public void 플레이어_턴이_다시_오면_이동_가능_상태로_초기화()
        {
            var state = new BattleState(BattleGrid.FromRows("...."));
            Unit unit = state.SpawnUnit("A", Team.Player, 1, 2, new GridPos(0, 0));
            var turns = new TurnManager(state);

            turns.StartBattle();
            state.TryMove(unit, new GridPos(1, 0));
            Assert.IsFalse(state.CanMove(unit));

            turns.EndPlayerTurn();
            turns.EndEnemyTurn();

            Assert.IsTrue(state.CanMove(unit));
        }
    }
}
