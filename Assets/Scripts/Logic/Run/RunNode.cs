using System;
using System.Collections.Generic;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Run
{
    public enum RunNodeType
    {
        Battle,
        Rest
    }

    /// <summary>적 배치 하나.</summary>
    public sealed class UnitPlacement
    {
        public UnitData Data { get; }
        public GridPos Pos { get; }

        public UnitPlacement(UnitData data, GridPos pos)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            Pos = pos;
        }
    }

    /// <summary>전투 하나의 구성: 맵, 아군 시작 위치, 적 배치.</summary>
    public sealed class BattleSetup
    {
        public IReadOnlyList<string> MapRows { get; }
        public IReadOnlyList<GridPos> PlayerStarts { get; }
        public IReadOnlyList<UnitPlacement> Enemies { get; }

        public BattleSetup(IReadOnlyList<string> mapRows, IReadOnlyList<GridPos> playerStarts, IReadOnlyList<UnitPlacement> enemies)
        {
            MapRows = mapRows ?? throw new ArgumentNullException(nameof(mapRows));
            PlayerStarts = playerStarts ?? throw new ArgumentNullException(nameof(playerStarts));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            if (enemies.Count == 0)
                throw new ArgumentException("적이 없는 전투입니다.", nameof(enemies));
        }
    }

    /// <summary>한 판을 이루는 칸 하나 (전투 또는 회복소).</summary>
    public sealed class RunNode
    {
        public RunNodeType Type { get; }

        /// <summary>전투 칸일 때만 있다.</summary>
        public BattleSetup Battle { get; }

        private RunNode(RunNodeType type, BattleSetup battle)
        {
            Type = type;
            Battle = battle;
        }

        public static RunNode ForBattle(BattleSetup setup) =>
            new RunNode(RunNodeType.Battle, setup ?? throw new ArgumentNullException(nameof(setup)));

        public static RunNode ForRest() => new RunNode(RunNodeType.Rest, null);
    }
}
