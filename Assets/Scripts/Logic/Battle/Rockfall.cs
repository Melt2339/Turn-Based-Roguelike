using System;
using System.Collections.Generic;
using System.Linq;
using TBR.Logic.Grid;

namespace TBR.Logic.Battle
{
    /// <summary>
    /// 낙석 (6-4b-3): Turn번째 적 턴에 정해진 칸들에 떨어지는 환경 공격. 그 턴의 내 차례 동안 칸이 미리 표시된다.
    /// 편을 가리지 않고 그 칸의 유닛 모두에게 피해 (적도, 건물도). 밀지 않는다.
    /// 적의 예고 공격이 끝난 직후, 적이 움직이기 전에 떨어진다 → 플레이어가 적을 밀어 넣을 수 있다.
    /// </summary>
    public sealed class Rockfall
    {
        public int Turn { get; }
        public IReadOnlyList<GridPos> Tiles { get; }
        public int Damage { get; }

        public Rockfall(int turn, IEnumerable<GridPos> tiles, int damage)
        {
            if (turn < 1) throw new ArgumentOutOfRangeException(nameof(turn), "낙석은 1턴 이후에만 올 수 있습니다.");
            if (damage < 1) throw new ArgumentOutOfRangeException(nameof(damage));
            Turn = turn;
            Tiles = tiles?.Distinct().ToArray() ?? throw new ArgumentNullException(nameof(tiles));
            if (Tiles.Count == 0) throw new ArgumentException("낙석 칸이 없습니다.", nameof(tiles));
            Damage = damage;
        }

        /// <summary>from에서 to까지 한 줄 (가로 또는 세로, 양 끝 포함).</summary>
        public static Rockfall Line(int turn, GridPos from, GridPos to, int damage)
        {
            if (from.X != to.X && from.Y != to.Y)
                throw new ArgumentException($"낙석 줄은 가로나 세로여야 합니다 ({from} → {to}).");

            var dir = new GridPos(Math.Sign(to.X - from.X), Math.Sign(to.Y - from.Y));
            var tiles = new List<GridPos> { from };
            for (GridPos pos = from; pos != to;)
            {
                pos += dir;
                tiles.Add(pos);
            }
            return new Rockfall(turn, tiles, damage);
        }
    }
}
