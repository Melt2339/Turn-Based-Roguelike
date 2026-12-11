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

        /// <summary>
        /// 공격한 순간 공격자의 위치. 연출은 나중에 재생되는데 그사이 Logic의 공격자가 움직였을 수 있으므로 따로 남긴다.
        /// </summary>
        public GridPos From { get; }
        public IReadOnlyList<CombatEvent> Events { get; }

        public ActionResult(Unit attacker, SkillData skill, GridPos target, IReadOnlyList<CombatEvent> events)
        {
            Attacker = attacker;
            Skill = skill;
            Target = target;
            From = attacker.Pos;
            Events = events;
        }
    }
}
