namespace TBR.View.Grid
{
    public enum TileHighlight
    {
        None,

        /// <summary>선택한 유닛이 서 있는 칸.</summary>
        Origin,

        /// <summary>이동 가능한 칸.</summary>
        MoveRange,

        /// <summary>공격할 수 있는 칸.</summary>
        AttackRange,

        /// <summary>공격할 수 있지만 아군이 피해를 입거나 밀리는 칸.</summary>
        AttackAlly
    }
}
