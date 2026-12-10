using System;
using System.Linq;
using TBR.Logic.Rewards;
using TBR.Logic.Units;
using UnityEngine;

namespace TBR.View.Data
{
    /// <summary>
    /// 보상 카드 기획 데이터. 카드 문구는 따로 쓰지 않는다. 효과 목록에서 자동으로 만들어지므로
    /// 문구와 실제 수치가 어긋날 수 없다.
    /// </summary>
    [CreateAssetMenu(fileName = "Card_", menuName = "TBR/Reward Card")]
    public class RewardCardDefinition : ScriptableObject
    {
        [Serializable]
        public struct EffectEntry
        {
            public EffectType type;

            [Header("StatBoost")]
            public Team team;
            [Tooltip("특정 유닛에만 적용. 비우면 팀 전원")]
            public UnitDefinition unit;
            public StatType stat;

            [Header("공통")]
            [Tooltip("StatBoost: 증감량 / HealAllNow: 회복량 / RestHealDelta: 증감량 / ExtraEnemyNextBattle: 마릿수")]
            public int amount;

            [Header("ExtraEnemyNextBattle")]
            public UnitDefinition enemy;
        }

        [SerializeField] private string displayName = "새 카드";
        [SerializeField] private CardRarity rarity = CardRarity.Common;
        [SerializeField] private EffectEntry[] benefits = Array.Empty<EffectEntry>();
        [Tooltip("비워두면 안전 카드")]
        [SerializeField] private EffectEntry[] costs = Array.Empty<EffectEntry>();

        public RewardCard ToCard()
        {
            return new RewardCard(displayName, rarity,
                benefits.Select(ToEffect).ToList(),
                costs.Select(ToEffect).ToList());
        }

        private RunEffect ToEffect(EffectEntry e)
        {
            switch (e.type)
            {
                case EffectType.StatBoost:
                    return RunEffect.Stat(e.team, e.unit != null ? e.unit.DisplayName : null, e.stat, e.amount);
                case EffectType.HealAllNow:
                    return RunEffect.HealAll(e.amount);
                case EffectType.RestHealDelta:
                    return RunEffect.RestHeal(e.amount);
                case EffectType.ExtraEnemyNextBattle:
                    if (e.enemy == null)
                        throw new InvalidOperationException($"{name}: 추가할 적(Enemy)이 비어 있습니다.");
                    return RunEffect.ExtraEnemy(e.enemy.ToData(), e.amount);
                case EffectType.DefenseDelta:
                    return RunEffect.Defense(e.amount);
                default:
                    throw new InvalidOperationException($"{name}: 알 수 없는 효과 {e.type}");
            }
        }
    }
}
