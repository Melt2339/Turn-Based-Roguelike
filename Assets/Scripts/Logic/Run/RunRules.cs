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

        /// <summary>건물 층수 상한. 1층 = 체력 1 (한 번 맞으면 무너짐).</summary>
        public const int MaxBuildingFloors = 3;

        /// <summary>폭발 통이 터질 때 주변 4칸 피해.</summary>
        public const int ExplosionDamage = 3;

        /// <summary>낙석 기본 피해 (전투 데이터에서 바꿀 수 있음).</summary>
        public const int RockfallDamage = 3;

        /// <summary>폭발 통. 체력 1 = 어떤 피해든 한 번 맞으면 터진다.</summary>
        public static readonly UnitData Barrel = new UnitData("폭발 통", 1, 0, null, UnitRole.Barrel);

        /// <summary>1층 건물. 기획 데이터가 아니라 규칙이므로 코드에 둔다.</summary>
        public static readonly UnitData Building = CreateBuilding(1);

        /// <summary>
        /// 층수만큼 체력을 가진 건물. 한 번 맞을 때마다 1층씩 무너지고 방어선이 1 깎인다.
        /// 여러 층 건물은 한 번 맞아도 남아 있어서, 전투 끝까지 지킬 대상이 사라지지 않게 한다.
        /// </summary>
        public static UnitData CreateBuilding(int floors)
        {
            if (floors < 1 || floors > MaxBuildingFloors)
                throw new System.ArgumentOutOfRangeException(nameof(floors), $"건물은 1~{MaxBuildingFloors}층입니다.");
            return new UnitData("건물", floors, 0, null, UnitRole.Building);
        }
    }
}
