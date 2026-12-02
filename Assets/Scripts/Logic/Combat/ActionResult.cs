using System.Collections.Generic;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Combat
{
    /// <summary>스킬 사용 한 번의 결과. View는 Events를 순서대로 재생한다.</summary>
    public sealed class ActionResult
    {
        public Unit Attacker { get; }
        public SkillData Skill { get; }
        public GridPos Target { get; }
        public IReadOnlyList<CombatEvent> Events { get; }

        public ActionResult(Unit attacker, SkillData skill, GridPos target, IReadOnlyList<CombatEvent> events)
        {
            Attacker = attacker;
            Skill = skill;
            Target = target;
            Events = events;
        }
    }
}
