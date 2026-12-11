using System;
using TBR.Logic.Combat;

namespace TBR.Logic.Units
{
    /// <summary>유닛 종류의 기본 수치. View의 UnitDefinition(ScriptableObject)에서 변환되어 들어온다.</summary>
    public sealed class UnitData
    {
        public string Name { get; }
        public int MaxHp { get; }
        public int MoveRange { get; }

        /// <summary>없으면 공격할 수 없는 유닛.</summary>
        public SkillData Skill { get; }

        public UnitRole Role { get; }

        public bool IsBuilding => Role == UnitRole.Building;
        public bool IsVip => Role == UnitRole.Vip;
        public bool IsBarrel => Role == UnitRole.Barrel;

        public UnitData(string name, int maxHp, int moveRange, SkillData skill = null, UnitRole role = UnitRole.Normal)
        {
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (moveRange < 0) throw new ArgumentOutOfRangeException(nameof(moveRange));

            Name = name;
            MaxHp = maxHp;
            MoveRange = moveRange;
            Skill = skill;
            Role = role;
        }
    }
}
