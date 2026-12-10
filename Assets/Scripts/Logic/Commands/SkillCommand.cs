using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Commands
{
    /// <summary>
    /// 스킬 사용. 되돌릴 수 없다. 결과는 미리보기로 이미 확인할 수 있으므로,
    /// 취소를 허용하면 "일단 쳐 보고 취소"가 되어 판단의 무게가 사라진다.
    /// </summary>
    public sealed class SkillCommand : IBattleCommand
    {
        public Unit Unit { get; }
        public GridPos Target { get; }

        public bool IsUndoable => false;

        public SkillCommand(Unit unit, GridPos target)
        {
            Unit = unit;
            Target = target;
        }

        public bool Execute(BattleState state) => state.TryUseSkill(Unit, Target);

        public void Undo(BattleState state)
        {
            throw new System.InvalidOperationException("스킬 사용은 되돌릴 수 없습니다.");
        }
    }
}
