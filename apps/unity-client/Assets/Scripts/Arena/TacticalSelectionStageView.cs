using System;
using System.Collections.Generic;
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
    /// Khay Chọn Bài Giữa Bàn (U8 Tactical Selection Stage — Phương án 1: Huyền Mộc Đồng Cổ).
    /// Neo chính xác tại (0, -44) kích thước (700x244) trên Canvas 1920x1080 (Match=0.5),
    /// nằm gọn giữa FuseTimerBar phía trên và ArcFanHandLayout phía dưới (an toàn 100% ở 1080p, 720p, 960x600 8P),
    /// giữ nguyên quạt bài trên tay người chơi trong mọi pha: Thiên Bảo, Tinh Bàn Đạo, Di Sách Quyết,
    /// Thám Nang / Phá Trận / Băng Phách / Chuyển Hoa, Xáo Bài Úp và Ly Tâm Ấn.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class TacticalSelectionStageView : MonoBehaviour
    {
        public static readonly Vector2 DefaultAnchoredPos = new(0f, -44f);
        public static readonly Vector2 DefaultStageSize = new(700f, 244f);
        private static readonly Vector2 BaseCardTileSize = new(104f, 148f);
        private static readonly Vector2 BaseSuitPlaqueSize = new(148f, 136f);

        private static readonly Color HeaderTitleIvory = new Color32(0xFA, 0xF0, 0xDC, 0xFF);      // #FAF0DC
        private static readonly Color HeaderSubtitleGold = new Color32(0xE8, 0xC4, 0x76, 0xFF);    // #E8C476
        private static readonly Color InnerChamberColor = new(0.055f, 0.043f, 0.035f, 0.62f);
        private static readonly Color HeaderStripColor = new(0.075f, 0.058f, 0.046f, 0.90f);
        private static readonly Color ArtBackdropColor = new(0.06f, 0.05f, 0.045f, 1f);

        private static readonly Color GuanXingTopBg = new Color32(0x4A, 0x35, 0x14, 0xF8);         // #4A3514
        private static readonly Color GuanXingTopText = new Color32(0xFA, 0xF0, 0xDC, 0xFF);       // #FAF0DC
        private static readonly Color GuanXingBottomBg = new Color32(0x1E, 0x24, 0x2B, 0xF8);      // #1E242B
        private static readonly Color GuanXingBottomBorder = new Color32(0x64, 0x74, 0x8B, 0xD8);
        private static readonly Color GuanXingBottomText = new Color32(0xCB, 0xD5, 0xE1, 0xFF);    // #CBD5E1

        private static readonly Color YiJiAllyBg = new Color32(0x12, 0x38, 0x2C, 0xF8);
        private static readonly Color YiJiKeepBg = new Color32(0x26, 0x1C, 0x14, 0xF5);
        private static readonly Color SelectedGoldGlow = new(0.98f, 0.82f, 0.36f, 0.96f);
        private static readonly Color HoverGoldGlow = new(0.92f, 0.74f, 0.32f, 0.56f);
        private static readonly Color DimmedCardTint = new(0.84f, 0.85f, 0.88f, 1f);
        private static readonly Color SpectatorCardTint = new(0.94f, 0.91f, 0.86f, 1f);

        private static readonly (string Code, string TitleVi, string SubVi)[] SuitDefinitions =
        {
            ("HEART", "Chất Cơ · Đỏ", "Màu Đỏ"),
            ("DIAMOND", "Chất Rô · Đỏ", "Màu Đỏ"),
            ("SPADE", "Chất Bích · Đen", "Màu Đen"),
            ("CLUB", "Chất Chuồn · Đen", "Màu Đen"),
        };

        private sealed class TilePointerRelay : MonoBehaviour,
            IPointerEnterHandler,
            IPointerExitHandler,
            IPointerClickHandler
        {
            public Action OnEntered;
            public Action OnExited;
            public Action<int> OnClickedWithCount;

            public void OnPointerEnter(PointerEventData eventData) => OnEntered?.Invoke();
            public void OnPointerExit(PointerEventData eventData) => OnExited?.Invoke();

            public void OnPointerClick(PointerEventData eventData)
            {
                if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
                {
                    return;
                }
                OnClickedWithCount?.Invoke(eventData != null ? eventData.clickCount : 1);
            }
        }

        private sealed class CardTileSlot
        {
            public GameObject Root;
            public RectTransform Rect;
            public CanvasGroup TileCanvasGroup;
            public TactilePressFeedback PressFeedback;
            public Image SelectionGlow;

            public GameObject FaceUpRoot;
            public Image CardFrame;
            public Image ArtImage;
            public TextMeshProUGUI RankText;
            public Image SuitIcon;
            public TextMeshProUGUI TitleText;
            public Image BottomTagBorder;
            public Image BottomTagBg;
            public TextMeshProUGUI BottomTagText;

            public GameObject FaceDownRoot;
            public Image CardBackImage;
            public TextMeshProUGUI FaceDownSealText;
            public Image FaceDownTagBorder;
            public Image FaceDownTagBg;
            public TextMeshProUGUI FaceDownTagText;

            public CardInstanceDto BoundTooltipCard;
            public Action<int> ClickCallback;
            public Vector2 RestPos;
            public float BaseScale = 1f;
            public bool IsSelected;
            public bool IsHovered;
            public bool IsInteractable;
            public bool StaggerActive;
            public float StaggerDelay;
            public float StaggerElapsed;
            public Vector2 PosVelocity;
            public float ScaleVelocity;
        }

        private sealed class SuitPlaqueSlot
        {
            public string SuitCode;
            public GameObject Root;
            public RectTransform Rect;
            public CanvasGroup PlaqueCanvasGroup;
            public TactilePressFeedback PressFeedback;
            public Image SelectionGlow;
            public Image PlaqueBg;
            public Image SuitIcon;
            public TextMeshProUGUI TitleText;
            public TextMeshProUGUI SubText;
            public Vector2 RestPos;
            public bool IsSelected;
            public bool IsHovered;
            public bool StaggerActive;
            public float StaggerDelay;
            public float StaggerElapsed;
            public Vector2 PosVelocity;
            public float ScaleVelocity;
        }

        private const float TileStaggerAnimDurationSec = 0.175f;

        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private bool _built;
        private bool _reducedMotion;

        private RectTransform _rootRect;
        private CanvasGroup _rootCanvasGroup;
        private Image _outerFrameImage;

        private RectTransform _titleRect;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _subtitleText;

        private Button _headerSecondaryBtn;
        private Image _headerSecondaryBg;
        private TextMeshProUGUI _headerSecondaryLabel;
        private TactilePressFeedback _headerSecondaryPress;

        private Button _headerPrimaryBtn;
        private Image _headerPrimaryBg;
        private TextMeshProUGUI _headerPrimaryLabel;
        private TactilePressFeedback _headerPrimaryPress;

        private RectTransform _contentChamberRect;
        private TextMeshProUGUI _emptyStateText;

        private Button _centerStealReadyBtn;
        private Image _centerStealReadyBg;
        private TextMeshProUGUI _centerStealReadyLabel;
        private TactilePressFeedback _centerStealReadyPress;

        private readonly List<CardTileSlot> _cardTiles = new(8);
        private readonly SuitPlaqueSlot[] _suitPlaques = new SuitPlaqueSlot[4];

        private SilkScrollTooltipView _cachedTooltip;
        private bool _showingStageTooltip;
        private bool _stageIntroActive;
        private float _stageIntroElapsed;
        private bool _openedThisCall;
        private int _bindTileOrdinal;

        public bool IsVisible => gameObject.activeSelf;

        public event Action<string> OnCardTileClicked;
        public event Action<string, int, string> OnZoneTileClicked;
        public event Action<string> OnSuitTileClicked;
        public event Action OnStagePrimaryConfirmClicked;
        public event Action OnStageSecondaryActionClicked;

        public void InitializeStage(
            VisualCatalogSO catalog,
            TMP_FontAsset serifFont,
            TMP_FontAsset sansFont,
            TMP_FontAsset monoFont)
        {
            if (catalog != null) _catalog = catalog;
            if (serifFont != null) _serifFont = serifFont;
            if (sansFont != null) _sansFont = sansFont;
            if (monoFont != null) _monoFont = monoFont;

            EnsureStageBuilt();
            ApplyCatalogAndFontAssets();
        }

        public void SetReducedMotion(bool reduced)
        {
            _reducedMotion = reduced;
            _headerSecondaryPress?.SetReducedMotion(reduced);
            _headerPrimaryPress?.SetReducedMotion(reduced);
            _centerStealReadyPress?.SetReducedMotion(reduced);

            for (int i = 0; i < _cardTiles.Count; i++)
            {
                _cardTiles[i]?.PressFeedback?.SetReducedMotion(reduced);
            }
            for (int i = 0; i < _suitPlaques.Length; i++)
            {
                _suitPlaques[i]?.PressFeedback?.SetReducedMotion(reduced);
            }

            if (_reducedMotion)
            {
                SnapAllTileTransformsImmediate();
            }
        }

        public void Hide()
        {
            HideStageTooltip();
            ClearTileHoverStates();
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            HideStageTooltip();
            ClearTileHoverStates();
        }

        private void Update()
        {
            if (!Application.isPlaying || !_built)
            {
                return;
            }

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0001f, 0.05f);

            if (!_reducedMotion && _stageIntroActive)
            {
                _stageIntroElapsed += dt;
                float u = Mathf.Clamp01(_stageIntroElapsed / CuuChauMotionTokens.PanelDrawerDurationSec);
                float eased = CuuChauMotionTokens.EaseDrawer(u);
                float scale = Mathf.Lerp(0.95f, 1f, eased);
                _rootRect.localScale = new Vector3(scale, scale, 1f);
                if (_rootCanvasGroup != null)
                {
                    _rootCanvasGroup.alpha = eased;
                }
                if (u >= 1f)
                {
                    _stageIntroActive = false;
                }
            }

            for (int i = 0; i < _cardTiles.Count; i++)
            {
                CardTileSlot slot = _cardTiles[i];
                if (slot == null || !slot.Root.activeSelf) continue;

                float staggerMul = 1f;
                if (!_reducedMotion && slot.StaggerActive)
                {
                    slot.StaggerElapsed += dt;
                    if (slot.StaggerElapsed <= slot.StaggerDelay)
                    {
                        staggerMul = 0.94f;
                        if (slot.TileCanvasGroup != null) slot.TileCanvasGroup.alpha = 0f;
                    }
                    else
                    {
                        float su = Mathf.Clamp01((slot.StaggerElapsed - slot.StaggerDelay) / TileStaggerAnimDurationSec);
                        float se = CuuChauMotionTokens.EaseOutStrong(su);
                        staggerMul = Mathf.Lerp(0.94f, 1.0f, se);
                        if (slot.TileCanvasGroup != null) slot.TileCanvasGroup.alpha = se;
                        if (su >= 1f)
                        {
                            slot.StaggerActive = false;
                            if (slot.TileCanvasGroup != null) slot.TileCanvasGroup.alpha = 1f;
                        }
                    }
                }

                float liftY = (!_reducedMotion && slot.IsInteractable && (slot.IsHovered || slot.IsSelected))
                    ? (slot.IsHovered ? 5f : 3f)
                    : 0f;
                Vector2 desiredPos = slot.RestPos + new Vector2(0f, liftY);
                float hoverMul = (!_reducedMotion && slot.IsInteractable && slot.IsHovered) ? 1.045f : 1f;
                float pressMul = (!_reducedMotion && slot.PressFeedback != null) ? slot.PressFeedback.CurrentScale : 1f;
                slot.PressFeedback?.ConsumeJustSettled();
                float desiredScale = slot.BaseScale * staggerMul * hoverMul * pressMul;

                if (_reducedMotion)
                {
                    slot.Rect.anchoredPosition = desiredPos;
                    slot.Rect.localScale = new Vector3(slot.BaseScale, slot.BaseScale, 1f);
                    if (slot.TileCanvasGroup != null) slot.TileCanvasGroup.alpha = 1f;
                }
                else if (slot.StaggerActive)
                {
                    Vector2 nextPos = Vector2.SmoothDamp(slot.Rect.anchoredPosition, desiredPos, ref slot.PosVelocity, 0.045f, Mathf.Infinity, dt);
                    slot.Rect.anchoredPosition = nextPos;
                    slot.Rect.localScale = new Vector3(desiredScale, desiredScale, 1f);
                }
                else
                {
                    if ((slot.Rect.anchoredPosition - desiredPos).sqrMagnitude > 0.0001f ||
                        Mathf.Abs(slot.Rect.localScale.x - desiredScale) > 0.0001f)
                    {
                        Vector2 nextPos = Vector2.SmoothDamp(slot.Rect.anchoredPosition, desiredPos, ref slot.PosVelocity, 0.045f, Mathf.Infinity, dt);
                        float nextScale = Mathf.SmoothDamp(slot.Rect.localScale.x, desiredScale, ref slot.ScaleVelocity, 0.042f, Mathf.Infinity, dt);
                        slot.Rect.anchoredPosition = nextPos;
                        slot.Rect.localScale = new Vector3(nextScale, nextScale, 1f);
                    }
                }
            }

            for (int i = 0; i < _suitPlaques.Length; i++)
            {
                SuitPlaqueSlot plaque = _suitPlaques[i];
                if (plaque == null || !plaque.Root.activeSelf) continue;

                float staggerMul = 1f;
                if (!_reducedMotion && plaque.StaggerActive)
                {
                    plaque.StaggerElapsed += dt;
                    if (plaque.StaggerElapsed <= plaque.StaggerDelay)
                    {
                        staggerMul = 0.94f;
                        if (plaque.PlaqueCanvasGroup != null) plaque.PlaqueCanvasGroup.alpha = 0f;
                    }
                    else
                    {
                        float su = Mathf.Clamp01((plaque.StaggerElapsed - plaque.StaggerDelay) / TileStaggerAnimDurationSec);
                        float se = CuuChauMotionTokens.EaseOutStrong(su);
                        staggerMul = Mathf.Lerp(0.94f, 1.0f, se);
                        if (plaque.PlaqueCanvasGroup != null) plaque.PlaqueCanvasGroup.alpha = se;
                        if (su >= 1f)
                        {
                            plaque.StaggerActive = false;
                            if (plaque.PlaqueCanvasGroup != null) plaque.PlaqueCanvasGroup.alpha = 1f;
                        }
                    }
                }

                float liftY = (!_reducedMotion && (plaque.IsHovered || plaque.IsSelected))
                    ? (plaque.IsHovered ? 4.5f : 2.5f)
                    : 0f;
                Vector2 desiredPos = plaque.RestPos + new Vector2(0f, liftY);
                float hoverMul = (!_reducedMotion && plaque.IsHovered) ? 1.035f : 1f;
                float pressMul = (!_reducedMotion && plaque.PressFeedback != null) ? plaque.PressFeedback.CurrentScale : 1f;
                plaque.PressFeedback?.ConsumeJustSettled();
                float desiredScale = staggerMul * hoverMul * pressMul;

                if (_reducedMotion)
                {
                    plaque.Rect.anchoredPosition = desiredPos;
                    plaque.Rect.localScale = Vector3.one;
                    if (plaque.PlaqueCanvasGroup != null) plaque.PlaqueCanvasGroup.alpha = 1f;
                }
                else if (plaque.StaggerActive)
                {
                    Vector2 nextPos = Vector2.SmoothDamp(plaque.Rect.anchoredPosition, desiredPos, ref plaque.PosVelocity, 0.045f, Mathf.Infinity, dt);
                    plaque.Rect.anchoredPosition = nextPos;
                    plaque.Rect.localScale = new Vector3(desiredScale, desiredScale, 1f);
                }
                else
                {
                    if ((plaque.Rect.anchoredPosition - desiredPos).sqrMagnitude > 0.0001f ||
                        Mathf.Abs(plaque.Rect.localScale.x - desiredScale) > 0.0001f)
                    {
                        Vector2 nextPos = Vector2.SmoothDamp(plaque.Rect.anchoredPosition, desiredPos, ref plaque.PosVelocity, 0.045f, Mathf.Infinity, dt);
                        float nextScale = Mathf.SmoothDamp(plaque.Rect.localScale.x, desiredScale, ref plaque.ScaleVelocity, 0.042f, Mathf.Infinity, dt);
                        plaque.Rect.anchoredPosition = nextPos;
                        plaque.Rect.localScale = new Vector3(nextScale, nextScale, 1f);
                    }
                }
            }
        }

        public void ShowHarvestPool(
            IReadOnlyList<CardInstanceDto> pool,
            bool isMyPick,
            string selectedCardId,
            string actorHeroName)
        {
            string safeActor = string.IsNullOrWhiteSpace(actorHeroName) ? "Hiệp khách" : actorHeroName.Trim();
            string subtitle = isMyPick
                ? "Bấm chọn 1 lá bài trên bàn để thu nhận (bấm đúp hoặc bấm Xác Nhận)"
                : $"Đang chờ {safeActor} chọn 1 lá từ Mở Kho Chia Bài...";

            PrepareStageShell("MỞ KHO CHIA BÀI", subtitle);

            bool hasSelected = !string.IsNullOrEmpty(selectedCardId);
            ConfigureHeaderButtons(
                showSecondary: false,
                secondaryLabel: string.Empty,
                secondaryInteractable: false,
                showPrimary: isMyPick,
                primaryLabel: "Xác Nhận Thu Bài",
                primaryInteractable: isMyPick && hasSelected);

            int count = pool != null ? pool.Count : 0;
            if (count == 0)
            {
                ShowEmptyChamberMessage("Chưa có lá bài Thiên Bảo nào trên bàn.");
                return;
            }

            ComputeCardRowLayout(count, -28f, out float tileScale, out float spacing, out float startX);
            EnsureCardTilePool(count);

            for (int i = 0; i < _cardTiles.Count; i++)
            {
                CardTileSlot slot = _cardTiles[i];
                if (i >= count || pool[i] == null)
                {
                    DeactivateCardTile(slot);
                    continue;
                }

                CardInstanceDto card = pool[i];
                bool selected = !string.IsNullOrEmpty(selectedCardId) &&
                                string.Equals(card.Id, selectedCardId, StringComparison.Ordinal);

                (CardCategoryTone tone, _) = CuuChauPalette.ResolveCardHeaderTag(card.CardKey);
                CardCategoryVisualTheme catTheme = CuuChauPalette.GetCardCategoryTheme(tone);
                string tagLabel = selected ? "Đang Chọn" : ResolveShortCategoryLabel(card.CardKey);
                Color tagBg = selected ? GuanXingTopBg : catTheme.PillBgColor;
                Color tagBorder = selected ? CuuChauPalette.AntiqueBronze : catTheme.PillBorderColor;
                Color tagText = selected ? GuanXingTopText : catTheme.PillTextColor;

                float x = startX + i * (BaseCardTileSize.x * tileScale + spacing);
                string capturedId = card.Id ?? string.Empty;

                BindFaceUpCardTile(
                    slot,
                    card,
                    new Vector2(x, -28f),
                    tileScale,
                    isInteractable: isMyPick,
                    isSelected: selected,
                    frameTint: isMyPick ? Color.white : SpectatorCardTint,
                    tagLabel: tagLabel,
                    tagBgColor: tagBg,
                    tagBorderColor: tagBorder,
                    tagTextColor: tagText,
                    onClick: clickCount =>
                    {
                        if (!isMyPick || string.IsNullOrEmpty(capturedId)) return;
                        OnCardTileClicked?.Invoke(capturedId);
                    });
            }
        }

        public void ShowGuanXing(
            IReadOnlyList<CardInstanceDto> cards,
            ICollection<string> bottomCardIds)
        {
            PrepareStageShell(
                "TINH BÀN ĐẠO · XẾP ĐỈNH & ĐÁY BÀI RÚT",
                "Bấm vào lá bài để chuyển giữa [Đỉnh Rút] (vàng) và [Đáy Rút] (xám) · Bài trên tay bạn vẫn giữ nguyên bên dưới");

            int count = cards != null ? cards.Count : 0;
            int bottomCount = 0;
            if (cards != null && bottomCardIds != null)
            {
                for (int i = 0; i < count; i++)
                {
                    if (cards[i] != null && !string.IsNullOrEmpty(cards[i].Id) && bottomCardIds.Contains(cards[i].Id))
                    {
                        bottomCount++;
                    }
                }
            }

            ConfigureHeaderButtons(
                showSecondary: true,
                secondaryLabel: "Đặt Tất Cả Lên Đỉnh",
                secondaryInteractable: bottomCount > 0,
                showPrimary: true,
                primaryLabel: "Xác Nhận Xếp Bài",
                primaryInteractable: count > 0);

            if (count == 0)
            {
                ShowEmptyChamberMessage("Không có lá bài nào trong chồng bài rút để xếp.");
                return;
            }

            ComputeCardRowLayout(count, -28f, out float tileScale, out float spacing, out float startX);
            EnsureCardTilePool(count);

            int topOrdinal = 0;
            int bottomOrdinal = 0;

            for (int i = 0; i < _cardTiles.Count; i++)
            {
                CardTileSlot slot = _cardTiles[i];
                if (i >= count || cards[i] == null)
                {
                    DeactivateCardTile(slot);
                    continue;
                }

                CardInstanceDto card = cards[i];
                bool isBottom = bottomCardIds != null &&
                                !string.IsNullOrEmpty(card.Id) &&
                                bottomCardIds.Contains(card.Id);

                string badgeLabel;
                Color badgeBg;
                Color badgeBorder;
                Color badgeText;

                if (isBottom)
                {
                    bottomOrdinal++;
                    badgeLabel = $"Đáy #{bottomOrdinal}";
                    badgeBg = GuanXingBottomBg;
                    badgeBorder = GuanXingBottomBorder;
                    badgeText = GuanXingBottomText;
                }
                else
                {
                    topOrdinal++;
                    badgeLabel = $"Đỉnh #{topOrdinal}";
                    badgeBg = GuanXingTopBg;
                    badgeBorder = CuuChauPalette.AntiqueBronze;
                    badgeText = GuanXingTopText;
                }

                float x = startX + i * (BaseCardTileSize.x * tileScale + spacing);
                string capturedId = card.Id ?? string.Empty;

                BindFaceUpCardTile(
                    slot,
                    card,
                    new Vector2(x, -28f),
                    tileScale,
                    isInteractable: true,
                    isSelected: !isBottom,
                    frameTint: isBottom ? DimmedCardTint : Color.white,
                    tagLabel: badgeLabel,
                    tagBgColor: badgeBg,
                    tagBorderColor: badgeBorder,
                    tagTextColor: badgeText,
                    onClick: _ =>
                    {
                        if (string.IsNullOrEmpty(capturedId)) return;
                        OnCardTileClicked?.Invoke(capturedId);
                    });
            }
        }

        public void ShowYiJi(
            IReadOnlyList<CardInstanceDto> cards,
            ICollection<string> selectedForAllyIds,
            string targetHeroName,
            bool hasAllyTarget)
        {
            int count = cards != null ? cards.Count : 0;
            int allyCount = 0;
            if (cards != null && selectedForAllyIds != null)
            {
                for (int i = 0; i < count; i++)
                {
                    if (cards[i] != null && !string.IsNullOrEmpty(cards[i].Id) && selectedForAllyIds.Contains(cards[i].Id))
                    {
                        allyCount++;
                    }
                }
            }

            string safeTarget = string.IsNullOrWhiteSpace(targetHeroName) ? "đồng đội" : targetHeroName.Trim();
            string subtitle = hasAllyTarget
                ? $"Giao {allyCount} lá cho {safeTarget} · Bấm bài để đổi [Giao Đồng Đội] / [Giữ Lại] hoặc chọn ghế khác"
                : "Bấm vào lá bài để đánh dấu [Giao Đồng Đội] / [Giữ Lại], rồi bấm chọn ghế đồng đội trên bàn";

            PrepareStageShell("DI SÁCH QUYẾT · PHÂN PHỐI BÀI", subtitle);

            string primaryText = (hasAllyTarget && allyCount > 0)
                ? $"Giao Bài ({allyCount} Lá)"
                : "Xác Nhận Phân Phối";

            ConfigureHeaderButtons(
                showSecondary: hasAllyTarget,
                secondaryLabel: "Giữ Tất Cả Cho Mình",
                secondaryInteractable: hasAllyTarget,
                showPrimary: true,
                primaryLabel: primaryText,
                primaryInteractable: count > 0);

            if (count == 0)
            {
                ShowEmptyChamberMessage("Không có lá bài Di Sách Quyết để phân phối.");
                return;
            }

            ComputeCardRowLayout(count, -28f, out float tileScale, out float spacing, out float startX);
            EnsureCardTilePool(count);

            for (int i = 0; i < _cardTiles.Count; i++)
            {
                CardTileSlot slot = _cardTiles[i];
                if (i >= count || cards[i] == null)
                {
                    DeactivateCardTile(slot);
                    continue;
                }

                CardInstanceDto card = cards[i];
                bool giveToAlly = selectedForAllyIds != null &&
                                  !string.IsNullOrEmpty(card.Id) &&
                                  selectedForAllyIds.Contains(card.Id);

                string badgeLabel = giveToAlly ? "Giao Đồng Đội" : "Giữ Lại";
                Color badgeBg = giveToAlly ? YiJiAllyBg : YiJiKeepBg;
                Color badgeBorder = giveToAlly
                    ? CuuChauPalette.FactionThanhVan.EmblemColor
                    : CuuChauPalette.AntiqueBronzeMuted;
                Color badgeText = giveToAlly ? GuanXingTopText : CuuChauPalette.GoldIvoryText;

                float x = startX + i * (BaseCardTileSize.x * tileScale + spacing);
                string capturedId = card.Id ?? string.Empty;

                BindFaceUpCardTile(
                    slot,
                    card,
                    new Vector2(x, -28f),
                    tileScale,
                    isInteractable: true,
                    isSelected: giveToAlly,
                    frameTint: Color.white,
                    tagLabel: badgeLabel,
                    tagBgColor: badgeBg,
                    tagBorderColor: badgeBorder,
                    tagTextColor: badgeText,
                    onClick: _ =>
                    {
                        if (string.IsNullOrEmpty(capturedId)) return;
                        OnCardTileClicked?.Invoke(capturedId);
                    });
            }
        }

        public void ShowTargetZonePicker(
            string headerTitleVi,
            string targetHeroName,
            PublicPlayerViewDto targetPlayer,
            bool allowDelayed,
            bool isStealing,
            string selectedZone,
            int selectedHandIndex,
            string selectedDelayedId,
            bool allowSkip,
            string skipLabelVi)
        {
            string safeHero = string.IsNullOrWhiteSpace(targetHeroName)
                ? (targetPlayer != null && !string.IsNullOrWhiteSpace(targetPlayer.DisplayName)
                    ? targetPlayer.DisplayName.Trim()
                    : "Đối thủ")
                : targetHeroName.Trim();

            string resolvedTitle = !string.IsNullOrWhiteSpace(headerTitleVi)
                ? headerTitleVi.Trim()
                : (isStealing ? $"LẤY BÀI GẦN · {safeHero}" : $"CHỌN BÀI MỤC TIÊU · {safeHero}");

            string subtitle = isStealing
                ? $"Bấm chọn 1 lá bài úp hoặc trang bị của {safeHero} để thu nhận:"
                : $"Bấm chọn 1 lá bài hoặc trang bị của {safeHero} để xử lý:";

            PrepareStageShell(resolvedTitle, subtitle);

            string resolvedSkip = !string.IsNullOrWhiteSpace(skipLabelVi)
                ? skipLabelVi.Trim()
                : "Không Hủy / Bỏ Qua";
            bool hasSelection = !string.IsNullOrWhiteSpace(selectedZone);

            ConfigureHeaderButtons(
                showSecondary: allowSkip,
                secondaryLabel: resolvedSkip,
                secondaryInteractable: allowSkip,
                showPrimary: hasSelection,
                primaryLabel: "Xác Nhận Chọn",
                primaryInteractable: hasSelection);

            if (targetPlayer == null)
            {
                ShowEmptyChamberMessage("Mục tiêu không có lá bài nào hợp lệ.");
                return;
            }

            var faceUpEntries = new List<(string Zone, string DelayedId, string TagLabel, CardInstanceDto Card)>(7);
            PlayerEquipmentsDto eq = targetPlayer.Equipments;
            if (eq != null)
            {
                if (HasValidCard(eq.Weapon))
                {
                    faceUpEntries.Add(("WEAPON", string.Empty, "[Vũ Khí]", eq.Weapon));
                }
                if (HasValidCard(eq.Armor))
                {
                    faceUpEntries.Add(("ARMOR", string.Empty, "[Giáp]", eq.Armor));
                }
                if (HasValidCard(eq.PlusOneHorse))
                {
                    faceUpEntries.Add(("PLUS_ONE_HORSE", string.Empty, "[+1]", eq.PlusOneHorse));
                }
                if (HasValidCard(eq.MinusOneHorse))
                {
                    faceUpEntries.Add(("MINUS_ONE_HORSE", string.Empty, "[-1]", eq.MinusOneHorse));
                }
            }

            if (allowDelayed && targetPlayer.DelayedScrolls != null)
            {
                for (int i = 0; i < targetPlayer.DelayedScrolls.Count; i++)
                {
                    CardInstanceDto d = targetPlayer.DelayedScrolls[i];
                    if (HasValidCard(d))
                    {
                        faceUpEntries.Add(("DELAYED", d.Id ?? string.Empty, "[Bùa Chờ]", d));
                    }
                }
            }

            int totalHand = Mathf.Max(0, targetPlayer.HandCount);
            int maxHandSlots = Mathf.Clamp(8 - faceUpEntries.Count, 1, 8);
            int displayedHandSlots = totalHand <= 0 ? 0 : Mathf.Min(totalHand, maxHandSlots);
            int totalTiles = displayedHandSlots + faceUpEntries.Count;

            if (totalTiles == 0)
            {
                ShowEmptyChamberMessage($"{safeHero} hiện không có bài trên tay hay trang bị nào.");
                return;
            }

            ComputeCardRowLayout(totalTiles, -28f, out float tileScale, out float spacing, out float startX);
            EnsureCardTilePool(totalTiles);

            bool handZoneSelected = string.Equals(selectedZone, "HAND", StringComparison.OrdinalIgnoreCase);
            int normalizedSelectedHandSlot = displayedHandSlots > 0
                ? Mathf.Clamp(selectedHandIndex < 0 ? 0 : selectedHandIndex, 0, displayedHandSlots - 1)
                : -1;

            int cursor = 0;
            for (int h = 0; h < displayedHandSlots; h++)
            {
                CardTileSlot slot = _cardTiles[cursor];
                bool isCollapsedLast = (h == displayedHandSlots - 1) && (totalHand > displayedHandSlots);
                string tagText = displayedHandSlots == 1 && totalHand > 1
                    ? $"Bài Tay ({totalHand})"
                    : (isCollapsedLast ? $"Lá Úp #{h + 1}..#{totalHand}" : $"Lá Úp #{h + 1}");

                bool isSlotSelected = handZoneSelected && (normalizedSelectedHandSlot == h);
                int capturedHandIdx = (isCollapsedLast && selectedHandIndex >= h && selectedHandIndex < totalHand)
                    ? selectedHandIndex
                    : h;

                float x = startX + cursor * (BaseCardTileSize.x * tileScale + spacing);
                BindFaceDownCardTile(
                    slot,
                    new Vector2(x, -28f),
                    tileScale,
                    sealText: "ẨN BÀI",
                    tagText: tagText,
                    isInteractable: true,
                    isSelected: isSlotSelected,
                    onClick: _ => OnZoneTileClicked?.Invoke("HAND", capturedHandIdx, string.Empty));
                cursor++;
            }

            for (int e = 0; e < faceUpEntries.Count; e++)
            {
                var entry = faceUpEntries[e];
                CardTileSlot slot = _cardTiles[cursor];

                bool isEntrySelected = string.Equals(selectedZone, entry.Zone, StringComparison.OrdinalIgnoreCase) &&
                                       (entry.Zone != "DELAYED" ||
                                        string.Equals(selectedDelayedId, entry.DelayedId, StringComparison.Ordinal));

                (CardCategoryTone tone, _) = CuuChauPalette.ResolveCardHeaderTag(entry.Card.CardKey);
                CardCategoryVisualTheme catTheme = CuuChauPalette.GetCardCategoryTheme(tone);
                Color tagBg = isEntrySelected ? GuanXingTopBg : catTheme.PillBgColor;
                Color tagBorder = isEntrySelected ? CuuChauPalette.AntiqueBronze : catTheme.PillBorderColor;
                Color tagText = isEntrySelected ? GuanXingTopText : catTheme.PillTextColor;

                float x = startX + cursor * (BaseCardTileSize.x * tileScale + spacing);
                string capturedZone = entry.Zone;
                string capturedDelayedId = entry.DelayedId;

                BindFaceUpCardTile(
                    slot,
                    entry.Card,
                    new Vector2(x, -28f),
                    tileScale,
                    isInteractable: true,
                    isSelected: isEntrySelected,
                    frameTint: Color.white,
                    tagLabel: entry.TagLabel,
                    tagBgColor: tagBg,
                    tagBorderColor: tagBorder,
                    tagTextColor: tagText,
                    onClick: _ => OnZoneTileClicked?.Invoke(capturedZone, -1, capturedDelayedId));
                cursor++;
            }

            for (int k = cursor; k < _cardTiles.Count; k++)
            {
                DeactivateCardTile(_cardTiles[k]);
            }
        }

        public void ShowStealHandPrepare(string thiefHeroName, int myHandCount)
        {
            string safeThief = string.IsNullOrWhiteSpace(thiefHeroName) ? "Đối thủ" : thiefHeroName.Trim();
            int safeCount = Mathf.Max(0, myHandCount);

            PrepareStageShell(
                "ĐỐI THỦ ĐANG THÁM NANG BÀI TAY",
                $"{safeThief} sắp rút 1 lá úp từ {safeCount} lá trên tay bạn.");

            ConfigureHeaderButtons(
                showSecondary: false,
                secondaryLabel: string.Empty,
                secondaryInteractable: false,
                showPrimary: false,
                primaryLabel: string.Empty,
                primaryInteractable: false);

            int previewCards = Mathf.Clamp(safeCount, 1, 4);
            EnsureCardTilePool(previewCards);

            const float previewScale = 0.84f;
            const float overlapStep = 58f;
            float fanCenterX = -138f;
            float startX = fanCenterX - (previewCards - 1) * overlapStep * 0.5f;

            for (int i = 0; i < _cardTiles.Count; i++)
            {
                CardTileSlot slot = _cardTiles[i];
                if (i >= previewCards)
                {
                    DeactivateCardTile(slot);
                    continue;
                }

                float x = startX + i * overlapStep;
                string label = safeCount > 0 ? $"Lá Úp #{i + 1}" : "Tay Trống";
                BindFaceDownCardTile(
                    slot,
                    new Vector2(x, -28f),
                    previewScale,
                    sealText: "BÀI TAY",
                    tagText: label,
                    isInteractable: false,
                    isSelected: false,
                    onClick: null);
            }

            if (_centerStealReadyBtn != null)
            {
                _centerStealReadyLabel.text = "Xáo & Úp Bài Sẵn Sàng";
                _centerStealReadyBtn.gameObject.SetActive(true);
            }
        }

        public void ShowSuitGuess(string sourceHeroName, string selectedSuitCode)
        {
            string safeSource = string.IsNullOrWhiteSpace(sourceHeroName) ? "đối thủ" : sourceHeroName.Trim();
            PrepareStageShell(
                "LY TÂM ẤN · ĐOÁN CHẤT BÀI",
                $"Chọn 1 trong 4 chất bài để nhận lá từ {safeSource} (đoán sai nhận thêm 1 sát thương):");

            bool hasSelectedSuit = !string.IsNullOrWhiteSpace(selectedSuitCode);
            ConfigureHeaderButtons(
                showSecondary: false,
                secondaryLabel: string.Empty,
                secondaryInteractable: false,
                showPrimary: hasSelectedSuit,
                primaryLabel: "Xác Nhận Chất Bài",
                primaryInteractable: hasSelectedSuit);

            DeactivateAllCardTiles();

            const float spacing = 14f;
            float totalWidth = SuitDefinitions.Length * BaseSuitPlaqueSize.x + (SuitDefinitions.Length - 1) * spacing;
            float startX = -totalWidth * 0.5f + BaseSuitPlaqueSize.x * 0.5f;

            for (int i = 0; i < _suitPlaques.Length; i++)
            {
                SuitPlaqueSlot plaque = _suitPlaques[i];
                var def = SuitDefinitions[i];
                bool selected = !string.IsNullOrWhiteSpace(selectedSuitCode) &&
                                string.Equals(selectedSuitCode.Trim(), def.Code, StringComparison.OrdinalIgnoreCase);

                plaque.SuitCode = def.Code;
                plaque.RestPos = new Vector2(startX + i * (BaseSuitPlaqueSize.x + spacing), -28f);
                plaque.IsSelected = selected;
                plaque.IsHovered = false;
                plaque.PosVelocity = Vector2.zero;
                plaque.ScaleVelocity = 0f;

                int idx = _bindTileOrdinal++;
                if (_openedThisCall)
                {
                    plaque.StaggerDelay = idx * CuuChauMotionTokens.StaggerStageTileStepSec;
                    plaque.StaggerElapsed = 0f;
                    plaque.StaggerActive = true;
                    if (plaque.PlaqueCanvasGroup != null) plaque.PlaqueCanvasGroup.alpha = 0f;
                    plaque.Rect.anchoredPosition = plaque.RestPos;
                    plaque.Rect.localScale = new Vector3(0.94f, 0.94f, 1f);
                }
                else
                {
                    if (!Application.isPlaying || _reducedMotion || !plaque.Root.activeSelf)
                    {
                        plaque.StaggerActive = false;
                        if (plaque.PlaqueCanvasGroup != null) plaque.PlaqueCanvasGroup.alpha = 1f;
                        plaque.Rect.anchoredPosition = plaque.RestPos;
                        plaque.Rect.localScale = Vector3.one;
                    }
                    else if (!plaque.StaggerActive && plaque.PlaqueCanvasGroup != null)
                    {
                        plaque.PlaqueCanvasGroup.alpha = 1f;
                    }
                }
                plaque.Root.SetActive(true);

                Color suitTint = CuuChauPalette.GetSuitOnDarkColor(def.Code);
                Sprite suitSprite = _catalog != null ? _catalog.GetSuitSprite(def.Code) : null;
                plaque.SuitIcon.sprite = suitSprite;
                plaque.SuitIcon.color = suitTint;
                plaque.SuitIcon.enabled = suitSprite != null;

                plaque.TitleText.text = def.TitleVi;
                plaque.TitleText.color = HeaderTitleIvory;
                plaque.SubText.text = selected ? $"{def.SubVi} · Đang chọn" : def.SubVi;
                plaque.SubText.color = suitTint;

                RefreshSuitPlaqueGlow(plaque);
            }
        }

        public void PopulateDemoPreview()
        {
            var demoTarget = new PublicPlayerViewDto
            {
                SeatIndex = 2,
                HeroId = "trieu_thien_hanh",
                DisplayName = "Quan Vân",
                Hp = 3,
                MaxHp = 4,
                Alive = true,
                HandCount = 2,
                Equipments = new PlayerEquipmentsDto
                {
                    Weapon = new CardInstanceDto
                    {
                        Id = "demo_thanh_cong_kiem",
                        CardKey = "thanh_cong_kiem",
                        NameVi = "Kiếm Xuyên Giáp",
                        Suit = "SPADE",
                        Rank = "6",
                        Category = "EQUIPMENT",
                    },
                    Armor = new CardInstanceDto
                    {
                        Id = "demo_hoan_anh_giap",
                        CardKey = "hoan_anh_giap",
                        NameVi = "Giáp Giảm Sát Thương",
                        Suit = "CLUB",
                        Rank = "2",
                        Category = "EQUIPMENT",
                    },
                },
            };

            ShowTargetZonePicker(
                headerTitleVi: "LẤY BÀI GẦN · QUAN VÂN",
                targetHeroName: "Quan Vân",
                targetPlayer: demoTarget,
                allowDelayed: false,
                isStealing: true,
                selectedZone: "WEAPON",
                selectedHandIndex: -1,
                selectedDelayedId: string.Empty,
                allowSkip: false,
                skipLabelVi: string.Empty);
        }

        private void PrepareStageShell(string titleVi, string subtitleVi)
        {
            EnsureStageBuilt();
            HideStageTooltip();
            ClearTileHoverStates();

            _bindTileOrdinal = 0;

            DeactivateAllSuitPlaques();
            if (_emptyStateText != null) _emptyStateText.gameObject.SetActive(false);
            if (_centerStealReadyBtn != null) _centerStealReadyBtn.gameObject.SetActive(false);

            _titleText.text = titleVi ?? string.Empty;
            _subtitleText.text = subtitleVi ?? string.Empty;

            bool wasActive = gameObject.activeSelf;
            if (!wasActive)
            {
                gameObject.SetActive(true);
            }

            _openedThisCall = !wasActive && Application.isPlaying && !_reducedMotion;

            if (!Application.isPlaying || _reducedMotion)
            {
                _stageIntroActive = false;
                _stageIntroElapsed = CuuChauMotionTokens.PanelDrawerDurationSec;
                _rootRect.localScale = Vector3.one;
                if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 1f;
            }
            else if (_openedThisCall)
            {
                _stageIntroActive = true;
                _stageIntroElapsed = 0f;
                _rootRect.localScale = new Vector3(0.95f, 0.95f, 1f);
                if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 0f;
            }
        }

        private void ConfigureHeaderButtons(
            bool showSecondary,
            string secondaryLabel,
            bool secondaryInteractable,
            bool showPrimary,
            string primaryLabel,
            bool primaryInteractable)
        {
            if (_headerSecondaryBtn != null)
            {
                _headerSecondaryBtn.gameObject.SetActive(showSecondary);
                _headerSecondaryBtn.interactable = secondaryInteractable;
                _headerSecondaryLabel.text = secondaryLabel ?? string.Empty;
                _headerSecondaryLabel.color = secondaryInteractable
                    ? CuuChauPalette.GoldIvoryText
                    : CuuChauPalette.MutedIvoryText;
                ApplySecondaryButtonVisual(_headerSecondaryBg, secondaryInteractable);
            }

            if (_headerPrimaryBtn != null)
            {
                _headerPrimaryBtn.gameObject.SetActive(showPrimary);
                _headerPrimaryBtn.interactable = primaryInteractable;
                _headerPrimaryLabel.text = primaryLabel ?? string.Empty;
                _headerPrimaryLabel.color = primaryInteractable
                    ? HeaderTitleIvory
                    : CuuChauPalette.MutedIvoryText;
                ApplyPrimaryButtonVisual(_headerPrimaryBg, primaryInteractable);
            }

            // Position header quick-action buttons on top-right row and adjust Title width so zero overlap ever occurs
            float rightReservedWidth = 0f;
            if (showPrimary && showSecondary)
            {
                var primRt = _headerPrimaryBtn.GetComponent<RectTransform>();
                primRt.anchoredPosition = new Vector2(-8f, -4f);
                primRt.sizeDelta = new Vector2(154f, 27f);

                var secRt = _headerSecondaryBtn.GetComponent<RectTransform>();
                secRt.anchoredPosition = new Vector2(-168f, -4f);
                secRt.sizeDelta = new Vector2(158f, 27f);

                rightReservedWidth = 334f;
            }
            else if (showPrimary)
            {
                var primRt = _headerPrimaryBtn.GetComponent<RectTransform>();
                primRt.anchoredPosition = new Vector2(-8f, -4f);
                primRt.sizeDelta = new Vector2(168f, 27f);
                rightReservedWidth = 184f;
            }
            else if (showSecondary)
            {
                var secRt = _headerSecondaryBtn.GetComponent<RectTransform>();
                secRt.anchoredPosition = new Vector2(-8f, -4f);
                secRt.sizeDelta = new Vector2(174f, 27f);
                rightReservedWidth = 190f;
            }

            if (_titleRect != null)
            {
                _titleRect.offsetMin = new Vector2(12f, -29f);
                _titleRect.offsetMax = new Vector2(-12f - rightReservedWidth, -4f);
            }
        }

        private void ShowEmptyChamberMessage(string messageVi)
        {
            DeactivateAllCardTiles();
            DeactivateAllSuitPlaques();
            if (_emptyStateText != null)
            {
                _emptyStateText.text = messageVi ?? string.Empty;
                _emptyStateText.gameObject.SetActive(true);
            }
        }

        private static void ComputeCardRowLayout(
            int count,
            float centerY,
            out float tileScale,
            out float spacing,
            out float startX)
        {
            _ = centerY;
            const float safeMaxRowWidth = 660f;

            if (count <= 5)
            {
                tileScale = 1.00f;
                spacing = 14f;
            }
            else if (count == 6)
            {
                tileScale = 0.885f;
                spacing = 10f;
            }
            else if (count == 7)
            {
                tileScale = 0.805f;
                spacing = 8f;
            }
            else if (count == 8)
            {
                tileScale = 0.735f;
                spacing = 6.5f;
            }
            else
            {
                spacing = 5f;
                tileScale = Mathf.Clamp(
                    (safeMaxRowWidth - (count - 1) * spacing) / (count * BaseCardTileSize.x),
                    0.52f,
                    0.735f);
            }

            float scaledW = BaseCardTileSize.x * tileScale;
            float totalW = count * scaledW + Mathf.Max(0, count - 1) * spacing;
            startX = -totalW * 0.5f + scaledW * 0.5f;
        }

        private void EnsureStageBuilt()
        {
            if (_built && _rootRect != null && _titleText != null && _subtitleText != null)
            {
                return;
            }

            _rootRect = GetComponent<RectTransform>();
            if (_rootRect == null)
            {
                _rootRect = gameObject.AddComponent<RectTransform>();
            }
            _rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            _rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            _rootRect.pivot = new Vector2(0.5f, 0.5f);
            _rootRect.anchoredPosition = DefaultAnchoredPos;
            _rootRect.sizeDelta = DefaultStageSize;

            _rootCanvasGroup = GetComponent<CanvasGroup>();
            if (_rootCanvasGroup == null)
            {
                _rootCanvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            // 1. Outer Ebony & Antique-Bronze 9-Slice Shell (pixelsPerUnitMultiplier = 1.65f)
            _outerFrameImage = GetComponent<Image>();
            if (_outerFrameImage == null)
            {
                _outerFrameImage = gameObject.AddComponent<Image>();
            }
            _outerFrameImage.raycastTarget = true;

            var chamberGo = new GameObject("InnerChamberBackdrop", typeof(RectTransform), typeof(Image));
            chamberGo.transform.SetParent(_rootRect, false);
            StretchFull(chamberGo.GetComponent<RectTransform>(), 10f, 10f);
            var innerChamberImage = chamberGo.GetComponent<Image>();
            innerChamberImage.color = InnerChamberColor;
            innerChamberImage.raycastTarget = false;

            // 2. Subtle Bronze-Bordered Header Strip (top 52px: y = +60 .. +112)
            var headerGo = new GameObject("StageHeaderStrip", typeof(RectTransform), typeof(Image));
            headerGo.transform.SetParent(_rootRect, false);
            var headerRt = headerGo.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.offsetMin = new Vector2(12f, -62f);
            headerRt.offsetMax = new Vector2(-12f, -10f);
            var headerStripImage = headerGo.GetComponent<Image>();
            headerStripImage.color = HeaderStripColor;
            headerStripImage.raycastTarget = false;

            var ruleGo = new GameObject("HeaderBronzeRule", typeof(RectTransform), typeof(Image));
            ruleGo.transform.SetParent(headerRt, false);
            var ruleRt = ruleGo.GetComponent<RectTransform>();
            ruleRt.anchorMin = new Vector2(0f, 0f);
            ruleRt.anchorMax = new Vector2(1f, 0f);
            ruleRt.pivot = new Vector2(0.5f, 0f);
            ruleRt.offsetMin = new Vector2(2f, 0f);
            ruleRt.offsetMax = new Vector2(-2f, 1.5f);
            var headerDividerImage = ruleGo.GetComponent<Image>();
            headerDividerImage.color = CuuChauPalette.AntiqueBronzeMuted;
            headerDividerImage.raycastTarget = false;

            var titleGo = new GameObject("StageTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(headerRt, false);
            _titleRect = titleGo.GetComponent<RectTransform>();
            _titleRect.anchorMin = new Vector2(0f, 1f);
            _titleRect.anchorMax = new Vector2(1f, 1f);
            _titleRect.pivot = new Vector2(0.5f, 1f);
            _titleRect.offsetMin = new Vector2(12f, -29f);
            _titleRect.offsetMax = new Vector2(-12f, -4f);
            _titleText = titleGo.GetComponent<TextMeshProUGUI>();
            _titleText.fontSize = 18f;
            _titleText.enableAutoSizing = true;
            _titleText.fontSizeMin = 14f;
            _titleText.fontSizeMax = 18f;
            _titleText.fontStyle = FontStyles.Bold;
            _titleText.color = HeaderTitleIvory;
            _titleText.alignment = TextAlignmentOptions.MidlineLeft;
            _titleText.textWrappingMode = TextWrappingModes.NoWrap;
            _titleText.overflowMode = TextOverflowModes.Truncate;
            _titleText.raycastTarget = false;

            var subGo = new GameObject("StageSubtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(headerRt, false);
            var subRt = subGo.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0f, 0f);
            subRt.anchorMax = new Vector2(1f, 0f);
            subRt.pivot = new Vector2(0.5f, 0f);
            subRt.offsetMin = new Vector2(12f, 3f);
            subRt.offsetMax = new Vector2(-172f, 24f);
            _subtitleText = subGo.GetComponent<TextMeshProUGUI>();
            _subtitleText.fontSize = 14.5f;
            _subtitleText.enableAutoSizing = true;
            _subtitleText.fontSizeMin = 11.5f;
            _subtitleText.fontSizeMax = 14.5f;
            _subtitleText.fontStyle = FontStyles.Normal;
            _subtitleText.color = HeaderSubtitleGold;
            _subtitleText.alignment = TextAlignmentOptions.MidlineLeft;
            _subtitleText.textWrappingMode = TextWrappingModes.NoWrap;
            _subtitleText.overflowMode = TextOverflowModes.Truncate;
            _subtitleText.raycastTarget = false;

            // Optional Quick-Action Buttons on Header Top-Right (34px tall + high PPU bevel so 9-slice center stays rich)
            _headerSecondaryBtn = CreateStageActionButton(
                "HeaderSecondaryButton",
                headerRt,
                new Vector2(1f, 1f),
                new Vector2(-172f, -3f),
                new Vector2(160f, 34f),
                13.5f,
                () => OnStageSecondaryActionClicked?.Invoke(),
                out _headerSecondaryBg,
                out _headerSecondaryLabel);
            _headerSecondaryPress = TactilePressFeedback.Attach(_headerSecondaryBtn.gameObject, applyDirectly: true, selectable: _headerSecondaryBtn);
            _headerSecondaryPress?.SetReducedMotion(_reducedMotion);

            _headerPrimaryBtn = CreateStageActionButton(
                "HeaderPrimaryButton",
                headerRt,
                new Vector2(1f, 1f),
                new Vector2(-8f, -3f),
                new Vector2(158f, 34f),
                13.5f,
                () => OnStagePrimaryConfirmClicked?.Invoke(),
                out _headerPrimaryBg,
                out _headerPrimaryLabel);
            _headerPrimaryPress = TactilePressFeedback.Attach(_headerPrimaryBtn.gameObject, applyDirectly: true, selectable: _headerPrimaryBtn);
            _headerPrimaryPress?.SetReducedMotion(_reducedMotion);

            // 3. Content Chamber (full root coordinate space; tiles sit cleanly at y = -28f)
            var contentGo = new GameObject("ContentChamber", typeof(RectTransform));
            contentGo.transform.SetParent(_rootRect, false);
            _contentChamberRect = contentGo.GetComponent<RectTransform>();
            StretchFull(_contentChamberRect, 0f, 0f);

            var emptyGo = new GameObject("EmptyStateLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            emptyGo.transform.SetParent(_contentChamberRect, false);
            var emptyRt = emptyGo.GetComponent<RectTransform>();
            emptyRt.anchorMin = new Vector2(0.5f, 0.5f);
            emptyRt.anchorMax = new Vector2(0.5f, 0.5f);
            emptyRt.anchoredPosition = new Vector2(0f, -28f);
            emptyRt.sizeDelta = new Vector2(620f, 64f);
            _emptyStateText = emptyGo.GetComponent<TextMeshProUGUI>();
            _emptyStateText.fontSize = 15.5f;
            _emptyStateText.fontStyle = FontStyles.Bold;
            _emptyStateText.color = CuuChauPalette.MutedIvoryText;
            _emptyStateText.alignment = TextAlignmentOptions.Center;
            _emptyStateText.raycastTarget = false;
            emptyGo.SetActive(false);

            // Prominent Primary Button for ShowStealHandPrepare (268x50 at (+140, -28))
            _centerStealReadyBtn = CreateStageActionButton(
                "StealHandReadyButton",
                _contentChamberRect,
                new Vector2(0.5f, 0.5f),
                new Vector2(142f, -28f),
                new Vector2(268f, 50f),
                16.5f,
                () => OnStagePrimaryConfirmClicked?.Invoke(),
                out _centerStealReadyBg,
                out _centerStealReadyLabel);
            _centerStealReadyPress = TactilePressFeedback.Attach(_centerStealReadyBtn.gameObject, applyDirectly: true, selectable: _centerStealReadyBtn);
            _centerStealReadyPress?.SetReducedMotion(_reducedMotion);
            _centerStealReadyBtn.gameObject.SetActive(false);

            // 4. Pre-build 4 Suit Plaques for Ly Tam An
            for (int i = 0; i < 4; i++)
            {
                _suitPlaques[i] = CreateSuitPlaqueSlot(SuitDefinitions[i].Code);
            }

            _built = true;
            ApplyCatalogAndFontAssets();
        }

        private Button CreateStageActionButton(
            string objectName,
            Transform parent,
            Vector2 anchorAndPivot,
            Vector2 anchoredPos,
            Vector2 size,
            float maxFontSize,
            Action onClick,
            out Image bgImage,
            out TextMeshProUGUI labelTmp)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorAndPivot;
            rt.anchorMax = anchorAndPivot;
            rt.pivot = anchorAndPivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            bgImage = go.GetComponent<Image>();
            bgImage.type = Image.Type.Sliced;
            bgImage.pixelsPerUnitMultiplier = size.y <= 36f ? 2.45f : 1.75f;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = bgImage;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(rt, false);
            StretchFull(lblGo.GetComponent<RectTransform>(), 8f, 2f);
            labelTmp = lblGo.GetComponent<TextMeshProUGUI>();
            labelTmp.fontSize = maxFontSize;
            labelTmp.enableAutoSizing = true;
            labelTmp.fontSizeMin = 11f;
            labelTmp.fontSizeMax = maxFontSize;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.color = HeaderTitleIvory;
            labelTmp.alignment = TextAlignmentOptions.Center;
            labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
            labelTmp.overflowMode = TextOverflowModes.Truncate;
            labelTmp.raycastTarget = false;

            return btn;
        }

        private void EnsureCardTilePool(int requiredCount)
        {
            while (_cardTiles.Count < requiredCount)
            {
                _cardTiles.Add(CreateCardTileSlot(_cardTiles.Count));
            }
        }

        private CardTileSlot CreateCardTileSlot(int poolIndex)
        {
            var rootGo = new GameObject($"StageCardTile_{poolIndex}", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            rootGo.transform.SetParent(_contentChamberRect, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = BaseCardTileSize;

            var tileCg = rootGo.GetComponent<CanvasGroup>();
            tileCg.alpha = 1f;
            tileCg.interactable = true;
            tileCg.blocksRaycasts = true;
            tileCg.ignoreParentGroups = false;

            // Transparent hit target across entire 104x148 tile
            var hitImg = rootGo.GetComponent<Image>();
            hitImg.color = Color.clear;
            hitImg.raycastTarget = true;

            var glowGo = new GameObject("SelectionGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(rootRt, false);
            var glowRt = glowGo.GetComponent<RectTransform>();
            glowRt.anchorMin = new Vector2(0.5f, 0.5f);
            glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.sizeDelta = BaseCardTileSize + new Vector2(8f, 8f);
            var glowImg = glowGo.GetComponent<Image>();
            glowImg.type = Image.Type.Sliced;
            glowImg.fillCenter = false;
            glowImg.pixelsPerUnitMultiplier = 2.1f;
            glowImg.color = Color.clear;
            glowImg.raycastTarget = false;

            // --- Face-Up Visual Group (104x148, cardFrame9Slice PPU=1.95f) ---
            var faceUpGo = new GameObject("FaceUpVisual", typeof(RectTransform));
            faceUpGo.transform.SetParent(rootRt, false);
            var faceUpRt = faceUpGo.GetComponent<RectTransform>();
            StretchFull(faceUpRt, 0f, 0f);

            var frameGo = new GameObject("CardFrame", typeof(RectTransform), typeof(Image));
            frameGo.transform.SetParent(faceUpRt, false);
            StretchFull(frameGo.GetComponent<RectTransform>(), 0f, 0f);
            var frameImg = frameGo.GetComponent<Image>();
            frameImg.type = Image.Type.Sliced;
            frameImg.pixelsPerUnitMultiplier = 1.95f;
            frameImg.raycastTarget = false;

            var artBorderGo = new GameObject("ArtBorder", typeof(RectTransform), typeof(Image));
            artBorderGo.transform.SetParent(faceUpRt, false);
            var artBorderRt = artBorderGo.GetComponent<RectTransform>();
            artBorderRt.anchorMin = new Vector2(0.5f, 0.5f);
            artBorderRt.anchorMax = new Vector2(0.5f, 0.5f);
            artBorderRt.anchoredPosition = new Vector2(0f, -6f);
            artBorderRt.sizeDelta = new Vector2(84f, 74f);
            var artBorderImg = artBorderGo.GetComponent<Image>();
            artBorderImg.color = CuuChauPalette.AntiqueBronzeMuted;
            artBorderImg.raycastTarget = false;

            var artBackdropGo = new GameObject("ArtBackdrop", typeof(RectTransform), typeof(Image));
            artBackdropGo.transform.SetParent(faceUpRt, false);
            var artBackdropRt = artBackdropGo.GetComponent<RectTransform>();
            artBackdropRt.anchorMin = new Vector2(0.5f, 0.5f);
            artBackdropRt.anchorMax = new Vector2(0.5f, 0.5f);
            artBackdropRt.anchoredPosition = new Vector2(0f, -6f);
            artBackdropRt.sizeDelta = new Vector2(82f, 72f);
            var artBackdropImg = artBackdropGo.GetComponent<Image>();
            artBackdropImg.color = ArtBackdropColor;
            artBackdropImg.raycastTarget = false;

            var artGo = new GameObject("CardArt", typeof(RectTransform), typeof(Image));
            artGo.transform.SetParent(faceUpRt, false);
            var artRt = artGo.GetComponent<RectTransform>();
            artRt.anchorMin = new Vector2(0.5f, 0.5f);
            artRt.anchorMax = new Vector2(0.5f, 0.5f);
            artRt.anchoredPosition = new Vector2(0f, -6f);
            artRt.sizeDelta = new Vector2(82f, 72f);
            var artImg = artGo.GetComponent<Image>();
            artImg.preserveAspect = false;
            artImg.raycastTarget = false;

            // Top-Left Obsidian Rank+Suit Pill (-33, +50), (22, 31)
            var pillGo = new GameObject("RankSuitPill", typeof(RectTransform), typeof(Image));
            pillGo.transform.SetParent(faceUpRt, false);
            var pillRt = pillGo.GetComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(0.5f, 0.5f);
            pillRt.anchorMax = new Vector2(0.5f, 0.5f);
            pillRt.anchoredPosition = new Vector2(-33f, 50f);
            pillRt.sizeDelta = new Vector2(22f, 31f);
            var pillImg = pillGo.GetComponent<Image>();
            pillImg.color = CuuChauPalette.ObsidianRankPill;
            pillImg.raycastTarget = false;

            var rankGo = new GameObject("RankText", typeof(RectTransform), typeof(TextMeshProUGUI));
            rankGo.transform.SetParent(pillRt, false);
            var rankRt = rankGo.GetComponent<RectTransform>();
            rankRt.anchorMin = new Vector2(0f, 0.44f);
            rankRt.anchorMax = new Vector2(1f, 1f);
            rankRt.offsetMin = Vector2.zero;
            rankRt.offsetMax = Vector2.zero;
            var rankTmp = rankGo.GetComponent<TextMeshProUGUI>();
            rankTmp.fontSize = 13.5f;
            rankTmp.enableAutoSizing = true;
            rankTmp.fontSizeMin = 10f;
            rankTmp.fontSizeMax = 13.5f;
            rankTmp.fontStyle = FontStyles.Bold;
            rankTmp.alignment = TextAlignmentOptions.Center;
            rankTmp.textWrappingMode = TextWrappingModes.NoWrap;
            rankTmp.raycastTarget = false;

            var suitGo = new GameObject("SuitIcon", typeof(RectTransform), typeof(Image));
            suitGo.transform.SetParent(pillRt, false);
            var suitRt = suitGo.GetComponent<RectTransform>();
            suitRt.anchorMin = new Vector2(0.5f, 0.23f);
            suitRt.anchorMax = new Vector2(0.5f, 0.23f);
            suitRt.sizeDelta = new Vector2(11.5f, 11.5f);
            var suitImg = suitGo.GetComponent<Image>();
            suitImg.preserveAspect = true;
            suitImg.raycastTarget = false;

            // Top-Right Card Title on Xuan Parchment (+10.5, +50), (63, 34) - Normal style on NotoSerif-Bold avoids synthetic bloat
            var titleGo = new GameObject("CardTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(faceUpRt, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.5f);
            titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = new Vector2(10.5f, 50f);
            titleRt.sizeDelta = new Vector2(63f, 34f);
            var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
            titleTmp.fontSize = 12f;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 8.2f;
            titleTmp.fontSizeMax = 12f;
            titleTmp.lineSpacing = -8f;
            titleTmp.fontStyle = FontStyles.Normal;
            titleTmp.color = CuuChauPalette.ObsidianInk;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.textWrappingMode = TextWrappingModes.Normal;
            titleTmp.overflowMode = TextOverflowModes.Truncate;
            titleTmp.raycastTarget = false;

            // Bottom Tag Pill (0, -56), (88, 20)
            var tagBorderGo = new GameObject("BottomTagBorder", typeof(RectTransform), typeof(Image));
            tagBorderGo.transform.SetParent(faceUpRt, false);
            var tagBorderRt = tagBorderGo.GetComponent<RectTransform>();
            tagBorderRt.anchorMin = new Vector2(0.5f, 0.5f);
            tagBorderRt.anchorMax = new Vector2(0.5f, 0.5f);
            tagBorderRt.anchoredPosition = new Vector2(0f, -56f);
            tagBorderRt.sizeDelta = new Vector2(88f, 20f);
            var tagBorderImg = tagBorderGo.GetComponent<Image>();
            tagBorderImg.raycastTarget = false;

            var tagBgGo = new GameObject("BottomTagBg", typeof(RectTransform), typeof(Image));
            tagBgGo.transform.SetParent(tagBorderRt, false);
            StretchFull(tagBgGo.GetComponent<RectTransform>(), 1f, 1f);
            var tagBgImg = tagBgGo.GetComponent<Image>();
            tagBgImg.raycastTarget = false;

            var tagTextGo = new GameObject("BottomTagText", typeof(RectTransform), typeof(TextMeshProUGUI));
            tagTextGo.transform.SetParent(tagBgGo.transform, false);
            StretchFull(tagTextGo.GetComponent<RectTransform>(), 4f, 0f);
            var tagTmp = tagTextGo.GetComponent<TextMeshProUGUI>();
            tagTmp.fontSize = 11.5f;
            tagTmp.enableAutoSizing = true;
            tagTmp.fontSizeMin = 9f;
            tagTmp.fontSizeMax = 11.5f;
            tagTmp.fontStyle = FontStyles.Bold;
            tagTmp.alignment = TextAlignmentOptions.Center;
            tagTmp.textWrappingMode = TextWrappingModes.NoWrap;
            tagTmp.overflowMode = TextOverflowModes.Truncate;
            tagTmp.raycastTarget = false;

            // --- Face-Down Visual Group (cardBackCuuChau + Lá Úp #k) ---
            var faceDownGo = new GameObject("FaceDownVisual", typeof(RectTransform));
            faceDownGo.transform.SetParent(rootRt, false);
            var faceDownRt = faceDownGo.GetComponent<RectTransform>();
            StretchFull(faceDownRt, 0f, 0f);

            var backGo = new GameObject("CardBack", typeof(RectTransform), typeof(Image));
            backGo.transform.SetParent(faceDownRt, false);
            StretchFull(backGo.GetComponent<RectTransform>(), 0f, 0f);
            var backImg = backGo.GetComponent<Image>();
            backImg.preserveAspect = false;
            backImg.raycastTarget = false;

            var sealBgGo = new GameObject("CenterSealBg", typeof(RectTransform), typeof(Image));
            sealBgGo.transform.SetParent(faceDownRt, false);
            var sealBgRt = sealBgGo.GetComponent<RectTransform>();
            sealBgRt.anchorMin = new Vector2(0.5f, 0.5f);
            sealBgRt.anchorMax = new Vector2(0.5f, 0.5f);
            sealBgRt.anchoredPosition = new Vector2(0f, 8f);
            sealBgRt.sizeDelta = new Vector2(72f, 22f);
            var sealBgImg = sealBgGo.GetComponent<Image>();
            sealBgImg.color = new Color(0.06f, 0.05f, 0.04f, 0.80f);
            sealBgImg.raycastTarget = false;

            var sealTextGo = new GameObject("CenterSealText", typeof(RectTransform), typeof(TextMeshProUGUI));
            sealTextGo.transform.SetParent(sealBgRt, false);
            StretchFull(sealTextGo.GetComponent<RectTransform>(), 4f, 0f);
            var sealTmp = sealTextGo.GetComponent<TextMeshProUGUI>();
            sealTmp.fontSize = 11f;
            sealTmp.fontStyle = FontStyles.Bold;
            sealTmp.color = CuuChauPalette.BronzeGoldText;
            sealTmp.alignment = TextAlignmentOptions.Center;
            sealTmp.textWrappingMode = TextWrappingModes.NoWrap;
            sealTmp.raycastTarget = false;

            var fdTagBorderGo = new GameObject("FaceDownTagBorder", typeof(RectTransform), typeof(Image));
            fdTagBorderGo.transform.SetParent(faceDownRt, false);
            var fdTagBorderRt = fdTagBorderGo.GetComponent<RectTransform>();
            fdTagBorderRt.anchorMin = new Vector2(0.5f, 0.5f);
            fdTagBorderRt.anchorMax = new Vector2(0.5f, 0.5f);
            fdTagBorderRt.anchoredPosition = new Vector2(0f, -54f);
            fdTagBorderRt.sizeDelta = new Vector2(90f, 22f);
            var fdTagBorderImg = fdTagBorderGo.GetComponent<Image>();
            fdTagBorderImg.color = CuuChauPalette.AntiqueBronzeMuted;
            fdTagBorderImg.raycastTarget = false;

            var fdTagBgGo = new GameObject("FaceDownTagBg", typeof(RectTransform), typeof(Image));
            fdTagBgGo.transform.SetParent(fdTagBorderRt, false);
            StretchFull(fdTagBgGo.GetComponent<RectTransform>(), 1f, 1f);
            var fdTagBgImg = fdTagBgGo.GetComponent<Image>();
            fdTagBgImg.color = CuuChauPalette.ObsidianRankPill;
            fdTagBgImg.raycastTarget = false;

            var fdTagTextGo = new GameObject("FaceDownTagText", typeof(RectTransform), typeof(TextMeshProUGUI));
            fdTagTextGo.transform.SetParent(fdTagBgGo.transform, false);
            StretchFull(fdTagTextGo.GetComponent<RectTransform>(), 4f, 0f);
            var fdTagTmp = fdTagTextGo.GetComponent<TextMeshProUGUI>();
            fdTagTmp.fontSize = 11.5f;
            fdTagTmp.enableAutoSizing = true;
            fdTagTmp.fontSizeMin = 9f;
            fdTagTmp.fontSizeMax = 11.5f;
            fdTagTmp.fontStyle = FontStyles.Bold;
            fdTagTmp.color = HeaderTitleIvory;
            fdTagTmp.alignment = TextAlignmentOptions.Center;
            fdTagTmp.textWrappingMode = TextWrappingModes.NoWrap;
            fdTagTmp.overflowMode = TextOverflowModes.Truncate;
            fdTagTmp.raycastTarget = false;

            var slot = new CardTileSlot
            {
                Root = rootGo,
                Rect = rootRt,
                TileCanvasGroup = tileCg,
                SelectionGlow = glowImg,
                FaceUpRoot = faceUpGo,
                CardFrame = frameImg,
                ArtImage = artImg,
                RankText = rankTmp,
                SuitIcon = suitImg,
                TitleText = titleTmp,
                BottomTagBorder = tagBorderImg,
                BottomTagBg = tagBgImg,
                BottomTagText = tagTmp,
                FaceDownRoot = faceDownGo,
                CardBackImage = backImg,
                FaceDownSealText = sealTmp,
                FaceDownTagBorder = fdTagBorderImg,
                FaceDownTagBg = fdTagBgImg,
                FaceDownTagText = fdTagTmp,
            };

            slot.PressFeedback = TactilePressFeedback.Attach(
                rootGo,
                applyDirectly: false,
                canPressPredicate: () => slot.IsInteractable);
            slot.PressFeedback?.SetReducedMotion(_reducedMotion);

            ApplyFontsAndSpritesToCardSlot(slot);

            var relay = rootGo.AddComponent<TilePointerRelay>();
            relay.OnEntered = () =>
            {
                slot.IsHovered = true;
                RefreshCardTileGlow(slot);
                if (slot.BoundTooltipCard != null)
                {
                    ShowCardTooltipAboveStage(slot.BoundTooltipCard, slot.RestPos.x);
                }
            };
            relay.OnExited = () =>
            {
                slot.IsHovered = false;
                RefreshCardTileGlow(slot);
                HideStageTooltip();
            };
            relay.OnClickedWithCount = clickCount => slot.ClickCallback?.Invoke(clickCount);

            rootGo.SetActive(false);
            return slot;
        }

        private SuitPlaqueSlot CreateSuitPlaqueSlot(string suitCode)
        {
            var rootGo = new GameObject($"SuitPlaque_{suitCode}", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            rootGo.transform.SetParent(_contentChamberRect, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = BaseSuitPlaqueSize;

            var plaqueCg = rootGo.GetComponent<CanvasGroup>();
            plaqueCg.alpha = 1f;
            plaqueCg.interactable = true;
            plaqueCg.blocksRaycasts = true;
            plaqueCg.ignoreParentGroups = false;

            var plaqueBg = rootGo.GetComponent<Image>();
            plaqueBg.type = Image.Type.Sliced;
            plaqueBg.pixelsPerUnitMultiplier = 1.65f;
            plaqueBg.raycastTarget = true;

            var glowGo = new GameObject("SelectionGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(rootRt, false);
            var glowRt = glowGo.GetComponent<RectTransform>();
            glowRt.anchorMin = new Vector2(0.5f, 0.5f);
            glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.sizeDelta = BaseSuitPlaqueSize + new Vector2(8f, 8f);
            var glowImg = glowGo.GetComponent<Image>();
            glowImg.type = Image.Type.Sliced;
            glowImg.fillCenter = false;
            glowImg.pixelsPerUnitMultiplier = 2.0f;
            glowImg.color = Color.clear;
            glowImg.raycastTarget = false;

            // Medallion backdrop + 28x28 crisp vector Suit Sprite
            var medGo = new GameObject("SuitMedallion", typeof(RectTransform), typeof(Image));
            medGo.transform.SetParent(rootRt, false);
            var medRt = medGo.GetComponent<RectTransform>();
            medRt.anchorMin = new Vector2(0.5f, 0.5f);
            medRt.anchorMax = new Vector2(0.5f, 0.5f);
            medRt.anchoredPosition = new Vector2(0f, 22f);
            medRt.sizeDelta = new Vector2(50f, 50f);
            var medImg = medGo.GetComponent<Image>();
            medImg.color = CuuChauPalette.ObsidianRankPill;
            medImg.raycastTarget = false;

            var iconGo = new GameObject("SuitIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(medRt, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(28f, 28f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var titleGo = new GameObject("SuitTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(rootRt, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.5f);
            titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = new Vector2(0f, -22f);
            titleRt.sizeDelta = new Vector2(136f, 24f);
            var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
            titleTmp.fontSize = 15.5f;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 12f;
            titleTmp.fontSizeMax = 15.5f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = HeaderTitleIvory;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.textWrappingMode = TextWrappingModes.NoWrap;
            titleTmp.raycastTarget = false;

            var subGo = new GameObject("SuitSubtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(rootRt, false);
            var subRt = subGo.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0.5f);
            subRt.anchorMax = new Vector2(0.5f, 0.5f);
            subRt.anchoredPosition = new Vector2(0f, -45f);
            subRt.sizeDelta = new Vector2(136f, 20f);
            var subTmp = subGo.GetComponent<TextMeshProUGUI>();
            subTmp.fontSize = 12.5f;
            subTmp.fontStyle = FontStyles.Bold;
            subTmp.alignment = TextAlignmentOptions.Center;
            subTmp.textWrappingMode = TextWrappingModes.NoWrap;
            subTmp.raycastTarget = false;

            var plaque = new SuitPlaqueSlot
            {
                SuitCode = suitCode,
                Root = rootGo,
                Rect = rootRt,
                PlaqueCanvasGroup = plaqueCg,
                SelectionGlow = glowImg,
                PlaqueBg = plaqueBg,
                SuitIcon = iconImg,
                TitleText = titleTmp,
                SubText = subTmp,
            };

            plaque.PressFeedback = TactilePressFeedback.Attach(rootGo, applyDirectly: false);
            plaque.PressFeedback?.SetReducedMotion(_reducedMotion);

            var relay = rootGo.AddComponent<TilePointerRelay>();
            relay.OnEntered = () =>
            {
                plaque.IsHovered = true;
                RefreshSuitPlaqueGlow(plaque);
            };
            relay.OnExited = () =>
            {
                plaque.IsHovered = false;
                RefreshSuitPlaqueGlow(plaque);
            };
            relay.OnClickedWithCount = _ =>
            {
                if (!string.IsNullOrEmpty(plaque.SuitCode))
                {
                    OnSuitTileClicked?.Invoke(plaque.SuitCode);
                }
            };

            rootGo.SetActive(false);
            return plaque;
        }

        private void BindFaceUpCardTile(
            CardTileSlot slot,
            CardInstanceDto card,
            Vector2 anchoredPos,
            float scale,
            bool isInteractable,
            bool isSelected,
            Color frameTint,
            string tagLabel,
            Color tagBgColor,
            Color tagBorderColor,
            Color tagTextColor,
            Action<int> onClick)
        {
            slot.BoundTooltipCard = card;
            slot.ClickCallback = onClick;
            slot.RestPos = anchoredPos;
            slot.BaseScale = scale;
            slot.IsInteractable = isInteractable;
            slot.IsSelected = isSelected;
            slot.IsHovered = false;
            slot.PosVelocity = Vector2.zero;
            slot.ScaleVelocity = 0f;

            ApplyCardTileStaggerInitialState(slot, anchoredPos, scale);
            slot.FaceUpRoot.SetActive(true);
            slot.FaceDownRoot.SetActive(false);
            slot.Root.SetActive(true);

            slot.CardFrame.color = slot.CardFrame.sprite != null ? frameTint : CuuChauPalette.XuanParchment;

            Sprite art = (_catalog != null && card != null) ? _catalog.FindCardArt(card.CardKey) : null;
            slot.ArtImage.sprite = art;
            slot.ArtImage.color = frameTint;
            slot.ArtImage.enabled = art != null;

            string suitCode = card != null ? card.Suit : string.Empty;
            Color suitColor = CuuChauPalette.GetSuitOnDarkColor(suitCode);

            Sprite suitSprite = _catalog != null ? _catalog.GetSuitSprite(suitCode) : null;
            slot.SuitIcon.sprite = suitSprite;
            slot.SuitIcon.color = suitColor;
            slot.SuitIcon.enabled = suitSprite != null;

            string rankFormatted = card != null ? EquipmentSlotGrid.FormatCardRank(card.Rank) : string.Empty;
            slot.RankText.text = string.IsNullOrEmpty(rankFormatted) ? "?" : rankFormatted;
            slot.RankText.color = suitColor;

            slot.TitleText.text = ResolveFullCardNameVi(card);
            slot.TitleText.color = CuuChauPalette.ObsidianInk;

            slot.BottomTagBorder.color = tagBorderColor;
            slot.BottomTagBg.color = tagBgColor;
            slot.BottomTagText.text = tagLabel ?? string.Empty;
            slot.BottomTagText.color = tagTextColor;

            RefreshCardTileGlow(slot);
        }

        private void BindFaceDownCardTile(
            CardTileSlot slot,
            Vector2 anchoredPos,
            float scale,
            string sealText,
            string tagText,
            bool isInteractable,
            bool isSelected,
            Action<int> onClick)
        {
            slot.BoundTooltipCard = null;
            slot.ClickCallback = onClick;
            slot.RestPos = anchoredPos;
            slot.BaseScale = scale;
            slot.IsInteractable = isInteractable;
            slot.IsSelected = isSelected;
            slot.IsHovered = false;
            slot.PosVelocity = Vector2.zero;
            slot.ScaleVelocity = 0f;

            ApplyCardTileStaggerInitialState(slot, anchoredPos, scale);
            slot.FaceUpRoot.SetActive(false);
            slot.FaceDownRoot.SetActive(true);
            slot.Root.SetActive(true);

            Sprite backSprite = _catalog != null ? _catalog.cardBackCuuChau : null;
            slot.CardBackImage.sprite = backSprite;
            slot.CardBackImage.color = backSprite != null ? Color.white : new Color(0.14f, 0.11f, 0.09f, 0.98f);

            slot.FaceDownSealText.text = sealText ?? "ẨN BÀI";
            slot.FaceDownTagBorder.color = isSelected ? CuuChauPalette.AntiqueBronze : CuuChauPalette.AntiqueBronzeMuted;
            slot.FaceDownTagBg.color = isSelected ? GuanXingTopBg : CuuChauPalette.ObsidianRankPill;
            slot.FaceDownTagText.text = tagText ?? "Lá Úp";
            slot.FaceDownTagText.color = isSelected ? GuanXingTopText : HeaderTitleIvory;

            RefreshCardTileGlow(slot);
        }

        private void ApplyCatalogAndFontAssets()
        {
            if (!_built) return;

            TMP_FontAsset resolvedSerif = _serifFont != null ? _serifFont : _sansFont;
            TMP_FontAsset resolvedSans = _sansFont != null ? _sansFont : _serifFont;

            if (_outerFrameImage != null)
            {
                Sprite shellSprite = _catalog != null ? _catalog.seatFrame9Slice : null;
                _outerFrameImage.sprite = shellSprite;
                _outerFrameImage.type = shellSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                _outerFrameImage.pixelsPerUnitMultiplier = 1.65f;
                _outerFrameImage.color = shellSprite != null ? Color.white : CuuChauPalette.EbonySurface;
            }

            if (_titleText != null && resolvedSerif != null) _titleText.font = resolvedSerif;
            if (_subtitleText != null && resolvedSans != null) _subtitleText.font = resolvedSans;
            if (_emptyStateText != null && resolvedSans != null) _emptyStateText.font = resolvedSans;

            if (_headerSecondaryLabel != null && resolvedSans != null) _headerSecondaryLabel.font = resolvedSans;
            if (_headerPrimaryLabel != null && resolvedSans != null) _headerPrimaryLabel.font = resolvedSans;
            if (_centerStealReadyLabel != null && resolvedSans != null) _centerStealReadyLabel.font = resolvedSans;

            ApplySecondaryButtonVisual(_headerSecondaryBg, _headerSecondaryBtn == null || _headerSecondaryBtn.interactable);
            ApplyPrimaryButtonVisual(_headerPrimaryBg, _headerPrimaryBtn == null || _headerPrimaryBtn.interactable);
            ApplyPrimaryButtonVisual(_centerStealReadyBg, true);

            for (int i = 0; i < _cardTiles.Count; i++)
            {
                ApplyFontsAndSpritesToCardSlot(_cardTiles[i]);
            }

            Sprite hollowGlow = _catalog != null
                ? (_catalog.seatHighlightHollow9Slice != null ? _catalog.seatHighlightHollow9Slice : _catalog.cardFrame9Slice)
                : null;
            Sprite ebonyPlaque = _catalog != null ? _catalog.buttonSecondaryEbony9Slice : null;

            for (int i = 0; i < _suitPlaques.Length; i++)
            {
                SuitPlaqueSlot plaque = _suitPlaques[i];
                if (plaque == null) continue;

                plaque.PlaqueBg.sprite = ebonyPlaque;
                plaque.PlaqueBg.type = ebonyPlaque != null ? Image.Type.Sliced : Image.Type.Simple;
                plaque.PlaqueBg.pixelsPerUnitMultiplier = 1.65f;
                plaque.PlaqueBg.color = ebonyPlaque != null ? Color.white : CuuChauPalette.ObsidianPlate;

                plaque.SelectionGlow.sprite = hollowGlow;
                plaque.SelectionGlow.type = hollowGlow != null ? Image.Type.Sliced : Image.Type.Simple;
                plaque.SelectionGlow.fillCenter = false;

                if (resolvedSerif != null) plaque.TitleText.font = resolvedSerif;
                if (resolvedSans != null) plaque.SubText.font = resolvedSans;

                if (!string.IsNullOrEmpty(plaque.SuitCode) && _catalog != null)
                {
                    Sprite suitSprite = _catalog.GetSuitSprite(plaque.SuitCode);
                    plaque.SuitIcon.sprite = suitSprite;
                    plaque.SuitIcon.enabled = suitSprite != null;
                }
            }
        }

        private void ApplyFontsAndSpritesToCardSlot(CardTileSlot slot)
        {
            if (slot == null) return;

            TMP_FontAsset resolvedSerif = _serifFont != null ? _serifFont : _sansFont;
            TMP_FontAsset resolvedSans = _sansFont != null ? _sansFont : _serifFont;
            TMP_FontAsset resolvedMono = _monoFont != null ? _monoFont : resolvedSans;

            Sprite hollowGlow = _catalog != null
                ? (_catalog.seatHighlightHollow9Slice != null ? _catalog.seatHighlightHollow9Slice : _catalog.cardFrame9Slice)
                : null;
            slot.SelectionGlow.sprite = hollowGlow;
            slot.SelectionGlow.type = hollowGlow != null ? Image.Type.Sliced : Image.Type.Simple;
            slot.SelectionGlow.fillCenter = false;
            slot.SelectionGlow.pixelsPerUnitMultiplier = 2.1f;

            Sprite cardFrame = _catalog != null ? _catalog.cardFrame9Slice : null;
            slot.CardFrame.sprite = cardFrame;
            slot.CardFrame.type = cardFrame != null ? Image.Type.Sliced : Image.Type.Simple;
            slot.CardFrame.pixelsPerUnitMultiplier = 1.95f;
            if (cardFrame == null) slot.CardFrame.color = CuuChauPalette.XuanParchment;

            Sprite backSprite = _catalog != null ? _catalog.cardBackCuuChau : null;
            slot.CardBackImage.sprite = backSprite;
            if (backSprite == null) slot.CardBackImage.color = new Color(0.14f, 0.11f, 0.09f, 0.98f);

            if (resolvedMono != null) slot.RankText.font = resolvedMono;
            if (resolvedSerif != null)
            {
                slot.TitleText.font = resolvedSerif;
                slot.FaceDownSealText.font = resolvedSerif;
            }
            if (resolvedSans != null)
            {
                slot.BottomTagText.font = resolvedSans;
                slot.FaceDownTagText.font = resolvedSans;
            }
        }

        private void ApplyPrimaryButtonVisual(Image img, bool interactable)
        {
            if (img == null) return;
            Sprite primary = _catalog != null ? _catalog.actionButtonPrimary9Slice : null;
            Sprite secondary = _catalog != null ? _catalog.buttonSecondaryEbony9Slice : null;

            if (interactable)
            {
                if (primary != null)
                {
                    img.sprite = primary;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = 1.75f;
                    img.color = Color.white;
                }
                else
                {
                    img.sprite = null;
                    img.type = Image.Type.Simple;
                    img.color = CuuChauPalette.CinnabarPrimary;
                }
            }
            else
            {
                if (secondary != null)
                {
                    img.sprite = secondary;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = 1.75f;
                    img.color = new Color(0.76f, 0.74f, 0.72f, 0.92f);
                }
                else
                {
                    img.sprite = null;
                    img.type = Image.Type.Simple;
                    img.color = CuuChauPalette.ObsidianPlate;
                }
            }
        }

        private void ApplySecondaryButtonVisual(Image img, bool interactable)
        {
            if (img == null) return;
            Sprite secondary = _catalog != null ? _catalog.buttonSecondaryEbony9Slice : null;
            if (secondary != null)
            {
                img.sprite = secondary;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.75f;
                img.color = interactable ? Color.white : new Color(0.72f, 0.70f, 0.68f, 0.88f);
            }
            else
            {
                img.sprite = null;
                img.type = Image.Type.Simple;
                img.color = CuuChauPalette.ObsidianPlate;
            }
        }

        private static void RefreshCardTileGlow(CardTileSlot slot)
        {
            if (slot == null || slot.SelectionGlow == null) return;
            if (slot.IsSelected)
            {
                slot.SelectionGlow.color = SelectedGoldGlow;
            }
            else if (slot.IsHovered && slot.IsInteractable)
            {
                slot.SelectionGlow.color = HoverGoldGlow;
            }
            else
            {
                slot.SelectionGlow.color = Color.clear;
            }
        }

        private static void RefreshSuitPlaqueGlow(SuitPlaqueSlot plaque)
        {
            if (plaque == null || plaque.SelectionGlow == null) return;
            if (plaque.IsSelected)
            {
                plaque.SelectionGlow.color = SelectedGoldGlow;
            }
            else if (plaque.IsHovered)
            {
                plaque.SelectionGlow.color = HoverGoldGlow;
            }
            else
            {
                plaque.SelectionGlow.color = Color.clear;
            }
        }

        private void ShowCardTooltipAboveStage(CardInstanceDto card, float tileLocalX)
        {
            if (card == null || string.IsNullOrWhiteSpace(card.CardKey)) return;

            if (_cachedTooltip == null)
            {
                _cachedTooltip = FindAnyObjectByType<SilkScrollTooltipView>(FindObjectsInactive.Include);
            }
            if (_cachedTooltip == null || _rootRect == null) return;

            RectTransform clampContainer = _cachedTooltip.transform.parent as RectTransform;
            if (clampContainer == null) return;

            CardLoreInfo lore = CuuChauLoreLookup.GetCardInfo(card.CardKey);
            string title = ResolveFullCardNameVi(card);
            string rankStr = EquipmentSlotGrid.FormatCardRank(card.Rank);
            string suitVi = FormatSuitPlainVi(card.Suit);
            string subtitle = (!string.IsNullOrEmpty(rankStr) && !string.IsNullOrEmpty(suitVi))
                ? $"{lore.CategoryVi} · {rankStr} {suitVi}"
                : lore.CategoryVi;

            string glossary = CuuChauLoreLookup.BuildKeywordGlossaryVi(lore.EffectVi);
            string body = string.IsNullOrEmpty(glossary)
                ? lore.EffectVi
                : $"{lore.EffectVi}\n{glossary}";

            Vector3 stageCenterInContainer = clampContainer.InverseTransformPoint(_rootRect.position);
            Vector2 preferredPos = new(stageCenterInContainer.x + tileLocalX, stageCenterInContainer.y + 236f);
            _cachedTooltip.ShowTooltip(title, subtitle, body, preferredPos, clampContainer);
            _showingStageTooltip = true;
        }

        private void HideStageTooltip()
        {
            if (!_showingStageTooltip) return;
            _showingStageTooltip = false;
            if (_cachedTooltip != null)
            {
                _cachedTooltip.Hide();
            }
        }

        private void ClearTileHoverStates()
        {
            for (int i = 0; i < _cardTiles.Count; i++)
            {
                if (_cardTiles[i] != null)
                {
                    _cardTiles[i].IsHovered = false;
                    RefreshCardTileGlow(_cardTiles[i]);
                }
            }
            for (int i = 0; i < _suitPlaques.Length; i++)
            {
                if (_suitPlaques[i] != null)
                {
                    _suitPlaques[i].IsHovered = false;
                    RefreshSuitPlaqueGlow(_suitPlaques[i]);
                }
            }
        }

        private void ApplyCardTileStaggerInitialState(CardTileSlot slot, Vector2 anchoredPos, float scale)
        {
            int idx = _bindTileOrdinal++;
            if (_openedThisCall)
            {
                slot.StaggerDelay = idx * CuuChauMotionTokens.StaggerStageTileStepSec;
                slot.StaggerElapsed = 0f;
                slot.StaggerActive = true;
                if (slot.TileCanvasGroup != null)
                {
                    slot.TileCanvasGroup.alpha = 0f;
                    slot.TileCanvasGroup.interactable = true;
                    slot.TileCanvasGroup.blocksRaycasts = true;
                }
                slot.Rect.anchoredPosition = anchoredPos;
                float startScale = scale * 0.94f;
                slot.Rect.localScale = new Vector3(startScale, startScale, 1f);
                return;
            }

            if (!Application.isPlaying || _reducedMotion || !slot.Root.activeSelf)
            {
                slot.StaggerActive = false;
                if (slot.TileCanvasGroup != null)
                {
                    slot.TileCanvasGroup.alpha = 1f;
                    slot.TileCanvasGroup.interactable = true;
                    slot.TileCanvasGroup.blocksRaycasts = true;
                }
                slot.Rect.anchoredPosition = anchoredPos;
                slot.Rect.localScale = new Vector3(scale, scale, 1f);
            }
            else if (!slot.StaggerActive && slot.TileCanvasGroup != null)
            {
                slot.TileCanvasGroup.alpha = 1f;
            }
        }

        private void SnapAllTileTransformsImmediate()
        {
            if (_rootRect != null) _rootRect.localScale = Vector3.one;
            if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 1f;
            _stageIntroActive = false;
            _stageIntroElapsed = CuuChauMotionTokens.PanelDrawerDurationSec;

            for (int i = 0; i < _cardTiles.Count; i++)
            {
                CardTileSlot slot = _cardTiles[i];
                if (slot == null) continue;
                slot.StaggerActive = false;
                slot.PressFeedback?.ResetImmediate();
                if (slot.TileCanvasGroup != null) slot.TileCanvasGroup.alpha = 1f;
                if (!slot.Root.activeSelf) continue;
                slot.Rect.anchoredPosition = slot.RestPos;
                slot.Rect.localScale = new Vector3(slot.BaseScale, slot.BaseScale, 1f);
                slot.PosVelocity = Vector2.zero;
                slot.ScaleVelocity = 0f;
            }

            for (int i = 0; i < _suitPlaques.Length; i++)
            {
                SuitPlaqueSlot plaque = _suitPlaques[i];
                if (plaque == null) continue;
                plaque.StaggerActive = false;
                plaque.PressFeedback?.ResetImmediate();
                if (plaque.PlaqueCanvasGroup != null) plaque.PlaqueCanvasGroup.alpha = 1f;
                if (!plaque.Root.activeSelf) continue;
                plaque.Rect.anchoredPosition = plaque.RestPos;
                plaque.Rect.localScale = Vector3.one;
                plaque.PosVelocity = Vector2.zero;
                plaque.ScaleVelocity = 0f;
            }
        }

        private void DeactivateAllCardTiles()
        {
            for (int i = 0; i < _cardTiles.Count; i++)
            {
                DeactivateCardTile(_cardTiles[i]);
            }
        }

        private static void DeactivateCardTile(CardTileSlot slot)
        {
            if (slot == null) return;
            slot.BoundTooltipCard = null;
            slot.ClickCallback = null;
            slot.IsHovered = false;
            slot.IsSelected = false;
            if (slot.Root != null && slot.Root.activeSelf)
            {
                slot.Root.SetActive(false);
            }
        }

        private void DeactivateAllSuitPlaques()
        {
            for (int i = 0; i < _suitPlaques.Length; i++)
            {
                SuitPlaqueSlot plaque = _suitPlaques[i];
                if (plaque == null) continue;
                plaque.IsHovered = false;
                plaque.IsSelected = false;
                if (plaque.Root != null && plaque.Root.activeSelf)
                {
                    plaque.Root.SetActive(false);
                }
            }
        }

        private static bool HasValidCard(CardInstanceDto card) =>
            card != null && !string.IsNullOrWhiteSpace(card.CardKey);

        private static string ResolveFullCardNameVi(CardInstanceDto card)
        {
            if (card == null) return string.Empty;
            CardLoreInfo lore = CuuChauLoreLookup.GetCardInfo(card.CardKey);
            if (!string.IsNullOrWhiteSpace(lore.NameVi) &&
                !string.Equals(lore.NameVi, card.CardKey, StringComparison.OrdinalIgnoreCase))
            {
                return lore.NameVi;
            }
            return EquipmentSlotGrid.ResolveDisplayName(card.CardKey, card.NameVi);
        }

        private static string ResolveShortCategoryLabel(string cardKey)
        {
            if (string.IsNullOrWhiteSpace(cardKey)) return "Cơ Bản";
            (CardCategoryTone tone, string fullTag) = CuuChauPalette.ResolveCardHeaderTag(cardKey);
            int dotIdx = fullTag.IndexOf('·');
            if (dotIdx > 0)
            {
                return fullTag.Substring(0, dotIdx).Trim();
            }

            return tone switch
            {
                CardCategoryTone.Scroll => "Cẩm Nang",
                CardCategoryTone.Delayed => "Cẩm Nang Chờ",
                CardCategoryTone.Equip => "Trang Bị",
                _ => "Cơ Bản",
            };
        }

        private static string FormatSuitPlainVi(string suit)
        {
            if (string.IsNullOrWhiteSpace(suit)) return string.Empty;
            return suit.Trim().ToUpperInvariant() switch
            {
                "SPADE" => "Chất Bích",
                "CLUB" => "Chất Chuồn",
                "HEART" => "Chất Cơ",
                "DIAMOND" => "Chất Rô",
                _ => string.Empty,
            };
        }

        private static void StretchFull(RectTransform rt, float insetX, float insetY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(insetX, insetY);
            rt.offsetMax = new Vector2(-insetX, -insetY);
        }
    }
}
