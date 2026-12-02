using TBR.Logic.Combat;
using UnityEngine;

namespace TBR.View.Data
{
    /// <summary>
    /// 스킬 기획 데이터 (인스펙터에서 편집). Logic은 Unity를 모르므로 전투 시작 시 SkillData로 변환해서 넘긴다.
    /// </summary>
    [CreateAssetMenu(fileName = "Skill_", menuName = "TBR/Skill Definition")]
    public class SkillDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "새 스킬";
        [SerializeField] private SkillShape shape = SkillShape.Melee;
        [SerializeField, Min(0)] private int damage = 1;
        [SerializeField, Min(1)] private int minRange = 1;
        [SerializeField, Min(1)] private int maxRange = 1;
        [SerializeField, TextArea] private string description;

        public string DisplayName => displayName;
        public string Description => description;

        public SkillData ToData()
        {
            return new SkillData(displayName, shape, damage, minRange, Mathf.Max(minRange, maxRange));
        }

        private void OnValidate()
        {
            if (maxRange < minRange)
                maxRange = minRange;
        }
    }
}
