using System.Collections;
using System.Collections.Generic;
using TBR.Logic.Units;
using UnityEngine;

namespace TBR.View.Units
{
    /// <summary>유닛 하나의 화면 표시. 상태는 Unit(Logic)을 읽기만 하고 직접 바꾸지 않는다.</summary>
    public class UnitView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color playerColor = new Color(0.25f, 0.55f, 1f);
        [SerializeField] private Color enemyColor = new Color(0.9f, 0.3f, 0.25f);
        [SerializeField, Range(0f, 1f)] private float exhaustedDarken = 0.5f;
        [SerializeField, Min(0.01f)] private float secondsPerTile = 0.12f;

        private MaterialPropertyBlock block;
        private bool exhausted;

        public Unit Model { get; private set; }
        public bool IsMoving { get; private set; }

        private void Awake()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        public void Setup(Unit unit, Vector3 worldPos)
        {
            Model = unit;
            name = $"Unit {unit.Name}#{unit.Id}";
            transform.position = worldPos;
            ApplyColor();
        }

        /// <summary>이번 턴에 이미 행동한 유닛은 어둡게 표시한다.</summary>
        public void SetExhausted(bool value)
        {
            if (exhausted == value) return;
            exhausted = value;
            ApplyColor();
        }

        public IEnumerator MoveAlong(IReadOnlyList<Vector3> points)
        {
            IsMoving = true;

            foreach (Vector3 target in points)
            {
                Vector3 start = transform.position;
                Vector3 flatDir = target - start;
                flatDir.y = 0f;
                if (flatDir.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.LookRotation(flatDir);

                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / secondsPerTile;
                    transform.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
                    yield return null;
                }
                transform.position = target;
            }

            IsMoving = false;
        }

        private void ApplyColor()
        {
            if (targetRenderer == null || Model == null) return;

            Color color = Model.Team == Team.Player ? playerColor : enemyColor;
            if (exhausted)
                color = Color.Lerp(color, Color.black, exhaustedDarken);

            targetRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            targetRenderer.SetPropertyBlock(block);
        }
    }
}
