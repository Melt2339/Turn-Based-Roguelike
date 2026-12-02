namespace TBR.Logic.Combat
{
    public enum SkillShape
    {
        /// <summary>바로 옆 칸의 유닛을 친다. 공격 방향으로 밀어낸다.</summary>
        Melee,

        /// <summary>직선으로 쏴서 처음 만나는 유닛을 맞힌다. 벽에 막힌다.</summary>
        Projectile,

        /// <summary>직선 방향의 칸을 장애물 너머로 지정한다. 중심에 피해, 주변 4칸을 바깥으로 밀어낸다.</summary>
        Artillery
    }
}
