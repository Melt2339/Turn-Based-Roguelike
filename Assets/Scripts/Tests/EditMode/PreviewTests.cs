using NUnit.Framework;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using static TBR.Tests.TestData;

namespace TBR.Tests
{
    public class PreviewTests
    {
        [Test]
        public void 복사본을_바꿔도_원본은_그대로()
        {
            var state = Battle("...._");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var enemy = Spawn(state, Team.Enemy, 1, 0, Tackle, hp: 5);
            state.SetIntent(enemy, GridPos.Left);

            BattleState copy = state.Clone();
            copy.TryUseSkill(copy.FindUnit(knight.Id), new GridPos(1, 0));
            copy.Grid.SetTileType(new GridPos(3, 0), TileType.Wall);

            Assert.AreEqual(5, enemy.Hp);
            Assert.AreEqual(new GridPos(1, 0), enemy.Pos);
            Assert.IsTrue(state.CanAct(knight));
            Assert.AreEqual(TileType.Floor, state.Grid.GetTile(new GridPos(3, 0)).Type);
            Assert.IsNotNull(state.GetIntent(enemy));

            Assert.AreEqual(3, copy.FindUnit(enemy.Id).Hp, "복사본에서는 실제로 맞았다");
        }

        [Test]
        public void 복사본은_Id_위치_체력_행동여부_예고가_같다()
        {
            var state = Battle(".....");
            var knight = Spawn(state, Team.Player, 0, 0, Bash, move: 3);
            var enemy = Spawn(state, Team.Enemy, 4, 0, Tackle, hp: 5);
            state.TryMove(knight, new GridPos(2, 0));
            state.SetIntent(enemy, GridPos.Left);

            BattleState copy = state.Clone();
            Unit k = copy.FindUnit(knight.Id);

            Assert.AreNotSame(knight, k);
            Assert.AreEqual(new GridPos(2, 0), k.Pos);
            Assert.IsTrue(k.HasMoved);
            Assert.AreSame(k, copy.GetUnitAt(new GridPos(2, 0)));
            Assert.AreEqual(GridPos.Left, copy.GetIntent(copy.FindUnit(enemy.Id)).Direction);
        }

        [Test]
        public void 미리보기는_원본을_바꾸지_않는다()
        {
            var state = Battle("....");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var enemy = Spawn(state, Team.Enemy, 1, 0, hp: 5);
            int events = 0;
            state.SkillUsed += _ => events++;

            ActionPreview preview = state.PreviewSkill(knight, new GridPos(1, 0));

            Assert.IsNotNull(preview);
            Assert.AreEqual(5, enemy.Hp);
            Assert.AreEqual(new GridPos(1, 0), enemy.Pos);
            Assert.IsTrue(state.CanAct(knight));
            Assert.AreEqual(0, events, "원본에서는 이벤트가 발생하지 않아야 한다");
        }

        [Test]
        public void 미리보기는_체력_변화와_밀릴_위치를_알려준다()
        {
            var state = Battle("....");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var enemy = Spawn(state, Team.Enemy, 1, 0, hp: 5);

            UnitOutcome outcome = state.PreviewSkill(knight, new GridPos(1, 0)).Outcomes[enemy.Id];

            Assert.AreEqual(5, outcome.HpBefore);
            Assert.AreEqual(3, outcome.HpAfter);
            Assert.AreEqual(new GridPos(2, 0), outcome.To);
            Assert.IsTrue(outcome.Moved);
            Assert.IsFalse(outcome.Died);
        }

        [Test]
        public void 미리보기는_낭떠러지_추락과_사망을_알려준다()
        {
            var state = Battle(".._");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            var enemy = Spawn(state, Team.Enemy, 1, 0, hp: 9);

            UnitOutcome outcome = state.PreviewSkill(knight, new GridPos(1, 0)).Outcomes[enemy.Id];

            Assert.IsTrue(outcome.Died);
            Assert.AreEqual(0, outcome.HpAfter);
            Assert.AreEqual(new GridPos(2, 0), outcome.To);
        }

        [Test]
        public void 충격파가_아군을_밀면_아군_피해로_판정한다()
        {
            // 마법사(0,0)가 (0,2)에 충격파 → 중심 옆의 아군(1,2)이 오른쪽으로 밀린다
            var state = Battle(
                "....",
                "....",
                "....");
            var mage = Spawn(state, Team.Player, 0, 0, Shockwave);
            Spawn(state, Team.Player, 1, 2);
            Spawn(state, Team.Enemy, 0, 2, hp: 5);

            ActionPreview preview = state.PreviewSkill(mage, new GridPos(0, 2));

            Assert.IsTrue(preview.AffectsTeam(Team.Player));
            Assert.IsTrue(preview.AffectsTeam(Team.Enemy));
        }

        [Test]
        public void 적만_맞는_공격은_아군_피해가_아니다()
        {
            var state = Battle("....");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            Spawn(state, Team.Enemy, 1, 0, hp: 5);

            Assert.IsFalse(state.PreviewSkill(knight, new GridPos(1, 0)).AffectsTeam(Team.Player));
        }

        [Test]
        public void 쓸_수_없는_공격은_미리보기도_없다()
        {
            var state = Battle("....");
            var knight = Spawn(state, Team.Player, 0, 0, Bash);
            Spawn(state, Team.Enemy, 3, 0);

            Assert.IsNull(state.PreviewSkill(knight, new GridPos(3, 0)));
        }
    }
}
