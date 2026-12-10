using System;
using System.Linq;
using TBR.Logic.Grid;
using TBR.Logic.Run;
using UnityEngine;

namespace TBR.View.Data
{
    /// <summary>전투 하나의 기획 데이터: 맵, 아군 시작 위치, 적 배치.</summary>
    [CreateAssetMenu(fileName = "Battle_", menuName = "TBR/Battle Definition")]
    public class BattleDefinition : ScriptableObject
    {
        [Serializable]
        public struct EnemySpawn
        {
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

        public BattleSetup ToSetup()
        {
            for (int i = 0; i < enemies.Length; i++)
                if (enemies[i].definition == null)
                    throw new InvalidOperationException($"{name}: Enemies {i}번 항목에 Definition이 비어 있습니다.");

            return new BattleSetup(
                mapRows.ToArray(),
                playerStarts.Select(p => new GridPos(p.x, p.y)).ToArray(),
                enemies.Select(e => new UnitPlacement(e.definition.ToData(), new GridPos(e.position.x, e.position.y))).ToArray());
        }
    }
}
