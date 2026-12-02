using System;
using TBR.Logic.Grid;

namespace TBR.Logic.Units
{
    /// <summary>
    /// 전투 중인 유닛 하나의 상태. 위치와 체력 변경은 BattleState를 통해서만 일어난다.
    /// 능력치는 3단계에서 ScriptableObject 데이터로 옮긴다.
    /// </summary>
    public sealed class Unit
    {
        public int Id { get; }
        public string Name { get; }
        public Team Team { get; }
        public int MaxHp { get; }
        public int MoveRange { get; }

        public GridPos Pos { get; internal set; }
        public int Hp { get; internal set; }
        public bool HasMoved { get; internal set; }

        public bool IsAlive => Hp > 0;

        public Unit(int id, string name, Team team, int maxHp, int moveRange, GridPos pos)
        {
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (moveRange < 0) throw new ArgumentOutOfRangeException(nameof(moveRange));

            Id = id;
            Name = name;
            Team = team;
            MaxHp = maxHp;
            MoveRange = moveRange;
            Pos = pos;
            Hp = maxHp;
        }

        public override string ToString() => $"{Name}#{Id}({Team}) {Pos} HP {Hp}/{MaxHp}";
    }
}
