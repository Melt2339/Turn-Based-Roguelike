using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TBR.View.Fx
{
    /// <summary>
    /// 전투 손맛 연출 (7-1): 화면 흔들림, 피해 숫자, 투사체·광선·폭발·낙석 효과.
    /// 외부 에셋 없이 기본 도형으로 만든 임시 연출이다. 모델·파티클은 아트 단계에서 교체한다.
    ///
    /// 재질은 기본 도형(CreatePrimitive)이 들고 있는 기본 재질을 그대로 쓴다.
    /// Shader.Find로 셰이더를 찾으면 빌드에서 셰이더가 빠져 분홍색이 될 수 있기 때문.
    /// 같은 이유로 투명도 대신 크기를 줄여서 사라지게 한다.
    /// </summary>
    public class BattleFx : MonoBehaviour
    {
        [Header("화면 흔들림")]
        [SerializeField] private float shakePerDamage = 0.04f;
        [SerializeField] private float maxShake = 0.3f;

        [Header("피해 숫자")]
        [SerializeField] private float popupRise = 0.9f;
        [SerializeField] private float popupSeconds = 0.8f;
        [SerializeField] private float popupSize = 0.07f;

        [Header("색")]
        [SerializeField] private Color projectileColor = new Color(1f, 0.95f, 0.6f);
        [SerializeField] private Color beamColor = new Color(0.55f, 0.9f, 1f);
        [SerializeField] private Color explosionColor = new Color(1f, 0.55f, 0.15f);
        [SerializeField] private Color rockColor = new Color(0.45f, 0.38f, 0.3f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Transform cameraTransform;
        private Vector3 cameraRestPosition;
        private float shakeStrength;
        private float shakeTimeLeft;
        private float shakeDuration;
        private bool shaking;
        private Font font;

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        // ---------- 화면 흔들림 ----------

        /// <summary>피해량에 비례해 흔든다. 겹치면 더 센 쪽을 쓴다.</summary>
        public void ShakeForDamage(int damage) => Shake(Mathf.Min(maxShake, damage * shakePerDamage), 0.15f);

        public void Shake(float strength, float duration)
        {
            if (Camera.main == null) return;
            if (cameraTransform == null || cameraTransform != Camera.main.transform)
            {
                cameraTransform = Camera.main.transform;
                cameraRestPosition = cameraTransform.localPosition;
            }
            if (strength < shakeStrength * (shakeTimeLeft / Mathf.Max(0.0001f, shakeDuration)))
                return;
            shakeStrength = strength;
            shakeDuration = duration;
            shakeTimeLeft = duration;
            shaking = true;
        }

        private void LateUpdate()
        {
            if (cameraTransform == null || !shaking) return;
            if (shakeTimeLeft <= 0f)
            {
                // 흔들림이 끝날 때 한 번만 원위치 (평소에는 카메라를 건드리지 않는다)
                cameraTransform.localPosition = cameraRestPosition;
                shaking = false;
                shakeStrength = 0f;
                return;
            }
            shakeTimeLeft -= Time.deltaTime;
            float fade = Mathf.Clamp01(shakeTimeLeft / shakeDuration);
            cameraTransform.localPosition = cameraRestPosition + Random.insideUnitSphere * (shakeStrength * fade);
        }

        private void OnDisable()
        {
            if (cameraTransform != null && shaking)
                cameraTransform.localPosition = cameraRestPosition;
            shaking = false;
        }

        // ---------- 피해 숫자 (기다리지 않음) ----------

        public void Popup(Vector3 world, string text, Color color)
        {
            var go = new GameObject("Popup " + text);
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = font;
            mesh.fontSize = 64;
            mesh.characterSize = popupSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = FontStyle.Bold;
            mesh.text = text;
            mesh.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            go.transform.position = world;
            StartCoroutine(PopupRoutine(go.transform, mesh, color));
        }

        private IEnumerator PopupRoutine(Transform target, TextMesh mesh, Color color)
        {
            Vector3 start = target.position;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / popupSeconds;
                target.position = start + Vector3.up * (popupRise * Mathf.Sqrt(t));
                if (Camera.main != null)
                    target.rotation = Camera.main.transform.rotation;
                mesh.color = new Color(color.r, color.g, color.b, 1f - t * t);
                yield return null;
            }
            Destroy(target.gameObject);
        }

        // ---------- 공격 효과 (끝날 때까지 기다림) ----------

        /// <summary>직선 투사체: 작은 구가 날아간다.</summary>
        public IEnumerator Projectile(Vector3 from, Vector3 to)
        {
            Transform ball = Make(PrimitiveType.Sphere, projectileColor, Vector3.one * 0.25f);
            float seconds = Mathf.Clamp(Vector3.Distance(from, to) * 0.04f, 0.08f, 0.3f);
            yield return Move(ball, from, to, seconds, 0f);
            Destroy(ball.gameObject);
        }

        /// <summary>곡사: 포물선으로 날아가 작게 터진다.</summary>
        public IEnumerator Lob(Vector3 from, Vector3 to)
        {
            Transform ball = Make(PrimitiveType.Sphere, projectileColor, Vector3.one * 0.3f);
            yield return Move(ball, from, to, 0.35f, 1.6f);
            Destroy(ball.gameObject);
            yield return Burst(to, projectileColor, 1.2f, 0.18f);
        }

        /// <summary>관통 광선: 굵은 줄이 번쩍였다가 가늘어진다.</summary>
        public IEnumerator Beam(Vector3 from, Vector3 to)
        {
            Transform bar = Make(PrimitiveType.Cube, beamColor, Vector3.one);
            Vector3 mid = (from + to) * 0.5f;
            float length = Vector3.Distance(from, to);
            bar.position = mid;
            bar.rotation = Quaternion.LookRotation(to - from);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.3f;
                float width = Mathf.Lerp(0.35f, 0f, t * t);
                bar.localScale = new Vector3(width, width, length);
                yield return null;
            }
            Destroy(bar.gameObject);
        }

        /// <summary>휩쓸기: 가로로 긴 판이 앞쪽을 스치고 지나간다.</summary>
        public IEnumerator Sweep(Vector3 from, Vector3 front, Vector3 side)
        {
            Transform slab = Make(PrimitiveType.Cube, Color.white, Vector3.one);
            Vector3 dir = front - from;
            dir.y = 0f;
            slab.rotation = Quaternion.LookRotation(dir.normalized);
            float span = side.magnitude * 3f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.18f;
                slab.position = Vector3.Lerp(from, front, t);
                slab.localScale = new Vector3(span, 0.15f, Mathf.Lerp(0.3f, 0.05f, t));
                yield return null;
            }
            Destroy(slab.gameObject);
        }

        /// <summary>폭발: 주황 구가 커졌다가 사라진다. 화면이 크게 흔들린다.</summary>
        public IEnumerator Explosion(Vector3 at)
        {
            Shake(maxShake, 0.3f);
            yield return Burst(at, explosionColor, 2.6f, 0.3f);
        }

        /// <summary>낙석: 칸마다 돌덩이가 위에서 떨어진다.</summary>
        public IEnumerator Rockfall(IReadOnlyList<Vector3> groundPoints)
        {
            var rocks = new List<Transform>();
            foreach (Vector3 point in groundPoints)
            {
                Transform rock = Make(PrimitiveType.Cube, rockColor, Vector3.one * 0.7f);
                rock.rotation = Quaternion.Euler(Random.Range(0f, 40f), Random.Range(0f, 360f), Random.Range(0f, 40f));
                rocks.Add(rock);
            }

            const float dropSeconds = 0.3f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / dropSeconds;
                for (int i = 0; i < rocks.Count; i++)
                    rocks[i].position = groundPoints[i] + Vector3.up * Mathf.Lerp(7f, 0.35f, t * t);
                yield return null;
            }

            Shake(maxShake * 0.8f, 0.25f);

            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.35f;
                foreach (Transform rock in rocks)
                    rock.localScale = Vector3.one * Mathf.Lerp(0.7f, 0f, t);
                yield return null;
            }
            foreach (Transform rock in rocks)
                Destroy(rock.gameObject);
        }

        // ---------- 내부 ----------

        private IEnumerator Burst(Vector3 at, Color color, float size, float seconds)
        {
            Transform ball = Make(PrimitiveType.Sphere, color, Vector3.zero);
            ball.position = at;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / seconds;
                // 빠르게 커졌다가 마지막에 줄어든다
                float grow = t < 0.7f ? Mathf.Sin(t / 0.7f * Mathf.PI * 0.5f) : Mathf.Lerp(1f, 0f, (t - 0.7f) / 0.3f);
                ball.localScale = Vector3.one * (size * grow);
                yield return null;
            }
            Destroy(ball.gameObject);
        }

        private static IEnumerator Move(Transform target, Vector3 from, Vector3 to, float seconds, float arcHeight)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / seconds;
                float k = Mathf.Clamp01(t);
                target.position = Vector3.Lerp(from, to, k) + Vector3.up * (arcHeight * 4f * k * (1f - k));
                yield return null;
            }
        }

        private Transform Make(PrimitiveType type, Color color, Vector3 scale)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = "Fx " + type;
            Destroy(go.GetComponent<Collider>()); // 클릭 판정에 걸리지 않게
            go.transform.SetParent(transform, true);
            go.transform.localScale = scale;

            var renderer = go.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            renderer.SetPropertyBlock(block);
            return go.transform;
        }
    }
}
