using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Rewards;
using TBR.Logic.Run;
using TBR.Logic.Units;
using static TBR.Tests.TestData;

namespace TBR.Tests
{
    public class RewardTests
    {
        private static readonly UnitData Knight = new UnitData("기사", 3, 3, Bash);
        private static readonly UnitData Dummy = new UnitData("허수아비", 1, 0);
        private static readonly UnitData Slime = new UnitData("슬라임", 3, 2, Tackle);

        private static BattleSetup Setup() => new BattleSetup(
            new[] { "....", "....", "...." },
            new[] { new GridPos(0, 0) },
            new[] { new UnitPlacement(Dummy, new GridPos(2, 0)) });

        private static RewardCard Card(string name, RunEffect benefit, params RunEffect[] costs) =>
            new RewardCard(name, CardRarity.Common, new[] { benefit }, costs);

        /// <summary>기사가 허수아비를 쳐서 이긴다.</summary>
        private static void Win(RunState run)
        {
            BattleState battle = run.StartBattle();
            Unit hero = battle.Units.First(u => u.Team == Team.Player);
            battle.TryMove(hero, new GridPos(1, 0));
            battle.TryUseSkill(hero, new GridPos(2, 0));
            run.FinishBattle(battle);
        }

        private static RunState RunWith(params RewardCard[] pool) =>
            new RunState(new[] { Knight },
                new[] { RunNode.ForBattle(Setup()), RunNode.ForBattle(Setup()), RunNode.ForRest(), RunNode.ForBattle(Setup()) },
                pool, seed: 1);

        // ---------- 능력치 계산 ----------

        [Test]
        public void 능력치_수정은_해당_팀과_이름에만_적용된다()
        {
            var mods = new[]
            {
                new StatModifier(Team.Player, "기사", StatType.Damage, 1),
                new StatModifier(Team.Player, null, StatType.MoveRange, 1),
                new StatModifier(Team.Enemy, null, StatType.MaxHp, 5),
            };

            UnitData knight = StatCalculator.Apply(Knight, Team.Player, mods);
            UnitData other = StatCalculator.Apply(new UnitData("궁수", 2, 3, Arrow), Team.Player, mods);

            Assert.AreEqual(3, knight.Skill.Damage);
            Assert.AreEqual(4, knight.MoveRange);
            Assert.AreEqual(3, knight.MaxHp, "적 대상 수정은 아군에 적용되지 않는다");
            Assert.AreEqual(1, other.Skill.Damage, "이름이 다르면 공격력 수정 없음");
            Assert.AreEqual(4, other.MoveRange, "이름 없는 수정은 팀 전원");
        }

        [Test]
        public void 능력치는_상한과_하한을_넘지_않는다()
        {
            var down = Enumerable.Repeat(new StatModifier(Team.Player, null, StatType.MaxHp, -1), 10)
                .Concat(Enumerable.Repeat(new StatModifier(Team.Player, null, StatType.MoveRange, -1), 10));
            var up = Enumerable.Repeat(new StatModifier(Team.Player, null, StatType.Damage, 1), 10);

            UnitData weak = StatCalculator.Apply(Knight, Team.Player, down);
            UnitData strong = StatCalculator.Apply(Knight, Team.Player, up);

            Assert.AreEqual(StatCalculator.MinHp, weak.MaxHp);
            Assert.AreEqual(StatCalculator.MinMove, weak.MoveRange);
            Assert.AreEqual(StatCalculator.MaxDamage, strong.Skill.Damage);
        }

        [Test]
        public void 원래_데이터는_바뀌지_않는다()
        {
            StatCalculator.Apply(Knight, Team.Player, new[] { new StatModifier(Team.Player, null, StatType.Damage, 2) });

            Assert.AreEqual(2, Knight.Skill.Damage);
            Assert.AreEqual(2, Bash.Damage);
        }

        // ---------- 카드 효과 ----------

        [Test]
        public void 이기면_보상을_제시하고_고르기_전에는_진행할_수_없다()
        {
            var run = RunWith(Card("응급 처치", RunEffect.HealAll(1)));

            Win(run);

            Assert.IsNotNull(run.CurrentOffer);
            Assert.Throws<InvalidOperationException>(() => run.StartBattle());
            run.ChooseCard(0);
            Assert.IsNull(run.CurrentOffer);
            Assert.DoesNotThrow(() => run.StartBattle());
        }

        [Test]
        public void 마지막_전투_뒤에는_보상이_없다()
        {
            var run = new RunState(new[] { Knight }, new[] { RunNode.ForBattle(Setup()) },
                new[] { Card("응급 처치", RunEffect.HealAll(1)) });

            Win(run);

            Assert.AreEqual(RunOutcome.Won, run.Outcome);
            Assert.IsNull(run.CurrentOffer);
        }

