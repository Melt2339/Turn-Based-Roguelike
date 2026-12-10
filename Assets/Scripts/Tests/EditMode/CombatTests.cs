using System.Linq;
using NUnit.Framework;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using static TBR.Tests.TestData;

namespace TBR.Tests
{
    public class CombatTests
    {
        private ActionResult lastResult;

        private ActionResult Use(BattleState state, Unit unit, int x, int y)
        {
            lastResult = null;
            state.SkillUsed += Capture;
            bool ok = state.TryUseSkill(unit, new GridPos(x, y));
            state.SkillUsed -= Capture;
            Assert.IsTrue(ok, "스킬 사용 실패");
            return lastResult;
        }

        private void Capture(ActionResult result) => lastResult = result;

        [Test]
        public void 빈_칸으로_밀리면_피해_후_한칸_이동()
        {
            var state = Battle("....");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var enemy = Spawn(state, Team.Enemy, 1, 0, hp: 3);

            Use(state, knight, 1, 0);

            Assert.AreEqual(1, enemy.Hp, "방패 밀치기 피해 2");
            Assert.AreEqual(new GridPos(2, 0), enemy.Pos);
            Assert.AreSame(enemy, state.GetUnitAt(new GridPos(2, 0)));
            Assert.IsNull(state.GetUnitAt(new GridPos(1, 0)));
        }

        [Test]
        public void 벽에_부딪히면_제자리에서_충돌_피해를_입는다()
        {
            var state = Battle("..#");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var enemy = Spawn(state, Team.Enemy, 1, 0, hp: 5);

            var result = Use(state, knight, 1, 0);

            Assert.AreEqual(5 - 2 - CombatResolver.CollisionDamage, enemy.Hp, "공격 2 + 충돌");
            Assert.AreEqual(new GridPos(1, 0), enemy.Pos);
            Assert.IsTrue(result.Events.Any(e => e.Type == CombatEventType.Bumped));
        }

        [Test]
        public void 맵_끝도_벽처럼_부딪힌다()
        {
            var state = Battle("..");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var enemy = Spawn(state, Team.Enemy, 1, 0, hp: 5);

            Use(state, knight, 1, 0);

            Assert.AreEqual(5 - 2 - CombatResolver.CollisionDamage, enemy.Hp);
            Assert.AreEqual(new GridPos(1, 0), enemy.Pos);
        }

        [Test]
        public void 유닛끼리_부딪히면_둘_다_충돌_피해를_입는다()
        {
            var state = Battle("....");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var front = Spawn(state, Team.Enemy, 1, 0, hp: 5);
            var back = Spawn(state, Team.Enemy, 2, 0, hp: 5);

            Use(state, knight, 1, 0);

            Assert.AreEqual(5 - 2 - CombatResolver.CollisionDamage, front.Hp, "공격 2 + 충돌");
            Assert.AreEqual(5 - CombatResolver.CollisionDamage, back.Hp, "충돌");
            Assert.AreEqual(new GridPos(1, 0), front.Pos);
            Assert.AreEqual(new GridPos(2, 0), back.Pos);
        }

        [Test]
        public void 낭떠러지로_밀리면_즉사()
        {
            var state = Battle(".._");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var enemy = Spawn(state, Team.Enemy, 1, 0, hp: 9);

            Use(state, knight, 1, 0);

            Assert.IsFalse(enemy.IsAlive);
            Assert.IsNull(state.GetUnitAt(new GridPos(1, 0)));
            Assert.IsNull(state.GetUnitAt(new GridPos(2, 0)));
        }

        [Test]
        public void 피해로_죽으면_밀리지_않는다()
        {
            var state = Battle("...");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var enemy = Spawn(state, Team.Enemy, 1, 0, hp: 2);
            Spawn(state, Team.Enemy, 2, 0, hp: 5);

            var result = Use(state, knight, 1, 0);

            Assert.IsFalse(enemy.IsAlive);
            Assert.IsFalse(result.Events.Any(e => e.Type == CombatEventType.Pushed || e.Type == CombatEventType.Bumped));
        }

        [Test]
        public void 충격파는_중심에_피해_주변을_바깥으로_밀어낸다()
        {
            var state = Battle(
                ".....",
                ".....",
                ".....",
                ".....",
                ".....");
            var mage = Spawn(state, Team.Player, 0, 2, Shockwave);
            var center = Spawn(state, Team.Enemy, 2, 2, hp: 3);
            var up = Spawn(state, Team.Enemy, 2, 3, hp: 3);
            var right = Spawn(state, Team.Enemy, 3, 2, hp: 3);

            Use(state, mage, 2, 2);

            Assert.AreEqual(2, center.Hp);
            Assert.AreEqual(new GridPos(2, 2), center.Pos, "중심은 밀리지 않는다");
            Assert.AreEqual(new GridPos(2, 4), up.Pos);
            Assert.AreEqual(new GridPos(4, 2), right.Pos);
            Assert.AreEqual(3, up.Hp, "밀려나기만 하면 피해 없음");
        }

        [Test]
        public void 공격하면_더_이상_이동과_공격_불가()
        {
            var state = Battle("...");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            Spawn(state, Team.Enemy, 1, 0, hp: 9);

            Use(state, knight, 1, 0);

            Assert.IsFalse(state.CanMove(knight));
            Assert.IsFalse(state.CanAct(knight));
            Assert.IsFalse(state.TryUseSkill(knight, new GridPos(1, 0)));
        }

        [Test]
        public void 대상이_아닌_칸에는_스킬을_쓸_수_없다()
        {
            var state = Battle("....");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            Spawn(state, Team.Enemy, 3, 0);

            Assert.IsFalse(state.TryUseSkill(knight, new GridPos(3, 0)));
            Assert.IsTrue(state.CanAct(knight), "실패하면 행동권이 남아 있어야 한다");
        }

        [Test]
        public void 적을_모두_쓰러뜨리면_승리()
        {
            var state = Battle("...");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            Spawn(state, Team.Enemy, 1, 0, hp: 1);
            BattleOutcome? ended = null;
            state.BattleEnded += o => ended = o;

            Use(state, knight, 1, 0);

            Assert.AreEqual(BattleOutcome.PlayerWon, state.Outcome);
            Assert.AreEqual(BattleOutcome.PlayerWon, ended);
            Assert.IsFalse(state.CanMove(state.Units[0]), "전투가 끝나면 행동 불가");
        }

        [Test]
        public void 아군을_모두_잃으면_패배()
        {
            // 마법사(1,0)가 (1,2)에 충격파 → 옆의 아군(1,1)이 아래로 밀려 마법사와 충돌, 둘 다 충돌 피해로 사망
            var state = Battle(
                "...",
                "...",
                "...",
                "...");
            var mage = Spawn(state, Team.Player, 1, 0, Shockwave, hp: 1);
            var ally = Spawn(state, Team.Player, 1, 1, hp: 1);
            Spawn(state, Team.Enemy, 0, 3, hp: 9);

            Use(state, mage, 1, 2);

            Assert.IsFalse(mage.IsAlive);
            Assert.IsFalse(ally.IsAlive);
            Assert.AreEqual(BattleOutcome.PlayerLost, state.Outcome);
        }
    }
}
