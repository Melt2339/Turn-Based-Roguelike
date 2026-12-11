using System.Linq;
using NUnit.Framework;
using TBR.Logic.AI;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using static TBR.Tests.TestData;

namespace TBR.Tests
{
    public class EnemyAITests
    {
        [Test]
        public void 예고는_방향으로_저장되어_적이_밀리면_공격_위치도_움직인다()
        {
            var state = Battle(".....");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var slime = Spawn(state, Team.Enemy, 1, 0, Tackle, hp: 9);
            state.SetIntent(slime, GridPos.Right);

            CollectionAssert.AreEqual(new[] { new GridPos(2, 0) }, state.GetIntent(slime).GetDangerTiles(state));

            state.TryUseSkill(knight, new GridPos(1, 0)); // 슬라임을 (2,0)으로 밀어냄

            CollectionAssert.AreEqual(new[] { new GridPos(3, 0) }, state.GetIntent(slime).GetDangerTiles(state));
        }

        [Test]
        public void 예고한_공격이_실행되면_예고가_사라진다()
        {
            var state = Battle("....");
            var player = Spawn(state, Team.Player, 1, 0, hp: 3);
            var slime = Spawn(state, Team.Enemy, 0, 0, Tackle);
            state.SetIntent(slime, GridPos.Right);

            state.ResolveIntents();

            Assert.AreEqual(2, player.Hp);
            Assert.AreEqual(new GridPos(2, 0), player.Pos, "맞고 밀려남");
            Assert.AreEqual(0, state.Intents.Count);
        }

        [Test]
        public void 플레이어가_피하면_빗나간다()
        {
            var state = Battle("....");
            var player = Spawn(state, Team.Player, 1, 0, hp: 3, move: 3);
            var slime = Spawn(state, Team.Enemy, 0, 0, Tackle);
            state.SetIntent(slime, GridPos.Right);

            state.TryMove(player, new GridPos(3, 0));
            state.ResolveIntents();

            Assert.AreEqual(3, player.Hp);
        }

        [Test]
        public void 적의_공격은_적에게도_맞는다()
        {
            // 박쥐(0,0) → 오른쪽 초음파. 사이에 슬라임(2,0)이 끼어 있으면 슬라임이 맞는다
            var state = Battle(".....");
            var bat = Spawn(state, Team.Enemy, 0, 0, Sonic);
            var slime = Spawn(state, Team.Enemy, 2, 0, hp: 3);
            var player = Spawn(state, Team.Player, 4, 0, hp: 3);
            state.SetIntent(bat, GridPos.Right);

            state.ResolveIntents();

            Assert.AreEqual(2, slime.Hp);
            Assert.AreEqual(3, player.Hp);
        }

        [Test]
        public void 예고한_적이_죽으면_예고도_사라진다()
        {
            var state = Battle("...");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var slime = Spawn(state, Team.Enemy, 1, 0, Tackle, hp: 2);
            Spawn(state, Team.Enemy, 2, 0, hp: 9);   // 다른 적이 남아 있어야 전투가 계속된다
            state.SetIntent(slime, GridPos.Left);

            state.TryUseSkill(knight, new GridPos(1, 0));

            Assert.IsFalse(slime.IsAlive);
            Assert.IsNull(state.GetIntent(slime));
        }

        [Test]
        public void AI는_플레이어_옆으로_다가가서_플레이어를_노린다()
        {
            var state = Battle(
                ".....",
                ".....",
                ".....");
            var player = Spawn(state, Team.Player, 0, 0, hp: 3);
            var slime = Spawn(state, Team.Enemy, 4, 2, Tackle, move: 5);

            EnemyAI.PlanTurn(state, allowMove: true);

            EnemyIntent intent = state.GetIntent(slime);
            Assert.IsNotNull(intent, "예고가 있어야 한다");
            Assert.AreEqual(player.Pos, intent.FindImpact(state), "플레이어 칸을 노린다");
            Assert.AreEqual(1, slime.Pos.ManhattanDistance(player.Pos));
        }

        [Test]
        public void AI는_자기편을_맞히는_공격을_고르지_않는다()
        {
            // 박쥐(이동 불가) 오른쪽에는 자기편, 위쪽 직선에는 플레이어 → 위쪽을 노려야 한다
            var state = Battle(
                "#.#",
                "#.#",
                "...");
            var bat = Spawn(state, Team.Enemy, 1, 0, Sonic, move: 0);
            Spawn(state, Team.Enemy, 2, 0, hp: 9, move: 0);
            var player = Spawn(state, Team.Player, 1, 2, hp: 3);

            EnemyAI.PlanTurn(state, allowMove: true);

            Assert.AreEqual(player.Pos, state.GetIntent(bat).FindImpact(state));
        }

