using NUnit.Framework;
using TBR.Logic.Grid;

namespace TBR.Tests
{
    public class GridPosTests
    {
        [Test]
        public void 같은_좌표는_같다()
        {
            Assert.AreEqual(new GridPos(2, 3), new GridPos(2, 3));
            Assert.IsTrue(new GridPos(2, 3) == new GridPos(2, 3));
            Assert.IsTrue(new GridPos(2, 3) != new GridPos(3, 2));
        }

        [Test]
        public void 더하기와_빼기()
        {
            Assert.AreEqual(new GridPos(3, 5), new GridPos(1, 2) + new GridPos(2, 3));
            Assert.AreEqual(new GridPos(-1, -1), new GridPos(1, 2) - new GridPos(2, 3));
            Assert.AreEqual(new GridPos(0, 3), GridPos.Up * 3);
        }

        [Test]
        public void 맨해튼_거리()
        {
            Assert.AreEqual(7, new GridPos(0, 0).ManhattanDistance(new GridPos(3, 4)));
            Assert.AreEqual(0, new GridPos(5, 5).ManhattanDistance(new GridPos(5, 5)));
        }

        [Test]
        public void 네_방향은_서로_다르다()
        {
            Assert.AreEqual(4, GridPos.Directions4.Count);
            CollectionAssert.AllItemsAreUnique(GridPos.Directions4);
        }
    }
}
