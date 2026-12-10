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
    }
}
