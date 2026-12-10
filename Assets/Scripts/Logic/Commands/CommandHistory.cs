using System;
using System.Collections.Generic;
using TBR.Logic.Battle;

namespace TBR.Logic.Commands
{
    /// <summary>
    /// 실행한 행동 기록. 되돌릴 수 있는 행동만 쌓고, 가장 최근 것부터 되돌린다.
    /// 되돌릴 수 없는 행동(공격)을 실행하면 기록 전체가 확정(삭제)된다.
    ///
    /// 공격 후에도 이전 이동을 되돌릴 수 있게 하면, 공격으로 밀려난 유닛이 원래 자리를 차지해
    /// 되돌릴 곳이 없어지는 등 상태가 꼬인다. 공격 시점에 확정하면 이런 경우가 생기지 않는다.
    /// </summary>
    public sealed class CommandHistory
    {
        private readonly Stack<IBattleCommand> undoStack = new Stack<IBattleCommand>();

        public bool CanUndo => undoStack.Count > 0;
        public int Count => undoStack.Count;

        /// <summary>기록이 바뀌었을 때 (UI 갱신용).</summary>
        public event Action Changed;

        public bool Run(BattleState state, IBattleCommand command)
        {
            if (!command.Execute(state))
                return false;

            if (command.IsUndoable)
                undoStack.Push(command);
            else
                undoStack.Clear();

            Changed?.Invoke();
            return true;
        }

        /// <summary>가장 최근 행동을 되돌리고 그 행동을 반환. 되돌릴 것이 없으면 null.</summary>
        public IBattleCommand Undo(BattleState state)
        {
            if (undoStack.Count == 0)
                return null;

            IBattleCommand command = undoStack.Pop();
            command.Undo(state);
            Changed?.Invoke();
            return command;
        }

        /// <summary>턴이 끝나거나 전투가 끝날 때 호출.</summary>
        public void Clear()
        {
            if (undoStack.Count == 0) return;
            undoStack.Clear();
            Changed?.Invoke();
        }
    }
}
