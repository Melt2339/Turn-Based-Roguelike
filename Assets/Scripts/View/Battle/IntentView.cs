using System.Collections.Generic;
using TBR.Logic.AI;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.View.Grid;
using UnityEngine;

namespace TBR.View.Battle
{
    /// <summary>
    /// 적의 공격 예고를 칸 색으로 표시한다. 예고 칸은 적 위치에 따라 달라지므로
    /// 연출이 끝날 때마다 BattleController가 Refresh를 호출해 현재 상태 기준으로 다시 그린다.
    /// </summary>
    public class IntentView : MonoBehaviour
    {
        [SerializeField] private GridView gridView;

        private readonly List<TileView> marked = new List<TileView>();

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
        }

        public void Clear()
        {
            foreach (TileView view in marked)
                if (view != null)
                    view.SetDanger(false);
            marked.Clear();
        }
    }
}
