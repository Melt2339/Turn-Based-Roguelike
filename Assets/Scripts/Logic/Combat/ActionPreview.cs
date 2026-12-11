using System.Collections.Generic;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Combat
{
    /// <summary>공격 미리보기에서 유닛 하나가 어떻게 되는지.</summary>
    public sealed class UnitOutcome
    {
        public int UnitId { get; }
        public Team Team { get; }
        public UnitRole Role { get; }
        public int HpBefore { get; }
        public GridPos From { get; }

        public int HpAfter { get; internal set; }
        public GridPos To { get; internal set; }
        public bool Died { get; internal set; }

        public bool Moved => From != To;
        public bool Damaged => HpAfter < HpBefore;

        internal UnitOutcome(Unit original)
        {
            UnitId = original.Id;
            Team = original.Team;
            Role = original.Role;
            HpBefore = original.Hp;
            HpAfter = original.Hp;
            From = original.Pos;
            To = original.Pos;
        }
    }

    /// <summary>
    /// 스킬을 쓰면 어떻게 될지 요약. BattleState.PreviewSkill이 복사본에서 실제로 실행해 본 결과로 만든다.
    /// </summary>
    public sealed class ActionPreview
    {
        private readonly Dictionary<int, UnitOutcome> outcomes;

        /// <summary>복사본에서 실행된 원래 결과. 이벤트 속 Unit은 복사본 객체이므로 Id로만 비교한다.</summary>
        public ActionResult Result { get; }

        /// <summary>영향을 받는 유닛들 (유닛 Id → 결과).</summary>
        public IReadOnlyDictionary<int, UnitOutcome> Outcomes => outcomes;

        private ActionPreview(ActionResult result, Dictionary<int, UnitOutcome> outcomes)
        {
            Result = result;
            this.outcomes = outcomes;
        }

        /// <summary>플레이어 쪽(아군·중요 인물·건물)이 피해를 입거나 밀리거나 죽으면 true. 보라색 경고에 쓴다.</summary>
        public bool AffectsFriendly()
        {
            foreach (UnitOutcome outcome in outcomes.Values)
                if (outcome.Team != Team.Enemy && outcome.Role != UnitRole.Barrel && (outcome.Damaged || outcome.Moved || outcome.Died))
                    return true;
            return false;
        }

        /// <summary>해당 팀 유닛이 피해를 입거나 밀리거나 죽으면 true.</summary>
        public bool AffectsTeam(Team team)
        {
            foreach (UnitOutcome outcome in outcomes.Values)
                if (outcome.Team == team && (outcome.Damaged || outcome.Moved || outcome.Died))
                    return true;
            return false;
        }

        internal static ActionPreview Build(BattleState original, ActionResult result)
        {
            var outcomes = new Dictionary<int, UnitOutcome>();

            foreach (CombatEvent e in result.Events)
            {
                if (!outcomes.TryGetValue(e.Unit.Id, out UnitOutcome outcome))
                {
                    Unit before = original.FindUnit(e.Unit.Id);
                    if (before == null) continue;
                    outcome = new UnitOutcome(before);
                    outcomes[before.Id] = outcome;
                }

                switch (e.Type)
                {
                    case CombatEventType.Damaged:
                        outcome.HpAfter = e.HpAfter;
                        break;
                    case CombatEventType.Pushed:
                    case CombatEventType.Fell:
                        outcome.To = e.To;
                        break;
                    case CombatEventType.Died:
                        outcome.Died = true;
                        outcome.HpAfter = 0;
                        break;
                }
            }

            return new ActionPreview(result, outcomes);
        }
    }
}
