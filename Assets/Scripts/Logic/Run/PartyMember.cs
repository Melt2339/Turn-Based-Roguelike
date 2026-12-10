using TBR.Logic.Units;

namespace TBR.Logic.Run
{
    /// <summary>한 판 동안 유지되는 아군 하나. 체력이 전투에서 전투로 이어진다.</summary>
    public sealed class PartyMember
    {
        /// <summary>카드 효과가 붙기 전의 원래 수치.</summary>
        public UnitData BaseData { get; }

        /// <summary>카드 효과(능력치 수정)가 반영된 실제 수치. RunState가 갱신한다.</summary>
        public UnitData Data { get; internal set; }

        public int Hp { get; internal set; }

        /// <summary>지난 전투에서 쓰러짐. 다음 전투에는 RunRules.ReviveHp로 복귀한다.</summary>
        public bool IsDown => Hp <= 0;

        public string Name => Data.Name;
        public int MaxHp => Data.MaxHp;

        internal PartyMember(UnitData data)
        {
            BaseData = data;
            Data = data;
            Hp = data.MaxHp;
        }

        public override string ToString() => IsDown ? $"{Name} 쓰러짐" : $"{Name} {Hp}/{MaxHp}";
    }
}
