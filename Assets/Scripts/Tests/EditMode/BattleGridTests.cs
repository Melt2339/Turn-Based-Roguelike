using System;
using System.Linq;
using NUnit.Framework;
using TBR.Logic.Grid;

namespace TBR.Tests
{
    public class BattleGridTests
    {
        [Test]
        public void 새_격자는_모두_바닥이다()
        {
            var grid = new BattleGrid(4, 3);

            Assert.AreEqual(12, grid.AllTiles().Count());
            Assert.IsTrue(grid.AllTiles().All(t => t.Type == TileType.Floor));
        }

        [Test]
        public void 크기가_0이면_예외()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BattleGrid(0, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BattleGrid(5, -1));
        }

        [Test]
        public void 범위_판정()
        {
            var grid = new BattleGrid(8, 8);

            Assert.IsTrue(grid.InBounds(new GridPos(0, 0)));
            Assert.IsTrue(grid.InBounds(new GridPos(7, 7)));
            Assert.IsFalse(grid.InBounds(new GridPos(8, 0)));
            Assert.IsFalse(grid.InBounds(new GridPos(0, -1)));
        }

        [Test]
        public void 범위_밖_칸을_가져오면_예외()
        {
            var grid = new BattleGrid(3, 3);

            Assert.Throws<ArgumentOutOfRangeException>(() => grid.GetTile(new GridPos(3, 0)));
            Assert.IsFalse(grid.TryGetTile(new GridPos(-1, 0), out _));
        }

        [Test]
        public void 모서리_칸의_이웃은_2개()
        {
            var grid = new BattleGrid(5, 5);

            Assert.AreEqual(2, grid.GetNeighbors(new GridPos(0, 0)).Count());
            Assert.AreEqual(3, grid.GetNeighbors(new GridPos(2, 0)).Count());
            Assert.AreEqual(4, grid.GetNeighbors(new GridPos(2, 2)).Count());
        }

        [Test]
        public void 문자열_맵은_첫_줄이_가장_위쪽이다()
        {
            var grid = BattleGrid.FromRows(
                "#..",
                "...",
                "._.");

            Assert.AreEqual(3, grid.Width);
            Assert.AreEqual(3, grid.Height);
            Assert.AreEqual(TileType.Wall, grid.GetTile(new GridPos(0, 2)).Type);
            Assert.AreEqual(TileType.Chasm, grid.GetTile(new GridPos(1, 0)).Type);
            Assert.AreEqual(TileType.Floor, grid.GetTile(new GridPos(0, 0)).Type);
        }

        [Test]
        public void 줄_길이가_다르거나_모르는_문자면_예외()
        {
            Assert.Throws<FormatException>(() => BattleGrid.FromRows("...", ".."));
            Assert.Throws<FormatException>(() => BattleGrid.FromRows("..X"));
        }

        [Test]
        public void 벽과_낭떠러지는_이동_불가()
        {
            var grid = BattleGrid.FromRows("._#");

            Assert.IsTrue(grid.GetTile(new GridPos(0, 0)).IsWalkable);
            Assert.IsFalse(grid.GetTile(new GridPos(1, 0)).IsWalkable);
            Assert.IsFalse(grid.GetTile(new GridPos(2, 0)).IsWalkable);
        }

        [Test]
        public void 칸_종류가_바뀌면_이벤트가_한_번_발생()
        {
            var grid = new BattleGrid(3, 3);
            int count = 0;
            grid.TileChanged += _ => count++;

            grid.SetTileType(new GridPos(1, 1), TileType.Wall);
            grid.SetTileType(new GridPos(1, 1), TileType.Wall); // 같은 값이면 무시

            Assert.AreEqual(1, count);
            Assert.AreEqual(TileType.Wall, grid.GetTile(new GridPos(1, 1)).Type);
        }
    }
}
