using System.Collections;
using System.Collections.Generic;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using TBR.View.Grid;
using TBR.View.Units;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TBR.View.Battle
{
    /// <summary>
    /// 플레이어 입력을 Logic 명령으로 바꾸는 역할.
    /// 유닛 클릭 → 이동 범위 표시 → 범위 안 칸 클릭 → 이동. Space로 턴 종료.
    /// 판정은 전부 Logic(BattleState)이 하고, 여기서는 결과를 보여주기만 한다.
    /// </summary>
    public class BattleController : MonoBehaviour
    {
        [SerializeField] private GridView gridView;
        [SerializeField] private UnitsView unitsView;
        [SerializeField] private TileSelector tileSelector;
        [Tooltip("적 턴 자리 표시용 대기 시간. 4단계에서 적 AI로 교체")]
        [SerializeField] private float enemyTurnPlaceholderSeconds = 0.5f;

        private readonly List<TileView> highlightedTiles = new List<TileView>();
        private BattleState state;
        private TurnManager turns;
        private Unit selectedUnit;
        private MoveRange selectedRange;

        private bool InputLocked => turns == null || turns.Phase != TurnPhase.Player || unitsView.IsAnimating;

        public void Initialize(BattleState battleState, TurnManager turnManager)
        {
            state = battleState;
            turns = turnManager;

            tileSelector.TileClicked += OnTileClicked;
            tileSelector.SelectionCleared += ClearUnitSelection;
            turns.PhaseStarted += OnPhaseStarted;
        }

        private void OnDestroy()
        {
            if (tileSelector != null)
            {
                tileSelector.TileClicked -= OnTileClicked;
                tileSelector.SelectionCleared -= ClearUnitSelection;
            }
            if (turns != null)
                turns.PhaseStarted -= OnPhaseStarted;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame && !InputLocked)
            {
                tileSelector.ClearSelection();
                ClearUnitSelection();
                turns.EndPlayerTurn();
            }
        }

        private void OnTileClicked(GridPos pos)
        {
            if (InputLocked)
            {
                tileSelector.ClearSelection();
                return;
            }

            Unit clicked = state.GetUnitAt(pos);

            // 1) 유닛을 선택한 상태에서 이동 가능한 칸을 클릭 → 이동
            if (selectedUnit != null && clicked == null && selectedRange.CanReach(pos))
            {
                Unit mover = selectedUnit;
                tileSelector.ClearSelection();
                ClearUnitSelection();
                state.TryMove(mover, pos);
                return;
            }

            // 2) 아직 움직이지 않은 아군 유닛 클릭 → 선택
            if (clicked != null && clicked.Team == Team.Player && state.CanMove(clicked))
            {
                SelectUnit(clicked);
                return;
            }

            // 3) 그 외 → 선택 해제
            ClearUnitSelection();
        }

        private void SelectUnit(Unit unit)
        {
            ClearUnitSelection();

            selectedUnit = unit;
            selectedRange = state.GetMoveRange(unit);

            foreach (GridPos pos in selectedRange.Destinations)
            {
                TileView view = gridView.GetView(pos);
                if (view == null) continue;
                view.SetInMoveRange(true);
                highlightedTiles.Add(view);
            }
        }

        private void ClearUnitSelection()
        {
            foreach (TileView view in highlightedTiles)
                view.SetInMoveRange(false);
            highlightedTiles.Clear();

            selectedUnit = null;
            selectedRange = null;
        }

        private void OnPhaseStarted(TurnPhase phase, int turnNumber)
        {
            Debug.Log($"[턴 {turnNumber}] {(phase == TurnPhase.Player ? "플레이어" : "적")} 턴 시작");
            unitsView.RefreshAll();

            if (phase == TurnPhase.Enemy)
                StartCoroutine(EnemyTurnPlaceholder());
        }

        private IEnumerator EnemyTurnPlaceholder()
        {
            yield return new WaitForSeconds(enemyTurnPlaceholderSeconds);
            turns.EndEnemyTurn();
        }
    }
}
