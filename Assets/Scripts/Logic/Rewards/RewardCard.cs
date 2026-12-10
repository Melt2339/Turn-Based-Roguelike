using System;
using System.Collections.Generic;
using System.Linq;
using TBR.Logic.Run;

namespace TBR.Logic.Rewards
{
    public enum CardRarity
    {
        Common,
        Rare,
        Legendary
    }

    /// <summary>
    /// 전투 후 보상 카드. 대가가 없으면 "안전 카드", 있으면 "위험 카드".
    /// 등급이 높을수록 이득도 대가도 크게 설계한다.
    /// </summary>
    public sealed class RewardCard
    {
        public string Name { get; }
        public CardRarity Rarity { get; }
        public IReadOnlyList<RunEffect> Benefits { get; }
        public IReadOnlyList<RunEffect> Costs { get; }

        public bool IsSafe => Costs.Count == 0;

        public RewardCard(string name, CardRarity rarity, IEnumerable<RunEffect> benefits, IEnumerable<RunEffect> costs)
        {
            Name = name;
            Rarity = rarity;
            Benefits = benefits?.ToList() ?? new List<RunEffect>();
            Costs = costs?.ToList() ?? new List<RunEffect>();
            if (Benefits.Count == 0)
                throw new ArgumentException($"{name}: 이득이 없는 카드입니다.", nameof(benefits));
        }
    }

    /// <summary>보상 카드 뽑기: 위험 카드 N장 + 안전 카드 M장, 중복 없이, 등급 가중치로.</summary>
    public static class CardOffer
    {
        public const int RiskyCount = 2;
        public const int SafeCount = 1;

        public static int Weight(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Common: return 60;
                case CardRarity.Rare: return 30;
                case CardRarity.Legendary: return 10;
                default: return 0;
            }
        }

        /// <summary>위험 카드가 앞, 안전 카드가 뒤. 카드가 모자라면 있는 만큼만 낸다.</summary>
        public static List<RewardCard> Draw(IReadOnlyList<RewardCard> pool, GameRandom rng, int risky = RiskyCount, int safe = SafeCount)
        {
            var result = new List<RewardCard>();
            result.AddRange(DrawFrom(pool.Where(c => !c.IsSafe).ToList(), rng, risky));
            result.AddRange(DrawFrom(pool.Where(c => c.IsSafe).ToList(), rng, safe));
            return result;
        }

        private static IEnumerable<RewardCard> DrawFrom(List<RewardCard> candidates, GameRandom rng, int count)
        {
            for (int i = 0; i < count && candidates.Count > 0; i++)
            {
                int total = candidates.Sum(c => Weight(c.Rarity));
                int roll = rng.Next(total);
                int index = 0;
                while (roll >= Weight(candidates[index].Rarity))
                {
                    roll -= Weight(candidates[index].Rarity);
                    index++;
                }

                yield return candidates[index];
                candidates.RemoveAt(index);
            }
        }
    }
}
