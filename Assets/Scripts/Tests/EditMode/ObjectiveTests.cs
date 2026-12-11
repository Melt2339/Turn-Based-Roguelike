using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TBR.Logic.AI;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Rewards;
using TBR.Logic.Run;
using TBR.Logic.Units;
using static TBR.Tests.TestData;

namespace TBR.Tests
{
    /// <summary>6-4b: 건물·방어선, 승리 조건(전멸/버티기/호위), 증원.</summary>
    public class ObjectiveTests
    {
        private static readonly UnitData Vip = new UnitData("중요 인물", 5, 3, null, UnitRole.Vip);

        private static Unit Building(BattleState state, int x, int y) =>
            state.SpawnUnit(RunRules.Building, Team.Neutral, new GridPos(x, y));

        private static void Damage(BattleState state, Unit unit, int amount) =>
            state.ApplyDamage(unit, amount, new List<CombatEvent>());

        // ---------- 건물과 방어선 ----------

        [Test]
        public void 건물은_피해_크기와_상관없이_한_번에_1씩_깎이고_방어선도_1_깎인다()
        {
            var state = Battle("....");
            state.SetDefense(5);
            Spawn(state, Team.Player, 0, 0);
            Spawn(state, Team.Enemy, 3, 0);
            Unit building = Building(state, 1, 0);

            Damage(state, building, 4);

            Assert.IsFalse(building.IsAlive, "체력 1인 건물은 무너진다");
            Assert.AreEqual(4, state.Defense);
        }

        [Test]
        public void 건물은_밀리지_않고_부딪힌_유닛과_함께_충돌_피해를_입는다()
        {
            // 기사(0,0)가 적(1,0)을 밀면 적 뒤의 건물(2,0)과 부딪힌다
            var state = Battle("....");
            state.SetDefense(5);
            Unit knight = Spawn(state, Team.Player, 0, 0, Bash);
            Unit enemy = Spawn(state, Team.Enemy, 1, 0, hp: 9);
            Unit building = Building(state, 2, 0);

            Assert.IsTrue(state.TryUseSkill(knight, new GridPos(1, 0)));

            Assert.AreEqual(new GridPos(1, 0), enemy.Pos);
            Assert.AreEqual(9 - Bash.Damage - CombatResolver.CollisionDamage, enemy.Hp);
            Assert.IsFalse(building.IsAlive);
            Assert.AreEqual(4, state.Defense);
        }

        [Test]
        public void 건물을_직접_밀어도_움직이지_않는다()
        {
            var state = Battle("....");
            Unit knight = Spawn(state, Team.Player, 0, 0, Bash);
            Spawn(state, Team.Enemy, 3, 0);
            var sturdy = state.SpawnUnit(new UnitData("요새", 3, 0, null, UnitRole.Building), Team.Neutral, new GridPos(1, 0));

            state.TryUseSkill(knight, new GridPos(1, 0));

            Assert.AreEqual(new GridPos(1, 0), sturdy.Pos);
            Assert.AreEqual(2, sturdy.Hp, "공격 피해 2라도 건물은 1만 깎인다");
        }

        [Test]
        public void 방어선이_0이_되면_패배()
        {
            var state = Battle("....");
            state.SetDefense(1);
            Unit knight = Spawn(state, Team.Player, 0, 0, Bash);
            Spawn(state, Team.Enemy, 3, 0);
            Building(state, 1, 0);

            state.TryUseSkill(knight, new GridPos(1, 0)); // 일부러 건물을 친다

            Assert.AreEqual(0, state.Defense);
            Assert.AreEqual(BattleOutcome.PlayerLost, state.Outcome);
        }

        [Test]
        public void 적은_닿는_건물이_있으면_건물을_노린다()
        {
            // 슬라임(1,1) 옆에 건물(2,1). 아군은 멀리 있어 닿지 않는다
            var state = Battle(
                "....",
                "....",
                "....",
                "....",
                "....",
                "....",
                "....");
            Spawn(state, Team.Player, 0, 6, move: 0);
            Unit slime = Spawn(state, Team.Enemy, 1, 1, Tackle, move: 0);
            Building(state, 2, 1);

            EnemyTurn.PlanOpening(state);

            Assert.IsNotNull(state.GetIntent(slime));
            Assert.AreEqual(new GridPos(2, 1), state.GetIntent(slime).FindImpact(state));
        }

