using System.Collections.Generic;
using CuuChau.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CuuChau.Cards
{
    /// <summary>
    /// Dây tơ khí lực mục tiêu cong Bézier bậc 2 mảnh sắc nét (Wuxia Antique-Gold &amp; Cinnabar Qi Silk Thread)
    /// kèm đầu mũi tên arrowHeadSilk xoay đúng tiếp tuyến đường cong, hỗ trợ shader CuuChau/SilkRibbonGlow
    /// và hoạt động đồng nhất ở cả EditMode lẫn PlayMode.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SilkTargetArrow : MonoBehaviour
    {
        // Vàng ngà đồng cổ (#F4D58D) vuốt sang mũi Chu Sa (#D44A3E); mục tiêu không hợp lệ dùng đồng xám tro (#8C6D58, alpha 0.62)
        private static readonly Color ValidRibbonStartColor = new(0.957f, 0.835f, 0.553f, 0.96f);   // #F4D58D
        private static readonly Color ValidRibbonTipColor = new(0.831f, 0.290f, 0.243f, 0.98f);     // #D44A3E
        private static readonly Color ValidShaderStartTint = new(1.000f, 0.955f, 0.855f, 0.96f);
        private static readonly Color ValidShaderTipTint = new(0.935f, 0.490f, 0.420f, 0.99f);
        private static readonly Color ValidArrowHeadColor = new(0.875f, 0.335f, 0.275f, 0.98f);
        private static readonly Color InvalidRibbonColor = new(0.549f, 0.427f, 0.345f, 0.62f);      // #8C6D58 (alpha 0.62)
        private static readonly Color InvalidArrowHeadColor = new(0.549f, 0.427f, 0.345f, 0.62f);

        private static readonly int GlowIntensityShaderId = Shader.PropertyToID("_GlowIntensity");
        private static readonly int CoreColorShaderId = Shader.PropertyToID("_CoreColor");
        private static readonly int EdgeColorShaderId = Shader.PropertyToID("_EdgeColor");
        private static readonly Color AntiqueBronzeGoldCore = new(0.875f, 0.714f, 0.392f, 1f);      // #DFB664
        private static readonly Color CinnabarSilkEdge = new(0.784f, 0.243f, 0.216f, 1f);           // #C83E37

        private static Sprite _cachedWhiteSprite;

        [Header("Thông Số Tơ Khí Lực Bézier")]
        [SerializeField, Range(8, 36)] private int segmentCount = 28;
        [SerializeField] private float ribbonThickness = 10f;
        [SerializeField] private float segmentOverlapPx = 3f;
        [SerializeField] private float minCurveLift = 104f;
        [SerializeField] private float curveLiftFactor = 0.22f;
        [SerializeField] private float arrowHeadSize = 40f;
        [SerializeField] private float headSocketInsetPx = 12f;

        private readonly List<Image> _segments = new();
        private RectTransform _rectTransform;
        private Image _arrowHeadImage;
        private VisualCatalogSO _catalog;
        private Material _silkMaterial;
        private Material _runtimeSilkMaterial;
        private bool _isVisible;

        public bool IsVisible => _isVisible;

        public RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null)
                {
                    _rectTransform = GetComponent<RectTransform>();
                }
                return _rectTransform;
            }
        }

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        public void InitializeArrow(VisualCatalogSO catalog, Material silkMaterial = null)
        {
            _catalog = catalog;
            if (silkMaterial != null && _silkMaterial != silkMaterial)
            {
                DestroyRuntimeSilkMaterial();
                _silkMaterial = silkMaterial;
            }

            // Đồng bộ thông số thanh mảnh U8 kể cả trên instance có sẵn trong scene cũ
            segmentCount = 28;
            ribbonThickness = 10f;
            segmentOverlapPx = 3f;
            arrowHeadSize = 40f;
            headSocketInsetPx = 12f;

            EnsureRuntimeSilkMaterial();
            EnsureSegmentsAndHead();
            ApplyAssets();
        }

        public void ShowBezier(Vector2 localStart, Vector2 localEnd, bool isValidTarget = true)
        {
            EnsureRuntimeSilkMaterial();
            EnsureSegmentsAndHead();
            ApplyAssets();

            Vector2 delta = localEnd - localStart;
            float dist = delta.magnitude;
            if (dist < 12f)
            {
                Hide();
                return;
            }

            Vector2 midPoint = (localStart + localEnd) * 0.5f;
            float lift = Mathf.Max(minCurveLift, dist * curveLiftFactor);
            Vector2 controlPoint = midPoint + new Vector2(0f, lift);

            Vector2 endTangent = 2f * (localEnd - controlPoint);
            if (endTangent.sqrMagnitude < 0.001f)
            {
                endTangent = delta;
            }
            Vector2 endDir = endTangent.normalized;
            Vector2 ribbonEnd = localEnd - endDir * headSocketInsetPx;

            Material activeMat = isValidTarget ? (_runtimeSilkMaterial != null ? _runtimeSilkMaterial : _silkMaterial) : null;
            bool hasShaderMat = activeMat != null;
            float overlapPx = isValidTarget ? segmentOverlapPx : 0f;
            int count = _segments.Count;

            for (int i = 0; i < count; i++)
            {
                Image seg = _segments[i];

                // WCAG 1.4.1: không chỉ dựa vào màu sắc - ẩn các đoạn lẻ khi mục tiêu không hợp lệ để tạo nét đứt rõ ràng
                if (!isValidTarget && (i % 2 == 1))
                {
                    seg.gameObject.SetActive(false);
                    continue;
                }

                float t0 = i / (float)count;
                float t1 = (i + 1) / (float)count;
                float tMid = (i + 0.5f) / count;

                Vector2 p0 = EvaluateQuadraticBezier(localStart, controlPoint, ribbonEnd, t0);
                Vector2 p1 = EvaluateQuadraticBezier(localStart, controlPoint, ribbonEnd, t1);
                Vector2 segVec = p1 - p0;
                float segLen = segVec.magnitude;
                float angleDeg = Mathf.Atan2(segVec.y, segVec.x) * Mathf.Rad2Deg;

                // Thuôn mảnh hai đầu sợi tơ khí lực để hòa mượt vào lá bài và mũi Chu Sa
                float taper = isValidTarget
                    ? Mathf.Lerp(0.68f, 1.05f, Mathf.Sin(tMid * Mathf.PI))
                    : 0.82f;

                Color c;
                if (isValidTarget)
                {
                    float tipBlend = Mathf.SmoothStep(0.45f, 1f, tMid);
                    c = hasShaderMat
                        ? Color.Lerp(ValidShaderStartTint, ValidShaderTipTint, tipBlend)
                        : Color.Lerp(ValidRibbonStartColor, ValidRibbonTipColor, tipBlend);
                    c.a *= Mathf.Lerp(0.80f, 1f, tMid);
                }
                else
                {
                    c = InvalidRibbonColor;
                }

                seg.gameObject.SetActive(true);
                seg.color = c;
                seg.material = activeMat;

                RectTransform segRt = seg.rectTransform;
                segRt.anchoredPosition = (p0 + p1) * 0.5f;
                segRt.sizeDelta = new Vector2(segLen + overlapPx, ribbonThickness * taper);
                segRt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            }

            if (_arrowHeadImage != null)
            {
                _arrowHeadImage.gameObject.SetActive(true);
                _arrowHeadImage.color = isValidTarget ? ValidArrowHeadColor : InvalidArrowHeadColor;

                // arrow_head_silk.png hướng mũi lên trên (+Y), nên trừ 90 độ từ vector tiếp tuyến
                float headAngleDeg = Mathf.Atan2(endDir.y, endDir.x) * Mathf.Rad2Deg - 90f;
                RectTransform headRt = _arrowHeadImage.rectTransform;
                headRt.anchoredPosition = localEnd;
                headRt.sizeDelta = new Vector2(arrowHeadSize, arrowHeadSize);
                headRt.localRotation = Quaternion.Euler(0f, 0f, headAngleDeg);
                _arrowHeadImage.transform.SetAsLastSibling();
            }

            _isVisible = true;
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }

        public void ShowBetweenRects(
            RectTransform from,
            RectTransform to,
            RectTransform containerCanvasRect,
            bool isValidTarget = true)
        {
            if (from == null || to == null)
            {
                Hide();
                return;
            }

            Vector3 worldFrom = from.TransformPoint(from.rect.center);
            Vector3 worldTo = to.TransformPoint(to.rect.center);

            RectTransform localSpace = RectTransform;
            if (localSpace == null)
            {
                localSpace = containerCanvasRect;
            }
            if (localSpace == null)
            {
                Hide();
                return;
            }

            Vector2 centerOffset = localSpace.rect.center;
            Vector2 localStart = (Vector2)localSpace.InverseTransformPoint(worldFrom) - centerOffset;
            Vector2 localEnd = (Vector2)localSpace.InverseTransformPoint(worldTo) - centerOffset;
            ShowBezier(localStart, localEnd, isValidTarget);
        }

        public void Hide()
        {
            _isVisible = false;

            for (int i = 0; i < _segments.Count; i++)
            {
                if (_segments[i] != null)
                {
                    _segments[i].gameObject.SetActive(false);
                }
            }

            if (_arrowHeadImage != null)
            {
                _arrowHeadImage.gameObject.SetActive(false);
            }
        }

        private void EnsureRuntimeSilkMaterial()
        {
            if (_silkMaterial == null || _runtimeSilkMaterial != null) return;

            _runtimeSilkMaterial = new Material(_silkMaterial)
            {
                name = "SilkRibbonGlow_RuntimeU8",
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };

            if (_runtimeSilkMaterial.HasProperty(GlowIntensityShaderId))
            {
                _runtimeSilkMaterial.SetFloat(GlowIntensityShaderId, 0.85f);
            }
            if (_runtimeSilkMaterial.HasProperty(CoreColorShaderId))
            {
                _runtimeSilkMaterial.SetColor(CoreColorShaderId, AntiqueBronzeGoldCore);
            }
            if (_runtimeSilkMaterial.HasProperty(EdgeColorShaderId))
            {
                _runtimeSilkMaterial.SetColor(EdgeColorShaderId, CinnabarSilkEdge);
            }
        }

        private void DestroyRuntimeSilkMaterial()
        {
            if (_runtimeSilkMaterial == null) return;

            for (int i = 0; i < _segments.Count; i++)
            {
                if (_segments[i] != null && _segments[i].material == _runtimeSilkMaterial)
                {
                    _segments[i].material = null;
                }
            }

            if (Application.isPlaying)
            {
                Destroy(_runtimeSilkMaterial);
            }
            else
            {
                DestroyImmediate(_runtimeSilkMaterial);
            }
            _runtimeSilkMaterial = null;
        }

        private void EnsureSegmentsAndHead()
        {
            if (_segments.Count != segmentCount)
            {
                for (int i = 0; i < _segments.Count; i++)
                {
                    if (_segments[i] == null) continue;
                    if (Application.isPlaying) Destroy(_segments[i].gameObject);
                    else DestroyImmediate(_segments[i].gameObject);
                }
                _segments.Clear();

                for (int i = 0; i < segmentCount; i++)
                {
                    var segGo = new GameObject($"SilkSegment_{i}", typeof(RectTransform), typeof(Image));
                    segGo.transform.SetParent(transform, false);

                    var rt = segGo.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);

                    var img = segGo.GetComponent<Image>();
                    img.raycastTarget = false;
                    img.sprite = GetOrCreateWhiteSprite();
                    segGo.SetActive(false);
                    _segments.Add(img);
                }
            }

            if (_arrowHeadImage == null)
            {
                Transform existingHead = transform.Find("SilkArrowHead");
                GameObject headGo = existingHead != null
                    ? existingHead.gameObject
                    : new GameObject("SilkArrowHead", typeof(RectTransform), typeof(Image));
                if (existingHead == null)
                {
                    headGo.transform.SetParent(transform, false);
                }

                var rt = headGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(arrowHeadSize, arrowHeadSize);

                _arrowHeadImage = headGo.GetComponent<Image>();
                if (_arrowHeadImage == null) _arrowHeadImage = headGo.AddComponent<Image>();
                _arrowHeadImage.raycastTarget = false;
                _arrowHeadImage.preserveAspect = true;
                headGo.SetActive(false);
            }
        }

        private void ApplyAssets()
        {
            Sprite whiteSprite = GetOrCreateWhiteSprite();
            Material activeMat = _runtimeSilkMaterial != null ? _runtimeSilkMaterial : _silkMaterial;
            for (int i = 0; i < _segments.Count; i++)
            {
                if (_segments[i] != null)
                {
                    _segments[i].sprite = whiteSprite;
                    _segments[i].material = activeMat;
                }
            }

            if (_arrowHeadImage != null && _catalog != null && _catalog.arrowHeadSilk != null)
            {
                _arrowHeadImage.sprite = _catalog.arrowHeadSilk;
            }
        }

        private void OnDestroy()
        {
            DestroyRuntimeSilkMaterial();
        }

        private static Vector2 EvaluateQuadraticBezier(Vector2 p0, Vector2 p1, Vector2 p2, float t)
        {
            float u = 1f - t;
            return (u * u) * p0 + (2f * u * t) * p1 + (t * t) * p2;
        }

        private static Sprite GetOrCreateWhiteSprite()
        {
            if (_cachedWhiteSprite != null)
            {
                return _cachedWhiteSprite;
            }

            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                name = "SilkRibbonWhiteTex",
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };

            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            tex.SetPixels(pixels);
            tex.Apply();

            _cachedWhiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
            _cachedWhiteSprite.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            return _cachedWhiteSprite;
        }
    }
}
