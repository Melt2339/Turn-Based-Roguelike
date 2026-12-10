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

        [Header("강조 색")]
        [SerializeField] private Color originTint = new Color(1f, 0.85f, 0.3f);
        [SerializeField] private Color moveRangeTint = new Color(0.3f, 0.6f, 1f);
        [SerializeField] private Color attackRangeTint = new Color(1f, 0.3f, 0.25f);
        [SerializeField] private Color dangerTint = new Color(1f, 0.55f, 0.1f);

        private MaterialPropertyBlock block;
        private Color baseColor;
        private bool hovered;
        private bool selected;
        private TileHighlight highlight;
        private bool danger;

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

        public void SetHighlight(TileHighlight value)
        {
            if (highlight == value) return;
            highlight = value;
            ApplyColor();
        }

        /// <summary>적이 다음 턴에 공격할 칸. 선택 강조와 별개로 항상 표시된다.</summary>
        public void SetDanger(bool value)
        {
            if (danger == value) return;
            danger = value;
            ApplyColor();
        }

        // 우선순위: 선택 > 호버 > 강조 > 위험 > 기본
        private void ApplyColor()
        {
            if (targetRenderer == null) return;

            Color color = baseColor;
            if (danger)
                color = Color.Lerp(color, dangerTint, 0.6f);
            switch (highlight)
            {
                case TileHighlight.Origin: color = Color.Lerp(color, originTint, 0.5f); break;
                case TileHighlight.MoveRange: color = Color.Lerp(color, moveRangeTint, 0.45f); break;
                case TileHighlight.AttackRange: color = Color.Lerp(color, attackRangeTint, 0.5f); break;
            }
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
