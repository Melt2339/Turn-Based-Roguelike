using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TBR.Logic.AI;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Run;
using TBR.Logic.Units;
using static TBR.Tests.TestData;

namespace TBR.Tests
{
    /// <summary>6-4b-3: 위험 지형 (폭발 통·낙석).</summary>
    public class HazardTests
    {
        private static Unit Barrel(BattleState state, int x, int y) =>
            state.SpawnUnit(RunRules.Barrel, Team.Neutral, new GridPos(x, y));

        // ---------- 폭발 통 ----------

        [Test]
        public void 폭발_통은_맞으면_터져서_주변_4칸에_편_가리지_않고_피해를_준다()
        {
            var state = Battle("...", "...", "...");
            Unit knight = Spawn(state, Team.Player, 0, 1, Bash, hp: 9);
            Unit barrel = Barrel(state, 1, 1);
            Unit right = Spawn(state, Team.Enemy, 2, 1, hp: 9);
            Unit up = Spawn(state, Team.Enemy, 1, 2, hp: 9);
            Unit corner = Spawn(state, Team.Enemy, 2, 2, hp: 9);

            Assert.IsTrue(state.TryUseSkill(knight, new GridPos(1, 1)));

            Assert.IsFalse(barrel.IsAlive);
            Assert.AreEqual(9 - RunRules.ExplosionDamage, right.Hp);
            Assert.AreEqual(9 - RunRules.ExplosionDamage, up.Hp);
            Assert.AreEqual(9 - RunRules.ExplosionDamage, knight.Hp, "가까이서 치면 자기도 맞는다");
            Assert.AreEqual(9, corner.Hp, "대각선은 안전");
        }

        [Test]
        public void 폭발_통은_연쇄로_터진다()
        {
            var state = Battle("....");
            Spawn(state, Team.Player, 0, 0, hp: 9);
            Unit first = Barrel(state, 1, 0);
            Unit second = Barrel(state, 2, 0);
            Unit enemy = Spawn(state, Team.Enemy, 3, 0, hp: 9);

            state.ApplyDamage(first, 1, new List<CombatEvent>());

            Assert.IsFalse(second.IsAlive);
            Assert.AreEqual(9 - RunRules.ExplosionDamage, enemy.Hp, "두 번째 통의 폭발에 맞았다");
        }

        [Test]
        public void 폭발_통을_밀어_벽에_부딪히면_터진다()
        {
            // 마법사 충격파: 빈 칸(2,0) 중심 → 오른쪽 옆 통(3,0)이 벽(4,0)으로 밀려 부딪힘
            var state = Battle(
                ".....",
                "....#");
            Unit mage = Spawn(state, Team.Player, 0, 0, Shockwave, hp: 9);
            Unit barrel = Barrel(state, 3, 0);
            Unit enemy = Spawn(state, Team.Enemy, 3, 1, hp: 9);

            Assert.IsTrue(state.TryUseSkill(mage, new GridPos(2, 0)));

            Assert.IsFalse(barrel.IsAlive);
            Assert.AreEqual(9 - RunRules.ExplosionDamage, enemy.Hp);
        }

        [Test]
        public void 폭발_통을_쏘는_미리보기에는_폭발_결과가_나오고_아군_피해_경고는_없다()
        {
            var state = Battle("....");
            Unit archer = Spawn(state, Team.Player, 0, 0, Arrow, hp: 9);
            Barrel(state, 2, 0);
            Unit enemy = Spawn(state, Team.Enemy, 3, 0, hp: 9);

            ActionPreview preview = state.PreviewSkill(archer, new GridPos(2, 0));

            Assert.IsNotNull(preview);
            Assert.AreEqual(9 - RunRules.ExplosionDamage, preview.Outcomes[enemy.Id].HpAfter);
            Assert.IsFalse(preview.AffectsFriendly(), "폭발 통이 부서지는 건 아군 피해가 아니다");
            Assert.AreEqual(9, enemy.Hp, "미리보기는 원본을 바꾸지 않는다");
        }

