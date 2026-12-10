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
    public class SaveTests
    {
        private static readonly UnitData Knight = new UnitData("기사", 3, 3, Bash);
        private static readonly UnitData Dummy = new UnitData("허수아비", 1, 0);
        private static readonly UnitData Slime = new UnitData("슬라임", 3, 2, Tackle);

        private static BattleSetup Setup() => new BattleSetup(
            new[] { "....", "....", "...." },
            new[] { new GridPos(0, 0) },
            new[] { new UnitPlacement(Dummy, new GridPos(2, 0)) });

        private static RunNode[] Nodes() => new[]
        {
            RunNode.ForBattle(Setup()), RunNode.ForBattle(Setup()), RunNode.ForRest(), RunNode.ForBattle(Setup())
        };

        /// <summary>불러올 때는 기획 데이터에서 카드를 새로 만든다. 같은 객체를 재사용하지 않는지 확인하려고 매번 새로 만든다.</summary>
        private static List<RewardCard> Pool() => new List<RewardCard>
        {
            new RewardCard("힘", CardRarity.Common,
                new[] { RunEffect.Stat(Team.Player, "기사", StatType.MaxHp, 1) },
                new[] { RunEffect.ExtraEnemy(Slime, 1) }),
            new RewardCard("속도", CardRarity.Common,
                new[] { RunEffect.Stat(Team.Player, null, StatType.MoveRange, 1) },
                new[] { RunEffect.RestHeal(-1) }),
            new RewardCard("응급", CardRarity.Common, new[] { RunEffect.HealAll(1) }, null),
            new RewardCard("훈련", CardRarity.Common, new[] { RunEffect.Stat(Team.Player, null, StatType.Damage, 1) }, null),
        };

        private static RunState NewRun(int seed = 7) => new RunState(new[] { Knight }, Nodes(), Pool(), seed);

        private static RunState Reload(RunState run) =>
            RunState.Restore(new[] { Knight }, Nodes(), Pool(), run.ToSaveData("test"), FindUnit);

        private static UnitData FindUnit(string name) => name == Slime.Name ? Slime : null;

        private static void Win(RunState run, int damageTaken = 0)
        {
            BattleState battle = run.StartBattle();
            Unit hero = battle.Units.First(u => u.Team == Team.Player);
            if (damageTaken > 0)
                battle.ApplyDamage(hero, damageTaken, new List<CombatEvent>());
            battle.TryMove(hero, new GridPos(1, 0));
            battle.TryUseSkill(hero, new GridPos(2, 0));
            Assert.AreEqual(BattleOutcome.PlayerWon, battle.Outcome);
            run.FinishBattle(battle, turns: 1);
        }

        private static int IndexOf(RunState run, string cardName) =>
            run.CurrentOffer.Select((c, i) => (c, i)).First(x => x.c.Name == cardName).i;

        // ---------- 난수 ----------

        [Test]
        public void 같은_시드의_난수는_같은_순서로_나온다()
        {
            var a = new GameRandom(42);
            var b = new GameRandom(42);
            for (int i = 0; i < 20; i++)
                Assert.AreEqual(a.Next(1000), b.Next(1000));
        }

        [Test]
        public void 저장한_난수_상태에서_이어서_같은_값이_나온다()
        {
            var original = new GameRandom(5);
            original.Next(10);
            var copy = GameRandom.FromState(original.State);
            for (int i = 0; i < 20; i++)
                Assert.AreEqual(original.Next(100), copy.Next(100));
        }

        // ---------- 저장·불러오기 ----------

        [Test]
        public void 불러온_판은_체력_카드_수정치_추가적이_그대로다()
        {
            RunState run = NewRun();
            Win(run, damageTaken: 1);                       // 기사 3 → 2
            run.ChooseCard(IndexOf(run, "힘"));             // 최대 체력 4, 체력 3, 다음 전투 슬라임 추가
                                                            // (위험 카드가 2장뿐이라 시드와 상관없이 항상 제시된다)

            RunState loaded = Reload(run);

            Assert.AreEqual(run.NodeIndex, loaded.NodeIndex);
            Assert.AreEqual(3, loaded.Party[0].Hp, "최대 체력이 늘어도 저장된 체력을 한 번 더 올리지 않는다");
            Assert.AreEqual(4, loaded.Party[0].MaxHp);
            CollectionAssert.AreEqual(new[] { "힘" }, loaded.ChosenCards.Select(c => c.Name));
            CollectionAssert.AreEqual(new[] { "슬라임" }, loaded.PendingExtraEnemies.Select(e => e.Name));
            Assert.AreEqual(run.RestHealAmount, loaded.RestHealAmount);
        }

        [Test]
        public void 고르지_않은_보상_카드도_그대로_불러온다()
        {
            RunState run = NewRun();
            Win(run);
            Assert.IsNotNull(run.CurrentOffer);

            RunState loaded = Reload(run);

            CollectionAssert.AreEqual(run.CurrentOffer.Select(c => c.Name), loaded.CurrentOffer.Select(c => c.Name),
                "불러오기로 보상을 다시 뽑을 수 없어야 한다");
        }

        [Test]
        public void 불러온_판은_다음_보상도_원래_판과_같다()
        {
            RunState run = NewRun();
            Win(run);
            run.ChooseCard(IndexOf(run, "속도"));   // '힘'은 다음 전투에 슬라임을 넣어 Win()이 끝나지 않으므로 피한다

            RunState loaded = Reload(run);
            Win(run);
            Win(loaded);

            CollectionAssert.AreEqual(run.CurrentOffer.Select(c => c.Name), loaded.CurrentOffer.Select(c => c.Name));
        }

        [Test]
        public void 전투_기록이_남고_저장에도_이어진다()
        {
            RunState run = NewRun();
            Win(run, damageTaken: 2);

            BattleRecord record = run.Records.Single();
            Assert.AreEqual(1, record.battleNumber);
            Assert.IsTrue(record.won);
            Assert.AreEqual(1, record.turns);
            Assert.AreEqual(1, record.enemyCount);
            CollectionAssert.AreEqual(new[] { 3 }, record.partyHpBefore);
            CollectionAssert.AreEqual(new[] { 1 }, record.partyHpAfter);

            Assert.AreEqual(1, Reload(run).Records.Count);
        }

        [Test]
        public void 전투_중에는_저장할_수_없다()
        {
            RunState run = NewRun();
            run.StartBattle();
            Assert.Throws<InvalidOperationException>(() => run.ToSaveData("test"));
        }

        [Test]
        public void 판_구성과_맞지_않는_저장은_거부한다()
        {
            RunState run = NewRun();
            RunSaveData save = run.ToSaveData("test");

            Assert.Throws<InvalidOperationException>(() =>
                RunState.Restore(new[] { Knight, Knight }, Nodes(), Pool(), save, FindUnit), "파티 인원이 다름");

            save.version = RunSaveData.CurrentVersion + 1;
            Assert.Throws<InvalidOperationException>(() =>
                RunState.Restore(new[] { Knight }, Nodes(), Pool(), save, FindUnit), "저장 형식 버전이 다름");
        }

        [Test]
        public void 찾을_수_없는_추가_적이_있으면_거부한다()
        {
            RunState run = NewRun();
            Win(run);
            run.ChooseCard(IndexOf(run, "힘"));

            Assert.Throws<InvalidOperationException>(() =>
                RunState.Restore(new[] { Knight }, Nodes(), Pool(), run.ToSaveData("test"), _ => null));
        }
    }
}
