using System.Collections.Generic;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Units;
using TBR.View.Grid;
using UnityEngine;

namespace TBR.View.Units
{
    /// <summary>BattleState의 유닛 이벤트를 구독해서 UnitView를 생성하고 움직인다.</summary>
    public class UnitsView : MonoBehaviour
    {
        [SerializeField] private UnitView unitPrefab;
        [SerializeField] private GridView gridView;
        [Tooltip("프리팹 기준점이 유닛 중앙이라면 바닥에서 올릴 높이")]
        [SerializeField] private float groundOffset = 0.6f;

        private readonly Dictionary<int, UnitView> views = new Dictionary<int, UnitView>();
        private BattleState state;
        private int runningAnimations;

        /// <summary>이동 연출이 하나라도 진행 중이면 true. 그동안 입력을 막는 데 쓴다.</summary>
        public bool IsAnimating => runningAnimations > 0;

        public void Bind(BattleState battleState)
        {
            Unbind();
            state = battleState;

            foreach (Unit unit in state.Units)
                CreateView(unit);

            state.UnitAdded += CreateView;
            state.UnitMoved += OnUnitMoved;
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
            state = null;
        }

        public UnitView GetView(Unit unit)
        {
            return unit != null && views.TryGetValue(unit.Id, out UnitView view) ? view : null;
        }

        /// <summary>모든 유닛의 표시를 Logic 상태에 맞춘다. 턴이 바뀔 때 호출.</summary>
        public void RefreshAll()
        {
            if (state == null) return;
            foreach (Unit unit in state.Units)
                if (views.TryGetValue(unit.Id, out UnitView view))
                    view.SetExhausted(unit.HasMoved);
        }

        private void CreateView(Unit unit)
        {
            UnitView view = Instantiate(unitPrefab, transform);
            view.Setup(unit, ToWorld(unit.Pos));
            views[unit.Id] = view;
        }

        private void OnUnitMoved(Unit unit, IReadOnlyList<GridPos> path)
        {
            if (!views.TryGetValue(unit.Id, out UnitView view))
                return;

            var points = new List<Vector3>(path.Count);
            foreach (GridPos pos in path)
                points.Add(ToWorld(pos));

            view.SetExhausted(unit.HasMoved);
            StartCoroutine(RunMove(view, points));
        }

        private System.Collections.IEnumerator RunMove(UnitView view, List<Vector3> points)
        {
            runningAnimations++;
            yield return view.MoveAlong(points);
            runningAnimations--;
        }

        private Vector3 ToWorld(GridPos pos)
        {
            return gridView.GridToWorld(pos) + Vector3.up * groundOffset;
        }
    }
}
