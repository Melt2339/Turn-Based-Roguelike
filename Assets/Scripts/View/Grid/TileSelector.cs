using System;
using TBR.Logic.Grid;
using TBR.View.Units;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TBR.View.Grid
{
    /// <summary>
    /// 마우스로 칸을 가리키고(호버) 클릭해서 선택한다. 우클릭은 선택 해제.
    /// 유닛을 가리키면 그 유닛이 서 있는 칸을 가리킨 것으로 처리한다.
    /// </summary>
    public class TileSelector : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private GridView gridView;
        [SerializeField] private LayerMask raycastMask = ~0;
        [SerializeField] private float maxRayDistance = 200f;

        private TileView hovered;
        private TileView selected;

        /// <summary>칸을 클릭했을 때.</summary>
        public event Action<GridPos> TileClicked;

        /// <summary>선택이 해제됐을 때.</summary>
        public event Action SelectionCleared;

        /// <summary>마우스가 가리키는 칸이 바뀌었을 때. 칸 밖이면 null.</summary>
        public event Action<GridPos?> HoverChanged;

        public GridPos? HoveredPos => hovered != null ? hovered.Pos : (GridPos?)null;
        public GridPos? SelectedPos => selected != null ? selected.Pos : (GridPos?)null;

        private void Awake()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || targetCamera == null)
                return;

            // 마우스가 UI(버튼, 안내 창) 위에 있으면 격자를 가리키지도, 클릭하지도 않는다
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                SetHovered(null);
                return;
            }

            SetHovered(RaycastTile(mouse.position.ReadValue()));

            if (mouse.leftButton.wasPressedThisFrame && hovered != null)
                Select(hovered);
            else if (mouse.rightButton.wasPressedThisFrame)
                ClearSelection();
        }

        public void ClearSelection()
        {
            if (selected == null) return;
            selected.SetSelected(false);
            selected = null;
            SelectionCleared?.Invoke();
        }

        private void Select(TileView view)
        {
            if (selected != null)
                selected.SetSelected(false);

            selected = view;
            selected.SetSelected(true);
            TileClicked?.Invoke(view.Pos);
        }

        private void SetHovered(TileView view)
        {
            if (hovered == view) return;

            if (hovered != null)
                hovered.SetHovered(false);

            hovered = view;

            if (hovered != null)
                hovered.SetHovered(true);

            HoverChanged?.Invoke(HoveredPos);
        }

        private TileView RaycastTile(Vector2 screenPos)
        {
            Ray ray = targetCamera.ScreenPointToRay(screenPos);
            if (!Physics.Raycast(ray, out RaycastHit hit, maxRayDistance, raycastMask))
                return null;

            UnitView unit = hit.collider.GetComponentInParent<UnitView>();
            if (unit != null && unit.Model != null && gridView != null)
                return gridView.GetView(unit.Model.Pos);

            return hit.collider.GetComponentInParent<TileView>();
        }
    }
}
