using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Commands
{
    /// <summary>유닛 이동. 되돌릴 수 있다.</summary>
    public sealed class MoveCommand : IBattleCommand
    {
        public Unit Unit { get; }
        public GridPos Destination { get; }

        /// <summary>실행 전 위치. Execute가 성공한 뒤에만 의미가 있다.</summary>
        public GridPos Origin { get; private set; }

        public bool IsUndoable => true;

        public MoveCommand(Unit unit, GridPos destination)
        {
            Unit = unit;
            Destination = destination;
        }

        public bool Execute(BattleState state)
        {
            GridPos before = Unit.Pos;
            if (!state.TryMove(Unit, Destination))
                return false;

            Origin = before;
            return true;
        }

        public void Undo(BattleState state)
        {
            state.UndoMove(Unit, Origin);
        }
    }
}
