using System.Collections;
using System.Collections.Generic;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using TBR.View.Fx;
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
        [Tooltip("비워 두면 실행 시 같은 오브젝트에 자동으로 붙인다")]
        [SerializeField] private BattleFx fx;

        [Header("피해 숫자 색")]
        [SerializeField] private Color allyDamageColor = new Color(1f, 0.35f, 0.3f);
        [SerializeField] private Color enemyDamageColor = new Color(1f, 0.9f, 0.45f);
        [SerializeField] private Color buildingDamageColor = new Color(0.75f, 0.8f, 0.95f);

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
            if (fx == null)
                fx = GetComponent<BattleFx>() ?? gameObject.AddComponent<BattleFx>();

            initialUnitsCreated = false;
            foreach (Unit unit in state.Units)
                CreateView(unit);
            initialUnitsCreated = true;

            state.UnitAdded += CreateView;
            state.UnitMoved += OnUnitMoved;
            state.UnitMoveUndone += OnUnitMoveUndone;
            state.SkillUsed += OnSkillUsed;
            state.EnvironmentResolved += OnEnvironmentResolved;
            state.RockfallStarted += OnRockfallStarted;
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
            state.RockfallStarted -= OnRockfallStarted;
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
            yield return view.DropIn();
            fx.Shake(0.08f, 0.12f);
        }

        private void OnRockfallStarted(IReadOnlyList<GridPos> tiles)
        {
            var points = new List<Vector3>(tiles.Count);
            foreach (GridPos pos in tiles)
                points.Add(gridView.GridToWorld(pos));
            Enqueue(fx.Rockfall(points));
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
            Vector3 from = ToWorld(result.From);
            Vector3 target = ToWorld(result.Target);
            if (views.TryGetValue(result.Attacker.Id, out UnitView attacker))
                yield return attacker.Lunge(target);

            yield return PlaySkillEffect(result, from, target);
            yield return PlayEvents(result.Events);
        }

        /// <summary>스킬 형태마다 날아가는 효과. 맞는 칸 계산은 Logic과 같은 함수를 쓴다.</summary>
        private IEnumerator PlaySkillEffect(ActionResult result, Vector3 from, Vector3 target)
        {
            SkillData skill = result.Skill;
            if (skill == null) yield break;

            GridPos dir = new GridPos(System.Math.Sign(result.Target.X - result.From.X), System.Math.Sign(result.Target.Y - result.From.Y));
            switch (skill.Shape)
            {
                case SkillShape.Projectile:
                    yield return fx.Projectile(from, target);
                    break;
                case SkillShape.Artillery:
                    yield return fx.Lob(from, target);
                    break;
                case SkillShape.Sweep:
                {
                    Vector3 side = ToWorld(result.Target + new GridPos(dir.Y, dir.X)) - target;
                    yield return fx.Sweep(from, target, side);
                    break;
                }
                case SkillShape.Beam:
                {
                    List<GridPos> line = SkillTargeting.GetAffectedTiles(state, skill, result.From, dir, 0);
                    Vector3 end = line.Count > 0 ? ToWorld(line[line.Count - 1]) : target;
                    yield return fx.Beam(from, end);
                    break;
                }
            }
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
                        ShowDamage(e, view);
                        yield return view.HitFlash(e.HpAfter);
                        break;
                    case CombatEventType.Pushed:
                        yield return view.PushTo(ToWorld(e.To));
                        break;
                    case CombatEventType.Bumped:
                        fx.Shake(0.1f, 0.12f);
                        yield return view.Bump(ToWorld(e.To));
                        break;
                    case CombatEventType.Fell:
                        yield return view.FallInto(ToWorld(e.To));
                        fx.Shake(0.12f, 0.15f);
                        break;
                    case CombatEventType.Died:
                        if (e.Unit.Data.IsBarrel)
                        {
                            // 폭발 통: 터지는 효과가 먼저, 이어지는 주변 피해 이벤트는 그 뒤에 재생된다
                            view.SetVisible(false);
                            yield return fx.Explosion(view.transform.position);
                        }
                        else
                        {
                            yield return view.Die();
                        }
                        break;
                }
            }
        }

        private void ShowDamage(CombatEvent e, UnitView view)
        {
            Unit unit = e.Unit;
            if (unit.Data.IsBarrel)
                return;

            Vector3 at = view.transform.position + Vector3.up * 1.1f;
            if (unit.Data.IsBuilding)
                fx.Popup(at, "방어선 -1", buildingDamageColor);
            else
                fx.Popup(at, $"-{e.Amount}", unit.IsFriendlyToPlayer ? allyDamageColor : enemyDamageColor);
            fx.ShakeForDamage(e.Amount);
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
