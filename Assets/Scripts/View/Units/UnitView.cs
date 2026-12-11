using System.Collections;
using System.Collections.Generic;
using TBR.Logic.Units;
using UnityEngine;

namespace TBR.View.Units
{
    /// <summary>
    /// 유닛 하나의 화면 표시와 연출. 상태는 Unit(Logic)을 읽기만 하고 직접 바꾸지 않는다.
    /// 체력 숫자는 임시 표시(레거시 TextMesh)이며 7단계 연출 작업에서 교체한다.
    /// </summary>
    public class UnitView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color playerColor = new Color(0.25f, 0.55f, 1f);
        [SerializeField] private Color enemyColor = new Color(0.9f, 0.3f, 0.25f);
        [SerializeField] private Color buildingColor = new Color(0.62f, 0.62f, 0.66f);
        [SerializeField] private Color vipColor = new Color(1f, 0.8f, 0.25f);
        [SerializeField] private Color barrelColor = new Color(0.85f, 0.4f, 0.1f);
        [SerializeField, Range(0f, 1f)] private float exhaustedDarken = 0.5f;

        [Header("연출 속도")]
        [SerializeField, Min(0.01f)] private float secondsPerTile = 0.12f;
        [SerializeField, Min(0.01f)] private float pushSeconds = 0.15f;
        [SerializeField, Min(0.01f)] private float hitFlashSeconds = 0.12f;

        [Header("체력 표시 (임시)")]
        [SerializeField] private float labelHeight = 1.0f;
        [SerializeField] private float labelSize = 0.08f;

        private static Mesh cubeMesh;
        private static Mesh cylinderMesh;
        private MaterialPropertyBlock block;
        private bool exhausted;
        private bool flashing;
        private TextMesh hpLabel;
        private Camera cachedCamera;

        public Unit Model { get; private set; }

