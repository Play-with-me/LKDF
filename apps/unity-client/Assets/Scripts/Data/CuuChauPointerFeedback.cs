using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CuuChau.Data
{
    /// <summary>
    /// Quản lý con trỏ chuột (Bàn tay cho nút bấm được / Dấu cấm cho nút khóa) và hiệu ứng hover/nhấn vật lý
    /// giúp người chơi phân biệt tức thì nút khả dụng vs nút đang khóa mà không bị rối mắt.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CuuChauPointerFeedback : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler
    {
        private static Texture2D s_handCursorTex;
        private static Texture2D s_blockedCursorTex;
        private static CuuChauPointerFeedback s_activeHoverOwner;
        private static bool s_globalReducedMotion;
        private static Action<string> s_uiSfxHandler;
        private static float s_lastHoverSfxUnscaledTime = -1f;

        [SerializeField] private Selectable targetSelectable;
        [SerializeField] private RectTransform scaleTarget;
        [SerializeField] private CanvasGroup opacityTarget;
        [SerializeField] private bool enableScaleLift = true;
        [SerializeField] private float hoverScale = 1.022f;
        [SerializeField] private bool manageGraphicTint = true;
        [SerializeField] private bool enableHoverSfx = true;

        private Vector3 _baseScale = Vector3.one;
        private bool _hasBaseScale;
        private Color _baseGraphicColor = Color.white;
        private bool _hasBaseGraphicColor;
        private bool _hovered;
        private bool _pressed;
        private bool _lastInteractable = true;

        public static void SetUiSfxHandler(Action<string> handler)
        {
            s_uiSfxHandler = handler;
        }

        public static void SetGlobalReducedMotion(bool reduced)
        {
            s_globalReducedMotion = reduced;
        }

        public static void ResetCursorToDefault()
        {
            s_activeHoverOwner = null;
            if (!Application.isBatchMode)
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            }
        }

        public void SetManageGraphicTint(bool manage)
        {
            manageGraphicTint = manage;
            if (!manage && opacityTarget == null)
            {
                opacityTarget = GetComponent<CanvasGroup>();
            }
        }

        public void SetEnableHoverSfx(bool enabled)
        {
            enableHoverSfx = enabled;
        }

        public void RefreshBaseGraphicColor()
        {
            if (targetSelectable == null) targetSelectable = GetComponent<Selectable>();
            if (targetSelectable != null && targetSelectable.targetGraphic != null)
            {
                _baseGraphicColor = targetSelectable.targetGraphic.color;
                _hasBaseGraphicColor = true;
            }
        }

        public static CuuChauPointerFeedback Attach(GameObject go, bool allowScaleLift = true, float customHoverScale = 1.022f)
        {
            if (go == null) return null;
            var fb = go.GetComponent<CuuChauPointerFeedback>();
            if (fb == null) fb = go.AddComponent<CuuChauPointerFeedback>();
            fb.targetSelectable = go.GetComponent<Selectable>();
            fb.scaleTarget = go.GetComponent<RectTransform>();
            fb.enableScaleLift = allowScaleLift;
            fb.hoverScale = customHoverScale;
            fb.CaptureBaseScale();
            fb.RefreshDisabledVisualState(force: true);
            return fb;
        }

        public static void AttachAllUnder(Transform root, bool allowScaleLift = true)
        {
            if (root == null) return;
            Selectable[] selectables = root.GetComponentsInChildren<Selectable>(includeInactive: true);
            for (int i = 0; i < selectables.Length; i++)
            {
                Selectable sel = selectables[i];
                if (sel == null) continue;
                bool isButton = sel is Button;
                bool isStatefulChip = sel.gameObject.name.StartsWith("BotTarget_", StringComparison.Ordinal) ||
                                      sel.gameObject.name.StartsWith("SoloSeats_", StringComparison.Ordinal) ||
                                      sel.gameObject.name.StartsWith("Chip_", StringComparison.Ordinal) ||
                                      sel.gameObject.name.StartsWith("TabBtn_", StringComparison.Ordinal);
                bool manageTint = isButton &&
                                  !isStatefulChip &&
                                  !sel.gameObject.name.Contains("Backdrop", StringComparison.OrdinalIgnoreCase);
                CuuChauPointerFeedback fb = Attach(sel.gameObject, isButton, 1.022f);
                if (fb != null)
                {
                    if (!manageTint)
                    {
                        fb.SetManageGraphicTint(false);
                    }
                    fb.SetEnableHoverSfx(isButton && !sel.gameObject.name.Contains("Backdrop", StringComparison.OrdinalIgnoreCase));
                }
            }
        }

        private void Awake()
        {
            if (targetSelectable == null) targetSelectable = GetComponent<Selectable>();
            if (scaleTarget == null) scaleTarget = transform as RectTransform;
            CaptureBaseScale();
            RefreshDisabledVisualState(force: true);
        }

        private void OnEnable()
        {
            CaptureBaseScale();
            RefreshDisabledVisualState(force: true);
        }

        private void OnDisable()
        {
            _hovered = false;
            _pressed = false;
            if (scaleTarget != null && _hasBaseScale)
            {
                scaleTarget.localScale = _baseScale;
            }
            if (s_activeHoverOwner == this)
            {
                ResetCursorToDefault();
            }
        }

        private void OnDestroy()
        {
            if (s_activeHoverOwner == this)
            {
                ResetCursorToDefault();
            }
        }

        private void Update()
        {
            bool interactable = IsSelectableInteractable();
            if (interactable != _lastInteractable)
            {
                RefreshDisabledVisualState(force: true);
                if (_hovered)
                {
                    ApplyCursorForState(interactable);
                    ApplyScaleVisual();
                }
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            bool wasHovered = _hovered;
            _hovered = true;
            _pressed = false;
            s_activeHoverOwner = this;
            bool interactable = IsSelectableInteractable();
            ApplyCursorForState(interactable);
            ApplyScaleVisual();
            if (!wasHovered && interactable && enableHoverSfx)
            {
                float now = Time.unscaledTime;
                if (now - s_lastHoverSfxUnscaledTime >= 0.055f)
                {
                    s_lastHoverSfxUnscaledTime = now;
                    s_uiSfxHandler?.Invoke("sfx-hover");
                }
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            if (s_activeHoverOwner == this)
            {
                ResetCursorToDefault();
            }
            ApplyScaleVisual();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsSelectableInteractable()) return;
            _pressed = true;
            ApplyScaleVisual();
            if (targetSelectable is Button &&
                !gameObject.name.Contains("Backdrop", StringComparison.OrdinalIgnoreCase))
            {
                s_uiSfxHandler?.Invoke("sfx-click");
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            ApplyScaleVisual();
        }

        private void CaptureBaseScale()
        {
            if (scaleTarget != null && !_hasBaseScale)
            {
                Vector3 s = scaleTarget.localScale;
                _baseScale = s.sqrMagnitude > 0.0001f ? s : Vector3.one;
                _hasBaseScale = true;
            }
            if (!_hasBaseGraphicColor)
            {
                if (targetSelectable == null) targetSelectable = GetComponent<Selectable>();
                if (targetSelectable != null && targetSelectable.targetGraphic != null)
                {
                    _baseGraphicColor = targetSelectable.targetGraphic.color;
                    _hasBaseGraphicColor = true;
                }
            }
        }

        private bool IsSelectableInteractable()
        {
            if (targetSelectable == null) targetSelectable = GetComponent<Selectable>();
            return targetSelectable == null || targetSelectable.IsInteractable();
        }

        private void ApplyScaleVisual()
        {
            if (scaleTarget == null || !_hasBaseScale) return;

            bool interactable = IsSelectableInteractable();
            float mult = 1f;
            if (interactable && enableScaleLift && !s_globalReducedMotion)
            {
                if (_pressed)
                {
                    mult = CuuChauMotionTokens.PressActiveScale;
                }
                else if (_hovered)
                {
                    mult = hoverScale;
                }
            }
            scaleTarget.localScale = _baseScale * mult;

            if (manageGraphicTint && targetSelectable != null && targetSelectable.targetGraphic != null)
            {
                if (!_hasBaseGraphicColor)
                {
                    _baseGraphicColor = targetSelectable.targetGraphic.color;
                    _hasBaseGraphicColor = true;
                }
                if (!interactable)
                {
                    targetSelectable.targetGraphic.color = _baseGraphicColor * new Color(0.55f, 0.52f, 0.48f, 0.70f);
                }
                else if (_pressed)
                {
                    targetSelectable.targetGraphic.color = _baseGraphicColor * new Color(0.92f, 0.88f, 0.80f, 1f);
                }
                else if (_hovered)
                {
                    targetSelectable.targetGraphic.color = _baseGraphicColor * new Color(1.08f, 1.05f, 0.96f, 1f);
                }
                else
                {
                    targetSelectable.targetGraphic.color = _baseGraphicColor;
                }
            }
        }

        public void RefreshDisabledVisualState(bool force = false)
        {
            bool interactable = IsSelectableInteractable();
            if (!force && interactable == _lastInteractable) return;
            _lastInteractable = interactable;

            if (opacityTarget == null)
            {
                opacityTarget = GetComponent<CanvasGroup>();
                if (opacityTarget == null && targetSelectable is Button)
                {
                    opacityTarget = gameObject.AddComponent<CanvasGroup>();
                }
            }

            if (opacityTarget != null)
            {
                opacityTarget.alpha = interactable ? 1f : 0.48f;
            }

            ApplyScaleVisual();
        }

        private static void ApplyCursorForState(bool interactable)
        {
            if (Application.isBatchMode) return;
            EnsureCursorTextures();
            if (interactable)
            {
                Cursor.SetCursor(s_handCursorTex, new Vector2(8f, 2f), CursorMode.Auto);
            }
            else
            {
                Cursor.SetCursor(s_blockedCursorTex, new Vector2(16f, 16f), CursorMode.Auto);
            }
        }

        private static void EnsureCursorTextures()
        {
            if (s_handCursorTex == null) s_handCursorTex = BuildHandCursorTexture();
            if (s_blockedCursorTex == null) s_blockedCursorTex = BuildBlockedCursorTexture();
        }

        private static Texture2D BuildHandCursorTexture()
        {
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            Color32 fill = new(246, 232, 186, 255);    // Warm gold ivory inside
            Color32 border = new(26, 18, 12, 255);     // Crisp obsidian outline
            Color32 clear = new(0, 0, 0, 0);
            var px = new Color32[S * S];
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            // Signed-distance pointing hand silhouette in top-left bitmap coordinates (y flipped on upload)
            bool[,] shape = new bool[S, S];
            void FillRect(int x0, int y0, int x1, int y1)
            {
                for (int y = Mathf.Max(1, y0); y <= Mathf.Min(S - 2, y1); y++)
                {
                    for (int x = Mathf.Max(1, x0); x <= Mathf.Min(S - 2, x1); x++)
                    {
                        shape[x, y] = true;
                    }
                }
            }

            // Index finger tip at (8,2)
            FillRect(7, 2, 10, 15);
            // Middle, ring, pinky fingers
            FillRect(11, 9, 14, 17);
            FillRect(15, 10, 18, 18);
            FillRect(19, 12, 22, 19);
            // Palm base
            FillRect(7, 13, 22, 24);
            // Thumb
            FillRect(4, 15, 7, 20);
            // Wrist cuff
            FillRect(9, 25, 20, 27);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int texY = (S - 1) - y;
                    int idx = texY * S + x;
                    if (shape[x, y])
                    {
                        px[idx] = fill;
                    }
                    else
                    {
                        bool nearShape = false;
                        for (int dy = -1; dy <= 1 && !nearShape; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx;
                                int ny = y + dy;
                                if (nx >= 0 && nx < S && ny >= 0 && ny < S && shape[nx, ny])
                                {
                                    nearShape = true;
                                    break;
                                }
                            }
                        }
                        if (nearShape) px[idx] = border;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildBlockedCursorTexture()
        {
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var px = new Color32[S * S];
            float c = 15.5f;
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    bool inRing = dist >= 7.2f && dist <= 10.2f;
                    bool inSlash = dist <= 9.5f && Mathf.Abs(dx + dy) <= 2.1f;
                    bool inOuterEdge = (dist >= 5.9f && dist <= 11.5f) && (!inRing && !inSlash)
                        && (dist >= 6.1f && dist <= 11.4f && (Mathf.Abs(dist - 8.7f) < 2.6f || Mathf.Abs(dx + dy) <= 3.2f));

                    if (inRing || inSlash)
                    {
                        px[y * S + x] = new Color32(224, 78, 68, 255); // Restrained Cinnabar Prohibition
                    }
                    else if (inOuterEdge)
                    {
                        px[y * S + x] = new Color32(20, 14, 12, 235);
                    }
                    else
                    {
                        px[y * S + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }
    }
}
