using TBR.Logic.Battle;

namespace TBR.Logic.Commands
{
    /// <summary>
    /// 플레이어 행동 하나. 실행 방법과 (가능하면) 취소 방법을 함께 가진다. (Command 패턴)
    /// </summary>
    public interface IBattleCommand
    {
        /// <summary>취소할 수 있는 행동인가. 취소할 수 없는 행동을 실행하면 그 전 기록도 확정된다.</summary>
        bool IsUndoable { get; }

        /// <summary>규칙상 가능하면 실행하고 true. 불가능하면 아무것도 바꾸지 않고 false.</summary>
        bool Execute(BattleState state);

        /// <summary>Execute로 바뀐 것을 되돌린다. IsUndoable이 true일 때만 호출된다.</summary>
        void Undo(BattleState state);
    }
}
