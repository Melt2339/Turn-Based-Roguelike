namespace TBR.Logic.Grid
{
    /// <summary>격자 한 칸의 상태. 유닛 점유 정보는 2단계에서 추가한다.</summary>
    public sealed class Tile
    {
        public GridPos Pos { get; }
        public TileType Type { get; internal set; }

        public Tile(GridPos pos, TileType type)
        {
            Pos = pos;
            Type = type;
        }

        public bool IsWalkable => Type == TileType.Floor;
    }
}
