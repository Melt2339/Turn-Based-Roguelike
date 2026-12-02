using TBR.Logic.Units;
using UnityEngine;

namespace TBR.View.Data
{
    /// <summary>
    /// 유닛 종류 기획 데이터 (인스펙터에서 편집). 전투 시작 시 UnitData로 변환해서 Logic에 넘긴다.
    /// </summary>
    [CreateAssetMenu(fileName = "Unit_", menuName = "TBR/Unit Definition")]
    public class UnitDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "새 유닛";
        [SerializeField, Min(1)] private int maxHp = 2;
        [SerializeField, Min(0)] private int moveRange = 3;
        [Tooltip("비워두면 공격할 수 없는 유닛")]
        [SerializeField] private SkillDefinition skill;

        public string DisplayName => displayName;
        public SkillDefinition Skill => skill;

        public UnitData ToData()
        {
            return new UnitData(displayName, maxHp, moveRange, skill != null ? skill.ToData() : null);
        }
    }
}
