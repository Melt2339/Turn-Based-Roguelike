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
    /// 플레이어 입력을 Logic 명령으로 바꾸는 역할. 판정은 전부 Logic(BattleState)이 한다.
    ///
    /// 조작 (UI 버튼은 이후 단계에서 추가)
    ///   아군 클릭: 선택 (이동 가능하면 이동 모드, 이미 이동했으면 공격 모드)
    ///   파란 칸 클릭: 이동 → 공격할 수 있으면 자동으로 공격 모드
    ///   빨간 칸 클릭: 공격
    ///   A: 이동 모드 ↔ 공격 모드 전환
    ///   우클릭: 선택 해제 / Space: 턴 종료
    /// </summary>
    public class BattleController : MonoBehaviour
    {
        private enum Mode
        {
            None,
            Move,
            Attack
        }

        [SerializeField] private GridView gridView;
        [SerializeField] private UnitsView unitsView;
        [SerializeField] private TileSelector tileSelector;
        [Tooltip("적 턴 자리 표시용 대기 시간. 4단계에서 적 AI로 교체")]
        [SerializeField] private float enemyTurnPlaceholderSeconds = 0.5f;

        private readonly List<TileView> highlightedTiles = new List<TileView>();
        private BattleState state;
        private TurnManager turns;

        private Unit selectedUnit;
        private Mode mode;
        private MoveRange moveRange;
        private HashSet<GridPos> attackTargets;

        private bool InputLocked =>
            turns == null ||
            turns.Phase != TurnPhase.Player ||
            state.Outcome != BattleOutcome.Ongoing ||
            unitsView.IsAnimating;

        public void Initialize(BattleState battleState, TurnManager turnManager)
        {
            state = battleState;
            turns = turnManager;

            tileSelector.TileClicked += OnTileClicked;
            tileSelector.SelectionCleared += ClearUnitSelection;
            turns.PhaseStarted += OnPhaseStarted;
            state.BattleEnded += OnBattleEnded;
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
            if (state != null)
                state.BattleEnded -= OnBattleEnded;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || InputLocked)
                return;

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                Deselect();
                turns.EndPlayerTurn();
            }
            else if (keyboard.aKey.wasPressedThisFrame)
            {
                ToggleMode();
            }
        }

        private void OnTileClicked(GridPos pos)
        {
            if (InputLocked)
            {
                tileSelector.ClearSelection();
                return;
            }

            if (selectedUnit != null)
            {
                // 공격
                if (mode == Mode.Attack && attackTargets.Contains(pos))
                {
                    Unit attacker = selectedUnit;
                    Deselect();
                    state.TryUseSkill(attacker, pos);
                    return;
                }

                // 이동 → 공격할 수 있으면 곧바로 공격 모드
                if (mode == Mode.Move && state.GetUnitAt(pos) == null && moveRange.CanReach(pos))
                {
                    Unit mover = selectedUnit;
                    Deselect();
                    state.TryMove(mover, pos);
                    if (state.CanAct(mover))
                        SelectUnit(mover, Mode.Attack);
                    return;
                }
            }

            // 행동할 수 있는 아군 클릭 → 선택
            Unit clicked = state.GetUnitAt(pos);
            if (clicked != null && clicked.Team == Team.Player && (state.CanMove(clicked) || state.CanAct(clicked)))
            {
                SelectUnit(clicked, state.CanMove(clicked) ? Mode.Move : Mode.Attack);
                return;
            }

            Deselect();
        }

        private void ToggleMode()
        {
            if (selectedUnit == null) return;

            if (mode == Mode.Move && state.CanAct(selectedUnit))
                SelectUnit(selectedUnit, Mode.Attack);
            else if (mode == Mode.Attack && state.CanMove(selectedUnit))
                SelectUnit(selectedUnit, Mode.Move);
        }

        private void SelectUnit(Unit unit, Mode newMode)
        {
            ClearUnitSelection();

            selectedUnit = unit;
            mode = newMode;
            Highlight(unit.Pos, TileHighlight.Origin);

            if (mode == Mode.Move)
            {
                moveRange = state.GetMoveRange(unit);
                foreach (GridPos pos in moveRange.Destinations)
                    Highlight(pos, TileHighlight.MoveRange);
            }
            else
            {
                attackTargets = state.GetSkillTargets(unit);
                foreach (GridPos pos in attackTargets)
                    Highlight(pos, TileHighlight.AttackRange);

                if (attackTargets.Count == 0)
                    Debug.Log($"{unit.Name}: 공격할 수 있는 대상이 없습니다.");
            }
        }

        private void Highlight(GridPos pos, TileHighlight kind)
        {
            TileView view = gridView.GetView(pos);
            if (view == null) return;
            view.SetHighlight(kind);
            highlightedTiles.Add(view);
        }

        /// <summary>칸 선택 표시와 유닛 선택을 모두 해제.</summary>
        private void Deselect()
        {
            tileSelector.ClearSelection();
            ClearUnitSelection();
        }

        private void ClearUnitSelection()
        {
            foreach (TileView view in highlightedTiles)
                view.SetHighlight(TileHighlight.None);
            highlightedTiles.Clear();

            selectedUnit = null;
            mode = Mode.None;
            moveRange = null;
            attackTargets = null;
        }

        private void OnPhaseStarted(TurnPhase phase, int turnNumber)
        {
            Debug.Log($"[턴 {turnNumber}] {(phase == TurnPhase.Player ? "플레이어" : "적")} 턴 시작");
            unitsView.RefreshAll();

            if (phase == TurnPhase.Enemy)
                StartCoroutine(EnemyTurnPlaceholder());
        }

        private void OnBattleEnded(BattleOutcome outcome)
        {
            Deselect();
            Debug.Log(outcome == BattleOutcome.PlayerWon ? "=== 승리! ===" : "=== 패배... ===");
        }

        private IEnumerator EnemyTurnPlaceholder()
        {
            yield return new WaitForSeconds(enemyTurnPlaceholderSeconds);
            if (state.Outcome == BattleOutcome.Ongoing)
                turns.EndEnemyTurn();
        }
    }
}
