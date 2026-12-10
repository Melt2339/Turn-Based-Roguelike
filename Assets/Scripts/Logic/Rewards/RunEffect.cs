using System;
using TBR.Logic.Units;

namespace TBR.Logic.Rewards
{
    public enum EffectType
    {
        /// <summary>능력치 수정 (판이 끝날 때까지 유지).</summary>
        StatBoost,

        /// <summary>아군 전원 체력 즉시 회복 (쓰러진 아군도 일어남).</summary>
        HealAllNow,

        /// <summary>회복소 회복량 증감 (판이 끝날 때까지 유지).</summary>
        RestHealDelta,

        /// <summary>다음 전투 한 번에만 적 추가 (지연 대가).</summary>
        ExtraEnemyNextBattle,

        /// <summary>방어선 증감 (대가로 깎여도 1 밑으로는 내려가지 않는다: 카드를 골라서 바로 지는 일은 없다).</summary>
        DefenseDelta
    }

    /// <summary>카드 하나에 붙는 효과 하나. 이득과 대가 모두 이 형태로 표현한다.</summary>
    public sealed class RunEffect
    {
        public EffectType Type { get; }
        public StatModifier Modifier { get; }
        public int Amount { get; }
        public UnitData Enemy { get; }

        private RunEffect(EffectType type, StatModifier modifier, int amount, UnitData enemy)
        {
            Type = type;
            Modifier = modifier;
            Amount = amount;
            Enemy = enemy;
        }

        public static RunEffect Stat(Team team, string unitName, StatType stat, int amount) =>
            new RunEffect(EffectType.StatBoost, new StatModifier(team, unitName, stat, amount), amount, null);

        public static RunEffect HealAll(int amount) =>
            amount > 0 ? new RunEffect(EffectType.HealAllNow, null, amount, null)
                       : throw new ArgumentOutOfRangeException(nameof(amount));

        public static RunEffect RestHeal(int delta) =>
            delta != 0 ? new RunEffect(EffectType.RestHealDelta, null, delta, null)
                       : throw new ArgumentOutOfRangeException(nameof(delta));

        public static RunEffect Defense(int delta) =>
            delta != 0 ? new RunEffect(EffectType.DefenseDelta, null, delta, null)
                       : throw new ArgumentOutOfRangeException(nameof(delta));

        public static RunEffect ExtraEnemy(UnitData enemy, int count) =>
            count > 0 ? new RunEffect(EffectType.ExtraEnemyNextBattle, null, count, enemy ?? throw new ArgumentNullException(nameof(enemy)))
                      : throw new ArgumentOutOfRangeException(nameof(count));

        /// <summary>
        /// 카드에 표시할 문장. 기획자가 설명을 따로 쓰지 않고 실제 효과에서 만들기 때문에
        /// 카드 문구와 실제 수치가 어긋날 수 없다.
        /// </summary>
        public string Describe()
        {
            switch (Type)
            {
                case EffectType.StatBoost:
                    string who = Modifier.UnitName ?? (Modifier.Team == Team.Player ? "아군 전원" : "적 전원");
                    return $"{who} {StatName(Modifier.Stat)} {Signed(Amount)}";
                case EffectType.HealAllNow:
                    return $"아군 전원 체력 {Signed(Amount)} (즉시)";
                case EffectType.RestHealDelta:
                    return $"회복소 회복량 {Signed(Amount)}";
                case EffectType.ExtraEnemyNextBattle:
                    return $"다음 전투에 {Enemy.Name} {Amount}마리 추가";
                case EffectType.DefenseDelta:
                    return $"방어선 {Signed(Amount)}";
                default:
                    return Type.ToString();
            }
        }

        private static string StatName(StatType stat)
        {
            switch (stat)
            {
                case StatType.MaxHp: return "최대 체력";
                case StatType.MoveRange: return "이동력";
                case StatType.Damage: return "공격력";
                default: return stat.ToString();
            }
        }

        private static string Signed(int value) => value > 0 ? $"+{value}" : value.ToString();
    }
}