        [Test]
        public void 방어선은_전투에서_전투로_이어진다()
        {
            var knight = new UnitData("기사", 9, 3, Bash);
            var setup = new BattleSetup(
                new[] { "....", "....", "...." },
                new[] { new GridPos(0, 0) },
                new[] { new UnitPlacement(new UnitData("허수아비", 1, 0), new GridPos(2, 0)) },
                buildings: new[] { new UnitPlacement(RunRules.Building, new GridPos(0, 2)) });
            var run = new RunState(new[] { knight }, new[] { RunNode.ForBattle(setup), RunNode.ForBattle(setup) });

            BattleState battle = run.StartBattle();
            Assert.AreEqual(RunRules.StartDefense, battle.Defense);
            Damage(battle, battle.Units.First(u => u.Data.IsBuilding), 1);
            Unit hero = battle.Units.First(u => u.IsPartyMember);
            battle.TryMove(hero, new GridPos(1, 0));
            battle.TryUseSkill(hero, new GridPos(2, 0));
            run.FinishBattle(battle);

            Assert.AreEqual(RunRules.StartDefense - 1, run.Defense);
            Assert.AreEqual(RunRules.StartDefense - 1, run.StartBattle().Defense);
        }

        [Test]
        public void 방어선_대가_카드는_방어선을_1_밑으로_내리지_않는다()
        {
            var setup = new BattleSetup(
                new[] { "....", "....", "...." },
                new[] { new GridPos(0, 0) },
                new[] { new UnitPlacement(new UnitData("허수아비", 1, 0), new GridPos(2, 0)) });
            var curse = new RewardCard("저주", CardRarity.Common,
                new[] { RunEffect.HealAll(1) }, new[] { RunEffect.Defense(-99) });
            var run = new RunState(new[] { new UnitData("기사", 9, 3, Bash) },
                new[] { RunNode.ForBattle(setup), RunNode.ForBattle(setup) }, new[] { curse }, seed: 1);

            BattleState battle = run.StartBattle();
            Unit hero = battle.Units.First(u => u.IsPartyMember);
            battle.TryMove(hero, new GridPos(1, 0));
            battle.TryUseSkill(hero, new GridPos(2, 0));
            run.FinishBattle(battle);
            run.ChooseCard(0);

            Assert.AreEqual(1, run.Defense);
            Assert.AreEqual(RunOutcome.Ongoing, run.Outcome);
            Assert.AreEqual("방어선 -99", RunEffect.Defense(-99).Describe());
        }

        [Test]
        public void 여러_층_건물은_맞을_때마다_한_층씩_무너지고_그때마다_방어선이_깎인다()
        {
            var state = Battle("....");
            state.SetDefense(5);
            Spawn(state, Team.Player, 0, 0);
            Spawn(state, Team.Enemy, 3, 0);
            Unit tower = state.SpawnUnit(RunRules.CreateBuilding(2), Team.Neutral, new GridPos(1, 0));

            Damage(state, tower, 9);
            Assert.IsTrue(tower.IsAlive, "2층 건물은 한 번 맞아도 남는다");
            Assert.AreEqual(4, state.Defense);

            Damage(state, tower, 9);
            Assert.IsFalse(tower.IsAlive);
            Assert.AreEqual(3, state.Defense);

            Assert.Throws<ArgumentOutOfRangeException>(() => RunRules.CreateBuilding(RunRules.MaxBuildingFloors + 1));
        }

        // ---------- 버티기 ----------

        [Test]
        public void 버티기는_정해진_턴의_적_턴이_끝나면_승리한다()
        {
            var state = Battle("........");
            state.SetObjective(BattleObjective.Survive(2));
            Spawn(state, Team.Player, 0, 0, move: 0);
            Spawn(state, Team.Enemy, 7, 0, move: 0);
            var turns = new TurnManager(state);
            turns.StartBattle();

            turns.EndPlayerTurn();
            turns.EndEnemyTurn();
            Assert.AreEqual(BattleOutcome.Ongoing, state.Outcome, "1턴 종료: 아직");

            turns.EndPlayerTurn();
            turns.EndEnemyTurn();
            Assert.AreEqual(BattleOutcome.PlayerWon, state.Outcome, "2턴 종료: 승리");
            Assert.AreEqual(TurnPhase.Enemy, turns.Phase, "승리 후에는 다음 턴을 시작하지 않는다");
        }

        [Test]
        public void 버티기에서는_적을_다_잡아도_승리가_아니다()
        {
            var state = Battle("....");
            state.SetObjective(BattleObjective.Survive(3));
            Unit knight = Spawn(state, Team.Player, 0, 0, Bash);
            Spawn(state, Team.Enemy, 1, 0, hp: 1);

            state.TryUseSkill(knight, new GridPos(1, 0));

            Assert.AreEqual(BattleOutcome.Ongoing, state.Outcome);
        }

        // ---------- 호위 ----------

        [Test]
        public void 중요_인물이_목표_칸에_도착하면_승리()
        {
            var state = Battle("....", "....", "....", "....");
            state.SetObjective(BattleObjective.Escort(new[] { new GridPos(3, 0) }));
            Spawn(state, Team.Player, 0, 0);
            Spawn(state, Team.Enemy, 0, 3);
            Unit vip = state.SpawnUnit(Vip, Team.Player, new GridPos(1, 0));

            Assert.IsTrue(state.TryMove(vip, new GridPos(3, 0)));

            Assert.AreEqual(BattleOutcome.PlayerWon, state.Outcome);
        }

