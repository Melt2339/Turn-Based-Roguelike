using System;
using System.Collections.Generic;

namespace TBR.Logic.Grid
{
    /// <summary>
    /// 전투 맵 격자. 화면 표시와 무관한 순수 데이터이며 View는 이 객체를 읽어서 그리기만 한다.
    /// </summary>
    public sealed class BattleGrid
    {
        public const char FloorChar = '.';
        public const char WallChar = '#';
        public const char ChasmChar = '_';

        private readonly Tile[,] tiles;

        public int Width { get; }
        public int Height { get; }

        /// <summary>칸 종류가 바뀌었을 때 발생. View가 구독해서 다시 그린다.</summary>
        public event Action<Tile> TileChanged;

        public BattleGrid(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width), "너비는 1 이상이어야 합니다.");
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height), "높이는 1 이상이어야 합니다.");

            Width = width;
            Height = height;
            tiles = new Tile[width, height];

            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    tiles[x, y] = new Tile(new GridPos(x, y), TileType.Floor);
        }

        public bool InBounds(GridPos pos)
        {
            return pos.X >= 0 && pos.X < Width && pos.Y >= 0 && pos.Y < Height;
        }

        public Tile GetTile(GridPos pos)
        {
            if (!InBounds(pos))
                throw new ArgumentOutOfRangeException(nameof(pos), $"{pos}는 격자 범위({Width}x{Height}) 밖입니다.");
            return tiles[pos.X, pos.Y];
        }

        public bool TryGetTile(GridPos pos, out Tile tile)
        {
            if (InBounds(pos))
            {
                tile = tiles[pos.X, pos.Y];
                return true;
            }
            tile = null;
            return false;
        }

        public void SetTileType(GridPos pos, TileType type)
        {
            Tile tile = GetTile(pos);
            if (tile.Type == type)
                return;

            tile.Type = type;
            TileChanged?.Invoke(tile);
        }

        public IEnumerable<Tile> AllTiles()
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    yield return tiles[x, y];
        }

        /// <summary>범위 안에 있는 상하좌우 이웃 좌표.</summary>
        public IEnumerable<GridPos> GetNeighbors(GridPos pos)
        {
            foreach (GridPos dir in GridPos.Directions4)
            {
                GridPos next = pos + dir;
                if (InBounds(next))
                    yield return next;
            }
        }

        /// <summary>칸 종류까지 똑같은 독립된 복사본. 이벤트 구독은 복사되지 않는다.</summary>
        public BattleGrid Clone()
        {
            var copy = new BattleGrid(Width, Height);
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    copy.tiles[x, y].Type = tiles[x, y].Type;
            return copy;
        }

        /// <summary>
        /// 문자열로 맵을 만든다. 첫 줄이 가장 위쪽(Y가 가장 큰 줄)이다.
        /// '.' 바닥, '#' 벽, '_' 낭떠러지.
        /// </summary>
        public static BattleGrid FromRows(params string[] rows)
        {
            if (rows == null || rows.Length == 0)
                throw new ArgumentException("맵 데이터가 비어 있습니다.", nameof(rows));

            int height = rows.Length;
            int width = rows[0].Length;
            var grid = new BattleGrid(width, height);

            for (int row = 0; row < height; row++)
            {
                string line = rows[row];
                if (line == null || line.Length != width)
                    throw new FormatException($"{row}번째 줄의 길이가 {width}가 아닙니다.");

                int y = height - 1 - row;
                for (int x = 0; x < width; x++)
                    grid.tiles[x, y].Type = ParseTile(line[x], x, row);
            }

            return grid;
        }

        private static TileType ParseTile(char c, int x, int row)
        {
            switch (c)
            {
                case FloorChar: return TileType.Floor;
                case WallChar: return TileType.Wall;
                case ChasmChar: return TileType.Chasm;
                default:
                    throw new FormatException($"알 수 없는 맵 문자 '{c}' ({row}번째 줄, {x}번째 칸)");
            }
        }
    }
}
