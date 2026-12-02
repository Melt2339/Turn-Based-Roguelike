using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Combat
{
    public enum CombatEventType
    {
        /// <summary>피해를 입음. Amount = 피해량, HpAfter = 남은 체력.</summary>
        Damaged,

        /// <summary>밀려서 From → To로 이동.</summary>
        Pushed,

        /// <summary>밀렸지만 To(벽, 맵 끝, 유닛)에 부딪혀 From에 그대로 있음.</summary>
        Bumped,

        /// <summary>To(낭떠러지)로 떨어짐.</summary>
        Fell,

        /// <summary>사망.</summary>
        Died
    }

    /// <summary>
    /// 전투 중 일어난 일 하나. Logic은 결과를 즉시 반영하고, View는 이 목록을 순서대로 재생한다.
    /// 연출 시점의 체력은 Unit.Hp(이미 최종값)가 아니라 HpAfter를 써야 한다.
    /// </summary>
    public readonly struct CombatEvent
    {
        public readonly CombatEventType Type;
        public readonly Unit Unit;
        public readonly GridPos From;
        public readonly GridPos To;
        public readonly int Amount;
        public readonly int HpAfter;

        private CombatEvent(CombatEventType type, Unit unit, GridPos from, GridPos to, int amount, int hpAfter)
        {
            Type = type;
            Unit = unit;
            From = from;
            To = to;
            Amount = amount;
            HpAfter = hpAfter;
        }

        public static CombatEvent Damaged(Unit unit, int amount, int hpAfter) =>
            new CombatEvent(CombatEventType.Damaged, unit, unit.Pos, unit.Pos, amount, hpAfter);

        public static CombatEvent Pushed(Unit unit, GridPos from, GridPos to) =>
            new CombatEvent(CombatEventType.Pushed, unit, from, to, 0, unit.Hp);

        public static CombatEvent Bumped(Unit unit, GridPos from, GridPos blockedAt) =>
            new CombatEvent(CombatEventType.Bumped, unit, from, blockedAt, 0, unit.Hp);

        public static CombatEvent Fell(Unit unit, GridPos from, GridPos to) =>
            new CombatEvent(CombatEventType.Fell, unit, from, to, 0, 0);

        public static CombatEvent Died(Unit unit) =>
            new CombatEvent(CombatEventType.Died, unit, unit.Pos, unit.Pos, 0, 0);

        public override string ToString() => $"{Type} {Unit?.Name} {From}->{To} amount={Amount} hp={HpAfter}";
    }
}
