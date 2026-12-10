using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Run;
using TBR.Logic.Units;
using static TBR.Tests.TestData;

namespace TBR.Tests
{
    public class RunTests
    {
        private static readonly UnitData Knight = new UnitData("기사", 3, 3, Bash);
        private static readonly UnitData Tank = new UnitData("탱커", 8, 3, Bash);
        private static readonly UnitData Dummy = new UnitData("허수아비", 1, 0);

        private static BattleSetup Setup(UnitData enemy = null) => new BattleSetup(
            new[] { "....", "...." },
            new[] { new GridPos(0, 0), new GridPos(3, 1) },
            new[] { new UnitPlacement(enemy ?? Dummy, new GridPos(2, 0)) });

        private static void Damage(BattleState battle, Unit unit, int amount) =>
            battle.ApplyDamage(unit, amount, new List<CombatEvent>());

        /// <summary>첫 번째 아군이 (1,0)으로 가서 (2,0)의 허수아비를 쳐서 이긴다. 그 전에 피해를 줄 수 있다.</summary>
        private static void WinBattle(RunState run, int damageTaken = 0)
        {
            BattleState battle = run.StartBattle();
            Unit hero = battle.Units.First(u => u.Team == Team.Player);
            if (damageTaken > 0)
                Damage(battle, hero, damageTaken);

            Assert.IsTrue(battle.TryMove(hero, new GridPos(1, 0)));
            Assert.IsTrue(battle.TryUseSkill(hero, new GridPos(2, 0)));
            Assert.AreEqual(BattleOutcome.PlayerWon, battle.Outcome);
            run.FinishBattle(battle);
        }

        [Test]
        public void 전투에서_깎인_체력이_다음_전투로_이어진다()
        {
            var run = new RunState(new[] { Knight }, new[] { RunNode.ForBattle(Setup()), RunNode.ForBattle(Setup()) });

            WinBattle(run, damageTaken: 2);
            Assert.AreEqual(1, run.Party[0].Hp);

            BattleState next = run.StartBattle();
            Assert.AreEqual(1, next.Units.First(u => u.Team == Team.Player).Hp);
        }

        [Test]
        public void 회복소는_최대_체력을_넘지_않게_회복한다()
        {
            var run = new RunState(new[] { Tank },
                new[] { RunNode.ForBattle(Setup()), RunNode.ForRest(), RunNode.ForRest(), RunNode.ForBattle(Setup()) });

            WinBattle(run, damageTaken: 7);   // 8 → 1
            run.Rest();
            Assert.AreEqual(1 + RunRules.RestHeal, run.Party[0].Hp);
            run.Rest();
            Assert.AreEqual(Tank.MaxHp, run.Party[0].Hp, "최대 체력에서 멈춘다");
        }

        [Test]
        public void 쓰러진_아군은_다음_전투에_정해진_체력으로_돌아온다()
        {
            var weakData = new UnitData("약골", 5, 0);
            var run = new RunState(new[] { Knight, weakData }, new[] { RunNode.ForBattle(Setup()), RunNode.ForBattle(Setup()) });

            BattleState battle = run.StartBattle();
            Damage(battle, battle.Units.First(u => u.Name == "약골"), 5);
            Unit knight = battle.Units.First(u => u.Name == "기사");
            battle.TryMove(knight, new GridPos(1, 0));
            battle.TryUseSkill(knight, new GridPos(2, 0));
            run.FinishBattle(battle);

            Assert.IsTrue(run.Party[1].IsDown);
            Assert.AreEqual(RunOutcome.Ongoing, run.Outcome, "한 명이 쓰러져도 이기면 판은 계속된다");

            BattleState next = run.StartBattle();
            Assert.AreEqual(RunRules.ReviveHp, next.Units.First(u => u.Name == "약골").Hp);
        }

        [Test]
        public void 회복소에서는_쓰러진_아군도_일어난다()
        {
            var weakData = new UnitData("약골", 5, 0);
            var run = new RunState(new[] { Knight, weakData }, new[] { RunNode.ForBattle(Setup()), RunNode.ForRest() });

            BattleState battle = run.StartBattle();
            Damage(battle, battle.Units.First(u => u.Name == "약골"), 5);
            Unit knight = battle.Units.First(u => u.Name == "기사");
            battle.TryMove(knight, new GridPos(1, 0));
            battle.TryUseSkill(knight, new GridPos(2, 0));
            run.FinishBattle(battle);
            run.Rest();

            Assert.AreEqual(Math.Min(5, RunRules.RestHeal), run.Party[1].Hp);
            Assert.IsFalse(run.Party[1].IsDown);
        }

        [Test]
        public void 패배하면_판이_끝난다()
        {
            var run = new RunState(new[] { Knight },
                new[] { RunNode.ForBattle(Setup(new UnitData("강적", 9, 0, Tackle))), RunNode.ForBattle(Setup()) });

            BattleState battle = run.StartBattle();
            Damage(battle, battle.Units.First(u => u.Team == Team.Player), 99);

            // 승패는 행동 뒤에 판정되므로 적의 예고 공격으로 마무리한다
            Unit enemy = battle.Units.First(u => u.Team == Team.Enemy);
            battle.SetIntent(enemy, GridPos.Left);
            battle.ResolveIntents();
            Assert.AreEqual(BattleOutcome.PlayerLost, battle.Outcome);

            run.FinishBattle(battle);

            Assert.AreEqual(RunOutcome.Lost, run.Outcome);
            Assert.Throws<InvalidOperationException>(() => run.StartBattle());
        }

        [Test]
        public void 모든_칸을_지나면_판_승리()
        {
            var run = new RunState(new[] { Knight },
                new[] { RunNode.ForBattle(Setup()), RunNode.ForRest(), RunNode.ForBattle(Setup()) });

            Assert.AreEqual(2, run.TotalBattles);
            Assert.AreEqual(1, run.CurrentBattleNumber);
            WinBattle(run);
            run.Rest();
            Assert.AreEqual(2, run.CurrentBattleNumber);
            WinBattle(run);

            Assert.AreEqual(RunOutcome.Won, run.Outcome);
            Assert.IsNull(run.CurrentNode);
        }

        [Test]
        public void 칸_종류에_맞지_않는_진행은_막는다()
        {
            var run = new RunState(new[] { Knight }, new[] { RunNode.ForBattle(Setup()), RunNode.ForRest() });

            Assert.Throws<InvalidOperationException>(() => run.Rest(), "전투 칸에서 휴식 불가");
            BattleState battle = run.StartBattle();
            Assert.Throws<InvalidOperationException>(() => run.FinishBattle(battle), "끝나지 않은 전투");
            Assert.Throws<InvalidOperationException>(() => run.StartBattle(), "전투 중복 시작");
        }

        [Test]
        public void 시작_위치가_아군보다_적으면_전투를_만들_수_없다()
        {
            var run = new RunState(new[] { Knight, Knight, Knight }, new[] { RunNode.ForBattle(Setup()) });

            Assert.Throws<InvalidOperationException>(() => run.StartBattle());
        }

        [Test]
        public void 시작_체력은_1이상_최대이하여야_한다()
        {
            var state = Battle("..");
            Assert.Throws<ArgumentOutOfRangeException>(() => state.SpawnUnit(Knight, Team.Player, new GridPos(0, 0), 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => state.SpawnUnit(Knight, Team.Player, new GridPos(0, 0), 4));
        }
    }
}
