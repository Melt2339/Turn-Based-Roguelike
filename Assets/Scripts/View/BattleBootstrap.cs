using System;
using TBR.Logic.AI;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using TBR.View.Battle;
using TBR.View.Data;
using TBR.View.Grid;
using TBR.View.Units;
using UnityEngine;

namespace TBR.View
{
    /// <summary>
    /// 전투 씬 진입점. 기획 데이터(ScriptableObject)를 Logic 데이터로 바꿔서 전투를 만들고 View에 연결한다.
    /// 맵은 아직 인스펙터 문자열이며, 이후 단계에서 맵 데이터 에셋으로 바뀐다.
    /// </summary>
    public class BattleBootstrap : MonoBehaviour
    {
        [Serializable]
        private struct UnitSpawn
        {
            public UnitDefinition definition;
            public Team team;
            public Vector2Int position;
        }

        [SerializeField] private GridView gridView;
        [SerializeField] private UnitsView unitsView;
        [SerializeField] private BattleController battleController;

        [Tooltip("첫 줄이 맵의 가장 위쪽. '.' 바닥, '#' 벽, '_' 낭떠러지")]
        [SerializeField] private string[] mapRows =
        {
            "........",
            "..#.....",
            "..#..__.",
            "........",
            "....#...",
            ".__.....",
            "......#.",
            "........"
        };

        [SerializeField] private UnitSpawn[] spawns = Array.Empty<UnitSpawn>();

        private void Start()
        {
            BattleState state;
            try
            {
                state = new BattleState(BattleGrid.FromRows(mapRows));

                for (int i = 0; i < spawns.Length; i++)
                {
                    UnitSpawn spawn = spawns[i];
                    if (spawn.definition == null)
                        throw new InvalidOperationException($"Spawns {i}번 항목에 Definition이 비어 있습니다.");

                    state.SpawnUnit(spawn.definition.ToData(), spawn.team,
                        new GridPos(spawn.position.x, spawn.position.y));
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[BattleBootstrap] 전투 데이터 오류: {e.Message}", this);
                return;
            }

            var turns = new TurnManager(state);

            gridView.Build(state.Grid);
            unitsView.Bind(state);
            battleController.Initialize(state, turns);

            // 적이 먼저 첫 공격을 예고한 상태로 플레이어 턴 시작
            EnemyTurn.PlanOpening(state);
            turns.StartBattle();
        }
    }
}
