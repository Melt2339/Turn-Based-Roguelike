using TBR.Logic.Grid;
using UnityEngine;

namespace TBR.View.Grid
{
    /// <summary>격자 한 칸의 화면 표시. 색 변경은 머티리얼 복제 없이 MaterialPropertyBlock으로 처리한다.</summary>
    public class TileView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color hoverTint = new Color(1f, 0.95f, 0.6f);
        [SerializeField] private Color selectedTint = new Color(0.4f, 0.8f, 1f);
        [SerializeField] private Color moveRangeTint = new Color(0.3f, 0.6f, 1f);

        private MaterialPropertyBlock block;
        private Color baseColor;
        private bool hovered;
        private bool selected;
        private bool inMoveRange;

        public GridPos Pos { get; private set; }

        private void Awake()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        public void Setup(GridPos pos, Color color)
        {
            Pos = pos;
            SetBaseColor(color);
        }

        public void SetBaseColor(Color color)
        {
            baseColor = color;
            ApplyColor();
        }

        public void SetHovered(bool value)
        {
            if (hovered == value) return;
            hovered = value;
            ApplyColor();
        }

        public void SetSelected(bool value)
        {
            if (selected == value) return;
            selected = value;
            ApplyColor();
        }

        public void SetInMoveRange(bool value)
        {
            if (inMoveRange == value) return;
            inMoveRange = value;
            ApplyColor();
        }

        // 우선순위: 선택 > 호버 > 이동 범위 > 기본
        private void ApplyColor()
        {
            if (targetRenderer == null) return;

            Color color = baseColor;
            if (inMoveRange)
                color = Color.Lerp(color, moveRangeTint, 0.45f);
            if (hovered)
                color = Color.Lerp(color, hoverTint, 0.4f);
            if (selected)
                color = Color.Lerp(baseColor, selectedTint, 0.6f);

            targetRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            targetRenderer.SetPropertyBlock(block);
        }
    }
}
