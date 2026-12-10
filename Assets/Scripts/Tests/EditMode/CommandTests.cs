using NUnit.Framework;
using TBR.Logic.Battle;
using TBR.Logic.Commands;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using static TBR.Tests.TestData;

namespace TBR.Tests
{
    public class CommandTests
    {
        [Test]
        public void 이동을_되돌리면_위치와_점유와_이동_가능_상태가_원래대로()
        {
            var state = Battle(".....");
            var knight = Spawn(state, Team.Player, 0, 0, Bash, move: 3);
            var history = new CommandHistory();

            Assert.IsTrue(history.Run(state, new MoveCommand(knight, new GridPos(3, 0))));
            history.Undo(state);

            Assert.AreEqual(new GridPos(0, 0), knight.Pos);
            Assert.AreSame(knight, state.GetUnitAt(new GridPos(0, 0)));
            Assert.IsNull(state.GetUnitAt(new GridPos(3, 0)));
            Assert.IsTrue(state.CanMove(knight));
            Assert.IsFalse(history.CanUndo);
        }

        [Test]
        public void 여러_이동은_최근_것부터_되돌린다()
        {
            // B가 A의 원래 자리로 들어가도, 최근 것(B)부터 되돌리므로 꼬이지 않는다
            var state = Battle("....");
            var a = Spawn(state, Team.Player, 0, 0, move: 3);
            var b = Spawn(state, Team.Player, 1, 0, move: 3);
            var history = new CommandHistory();

            history.Run(state, new MoveCommand(a, new GridPos(3, 0)));   // A는 B를 지나 (3,0)으로
            history.Run(state, new MoveCommand(b, new GridPos(0, 0)));   // B가 A의 원래 자리로

            history.Undo(state);
            Assert.AreEqual(new GridPos(1, 0), b.Pos);
            history.Undo(state);
            Assert.AreEqual(new GridPos(0, 0), a.Pos);
        }

        [Test]
        public void 공격하면_그_전_이동_기록이_확정된다()
        {
            var state = Battle(".....");
            var knight = Spawn(state, Team.Player, 0, 0, Bash, move: 3);
            Spawn(state, Team.Enemy, 3, 0, hp: 9);
            var history = new CommandHistory();

            history.Run(state, new MoveCommand(knight, new GridPos(2, 0)));
            Assert.IsTrue(history.CanUndo);

            Assert.IsTrue(history.Run(state, new SkillCommand(knight, new GridPos(3, 0))));

            Assert.IsFalse(history.CanUndo);
            Assert.IsNull(history.Undo(state));
            Assert.AreEqual(new GridPos(2, 0), knight.Pos);
        }

        [Test]
        public void 실패한_행동은_기록되지_않는다()
        {
            var state = Battle("......");
            var knight = Spawn(state, Team.Player, 0, 0, Bash, move: 2);
            var history = new CommandHistory();

            Assert.IsFalse(history.Run(state, new MoveCommand(knight, new GridPos(5, 0))), "이동력 초과");
            Assert.IsFalse(history.Run(state, new SkillCommand(knight, new GridPos(1, 0))), "대상 없음");
            Assert.IsFalse(history.CanUndo);
        }

        [Test]
        public void 되돌리면_이벤트가_발생하고_다시_이동할_수_있다()
        {
            var state = Battle("....");
            var knight = Spawn(state, Team.Player, 0, 0, move: 3);
            var history = new CommandHistory();
            GridPos? undoneTo = null;
            state.UnitMoveUndone += (u, origin) => undoneTo = origin;

            history.Run(state, new MoveCommand(knight, new GridPos(2, 0)));
            history.Undo(state);

            Assert.AreEqual(new GridPos(0, 0), undoneTo);
            Assert.IsTrue(history.Run(state, new MoveCommand(knight, new GridPos(3, 0))), "되돌린 뒤 다른 곳으로 다시 이동");
        }

        [Test]
        public void 이동_후_되돌리면_적의_예고_위치도_원래대로()
        {
            // 적 예고는 적 위치 기준이라 아군 이동을 되돌려도 영향이 없어야 하고,
            // 아군이 예고 칸을 벗어났다가 되돌아오면 다시 맞는 위치가 된다
            var state = Battle("....");
            var player = Spawn(state, Team.Player, 1, 0, move: 2);
            var slime = Spawn(state, Team.Enemy, 0, 0, Tackle);
            state.SetIntent(slime, GridPos.Right);
            var history = new CommandHistory();

            history.Run(state, new MoveCommand(player, new GridPos(3, 0)));
            history.Undo(state);
            state.ResolveIntents();

            Assert.AreEqual(player.MaxHp - 1, player.Hp);
        }
    }
}
