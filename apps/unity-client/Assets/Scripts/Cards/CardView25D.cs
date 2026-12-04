using System;
using CuuChau.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CuuChau.Cards
{
    /// <summary>
    /// Thẻ bài 2.5D tương tác cho uGUI + TMP (Bố cục Top-Left Exposed Header K1-01):
    /// - Khung 9-slice 24px lụa giấy Tuyên ấm toàn phần.
    /// - Góc trên-trái: Huy hiệu Số+Chất nền Hắc Diệu (#14100DEA, tương phản >10:1 cho ♠/♣ #F5EBD6 & ♥/♦ #FF6B61).
    /// - Dải tiêu đề góc trên căn trái (mực #1A120B trên giấy Tuyên) + Nhãn Loại/Cơ chế luôn hiển thị cho cả 36 mặt bài,
    ///   bảo đảm dù xòe 10–12 lá chồng 45–50% vẫn đọc rõ [Số+Chất] + Tên bài + Loại bài ở mép trái lộ diện.
    /// - Cửa sổ tranh 4:3 (166x138 tại y=-18) bo viền đồng mảnh 1px tách sạch khỏi viền khung ngoài.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class CardView25D : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler,
        IPointerClickHandler
    {
        public static readonly Vector2 DefaultCardSize = new Vector2(210f, 296f);

        private static readonly Color ArtBackdropColor = new Color(0.06f, 0.05f, 0.045f, 1f);
        private static readonly Color GlowIdlePlayableColor = new Color(0.90f, 0.72f, 0.28f, 0.32f);
        private static readonly Color GlowActiveColor = new Color(0.95f, 0.78f, 0.32f, 0.42f);
        private static readonly Color GlowCommitColor = new Color(0.92f, 0.30f, 0.18f, 0.58f);
        private static readonly Color UnplayableTint = new Color(0.68f, 0.65f, 0.61f, 1f);

        private const float ActiveLiftSmoothTime = 0.036f;
        private const float ReturnRestSmoothTime = 0.068f;
        private const float SelectedLiftY = 22f;
        private const float SelectedScaleBoost = 1.04f;
        private const float PressOffsetY = -4f;

        private const float UnplayableTetherMaxX = 18f;
        private const float UnplayableTetherMaxY = 20f;
        private const float UnplayableTetherSoftnessPx = 32f;
        private const float FlickCommitVelocityY = 680f;
        private const float FlickCommitMinThresholdRatio = 0.58f;

        private const float RejectShakeDurationSec = 0.26f;
        private const float RejectShakeAmplitudePx = 11f;
        private const float RejectShakeRotDeg = 2.8f;
        private const float RejectShakeAngularFreq = 42f;
        private const float RejectShakeDampingRatio = 0.34f;

        private const float DefaultDealDurationSec = 0.22f;
        private const float VelocityStretchFactor = 0.000032f;
        private const float MaxVelocityStretchDeviation = 0.035f;
        private const float MinSpeedForStretchPx = 8f;

        private static readonly int DissolveAmountId = Shader.PropertyToID("_DissolveAmount");

        [Header("Vật Lý Thẻ Bài")]
        [SerializeField] private float hoverScale = 1.24f;
        [SerializeField] private float hoverLiftY = 40f;
        [SerializeField] private float dragScale = 1.18f;
        [SerializeField] private float dragCommitScale = 1.22f;
        [SerializeField] private float playThresholdY = 150f;
        [SerializeField] private float positionSmoothTime = 0.036f;
        [SerializeField] private float rotationSmoothTime = 0.045f;
        [SerializeField] private float scaleSmoothTime = 0.036f;
        [SerializeField] private float maxDragTiltDeg = 10f;

        private RectTransform _rectTransform;
        private CanvasGroup _dealCanvasGroup;
        private Image _selectionGlowImage;
        private Image _frameImage;
        private Image _artBorderImage;
        private Image _artBackdropImage;
        private Image _artImage;
        private Image _badgeImage;
        private TextMeshProUGUI _rankText;
        private Image _suitImage;
        private TextMeshProUGUI _titleText;
        private Image _categoryPillBorder;
        private Image _categoryPillBg;
        private TextMeshProUGUI _categoryPillText;
        private Image _cardBackImage;

        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private bool _hierarchyBuilt;
        private bool _reducedMotion;

        private Material _burnMaterialTemplate;
        private Material _burnMaterialInstance;
        private bool _burnMaterialApplied;
        private float _dissolveAmount;

        private bool _isPressed;
        private float _pressElapsed;

        private bool _rejectShakeActive;
        private float _rejectShakeElapsed;
        private float _lastShakeOffsetX;
        private float _lastShakeRotDeg;

        private bool _dealActive;
        private float _dealDelayRemaining;
        private float _dealElapsed;
        private float _dealDuration = DefaultDealDurationSec;
        private Vector2 _dealStartOffset;
        private float _dealStartRotDeg;

        private Vector2 _restAnchoredPos;
        private float _restRotationZ;
        private float _restScale = 1f;
        private int _baseSiblingIndex = -1;

        private Vector2 _targetAnchoredPos;
        private float _targetRotationZ;
        private float _targetScale = 1f;

        private float _currentBaseRotZ;
        private float _currentUniformScale = 1f;

        private Vector2 _posVelocity;
        private float _rotVelocity;
        private float _scaleVelocity;

        private Vector2 _dragOffsetLocal;
        private Vector2 _dragStartLocalPoint;
        private Vector2 _dragVelocityPxPerSec;
        private Vector2 _lastDragLocalPoint;
        private bool _hasLastDragPoint;
        private float _lastDragSampleUnscaledTime;
        private bool _draggedThisPress;
        private bool _abovePlayThreshold;

        public string InstanceId { get; private set; }
        public string CardId => InstanceId;
        public string CardKey { get; private set; }
        public string TitleVi { get; private set; }
        public string DisplayNameVi => TitleVi;
        public string Rank { get; private set; }
        public string Suit { get; private set; }
        public bool IsPlayable { get; private set; }
        public bool IsFaceUp { get; private set; } = true;
        public bool IsHovered { get; private set; }
        public bool IsDragging { get; private set; }
        public bool IsSelected { get; private set; }
        public bool IsPressed => _isPressed;
        public Vector2 RestAnchoredPosition => _restAnchoredPos;
        public float PlayThresholdY => playThresholdY;
        public float HoverScale => hoverScale;

        public bool ReducedMotion
        {
            get => _reducedMotion;
            set => SetReducedMotion(value);
        }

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

        public event Action<CardView25D, bool> OnHoverChanged;
        public event Action<CardView25D> OnClicked;
        public event Action<CardView25D, Vector2> OnDragMoved;
        public event Action<CardView25D, Vector2, bool> OnReleased;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _currentBaseRotZ = NormalizeSignedAngle(_rectTransform.localEulerAngles.z);
            _currentUniformScale = _rectTransform.localScale.x > 0.001f ? _rectTransform.localScale.x : 1f;
        }

        private void OnDisable()
        {
            _isPressed = false;
            _pressElapsed = 0f;
            IsDragging = false;
            IsHovered = false;
            _abovePlayThreshold = false;
            _dragVelocityPxPerSec = Vector2.zero;
            _hasLastDragPoint = false;
            _rejectShakeActive = false;
            _rejectShakeElapsed = 0f;
            _lastShakeOffsetX = 0f;
            _lastShakeRotDeg = 0f;
            _dealActive = false;
            _dealDelayRemaining = 0f;
            _dealElapsed = 0f;
            if (_dealCanvasGroup != null)
            {
                _dealCanvasGroup.alpha = 1f;
            }
        }

        private void OnDestroy()
        {
            ReleaseBurnMaterialInstance();
        }

        private void Update()
        {
            if (!Application.isPlaying || !_hierarchyBuilt)
            {
                return;
            }

            RectTransform rt = RectTransform;
            float rawDt = Time.unscaledDeltaTime;

            if (_dealActive)
            {
                UpdateDealEntrance(rt, rawDt);
                return;
            }

            float dt = Mathf.Clamp(rawDt, 0.0001f, 0.05f);

            if (IsDragging && _hasLastDragPoint && (Time.unscaledTime - _lastDragSampleUnscaledTime) > dt * 1.5f)
            {
                float decay = Mathf.Exp(-dt / 0.035f);
                _dragVelocityPxPerSec *= decay;
            }

            Vector2 desiredPos = _targetAnchoredPos;
            float desiredUniformScale = _targetScale;

            if (_isPressed && !IsDragging && !_reducedMotion)
            {
                _pressElapsed = Mathf.Min(CuuChauMotionTokens.PressDurationSec, _pressElapsed + rawDt);
                float pressT = CuuChauMotionTokens.PressDurationSec > 0.0001f
                    ? _pressElapsed / CuuChauMotionTokens.PressDurationSec
                    : 1f;
                float pressBlend = CuuChauMotionTokens.EaseOutStrong(pressT);
                desiredPos.y += PressOffsetY * pressBlend;
                desiredUniformScale *= Mathf.Lerp(1f, CuuChauMotionTokens.PressActiveScale, pressBlend);
            }

            if (_reducedMotion)
            {
                _posVelocity = Vector2.zero;
                _rotVelocity = 0f;
                _scaleVelocity = 0f;
                _rejectShakeActive = false;
                _lastShakeOffsetX = 0f;
                _lastShakeRotDeg = 0f;
                _currentBaseRotZ = IsDragging ? 0f : _targetRotationZ;
                _currentUniformScale = desiredUniformScale;

                rt.anchoredPosition = desiredPos;
                rt.localRotation = Quaternion.Euler(0f, 0f, _currentBaseRotZ);
                rt.localScale = new Vector3(_currentUniformScale, _currentUniformScale, 1f);
                return;
            }

            bool isLiftingOrActive = IsDragging || IsHovered || IsSelected || _isPressed;
            float activePosSmoothTime = isLiftingOrActive ? ActiveLiftSmoothTime : ReturnRestSmoothTime;
            float activeRotSmoothTime = IsDragging ? rotationSmoothTime : (isLiftingOrActive ? ActiveLiftSmoothTime : ReturnRestSmoothTime);
            float activeScaleSmoothTime = isLiftingOrActive ? ActiveLiftSmoothTime : ReturnRestSmoothTime;

            Vector2 unshakenPos = rt.anchoredPosition - new Vector2(_lastShakeOffsetX, 0f);
            Vector2 nextPos = Vector2.SmoothDamp(unshakenPos, desiredPos, ref _posVelocity, activePosSmoothTime, Mathf.Infinity, dt);

            float shakeOffsetX = 0f;
            float shakeRotDeg = 0f;
            if (_rejectShakeActive)
            {
                _rejectShakeElapsed += rawDt;
                if (_rejectShakeElapsed >= RejectShakeDurationSec)
                {
                    _rejectShakeActive = false;
                    _rejectShakeElapsed = 0f;
                    if (!IsHovered && !IsDragging && (nextPos - desiredPos).sqrMagnitude < 0.25f)
                    {
                        nextPos = desiredPos;
                        _posVelocity = Vector2.zero;
                    }
                }
                else
                {
                    float osc = CuuChauMotionTokens.EvaluateDampedOscillation(
                        _rejectShakeElapsed,
                        RejectShakeAngularFreq,
                        RejectShakeDampingRatio);
                    shakeOffsetX = osc * RejectShakeAmplitudePx;
                    shakeRotDeg = osc * RejectShakeRotDeg;
                }
            }

            _lastShakeOffsetX = shakeOffsetX;
            _lastShakeRotDeg = shakeRotDeg;
            rt.anchoredPosition = nextPos + new Vector2(shakeOffsetX, 0f);

            float desiredRot = _targetRotationZ;
            if (IsDragging && IsPlayable)
            {
                desiredRot = Mathf.Clamp(-_posVelocity.x * 0.015f, -maxDragTiltDeg, maxDragTiltDeg);
            }

            float nextRot = Mathf.SmoothDampAngle(_currentBaseRotZ, desiredRot, ref _rotVelocity, activeRotSmoothTime, Mathf.Infinity, dt);
            _currentBaseRotZ = nextRot;
            rt.localRotation = Quaternion.Euler(0f, 0f, nextRot + shakeRotDeg);

            float nextScale = Mathf.SmoothDamp(_currentUniformScale, desiredUniformScale, ref _scaleVelocity, activeScaleSmoothTime, Mathf.Infinity, dt);
            _currentUniformScale = nextScale;

            float verticalSpeed = Mathf.Abs(_posVelocity.y);
            if (!IsDragging && verticalSpeed >= MinSpeedForStretchPx)
            {
                float stretch = Mathf.Clamp(1f + verticalSpeed * VelocityStretchFactor, 1f, 1f + MaxVelocityStretchDeviation);
                rt.localScale = CuuChauMotionTokens.VolumePreservingScale(nextScale, stretch, MaxVelocityStretchDeviation);
            }
            else
            {
                rt.localScale = new Vector3(nextScale, nextScale, 1f);
            }
        }

        public void BuildHierarchyIfNeeded(
            VisualCatalogSO catalog,
            TMP_FontAsset serifFont,
            TMP_FontAsset sansFont,
            TMP_FontAsset monoFont)
        {
            if (catalog != null) _catalog = catalog;
            if (serifFont != null) _serifFont = serifFont;
            if (sansFont != null) _sansFont = sansFont;
            if (monoFont != null) _monoFont = monoFont;

            if (_hierarchyBuilt && _frameImage != null && _artImage != null && _rankText != null && _titleText != null && _categoryPillText != null)
            {
                ApplyFontAndCatalogRefs();
                return;
            }

            RectTransform rt = RectTransform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (rt.sizeDelta.sqrMagnitude < 1f)
            {
                rt.sizeDelta = DefaultCardSize;
            }

            // 1. Viền sáng 9-slice ôm sát khung lá bài (rỗng tâm để không bao giờ ám màu nền)
            _selectionGlowImage = GetOrCreateImage("SelectionGlow", rt, Vector2.zero, new Vector2(218f, 304f), raycastTarget: false);
            _selectionGlowImage.type = Image.Type.Sliced;
            _selectionGlowImage.fillCenter = false;
            _selectionGlowImage.pixelsPerUnitMultiplier = 2.0f;
            _selectionGlowImage.preserveAspect = false;
            _selectionGlowImage.color = Color.clear;

            // 2. Khung 9-slice gỗ mun & đồng cổ 24px (tỷ lệ 1.35x -> viền 18px thanh thoát) với nền giấy Tuyên ấm toàn phần
            _frameImage = GetOrCreateImage("CardFrame", rt, Vector2.zero, DefaultCardSize, raycastTarget: true);
            _frameImage.type = Image.Type.Sliced;
            _frameImage.pixelsPerUnitMultiplier = 1.35f;
            _frameImage.preserveAspect = false;
            _frameImage.color = Color.white;

            // 3. Cửa sổ tranh hài hòa (168x158 tại y = -34) kèm viền đồng mảnh 1px (170x160)
            _artBorderImage = GetOrCreateImage("CardArtBorder", rt, new Vector2(0f, -34f), new Vector2(170f, 160f), raycastTarget: false);
            _artBorderImage.color = CuuChauPalette.AntiqueBronzeMuted;

            _artBackdropImage = GetOrCreateImage("CardArtBackdrop", rt, new Vector2(0f, -34f), new Vector2(168f, 158f), raycastTarget: false);
            _artBackdropImage.color = ArtBackdropColor;

            _artImage = GetOrCreateImage("CardArt", rt, new Vector2(0f, -34f), new Vector2(168f, 158f), raycastTarget: false);
            _artImage.preserveAspect = false;

            // 4. Huy hiệu Số + Chất góc trên-trái (-72, 114), kích thước (36, 50) nền Hắc Diệu #14100DEA
            _badgeImage = GetOrCreateImage("RankSuitBadge", rt, new Vector2(-72f, 114f), new Vector2(36f, 50f), raycastTarget: false);
            _badgeImage.color = CuuChauPalette.ObsidianRankPill;

            _rankText = GetOrCreateTmp("RankText", _badgeImage.rectTransform, new Vector2(0f, 12f), new Vector2(34f, 25f), 23f, TextAlignmentOptions.Center);
            _rankText.fontStyle = FontStyles.Bold;
            _rankText.enableAutoSizing = true;
            _rankText.fontSizeMin = 17f;
            _rankText.fontSizeMax = 23f;
            _rankText.textWrappingMode = TextWrappingModes.NoWrap;

            _suitImage = GetOrCreateImage("SuitIcon", _badgeImage.rectTransform, new Vector2(0f, -12f), new Vector2(19f, 19f), raycastTarget: false);
            _suitImage.preserveAspect = true;

            // 5. Tiêu đề lá bài góc trên căn trái (x: -48 .. +58, y: +83 .. +131, cao 48px đủ 2 dòng không bao giờ cụt chữ!)
            _titleText = GetOrCreateTmp("CardTitle", rt, new Vector2(5f, 107f), new Vector2(106f, 48f), 16.5f, TextAlignmentOptions.MidlineLeft);
            _titleText.fontStyle = FontStyles.Normal;
            _titleText.color = CuuChauPalette.ObsidianInk;
            _titleText.richText = false;
            _titleText.textWrappingMode = TextWrappingModes.Normal;
            _titleText.overflowMode = TextOverflowModes.Truncate;
            _titleText.enableAutoSizing = true;
            _titleText.fontSizeMin = 12f;
            _titleText.fontSizeMax = 16.5f;
            _titleText.lineSpacing = -12f;

            // 6. Nhãn Loại / Cơ chế (134x20) ngay dưới tiêu đề, luôn hiển thị cho mọi lá bài
            _categoryPillBorder = GetOrCreateImage("CategoryPillBorder", rt, new Vector2(-12f, 66f), new Vector2(134f, 20f), raycastTarget: false);
            _categoryPillBorder.color = CuuChauPalette.CategoryBasic.PillBorderColor;

            _categoryPillBg = GetOrCreateImage("CategoryPillBg", _categoryPillBorder.rectTransform, Vector2.zero, new Vector2(132f, 18f), raycastTarget: false);
            _categoryPillBg.color = CuuChauPalette.CategoryBasic.PillBgColor;

            _categoryPillText = GetOrCreateTmp("CategoryPillText", _categoryPillBg.rectTransform, Vector2.zero, new Vector2(122f, 18f), 13f, TextAlignmentOptions.MidlineLeft);
            _categoryPillText.fontStyle = FontStyles.Bold;
            _categoryPillText.color = CuuChauPalette.CategoryBasic.PillTextColor;
            _categoryPillText.textWrappingMode = TextWrappingModes.NoWrap;
            _categoryPillText.overflowMode = TextOverflowModes.Truncate;
            _categoryPillText.enableAutoSizing = true;
            _categoryPillText.fontSizeMin = 11f;
            _categoryPillText.fontSizeMax = 13f;

            // 7. Mặt lưng bài úp
            _cardBackImage = GetOrCreateImage("CardBackOverlay", rt, Vector2.zero, DefaultCardSize, raycastTarget: false);
            _cardBackImage.preserveAspect = false;
            _cardBackImage.gameObject.SetActive(false);

            ApplyFontAndCatalogRefs();
            _hierarchyBuilt = true;
        }

        public void BindCard(
            string instanceId,
            string cardKey,
            string titleVi,
            string rank,
            string suit,
            Sprite artSprite,
            Sprite suitSprite,
            bool isPlayable,
            bool faceUp = true)
        {
            BuildHierarchyIfNeeded(_catalog, _serifFont, _sansFont, _monoFont);

            InstanceId = instanceId;
            CardKey = cardKey;
            TitleVi = titleVi;
            Rank = rank;
            Suit = suit;
            IsPlayable = isPlayable;
            IsFaceUp = faceUp;

            if (_artImage != null)
            {
                Sprite resolvedArt = artSprite != null ? artSprite : (_catalog != null ? _catalog.FindCardArt(cardKey) : null);
                _artImage.sprite = resolvedArt;
                _artImage.enabled = faceUp && resolvedArt != null;
            }

            Color suitAndRankColor = CuuChauPalette.GetSuitOnDarkColor(suit);

            if (_suitImage != null)
            {
                Sprite resolvedSuit = suitSprite != null ? suitSprite : (_catalog != null ? _catalog.GetSuitSprite(suit) : null);
                _suitImage.sprite = resolvedSuit;
                _suitImage.color = suitAndRankColor;
                _suitImage.enabled = faceUp && resolvedSuit != null;
            }

            if (_rankText != null)
            {
                _rankText.text = FormatCardRank(rank);
                _rankText.color = suitAndRankColor;
            }

            if (_titleText != null)
            {
                _titleText.text = string.IsNullOrWhiteSpace(titleVi) ? (cardKey ?? string.Empty) : titleVi.Trim();
                _titleText.color = CuuChauPalette.ObsidianInk;
            }

            (CardCategoryTone tone, string pillLabel) = CuuChauPalette.ResolveCardHeaderTag(cardKey);
            CardCategoryVisualTheme catTheme = CuuChauPalette.GetCardCategoryTheme(tone);
            if (_categoryPillBorder != null)
            {
                _categoryPillBorder.color = catTheme.PillBorderColor;
            }
            if (_categoryPillBg != null)
            {
                _categoryPillBg.color = catTheme.PillBgColor;
            }
            if (_categoryPillText != null)
            {
                _categoryPillText.text = pillLabel;
                _categoryPillText.color = catTheme.PillTextColor;
            }

            ApplyFaceUpState(faceUp);
            ApplyPlayabilityTint();
            RefreshGlowVisual();
        }

        public static string FormatCardRank(string rank)
        {
            if (string.IsNullOrWhiteSpace(rank))
            {
                return "?";
            }

            return rank.Trim().ToUpperInvariant() switch
            {
                "1" => "A",
                "11" => "J",
                "12" => "Q",
                "13" => "K",
                var r => r,
            };
        }

        public void SetBurnMaterial(Material mat)
        {
            if (_burnMaterialTemplate != mat)
            {
                ReleaseBurnMaterialInstance();
                _burnMaterialTemplate = mat;
            }

            if (_dissolveAmount > 0.001f)
            {
                SetDissolveAmount(_dissolveAmount);
            }
            else if (_burnMaterialApplied)
            {
                ApplyMaterialToImages(null);
            }
        }

        public void SetDissolveAmount(float t01)
        {
            _dissolveAmount = Mathf.Clamp01(t01);
            if (_dissolveAmount <= 0.001f || _burnMaterialTemplate == null)
            {
                if (_burnMaterialApplied)
                {
                    ApplyMaterialToImages(null);
                }
                return;
            }

            if (_burnMaterialInstance == null)
            {
                _burnMaterialInstance = new Material(_burnMaterialTemplate)
                {
                    hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
                };
            }

            if (_burnMaterialInstance.HasProperty(DissolveAmountId))
            {
                _burnMaterialInstance.SetFloat(DissolveAmountId, _dissolveAmount);
            }

            if (!_burnMaterialApplied)
            {
                ApplyMaterialToImages(_burnMaterialInstance);
            }
        }

        public void ResetDissolve()
        {
            SetDissolveAmount(0f);
        }

        public void SetPlayable(bool playable)
        {
            if (IsPlayable == playable)
            {
                return;
            }
            IsPlayable = playable;
            ApplyPlayabilityTint();
            RefreshGlowVisual();
        }

        public void SetReducedMotion(bool reduced)
        {
            _reducedMotion = reduced;
            if (_reducedMotion)
            {
                _isPressed = false;
                _pressElapsed = 0f;
                _rejectShakeActive = false;
                _rejectShakeElapsed = 0f;
                _lastShakeOffsetX = 0f;
                _lastShakeRotDeg = 0f;
                if (_dealActive)
                {
                    SnapToRestImmediate();
                }
            }
        }

        public void PlayRejectShake()
        {
            if (_reducedMotion)
            {
                return;
            }

            InterruptDealEntranceIfNeeded();
            _rejectShakeActive = true;
            _rejectShakeElapsed = 0f;
        }

        public void PlayDealEntrance(Vector2 startLocalOffset, float startRotDeg, float delaySec)
        {
            if (_reducedMotion || !Application.isPlaying)
            {
                SnapToRestImmediate();
                return;
            }

            EnsureDealCanvasGroup();
            _dealActive = true;
            _dealDelayRemaining = Mathf.Max(0f, delaySec);
            _dealElapsed = 0f;
            _dealDuration = DefaultDealDurationSec;
            _dealStartOffset = startLocalOffset;
            _dealStartRotDeg = startRotDeg;

            _isPressed = false;
            _pressElapsed = 0f;
            _rejectShakeActive = false;
            _rejectShakeElapsed = 0f;
            _lastShakeOffsetX = 0f;
            _lastShakeRotDeg = 0f;
            _posVelocity = Vector2.zero;
            _rotVelocity = 0f;
            _scaleVelocity = 0f;

            Vector2 startPos = _restAnchoredPos + _dealStartOffset;
            float startScale = _restScale * CuuChauMotionTokens.EntryMinScale;

            RectTransform rt = RectTransform;
            rt.anchoredPosition = startPos;
            rt.localRotation = Quaternion.Euler(0f, 0f, _dealStartRotDeg);
            rt.localScale = new Vector3(startScale, startScale, 1f);

            _currentBaseRotZ = _dealStartRotDeg;
            _currentUniformScale = startScale;

            if (_dealCanvasGroup != null)
            {
                _dealCanvasGroup.blocksRaycasts = true;
                _dealCanvasGroup.interactable = true;
                _dealCanvasGroup.alpha = _dealDelayRemaining > 0f ? 0f : 0.001f;
            }
        }

        public void SnapToRestImmediate()
        {
            _dealActive = false;
            _dealDelayRemaining = 0f;
            _dealElapsed = 0f;
            if (_dealCanvasGroup != null)
            {
                _dealCanvasGroup.alpha = 1f;
                _dealCanvasGroup.blocksRaycasts = true;
                _dealCanvasGroup.interactable = true;
            }

            _isPressed = false;
            _pressElapsed = 0f;
            _rejectShakeActive = false;
            _rejectShakeElapsed = 0f;
            _lastShakeOffsetX = 0f;
            _lastShakeRotDeg = 0f;
            _posVelocity = Vector2.zero;
            _rotVelocity = 0f;
            _scaleVelocity = 0f;

            ApplyTargetPoseFromState();

            _currentBaseRotZ = _targetRotationZ;
            _currentUniformScale = _targetScale;

            RectTransform rt = RectTransform;
            rt.anchoredPosition = _targetAnchoredPos;
            rt.localRotation = Quaternion.Euler(0f, 0f, _targetRotationZ);
            rt.localScale = new Vector3(_targetScale, _targetScale, 1f);

            if (!IsHovered && !IsDragging)
            {
                RestoreBaseSiblingIndex();
            }
        }

        internal void ApplyVisualPoseForSlotShift(Vector2 visualPos, float visualRotDeg, float visualUniformScale)
        {
            _dealActive = false;
            _dealDelayRemaining = 0f;
            _dealElapsed = 0f;
            if (_dealCanvasGroup != null)
            {
                _dealCanvasGroup.alpha = 1f;
            }

            _rejectShakeActive = false;
            _rejectShakeElapsed = 0f;
            _lastShakeOffsetX = 0f;
            _lastShakeRotDeg = 0f;
            _posVelocity = Vector2.zero;
            _rotVelocity = 0f;
            _scaleVelocity = 0f;

            _currentBaseRotZ = visualRotDeg;
            _currentUniformScale = visualUniformScale;

            RectTransform rt = RectTransform;
            rt.anchoredPosition = visualPos;
            rt.localRotation = Quaternion.Euler(0f, 0f, visualRotDeg);
            rt.localScale = new Vector3(visualUniformScale, visualUniformScale, 1f);
        }

        public void SetSelected(bool selected)
        {
            if (IsSelected == selected)
            {
                RefreshGlowVisual();
                return;
            }

            IsSelected = selected;
            if (!IsDragging)
            {
                ApplyTargetPoseFromState();
            }
            RefreshGlowVisual();
        }

        public void SetRestPose(Vector2 anchoredPos, float zAngleDeg, float baseScale, int baseSiblingIndex)
        {
            _restAnchoredPos = anchoredPos;
            _restRotationZ = zAngleDeg;
            _restScale = baseScale;
            _baseSiblingIndex = baseSiblingIndex;

            if (!IsDragging)
            {
                ApplyTargetPoseFromState();
            }
        }

        public void SetHoverStateImmediate(bool hovered)
        {
            IsHovered = hovered;
            ApplyTargetPoseFromState();
            RefreshGlowVisual();
        }

        public void ForceTransformImmediate(Vector2 anchoredPos, float zAngleDeg, float scale, int siblingIndex = -1)
        {
            _dealActive = false;
            _dealDelayRemaining = 0f;
            _dealElapsed = 0f;
            if (_dealCanvasGroup != null)
            {
                _dealCanvasGroup.alpha = 1f;
            }

            _isPressed = false;
            _pressElapsed = 0f;

            _restAnchoredPos = anchoredPos;
            _restRotationZ = zAngleDeg;
            _restScale = scale;
            if (siblingIndex >= 0)
            {
                _baseSiblingIndex = siblingIndex;
            }

            _targetAnchoredPos = anchoredPos;
            _targetRotationZ = zAngleDeg;
            _targetScale = scale;
            _currentBaseRotZ = zAngleDeg;
            _currentUniformScale = scale;
            _posVelocity = Vector2.zero;
            _rotVelocity = 0f;
            _scaleVelocity = 0f;
            _rejectShakeActive = false;
            _rejectShakeElapsed = 0f;
            _lastShakeOffsetX = 0f;
            _lastShakeRotDeg = 0f;

            RectTransform rt = RectTransform;
            rt.anchoredPosition = anchoredPos;
            rt.localRotation = Quaternion.Euler(0f, 0f, zAngleDeg);
            rt.localScale = new Vector3(scale, scale, 1f);

            if (siblingIndex >= 0 && transform.parent != null)
            {
                int maxIdx = transform.parent.childCount - 1;
                transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, Mathf.Max(0, maxIdx)));
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            InterruptDealEntranceIfNeeded();
            if (IsDragging || IsHovered)
            {
                return;
            }

            IsHovered = true;
            ApplyTargetPoseFromState();
            RefreshGlowVisual();
            transform.SetAsLastSibling();
            OnHoverChanged?.Invoke(this, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_isPressed)
            {
                _isPressed = false;
                _pressElapsed = 0f;
            }

            if (IsDragging || !IsHovered)
            {
                if (!IsDragging)
                {
                    ApplyTargetPoseFromState();
                }
                return;
            }

            IsHovered = false;
            ApplyTargetPoseFromState();
            RefreshGlowVisual();
            RestoreBaseSiblingIndex();
            OnHoverChanged?.Invoke(this, false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _draggedThisPress = false;
            InterruptDealEntranceIfNeeded();

            if (IsFaceUp && (eventData == null || eventData.button == PointerEventData.InputButton.Left))
            {
                _isPressed = true;
                _pressElapsed = 0f;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_isPressed)
            {
                _isPressed = false;
                _pressElapsed = 0f;
                if (!IsDragging)
                {
                    ApplyTargetPoseFromState();
                }
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!IsFaceUp)
            {
                return;
            }

            InterruptDealEntranceIfNeeded();
            _isPressed = false;
            _pressElapsed = 0f;
            IsDragging = true;
            _draggedThisPress = true;
            _abovePlayThreshold = false;
            _dragVelocityPxPerSec = Vector2.zero;

            if (TryGetLocalPointInParent(eventData, out Vector2 localPoint))
            {
                _dragOffsetLocal = (RectTransform.anchoredPosition - new Vector2(_lastShakeOffsetX, 0f)) - localPoint;
                _dragStartLocalPoint = localPoint;
                _lastDragLocalPoint = localPoint;
                _hasLastDragPoint = true;
                _lastDragSampleUnscaledTime = Time.unscaledTime;
            }
            else
            {
                _dragOffsetLocal = Vector2.zero;
                _dragStartLocalPoint = Vector2.zero;
                _lastDragLocalPoint = Vector2.zero;
                _hasLastDragPoint = false;
                _lastDragSampleUnscaledTime = Time.unscaledTime;
            }

            if (!IsPlayable)
            {
                _targetAnchoredPos = _restAnchoredPos;
                _targetRotationZ = _restRotationZ;
                _targetScale = _restScale;
                RefreshGlowVisual();
                return;
            }

            transform.SetAsLastSibling();
            _targetScale = dragScale;
            RefreshGlowVisual();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!IsDragging)
            {
                return;
            }

            bool hasLocal = TryGetLocalPointInParent(eventData, out Vector2 localPoint);
            if (hasLocal)
            {
                float now = Time.unscaledTime;
                float sampleDt = now - _lastDragSampleUnscaledTime;
                if (sampleDt < 0.0005f)
                {
                    sampleDt = Mathf.Max(0.001f, Time.unscaledDeltaTime);
                }

                if (_hasLastDragPoint)
                {
                    Vector2 instantVel = (localPoint - _lastDragLocalPoint) / sampleDt;
                    float blend = Mathf.Clamp(1f - Mathf.Exp(-sampleDt / 0.032f), 0.35f, 1f);
                    _dragVelocityPxPerSec = Vector2.Lerp(_dragVelocityPxPerSec, instantVel, blend);
                }

                _lastDragLocalPoint = localPoint;
                _hasLastDragPoint = true;
                _lastDragSampleUnscaledTime = now;
            }
            else if (eventData != null)
            {
                float fallbackDt = Mathf.Max(0.001f, Time.unscaledDeltaTime);
                Vector2 instantVel = eventData.delta / fallbackDt;
                _dragVelocityPxPerSec = Vector2.Lerp(_dragVelocityPxPerSec, instantVel, 0.5f);
                _lastDragSampleUnscaledTime = Time.unscaledTime;
            }

            if (!IsPlayable)
            {
                if (hasLocal)
                {
                    Vector2 rawDelta = localPoint - _dragStartLocalPoint;
                    float resistX = CuuChauMotionTokens.SoftResistanceOffset(rawDelta.x, UnplayableTetherMaxX, UnplayableTetherSoftnessPx);
                    float resistY = CuuChauMotionTokens.SoftResistanceOffset(rawDelta.y, UnplayableTetherMaxY, UnplayableTetherSoftnessPx);
                    _targetAnchoredPos = _restAnchoredPos + new Vector2(resistX, resistY);
                }
                else
                {
                    _targetAnchoredPos = _restAnchoredPos;
                }

                _abovePlayThreshold = false;
                RefreshGlowVisual();
                OnDragMoved?.Invoke(this, eventData != null ? eventData.position : Vector2.zero);
                return;
            }

            if (hasLocal)
            {
                _targetAnchoredPos = localPoint + _dragOffsetLocal;
            }

            float liftDelta = _targetAnchoredPos.y - _restAnchoredPos.y;
            _abovePlayThreshold = liftDelta >= playThresholdY;
            _targetScale = _abovePlayThreshold ? dragCommitScale : dragScale;
            RefreshGlowVisual();

            OnDragMoved?.Invoke(this, eventData != null ? eventData.position : Vector2.zero);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!IsDragging)
            {
                return;
            }

            float idleSinceLastSample = Time.unscaledTime - _lastDragSampleUnscaledTime;
            if (idleSinceLastSample > 0.085f)
            {
                _dragVelocityPxPerSec *= Mathf.Exp(-idleSinceLastSample / 0.035f);
            }

            float dragDeltaY = _targetAnchoredPos.y - _restAnchoredPos.y;
            bool committedToPlay = IsPlayable && (
                dragDeltaY >= playThresholdY ||
                (_dragVelocityPxPerSec.y >= FlickCommitVelocityY && dragDeltaY >= playThresholdY * FlickCommitMinThresholdRatio));

            if (!IsPlayable)
            {
                PlayRejectShake();
            }

            IsDragging = false;
            _abovePlayThreshold = false;
            _dragVelocityPxPerSec = Vector2.zero;
            _hasLastDragPoint = false;

            ApplyTargetPoseFromState();
            if (!IsHovered)
            {
                RestoreBaseSiblingIndex();
            }
            RefreshGlowVisual();

            OnReleased?.Invoke(this, eventData != null ? eventData.position : Vector2.zero, committedToPlay);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            InterruptDealEntranceIfNeeded();
            _isPressed = false;
            _pressElapsed = 0f;

            if (_draggedThisPress || (eventData != null && eventData.dragging))
            {
                _draggedThisPress = false;
                return;
            }

            if (!IsPlayable)
            {
                PlayRejectShake();
            }

            OnClicked?.Invoke(this);
        }

        private void UpdateDealEntrance(RectTransform rt, float rawDt)
        {
            if (_dealDelayRemaining > 0f)
            {
                _dealDelayRemaining -= rawDt;
                if (_dealDelayRemaining > 0f)
                {
                    Vector2 waitPos = _restAnchoredPos + _dealStartOffset;
                    float waitScale = _restScale * CuuChauMotionTokens.EntryMinScale;
                    rt.anchoredPosition = waitPos;
                    rt.localRotation = Quaternion.Euler(0f, 0f, _dealStartRotDeg);
                    rt.localScale = new Vector3(waitScale, waitScale, 1f);
                    _currentBaseRotZ = _dealStartRotDeg;
                    _currentUniformScale = waitScale;
                    if (_dealCanvasGroup != null)
                    {
                        _dealCanvasGroup.alpha = 0f;
                    }
                    return;
                }

                _dealElapsed = -_dealDelayRemaining;
                _dealDelayRemaining = 0f;
            }
            else
            {
                _dealElapsed += rawDt;
            }

            float normT = _dealDuration > 0.0001f ? Mathf.Clamp01(_dealElapsed / _dealDuration) : 1f;
            float p = CuuChauMotionTokens.EaseDrawer(normT);
            float fade = CuuChauMotionTokens.EaseOutStrong(Mathf.Clamp01(_dealElapsed / 0.025f));

            Vector2 dealPos = _restAnchoredPos + Vector2.LerpUnclamped(_dealStartOffset, Vector2.zero, p);
            float dealRot = Mathf.LerpUnclamped(_dealStartRotDeg, _restRotationZ, p);
            float dealScale = _restScale * Mathf.LerpUnclamped(CuuChauMotionTokens.EntryMinScale, 1f, p);

            rt.anchoredPosition = dealPos;
            rt.localRotation = Quaternion.Euler(0f, 0f, dealRot);
            rt.localScale = new Vector3(dealScale, dealScale, 1f);

            _currentBaseRotZ = dealRot;
            _currentUniformScale = dealScale;

            if (_dealCanvasGroup != null)
            {
                _dealCanvasGroup.alpha = fade;
            }

            if (normT >= 1f)
            {
                _dealActive = false;
                if (_dealCanvasGroup != null)
                {
                    _dealCanvasGroup.alpha = 1f;
                }
                _posVelocity = Vector2.zero;
                _rotVelocity = 0f;
                _scaleVelocity = 0f;
            }
        }

        private void EnsureDealCanvasGroup()
        {
            if (_dealCanvasGroup == null)
            {
                _dealCanvasGroup = GetComponent<CanvasGroup>();
                if (_dealCanvasGroup == null)
                {
                    _dealCanvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }
            _dealCanvasGroup.blocksRaycasts = true;
            _dealCanvasGroup.interactable = true;
        }

        private void InterruptDealEntranceIfNeeded()
        {
            if (!_dealActive)
            {
                return;
            }

            _dealActive = false;
            _dealDelayRemaining = 0f;
            _dealElapsed = 0f;
            if (_dealCanvasGroup != null)
            {
                _dealCanvasGroup.alpha = 1f;
            }
        }

        private void ApplyTargetPoseFromState()
        {
            if (IsHovered)
            {
                _targetAnchoredPos = _restAnchoredPos + new Vector2(0f, hoverLiftY);
                _targetRotationZ = 0f;
                _targetScale = hoverScale;
            }
            else if (IsSelected)
            {
                _targetAnchoredPos = _restAnchoredPos + new Vector2(0f, SelectedLiftY);
                _targetRotationZ = _restRotationZ * 0.5f;
                _targetScale = _restScale * SelectedScaleBoost;
            }
            else
            {
                _targetAnchoredPos = _restAnchoredPos;
                _targetRotationZ = _restRotationZ;
                _targetScale = _restScale;
            }
        }

        private void RestoreBaseSiblingIndex()
        {
            if (_baseSiblingIndex >= 0 && transform.parent != null)
            {
                int maxIdx = transform.parent.childCount - 1;
                transform.SetSiblingIndex(Mathf.Clamp(_baseSiblingIndex, 0, Mathf.Max(0, maxIdx)));
            }
        }

        private void ApplyFontAndCatalogRefs()
        {
            Sprite glowSprite = _catalog != null
                ? (_catalog.seatHighlightHollow9Slice != null ? _catalog.seatHighlightHollow9Slice : _catalog.cardFrame9Slice)
                : null;
            if (_selectionGlowImage != null && glowSprite != null)
            {
                _selectionGlowImage.sprite = glowSprite;
                _selectionGlowImage.type = Image.Type.Sliced;
                _selectionGlowImage.fillCenter = false;
            }

            if (_frameImage != null && _catalog != null && _catalog.cardFrame9Slice != null)
            {
                _frameImage.sprite = _catalog.cardFrame9Slice;
                _frameImage.type = Image.Type.Sliced;
            }

            if (_cardBackImage != null && _catalog != null && _catalog.cardBackCuuChau != null)
            {
                _cardBackImage.sprite = _catalog.cardBackCuuChau;
            }

            if (_rankText != null)
            {
                TMP_FontAsset resolvedMono = _monoFont != null ? _monoFont : (_sansFont != null ? _sansFont : _serifFont);
                if (resolvedMono != null) _rankText.font = resolvedMono;
                _rankText.fontSizeMax = 24f;
                _rankText.fontSizeMin = 18f;
            }

            if (_titleText != null)
            {
                TMP_FontAsset resolvedSerif = _serifFont != null ? _serifFont : _sansFont;
                if (resolvedSerif != null) _titleText.font = resolvedSerif;
                _titleText.rectTransform.anchoredPosition = new Vector2(17f, 103.5f);
                _titleText.rectTransform.sizeDelta = new Vector2(134f, 39f);
                _titleText.alignment = TextAlignmentOptions.MidlineLeft;
                _titleText.fontSizeMax = 18.5f;
                _titleText.fontSizeMin = 14f;
            }

            if (_categoryPillText != null)
            {
                TMP_FontAsset resolvedSans = _sansFont != null ? _sansFont : _serifFont;
                if (resolvedSans != null) _categoryPillText.font = resolvedSans;
            }
        }

        private void ApplyFaceUpState(bool faceUp)
        {
            if (_artBorderImage != null) _artBorderImage.gameObject.SetActive(faceUp);
            if (_artBackdropImage != null) _artBackdropImage.gameObject.SetActive(faceUp);
            if (_artImage != null) _artImage.gameObject.SetActive(faceUp);
            if (_badgeImage != null) _badgeImage.gameObject.SetActive(faceUp);
            if (_titleText != null) _titleText.gameObject.SetActive(faceUp);
            if (_categoryPillBorder != null) _categoryPillBorder.gameObject.SetActive(faceUp);
            if (_cardBackImage != null) _cardBackImage.gameObject.SetActive(!faceUp);
        }

        private void ApplyPlayabilityTint()
        {
            Color tint = IsPlayable ? Color.white : UnplayableTint;
            if (_frameImage != null) _frameImage.color = tint;
            if (_artImage != null) _artImage.color = tint;
        }

        private void RefreshGlowVisual()
        {
            if (_selectionGlowImage == null)
            {
                return;
            }

            if (IsDragging && IsPlayable && _abovePlayThreshold)
            {
                _selectionGlowImage.color = GlowCommitColor;
            }
            else if (IsSelected || (IsHovered && IsPlayable))
            {
                _selectionGlowImage.color = GlowActiveColor;
            }
            else if (IsPlayable && IsFaceUp)
            {
                _selectionGlowImage.color = GlowIdlePlayableColor;
            }
            else
            {
                _selectionGlowImage.color = Color.clear;
            }
        }

        private void ApplyMaterialToImages(Material mat)
        {
            _burnMaterialApplied = mat != null;
            if (_frameImage != null) _frameImage.material = mat;
            if (_artBorderImage != null) _artBorderImage.material = mat;
            if (_artBackdropImage != null) _artBackdropImage.material = mat;
            if (_artImage != null) _artImage.material = mat;
            if (_badgeImage != null) _badgeImage.material = mat;
            if (_suitImage != null) _suitImage.material = mat;
            if (_categoryPillBorder != null) _categoryPillBorder.material = mat;
            if (_categoryPillBg != null) _categoryPillBg.material = mat;
            if (_cardBackImage != null) _cardBackImage.material = mat;
        }

        private void ReleaseBurnMaterialInstance()
        {
            if (_burnMaterialInstance == null)
            {
                return;
            }

            ApplyMaterialToImages(null);
            if (Application.isPlaying)
            {
                Destroy(_burnMaterialInstance);
            }
            else
            {
                DestroyImmediate(_burnMaterialInstance);
            }
            _burnMaterialInstance = null;
        }

        private bool TryGetLocalPointInParent(PointerEventData eventData, out Vector2 localPoint)
        {
            if (eventData == null)
            {
                localPoint = Vector2.zero;
                return false;
            }

            RectTransform parentRect = transform.parent as RectTransform;
            if (parentRect == null)
            {
                localPoint = Vector2.zero;
                return false;
            }

            Canvas rootCanvas = GetComponentInParent<Canvas>();
            Camera eventCam = null;
            if (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                eventCam = eventData.pressEventCamera != null
                    ? eventData.pressEventCamera
                    : (rootCanvas.worldCamera != null ? rootCanvas.worldCamera : Camera.main);
            }

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, eventCam, out localPoint);
        }

        private static float NormalizeSignedAngle(float deg)
        {
            return Mathf.Repeat(deg + 180f, 360f) - 180f;
        }

        private static Image GetOrCreateImage(string childName, Transform parent, Vector2 anchoredPos, Vector2 size, bool raycastTarget)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName, typeof(RectTransform), typeof(Image));
            if (existing == null)
            {
                go.transform.SetParent(parent, false);
            }

            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            if (img == null) img = go.AddComponent<Image>();
            img.raycastTarget = raycastTarget;
            return img;
        }

        private static TextMeshProUGUI GetOrCreateTmp(
            string childName,
            Transform parent,
            Vector2 anchoredPos,
            Vector2 size,
            float fontSize,
            TextAlignmentOptions alignment)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName, typeof(RectTransform), typeof(TextMeshProUGUI));
            if (existing == null)
            {
                go.transform.SetParent(parent, false);
            }

            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