        [Test]
        public void 이득과_대가가_모두_다음_전투에_반영된다()
        {
            var card = Card("광폭화",
                RunEffect.Stat(Team.Player, "기사", StatType.Damage, 1),
                RunEffect.Stat(Team.Enemy, null, StatType.MaxHp, 1));
            var run = RunWith(card);

            Win(run);
            run.ChooseCard(0);
            BattleState next = run.StartBattle();

            Assert.AreEqual(3, next.Units.First(u => u.Team == Team.Player).Skill.Damage);
            Assert.AreEqual(Dummy.MaxHp + 1, next.Units.First(u => u.Team == Team.Enemy).Hp);
        }

        [Test]
        public void 최대_체력이_오르면_현재_체력도_오르고_내려가면_깎인다()
        {
            var run = RunWith(
                Card("단련", RunEffect.Stat(Team.Player, null, StatType.MaxHp, 1)),
                Card("저주", RunEffect.HealAll(1), RunEffect.Stat(Team.Player, null, StatType.MaxHp, -2)));

            Win(run);   // 피해 없음: 3/3
            int safe = run.CurrentOffer.ToList().FindIndex(c => c.IsSafe);
            run.ChooseCard(safe);
            Assert.AreEqual(4, run.Party[0].MaxHp);
            Assert.AreEqual(4, run.Party[0].Hp);

            Win(run);
            int risky = run.CurrentOffer.ToList().FindIndex(c => !c.IsSafe);
            run.ChooseCard(risky);
            Assert.AreEqual(2, run.Party[0].MaxHp);
            Assert.AreEqual(2, run.Party[0].Hp, "새 최대 체력에 맞춰 깎인다");
        }

        [Test]
        public void 회복소_회복량_변경()
        {
            var run = RunWith(Card("피의 계약", RunEffect.Stat(Team.Player, null, StatType.Damage, 1), RunEffect.RestHeal(-1)));

            Win(run);
            run.ChooseCard(0);

            Assert.AreEqual(RunRules.RestHeal - 1, run.RestHealAmount);
        }

        [Test]
        public void 지연_대가의_추가_적은_다음_전투에만_나온다()
        {
            var run = RunWith(Card("강화 화살", RunEffect.Stat(Team.Player, null, StatType.Damage, 1), RunEffect.ExtraEnemy(Slime, 2)));

            Win(run);
            run.ChooseCard(0);
            BattleState next = run.StartBattle();

            Assert.AreEqual(3, next.Units.Count(u => u.Team == Team.Enemy), "원래 1 + 추가 2");
            Assert.AreEqual(0, run.PendingExtraEnemies.Count, "한 번 나오면 사라진다");
        }

        // ---------- 카드 뽑기 ----------

        [Test]
        public void 위험_카드_2장과_안전_카드_1장을_중복_없이_뽑는다()
        {
            var pool = new List<RewardCard>
            {
                Card("안전1", RunEffect.HealAll(1)),
                Card("안전2", RunEffect.HealAll(1)),
                Card("위험1", RunEffect.HealAll(1), RunEffect.RestHeal(-1)),
                Card("위험2", RunEffect.HealAll(1), RunEffect.RestHeal(-1)),
                Card("위험3", RunEffect.HealAll(1), RunEffect.RestHeal(-1)),
            };

            for (int seed = 0; seed < 20; seed++)
            {
                List<RewardCard> offer = CardOffer.Draw(pool, new GameRandom(seed));
                Assert.AreEqual(3, offer.Count);
                Assert.IsFalse(offer[0].IsSafe);
                Assert.IsFalse(offer[1].IsSafe);
                Assert.IsTrue(offer[2].IsSafe);
                CollectionAssert.AllItemsAreUnique(offer);
            }
        }

        [Test]
        public void 같은_시드면_같은_카드가_나온다()
        {
            var pool = Enumerable.Range(0, 6)
                .Select(i => Card($"위험{i}", RunEffect.HealAll(1), RunEffect.RestHeal(-1)))
                .Append(Card("안전", RunEffect.HealAll(1)))
                .ToList();

            var a = CardOffer.Draw(pool, new GameRandom(42)).Select(c => c.Name).ToList();
            var b = CardOffer.Draw(pool, new GameRandom(42)).Select(c => c.Name).ToList();

            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void 카드_문구는_실제_효과에서_만들어진다()
        {
            Assert.AreEqual("기사 공격력 +1", RunEffect.Stat(Team.Player, "기사", StatType.Damage, 1).Describe());
            Assert.AreEqual("적 전원 최대 체력 +1", RunEffect.Stat(Team.Enemy, null, StatType.MaxHp, 1).Describe());
            Assert.AreEqual("다음 전투에 슬라임 2마리 추가", RunEffect.ExtraEnemy(Slime, 2).Describe());
            Assert.AreEqual("회복소 회복량 -1", RunEffect.RestHeal(-1).Describe());
        }
    }
}
