using System;
using TBR.Logic.Combat;
using TBR.Logic.Units;
using System.Collections.Generic;

namespace TBR.Logic.Rewards
{
    public enum StatType
    {
        MaxHp,
        MoveRange,
        Damage
    }

    /// <summary>
    /// 능력치 수정 하나 (고정값). 수치가 작은 게임이라(체력 2~3, 공격력 1~2) 비율 수정은 쓰지 않는다.
    /// </summary>
    public sealed class StatModifier
    {
        public Team Team { get; }

        /// <summary>특정 유닛 이름에만 적용. null이면 그 팀 전원.</summary>
        public string UnitName { get; }

        public StatType Stat { get; }
        public int Amount { get; }

        public StatModifier(Team team, string unitName, StatType stat, int amount)
        {
            if (amount == 0) throw new ArgumentException("수정량이 0입니다.", nameof(amount));
            Team = team;
            UnitName = string.IsNullOrEmpty(unitName) ? null : unitName;
            Stat = stat;
            Amount = amount;
        }

        public bool AppliesTo(UnitData data, Team team) =>
            team == Team && (UnitName == null || UnitName == data.Name);
    }

    /// <summary>
    /// 기본 수치 + 수정자 목록 → 실제 수치. 결과는 상한·하한으로 묶어 조합이 폭주하지 않게 한다.
    /// 기본 데이터는 바꾸지 않고 항상 새 UnitData를 만든다.
    /// </summary>
    public static class StatCalculator
    {
        public const int MinHp = 1, MaxHp = 30;
        public const int MinMove = 1, MaxMove = 6;
        public const int MinDamage = 1, MaxDamage = 10;

        public static UnitData Apply(UnitData baseData, Team team, IEnumerable<StatModifier> modifiers)
        {
            int hp = baseData.MaxHp;
            int move = baseData.MoveRange;
            int damageBonus = 0;

            foreach (StatModifier mod in modifiers)
            {
                if (!mod.AppliesTo(baseData, team)) continue;
                switch (mod.Stat)
                {
                    case StatType.MaxHp: hp += mod.Amount; break;
                    case StatType.MoveRange: move += mod.Amount; break;
                    case StatType.Damage: damageBonus += mod.Amount; break;
                }
            }

            SkillData skill = baseData.Skill;
            if (skill != null && damageBonus != 0 && skill.Damage > 0)
            {
                int damage = Clamp(skill.Damage + damageBonus, MinDamage, MaxDamage);
                skill = new SkillData(skill.Name, skill.Shape, damage, skill.MinRange, skill.MaxRange);
            }

            // 이동력이 원래 0인 유닛(고정 포탑 등)은 수정자로 움직이게 만들지 않는다
            int finalMove = baseData.MoveRange == 0 ? 0 : Clamp(move, MinMove, MaxMove);

            return new UnitData(baseData.Name, Clamp(hp, MinHp, MaxHp), finalMove, skill, baseData.Role);
        }

        private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
    }
}