        private void Awake()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            CreateLabel();
        }

        private void LateUpdate()
        {
            if (hpLabel == null) return;
            if (cachedCamera == null) cachedCamera = Camera.main;
            if (cachedCamera == null) return;

            // 유닛이 회전해도 글자는 항상 카메라를 향하고 같은 높이에 있게
            hpLabel.transform.SetPositionAndRotation(
                transform.position + Vector3.up * labelHeight,
                cachedCamera.transform.rotation);
        }

        public void Setup(Unit unit, Vector3 worldPos)
        {
            Model = unit;
            name = $"Unit {unit.Name}#{unit.Id}";
            transform.position = worldPos;
            if (unit.Data.IsBuilding)
                MakeBuildingShape();
            else if (unit.Data.IsBarrel)
                MakeBarrelShape();
            SetHpText(unit.Hp);
            ApplyColor();
        }

        /// <summary>건물은 캡슐 대신 상자 모양 (임시 표시, 7단계에서 모델로 교체).</summary>
        private void MakeBuildingShape()
        {
            if (targetRenderer == null) return;
            var meshFilter = targetRenderer.GetComponent<MeshFilter>();
            if (meshFilter == null) return;

            if (cubeMesh == null)
            {
                // 기본 큐브 메시를 얻는 가장 확실한 방법: 임시로 만들고 메시만 가져온다
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cubeMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
            }
            meshFilter.sharedMesh = cubeMesh;
            // 캡슐(폭 1, 높이 2)과 같은 높이가 되도록 세로를 2배로, 조금 넓게
            Transform shape = targetRenderer.transform;
            shape.localScale = Vector3.Scale(shape.localScale, new Vector3(1.4f, 2f, 1.4f));
            var capsule = targetRenderer.GetComponent<CapsuleCollider>();
            if (capsule != null)
            {
                capsule.enabled = false;
                targetRenderer.gameObject.AddComponent<BoxCollider>();
            }
        }

        /// <summary>폭발 통은 낮고 굵은 원통 (임시 표시).</summary>
        private void MakeBarrelShape()
        {
            if (targetRenderer == null) return;
            var meshFilter = targetRenderer.GetComponent<MeshFilter>();
            if (meshFilter == null) return;

            if (cylinderMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cylinderMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
            }
            meshFilter.sharedMesh = cylinderMesh;
            // 원통 메시는 캡슐과 높이(2)가 같다. 높이를 절반으로 줄이면 아래가 뜨므로,
            // 줄어든 반높이(= 새 세로 배율)만큼 내려 바닥에 붙인다
            Transform shape = targetRenderer.transform;
            shape.localScale = Vector3.Scale(shape.localScale, new Vector3(1.3f, 0.5f, 1.3f));
            shape.localPosition -= new Vector3(0f, shape.localScale.y, 0f);
        }

        /// <summary>전투 중에 나타나는 유닛(증원)은 연출 순서가 올 때까지 숨겨 둔다.</summary>
        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
            if (hpLabel != null)
                hpLabel.gameObject.SetActive(visible);
        }

        public void SetExhausted(bool value)
        {
            if (exhausted == value) return;
            exhausted = value;
            ApplyColor();
        }

        public void SetHpText(int hp)
        {
            if (hpLabel != null && Model != null)
            {
                hpLabel.text = $"{hp}/{Model.MaxHp}";
                hpLabel.color = Color.white;
            }
        }

        /// <summary>공격 미리보기: "현재 → 이후" 체력. 죽으면 빨간색.</summary>
        public void ShowPreview(int hpBefore, int hpAfter)
        {
            if (hpLabel == null) return;
            hpLabel.text = $"{hpBefore} → {hpAfter}";
            hpLabel.color = hpAfter <= 0 ? new Color(1f, 0.25f, 0.25f) : new Color(1f, 0.9f, 0.3f);
        }

        public void ClearPreview()
        {
            if (Model != null)
                SetHpText(Model.Hp);
        }

        // ---------- 연출 (UnitsView가 순서대로 실행) ----------

        public IEnumerator MoveAlong(IReadOnlyList<Vector3> points)
        {
            foreach (Vector3 target in points)
            {
                Face(target);
                yield return Tween(transform.position, target, secondsPerTile);
            }
        }

        /// <summary>공격 방향으로 살짝 내밀었다가 돌아온다.</summary>
        public IEnumerator Lunge(Vector3 targetWorld)
        {
            Face(targetWorld);
            Vector3 start = transform.position;
            Vector3 dir = targetWorld - start;
            dir.y = 0f;
            Vector3 peak = start + dir.normalized * 0.3f;

            yield return Tween(start, peak, 0.08f);
            yield return Tween(peak, start, 0.1f);
        }

        /// <summary>전투 중 등장(증원): 위에서 떨어져 내려앉는다.</summary>
        public IEnumerator DropIn()
        {
            Vector3 ground = transform.position;
            yield return Tween(ground + Vector3.up * 4f, ground, 0.25f);
        }

        /// <summary>되돌리기: 애니메이션 없이 바로 그 자리로.</summary>
        public IEnumerator SnapTo(Vector3 targetWorld)
        {
            transform.position = targetWorld;
            yield break;
        }

        public IEnumerator PushTo(Vector3 targetWorld)
        {
            yield return Tween(transform.position, targetWorld, pushSeconds);
        }

        /// <summary>부딪힐 곳 쪽으로 조금 밀렸다가 튕겨 돌아온다.</summary>
        public IEnumerator Bump(Vector3 blockedWorld)
        {
            Vector3 start = transform.position;
            Vector3 dir = blockedWorld - start;
            dir.y = 0f;
            Vector3 peak = start + dir.normalized * 0.35f;

            yield return Tween(start, peak, pushSeconds * 0.6f);
            yield return Tween(peak, start, pushSeconds * 0.6f);
        }

        public IEnumerator FallInto(Vector3 chasmWorld)
        {
            yield return Tween(transform.position, chasmWorld, pushSeconds);
            yield return Tween(chasmWorld, chasmWorld + Vector3.down * 2f, 0.35f);
        }

        public IEnumerator HitFlash(int hpAfter)
        {
            SetHpText(hpAfter);
            flashing = true;
            ApplyColor();
            yield return new WaitForSeconds(hitFlashSeconds);
            flashing = false;
            ApplyColor();
        }

        public IEnumerator Die()
        {
            Vector3 startScale = transform.localScale;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.25f;
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                yield return null;
            }
            gameObject.SetActive(false);
            if (hpLabel != null)
                hpLabel.gameObject.SetActive(false);
        }

        // ---------- 내부 ----------

        private IEnumerator Tween(Vector3 from, Vector3 to, float duration)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            transform.position = to;
        }

        private void Face(Vector3 targetWorld)
        {
            Vector3 dir = targetWorld - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(dir);
        }

        private void ApplyColor()
        {
            if (targetRenderer == null || Model == null) return;

            Color color;
            if (Model.Data.IsBuilding) color = buildingColor;
            else if (Model.Data.IsVip) color = vipColor;
            else if (Model.Data.IsBarrel) color = barrelColor;
            else color = Model.Team == Team.Player ? playerColor : enemyColor;
            if (exhausted)
                color = Color.Lerp(color, Color.black, exhaustedDarken);
            if (flashing)
                color = Color.white;

            targetRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            targetRenderer.SetPropertyBlock(block);
        }

        private void CreateLabel()
        {
            // 유닛 크기/회전의 영향을 받지 않도록 자식이 아닌 별도 오브젝트로 만든다
            var go = new GameObject("HP Label");
            hpLabel = go.AddComponent<TextMesh>();
            hpLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hpLabel.fontSize = 48;
            hpLabel.characterSize = labelSize;
            hpLabel.anchor = TextAnchor.MiddleCenter;
            hpLabel.alignment = TextAlignment.Center;
            hpLabel.color = Color.white;
            go.GetComponent<MeshRenderer>().sharedMaterial = hpLabel.font.material;
        }

        private void OnDestroy()
        {
            if (hpLabel != null)
                Destroy(hpLabel.gameObject);
        }
    }
}
