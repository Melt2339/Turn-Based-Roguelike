using System;

namespace TBR.Logic.Combat
{
    /// <summary>스킬 수치. View의 SkillDefinition(ScriptableObject)에서 변환되어 들어온다.</summary>
    public sealed class SkillData
    {
        public string Name { get; }
        public SkillShape Shape { get; }
        public int Damage { get; }
        public int MinRange { get; }
        public int MaxRange { get; }

        public SkillData(string name, SkillShape shape, int damage, int minRange, int maxRange)
        {
            if (damage < 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (minRange < 1) throw new ArgumentOutOfRangeException(nameof(minRange), "최소 사거리는 1 이상");
            if (maxRange < minRange) throw new ArgumentOutOfRangeException(nameof(maxRange), "최대 사거리는 최소 사거리 이상");

            Name = name;
            Shape = shape;
            Damage = damage;
            MinRange = minRange;
            MaxRange = maxRange;
        }
    }
}
