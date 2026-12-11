namespace TBR.Logic.Combat
{
    public enum SkillShape
    {
        /// <summary>바로 옆 칸의 유닛을 친다. 공격 방향으로 밀어낸다.</summary>
        Melee,

        /// <summary>직선으로 쏴서 처음 만나는 유닛을 맞힌다. 벽에 막힌다.</summary>
        Projectile,

        /// <summary>직선 방향의 칸을 장애물 너머로 지정한다. 중심에 피해, 주변 4칸을 바깥으로 밀어낸다.</summary>
        Artillery,

        /// <summary>휩쓸기 (6-4b-2): 바로 앞 칸과 그 양옆, 가로 3칸에 피해. 맞은 유닛을 공격 방향으로 밀어낸다.</summary>
        Sweep,

        /// <summary>관통 광선 (6-4b-2): 직선으로 최대 사거리까지 줄 전체에 피해. 유닛을 꿰뚫고 벽에서 멈춘다. 밀지 않는다.</summary>
        Beam
    }
}