        [Test]
        public void 적은_폭발_통을_노리거나_지킬_대상으로_보지_않는다()
        {
            var state = Battle("....");
            Spawn(state, Team.Player, 3, 0, hp: 9, move: 0);
            Unit slime = Spawn(state, Team.Enemy, 0, 0, Tackle, move: 0);
            Barrel(state, 1, 0);

            EnemyAI.PlanTurn(state, allowMove: true);

            Assert.IsNull(state.GetIntent(slime), "옆의 폭발 통만 칠 수 있으면 예고하지 않는다");
        }

        // ---------- 낙석 ----------

        [Test]
        public void 낙석은_예고된_턴의_적_턴에_줄_위의_모두에게_떨어진다()
        {
            var state = Battle(".....");
            state.SetDefense(5);
            Unit player = Spawn(state, Team.Player, 1, 0, hp: 9, move: 0);
            Unit enemy = Spawn(state, Team.Enemy, 3, 0, hp: 9, move: 0);
            Unit building = state.SpawnUnit(RunRules.CreateBuilding(2), Team.Neutral, new GridPos(2, 0));
            Unit outside = Spawn(state, Team.Player, 4, 0, hp: 9, move: 0);
            state.AddRockfall(Rockfall.Line(2, new GridPos(0, 0), new GridPos(3, 0), 3));
            var turns = new TurnManager(state);
            turns.StartBattle();

            Assert.AreEqual(0, state.GetIncomingRockfalls().Count(), "1턴에는 표시 없음");
            turns.EndPlayerTurn();
            EnemyTurn.Execute(state);
            turns.EndEnemyTurn();
            Assert.AreEqual(9, player.Hp, "1턴에는 떨어지지 않는다");

            Assert.AreEqual(1, state.GetIncomingRockfalls().Count(), "2턴 내 차례: 낙석 칸 표시");
            turns.EndPlayerTurn();
            EnemyTurn.Execute(state);

            Assert.AreEqual(6, player.Hp);
            Assert.AreEqual(6, enemy.Hp, "적도 맞는다");
            Assert.AreEqual(1, building.Hp, "건물은 한 층만");
            Assert.AreEqual(4, state.Defense);
            Assert.AreEqual(9, outside.Hp, "줄 밖은 안전");
            Assert.AreEqual(0, state.PendingRockfalls.Count);
        }

        // ---------- 연출용 정보 (7-1) ----------

        [Test]
        public void 낙석이_떨어질_때_칸_목록을_먼저_알린다()
        {
            var state = Battle("....");
            Spawn(state, Team.Player, 0, 0, hp: 9, move: 0);
            Spawn(state, Team.Enemy, 3, 0, hp: 9, move: 0);
            state.AddRockfall(Rockfall.Line(1, new GridPos(1, 0), new GridPos(2, 0), 3));
            var turns = new TurnManager(state);
            turns.StartBattle();
            IReadOnlyList<GridPos> announced = null;
            state.RockfallStarted += tiles => announced = tiles;

            turns.EndPlayerTurn();
            EnemyTurn.Execute(state);

            CollectionAssert.AreEquivalent(new[] { new GridPos(1, 0), new GridPos(2, 0) }, announced);
        }

        [Test]
        public void 공격_결과에는_공격한_순간의_위치가_남는다()
        {
            // 적이 예고 공격 후 다음 턴 계획으로 이동해도, 연출은 공격한 자리에서 시작해야 한다
            var state = Battle(".....");
            Spawn(state, Team.Player, 1, 0, hp: 9, move: 0);
            Unit slime = Spawn(state, Team.Enemy, 0, 0, Tackle, move: 3);
            state.SetIntent(slime, GridPos.Right);
            ActionResult attack = null;
            state.SkillUsed += result => attack = attack ?? result;

            EnemyTurn.Execute(state);

            Assert.AreEqual(new GridPos(0, 0), attack.From);
        }

        [Test]
        public void 낙석_줄은_가로나_세로만_되고_양_끝을_포함한다()
        {
            Rockfall column = Rockfall.Line(1, new GridPos(2, 3), new GridPos(2, 0), 3);

            CollectionAssert.AreEquivalent(
                new[] { new GridPos(2, 0), new GridPos(2, 1), new GridPos(2, 2), new GridPos(2, 3) },
                column.Tiles);
            Assert.Throws<ArgumentException>(() => Rockfall.Line(1, new GridPos(0, 0), new GridPos(2, 2), 3));
        }
    }
}