        [Test]
        public void 중요_인물이_죽으면_다른_아군이_살아_있어도_패배()
        {
            var state = Battle("....", "....", "....", "....");
            state.SetObjective(BattleObjective.Escort(new[] { new GridPos(3, 3) }));
            Unit knight = Spawn(state, Team.Player, 0, 0, Bash);
            Spawn(state, Team.Enemy, 0, 3);
            state.SpawnUnit(new UnitData("중요 인물", 1, 3, null, UnitRole.Vip), Team.Player, new GridPos(1, 0));

            state.TryUseSkill(knight, new GridPos(1, 0)); // 실수로 중요 인물을 친다

            Assert.AreEqual(BattleOutcome.PlayerLost, state.Outcome);
        }

        [Test]
        public void 적은_중요_인물을_다른_아군보다_먼저_노린다()
        {
            // 박쥐(0,1)의 오른쪽엔 중요 인물(2,1), 위쪽엔 아군(0,3)이 있다
            var state = Battle(
                "....",
                "....",
                "....",
                "....");
            Spawn(state, Team.Player, 0, 3, hp: 9);
            state.SpawnUnit(Vip, Team.Player, new GridPos(2, 1));
            Unit bat = Spawn(state, Team.Enemy, 0, 1, Sonic, move: 0);

            EnemyTurn.PlanOpening(state);

            Assert.AreEqual(new GridPos(2, 1), state.GetIntent(bat).FindImpact(state));
        }

        // ---------- 증원 ----------

        [Test]
        public void 증원은_정해진_턴의_적_턴_끝에_등장한다()
        {
            var state = Battle("........");
            Spawn(state, Team.Player, 0, 0, move: 0);
            Spawn(state, Team.Enemy, 7, 0, move: 0);
            state.AddReinforcement(new Reinforcement(2, new UnitData("슬라임", 3, 0), new GridPos(5, 0)));
            var turns = new TurnManager(state);
            turns.StartBattle();

            Assert.AreEqual(0, state.GetIncomingReinforcements().Count(), "1턴에는 예고 없음");
            turns.EndPlayerTurn();
            EnemyTurn.Execute(state);
            Assert.IsNull(state.GetUnitAt(new GridPos(5, 0)));
            turns.EndEnemyTurn();

            Assert.AreEqual(1, state.GetIncomingReinforcements().Count(), "2턴 내 차례: 등장 칸 표시");
            turns.EndPlayerTurn();
            EnemyTurn.Execute(state);

            Assert.IsNotNull(state.GetUnitAt(new GridPos(5, 0)));
            Assert.AreEqual(0, state.PendingReinforcements.Count);
        }

        [Test]
        public void 등장_칸을_막으면_증원이_취소되고_막은_유닛이_충돌_피해를_입는다()
        {
            var state = Battle("........");
            Unit blocker = Spawn(state, Team.Player, 5, 0, hp: 9, move: 0);
            Spawn(state, Team.Enemy, 7, 0, move: 0);
            state.AddReinforcement(new Reinforcement(1, new UnitData("슬라임", 3, 0), new GridPos(5, 0)));
            var turns = new TurnManager(state);
            turns.StartBattle();
            IReadOnlyList<CombatEvent> environment = null;
            state.EnvironmentResolved += events => environment = events;

            turns.EndPlayerTurn();
            EnemyTurn.Execute(state);

            Assert.AreEqual(9 - CombatResolver.CollisionDamage, blocker.Hp);
            Assert.AreEqual(1, state.Units.Count(u => u.Team == Team.Enemy), "증원은 나오지 않았다");
            Assert.IsNotNull(environment, "화면 연출용 이벤트가 나간다");
        }

        [Test]
        public void 전투_구성이_승리_조건과_맞지_않으면_거부한다()
        {
            var rows = new[] { "...." };
            var starts = new[] { new GridPos(0, 0) };
            var none = Array.Empty<UnitPlacement>();

            Assert.Throws<ArgumentException>(() => new BattleSetup(rows, starts, none), "전멸 전투인데 적 없음");
            Assert.Throws<ArgumentException>(() => new BattleSetup(rows, starts, none, BattleObjective.Survive(3)), "버티기인데 적도 증원도 없음");
            Assert.Throws<ArgumentException>(() => new BattleSetup(rows, starts,
                new[] { new UnitPlacement(new UnitData("적", 1, 0), new GridPos(3, 0)) },
                BattleObjective.Escort(new[] { new GridPos(3, 0) })), "호위인데 중요 인물 없음");
        }

        [Test]
        public void 능력치_계산은_역할을_유지한다()
        {
            UnitData boosted = StatCalculator.Apply(Vip, Team.Player,
                new[] { new StatModifier(Team.Player, null, StatType.MaxHp, 3) });

            Assert.IsTrue(boosted.IsVip);
            Assert.AreEqual(8, boosted.MaxHp);
        }
    }
}
