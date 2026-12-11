using TBR.Logic.Combat;
using TBR.Logic.Grid;

namespace TBR.Logic.Units
{
    /// <summary>
    /// 전투 중인 유닛 하나의 상태. 위치와 체력 변경은 BattleState를 통해서만 일어난다.
    /// </summary>
    public sealed class Unit
    {
        public int Id { get; }
        public UnitData Data { get; }
        public Team Team { get; }

        public GridPos Pos { get; internal set; }
        public int Hp { get; internal set; }
        public bool HasMoved { get; internal set; }
        public bool HasActed { get; internal set; }

        public string Name => Data.Name;
        public int MaxHp => Data.MaxHp;
        public int MoveRange => Data.MoveRange;
        public SkillData Skill => Data.Skill;
        public bool IsAlive => Hp > 0;
        public UnitRole Role => Data.Role;

        /// <summary>플레이어가 지켜야 하는 쪽 (아군, 중요 인물, 건물).</summary>
        public bool IsFriendlyToPlayer => Team != Team.Enemy && Role != UnitRole.Barrel;

        /// <summary>전투 승패를 좌우하는 일반 아군 (파티 구성원).</summary>
        public bool IsPartyMember => Team == Team.Player && Role == UnitRole.Normal;

        public Unit(int id, UnitData data, Team team, GridPos pos)
        {
            Id = id;
            Data = data ?? throw new System.ArgumentNullException(nameof(data));
            Team = team;
            Pos = pos;
            Hp = data.MaxHp;
        }

        public override string ToString() => $"{Name}#{Id}({Team}) {Pos} HP {Hp}/{MaxHp}";
    }
}
