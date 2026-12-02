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
