using System;
using CuuChau.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CuuChau.Arena
{
    /// <summary>
    /// Thanh thời gian lượt trung tâm phong cách dây cháy Chu Sa -> Vàng đồng mượt,
    /// tích hợp dải chỉ báo 5 pha (Phán · Rút · Đánh · Bỏ · Kết) và đầu tàn lửa tròn phát sáng,
    /// neo gọn ngay phía trên chồng bài Rút/Bỏ ở trung tâm bàn đấu.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FuseTimerBar : MonoBehaviour
    {
        private static readonly string[] PhaseShortLabels = { "Phán", "Rút", "Đánh", "Bỏ", "Kết" };

        private static readonly Color PlaqueBgColor = new(0.065f, 0.052f, 0.044f, 0.88f);
        private static readonly Color PlaqueBorderColor = new(0.62f, 0.48f, 0.26f, 0.65f);
        private static readonly Color TrackColor = new(0.055f, 0.045f, 0.040f, 0.94f);
        private static readonly Color BorderColor = new(0.66f, 0.50f, 0.28f, 0.76f);
        private static readonly Color GoldFuseColor = new(0.88f, 0.70f, 0.32f, 1f);
        private static readonly Color CinnabarFuseColor = new(0.82f, 0.23f, 0.18f, 1f);
        private static readonly Color UrgentCinnabarColor = new(0.98f, 0.30f, 0.22f, 1f);

        private static readonly Color PhaseActiveBg = new(0.48f, 0.17f, 0.13f, 0.96f);
        private static readonly Color PhasePastBg = new(0.17f, 0.13f, 0.09f, 0.88f);
        private static readonly Color PhaseUpcomingBg = new(0.09f, 0.07f, 0.06f, 0.78f);

        private static Sprite s_cachedEmberSprite;

        private readonly Image[] _phasePillBgs = new Image[5];
        private readonly TextMeshProUGUI[] _phasePillTexts = new TextMeshProUGUI[5];

        private RectTransform _fillRect;
        private Image _fillImage;
        private RectTransform _sparkRect;
        private Image _sparkImage;
        private TextMeshProUGUI _phaseLabel;
        private TextMeshProUGUI _timeLabel;

        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private bool _built;

        private float _progress = 1f;
        private string _phaseText = "Pha Xuất Chiêu";
        private string _lastAppliedPhaseText;
        private int _explicitPhaseIndex = -1;
        private int _activePhaseIndex = 2;
        private int _lastDisplayedSec = -1;
        private int _lastDisplayedPct = -1;
        private float _durationSeconds;
        private float _remainingSeconds;
        private bool _autoCountdown;
        private bool _isPaused;
        private bool _reducedMotion;
        private float _pulseClock;

        public float NormalizedProgress => _progress;

        public void BuildHierarchyIfNeeded(TMP_FontAsset sansFont, TMP_FontAsset monoFont)
        {
            if (sansFont != null) _sansFont = sansFont;
            if (monoFont != null) _monoFont = monoFont;
            if (_built) return;

            var rootRt = transform as RectTransform;
            if (rootRt == null) rootRt = gameObject.AddComponent<RectTransform>();
            if (rootRt.sizeDelta == Vector2.zero)
            {
                rootRt.sizeDelta = new Vector2(384f, 64f);
            }

            // Subtle obsidian backing plate with 1px bronze rim
            var borderImg = GetComponent<Image>();
            if (borderImg == null) borderImg = gameObject.AddComponent<Image>();
            borderImg.color = PlaqueBorderColor;
            borderImg.raycastTarget = false;

            var plateGo = new GameObject("FusePlaqueInner", typeof(RectTransform), typeof(Image));
            plateGo.transform.SetParent(rootRt, false);
            var plateRt = plateGo.GetComponent<RectTransform>();
            plateRt.anchorMin = Vector2.zero;
            plateRt.anchorMax = Vector2.one;
            plateRt.offsetMin = new Vector2(1f, 1f);
            plateRt.offsetMax = new Vector2(-1f, -1f);
            var plateImg = plateGo.GetComponent<Image>();
            plateImg.color = PlaqueBgColor;
            plateImg.raycastTarget = false;

            // 1. Top 5-Phase Indicator Strip: Phán · Rút · Đánh · Bỏ · Kết
            var stripGo = new GameObject("PhaseIndicatorStrip", typeof(RectTransform));
            stripGo.transform.SetParent(plateRt, false);
            var stripRt = stripGo.GetComponent<RectTransform>();
            stripRt.anchorMin = new Vector2(0.02f, 0.60f);
            stripRt.anchorMax = new Vector2(0.98f, 0.95f);
            stripRt.offsetMin = Vector2.zero;
            stripRt.offsetMax = Vector2.zero;

            const float gapNorm = 0.012f;
            float segWidth = (1f - gapNorm * 4f) / 5f;
            for (int i = 0; i < 5; i++)
            {
                float xMin = i * (segWidth + gapNorm);
                float xMax = xMin + segWidth;

                var segGo = new GameObject($"PhaseStep_{i}", typeof(RectTransform), typeof(Image));
                segGo.transform.SetParent(stripRt, false);
                var segRt = segGo.GetComponent<RectTransform>();
                segRt.anchorMin = new Vector2(xMin, 0f);
                segRt.anchorMax = new Vector2(xMax, 1f);
                segRt.offsetMin = Vector2.zero;
                segRt.offsetMax = Vector2.zero;

                var segBg = segGo.GetComponent<Image>();
                segBg.color = PhaseUpcomingBg;
                segBg.raycastTarget = false;
                _phasePillBgs[i] = segBg;

                var segTextGo = new GameObject("StepLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                segTextGo.transform.SetParent(segRt, false);
                var segTextRt = segTextGo.GetComponent<RectTransform>();
                segTextRt.anchorMin = Vector2.zero;
                segTextRt.anchorMax = Vector2.one;
                segTextRt.offsetMin = new Vector2(2f, 0f);
                segTextRt.offsetMax = new Vector2(-2f, 0f);

                var segTmp = segTextGo.GetComponent<TextMeshProUGUI>();
                if (_sansFont != null) segTmp.font = _sansFont;
                segTmp.fontSize = 16f;
                segTmp.enableAutoSizing = true;
                segTmp.fontSizeMin = 13.5f;
                segTmp.fontSizeMax = 16f;
                segTmp.fontStyle = FontStyles.Bold;
                segTmp.color = CuuChauPalette.MutedIvoryText;
                segTmp.alignment = TextAlignmentOptions.Center;
                segTmp.textWrappingMode = TextWrappingModes.NoWrap;
                segTmp.text = PhaseShortLabels[i];
                segTmp.raycastTarget = false;
                _phasePillTexts[i] = segTmp;
            }

            // 2. Middle Row: Active Phase Banner + Countdown Time (>= 16f)
            var phaseGo = new GameObject("PhaseLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            phaseGo.transform.SetParent(plateRt, false);
            var phaseRt = phaseGo.GetComponent<RectTransform>();
            phaseRt.anchorMin = new Vector2(0.025f, 0.24f);
            phaseRt.anchorMax = new Vector2(0.78f, 0.57f);
            phaseRt.offsetMin = Vector2.zero;
            phaseRt.offsetMax = Vector2.zero;
            _phaseLabel = phaseGo.GetComponent<TextMeshProUGUI>();
            if (_sansFont != null) _phaseLabel.font = _sansFont;
            _phaseLabel.fontSize = 16f;
            _phaseLabel.enableAutoSizing = true;
            _phaseLabel.fontSizeMin = 13.5f;
            _phaseLabel.fontSizeMax = 16f;
            _phaseLabel.fontStyle = FontStyles.Bold;
            _phaseLabel.color = CuuChauPalette.GoldIvoryText;
            _phaseLabel.alignment = TextAlignmentOptions.MidlineLeft;
            _phaseLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _phaseLabel.overflowMode = TextOverflowModes.Truncate;
            _phaseLabel.raycastTarget = false;

            var timeGo = new GameObject("TimeLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            timeGo.transform.SetParent(plateRt, false);
            var timeRt = timeGo.GetComponent<RectTransform>();
            timeRt.anchorMin = new Vector2(0.78f, 0.24f);
            timeRt.anchorMax = new Vector2(0.975f, 0.57f);
            timeRt.offsetMin = Vector2.zero;
            timeRt.offsetMax = Vector2.zero;
            _timeLabel = timeGo.GetComponent<TextMeshProUGUI>();
            if (_monoFont != null) _timeLabel.font = _monoFont;
            else if (_sansFont != null) _timeLabel.font = _sansFont;
            _timeLabel.fontSize = 16f;
            _timeLabel.fontStyle = FontStyles.Bold;
            _timeLabel.color = new Color(0.98f, 0.86f, 0.58f, 1f);
            _timeLabel.alignment = TextAlignmentOptions.MidlineRight;
            _timeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _timeLabel.raycastTarget = false;

            // 3. Bottom Fuse Track + Rounded Glowing Ember Head
            var trackGo = new GameObject("FuseTrack", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(plateRt, false);
            var trackRt = trackGo.GetComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0.025f, 0.07f);
            trackRt.anchorMax = new Vector2(0.975f, 0.21f);
            trackRt.offsetMin = Vector2.zero;
            trackRt.offsetMax = Vector2.zero;
            var trackBorder = trackGo.GetComponent<Image>();
            trackBorder.color = BorderColor;
            trackBorder.raycastTarget = false;

            var innerGo = new GameObject("FuseInnerTrack", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(trackRt, false);
            var innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(1f, 1f);
            innerRt.offsetMax = new Vector2(-1f, -1f);
            var innerImg = innerGo.GetComponent<Image>();
            innerImg.color = TrackColor;
            innerImg.raycastTarget = false;

            var fillGo = new GameObject("FuseFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(innerRt, false);
            _fillRect = fillGo.GetComponent<RectTransform>();
            _fillRect.anchorMin = Vector2.zero;
            _fillRect.anchorMax = Vector2.one;
            _fillRect.offsetMin = Vector2.zero;
            _fillRect.offsetMax = Vector2.zero;
            _fillImage = fillGo.GetComponent<Image>();
            _fillImage.color = GoldFuseColor;
            _fillImage.raycastTarget = false;

            var sparkGo = new GameObject("FuseSpark", typeof(RectTransform), typeof(Image));
            sparkGo.transform.SetParent(innerRt, false);
            _sparkRect = sparkGo.GetComponent<RectTransform>();
            _sparkRect.anchorMin = new Vector2(1f, 0.5f);
            _sparkRect.anchorMax = new Vector2(1f, 0.5f);
            _sparkRect.pivot = new Vector2(0.5f, 0.5f);
            _sparkRect.anchoredPosition = Vector2.zero;
            _sparkRect.sizeDelta = new Vector2(16f, 16f);
            _sparkImage = sparkGo.GetComponent<Image>();
            _sparkImage.sprite = GetOrCreateEmberSprite();
            _sparkImage.preserveAspect = true;
            _sparkImage.color = new Color(1f, 0.92f, 0.62f, 1f);
            _sparkImage.raycastTarget = false;

            _built = true;
            RefreshPhaseStripVisuals();
            SetProgress(1f, _phaseText);
        }

        public void SetActiveTurnPhase(string turnPhaseCode)
        {
            if (string.IsNullOrWhiteSpace(turnPhaseCode))
            {
                _explicitPhaseIndex = -1;
            }
            else
            {
                _explicitPhaseIndex = turnPhaseCode.Trim().ToUpperInvariant() switch
                {
                    "JUDGE" => 0,
                    "DRAW" => 1,
                    "PLAY" => 2,
                    "DISCARD" => 3,
                    "END" or "GAME_OVER" => 4,
                    _ => -1,
                };
            }

            int nextIdx = _explicitPhaseIndex >= 0 ? _explicitPhaseIndex : InferPhaseIndexFromText(_phaseText);
            if (_activePhaseIndex != nextIdx)
            {
                _activePhaseIndex = nextIdx;
                RefreshPhaseStripVisuals();
            }
        }

        public void StartCountdown(float durationSeconds, string phaseText)
        {
            _durationSeconds = Mathf.Max(0.1f, durationSeconds);
            _remainingSeconds = _durationSeconds;
            _autoCountdown = true;
            _lastDisplayedSec = -1;
            _lastDisplayedPct = -1;
            SetProgress(1f, phaseText);
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
        }

        public void SetReducedMotion(bool reducedMotion)
        {
            _reducedMotion = reducedMotion;
            if (_reducedMotion && _sparkRect != null)
            {
                _sparkRect.localScale = Vector3.one;
            }
        }

        public void SetProgress(float normalized01, string phaseText)
        {
            if (!_built) BuildHierarchyIfNeeded(_sansFont, _monoFont);

            _progress = Mathf.Clamp01(normalized01);
            if (!string.IsNullOrEmpty(phaseText))
            {
                _phaseText = phaseText;
            }

            int resolvedPhaseIdx = _explicitPhaseIndex >= 0 ? _explicitPhaseIndex : InferPhaseIndexFromText(_phaseText);
            if (_activePhaseIndex != resolvedPhaseIdx)
            {
                _activePhaseIndex = resolvedPhaseIdx;
                RefreshPhaseStripVisuals();
            }

            if (_phaseLabel != null && !string.Equals(_lastAppliedPhaseText, _phaseText, StringComparison.Ordinal))
            {
                _lastAppliedPhaseText = _phaseText;
                _phaseLabel.text = _phaseText;
            }

            if (_fillRect != null)
            {
                _fillRect.anchorMax = new Vector2(_progress, 1f);
            }

            if (_sparkRect != null)
            {
                _sparkRect.anchorMin = new Vector2(_progress, 0.5f);
                _sparkRect.anchorMax = new Vector2(_progress, 0.5f);
                _sparkRect.anchoredPosition = Vector2.zero;
                if (_sparkImage != null)
                {
                    _sparkImage.enabled = _progress > 0.005f;
                }
            }

            if (_timeLabel != null)
            {
                if (_autoCountdown)
                {
                    int sec = Mathf.CeilToInt(Mathf.Max(0f, _remainingSeconds));
                    if (_lastDisplayedSec != sec || _lastDisplayedPct != -1)
                    {
                        _lastDisplayedSec = sec;
                        _lastDisplayedPct = -1;
                        _timeLabel.text = $"{sec}s";
                    }
                }
                else
                {
                    int pct = Mathf.RoundToInt(_progress * 100f);
                    if (_lastDisplayedPct != pct || _lastDisplayedSec != -1)
                    {
                        _lastDisplayedPct = pct;
                        _lastDisplayedSec = -1;
                        _timeLabel.text = $"{pct}%";
                    }
                }
            }

            ApplyVisualTone(0f);
        }

        public void TickTimer(float dt)
        {
            if (!_built) return;
            if (dt <= 0f) return;

            if (_autoCountdown && !_isPaused)
            {
                _remainingSeconds = Mathf.Max(0f, _remainingSeconds - dt);
                float norm = _durationSeconds > 0f ? _remainingSeconds / _durationSeconds : 0f;
                SetProgress(norm, _phaseText);
            }

            bool isUrgent = _progress < 0.25f && _progress > 0f;
            float speed = isUrgent ? 8.5f : 2.2f;
            _pulseClock += dt * speed;

            float pulse = _reducedMotion ? 0f : (0.5f + 0.5f * Mathf.Sin(_pulseClock));
            ApplyVisualTone(pulse);
        }

        private void RefreshPhaseStripVisuals()
        {
            if (!_built) return;
            for (int i = 0; i < 5; i++)
            {
                Image bg = _phasePillBgs[i];
                TextMeshProUGUI txt = _phasePillTexts[i];
                if (bg == null || txt == null) continue;

                if (i == _activePhaseIndex)
                {
                    bg.color = PhaseActiveBg;
                    txt.color = CuuChauPalette.GoldIvoryText;
                }
                else if (i < _activePhaseIndex)
                {
                    bg.color = PhasePastBg;
                    txt.color = CuuChauPalette.BronzeGoldText;
                }
                else
                {
                    bg.color = PhaseUpcomingBg;
                    txt.color = CuuChauPalette.MutedIvoryText;
                }
            }
        }

        private static int InferPhaseIndexFromText(string text)
        {
            if (string.IsNullOrEmpty(text)) return 2;
            if (text.IndexOf("Phán Xét", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("Tinh Bàn", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("Hàn Giang", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 0;
            }
            if (text.IndexOf("Rút Bài", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("Kỳ Tập", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 1;
            }
            if (text.IndexOf("Bỏ Bài", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("Tĩnh Tâm", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 3;
            }
            if (text.IndexOf("Kết Thúc", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("Ván Đấu Kết Thúc", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 4;
            }
            return 2;
        }

        private void ApplyVisualTone(float pulse01)
        {
            if (_fillImage == null) return;

            bool isUrgent = _progress < 0.25f;
            Color baseColor = Color.Lerp(CinnabarFuseColor, GoldFuseColor, Mathf.SmoothStep(0f, 1f, _progress));
            if (isUrgent)
            {
                baseColor = Color.Lerp(CinnabarFuseColor, UrgentCinnabarColor, pulse01 * 0.7f);
            }
            _fillImage.color = baseColor;

            if (_sparkImage != null && _sparkRect != null)
            {
                if (_reducedMotion)
                {
                    _sparkRect.localScale = Vector3.one;
                    _sparkImage.color = isUrgent ? new Color(1f, 0.48f, 0.32f, 1f) : new Color(1f, 0.92f, 0.62f, 1f);
                }
                else
                {
                    float scale = isUrgent ? Mathf.Lerp(1.0f, 1.38f, pulse01) : Mathf.Lerp(0.96f, 1.15f, pulse01);
                    _sparkRect.localScale = new Vector3(scale, scale, 1f);
                    _sparkImage.color = isUrgent
                        ? Color.Lerp(new Color(1f, 0.42f, 0.26f, 1f), new Color(1f, 0.90f, 0.65f, 1f), pulse01)
                        : new Color(1f, 0.92f, 0.62f, 0.96f);
                }
            }

            if (_timeLabel != null)
            {
                _timeLabel.color = isUrgent
                    ? new Color(1f, 0.58f, 0.48f, 1f)
                    : new Color(0.98f, 0.86f, 0.58f, 1f);
            }
        }

        private static Sprite GetOrCreateEmberSprite()
        {
            if (s_cachedEmberSprite != null) return s_cachedEmberSprite;

            const int size = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = "RuntimeEmberOrb",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild,
            };

            float center = (size - 1) * 0.5f;
            float maxR = size * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist01 = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / maxR);
                    float core = Mathf.Clamp01(1f - dist01);
                    float alpha = Mathf.Pow(core, 1.45f);
                    byte r = 255;
                    byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(170f, 255f, core));
                    byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(70f, 235f, core * core));
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(r, g, b, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);

            s_cachedEmberSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            s_cachedEmberSprite.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            return s_cachedEmberSprite;
        }
    }
}