        [Test]
        public void AI는_다른_적이_예고한_공격_경로로_걸어_들어가지_않는다()
        {
            // 박쥐가 먼저 위쪽 직선(1,1)~(1,2)를 예고한다.
            // 다음 적은 (1,1)로 가면 플레이어에게 가까워지지만, 박쥐의 사격 경로라 들어가면 안 된다.
            var state = Battle(
                "#.#",
                "#.#",
                "...");
            var bat = Spawn(state, Team.Enemy, 1, 0, Sonic, move: 0);
            var ally = Spawn(state, Team.Enemy, 2, 0, hp: 9, move: 3);
            var player = Spawn(state, Team.Player, 1, 2, hp: 3);

            EnemyAI.PlanTurn(state, allowMove: true);

            Assert.AreNotEqual(new GridPos(1, 1), ally.Pos);
            Assert.AreEqual(player.Pos, state.GetIntent(bat).FindImpact(state), "박쥐 공격이 여전히 플레이어에게 닿아야 한다");
        }

        // 2026-12-11 플레이 버그: 벽 너머에 건물이 있으면 직선 거리가 가까워서 벽 앞에 붙은 채 벽만 쳤다

        private static BattleState WallBetween(out Unit slime, int slimeMove)
        {
            // 슬라임(2,2)과 건물(2,0) 사이가 벽으로 막혀 있다. 돌아가려면 양옆 끝으로 가야 한다
            var state = Battle(
                ".....",
                ".###.",
                ".....");
            state.SpawnUnit(TBR.Logic.Run.RunRules.Building, Team.Neutral, new GridPos(2, 0));
            slime = Spawn(state, Team.Enemy, 2, 2, Tackle, move: slimeMove);
            return state;
        }

        [Test]
        public void AI는_벽_너머_대상에게_벽을_돌아서_다가간다()
        {
            BattleState state = WallBetween(out Unit slime, slimeMove: 2);

            EnemyAI.PlanTurn(state, allowMove: true);

            Assert.IsTrue(slime.Pos == new GridPos(0, 2) || slime.Pos == new GridPos(4, 2),
                $"벽을 돌아가는 길로 가야 한다 (지금 {slime.Pos})");
        }

        [Test]
        public void AI는_아무것도_맞지_않는_공격은_예고하지_않는다()
        {
            BattleState state = WallBetween(out Unit slime, slimeMove: 0);

            EnemyAI.PlanTurn(state, allowMove: true);

            Assert.IsNull(state.GetIntent(slime), "벽이나 빈칸을 치는 예고는 하지 않는다");
        }

        [Test]
        public void 적_턴은_예고_실행_후_새로_예고한다()
        {
            var state = Battle(
                ".....",
                ".....");
            var player = Spawn(state, Team.Player, 1, 0, hp: 5);
            var slime = Spawn(state, Team.Enemy, 0, 0, Tackle, move: 2);
            state.SetIntent(slime, GridPos.Right);

            EnemyTurn.Execute(state);

            Assert.AreEqual(4, player.Hp, "지난 예고가 실행됨");
            Assert.IsNotNull(state.GetIntent(slime), "다음 공격을 새로 예고함");
            Assert.AreEqual(player.Pos, state.GetIntent(slime).FindImpact(state));
        }

        [Test]
        public void 적의_공격으로_아군이_전멸하면_패배하고_남은_예고는_실행되지_않는다()
        {
            var state = Battle("....");
            var player = Spawn(state, Team.Player, 1, 0, hp: 1);
            var slime1 = Spawn(state, Team.Enemy, 0, 0, Tackle);
            var slime2 = Spawn(state, Team.Enemy, 3, 0, Tackle, hp: 1);
            state.SetIntent(slime1, GridPos.Right);
            state.SetIntent(slime2, GridPos.Left);

            int attacks = 0;
            state.SkillUsed += _ => attacks++;
            state.ResolveIntents();

            Assert.IsFalse(player.IsAlive);
            Assert.AreEqual(BattleOutcome.PlayerLost, state.Outcome);
            Assert.AreEqual(1, attacks);
        }

        [Test]
        public void 스킬이_없는_유닛이나_대각선_방향은_예고할_수_없다()
        {
            var state = Battle("...");
            var noSkill = Spawn(state, Team.Enemy, 0, 0);
            var slime = Spawn(state, Team.Enemy, 2, 0, Tackle);

            Assert.Throws<System.InvalidOperationException>(() => state.SetIntent(noSkill, GridPos.Right));
            Assert.Throws<System.ArgumentException>(() => state.SetIntent(slime, new GridPos(1, 1)));
            Assert.IsTrue(state.Intents.All(i => i.Unit != noSkill));
            Assert.AreEqual(SkillShape.Melee, slime.Skill.Shape);
        }
    }
}
