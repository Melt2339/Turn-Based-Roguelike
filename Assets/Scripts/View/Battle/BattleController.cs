using System.Collections;
using System.Collections.Generic;
using TBR.Logic.AI;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Commands;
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
    /// 조작
    ///   아군 클릭: 선택. 이동할 칸(파랑)과 공격할 칸(빨강/보라)을 함께 보여준다
    ///   파란 칸 클릭: 이동 → 공격할 수 있으면 공격 칸만 남는다
    ///   빨간 칸 클릭: 그 자리에서 바로 공격 (보라색은 아군도 피해를 입는 공격. 마우스를 올리면 결과 미리보기)
    ///   A: 보기 전환 — 함께 보기 → 이동 칸만 → 공격 칸만
    ///      (공격 칸에 가려진 이동 칸으로 가거나, 행동이 남은 아군을 일부러 공격할 때)
    ///   함께 보기에서 행동이 남은 아군을 클릭하면 공격하지 않고 그 아군을 선택한다 (실수로 아군을 치는 것 방지)
    ///   Z: 가장 최근 이동 되돌리기 (공격하면 그 전 이동은 확정되어 되돌릴 수 없음)
    ///   우클릭: 선택 해제 / Space: 턴 종료
    /// 주황색 칸은 적이 다음 턴에 공격할 곳이다.
    /// </summary>
    public class BattleController : MonoBehaviour
    {
        private enum Mode
        {
            None,

            /// <summary>이동 칸만 표시 (A키로 전환했거나 공격할 수 없는 유닛).</summary>
            Move,

            /// <summary>공격 칸만 표시 (이미 이동한 유닛, 또는 A키로 전환). 아군 칸을 클릭해도 공격한다.</summary>
            Attack,

            /// <summary>이동 칸과 공격 칸을 함께 표시 (기본). 겹치는 칸은 공격이 우선.</summary>
            Both
        }

        private static bool ShowsMove(Mode m) => m == Mode.Move || m == Mode.Both;
        private static bool ShowsAttack(Mode m) => m == Mode.Attack || m == Mode.Both;

        [SerializeField] private GridView gridView;
        [SerializeField] private UnitsView unitsView;
        [SerializeField] private TileSelector tileSelector;
        [SerializeField] private IntentView intentView;
        [SerializeField] private AttackPreviewView attackPreview;
        [Tooltip("적 턴 시작 전, 끝난 뒤 잠깐 멈추는 시간 (무슨 일이 일어나는지 볼 수 있게)")]
        [SerializeField] private float enemyTurnPauseSeconds = 0.4f;

        private readonly List<TileView> highlightedTiles = new List<TileView>();
        private readonly CommandHistory history = new CommandHistory();
        private BattleState state;
        private TurnManager turns;

        private Unit selectedUnit;
        private Mode mode;
        private MoveRange moveRange;
        private HashSet<GridPos> attackTargets;
        private bool intentsDirty = true;

        /// <summary>공격하는 순간 쌓여 있던 이동 기록이 확정됐는지 (되돌리기 불가 이유 안내용).</summary>
        private bool movesLockedByAttack;

        /// <summary>지금 턴 종료 버튼을 눌러도 되는가 (UI용).</summary>
        public bool CanEndTurn => !InputLocked;

        /// <summary>지금 되돌릴 이동이 있는가 (UI용).</summary>
        public bool CanUndo => !InputLocked && history.CanUndo;

        /// <summary>선택한 유닛의 현재 보기 (UI 표시용). 선택이 없으면 빈 문자열.</summary>
        public string ModeLabel
        {
            get
            {
                if (selectedUnit == null) return "";
                switch (mode)
                {
                    case Mode.Both: return $"{selectedUnit.Name} 선택 · 보기: 이동+공격 (A로 전환)";
                    case Mode.Move: return $"{selectedUnit.Name} 선택 · 보기: 이동만 (A로 전환)";
                    case Mode.Attack:
                        return state.CanMove(selectedUnit)
                            ? $"{selectedUnit.Name} 선택 · 보기: 공격만 (A로 전환, 아군 칸도 공격)"
                            : $"{selectedUnit.Name} 선택 · 이동 완료, 공격만 가능";
                    default: return "";
                }
            }
        }

        /// <summary>되돌리기를 못 하는 이유 (UI 표시용). 이유를 알릴 필요가 없으면 빈 문자열.</summary>
        public string UndoNote =>
            !history.CanUndo && movesLockedByAttack && Phase == TurnPhase.Player
                ? "공격해서 이번 턴의 이전 이동이 확정됐습니다"
                : "";

        public int TurnNumber => turns?.TurnNumber ?? 0;
        public TurnPhase Phase => turns?.Phase ?? TurnPhase.NotStarted;

        /// <summary>바깥 창(확인 창 등)이 떠 있는 동안 입력을 막는다.</summary>
        public bool InputBlocked { get; set; }

        private bool InputLocked =>
            InputBlocked ||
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
            tileSelector.HoverChanged += OnHoverChanged;
            turns.PhaseStarted += OnPhaseStarted;
            state.BattleEnded += OnBattleEnded;

            // 예고 칸은 유닛이 움직이거나 맞을 때마다 바뀔 수 있다
            state.IntentsChanged += MarkIntentsDirty;
            state.UnitMoved += OnUnitMoved;
            state.UnitMoveUndone += OnUnitMoveUndone;
            state.SkillUsed += OnSkillUsed;
        }

        private void MarkIntentsDirty() => intentsDirty = true;
        private void OnUnitMoved(Unit unit, IReadOnlyList<GridPos> path) => intentsDirty = true;
        private void OnSkillUsed(ActionResult result) => intentsDirty = true;
        private void OnUnitMoveUndone(Unit unit, GridPos origin) => intentsDirty = true;

        private void OnDestroy()
        {
            if (tileSelector != null)
            {
                tileSelector.TileClicked -= OnTileClicked;
                tileSelector.SelectionCleared -= ClearUnitSelection;
                tileSelector.HoverChanged -= OnHoverChanged;
            }
            if (turns != null)
                turns.PhaseStarted -= OnPhaseStarted;
            if (state != null)
            {
                state.BattleEnded -= OnBattleEnded;
                state.IntentsChanged -= MarkIntentsDirty;
                state.UnitMoved -= OnUnitMoved;
                state.UnitMoveUndone -= OnUnitMoveUndone;
                state.SkillUsed -= OnSkillUsed;
            }
        }

        private void Update()
        {
            // 연출이 끝난 뒤에 예고 표시를 갱신해야 화면과 어긋나지 않는다
            if (intentsDirty && state != null && !unitsView.IsAnimating)
            {
                intentsDirty = false;
                if (intentView != null)
                    intentView.Refresh(state);
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || InputLocked)
                return;

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                EndTurn();
            }
            else if (keyboard.aKey.wasPressedThisFrame)
            {
                ToggleMode();
            }
            else if (keyboard.zKey.wasPressedThisFrame)
            {
                UndoLastMove();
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
                // 공격 (겹치는 칸은 공격이 우선: 화면에 보이는 색대로 동작한다)
                if (!ClickSelectsAlly(pos) && ShowsAttack(mode) && attackTargets.Contains(pos))
                {
                    Unit attacker = selectedUnit;
                    Deselect();
                    bool hadMoves = history.CanUndo;
                    if (history.Run(state, new SkillCommand(attacker, pos)) && hadMoves)
                        movesLockedByAttack = true;
                    return;
                }

                // 이동 → 공격할 수 있으면 곧바로 공격 모드
                if (ShowsMove(mode) && state.GetUnitAt(pos) == null && moveRange.CanReach(pos))
                {
                    Unit mover = selectedUnit;
                    Deselect();
                    history.Run(state, new MoveCommand(mover, pos));
                    if (state.CanAct(mover))
                        SelectUnit(mover, Mode.Attack);
                    return;
                }
            }

            // 행동할 수 있는 아군 클릭 → 선택
            Unit clicked = state.GetUnitAt(pos);
            if (clicked != null && clicked.Team == Team.Player && (state.CanMove(clicked) || state.CanAct(clicked)))
            {
                SelectUnit(clicked, DefaultMode(clicked));
                return;
            }

            Deselect();
        }

        /// <summary>플레이어 턴을 끝낸다. 키보드(Space)와 화면 버튼이 함께 쓴다.</summary>
        public void EndTurn()
        {
            if (InputLocked) return;
            Deselect();
            turns.EndPlayerTurn();
        }

        /// <summary>가장 최근 이동을 되돌리고, 그 유닛을 다시 이동 모드로 선택한다. 키보드(Z)와 화면 버튼이 함께 쓴다.</summary>
        public void UndoLastMove()
        {
            if (InputLocked) return;
            if (!history.CanUndo)
            {
                Debug.Log("되돌릴 이동이 없습니다. (공격 후에는 그 전 이동이 확정됩니다)");
                return;
            }

            Deselect();
            if (history.Undo(state) is MoveCommand move && state.CanMove(move.Unit))
                SelectUnit(move.Unit, DefaultMode(move.Unit));
        }

        /// <summary>함께 보기에서 행동이 남은 다른 아군 칸은 공격 대신 그 아군을 선택한다.</summary>
        private bool ClickSelectsAlly(GridPos pos)
        {
            if (mode != Mode.Both) return false;
            Unit occupant = state.GetUnitAt(pos);
            return occupant != null && occupant != selectedUnit &&
                   occupant.Team == Team.Player &&
                   (state.CanMove(occupant) || state.CanAct(occupant));
        }

        private Mode DefaultMode(Unit unit)
        {
            bool canMove = state.CanMove(unit);
            bool canAct = state.CanAct(unit);
            if (canMove && canAct) return Mode.Both;
            return canMove ? Mode.Move : Mode.Attack;
        }

        /// <summary>
        /// A키: 함께 보기 → 이동 칸만 → 공격 칸만 → 함께 보기.
        /// 이동과 공격이 모두 가능한 유닛만 전환된다 (이미 이동한 유닛은 공격 칸만 볼 수 있다).
        /// </summary>
        private void ToggleMode()
        {
            if (selectedUnit == null) return;
            if (!state.CanMove(selectedUnit) || !state.CanAct(selectedUnit)) return;

            switch (mode)
            {
                case Mode.Both: SelectUnit(selectedUnit, Mode.Move); break;
                case Mode.Move: SelectUnit(selectedUnit, Mode.Attack); break;
                default: SelectUnit(selectedUnit, Mode.Both); break;
            }
        }

        private void SelectUnit(Unit unit, Mode newMode)
        {
            ClearUnitSelection();

            selectedUnit = unit;
            mode = newMode;
            Highlight(unit.Pos, TileHighlight.Origin);

            if (ShowsMove(mode))
            {
                moveRange = state.GetMoveRange(unit);
                foreach (GridPos pos in moveRange.Destinations)
                    Highlight(pos, TileHighlight.MoveRange);
            }

            if (ShowsAttack(mode))
            {
                attackTargets = new HashSet<GridPos>();
                foreach (GridPos pos in state.GetSkillTargets(unit))
                {
                    ActionPreview preview = state.PreviewSkill(unit, pos);

                    // 함께 보기에서는 실제로 누군가 맞거나 밀리는 칸만 보여준다.
                    // (마법사 충격파의 빈 칸 지정이 이동 칸을 잔뜩 덮어버리지 않게)
                    if (mode == Mode.Both && (preview == null || preview.Outcomes.Count == 0))
                        continue;

                    // 함께 보기에서 행동이 남은 아군 칸은 "선택" 칸이므로 공격 색을 칠하지 않는다
                    if (ClickSelectsAlly(pos))
                        continue;

                    attackTargets.Add(pos);

                    // 아군이 맞거나 밀리는 칸은 보라색으로 구분한다 (이동 칸 위에 덮어 그린다)
                    bool hurtsAlly = preview != null && preview.AffectsFriendly();
                    Highlight(pos, hurtsAlly ? TileHighlight.AttackAlly : TileHighlight.AttackRange);
                }

                if (mode == Mode.Attack && attackTargets.Count == 0)
                    Debug.Log($"{unit.Name}: 공격할 수 있는 대상이 없습니다.");
            }

            // 모드를 바꾼 순간 이미 대상 칸을 가리키고 있을 수 있다
            OnHoverChanged(tileSelector.HoveredPos);
        }

        /// <summary>공격 모드에서 대상 칸을 가리키면 결과를 미리 보여준다.</summary>
        private void OnHoverChanged(GridPos? pos)
        {
            if (attackPreview == null)
                return;

            bool canPreview =
                !InputLocked &&
                selectedUnit != null &&
                ShowsAttack(mode) &&
                pos.HasValue &&
                attackTargets != null &&
                attackTargets.Contains(pos.Value) &&
                !ClickSelectsAlly(pos.Value);

            if (canPreview)
                attackPreview.Show(state, state.PreviewSkill(selectedUnit, pos.Value));
            else
                attackPreview.Hide();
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
            if (attackPreview != null)
                attackPreview.Hide();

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
            history.Clear();
            movesLockedByAttack = false;
            unitsView.RefreshAll();
            intentsDirty = true; // 증원 등장 칸 표시는 턴마다 바뀐다

            if (phase == TurnPhase.Enemy)
                StartCoroutine(RunEnemyTurn());
        }

        private void OnBattleEnded(BattleOutcome outcome)
        {
            Deselect();
            history.Clear();
            intentsDirty = true;
            Debug.Log(outcome == BattleOutcome.PlayerWon ? "=== 승리! ===" : "=== 패배... ===");
        }

        /// <summary>
        /// 적 턴: Logic은 즉시 모든 결과를 계산하고, 화면은 쌓인 연출을 순서대로 재생한다.
        /// 연출이 다 끝나야 플레이어 턴으로 넘어간다.
        /// </summary>
        private IEnumerator RunEnemyTurn()
        {
            yield return new WaitForSeconds(enemyTurnPauseSeconds);

            EnemyTurn.Execute(state);

            while (unitsView.IsAnimating)
                yield return null;

            if (state.Outcome != BattleOutcome.Ongoing)
                yield break;

            yield return new WaitForSeconds(enemyTurnPauseSeconds);
            turns.EndEnemyTurn();
        }
    }
}
