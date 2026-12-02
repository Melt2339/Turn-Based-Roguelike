using System;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using TBR.View.Battle;
using TBR.View.Grid;
using TBR.View.Units;
using UnityEngine;

namespace TBR.View
{
    /// <summary>
    /// 전투 씬 진입점. Logic 객체(격자, 전투 상태, 턴)를 만들고 View에 연결한다.
    /// 지금은 테스트용 맵과 유닛을 인스펙터에서 받는다. 이후 단계에서 데이터 에셋으로 바뀐다.
    /// </summary>
    public class BattleBootstrap : MonoBehaviour
    {
        [Serializable]
        private struct UnitSpawn
        {
            public string name;
            public Team team;
            public Vector2Int position;
            public int maxHp;
            public int moveRange;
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

        [SerializeField] private UnitSpawn[] spawns =
        {
            new UnitSpawn { name = "Knight", team = Team.Player, position = new Vector2Int(1, 0), maxHp = 3, moveRange = 3 },
            new UnitSpawn { name = "Archer", team = Team.Player, position = new Vector2Int(3, 0), maxHp = 2, moveRange = 3 },
            new UnitSpawn { name = "Mage",   team = Team.Player, position = new Vector2Int(5, 0), maxHp = 2, moveRange = 4 },
            new UnitSpawn { name = "Slime",  team = Team.Enemy,  position = new Vector2Int(4, 6), maxHp = 2, moveRange = 2 },
            new UnitSpawn { name = "Bat",    team = Team.Enemy,  position = new Vector2Int(6, 7), maxHp = 1, moveRange = 4 },
        };

        private void Start()
        {
            BattleState state;
            try
            {
                var grid = BattleGrid.FromRows(mapRows);
                state = new BattleState(grid);
                foreach (UnitSpawn spawn in spawns)
                    state.SpawnUnit(spawn.name, spawn.team, spawn.maxHp, spawn.moveRange,
                        new GridPos(spawn.position.x, spawn.position.y));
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

            turns.StartBattle();
        }
    }
}
