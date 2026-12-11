using System;
using System.Linq;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Run;
using UnityEngine;

namespace TBR.View.Data
{
    /// <summary>전투 하나의 기획 데이터: 맵, 아군 시작 위치, 적 배치, 승리 조건, 건물, 중요 인물, 증원.</summary>
    [CreateAssetMenu(fileName = "Battle_", menuName = "TBR/Battle Definition")]
    public class BattleDefinition : ScriptableObject
    {
        [Serializable]
        public struct EnemySpawn
        {
            public UnitDefinition definition;
            public Vector2Int position;
        }

        [Serializable]
        public struct BuildingEntry
        {
            public Vector2Int position;
            [Tooltip("층수 = 체력. 한 번 맞을 때마다 1층씩 무너지고 방어선 -1 (1~3층)")]
            [Range(1, RunRules.MaxBuildingFloors)] public int floors;
        }

        [Serializable]
        public struct RockfallEntry
        {
            [Tooltip("이 번호의 적 턴에 떨어짐 (그 턴의 내 차례 동안 칸이 표시됨)")]
            [Min(1)] public int turn;
            [Tooltip("from~to 한 줄 (가로 또는 세로)")]
            public Vector2Int from;
            public Vector2Int to;
            [Tooltip("0이면 기본값(RunRules.RockfallDamage)")]
            [Min(0)] public int damage;
        }

        [Serializable]
        public struct ReinforcementEntry
        {
            [Tooltip("이 번호의 적 턴이 끝날 때 등장 (그 턴의 내 차례 동안 등장 칸이 표시됨)")]
            [Min(1)] public int turn;
            public UnitDefinition definition;
            public Vector2Int position;
        }

        [Tooltip("첫 줄이 맵의 가장 위쪽. '.' 바닥, '#' 벽, '_' 낭떠러지")]
        [SerializeField] private string[] mapRows =
        {
            "........",
            "........",
            "........",
            "........",
            "........",
            "........",
            "........",
            "........"
        };

        [Tooltip("파티 순서대로 배치된다 (기사, 궁수, 마법사 순)")]
        [SerializeField] private Vector2Int[] playerStarts = { new Vector2Int(1, 0), new Vector2Int(3, 0), new Vector2Int(5, 0) };

        [SerializeField] private EnemySpawn[] enemies = Array.Empty<EnemySpawn>();

        [Header("승리 조건")]
        [SerializeField] private ObjectiveType objective = ObjectiveType.Eliminate;

        [Tooltip("Survive일 때: 버텨야 하는 턴 수")]
        [SerializeField, Min(1)] private int surviveTurns = 4;

        [Tooltip("Escort일 때: 중요 인물이 도착해야 하는 칸")]
        [SerializeField] private Vector2Int[] goalTiles = Array.Empty<Vector2Int>();

        [Tooltip("Escort일 때: 중요 인물 (역할이 Vip인 유닛)")]
        [SerializeField] private UnitDefinition vip;
        [SerializeField] private Vector2Int vipStart;

        [Header("지켜야 할 건물 (맞으면 방어선 -1)")]
        [SerializeField] private BuildingEntry[] buildings = Array.Empty<BuildingEntry>();

        [Header("위험 지형")]
        [Tooltip("폭발 통: 맞으면 터져서 주변 4칸 피해")]
        [SerializeField] private Vector2Int[] barrels = Array.Empty<Vector2Int>();
        [SerializeField] private RockfallEntry[] rockfalls = Array.Empty<RockfallEntry>();

        [Header("증원")]
        [SerializeField] private ReinforcementEntry[] reinforcements = Array.Empty<ReinforcementEntry>();

        public BattleSetup ToSetup()
        {
            for (int i = 0; i < enemies.Length; i++)
                if (enemies[i].definition == null)
                    throw new InvalidOperationException($"{name}: Enemies {i}번 항목에 Definition이 비어 있습니다.");

            for (int i = 0; i < reinforcements.Length; i++)
                if (reinforcements[i].definition == null)
                    throw new InvalidOperationException($"{name}: Reinforcements {i}번 항목에 Definition이 비어 있습니다.");

            BattleObjective battleObjective;
            switch (objective)
            {
                case ObjectiveType.Survive: battleObjective = BattleObjective.Survive(surviveTurns); break;
                case ObjectiveType.Escort: battleObjective = BattleObjective.Escort(goalTiles.Select(ToPos)); break;
                default: battleObjective = BattleObjective.Eliminate(); break;
            }

            UnitPlacement vipPlacement = null;
            if (objective == ObjectiveType.Escort)
            {
                if (vip == null)
                    throw new InvalidOperationException($"{name}: 호위 전투인데 Vip가 비어 있습니다.");
                vipPlacement = new UnitPlacement(vip.ToData(), ToPos(vipStart));
            }

            return new BattleSetup(
                mapRows.ToArray(),
                playerStarts.Select(ToPos).ToArray(),
                enemies.Select(e => new UnitPlacement(e.definition.ToData(), ToPos(e.position))).ToArray(),
                battleObjective,
                buildings.Select(b => new UnitPlacement(RunRules.CreateBuilding(Math.Max(1, b.floors)), ToPos(b.position))).ToArray(),
                vipPlacement,
                reinforcements.Select(r => new Reinforcement(r.turn, r.definition.ToData(), ToPos(r.position))).ToArray(),
                barrels.Select(ToPos).ToArray(),
                rockfalls.Select(r => Rockfall.Line(r.turn, ToPos(r.from), ToPos(r.to),
                    r.damage > 0 ? r.damage : RunRules.RockfallDamage)).ToArray());
        }

        private static GridPos ToPos(Vector2Int v) => new GridPos(v.x, v.y);
    }
}
