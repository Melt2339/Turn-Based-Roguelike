using System.Collections.Generic;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.View.Grid;
using TBR.View.Units;
using UnityEngine;

namespace TBR.View.Battle
{
    /// <summary>
    /// 공격 미리보기 표시. 체력 변화는 유닛 머리 위 숫자로, 밀려날 칸은 청록색으로 보여준다.
    /// 계산은 Logic(BattleState.PreviewSkill)이 하고, 여기서는 결과를 그리기만 한다.
    /// </summary>
    public class AttackPreviewView : MonoBehaviour
    {
        [SerializeField] private GridView gridView;
        [SerializeField] private UnitsView unitsView;

        private readonly List<UnitView> labeledUnits = new List<UnitView>();
        private readonly List<TileView> markedTiles = new List<TileView>();

        public void Show(BattleState state, ActionPreview preview)
        {
            Hide();
            if (preview == null) return;

            foreach (UnitOutcome outcome in preview.Outcomes.Values)
            {
                UnitView unitView = unitsView.GetView(state.FindUnit(outcome.UnitId));
                if (unitView != null && (outcome.Damaged || outcome.Died))
                {
                    unitView.ShowPreview(outcome.HpBefore, outcome.HpAfter);
                    labeledUnits.Add(unitView);
                }

                if (outcome.Moved)
                {
                    TileView tile = gridView.GetView(outcome.To);
                    if (tile != null)
                    {
                        tile.SetPreviewMark(true);
                        markedTiles.Add(tile);
                    }
                }
            }
        }

        public void Hide()
        {
            foreach (UnitView view in labeledUnits)
                if (view != null)
                    view.ClearPreview();
            labeledUnits.Clear();

            foreach (TileView tile in markedTiles)
                if (tile != null)
                    tile.SetPreviewMark(false);
            markedTiles.Clear();
        }
    }
}
