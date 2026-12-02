using System;
using System.Collections.Generic;

namespace TBR.Logic.Grid
{
    /// <summary>
    /// 격자 좌표. Logic 어셈블리는 Unity를 참조하지 않으므로 Vector2Int 대신 직접 정의한다.
    /// X는 오른쪽, Y는 위쪽(화면에서는 앞쪽)으로 증가한다.
    /// </summary>
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public readonly int X;
        public readonly int Y;

        public GridPos(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static readonly GridPos Zero = new GridPos(0, 0);
        public static readonly GridPos Up = new GridPos(0, 1);
        public static readonly GridPos Right = new GridPos(1, 0);
        public static readonly GridPos Down = new GridPos(0, -1);
        public static readonly GridPos Left = new GridPos(-1, 0);

        /// <summary>상, 우, 하, 좌 순서의 네 방향.</summary>
        public static readonly IReadOnlyList<GridPos> Directions4 = new[] { Up, Right, Down, Left };

        /// <summary>대각선 없이 이동할 때의 거리.</summary>
        public int ManhattanDistance(GridPos other)
        {
            return Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
        }

        public static GridPos operator +(GridPos a, GridPos b) => new GridPos(a.X + b.X, a.Y + b.Y);
        public static GridPos operator -(GridPos a, GridPos b) => new GridPos(a.X - b.X, a.Y - b.Y);
        public static GridPos operator *(GridPos a, int scale) => new GridPos(a.X * scale, a.Y * scale);
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);

        public bool Equals(GridPos other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridPos other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X}, {Y})";
    }
}
