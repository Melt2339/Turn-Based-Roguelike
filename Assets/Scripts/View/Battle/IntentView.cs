using System.Collections.Generic;
using TBR.Logic.AI;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.View.Grid;
using UnityEngine;

namespace TBR.View.Battle
{
    /// <summary>
    /// 적의 공격 예고(주황), 낙석(갈색), 증원 등장 칸(자주), 호위 목표 칸(초록)을 칸 색으로 표시한다. 예고 칸은 적 위치에 따라 달라지므로
    /// 연출이 끝날 때마다 BattleController가 Refresh를 호출해 현재 상태 기준으로 다시 그린다.
    /// </summary>
    public class IntentView : MonoBehaviour
    {
        [SerializeField] private GridView gridView;

        private readonly List<TileView> marked = new List<TileView>();
        private readonly List<TileView> spawnMarked = new List<TileView>();
        private readonly List<TileView> rockfallMarked = new List<TileView>();
        private readonly List<TileView> goalMarked = new List<TileView>();

        public void Refresh(BattleState state)
        {
            Clear();
            if (state == null || state.Outcome != BattleOutcome.Ongoing)
                return;

            foreach (EnemyIntent intent in state.Intents)
            {
                foreach (GridPos pos in intent.GetDangerTiles(state))
                {
                    TileView view = gridView.GetView(pos);
                    if (view == null) continue;
                    view.SetDanger(true);
                    marked.Add(view);
                }
            }

            foreach (Reinforcement r in state.GetIncomingReinforcements())
            {
                TileView view = gridView.GetView(r.Pos);
                if (view == null) continue;
                view.SetSpawnWarning(true);
                spawnMarked.Add(view);
            }

            foreach (Rockfall rockfall in state.GetIncomingRockfalls())
                foreach (GridPos pos in rockfall.Tiles)
                {
                    TileView view = gridView.GetView(pos);
                    if (view == null) continue;
                    view.SetRockfallWarning(true);
                    rockfallMarked.Add(view);
                }

            foreach (GridPos pos in state.Objective.GoalTiles)
            {
                TileView view = gridView.GetView(pos);
                if (view == null) continue;
                view.SetGoal(true);
                goalMarked.Add(view);
            }
        }

        public void Clear()
        {
            foreach (TileView view in marked)
                if (view != null)
                    view.SetDanger(false);
            marked.Clear();
            foreach (TileView view in spawnMarked)
                if (view != null)
                    view.SetSpawnWarning(false);
            spawnMarked.Clear();
            foreach (TileView view in rockfallMarked)
                if (view != null)
                    view.SetRockfallWarning(false);
            rockfallMarked.Clear();
            foreach (TileView view in goalMarked)
                if (view != null)
                    view.SetGoal(false);
            goalMarked.Clear();
        }
    }
}
