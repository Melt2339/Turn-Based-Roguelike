using System.Collections;
using System.Collections.Generic;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using TBR.View.Grid;
using UnityEngine;

namespace TBR.View.Units
{
    /// <summary>
    /// BattleState 이벤트를 구독해서 UnitView를 생성하고, 이동·전투 연출을 하나의 대기열에서 순서대로 재생한다.
    /// Logic은 결과를 즉시 반영하므로, 연출 중에는 Logic 상태가 아니라 이벤트에 담긴 값을 써야 한다.
    /// </summary>
    public class UnitsView : MonoBehaviour
    {
        [SerializeField] private UnitView unitPrefab;
        [SerializeField] private GridView gridView;
        [Tooltip("프리팹 기준점이 유닛 중앙이라면 바닥에서 올릴 높이")]
        [SerializeField] private float groundOffset = 0.6f;

        private readonly Dictionary<int, UnitView> views = new Dictionary<int, UnitView>();
        private readonly Queue<IEnumerator> playQueue = new Queue<IEnumerator>();
        private BattleState state;
        private bool playing;
        private bool initialUnitsCreated;

        /// <summary>연출이 진행 중이거나 대기 중이면 true. 그동안 입력을 막는다.</summary>
        public bool IsAnimating => playing || playQueue.Count > 0;

        public void Bind(BattleState battleState)
        {
            Unbind();
            state = battleState;

            initialUnitsCreated = false;
            foreach (Unit unit in state.Units)
                CreateView(unit);
            initialUnitsCreated = true;

            state.UnitAdded += CreateView;
            state.UnitMoved += OnUnitMoved;
            state.UnitMoveUndone += OnUnitMoveUndone;
            state.SkillUsed += OnSkillUsed;
            state.EnvironmentResolved += OnEnvironmentResolved;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Unbind()
        {
            if (state == null) return;
            state.UnitAdded -= CreateView;
            state.UnitMoved -= OnUnitMoved;
            state.UnitMoveUndone -= OnUnitMoveUndone;
            state.SkillUsed -= OnSkillUsed;
            state.EnvironmentResolved -= OnEnvironmentResolved;
            state = null;
        }

        public UnitView GetView(Unit unit)
        {
            return unit != null && views.TryGetValue(unit.Id, out UnitView view) ? view : null;
        }

        /// <summary>행동을 모두 마친 유닛을 어둡게 표시한다.</summary>
        public void RefreshAll()
        {
            if (state == null) return;
            foreach (Unit unit in state.Units)
            {
                if (!unit.IsAlive || !views.TryGetValue(unit.Id, out UnitView view)) continue;
                bool done = !state.CanMove(unit) && !state.CanAct(unit) && (unit.HasMoved || unit.HasActed);
                view.SetExhausted(done);
            }
        }

        // ---------- 이벤트 처리 ----------

        private void CreateView(Unit unit)
        {
            UnitView view = Instantiate(unitPrefab, transform);
            view.Setup(unit, ToWorld(unit.Pos));
            views[unit.Id] = view;

            // 전투 중 등장(증원)은 앞선 연출이 끝난 뒤에 보이게 한다
            if (initialUnitsCreated)
            {
                view.SetVisible(false);
                Enqueue(Reveal(view));
            }
        }

        private IEnumerator Reveal(UnitView view)
        {
            if (view == null) yield break;
            view.SetVisible(true);
            yield return view.HitFlash(view.Model.Hp);
        }

        private void OnEnvironmentResolved(IReadOnlyList<CombatEvent> events)
        {
            Enqueue(PlayEvents(events));
            Enqueue(RefreshRoutine());
        }

        private void OnUnitMoved(Unit unit, IReadOnlyList<GridPos> path)
        {
            if (!views.TryGetValue(unit.Id, out UnitView view))
                return;

            var points = new List<Vector3>(path.Count);
            foreach (GridPos pos in path)
                points.Add(ToWorld(pos));

            Enqueue(view.MoveAlong(points));
            Enqueue(RefreshRoutine());
        }

        private void OnUnitMoveUndone(Unit unit, GridPos origin)
        {
            if (!views.TryGetValue(unit.Id, out UnitView view))
                return;

            Enqueue(view.SnapTo(ToWorld(origin)));
            Enqueue(RefreshRoutine());
        }

        private void OnSkillUsed(ActionResult result)
        {
            Enqueue(PlayAction(result));
            Enqueue(RefreshRoutine());
        }

        private IEnumerator PlayAction(ActionResult result)
        {
            if (views.TryGetValue(result.Attacker.Id, out UnitView attacker))
                yield return attacker.Lunge(ToWorld(result.Target));

            yield return PlayEvents(result.Events);
        }

        private IEnumerator PlayEvents(IReadOnlyList<CombatEvent> events)
        {
            foreach (CombatEvent e in events)
            {
                if (!views.TryGetValue(e.Unit.Id, out UnitView view))
                    continue;

                switch (e.Type)
                {
                    case CombatEventType.Damaged:
                        yield return view.HitFlash(e.HpAfter);
                        break;
                    case CombatEventType.Pushed:
                        yield return view.PushTo(ToWorld(e.To));
                        break;
                    case CombatEventType.Bumped:
                        yield return view.Bump(ToWorld(e.To));
                        break;
                    case CombatEventType.Fell:
                        yield return view.FallInto(ToWorld(e.To));
                        break;
                    case CombatEventType.Died:
                        yield return view.Die();
                        break;
                }
            }
        }

        private IEnumerator RefreshRoutine()
        {
            RefreshAll();
            yield break;
        }

        // ---------- 재생 대기열 ----------

        private void Enqueue(IEnumerator routine)
        {
            playQueue.Enqueue(routine);
            if (!playing)
                StartCoroutine(RunQueue());
        }

        private IEnumerator RunQueue()
        {
            playing = true;
            while (playQueue.Count > 0)
                yield return StartCoroutine(playQueue.Dequeue());
            playing = false;
        }

        private Vector3 ToWorld(GridPos pos)
        {
            return gridView.GridToWorld(pos) + Vector3.up * groundOffset;
        }
    }
}
