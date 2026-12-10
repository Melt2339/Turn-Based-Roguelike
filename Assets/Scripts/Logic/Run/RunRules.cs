using TBR.Logic.Units;

namespace TBR.Logic.Run
{
    /// <summary>
    /// 한 판 진행 규칙 수치. 플레이테스트하며 조정할 값들을 한곳에 모아 둔다.
    /// </summary>
    public static class RunRules
    {
        /// <summary>회복소에서 아군 전원이 회복하는 양 (최대 체력을 넘지 않음).</summary>
        public const int RestHeal = 5;

        /// <summary>
        /// 전투에서 쓰러진 아군이 다음 전투에 돌아올 때의 체력.
        /// 영구 사망이 아니다. 3명뿐인 파티에서 영구 사망이면 한 번의 실수로 판 전체가 무너진다.
        /// </summary>
        public const int ReviveHp = 3;

        /// <summary>판을 시작할 때 방어선. 건물이 한 번 맞을 때마다 1 깎이고, 0이 되면 판 패배.</summary>
        public const int StartDefense = 5;

        /// <summary>방어선 최대치 (카드로 올릴 수 있는 한계).</summary>
        public const int MaxDefense = 7;

        /// <summary>건물 데이터. 체력 1 = 한 번 맞으면 무너진다. 기획 데이터가 아니라 규칙이므로 코드에 둔다.</summary>
        public static readonly UnitData Building = new UnitData("건물", 1, 0, null, UnitRole.Building);
    }
}
