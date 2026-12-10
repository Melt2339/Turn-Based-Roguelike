namespace TBR.Logic.Units
{
    /// <summary>유닛의 특수 역할. 승패 판정과 밀어내기 규칙이 달라진다.</summary>
    public enum UnitRole
    {
        Normal,

        /// <summary>
        /// 건물: 움직이지 않고 밀리지 않는다. 피해 크기와 상관없이 한 번 맞을 때마다 체력 1과 방어선 1이 깎인다.
        /// </summary>
        Building,

        /// <summary>
        /// 중요 인물: 호위 전투의 목표. 아군 편이고 조작할 수 있지만 공격하지 못한다.
        /// 죽으면 그 전투는 패배. 파티 구성원이 아니라 그 전투에만 나온다.
        /// </summary>
        Vip
    }
}
