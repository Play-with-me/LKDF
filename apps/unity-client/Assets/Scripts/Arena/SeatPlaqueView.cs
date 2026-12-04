using System;
using System.Collections.Generic;
using System.Text;
using CuuChau.Cards;
using CuuChau.Data;
using CuuChau.Modals;
using CuuChau.Net;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CuuChau.Arena
{
    /// <summary>
    /// Thẻ chỗ ngồi 2.5D cho mỗi hiệp khách trên bàn đấu Cửu Châu Ẩn Kiếm (K1-02, K1-03):
    /// - Viền sáng lượt đánh &amp; mục tiêu hợp lệ RỖNG TÂM 100% (seatHighlightHollow9Slice / fillCenter=false),
    ///   tuyệt đối không bao giờ phủ tối lên gương mặt hiệp khách.
    /// - Cửa sổ chân dung bán thân phóng lớn 2.5x (anchorMin.y=0.08..0.92, scale 1.58x) lộ rõ thần thái đầu &amp; vai.
    /// - Tách hẳn huy hiệu Kc: X lên thanh tiêu đề trái và dải Máy Đánh Hộ xuống dưới thanh Máu (0% che mặt).
    /// - Tích hợp Tooltip mục tiêu Thân Phận (Nghĩa Quân [?] / Ẩn ?) + Tooltip Tuyệt Kỹ Hiệp Khách (Tên [?]) ngay trên bàn.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SeatPlaqueView : MonoBehaviour,
        IPointerClickHandler,
        IPointerEnterHandler,
        IPointerExitHandler
    {
        private sealed class ChildHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public Action OnEntered;
            public Action OnExited;

            public void OnPointerEnter(PointerEventData eventData) => OnEntered?.Invoke();
            public void OnPointerExit(PointerEventData eventData) => OnExited?.Invoke();
        }

        private const float PortraitFocusScale = 1.58f;
        private const float PortraitFgHeight = 170f;

        private static readonly Color ObsidianNameplateColor = new(0.06f, 0.048f, 0.040f, 0.90f);
        private static readonly Color ObsidianSubBadgeColor = new(0.085f, 0.068f, 0.056f, 0.92f);
        private static readonly Color SuspectTagTextColor = new(0.98f, 0.85f, 0.50f, 1f);
        private static readonly Color SuspectTagBgColor = new(0.19f, 0.13f, 0.07f, 0.94f);
        private static readonly Color TurnActiveBorderColor = new(0.96f, 0.80f, 0.36f, 0.95f);
        private static readonly Color ValidTargetBorderColor = new(0.90f, 0.34f, 0.24f, 0.95f);
        private static readonly Color HitFlashIvoryColor = new(1f, 0.95f, 0.84f, 1f);
        private static readonly Color HealFlashJadeColor = new(0.32f, 0.85f, 0.66f, 1f);
        private static readonly Color DodgeRimJadeColor = new(0.37f, 0.92f, 0.83f, 0.95f);

        private static readonly string[] SuspectCycleLabels =
        {
            "Ẩn",
            "? Hộ Pháp",
            "? Nghĩa Quân",
            "? Ám Ảnh",
        };

        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private bool _built;

        private RectTransform _rootRect;
        private CanvasGroup _rootCanvasGroup;
        private Image _frameImage;
        private GameObject _turnActiveBorderRoot;
        private Image _turnActiveBorder;
        private readonly List<Image> _turnActiveFallbackEdges = new(4);
        private GameObject _validTargetBorderRoot;
        private Image _validTargetBorder;
        private readonly List<Image> _validTargetFallbackEdges = new(4);

        private RectTransform _portraitWindowRect;
        private Image _portraitBackdrop;
        private RectTransform _heroBgRect;
        private Image _heroBgImage;
        private RectTransform _heroFgRect;
        private Image _heroFgImage;
        private Image _portraitFlashOverlay;
        private TextMeshProUGUI _portraitMonogram;

        private GameObject _skillStampRoot;
        private RectTransform _skillStampRect;
        private CanvasGroup _skillStampCanvasGroup;
        private Image _skillStampBorder;
        private Image _skillStampBg;
        private TextMeshProUGUI _skillStampText;

        private Image _factionSealBg;
        private Image _factionSealImage;
        private TextMeshProUGUI _heroNameText;
        private RectTransform _identityBadgeRect;
        private TextMeshProUGUI _identityBadgeText;
        private Image _identityBadgeBg;
        private RectTransform _handBadgeRect;
        private TextMeshProUGUI _handCountText;
        private GameObject _distanceBadgeObj;
        private RectTransform _distanceBadgeRect;
        private TextMeshProUGUI _distanceBadgeText;
        private TextMeshProUGUI _statusOverlayText;
        private GameObject _statusOverlayObj;
        private RectTransform _statusOverlayRect;

        private RectTransform _hpRowRect;
        private readonly List<Image> _hpBeads = new();
        private RectTransform _hpNumericBadgeRect;
        private LayoutElement _hpNumericLayout;
        private TextMeshProUGUI _hpNumericText;

        private RectTransform _specialTrayRect;
        private EquipmentSlotGrid _equipmentGrid;
        private SpecialCardTrayView _specialTray;
        private RectTransform _reticleRect;
        private Image _reticleImage;

        private Vector2 _heroBgBasePos;
        private Vector2 _heroFgBasePos;
        private Vector2 _targetParallax;
        private Vector2 _currentParallax;

        private bool _isViewerSeat;
        private bool _isSelfBound;
        private bool _isTargeted;
        private bool _isTurnActive;
        private bool _isValidTarget;
        private bool _isAlive = true;
        private bool _reducedMotion;
        private float _animClock;

        private float _flashTimer;
        private float _flashDuration;
        private float _flashPeakAlpha;
        private Color _flashBaseColor = new(1f, 0.95f, 0.84f, 1f);
        private float _jadeGlowTimer;

        private bool _recoilActive;
        private float _recoilElapsed;
        private Vector2 _recoilDir;
        private float _recoilAmp;

        private bool _dodgeActive;
        private float _dodgeElapsed;
        private float _dodgeSign = 1f;

        private bool _healActive;
        private float _healElapsed;

        private bool _skillCastActive;
        private float _skillCastElapsed;
        private bool _skillStampActive;
        private float _skillStampElapsed;

        private bool _turnArrivalActive;
        private float _turnArrivalElapsed;

        private int _lastDisplayedHp = -1;
        private bool _hpPopActive;
        private float _hpPopElapsed;
        private int _hpPopMask;

        private string _boundUserId = string.Empty;
        private string _boundHeroId = string.Empty;
        private string _boundFactionCode = "U_MINH";
        private string _boundIdentityCode = "UNKNOWN";
        private int _boundSeatTrack = -1;
        private int _boundAttackRange = 1;
        private string _rawIdentityLabel = "Ẩn";
        private int _suspectNoteIndex;

        private int _tableTotalSeats = 6;
        private int _tableAliveSeats = 6;
        private int _tableUnrevealedAliveSeats = 5;

        private SilkScrollTooltipView _cachedTooltip;
        private bool _showingPlaqueTooltip;
        private bool _isPlaqueHovered;
        private bool _isIdentityHovered;
        private bool _isEquipmentSlotHovered;
        private bool _isDelayedTrayHovered;

        public int SeatIndex { get; private set; }
        public EquipmentSlotGrid EquipmentGrid => _equipmentGrid;
        public SpecialCardTrayView SpecialTray => _specialTray;
        public string CurrentSuspectNote => SuspectCycleLabels[Mathf.Clamp(_suspectNoteIndex, 0, SuspectCycleLabels.Length - 1)];

        public event Action<int> OnSeatClicked;
        public event Action<string, string> OnHeroInspectHovered;
        public event Action OnHeroInspectHoverExited;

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
            if (_built)
            {
                RefreshCatalogSprites();
                return;
            }

            _rootRect = transform as RectTransform;
            if (_rootRect == null) _rootRect = gameObject.AddComponent<RectTransform>();
            if (_rootRect.sizeDelta == Vector2.zero)
            {
                _rootRect.sizeDelta = new Vector2(368f, 188f);
            }

            _rootCanvasGroup = GetComponent<CanvasGroup>();
            if (_rootCanvasGroup == null) _rootCanvasGroup = gameObject.AddComponent<CanvasGroup>();

            // 1. Base 9-Slice Plaque Frame (drawn on root BEFORE children)
            _frameImage = GetComponent<Image>();
            if (_frameImage == null) _frameImage = gameObject.AddComponent<Image>();
            _frameImage.sprite = _catalog != null ? _catalog.seatFrame9Slice : null;
            _frameImage.type = _frameImage.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            _frameImage.pixelsPerUnitMultiplier = 1.6f;
            _frameImage.color = _frameImage.sprite != null ? Color.white : CuuChauPalette.ObsidianPlate;
            _frameImage.raycastTarget = true;

            // 2. Portrait Viewport (expanded vertically 0.08..0.92, upper-bust 1.58x zoom!)
            var portraitGo = new GameObject("PortraitViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            portraitGo.transform.SetParent(_rootRect, false);
            _portraitWindowRect = portraitGo.GetComponent<RectTransform>();
            _portraitWindowRect.anchorMin = new Vector2(0.585f, 0.08f);
            _portraitWindowRect.anchorMax = new Vector2(0.962f, 0.92f);
            _portraitWindowRect.offsetMin = Vector2.zero;
            _portraitWindowRect.offsetMax = Vector2.zero;
            _portraitBackdrop = portraitGo.GetComponent<Image>();
            _portraitBackdrop.color = CuuChauPalette.FactionUMinh.PortraitBackdropColor;
            _portraitBackdrop.raycastTarget = false;

            var monogramGo = new GameObject("PortraitMonogram", typeof(RectTransform), typeof(TextMeshProUGUI));
            monogramGo.transform.SetParent(_portraitWindowRect, false);
            StretchFull(monogramGo.GetComponent<RectTransform>(), 0f);
            _portraitMonogram = monogramGo.GetComponent<TextMeshProUGUI>();
            if (_serifFont != null) _portraitMonogram.font = _serifFont;
            _portraitMonogram.fontSize = 38f;
            _portraitMonogram.fontStyle = FontStyles.Bold;
            _portraitMonogram.color = new Color(0.84f, 0.72f, 0.46f, 0.34f);
            _portraitMonogram.alignment = TextAlignmentOptions.Center;
            _portraitMonogram.raycastTarget = false;

            var bgLayerGo = new GameObject("Hero_BG_Layer", typeof(RectTransform), typeof(Image));
            bgLayerGo.transform.SetParent(_portraitWindowRect, false);
            _heroBgRect = bgLayerGo.GetComponent<RectTransform>();
            _heroBgRect.anchorMin = new Vector2(0.5f, 0.5f);
            _heroBgRect.anchorMax = new Vector2(0.5f, 0.5f);
            _heroBgRect.sizeDelta = new Vector2(236f, 214f);
            _heroBgBasePos = Vector2.zero;
            _heroBgImage = bgLayerGo.GetComponent<Image>();
            _heroBgImage.preserveAspect = true;
            _heroBgImage.raycastTarget = false;
            _heroBgImage.enabled = false;

            var fgLayerGo = new GameObject("Hero_FG_Layer", typeof(RectTransform), typeof(Image));
            fgLayerGo.transform.SetParent(_portraitWindowRect, false);
            _heroFgRect = fgLayerGo.GetComponent<RectTransform>();
            _heroFgRect.anchorMin = new Vector2(0.5f, 0.5f);
            _heroFgRect.anchorMax = new Vector2(0.5f, 0.5f);
            _heroFgRect.sizeDelta = new Vector2(168f, PortraitFgHeight);
            _heroFgRect.localScale = new Vector3(PortraitFocusScale, PortraitFocusScale, 1f);
            _heroFgBasePos = new Vector2(2f, -44f);
            _heroFgRect.anchoredPosition = _heroFgBasePos;
            _heroFgImage = fgLayerGo.GetComponent<Image>();
            _heroFgImage.preserveAspect = true;
            _heroFgImage.raycastTarget = false;
            _heroFgImage.enabled = false;

            // Warm ivory / jade flash overlay inside PortraitViewport (above _heroFgImage, 100% below ObsidianNameplate!)
            var flashGo = new GameObject("PortraitFlashOverlay", typeof(RectTransform), typeof(Image));
            flashGo.transform.SetParent(_portraitWindowRect, false);
            StretchFull(flashGo.GetComponent<RectTransform>(), 0f);
            _portraitFlashOverlay = flashGo.GetComponent<Image>();
            _portraitFlashOverlay.color = new Color(1f, 0.95f, 0.84f, 0f);
            _portraitFlashOverlay.raycastTarget = false;
            _portraitFlashOverlay.enabled = false;

            // Subtle 1px bronze seam separating left tactical column from portrait window
            var seamGo = new GameObject("PortraitDivider", typeof(RectTransform), typeof(Image));
            seamGo.transform.SetParent(_rootRect, false);
            var seamRt = seamGo.GetComponent<RectTransform>();
            seamRt.anchorMin = new Vector2(0.583f, 0.08f);
            seamRt.anchorMax = new Vector2(0.585f, 0.92f);
            seamRt.offsetMin = Vector2.zero;
            seamRt.offsetMax = Vector2.zero;
            var seamImg = seamGo.GetComponent<Image>();
            seamImg.color = new Color(0.72f, 0.56f, 0.30f, 0.45f);
            seamImg.raycastTarget = false;

            // 3. Obsidian Nameplate (Left/Top — 100% off portrait face)
            var nameplateGo = new GameObject("ObsidianNameplate", typeof(RectTransform), typeof(Image));
            nameplateGo.transform.SetParent(_rootRect, false);
            var nameplateRt = nameplateGo.GetComponent<RectTransform>();
            nameplateRt.anchorMin = new Vector2(0.038f, 0.585f);
            nameplateRt.anchorMax = new Vector2(0.576f, 0.92f);
            nameplateRt.offsetMin = Vector2.zero;
            nameplateRt.offsetMax = Vector2.zero;
            var nameplateImg = nameplateGo.GetComponent<Image>();
            nameplateImg.color = ObsidianNameplateColor;
            nameplateImg.raycastTarget = false;

            // Faction Badge Bg + Seal
            var sealBgGo = new GameObject("FactionSealBg", typeof(RectTransform), typeof(Image));
            sealBgGo.transform.SetParent(nameplateRt, false);
            var sealBgRt = sealBgGo.GetComponent<RectTransform>();
            sealBgRt.anchorMin = new Vector2(0f, 0.48f);
            sealBgRt.anchorMax = new Vector2(0f, 0.98f);
            sealBgRt.pivot = new Vector2(0f, 0.5f);
            sealBgRt.anchoredPosition = new Vector2(4f, 0f);
            sealBgRt.sizeDelta = new Vector2(28f, 0f);
            _factionSealBg = sealBgGo.GetComponent<Image>();
            _factionSealBg.color = CuuChauPalette.FactionUMinh.BadgeBgColor;
            _factionSealBg.raycastTarget = false;

            var sealGo = new GameObject("FactionSeal", typeof(RectTransform), typeof(Image));
            sealGo.transform.SetParent(sealBgRt, false);
            StretchFull(sealGo.GetComponent<RectTransform>(), 2f);
            _factionSealImage = sealGo.GetComponent<Image>();
            _factionSealImage.preserveAspect = true;
            _factionSealImage.raycastTarget = false;

            // Hero Name + " [?]"
            var heroNameGo = new GameObject("HeroName", typeof(RectTransform), typeof(TextMeshProUGUI));
            heroNameGo.transform.SetParent(nameplateRt, false);
            var heroNameRt = heroNameGo.GetComponent<RectTransform>();
            heroNameRt.anchorMin = new Vector2(0f, 0.48f);
            heroNameRt.anchorMax = new Vector2(1f, 0.98f);
            heroNameRt.offsetMin = new Vector2(36f, 0f);
            heroNameRt.offsetMax = new Vector2(-4f, -1f);
            _heroNameText = heroNameGo.GetComponent<TextMeshProUGUI>();
            if (_serifFont != null) _heroNameText.font = _serifFont;
            _heroNameText.fontSize = 16.5f;
            _heroNameText.enableAutoSizing = true;
            _heroNameText.fontSizeMin = 13f;
            _heroNameText.fontSizeMax = 16.5f;
            _heroNameText.fontStyle = FontStyles.Bold;
            _heroNameText.color = CuuChauPalette.GoldIvoryText;
            _heroNameText.richText = true;
            _heroNameText.alignment = TextAlignmentOptions.MidlineLeft;
            _heroNameText.textWrappingMode = TextWrappingModes.NoWrap;
            _heroNameText.overflowMode = TextOverflowModes.Truncate;
            _heroNameText.raycastTarget = false;

            // Identity Badge ("Chủ Công [?]" / "Nghĩa Quân [?]" / "Ẩn ?") - interactive hover tooltip!
            var idBgGo = new GameObject("IdentityBadge", typeof(RectTransform), typeof(Image));
            idBgGo.transform.SetParent(nameplateRt, false);
            _identityBadgeRect = idBgGo.GetComponent<RectTransform>();
            _identityBadgeRect.anchorMin = new Vector2(0.02f, 0.04f);
            _identityBadgeRect.anchorMax = new Vector2(0.60f, 0.45f);
            _identityBadgeRect.offsetMin = Vector2.zero;
            _identityBadgeRect.offsetMax = Vector2.zero;
            _identityBadgeBg = idBgGo.GetComponent<Image>();
            _identityBadgeBg.color = ObsidianSubBadgeColor;
            _identityBadgeBg.raycastTarget = true;

            var idHover = idBgGo.AddComponent<ChildHoverRelay>();
            idHover.OnEntered = HandleIdentityBadgeHoverEnter;
            idHover.OnExited = HandleIdentityBadgeHoverExit;

            var idTextGo = new GameObject("IdentityText", typeof(RectTransform), typeof(TextMeshProUGUI));
            idTextGo.transform.SetParent(_identityBadgeRect, false);
            StretchFull(idTextGo.GetComponent<RectTransform>(), 2f);
            _identityBadgeText = idTextGo.GetComponent<TextMeshProUGUI>();
            if (_sansFont != null) _identityBadgeText.font = _sansFont;
            _identityBadgeText.fontSize = 14.5f;
            _identityBadgeText.enableAutoSizing = true;
            _identityBadgeText.fontSizeMin = 11.5f;
            _identityBadgeText.fontSizeMax = 14.5f;
            _identityBadgeText.fontStyle = FontStyles.Bold;
            _identityBadgeText.color = CuuChauPalette.BronzeGoldText;
            _identityBadgeText.alignment = TextAlignmentOptions.Center;
            _identityBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            _identityBadgeText.overflowMode = TextOverflowModes.Truncate;
            _identityBadgeText.raycastTarget = false;

            // Hand Count Badge ("Bài: X")
            var handBgGo = new GameObject("HandCountBadge", typeof(RectTransform), typeof(Image));
            handBgGo.transform.SetParent(nameplateRt, false);
            _handBadgeRect = handBgGo.GetComponent<RectTransform>();
            _handBadgeRect.anchorMin = new Vector2(0.62f, 0.04f);
            _handBadgeRect.anchorMax = new Vector2(0.99f, 0.45f);
            _handBadgeRect.offsetMin = Vector2.zero;
            _handBadgeRect.offsetMax = Vector2.zero;
            var handBgImg = handBgGo.GetComponent<Image>();
            handBgImg.color = ObsidianSubBadgeColor;
            handBgImg.raycastTarget = false;

            var handTextGo = new GameObject("HandCountText", typeof(RectTransform), typeof(TextMeshProUGUI));
            handTextGo.transform.SetParent(_handBadgeRect, false);
            StretchFull(handTextGo.GetComponent<RectTransform>(), 2f);
            _handCountText = handTextGo.GetComponent<TextMeshProUGUI>();
            if (_monoFont != null) _handCountText.font = _monoFont;
            else if (_sansFont != null) _handCountText.font = _sansFont;
            _handCountText.fontSize = 14.5f;
            _handCountText.enableAutoSizing = true;
            _handCountText.fontSizeMin = 11.5f;
            _handCountText.fontSizeMax = 14.5f;
            _handCountText.fontStyle = FontStyles.Bold;
            _handCountText.color = CuuChauPalette.GoldIvoryText;
            _handCountText.alignment = TextAlignmentOptions.Center;
            _handCountText.textWrappingMode = TextWrappingModes.NoWrap;
            _handCountText.raycastTarget = false;

            // Distance Badge ("Kc: X" neatly docked on the Nameplate header bar — OFF the hero's face!)
            _distanceBadgeObj = new GameObject("DistanceBadge", typeof(RectTransform), typeof(Image));
            _distanceBadgeObj.transform.SetParent(nameplateRt, false);
            _distanceBadgeRect = _distanceBadgeObj.GetComponent<RectTransform>();
            _distanceBadgeRect.anchorMin = new Vector2(0.71f, 0.04f);
            _distanceBadgeRect.anchorMax = new Vector2(0.99f, 0.45f);
            _distanceBadgeRect.offsetMin = Vector2.zero;
            _distanceBadgeRect.offsetMax = Vector2.zero;
            var distBorder = _distanceBadgeObj.GetComponent<Image>();
            distBorder.color = CuuChauPalette.AntiqueBronzeMuted;
            distBorder.raycastTarget = false;

            var distInnerGo = new GameObject("DistanceInner", typeof(RectTransform), typeof(Image));
            distInnerGo.transform.SetParent(_distanceBadgeRect, false);
            StretchFull(distInnerGo.GetComponent<RectTransform>(), 1f);
            var distInnerImg = distInnerGo.GetComponent<Image>();
            distInnerImg.color = CuuChauPalette.EbonySurface;
            distInnerImg.raycastTarget = false;

            var distTextGo = new GameObject("DistanceText", typeof(RectTransform), typeof(TextMeshProUGUI));
            distTextGo.transform.SetParent(distInnerGo.transform, false);
            StretchFull(distTextGo.GetComponent<RectTransform>(), 2f);
            _distanceBadgeText = distTextGo.GetComponent<TextMeshProUGUI>();
            if (_monoFont != null) _distanceBadgeText.font = _monoFont;
            else if (_sansFont != null) _distanceBadgeText.font = _sansFont;
            _distanceBadgeText.fontSize = 14f;
            _distanceBadgeText.enableAutoSizing = true;
            _distanceBadgeText.fontSizeMin = 11.5f;
            _distanceBadgeText.fontSizeMax = 14f;
            _distanceBadgeText.fontStyle = FontStyles.Bold;
            _distanceBadgeText.color = CuuChauPalette.BronzeGoldText;
            _distanceBadgeText.alignment = TextAlignmentOptions.Center;
            _distanceBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            _distanceBadgeText.raycastTarget = false;
            _distanceBadgeObj.SetActive(false);

            // 4. HP Jade Beads Row + Numeric HP Pill (shows "3/3 · Tầm: X" on ViewerSeat!)
            var hpRowGo = new GameObject("HpJadeBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            hpRowGo.transform.SetParent(_rootRect, false);
            _hpRowRect = hpRowGo.GetComponent<RectTransform>();
            _hpRowRect.anchorMin = new Vector2(0.040f, 0.425f);
            _hpRowRect.anchorMax = new Vector2(0.576f, 0.575f);
            _hpRowRect.offsetMin = Vector2.zero;
            _hpRowRect.offsetMax = Vector2.zero;
            var hpLayout = hpRowGo.GetComponent<HorizontalLayoutGroup>();
            hpLayout.spacing = 3f;
            hpLayout.childAlignment = TextAnchor.MiddleLeft;
            hpLayout.childControlWidth = false;
            hpLayout.childControlHeight = false;
            hpLayout.childForceExpandWidth = false;
            hpLayout.childForceExpandHeight = false;

            var hpNumBadgeGo = new GameObject("HpNumericBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            hpNumBadgeGo.transform.SetParent(_hpRowRect, false);
            _hpNumericBadgeRect = hpNumBadgeGo.GetComponent<RectTransform>();
            _hpNumericBadgeRect.sizeDelta = new Vector2(46f, 22f);
            _hpNumericLayout = hpNumBadgeGo.GetComponent<LayoutElement>();
            _hpNumericLayout.preferredWidth = 46f;
            _hpNumericLayout.preferredHeight = 22f;
            var hpNumBg = hpNumBadgeGo.GetComponent<Image>();
            hpNumBg.color = ObsidianSubBadgeColor;
            hpNumBg.raycastTarget = false;

            var hpNumTextGo = new GameObject("HpNumericText", typeof(RectTransform), typeof(TextMeshProUGUI));
            hpNumTextGo.transform.SetParent(_hpNumericBadgeRect, false);
            StretchFull(hpNumTextGo.GetComponent<RectTransform>(), 3f);
            _hpNumericText = hpNumTextGo.GetComponent<TextMeshProUGUI>();
            if (_monoFont != null) _hpNumericText.font = _monoFont;
            else if (_sansFont != null) _hpNumericText.font = _sansFont;
            _hpNumericText.fontSize = 14.5f;
            _hpNumericText.enableAutoSizing = true;
            _hpNumericText.fontSizeMin = 11.5f;
            _hpNumericText.fontSizeMax = 14.5f;
            _hpNumericText.fontStyle = FontStyles.Bold;
            _hpNumericText.color = CuuChauPalette.GoldIvoryText;
            _hpNumericText.alignment = TextAlignmentOptions.Center;
            _hpNumericText.textWrappingMode = TextWrappingModes.NoWrap;
            _hpNumericText.raycastTarget = false;

            // 5. Special Card Tray (Delayed Judgment Scrolls — under HP)
            var trayGo = new GameObject("SpecialCardTray", typeof(RectTransform), typeof(SpecialCardTrayView));
            trayGo.transform.SetParent(_rootRect, false);
            _specialTrayRect = trayGo.GetComponent<RectTransform>();
            _specialTrayRect.anchorMin = new Vector2(0.040f, 0.305f);
            _specialTrayRect.anchorMax = new Vector2(0.576f, 0.418f);
            _specialTrayRect.offsetMin = Vector2.zero;
            _specialTrayRect.offsetMax = Vector2.zero;
            _specialTray = trayGo.GetComponent<SpecialCardTrayView>();
            _specialTray.BuildHierarchyIfNeeded(_catalog, _sansFont, _monoFont);
            _specialTray.OnTrayHoverChanged += hovered =>
            {
                _isDelayedTrayHovered = hovered;
                if (hovered) HidePlaqueTooltipIfShown();
            };

            // 6. StatusRibbon (direct child of _rootRect, slim pill under HP — NEVER over hero's face!)
            _statusOverlayObj = new GameObject("StatusRibbon", typeof(RectTransform), typeof(Image));
            _statusOverlayObj.transform.SetParent(_rootRect, false);
            _statusOverlayRect = _statusOverlayObj.GetComponent<RectTransform>();
            _statusOverlayRect.anchorMin = new Vector2(0.040f, 0.305f);
            _statusOverlayRect.anchorMax = new Vector2(0.520f, 0.418f);
            _statusOverlayRect.offsetMin = Vector2.zero;
            _statusOverlayRect.offsetMax = Vector2.zero;
            var statusBg = _statusOverlayObj.GetComponent<Image>();
            statusBg.color = new Color(0.14f, 0.06f, 0.05f, 0.92f);
            statusBg.raycastTarget = false;

            var statusTextGo = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusTextGo.transform.SetParent(_statusOverlayRect, false);
            StretchFull(statusTextGo.GetComponent<RectTransform>(), 3f);
            _statusOverlayText = statusTextGo.GetComponent<TextMeshProUGUI>();
            if (_sansFont != null) _statusOverlayText.font = _sansFont;
            _statusOverlayText.fontSize = 14f;
            _statusOverlayText.enableAutoSizing = true;
            _statusOverlayText.fontSizeMin = 11.5f;
            _statusOverlayText.fontSizeMax = 14f;
            _statusOverlayText.fontStyle = FontStyles.Bold;
            _statusOverlayText.color = new Color(0.98f, 0.78f, 0.62f, 1f);
            _statusOverlayText.alignment = TextAlignmentOptions.Center;
            _statusOverlayText.textWrappingMode = TextWrappingModes.NoWrap;
            _statusOverlayText.overflowMode = TextOverflowModes.Truncate;
            _statusOverlayText.raycastTarget = false;
            _statusOverlayObj.SetActive(false);

            // 7. Equipment Slot Grid (bottom 2x2 unified bronze-ebony chips, hidden when empty)
            var equipGo = new GameObject("EquipmentSlotGrid", typeof(RectTransform), typeof(EquipmentSlotGrid));
            equipGo.transform.SetParent(_rootRect, false);
            var equipRt = equipGo.GetComponent<RectTransform>();
            equipRt.anchorMin = new Vector2(0.038f, 0.055f);
            equipRt.anchorMax = new Vector2(0.962f, 0.300f);
            equipRt.offsetMin = Vector2.zero;
            equipRt.offsetMax = Vector2.zero;
            _equipmentGrid = equipGo.GetComponent<EquipmentSlotGrid>();
            _equipmentGrid.BuildHierarchyIfNeeded(_catalog, _sansFont, _monoFont);
            _equipmentGrid.OnSlotHovered += (_, _, _) =>
            {
                _isEquipmentSlotHovered = true;
                HidePlaqueTooltipIfShown();
            };
            _equipmentGrid.OnSlotHoverExited += () =>
            {
                _isEquipmentSlotHovered = false;
                if (_isPlaqueHovered && !_isIdentityHovered && !_isDelayedTrayHovered)
                {
                    TryShowHeroTooltip();
                }
            };

            // 8. Hollow Highlight Borders (100% hollow center — NEVER darkens portrait!)
            CreateHollowBorderOverlay(
                "TurnActiveBorder",
                TurnActiveBorderColor,
                -3f,
                out _turnActiveBorderRoot,
                out _turnActiveBorder,
                _turnActiveFallbackEdges);
            _turnActiveBorderRoot.SetActive(false);

            CreateHollowBorderOverlay(
                "ValidTargetBorder",
                ValidTargetBorderColor,
                -2f,
                out _validTargetBorderRoot,
                out _validTargetBorder,
                _validTargetFallbackEdges);
            _validTargetBorderRoot.SetActive(false);

            // 9. Target Reticle Ring (centered over PortraitViewport)
            var reticleGo = new GameObject("TargetReticleRing", typeof(RectTransform), typeof(Image));
            reticleGo.transform.SetParent(_rootRect, false);
            _reticleRect = reticleGo.GetComponent<RectTransform>();
            _reticleRect.anchorMin = new Vector2(0.774f, 0.50f);
            _reticleRect.anchorMax = new Vector2(0.774f, 0.50f);
            _reticleRect.pivot = new Vector2(0.5f, 0.5f);
            _reticleRect.anchoredPosition = Vector2.zero;
            _reticleRect.sizeDelta = new Vector2(116f, 116f);
            _reticleImage = reticleGo.GetComponent<Image>();
            _reticleImage.sprite = _catalog != null ? _catalog.targetReticleRing : null;
            _reticleImage.preserveAspect = true;
            _reticleImage.raycastTarget = false;
            _reticleImage.enabled = false;

            // 10. Non-blocking Calligraphy Skill Stamp Badge (top-right inside portrait area, raycastTarget = false)
            _skillStampRoot = new GameObject("SkillStampBadge", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            _skillStampRoot.transform.SetParent(_rootRect, false);
            _skillStampRect = _skillStampRoot.GetComponent<RectTransform>();
            _skillStampRect.anchorMin = new Vector2(1f, 1f);
            _skillStampRect.anchorMax = new Vector2(1f, 1f);
            _skillStampRect.pivot = new Vector2(1f, 1f);
            _skillStampRect.anchoredPosition = new Vector2(-8f, -30f);
            _skillStampRect.sizeDelta = new Vector2(136f, 26f);

            _skillStampCanvasGroup = _skillStampRoot.GetComponent<CanvasGroup>();
            _skillStampCanvasGroup.alpha = 0f;
            _skillStampCanvasGroup.interactable = false;
            _skillStampCanvasGroup.blocksRaycasts = false;
            _skillStampCanvasGroup.ignoreParentGroups = false;

            _skillStampBorder = _skillStampRoot.GetComponent<Image>();
            _skillStampBorder.color = CuuChauPalette.FactionUMinh.EmblemColor;
            _skillStampBorder.raycastTarget = false;

            var stampFillGo = new GameObject("SkillStampInner", typeof(RectTransform), typeof(Image));
            stampFillGo.transform.SetParent(_skillStampRect, false);
            StretchFull(stampFillGo.GetComponent<RectTransform>(), 1f);
            _skillStampBg = stampFillGo.GetComponent<Image>();
            _skillStampBg.raycastTarget = false;
            ApplySkillStampSprite();

            var stampTextGo = new GameObject("SkillStampText", typeof(RectTransform), typeof(TextMeshProUGUI));
            stampTextGo.transform.SetParent(_skillStampRect, false);
            var stampTextRt = stampTextGo.GetComponent<RectTransform>();
            stampTextRt.anchorMin = Vector2.zero;
            stampTextRt.anchorMax = Vector2.one;
            stampTextRt.offsetMin = new Vector2(6f, 1f);
            stampTextRt.offsetMax = new Vector2(-6f, -1f);
            _skillStampText = stampTextGo.GetComponent<TextMeshProUGUI>();
            if (_serifFont != null) _skillStampText.font = _serifFont;
            else if (_sansFont != null) _skillStampText.font = _sansFont;
            _skillStampText.fontSize = 13.5f;
            _skillStampText.enableAutoSizing = true;
            _skillStampText.fontSizeMin = 10.5f;
            _skillStampText.fontSizeMax = 13.5f;
            _skillStampText.fontStyle = FontStyles.Normal;
            _skillStampText.color = CuuChauPalette.FactionUMinh.BrightTextOnDark;
            _skillStampText.alignment = TextAlignmentOptions.Center;
            _skillStampText.textWrappingMode = TextWrappingModes.NoWrap;
            _skillStampText.overflowMode = TextOverflowModes.Truncate;
            _skillStampText.raycastTarget = false;

            _skillStampRoot.SetActive(false);

            _built = true;
        }

        public void SetTableContext(int totalSeats, int aliveSeats, int unrevealedAliveSeats)
        {
            _tableTotalSeats = Mathf.Max(4, totalSeats);
            _tableAliveSeats = Mathf.Clamp(aliveSeats, 0, _tableTotalSeats);
            _tableUnrevealedAliveSeats = Mathf.Clamp(unrevealedAliveSeats, 0, _tableAliveSeats);
        }

        public void SetViewerLayoutScale(bool isViewerSeat)
        {
            _isViewerSeat = isViewerSeat;
            if (!_built) return;
            if (_equipmentGrid != null)
            {
                _equipmentGrid.SetIsViewerSeat(isViewerSeat);
                _equipmentGrid.SetCellSize(isViewerSeat ? new Vector2(176f, 23f) : new Vector2(164f, 22f));
            }
        }

        public void ClearSuspectNote()
        {
            _suspectNoteIndex = 0;
            RefreshIdentityBadgeVisual();
        }

        public void BindPlayer(PublicPlayerViewDto player, VisualCatalogSO catalog, bool isCurrentTurn, bool isTargeted)
        {
            if (catalog != null) _catalog = catalog;
            if (!_built) BuildHierarchyIfNeeded(_catalog, _serifFont, _sansFont, _monoFont);
            else RefreshCatalogSprites();
            if (player == null) return;

            string heroId = string.IsNullOrEmpty(player.HeroId) ? "unknown" : player.HeroId;
            string incomingUserId = player.UserId ?? string.Empty;
            bool seatOrOwnerChanged = _boundSeatTrack != player.SeatIndex ||
                (!string.IsNullOrEmpty(incomingUserId) && !string.Equals(_boundUserId, incomingUserId, StringComparison.Ordinal)) ||
                (!string.IsNullOrEmpty(_boundHeroId) && _boundHeroId != "unknown" && heroId != "unknown" &&
                 !string.Equals(_boundHeroId, heroId, StringComparison.OrdinalIgnoreCase));

            if (seatOrOwnerChanged)
            {
                _suspectNoteIndex = 0;
                _lastDisplayedHp = -1;
                ResetAllTransientAnimations();
            }

            SeatIndex = player.SeatIndex;
            _boundSeatTrack = player.SeatIndex;
            _boundUserId = incomingUserId;
            _boundHeroId = heroId;
            _isAlive = player.Alive;

            bool isSelf = player.HandCards != null ||
                          _isViewerSeat ||
                          (player.DistanceFromViewer.HasValue && player.DistanceFromViewer.Value == 0);
            _isSelfBound = isSelf;

            string heroNameVi = ResolveHeroDisplayName(heroId, player.DisplayName);
            if (isSelf && !string.IsNullOrEmpty(heroNameVi) && !heroNameVi.EndsWith(" (Bạn)", StringComparison.Ordinal))
            {
                heroNameVi = $"{heroNameVi} (Bạn)";
            }

            string faction = ResolveHeroFaction(heroId);
            _boundIdentityCode = string.IsNullOrWhiteSpace(player.Identity) ? "UNKNOWN" : player.Identity.Trim().ToUpperInvariant();
            string identityLabel = ResolveIdentityLabel(player.Identity, player.IsIdentityRevealed);
            if (identityLabel != "Ẩn")
            {
                _suspectNoteIndex = 0;
            }

            bool showDistance = player.Alive && !isSelf && player.DistanceFromViewer.HasValue && player.DistanceFromViewer.Value > 0;
            ApplyNameplateSubRowLayout(showDistance);
            if (_distanceBadgeObj != null)
            {
                _distanceBadgeObj.SetActive(showDistance);
                if (showDistance && _distanceBadgeText != null)
                {
                    _distanceBadgeText.text = $"Kc: {player.DistanceFromViewer.Value}";
                }
            }

            ApplyCommonData(
                heroId,
                heroNameVi,
                faction,
                identityLabel,
                player.Hp,
                player.MaxHp,
                player.HandCount,
                player.Equipments,
                player.DelayedScrolls,
                isCurrentTurn,
                isTargeted,
                player.Alive,
                player.IsBotTakeover);
        }

        public void PopulateSample(
            int seatIndex,
            string heroId,
            string heroNameVi,
            string faction,
            string identityLabel,
            int hp,
            int maxHp,
            int handCount,
            VisualCatalogSO catalog,
            bool isCurrentTurn,
            bool isTargeted,
            PlayerEquipmentsDto equipments = null,
            List<CardInstanceDto> delayedScrolls = null)
        {
            if (catalog != null) _catalog = catalog;
            if (!_built) BuildHierarchyIfNeeded(_catalog, _serifFont, _sansFont, _monoFont);
            else RefreshCatalogSprites();

            SeatIndex = seatIndex;
            _boundSeatTrack = seatIndex;
            _boundUserId = string.Empty;
            _boundHeroId = string.IsNullOrEmpty(heroId) ? "unknown" : heroId;
            _suspectNoteIndex = 0;
            _lastDisplayedHp = -1;
            ResetAllTransientAnimations();
            _isAlive = hp > 0;
            _isSelfBound = _isViewerSeat;
            _boundIdentityCode = MapVietnameseIdentityToCode(identityLabel);

            bool showDistance = _isAlive && !_isViewerSeat && seatIndex > 0;
            ApplyNameplateSubRowLayout(showDistance);
            if (_distanceBadgeObj != null)
            {
                _distanceBadgeObj.SetActive(showDistance);
                if (showDistance && _distanceBadgeText != null)
                {
                    _distanceBadgeText.text = $"Kc: {Mathf.Max(1, Mathf.Min(seatIndex, 4))}";
                }
            }

            string displayHeader = (_isViewerSeat && !string.IsNullOrEmpty(heroNameVi) && !heroNameVi.EndsWith(" (Bạn)", StringComparison.Ordinal))
                ? $"{heroNameVi} (Bạn)"
                : heroNameVi;

            ApplyCommonData(
                heroId,
                displayHeader,
                faction,
                identityLabel,
                hp,
                maxHp,
                handCount,
                equipments,
                delayedScrolls,
                isCurrentTurn,
                isTargeted,
                _isAlive,
                isBotTakeover: false);
        }

        public void SetTargeted(bool targeted)
        {
            _isTargeted = targeted;
            if (_reticleImage != null)
            {
                _reticleImage.enabled = targeted && _reticleImage.sprite != null;
            }
            if (!targeted && _reticleRect != null)
            {
                _reticleRect.localRotation = Quaternion.identity;
            }
        }

        public void SetTurnActive(bool active)
        {
            bool wasActive = _isTurnActive;
            _isTurnActive = active;
            if (_turnActiveBorderRoot != null)
            {
                _turnActiveBorderRoot.SetActive(active);
                if (!wasActive && active && Application.isPlaying && !_reducedMotion)
                {
                    _turnArrivalActive = true;
                    _turnArrivalElapsed = 0f;
                    _turnActiveBorderRoot.transform.localScale = new Vector3(1.045f, 1.045f, 1f);
                }
                else if (!active || _reducedMotion || !Application.isPlaying)
                {
                    _turnArrivalActive = false;
                    _turnActiveBorderRoot.transform.localScale = Vector3.one;
                }
            }
        }

        public void SetValidTargetHighlight(bool highlighted)
        {
            _isValidTarget = highlighted;
            if (_validTargetBorderRoot != null)
            {
                _validTargetBorderRoot.SetActive(highlighted);
            }
        }

        public void SetReducedMotion(bool reduced)
        {
            _reducedMotion = reduced;
            if (_reducedMotion)
            {
                _targetParallax = Vector2.zero;
                _currentParallax = Vector2.zero;
                _recoilActive = false;
                _dodgeActive = false;
                _healActive = false;
                _skillCastActive = false;
                _turnArrivalActive = false;
                _hpPopActive = false;
                _hpPopMask = 0;

                ApplyPortraitRestPose();
                ResetBeadScales();
                if (_turnActiveBorderRoot != null) _turnActiveBorderRoot.transform.localScale = Vector3.one;
                if (_reticleRect != null) _reticleRect.localRotation = Quaternion.identity;
                if (_skillStampRect != null) _skillStampRect.localScale = Vector3.one;
            }
        }

        public void PlayHitReaction()
        {
            PlayHitReaction(Vector2.up, 1);
        }

        /// <summary>
        /// Chớp sáng ngà ấm 85ms (WCAG 2.3.1 safe) + giật lùi theo hướng đòn đánh kèm lò xo tắt dần &amp; độ trễ lớp nền 32ms.
        /// </summary>
        public void PlayHitReaction(Vector2 hitDirNormalized, int damageAmount = 1)
        {
            if (!_built) return;

            _flashBaseColor = HitFlashIvoryColor;
            _flashPeakAlpha = _reducedMotion ? 0.18f : 0.38f;
            _flashDuration = 0.085f;
            _flashTimer = _flashDuration;
            ApplyFlashOverlayAlpha(_flashPeakAlpha);

            if (_reducedMotion)
            {
                return;
            }

            Vector2 dir = hitDirNormalized.sqrMagnitude > 0.01f ? hitDirNormalized.normalized : new Vector2(0f, 1f);
            _recoilDir = dir;
            _recoilAmp = Mathf.Min(17f, 11f + Mathf.Max(1, damageAmount) * 3f);
            _recoilElapsed = 0f;
            _recoilActive = true;
        }

        /// <summary>
        /// Thân pháp né sang ngang 80ms + lướt lụa về vị trí nghỉ 175ms (nghiêng -3.5 độ, nền trễ sau 6px).
        /// </summary>
        public void PlayDodgeSidestep(float dirSign = 1f)
        {
            if (!_built) return;

            if (_reducedMotion)
            {
                _jadeGlowTimer = 0.16f;
                _flashBaseColor = HealFlashJadeColor;
                _flashPeakAlpha = 0.18f;
                _flashDuration = 0.16f;
                _flashTimer = 0.16f;
                ApplyFlashOverlayAlpha(_flashPeakAlpha);
                return;
            }

            _dodgeSign = dirSign >= 0f ? 1f : -1f;
            _dodgeElapsed = 0f;
            _dodgeActive = true;
        }

        /// <summary>
        /// Nhịp thở linh khí ngọc bích nâng nhẹ +8px trong 280ms khi hồi Sinh Lực.
        /// </summary>
        public void PlayHealBreath()
        {
            if (!_built) return;

            _flashBaseColor = HealFlashJadeColor;
            _flashPeakAlpha = _reducedMotion ? 0.16f : 0.24f;
            _flashDuration = 0.28f;
            _flashTimer = 0.28f;
            ApplyFlashOverlayAlpha(_flashPeakAlpha);

            if (_reducedMotion)
            {
                return;
            }

            _healElapsed = 0f;
            _healActive = true;
        }

        /// <summary>
        /// Nhịp dồn khí phóng chân dung (giữ chặt đáy vai không bị trượt xuống) + đóng ấn tên Tuyệt Kỹ góc trên-phải.
        /// </summary>
        public void PlaySkillCastPose(string skillNameVi)
        {
            if (!_built) return;

            if (!_reducedMotion)
            {
                _skillCastElapsed = 0f;
                _skillCastActive = true;
            }

            string cleanSkill = SanitizeSkillStampText(skillNameVi);
            if (!string.IsNullOrEmpty(cleanSkill) && _skillStampRoot != null && _skillStampText != null)
            {
                FactionVisualTheme factionTheme = CuuChauPalette.GetFactionTheme(_boundFactionCode);
                if (_skillStampBorder != null)
                {
                    Color borderCol = factionTheme.EmblemColor;
                    borderCol.a = 0.94f;
                    _skillStampBorder.color = borderCol;
                }
                ApplySkillStampSprite();
                if (_serifFont != null && _skillStampText.font == null)
                {
                    _skillStampText.font = _serifFont;
                }
                _skillStampText.color = factionTheme.BrightTextOnDark;
                _skillStampText.text = cleanSkill;

                _skillStampElapsed = 0f;
                _skillStampActive = true;
                _skillStampRect.localScale = _reducedMotion ? Vector3.one : new Vector3(1.12f, 1.12f, 1f);
                if (_skillStampCanvasGroup != null)
                {
                    _skillStampCanvasGroup.alpha = _reducedMotion ? 1f : 0f;
                }
                _skillStampRoot.SetActive(true);
            }
        }

        public void UpdateParallax(Vector2 pointerOffset)
        {
            // Giữ chân dung Tướng đứng vững khi lia chuột trong trận (không bám chuột).
            _targetParallax = Vector2.zero;
            _currentParallax = Vector2.zero;
        }

        public Vector3 GetTargetAnchorWorldPos()
        {
            if (_reticleRect != null) return _reticleRect.position;
            if (_portraitWindowRect != null) return _portraitWindowRect.position;
            return transform.position;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button == PointerEventData.InputButton.Right)
            {
                if (_rawIdentityLabel == "Ẩn")
                {
                    _suspectNoteIndex = (_suspectNoteIndex + 1) % SuspectCycleLabels.Length;
                    RefreshIdentityBadgeVisual();
                    if (_isIdentityHovered)
                    {
                        ShowIdentityTooltip();
                    }
                }
                return;
            }

            if (eventData == null || eventData.button == PointerEventData.InputButton.Left)
            {
                OnSeatClicked?.Invoke(SeatIndex);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isPlaqueHovered = true;
            if (_isIdentityHovered || _isEquipmentSlotHovered || _isDelayedTrayHovered) return;
            TryShowHeroTooltip();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isPlaqueHovered = false;
            OnHeroInspectHoverExited?.Invoke();
            HidePlaqueTooltipIfShown();
        }

        private void OnDisable()
        {
            _isPlaqueHovered = false;
            _isIdentityHovered = false;
            _isEquipmentSlotHovered = false;
            _isDelayedTrayHovered = false;
            HidePlaqueTooltipIfShown();
            ResetAllTransientAnimations();
        }

        private void HandleIdentityBadgeHoverEnter()
        {
            _isIdentityHovered = true;
            ShowIdentityTooltip();
        }

        private void HandleIdentityBadgeHoverExit()
        {
            _isIdentityHovered = false;
            HidePlaqueTooltipIfShown();
            if (_isPlaqueHovered && !_isEquipmentSlotHovered && !_isDelayedTrayHovered)
            {
                TryShowHeroTooltip();
            }
        }

        private void TryShowHeroTooltip()
        {
            if (string.IsNullOrEmpty(_boundHeroId) || _boundHeroId == "unknown") return;

            HeroLoreInfo lore = CuuChauLoreLookup.GetHeroInfo(_boundHeroId);
            if (lore.SkillNameVi == "Chưa rõ") return;

            string summary = $"{lore.NameVi} · {lore.SkillNameVi}\n{lore.SkillDescVi}";
            if (OnHeroInspectHovered != null)
            {
                OnHeroInspectHovered.Invoke(_boundHeroId, summary);
                return;
            }

            ShowHeroTooltipInScroll(lore);
        }

        private void ShowHeroTooltipInScroll(HeroLoreInfo lore)
        {
            SilkScrollTooltipView tooltip = EnsureTooltipRef();
            if (tooltip == null) return;

            RectTransform clampContainer = tooltip.transform.parent as RectTransform;
            if (clampContainer == null) return;

            string factionVi = CuuChauPalette.GetFactionNameVi(_boundFactionCode);
            string title = $"{lore.NameVi} · {lore.TitleVi}";
            string subtitle = $"Thế lực {factionVi} · {lore.SkillNameVi} · {lore.MaxHp} Máu";
            string highlightedSkills = CuuChauLoreLookup.HighlightCardLinksRichText(lore.SkillDescVi, clickableLinkTags: false);
            string body = _rawIdentityLabel == "Ẩn"
                ? $"{highlightedSkills}\n• Mẹo: Rê vào nhãn [Ẩn ?] hoặc bấm chuột phải để đánh dấu nghi vấn thân phận."
                : highlightedSkills;

            ShowNearPlaque(tooltip, clampContainer, title, subtitle, body);
        }

        private void ShowIdentityTooltip()
        {
            SilkScrollTooltipView tooltip = EnsureTooltipRef();
            if (tooltip == null) return;

            RectTransform clampContainer = tooltip.transform.parent as RectTransform;
            if (clampContainer == null) return;

            if (_isSelfBound && _rawIdentityLabel != "Ẩn")
            {
                string goalVi = CuuChauLoreLookup.GetIdentityGoalVi(_boundIdentityCode);
                string breakdown = BuildTableIdentityBreakdownVi(_tableTotalSeats, _tableAliveSeats, _tableUnrevealedAliveSeats);
                ShowNearPlaque(
                    tooltip,
                    clampContainer,
                    $"Thân Phận Của Bạn · {_rawIdentityLabel}",
                    "Điều kiện chiến thắng & Cơ cấu bàn đấu",
                    $"• Mục tiêu: {goalVi}.\n{breakdown}");
                return;
            }

            if (_rawIdentityLabel == "Ẩn")
            {
                string noteState = _suspectNoteIndex > 0 && _suspectNoteIndex < SuspectCycleLabels.Length
                    ? $"Đang nghi vấn: {SuspectCycleLabels[_suspectNoteIndex]}"
                    : "Chưa đánh dấu nghi vấn";
                ShowNearPlaque(
                    tooltip,
                    clampContainer,
                    "Thân Phận Đang Ẩn",
                    noteState,
                    "• Chuột phải để đánh dấu nghi vấn (Hộ Pháp / Nghĩa Quân / Ám Ảnh).\n• Thân phận thật chỉ lộ diện khi hiệp khách ngã xuống hoặc ván đấu kết thúc.");
                return;
            }

            string publicGoal = CuuChauLoreLookup.GetIdentityGoalVi(_boundIdentityCode);
            ShowNearPlaque(
                tooltip,
                clampContainer,
                $"Thân Phận · {_rawIdentityLabel}",
                "Thân phận công khai trên bàn đấu",
                $"• Mục tiêu phe này: {publicGoal}.");
        }

        private void ShowNearPlaque(
            SilkScrollTooltipView tooltip,
            RectTransform clampContainer,
            string title,
            string subtitle,
            string body)
        {
            Vector3 worldAnchor = _rootRect != null ? _rootRect.position : transform.position;
            Vector3 local3 = clampContainer.InverseTransformPoint(worldAnchor);
            float offsetX = local3.x >= 0f ? -370f : 370f;
            float offsetY = local3.y > 160f ? -110f : 110f;

            tooltip.ShowTooltip(title, subtitle, body, new Vector2(local3.x + offsetX, local3.y + offsetY), clampContainer);
            _showingPlaqueTooltip = true;
        }

        private SilkScrollTooltipView EnsureTooltipRef()
        {
            if (_cachedTooltip == null)
            {
                _cachedTooltip = FindAnyObjectByType<SilkScrollTooltipView>(FindObjectsInactive.Include);
            }
            return _cachedTooltip;
        }

        private void HidePlaqueTooltipIfShown()
        {
            if (!_showingPlaqueTooltip) return;
            _showingPlaqueTooltip = false;
            if (_cachedTooltip != null)
            {
                _cachedTooltip.Hide();
            }
        }

        private bool HasActiveSeatAnimation()
        {
            if (_flashTimer > 0f || _jadeGlowTimer > 0f || _skillStampActive)
            {
                return true;
            }
            if (_reducedMotion)
            {
                return false;
            }
            if (_recoilActive || _dodgeActive || _healActive || _skillCastActive || _turnArrivalActive || _hpPopActive)
            {
                return true;
            }
            if (_isTargeted && _reticleImage != null && _reticleImage.enabled)
            {
                return true;
            }
            if (_isTurnActive && _turnActiveBorderRoot != null && _turnActiveBorderRoot.activeSelf)
            {
                return true;
            }
            return (_currentParallax - _targetParallax).sqrMagnitude > 0.000025f;
        }

        private void Update()
        {
            if (!_built || !HasActiveSeatAnimation()) return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            _animClock += dt;

            if (_jadeGlowTimer > 0f)
            {
                _jadeGlowTimer = Mathf.Max(0f, _jadeGlowTimer - dt);
            }

            if (_flashTimer > 0f)
            {
                _flashTimer = Mathf.Max(0f, _flashTimer - dt);
                float norm = _flashDuration > 0.0001f ? Mathf.Clamp01(_flashTimer / _flashDuration) : 0f;
                ApplyFlashOverlayAlpha(_flashPeakAlpha * norm);
            }

            if (_skillStampActive)
            {
                _skillStampElapsed += dt;
                const float stampInSec = 0.135f;
                const float holdEndSec = 0.135f + 0.78f;
                const float totalStampSec = 0.135f + 0.78f + 0.20f;

                if (_skillStampElapsed >= totalStampSec)
                {
                    _skillStampActive = false;
                    if (_skillStampCanvasGroup != null) _skillStampCanvasGroup.alpha = 0f;
                    if (_skillStampRect != null) _skillStampRect.localScale = Vector3.one;
                    if (_skillStampRoot != null) _skillStampRoot.SetActive(false);
                }
                else if (_skillStampElapsed < stampInSec)
                {
                    float e = CuuChauMotionTokens.EaseOutStrong(_skillStampElapsed / stampInSec);
                    float s = _reducedMotion ? 1f : Mathf.Lerp(1.12f, 1.0f, e);
                    if (_skillStampRect != null) _skillStampRect.localScale = new Vector3(s, s, 1f);
                    if (_skillStampCanvasGroup != null) _skillStampCanvasGroup.alpha = _reducedMotion ? 1f : e;
                }
                else if (_skillStampElapsed < holdEndSec)
                {
                    if (_skillStampRect != null) _skillStampRect.localScale = Vector3.one;
                    if (_skillStampCanvasGroup != null) _skillStampCanvasGroup.alpha = 1f;
                }
                else
                {
                    float p = (_skillStampElapsed - holdEndSec) / 0.20f;
                    if (_skillStampRect != null) _skillStampRect.localScale = Vector3.one;
                    if (_skillStampCanvasGroup != null)
                    {
                        _skillStampCanvasGroup.alpha = 1f - CuuChauMotionTokens.EaseOutStrong(p);
                    }
                }
            }

            if (_reducedMotion)
            {
                return;
            }

            _currentParallax = Vector2.zero;
            Vector2 fgPos = _heroFgBasePos;
            Vector2 bgPos = _heroBgBasePos;
            float fgRotZ = 0f;
            Vector3 fgScale = new Vector3(PortraitFocusScale, PortraitFocusScale, 1f);

            // 1. Hit Recoil + Damped Spring + 32ms Background Parallax Lag
            if (_recoilActive)
            {
                _recoilElapsed += dt;
                const float kickSec = 0.028f;
                const float bgLagSec = 0.032f;
                const float totalRecoilSec = 0.48f;

                if (_recoilElapsed >= totalRecoilSec)
                {
                    _recoilActive = false;
                }
                else
                {
                    float tFg = _recoilElapsed;
                    float dispFg = tFg <= kickSec
                        ? CuuChauMotionTokens.EaseOutStrong(tFg / kickSec)
                        : CuuChauMotionTokens.EvaluateDampedOscillation(tFg - kickSec, 28f, 0.48f);
                    fgPos += _recoilDir * (_recoilAmp * dispFg);

                    float stretch = tFg <= kickSec
                        ? Mathf.Lerp(1f, 0.935f, CuuChauMotionTokens.EaseOutStrong(tFg / kickSec))
                        : Mathf.Lerp(0.935f, 1f, CuuChauMotionTokens.EaseOutStrong(Mathf.Clamp01((tFg - kickSec) / 0.16f)));
                    fgScale = CuuChauMotionTokens.VolumePreservingScale(PortraitFocusScale, stretch, 0.06f);

                    float tBg = _recoilElapsed - bgLagSec;
                    if (tBg > 0f)
                    {
                        float dispBg = tBg <= kickSec
                            ? CuuChauMotionTokens.EaseOutStrong(tBg / kickSec)
                            : CuuChauMotionTokens.EvaluateDampedOscillation(tBg - kickSec, 28f, 0.48f);
                        bgPos += _recoilDir * (_recoilAmp * 0.36f * dispBg);
                    }
                }
            }

            // 2. Khinh Cong Dodge Sidestep (80ms evade + 175ms silk glide return)
            if (_dodgeActive)
            {
                _dodgeElapsed += dt;
                const float evadeSec = 0.080f;
                const float glideSec = 0.175f;
                const float totalDodgeSec = evadeSec + glideSec;

                if (_dodgeElapsed >= totalDodgeSec)
                {
                    _dodgeActive = false;
                }
                else
                {
                    float kFg = _dodgeElapsed <= evadeSec
                        ? CuuChauMotionTokens.EaseOutStrong(_dodgeElapsed / evadeSec)
                        : 1f - CuuChauMotionTokens.EaseDrawer((_dodgeElapsed - evadeSec) / glideSec);

                    fgPos.x += _dodgeSign * 19f * kFg;
                    fgRotZ += -3.5f * _dodgeSign * kFg;

                    float bgT = Mathf.Max(0f, _dodgeElapsed - 0.018f);
                    float kBg = bgT <= evadeSec
                        ? CuuChauMotionTokens.EaseOutStrong(bgT / evadeSec)
                        : 1f - CuuChauMotionTokens.EaseDrawer(Mathf.Clamp01((bgT - evadeSec) / (glideSec - 0.018f)));
                    bgPos.x += _dodgeSign * 6f * kBg;
                }
            }

            // 3. Jade Heal Upward Breath (+8px over 280ms)
            if (_healActive)
            {
                _healElapsed += dt;
                const float healDuration = 0.28f;
                if (_healElapsed >= healDuration)
                {
                    _healActive = false;
                }
                else
                {
                    float u = Mathf.Clamp01(_healElapsed / healDuration);
                    float breath = Mathf.Sin(u * Mathf.PI);
                    fgPos.y += 8f * breath;
                    bgPos.y += 2.6f * breath;
                }
            }

            // 4. Hero Skill Cast Surge (0.30s with anchored bottom compensation)
            if (_skillCastActive)
            {
                _skillCastElapsed += dt;
                const float surgeRiseSec = 0.11f;
                const float surgeTotalSec = 0.30f;

                if (_skillCastElapsed >= surgeTotalSec)
                {
                    _skillCastActive = false;
                }
                else
                {
                    float scaleMul = _skillCastElapsed <= surgeRiseSec
                        ? Mathf.Lerp(1f, 1.065f, CuuChauMotionTokens.EaseOutStrong(_skillCastElapsed / surgeRiseSec))
                        : Mathf.Lerp(1.065f, 1f, CuuChauMotionTokens.EaseDrawer((_skillCastElapsed - surgeRiseSec) / (surgeTotalSec - surgeRiseSec)));

                    float scaleDelta = (PortraitFocusScale * scaleMul) - PortraitFocusScale;
                    fgScale = new Vector3(fgScale.x * scaleMul, fgScale.y * scaleMul, 1f);
                    fgPos.y += scaleDelta * PortraitFgHeight * 0.22f;
                }
            }

            if (_heroBgRect != null)
            {
                _heroBgRect.anchoredPosition = bgPos;
            }
            if (_heroFgRect != null)
            {
                _heroFgRect.anchoredPosition = fgPos;
                _heroFgRect.localRotation = fgRotZ == 0f ? Quaternion.identity : Quaternion.Euler(0f, 0f, fgRotZ);
                _heroFgRect.localScale = fgScale;
            }

            // 5. Turn Focus Arrival + Subtle Hollow Border Breathe
            if (_turnArrivalActive)
            {
                _turnArrivalElapsed += dt;
                float u = Mathf.Clamp01(_turnArrivalElapsed / 0.175f);
                if (_turnActiveBorderRoot != null)
                {
                    float s = Mathf.Lerp(1.045f, 1.0f, CuuChauMotionTokens.EaseOutStrong(u));
                    _turnActiveBorderRoot.transform.localScale = new Vector3(s, s, 1f);
                }
                if (u >= 1f)
                {
                    _turnArrivalActive = false;
                    if (_turnActiveBorderRoot != null) _turnActiveBorderRoot.transform.localScale = Vector3.one;
                }
            }

            if (_isTargeted && _reticleRect != null && _reticleImage != null && _reticleImage.enabled)
            {
                _reticleRect.Rotate(0f, 0f, -22f * dt);
            }

            if (_isTurnActive && _turnActiveBorderRoot != null && _turnActiveBorderRoot.activeSelf)
            {
                Color c = TurnActiveBorderColor;
                c.a = Mathf.Lerp(0.66f, 0.98f, 0.5f + 0.5f * Mathf.Sin(_animClock * 3.2f));
                ApplyHollowBorderColor(_turnActiveBorder, _turnActiveFallbackEdges, c);
            }

            // 6. HP Bead Pop (1.28 -> 1.0 over 190ms EaseOutBackSubtle)
            if (_hpPopActive)
            {
                _hpPopElapsed += dt;
                float u = Mathf.Clamp01(_hpPopElapsed / 0.19f);
                float popScale = Mathf.LerpUnclamped(1.28f, 1.0f, CuuChauMotionTokens.EaseOutBackSubtle(u, 1.12f));
                for (int b = 0; b < _hpBeads.Count && b < 8; b++)
                {
                    if ((_hpPopMask & (1 << b)) != 0 && _hpBeads[b] != null)
                    {
                        _hpBeads[b].rectTransform.localScale = new Vector3(popScale, popScale, 1f);
                    }
                }
                if (u >= 1f)
                {
                    _hpPopActive = false;
                    _hpPopMask = 0;
                    ResetBeadScales();
                }
            }
        }

        private void ApplyPortraitRestPose()
        {
            if (_heroBgRect != null)
            {
                _heroBgRect.anchoredPosition = _heroBgBasePos;
            }
            if (_heroFgRect != null)
            {
                _heroFgRect.anchoredPosition = _heroFgBasePos;
                _heroFgRect.localRotation = Quaternion.identity;
                _heroFgRect.localScale = new Vector3(PortraitFocusScale, PortraitFocusScale, 1f);
            }
        }

        private void ApplyFlashOverlayAlpha(float alpha)
        {
            if (_portraitFlashOverlay == null) return;
            float clamped = Mathf.Clamp01(alpha);
            if (clamped <= 0.002f)
            {
                _portraitFlashOverlay.color = new Color(_flashBaseColor.r, _flashBaseColor.g, _flashBaseColor.b, 0f);
                _portraitFlashOverlay.enabled = false;
            }
            else
            {
                _portraitFlashOverlay.color = new Color(_flashBaseColor.r, _flashBaseColor.g, _flashBaseColor.b, clamped);
                _portraitFlashOverlay.enabled = true;
            }
        }

        private void ResetBeadScales()
        {
            for (int i = 0; i < _hpBeads.Count; i++)
            {
                if (_hpBeads[i] != null)
                {
                    _hpBeads[i].rectTransform.localScale = Vector3.one;
                }
            }
        }

        private void ResetAllTransientAnimations()
        {
            _flashTimer = 0f;
            _jadeGlowTimer = 0f;
            _recoilActive = false;
            _dodgeActive = false;
            _healActive = false;
            _skillCastActive = false;
            _skillStampActive = false;
            _turnArrivalActive = false;
            _hpPopActive = false;
            _hpPopMask = 0;

            ApplyFlashOverlayAlpha(0f);
            ApplyPortraitRestPose();
            ResetBeadScales();

            if (_turnActiveBorderRoot != null)
            {
                _turnActiveBorderRoot.transform.localScale = Vector3.one;
            }
            if (_skillStampRoot != null && _skillStampRoot.activeSelf)
            {
                _skillStampRoot.SetActive(false);
            }
        }

        private void ApplyCommonData(
            string heroId,
            string heroNameVi,
            string faction,
            string identityLabel,
            int hp,
            int maxHp,
            int handCount,
            PlayerEquipmentsDto equipments,
            List<CardInstanceDto> delayedScrolls,
            bool isCurrentTurn,
            bool isTargeted,
            bool alive,
            bool isBotTakeover)
        {
            _boundFactionCode = string.IsNullOrWhiteSpace(faction) ? "U_MINH" : faction;
            FactionVisualTheme factionTheme = CuuChauPalette.GetFactionTheme(_boundFactionCode);

            _rawIdentityLabel = string.IsNullOrEmpty(identityLabel) ? "Ẩn" : identityLabel;
            _boundAttackRange = equipments?.Weapon != null && !string.IsNullOrEmpty(equipments.Weapon.CardKey)
                ? EquipmentSlotGrid.GetWeaponRange(equipments.Weapon.CardKey)
                : 1;

            if (_heroNameText != null)
            {
                string cleanName = string.IsNullOrEmpty(heroNameVi) ? "Hiệp Khách" : heroNameVi;
                _heroNameText.text = $"{cleanName} <size=76%><color=#DFB664>[?]</color></size>";
                _heroNameText.color = CuuChauPalette.GoldIvoryText;
            }
            if (_handCountText != null)
            {
                _handCountText.text = $"Bài: {Mathf.Max(0, handCount)}";
            }

            RefreshIdentityBadgeVisual();

            if (_factionSealBg != null)
            {
                _factionSealBg.color = factionTheme.BadgeBgColor;
            }
            if (_factionSealImage != null)
            {
                Sprite seal = _catalog != null ? _catalog.GetFactionSprite(_boundFactionCode) : null;
                _factionSealImage.sprite = seal;
                _factionSealImage.color = seal != null ? Color.white : factionTheme.EmblemColor;
                _factionSealImage.enabled = true;
            }

            BindHeroPortrait(heroId, heroNameVi, factionTheme);
            BindHpBeads(hp, maxHp);

            if (_equipmentGrid != null)
            {
                _equipmentGrid.SetIsViewerSeat(_isSelfBound);
                _equipmentGrid.BindEquipments(equipments, _catalog);
            }
            if (_specialTray != null)
            {
                _specialTray.BindDelayedScrolls(delayedScrolls, _catalog);
            }

            SetTurnActive(isCurrentTurn);
            SetTargeted(isTargeted);

            if (_rootCanvasGroup != null)
            {
                _rootCanvasGroup.alpha = alive ? 1f : 0.56f;
            }

            bool hasDelayed = delayedScrolls != null && delayedScrolls.Count > 0;
            if (_statusOverlayObj != null && _statusOverlayText != null && _statusOverlayRect != null)
            {
                if (!alive)
                {
                    _statusOverlayObj.SetActive(true);
                    _statusOverlayText.text = "Đã Trọng Thương";
                    LayoutStatusAndTray(hasDelayed, statusActive: true);
                }
                else if (isBotTakeover)
                {
                    _statusOverlayObj.SetActive(true);
                    _statusOverlayText.text = "Máy Đánh Hộ";
                    LayoutStatusAndTray(hasDelayed, statusActive: true);
                }
                else
                {
                    _statusOverlayObj.SetActive(false);
                    LayoutStatusAndTray(hasDelayed, statusActive: false);
                }
            }
        }

        private void LayoutStatusAndTray(bool hasDelayed, bool statusActive)
        {
            if (_specialTrayRect != null)
            {
                _specialTrayRect.anchorMin = new Vector2(0.040f, 0.305f);
                _specialTrayRect.anchorMax = new Vector2(hasDelayed && statusActive ? 0.340f : 0.576f, 0.418f);
            }
            if (_statusOverlayRect != null && statusActive)
            {
                _statusOverlayRect.anchorMin = new Vector2(hasDelayed ? 0.350f : 0.040f, 0.305f);
                _statusOverlayRect.anchorMax = new Vector2(0.576f, 0.418f);
            }
        }

        private void ApplyNameplateSubRowLayout(bool showDistance)
        {
            if (_identityBadgeRect == null || _handBadgeRect == null) return;

            if (showDistance)
            {
                _identityBadgeRect.anchorMin = new Vector2(0.02f, 0.04f);
                _identityBadgeRect.anchorMax = new Vector2(0.38f, 0.45f);
                _handBadgeRect.anchorMin = new Vector2(0.40f, 0.04f);
                _handBadgeRect.anchorMax = new Vector2(0.69f, 0.45f);
            }
            else
            {
                _identityBadgeRect.anchorMin = new Vector2(0.02f, 0.04f);
                _identityBadgeRect.anchorMax = new Vector2(0.62f, 0.45f);
                _handBadgeRect.anchorMin = new Vector2(0.64f, 0.04f);
                _handBadgeRect.anchorMax = new Vector2(0.99f, 0.45f);
            }
        }

        private void BindHeroPortrait(string heroId, string heroNameVi, FactionVisualTheme factionTheme)
        {
            HeroPortraitEntry? entry = _catalog != null ? _catalog.FindHero(heroId) : null;

            if (_portraitBackdrop != null)
            {
                _portraitBackdrop.color = factionTheme.PortraitBackdropColor;
            }

            if (entry.HasValue)
            {
                Sprite bg = entry.Value.backgroundLayer != null ? entry.Value.backgroundLayer : entry.Value.fullComposite;
                Sprite fg = entry.Value.foregroundLayer != null ? entry.Value.foregroundLayer : entry.Value.fullComposite;

                _heroBgImage.sprite = bg;
                _heroBgImage.enabled = bg != null;
                _heroFgImage.sprite = fg;
                _heroFgImage.enabled = fg != null;
                _portraitMonogram.enabled = bg == null && fg == null;
            }
            else
            {
                _heroBgImage.sprite = null;
                _heroBgImage.enabled = false;
                _heroFgImage.sprite = null;
                _heroFgImage.enabled = false;
                _portraitMonogram.enabled = true;
                _portraitMonogram.text = BuildMonogram(heroNameVi);
                _portraitMonogram.color = new Color(factionTheme.BrightTextOnDark.r, factionTheme.BrightTextOnDark.g, factionTheme.BrightTextOnDark.b, 0.42f);
            }
        }

        private void RefreshIdentityBadgeVisual()
        {
            bool isHidden = _rawIdentityLabel == "Ẩn";
            bool isHiddenWithSuspect = isHidden && _suspectNoteIndex > 0 && _suspectNoteIndex < SuspectCycleLabels.Length;

            string effectiveText;
            if (isHidden)
            {
                effectiveText = isHiddenWithSuspect ? SuspectCycleLabels[_suspectNoteIndex] : "Ẩn ?";
            }
            else if (_isSelfBound)
            {
                effectiveText = $"{_rawIdentityLabel} ?";
            }
            else
            {
                effectiveText = _rawIdentityLabel;
            }

            if (_identityBadgeText != null)
            {
                _identityBadgeText.text = effectiveText;
            }

            bool isLord = _rawIdentityLabel == "Minh Chủ" || _rawIdentityLabel == "Chủ Công";
            if (_identityBadgeBg != null)
            {
                _identityBadgeBg.color = isLord
                    ? new Color(0.46f, 0.15f, 0.12f, 0.94f)
                    : (isHiddenWithSuspect ? SuspectTagBgColor : ObsidianSubBadgeColor);
            }
            if (_identityBadgeText != null)
            {
                _identityBadgeText.color = isLord
                    ? CuuChauPalette.GoldIvoryText
                    : (isHiddenWithSuspect ? SuspectTagTextColor : CuuChauPalette.BronzeGoldText);
            }
        }

        private void BindHpBeads(int hp, int maxHp)
        {
            int safeMax = Mathf.Max(1, maxHp);
            int safeHp = Mathf.Max(0, hp);
            int clampedMax = Mathf.Clamp(safeMax, 1, 8);
            int clampedHp = Mathf.Clamp(safeHp, 0, clampedMax);
            float beadDim = _isSelfBound
                ? (clampedMax >= 5 ? 16.5f : 18f)
                : (clampedMax >= 5 ? 18.5f : 20f);

            while (_hpBeads.Count < clampedMax)
            {
                var beadGo = new GameObject($"HpBead_{_hpBeads.Count}", typeof(RectTransform), typeof(Image));
                beadGo.transform.SetParent(_hpRowRect, false);
                var rt = beadGo.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(beadDim, beadDim);
                var img = beadGo.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                _hpBeads.Add(img);
            }

            float ratio = clampedMax > 0 ? (float)clampedHp / clampedMax : 0f;
            Sprite filledSprite = null;
            if (_catalog != null)
            {
                if (clampedHp <= 1 || ratio <= 0.28f) filledSprite = _catalog.hpCrimsonLow;
                else if (ratio <= 0.60f) filledSprite = _catalog.hpAmberMid;
                else filledSprite = _catalog.hpJadeFull;
            }

            for (int i = 0; i < _hpBeads.Count; i++)
            {
                Image bead = _hpBeads[i];
                if (i >= clampedMax)
                {
                    bead.gameObject.SetActive(false);
                    continue;
                }

                bead.rectTransform.sizeDelta = new Vector2(beadDim, beadDim);
                bead.gameObject.SetActive(true);
                bool isFull = i < clampedHp;
                Sprite targetSprite = isFull ? filledSprite : (_catalog != null ? _catalog.hpSocketEmpty : null);
                bead.sprite = targetSprite;
                if (targetSprite != null)
                {
                    bead.color = Color.white;
                }
                else
                {
                    bead.color = isFull
                        ? (clampedHp <= 1 ? new Color(0.84f, 0.22f, 0.20f, 1f) : new Color(0.24f, 0.78f, 0.54f, 1f))
                        : new Color(0.20f, 0.18f, 0.16f, 0.85f);
                }
            }

            if (_lastDisplayedHp >= 0 && clampedHp != _lastDisplayedHp && Application.isPlaying && !_reducedMotion)
            {
                int lo = Mathf.Clamp(Mathf.Min(clampedHp, _lastDisplayedHp), 0, 7);
                int hi = Mathf.Clamp(Mathf.Max(clampedHp, _lastDisplayedHp), 0, 8);
                int mask = 0;
                for (int b = lo; b < hi; b++)
                {
                    mask |= (1 << b);
                }
                if (mask != 0)
                {
                    ResetBeadScales();
                    _hpPopMask = mask;
                    _hpPopElapsed = 0f;
                    _hpPopActive = true;
                    for (int b = lo; b < hi && b < _hpBeads.Count; b++)
                    {
                        if (_hpBeads[b] != null)
                        {
                            _hpBeads[b].rectTransform.localScale = new Vector3(1.28f, 1.28f, 1f);
                        }
                    }
                }
            }
            _lastDisplayedHp = clampedHp;

            if (_hpNumericBadgeRect != null)
            {
                float badgeW = _isSelfBound ? 106f : 46f;
                _hpNumericBadgeRect.sizeDelta = new Vector2(badgeW, 22f);
                if (_hpNumericLayout != null)
                {
                    _hpNumericLayout.preferredWidth = badgeW;
                }
                _hpNumericBadgeRect.SetAsLastSibling();
            }
            if (_hpNumericText != null)
            {
                _hpNumericText.text = _isSelfBound
                    ? $"{safeHp}/{safeMax} · Tầm: {_boundAttackRange}"
                    : $"{safeHp}/{safeMax}";
                _hpNumericText.color = safeHp <= 1
                    ? new Color(1.00f, 0.64f, 0.58f, 1f)
                    : CuuChauPalette.GoldIvoryText;
            }
        }

        private void RefreshCatalogSprites()
        {
            if (_frameImage != null && _catalog != null && _catalog.seatFrame9Slice != null)
            {
                _frameImage.sprite = _catalog.seatFrame9Slice;
                _frameImage.type = Image.Type.Sliced;
                _frameImage.color = Color.white;
            }
            if (_reticleImage != null && _catalog != null && _catalog.targetReticleRing != null)
            {
                _reticleImage.sprite = _catalog.targetReticleRing;
            }

            ApplySkillStampSprite();
            if (_skillStampText != null && _serifFont != null)
            {
                _skillStampText.font = _serifFont;
            }

            ConfigureHollowBorderSprite(_turnActiveBorder, _turnActiveFallbackEdges, TurnActiveBorderColor);
            ConfigureHollowBorderSprite(_validTargetBorder, _validTargetFallbackEdges, ValidTargetBorderColor);
        }

        private void ApplySkillStampSprite()
        {
            if (_skillStampBg == null) return;
            Sprite plaque = _catalog != null ? _catalog.chipPlaque9Slice : null;
            if (plaque != null)
            {
                _skillStampBg.sprite = plaque;
                _skillStampBg.type = Image.Type.Sliced;
                _skillStampBg.pixelsPerUnitMultiplier = 2.4f;
                _skillStampBg.color = new Color(0.92f, 0.90f, 0.88f, 0.97f);
            }
            else
            {
                _skillStampBg.sprite = null;
                _skillStampBg.type = Image.Type.Simple;
                _skillStampBg.color = CuuChauPalette.ObsidianPlate;
            }
        }

        private static string SanitizeSkillStampText(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;

            bool needsSanitize = false;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (char.IsSurrogate(c) || c == '\u2026' || c == '\u2192' || c == '\u2190' ||
                    c == '\u24D8' || c == '\u2605' || c == '\u2606' || (c >= '\u2660' && c <= '\u2667'))
                {
                    needsSanitize = true;
                    break;
                }
            }

            if (!needsSanitize) return raw.Trim();

            var sb = new StringBuilder(raw.Length + 2);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (char.IsSurrogate(c)) continue;
                switch (c)
                {
                    case '\u2026':
                        sb.Append("...");
                        break;
                    case '\u2192':
                    case '\u2190':
                        sb.Append("->");
                        break;
                    case '\u2605':
                    case '\u2606':
                        sb.Append('•');
                        break;
                    case '\u24D8':
                    case '\u2660':
                    case '\u2663':
                    case '\u2665':
                    case '\u2666':
                        break;
                    default:
                        sb.Append(c);
                        break;
                }
            }
            return sb.ToString().Trim();
        }

        private void CreateHollowBorderOverlay(
            string name,
            Color color,
            float outset,
            out GameObject rootObj,
            out Image slicedImg,
            List<Image> fallbackEdges)
        {
            rootObj = new GameObject(name, typeof(RectTransform), typeof(Image));
            rootObj.transform.SetParent(_rootRect, false);
            var rt = rootObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(outset, outset);
            rt.offsetMax = new Vector2(-outset, -outset);

            slicedImg = rootObj.GetComponent<Image>();
            slicedImg.raycastTarget = false;
            slicedImg.fillCenter = false;

            fallbackEdges.Clear();
            fallbackEdges.Add(CreateEdgeBar("TopEdge", rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 3f)));
            fallbackEdges.Add(CreateEdgeBar("BottomEdge", rt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 3f)));
            fallbackEdges.Add(CreateEdgeBar("LeftEdge", rt, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(3f, 0f)));
            fallbackEdges.Add(CreateEdgeBar("RightEdge", rt, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(3f, 0f)));

            ConfigureHollowBorderSprite(slicedImg, fallbackEdges, color);
        }

        private void ConfigureHollowBorderSprite(Image slicedImg, List<Image> fallbackEdges, Color color)
        {
            if (slicedImg == null) return;

            Sprite hollowSprite = _catalog != null
                ? (_catalog.seatHighlightHollow9Slice != null ? _catalog.seatHighlightHollow9Slice : _catalog.seatFrame9Slice)
                : null;

            if (hollowSprite != null)
            {
                slicedImg.sprite = hollowSprite;
                slicedImg.type = Image.Type.Sliced;
                slicedImg.fillCenter = false;
                slicedImg.pixelsPerUnitMultiplier = 2.2f;
                slicedImg.color = color;
                for (int i = 0; i < fallbackEdges.Count; i++)
                {
                    if (fallbackEdges[i] != null) fallbackEdges[i].enabled = false;
                }
            }
            else
            {
                slicedImg.sprite = null;
                slicedImg.color = Color.clear;
                for (int i = 0; i < fallbackEdges.Count; i++)
                {
                    if (fallbackEdges[i] != null)
                    {
                        fallbackEdges[i].enabled = true;
                        fallbackEdges[i].color = color;
                    }
                }
            }
        }

        private static void ApplyHollowBorderColor(Image slicedImg, List<Image> fallbackEdges, Color color)
        {
            if (slicedImg != null && slicedImg.sprite != null)
            {
                slicedImg.fillCenter = false;
                slicedImg.color = color;
                return;
            }
            for (int i = 0; i < fallbackEdges.Count; i++)
            {
                if (fallbackEdges[i] != null) fallbackEdges[i].color = color;
            }
        }

        private static Image CreateEdgeBar(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = sizeDelta;
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private static string BuildTableIdentityBreakdownVi(int totalSeats, int aliveSeats, int unrevealedAlive)
        {
            string dist = totalSeats switch
            {
                4 => "1 Chủ Công · 0 Hộ Pháp · 2 Nghĩa Quân · 1 Ám Ảnh",
                5 => "1 Chủ Công · 1 Hộ Pháp · 2 Nghĩa Quân · 1 Ám Ảnh",
                6 => "1 Chủ Công · 1 Hộ Pháp · 3 Nghĩa Quân · 1 Ám Ảnh",
                7 => "1 Chủ Công · 2 Hộ Pháp · 3 Nghĩa Quân · 1 Ám Ảnh",
                _ => "1 Chủ Công · 2 Hộ Pháp · 3 Nghĩa Quân · 2 Ám Ảnh",
            };
            return $"• Cơ cấu {totalSeats} ghế: {dist}.\n• Hiện còn sống: {aliveSeats}/{totalSeats} (Ẩn danh: {unrevealedAlive}).";
        }

        private static string MapVietnameseIdentityToCode(string labelVi)
        {
            if (string.IsNullOrWhiteSpace(labelVi)) return "UNKNOWN";
            return labelVi.Trim() switch
            {
                "Chủ Công" or "Minh Chủ" => "LORD",
                "Hộ Pháp" => "LOYALIST",
                "Nghĩa Quân" => "REBEL",
                "Ám Ảnh" => "SPY",
                _ => "UNKNOWN",
            };
        }

        private static string ResolveIdentityLabel(string identity, bool isRevealed)
        {
            if (string.IsNullOrWhiteSpace(identity)) return "Ẩn";
            return identity.Trim().ToUpperInvariant() switch
            {
                "LORD" => "Chủ Công",
                "LOYALIST" => "Hộ Pháp",
                "REBEL" => "Nghĩa Quân",
                "SPY" => "Ám Ảnh",
                "UNKNOWN" => "Ẩn",
                _ => identity,
            };
        }

        private static string ResolveHeroDisplayName(string heroId, string fallbackDisplayName)
        {
            HeroLoreInfo lore = CuuChauLoreLookup.GetHeroInfo(heroId);
            if (!string.IsNullOrEmpty(lore.NameVi) && lore.SkillNameVi != "Chưa rõ")
            {
                return lore.NameVi;
            }
            return string.IsNullOrEmpty(fallbackDisplayName) ? heroId : fallbackDisplayName;
        }

        private static string ResolveHeroFaction(string heroId)
        {
            HeroLoreInfo lore = CuuChauLoreLookup.GetHeroInfo(heroId);
            return string.IsNullOrEmpty(lore.FactionCode) ? "U_MINH" : lore.FactionCode;
        }

        private static string BuildMonogram(string heroNameVi)
        {
            if (string.IsNullOrWhiteSpace(heroNameVi)) return "CC";
            string[] parts = heroNameVi.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[parts.Length - 1][0])}";
            }
            return heroNameVi.Substring(0, Mathf.Min(2, heroNameVi.Length)).ToUpperInvariant();
        }

        private static void StretchFull(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
