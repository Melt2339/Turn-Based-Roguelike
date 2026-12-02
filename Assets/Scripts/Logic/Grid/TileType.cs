namespace TBR.Logic.Grid
{
    public enum TileType
    {
        /// <summary>일반 바닥. 이동 가능.</summary>
        Floor,

        /// <summary>벽. 이동 불가, 밀려온 유닛은 부딪힌다.</summary>
        Wall,

        /// <summary>낭떠러지. 이동 불가, 밀려 떨어지면 즉사(이후 단계에서 구현).</summary>
        Chasm
    }
}
