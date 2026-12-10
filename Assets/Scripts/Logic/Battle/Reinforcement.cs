using System;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Battle
{
    /// <summary>
    /// 전투 중에 나타나는 적. Turn번째 적 턴이 끝날 때 등장하며, 그 턴의 플레이어 차례 동안 등장 칸이 미리 표시된다.
    /// 등장 칸에 누군가 서 있으면 등장이 취소되고, 서 있던 유닛은 충돌 피해를 입는다 (막을지 말지가 선택이 된다).
    /// </summary>
    public sealed class Reinforcement
    {
        public int Turn { get; }
        public UnitData Data { get; }
        public GridPos Pos { get; }

        public Reinforcement(int turn, UnitData data, GridPos pos)
        {
            if (turn < 1) throw new ArgumentOutOfRangeException(nameof(turn), "증원은 1턴 이후에만 올 수 있습니다.");
            Turn = turn;
            Data = data ?? throw new ArgumentNullException(nameof(data));
            Pos = pos;
        }
    }
}
