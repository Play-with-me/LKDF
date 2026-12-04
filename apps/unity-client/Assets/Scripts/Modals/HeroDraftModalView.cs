using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using CuuChau.Data;
using CuuChau.Net;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CuuChau.Modals
{
    /// <summary>
    /// Nguyên thủy uGUI + TMPro dùng chung nội bộ cho 4 hộp thoại Modal
    /// (Phương án 1: Huyền Mộc Đồng Cổ &amp; Công Bút Điểm Kim · Bảng màu Tông Môn Choice A).
    /// </summary>
    internal static class ModalUiKit
    {
        public static readonly Color BackdropDimColor = new(0.020f, 0.016f, 0.014f, 0.82f);
        public static readonly Color ObsidianPanelColor = new(0.055f, 0.045f, 0.038f, 0.96f);
        public static readonly Color ObsidianSubCardColor = new(0.082f, 0.068f, 0.056f, 0.96f);
        public static readonly Color ObsidianInsetColor = new(0.038f, 0.032f, 0.028f, 0.95f);
        public static readonly Color BronzeBorderColor = new(0.557f, 0.424f, 0.216f, 0.72f); // #8E6C37 @ 0.72
        public static readonly Color BronzeMutedColor = new(0.557f, 0.424f, 0.216f, 0.55f);  // #8E6C37 @ 0.55
        public static readonly Color BronzeSubtleColor = new(0.557f, 0.424f, 0.216f, 0.36f); // #8E6C37 @ 0.36
        public static readonly Color GoldIvoryColor = new(0.961f, 0.890f, 0.671f, 1f);
        public static readonly Color BodyIvoryColor = new(0.930f, 0.890f, 0.812f, 1f);
        public static readonly Color MutedSandColor = new(0.765f, 0.694f, 0.565f, 1f);
        public static readonly Color CinnabarFillColor = new(0.620f, 0.169f, 0.145f, 0.96f);
        public static readonly Color CinnabarTextColor = new(1.000f, 0.961f, 0.875f, 1f);
        public static readonly Color SecondaryBtnColor = new(0.125f, 0.098f, 0.078f, 0.96f);
        public static readonly Color ActiveChipFillColor = new(0.280f, 0.205f, 0.110f, 0.98f);
        public static readonly Color DangerBtnColor = new(0.420f, 0.105f, 0.098f, 0.96f);
        public static readonly Color EmeraldAccentColor = new(0.361f, 0.878f, 0.710f, 1f);   // #5CE0B5
        public static readonly Color AmberAccentColor = new(0.957f, 0.635f, 0.380f, 1f);     // #F4A261
        public static readonly Color CrimsonAccentColor = new(0.940f, 0.380f, 0.340f, 1f);

        // Choice A — 4-Faction Accent & Badge Colors
        public static readonly Color FactionThanhVanAccent = new(0.361f, 0.878f, 0.710f, 1f); // #5CE0B5
        public static readonly Color FactionThanhVanBadge = new(0.082f, 0.259f, 0.212f, 0.95f); // #154236
        public static readonly Color FactionHuyenThietAccent = new(0.478f, 0.706f, 0.961f, 1f); // #7AB4F5
        public static readonly Color FactionHuyenThietBadge = new(0.090f, 0.196f, 0.322f, 0.95f); // #173252
        public static readonly Color FactionXichDiemAccent = new(0.973f, 0.486f, 0.455f, 1f); // #F87C74
        public static readonly Color FactionXichDiemBadge = new(0.290f, 0.098f, 0.090f, 0.95f); // #4A1917
        public static readonly Color FactionUMinhAccent = new(0.796f, 0.835f, 0.882f, 1f); // #CBD5E1
        public static readonly Color FactionUMinhBadge = new(0.149f, 0.180f, 0.231f, 0.95f); // #262E3B

        public static RectTransform EnsureRootStretch(GameObject go)
        {
            var rt = go.transform as RectTransform;
            if (rt == null) rt = go.AddComponent<RectTransform>();
            StretchFull(rt, 0f, 0f);
            return rt;
        }

        public static void StretchFull(RectTransform rt, float insetX, float insetY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(insetX, insetY);
            rt.offsetMax = new Vector2(-insetX, -insetY);
        }

        public static RectTransform CreateModalShell(
            RectTransform root,
            string panelName,
            Vector2 panelSize,
            VisualCatalogSO catalog,
            out RectTransform innerBody)
        {
            var backdropImg = root.GetComponent<Image>();
            if (backdropImg == null) backdropImg = root.gameObject.AddComponent<Image>();
            backdropImg.color = BackdropDimColor;
            backdropImg.raycastTarget = true;

            var panelGo = new GameObject(panelName, typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(root, false);
            var panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = panelSize;

            var borderImg = panelGo.GetComponent<Image>();
            Sprite frameSprite = catalog != null ? catalog.seatFrame9Slice : null;
            if (frameSprite != null)
            {
                borderImg.sprite = frameSprite;
                borderImg.type = Image.Type.Sliced;
                borderImg.color = Color.white;
            }
            else
            {
                borderImg.color = BronzeBorderColor;
            }
            borderImg.raycastTarget = true;

            var innerGo = new GameObject("ObsidianInner", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(panelRt, false);
            innerBody = innerGo.GetComponent<RectTransform>();
            StretchFull(innerBody, 6f, 6f);
            var innerImg = innerGo.GetComponent<Image>();
            innerImg.color = ObsidianPanelColor;
            innerImg.raycastTarget = false;

            return panelRt;
        }

        public static GameObject CreateBorderedBox(
            string name,
            Transform parent,
            Color innerColor,
            Color borderColor,
            float borderThickness,
            out RectTransform innerRt)
        {
            var outerGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            outerGo.transform.SetParent(parent, false);
            var outerImg = outerGo.GetComponent<Image>();
            outerImg.color = borderColor;
            outerImg.raycastTarget = false;

            var innerGo = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(outerGo.transform, false);
            innerRt = innerGo.GetComponent<RectTransform>();
            StretchFull(innerRt, borderThickness, borderThickness);
            var innerImg = innerGo.GetComponent<Image>();
            innerImg.color = innerColor;
            innerImg.raycastTarget = false;

            return outerGo;
        }

        public static TextMeshProUGUI CreateTmp(
            string name,
            Transform parent,
            TMP_FontAsset font,
            float fontSize,
            Color color,
            FontStyles style = FontStyles.Normal,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft,
            bool wrap = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = Mathf.Max(15f, fontSize);
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.richText = true;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button CreatePrimaryButton(
            string name,
            Transform parent,
            VisualCatalogSO catalog,
            TMP_FontAsset font,
            string label,
            float fontSize,
            Action onClick,
            out TextMeshProUGUI labelTmp)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            Sprite btnSprite = catalog != null ? catalog.actionButtonPrimary9Slice : null;
            if (btnSprite != null)
            {
                img.sprite = btnSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = CinnabarFillColor;
            }

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            labelTmp = CreateTmp(
                "Label",
                go.transform,
                font,
                Mathf.Max(16f, fontSize),
                CinnabarTextColor,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                wrap: false);
            StretchFull(labelTmp.rectTransform, 16f, 4f);
            labelTmp.text = label;
            return btn;
        }

        public static Button CreateSecondaryButton(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string label,
            float fontSize,
            Color bgColor,
            Action onClick,
            out Image bgImg,
            out TextMeshProUGUI labelTmp,
            VisualCatalogSO catalog = null,
            string optionalCatalogSpriteField = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var borderImg = go.GetComponent<Image>();
            borderImg.color = BronzeMutedColor;

            var innerGo = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(go.transform, false);
            StretchFull(innerGo.GetComponent<RectTransform>(), 1f, 1f);
            bgImg = innerGo.GetComponent<Image>();

            Sprite customSprite = !string.IsNullOrEmpty(optionalCatalogSpriteField)
                ? TryGetCatalogSprite(catalog, optionalCatalogSpriteField)
                : null;
            if (customSprite != null)
            {
                borderImg.color = Color.clear;
                StretchFull(innerGo.GetComponent<RectTransform>(), 0f, 0f);
                bgImg.sprite = customSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.pixelsPerUnitMultiplier = 1.75f;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.color = bgColor;
            }
            bgImg.raycastTarget = false;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = customSprite != null ? bgImg : borderImg;
            btn.onClick.AddListener(() => onClick?.Invoke());

            labelTmp = CreateTmp(
                "Label",
                go.transform,
                font,
                Mathf.Max(15f, fontSize),
                GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                wrap: false);
            labelTmp.enableAutoSizing = true;
            labelTmp.fontSizeMin = 12.5f;
            labelTmp.fontSizeMax = Mathf.Max(15f, fontSize);
            StretchFull(labelTmp.rectTransform, 10f, 3f);
            labelTmp.text = label;
            return btn;
        }

        public static ScrollRect CreateVerticalScrollArea(
            string name,
            Transform parent,
            float spacing,
            RectOffset padding,
            out RectTransform contentRect)
        {
            var scrollGo = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(RectMask2D),
                typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);

            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollGo.GetComponent<Image>().color = ObsidianInsetColor;

            var contentGo = new GameObject(
                "Content",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollRt, false);

            contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            var layout = contentGo.GetComponent<VerticalLayoutGroup>();
            layout.padding = padding;
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = scrollRt;
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 32f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            return scroll;
        }

        public static Sprite ResolveHeroSprite(VisualCatalogSO catalog, HeroLoreInfo info)
        {
            if (catalog == null) return null;

            HeroPortraitEntry? entry = catalog.FindHero(info.HeroId);
            if (!entry.HasValue && !string.IsNullOrEmpty(info.LegacyId))
            {
                entry = catalog.FindHero(info.LegacyId);
            }
            if (!entry.HasValue && info.HeroId == "trieu_thien_hanh")
            {
                entry = catalog.FindHero("zhao_yun");
            }
            if (!entry.HasValue) return null;

            return entry.Value.fullComposite != null
                ? entry.Value.fullComposite
                : (entry.Value.foregroundLayer != null ? entry.Value.foregroundLayer : entry.Value.backgroundLayer);
        }

        public static Color GetFactionAccentColor(string factionCode)
        {
            if (string.IsNullOrWhiteSpace(factionCode)) return FactionUMinhAccent;
            return factionCode.Trim().ToUpperInvariant() switch
            {
                "SHU" or "THANH_VAN" or "THIEN_KIEM" => FactionThanhVanAccent,
                "WEI" or "HUYEN_THIET" => FactionHuyenThietAccent,
                "WU" or "XICH_DIEM" or "GIANG_NAM" => FactionXichDiemAccent,
                _ => FactionUMinhAccent,
            };
        }

        public static Color GetFactionBadgeBgColor(string factionCode)
        {
            if (string.IsNullOrWhiteSpace(factionCode)) return FactionUMinhBadge;
            return factionCode.Trim().ToUpperInvariant() switch
            {
                "SHU" or "THANH_VAN" or "THIEN_KIEM" => FactionThanhVanBadge,
                "WEI" or "HUYEN_THIET" => FactionHuyenThietBadge,
                "WU" or "XICH_DIEM" or "GIANG_NAM" => FactionXichDiemBadge,
                _ => FactionUMinhBadge,
            };
        }

        public static string GetFactionAccentHex(string factionCode)
        {
            if (string.IsNullOrWhiteSpace(factionCode)) return "#CBD5E1";
            return factionCode.Trim().ToUpperInvariant() switch
            {
                "SHU" or "THANH_VAN" or "THIEN_KIEM" => "#5CE0B5",
                "WEI" or "HUYEN_THIET" => "#7AB4F5",
                "WU" or "XICH_DIEM" or "GIANG_NAM" => "#F87C74",
                _ => "#CBD5E1",
            };
        }

        public static string FormatStars(int count, TMP_FontAsset font)
        {
            int clamped = Mathf.Clamp(count, 1, 3);
            bool hasStar = font != null && font.HasCharacter('\u2605', true);
            return new string(hasStar ? '\u2605' : '•', clamped);
        }

        public static string FormatDifficultyRichText(int difficulty, TMP_FontAsset font)
        {
            int d = Mathf.Clamp(difficulty, 1, 3);
            string stars = FormatStars(d, font);
            return d switch
            {
                1 => $"<color=#5CE0B5>{stars} Cơ Bản</color>",
                2 => $"<color=#F5D57A>{stars} Chiến Thuật</color>",
                _ => $"<color=#F4A261>{stars} Cao Thủ</color>",
            };
        }

        public static Sprite TryGetCatalogSprite(VisualCatalogSO catalog, string fieldName)
        {
            if (catalog == null || string.IsNullOrEmpty(fieldName)) return null;
            FieldInfo fi = typeof(VisualCatalogSO).GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
            return fi != null ? fi.GetValue(catalog) as Sprite : null;
        }

        public static string BuildMonogram(string nameVi)
        {
            if (string.IsNullOrWhiteSpace(nameVi)) return "CC";
            string[] parts = nameVi.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[parts.Length - 1][0])}";
            }
            return nameVi.Substring(0, Mathf.Min(2, nameVi.Length)).ToUpperInvariant();
        }
    }

    /// <summary>
    /// Màn lật thẻ Chọn Hiệp Khách 2.5D (3 thẻ thường hoặc 5 thẻ cho Chủ Công):
    /// - Bảng màu Tông Môn Choice A 100%, ấn triện Tông Môn đặt gọn trong khung an toàn không đè viền thẻ.
    /// - Hiển thị Độ khó + Vai trò trên từng thẻ, cộng máu Chủ Công (`MaxHp -> MaxHp + 1 Máu (+1 Chủ Công)`) và nhãn `Hợp Chủ Công`.
    /// - Cảnh báo rõ `[Chiêu Minh Chủ chỉ mở khi bạn là Chủ Công]` khi người xem không phải Chủ Công.
    /// - Hộp soi chi tiết kỹ năng kèm `Mẹo chơi` + Giải nghĩa thuật ngữ tự động, nút `[Sổ Tay (Tab)]`, phím tắt `1..5` + `Enter`/`Space`,
    ///   và bảng Tóm tắt 4 Thân Phận ngay trong lúc chờ Chủ Công chọn tướng.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeroDraftModalView : MonoBehaviour
    {
        private const float FlipDurationSec = 0.42f;
        private const float FlipStaggerSec = 0.08f;

        private sealed class DraftCardSlot
        {
            public string HeroId;
            public HeroLoreInfo Lore;
            public RectTransform Root;
            public RectTransform FlipBody;
            public GameObject BackFace;
            public GameObject FrontFace;
            public Image FrameImage;
            public Image SelectionBorder;
            public Image PortraitImage;
            public TextMeshProUGUI MonogramText;
            public Image FactionSealImage;
            public TextMeshProUGUI NameText;
            public TextMeshProUGUI MetaText;
            public Button Button;
            public float FlipDelay;
            public float FlipElapsed;
            public bool FlipFinished;
        }

        private sealed class RoleGuideCard
        {
            public string IdentityKey;
            public Image BorderImage;
        }

        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private bool _initialized;
        private bool _reducedMotion;

        private RectTransform _rootRect;
        private TextMeshProUGUI _identityBannerText;
        private TextMeshProUGUI _timerProgressText;
        private Button _handbookBtn;
        private Button _leaveMatchBtn;
        private RectTransform _cardsRowRect;
        private GameObject _waitingPanelObj;
        private TextMeshProUGUI _waitingHeadlineText;
        private readonly List<RoleGuideCard> _roleGuideCards = new();

        private TextMeshProUGUI _detailTitleText;
        private TextMeshProUGUI _detailDescText;
        private SkillCardPreviewPopover _cardPreviewPopover;
        private Button _confirmButton;
        private CanvasGroup _confirmButtonGroup;
        private TextMeshProUGUI _confirmButtonLabel;

        private readonly List<DraftCardSlot> _slots = new();
        private string _focusedHeroId;
        private string _confirmedHeroId;
        private string _viewerIdentity = "UNKNOWN";
        private bool _isViewerLord;
        private float _remainingSeconds;
        private int _readyCount;
        private int _totalSeatCount;
        private int _explicitTotalSeatCount;
        private bool _countdownActive;
        private CuuChau.Match.CuuChauMatchDirector _cachedDirector;

        public event Action<string> OnHeroSelected;
        public event Action OnOpenHandbookRequested;
        public event Action OnLeaveMatchRequested;

        public void InitializeView(
            VisualCatalogSO catalog,
            TMP_FontAsset serifFont,
            TMP_FontAsset sansFont,
            TMP_FontAsset monoFont)
        {
            _catalog = catalog;
            _serifFont = serifFont;
            _sansFont = sansFont;
            _monoFont = monoFont;
            if (_initialized) return;

            BuildHierarchy();
            _initialized = true;
            SetVisible(false);
        }

        public void SetVisible(bool visible)
        {
            if (!_initialized) InitializeView(_catalog, _serifFont, _sansFont, _monoFont);
            if (!visible) _cardPreviewPopover?.Hide();
            gameObject.SetActive(visible);
            if (visible)
            {
                transform.SetAsLastSibling();
            }
        }

        public void SetReducedMotion(bool enabled)
        {
            _reducedMotion = enabled;
            if (_reducedMotion)
            {
                SnapAllCardsFaceUp();
            }
        }

        public void SetTotalSeatCount(int totalSeats)
        {
            _explicitTotalSeatCount = Mathf.Clamp(totalSeats, 4, 8);
            _totalSeatCount = Mathf.Max(_readyCount, _explicitTotalSeatCount);
            UpdateTimerAndProgressText();
        }

        public void BindDraft(HeroDraftViewDto draft, PublicPlayerViewDto mySeat, float remainingSeconds)
        {
            BindDraftInternal(draft, mySeat, remainingSeconds, explicitTotalSeats: 0);
        }

        public void BindDraft(HeroDraftViewDto draft, PublicPlayerViewDto mySeat, float remainingSeconds, int totalSeatCount)
        {
            BindDraftInternal(draft, mySeat, remainingSeconds, Mathf.Max(0, totalSeatCount));
        }

        private void BindDraftInternal(HeroDraftViewDto draft, PublicPlayerViewDto mySeat, float remainingSeconds, int explicitTotalSeats)
        {
            if (!_initialized) InitializeView(_catalog, _serifFont, _sansFont, _monoFont);

            _remainingSeconds = Mathf.Max(0f, remainingSeconds);
            _countdownActive = draft != null && draft.Stage != "COMPLETED";

            _viewerIdentity = mySeat != null && !string.IsNullOrWhiteSpace(mySeat.Identity)
                ? mySeat.Identity.Trim().ToUpperInvariant()
                : "UNKNOWN";
            _isViewerLord = _viewerIdentity == "LORD"
                || (draft != null && mySeat != null && draft.LordSeatIndex >= 0 && mySeat.SeatIndex == draft.LordSeatIndex);

            string effectiveIdentity = _isViewerLord ? "LORD" : _viewerIdentity;
            string idName = CuuChauLoreLookup.GetIdentityNameVi(effectiveIdentity);
            string idGoal = CuuChauLoreLookup.GetIdentityGoalVi(effectiveIdentity);
            if (_identityBannerText != null)
            {
                string lordBonus = _isViewerLord ? " (+1 Máu tối đa)" : string.Empty;
                _identityBannerText.text = string.IsNullOrEmpty(idGoal)
                    ? $"Vai trò của bạn: {idName}{lordBonus}"
                    : $"Vai trò của bạn: {idName}{lordBonus} · {idGoal}";
            }

            HighlightViewerRoleCard(effectiveIdentity);

            _readyCount = draft != null && draft.ReadySeats != null ? draft.ReadySeats.Count : 0;
            _totalSeatCount = ResolveTrueSeatCount(draft, mySeat, explicitTotalSeats);
            UpdateTimerAndProgressText();

            _confirmedHeroId = draft != null ? draft.MySelectedHero : null;
            List<string> candidates = draft != null && draft.MyCandidates != null
                ? draft.MyCandidates
                : new List<string>();

            RebuildCandidateCards(candidates, draft != null ? draft.Stage : string.Empty);
        }

        private int ResolveTrueSeatCount(HeroDraftViewDto draft, PublicPlayerViewDto mySeat, int explicitTotalSeats)
        {
            if (explicitTotalSeats > 0)
            {
                _explicitTotalSeatCount = explicitTotalSeats;
                return Mathf.Max(_readyCount, explicitTotalSeats);
            }

            if (_cachedDirector == null)
            {
                _cachedDirector = FindAnyObjectByType<CuuChau.Match.CuuChauMatchDirector>(FindObjectsInactive.Include);
            }

            int liveCount = 0;
            RoomViewerPayload latest = _cachedDirector != null ? _cachedDirector.LatestPayload : null;
            if (latest?.PlayerView?.Players != null && latest.PlayerView.Players.Count > 0)
            {
                liveCount = latest.PlayerView.Players.Count;
            }
            else if (latest?.RoomState?.Seats != null && latest.RoomState.Seats.Count > 0)
            {
                liveCount = latest.RoomState.Seats.Count;
            }

            if (liveCount > 0)
            {
                _explicitTotalSeatCount = 0;
                return Mathf.Max(_readyCount, liveCount);
            }

            if (_explicitTotalSeatCount > 0)
            {
                return Mathf.Max(_readyCount, _explicitTotalSeatCount);
            }

            int inferred = Mathf.Max(_readyCount, 4);
            if (mySeat != null)
            {
                inferred = Mathf.Max(inferred, mySeat.SeatIndex + 1);
            }
            if (draft != null)
            {
                inferred = Mathf.Max(inferred, draft.LordSeatIndex + 1);
                if (draft.ReadySeats != null)
                {
                    for (int i = 0; i < draft.ReadySeats.Count; i++)
                    {
                        inferred = Mathf.Max(inferred, draft.ReadySeats[i] + 1);
                    }
                }
            }
            return inferred;
        }

        public void PopulateDemoPreview()
        {
            if (!_initialized) InitializeView(_catalog, _serifFont, _sansFont, _monoFont);

            var demoDraft = new HeroDraftViewDto
            {
                Stage = "LORD_SELECTING",
                LordSeatIndex = 0,
                MyCandidates = new List<string>
                {
                    "lam_thanh_vu",
                    "han_thiet_phong",
                    "viem_liet_vuong",
                    "trieu_thien_hanh",
                    "tham_tinh_ha",
                },
                MySelectedHero = null,
                ReadySeats = new List<int> { 1, 2 },
            };

            var demoSeat = new PublicPlayerViewDto
            {
                SeatIndex = 0,
                DisplayName = "Minh Chủ",
                Identity = "LORD",
                IsIdentityRevealed = true,
            };

            BindDraft(demoDraft, demoSeat, 26f, 6);
            FocusHero("lam_thanh_vu");
        }

        private void Update()
        {
            if (!_initialized || !gameObject.activeInHierarchy) return;

            float dt = Time.unscaledDeltaTime;

            if (_countdownActive && _remainingSeconds > 0f)
            {
                int prevSec = Mathf.CeilToInt(_remainingSeconds);
                _remainingSeconds = Mathf.Max(0f, _remainingSeconds - dt);
                int nextSec = Mathf.CeilToInt(_remainingSeconds);
                if (nextSec != prevSec)
                {
                    UpdateTimerAndProgressText();
                }
            }

            if (!_reducedMotion)
            {
                for (int i = 0; i < _slots.Count; i++)
                {
                    TickCardFlip(_slots[i], dt);
                }
            }

            HandleDraftKeyboardShortcuts();
        }

        private void HandleDraftKeyboardShortcuts()
        {
#if ENABLE_INPUT_SYSTEM
            if (_slots.Count == 0 || !string.IsNullOrEmpty(_confirmedHeroId)) return;
            if (IsAnotherOverlayAboveUs() || IsInputFieldFocused()) return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            int pickIdx = -1;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) pickIdx = 0;
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) pickIdx = 1;
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) pickIdx = 2;
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) pickIdx = 3;
            else if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) pickIdx = 4;

            if (pickIdx >= 0 && pickIdx < _slots.Count)
            {
                FocusHero(_slots[pickIdx].HeroId);
                return;
            }

            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            {
                if (_confirmButton != null && _confirmButton.interactable)
                {
                    HandleConfirmClicked();
                }
            }
#endif
        }

        private bool IsAnotherOverlayAboveUs()
        {
            Transform parent = transform.parent;
            if (parent == null) return false;
            int myIdx = transform.GetSiblingIndex();
            for (int i = myIdx + 1; i < parent.childCount; i++)
            {
                Transform sib = parent.GetChild(i);
                if (sib != null && sib.gameObject.activeInHierarchy)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsInputFieldFocused()
        {
            if (EventSystem.current == null) return false;
            GameObject sel = EventSystem.current.currentSelectedGameObject;
            return sel != null && sel.GetComponent<TMP_InputField>() != null;
        }

        private void BuildHierarchy()
        {
            _rootRect = ModalUiKit.EnsureRootStretch(gameObject);
            ModalUiKit.CreateModalShell(
                _rootRect,
                "HeroDraftPanel",
                new Vector2(1300f, 748f),
                _catalog,
                out RectTransform inner);

            // 1. Header Banner: Title + Identity Goal + Timer + [Sổ Tay (Tab)]
            GameObject headerBox = ModalUiKit.CreateBorderedBox(
                "DraftHeader",
                inner,
                ModalUiKit.ObsidianInsetColor,
                ModalUiKit.BronzeSubtleColor,
                1f,
                out RectTransform headerRt);
            var headerOuterRt = headerBox.GetComponent<RectTransform>();
            headerOuterRt.anchorMin = new Vector2(0f, 1f);
            headerOuterRt.anchorMax = new Vector2(1f, 1f);
            headerOuterRt.pivot = new Vector2(0.5f, 1f);
            headerOuterRt.anchoredPosition = new Vector2(0f, -14f);
            headerOuterRt.sizeDelta = new Vector2(-32f, 78f);

            var titleTmp = ModalUiKit.CreateTmp(
                "DraftTitle",
                headerRt,
                _serifFont != null ? _serifFont : _sansFont,
                23f,
                ModalUiKit.GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.TopLeft);
            titleTmp.rectTransform.anchorMin = new Vector2(0f, 0.50f);
            titleTmp.rectTransform.anchorMax = new Vector2(0.47f, 1f);
            titleTmp.rectTransform.offsetMin = new Vector2(18f, 2f);
            titleTmp.rectTransform.offsetMax = new Vector2(-8f, -6f);
            titleTmp.text = "CHỌN HIỆP KHÁCH XUẤT CHIẾN";

            _identityBannerText = ModalUiKit.CreateTmp(
                "IdentityBanner",
                headerRt,
                _sansFont != null ? _sansFont : _serifFont,
                16.5f,
                ModalUiKit.AmberAccentColor,
                FontStyles.Bold,
                TextAlignmentOptions.BottomLeft);
            _identityBannerText.enableAutoSizing = true;
            _identityBannerText.fontSizeMin = 14f;
            _identityBannerText.fontSizeMax = 16.5f;
            _identityBannerText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _identityBannerText.rectTransform.anchorMax = new Vector2(0.64f, 0.52f);
            _identityBannerText.rectTransform.offsetMin = new Vector2(18f, 6f);
            _identityBannerText.rectTransform.offsetMax = new Vector2(-8f, -2f);
            _identityBannerText.text = "Vai trò của bạn: Chủ Công (+1 Máu tối đa) · Hạ toàn bộ Nghĩa Quân & Ám Ảnh";

            _timerProgressText = ModalUiKit.CreateTmp(
                "TimerProgress",
                headerRt,
                _monoFont != null ? _monoFont : _sansFont,
                17f,
                ModalUiKit.GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineRight);
            _timerProgressText.enableAutoSizing = true;
            _timerProgressText.fontSizeMin = 13.5f;
            _timerProgressText.fontSizeMax = 16.5f;
            _timerProgressText.rectTransform.anchorMin = new Vector2(0.475f, 0.42f);
            _timerProgressText.rectTransform.anchorMax = new Vector2(0.736f, 0.98f);
            _timerProgressText.rectTransform.offsetMin = new Vector2(6f, 6f);
            _timerProgressText.rectTransform.offsetMax = new Vector2(-10f, -6f);
            _timerProgressText.text = "Còn 30s · Sẵn sàng: 0/4 ghế";

            _handbookBtn = ModalUiKit.CreateSecondaryButton(
                "DraftHandbookBtn",
                headerRt,
                _sansFont != null ? _sansFont : _serifFont,
                "Sổ Tay (Tab)",
                15f,
                ModalUiKit.SecondaryBtnColor,
                () => OnOpenHandbookRequested?.Invoke(),
                out _,
                out _,
                _catalog,
                "buttonSecondaryEbony9Slice");
            var hbRt = _handbookBtn.GetComponent<RectTransform>();
            hbRt.anchorMin = new Vector2(0.742f, 0.16f);
            hbRt.anchorMax = new Vector2(0.864f, 0.84f);
            hbRt.offsetMin = Vector2.zero;
            hbRt.offsetMax = Vector2.zero;

            _leaveMatchBtn = ModalUiKit.CreateSecondaryButton(
                "DraftLeaveMatchBtn",
                headerRt,
                _sansFont != null ? _sansFont : _serifFont,
                "Rời Trận",
                15f,
                ModalUiKit.DangerBtnColor,
                () => OnLeaveMatchRequested?.Invoke(),
                out _,
                out _,
                _catalog,
                "buttonDanger9Slice");
            var leaveRt = _leaveMatchBtn.GetComponent<RectTransform>();
            leaveRt.anchorMin = new Vector2(0.872f, 0.16f);
            leaveRt.anchorMax = new Vector2(0.990f, 0.84f);
            leaveRt.offsetMin = Vector2.zero;
            leaveRt.offsetMax = new Vector2(-10f, 0f);

            // 2. Candidate Cards Row (supports 3 or 5 cards cleanly)
            var rowGo = new GameObject("CardsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowGo.transform.SetParent(inner, false);
            _cardsRowRect = rowGo.GetComponent<RectTransform>();
            _cardsRowRect.anchorMin = new Vector2(0f, 0.42f);
            _cardsRowRect.anchorMax = new Vector2(1f, 0.865f);
            _cardsRowRect.offsetMin = new Vector2(20f, 0f);
            _cardsRowRect.offsetMax = new Vector2(-20f, 0f);

            var rowLayout = rowGo.GetComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 16f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = false;
            rowLayout.childControlHeight = false;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            // 2b. Waiting Panel with 4-Identity Win-Condition Quick Guide (for non-lord players during LORD_SELECTING)
            BuildWaitingRoleGuidePanel(inner);

            // 3. Bottom Skill Inspector + Primary Cinnabar Confirm Button
            GameObject detailBox = ModalUiKit.CreateBorderedBox(
                "SkillInspectorBox",
                inner,
                ModalUiKit.ObsidianInsetColor,
                ModalUiKit.BronzeSubtleColor,
                1f,
                out RectTransform detailRt);
            var detailOuterRt = detailBox.GetComponent<RectTransform>();
            detailOuterRt.anchorMin = new Vector2(0f, 0f);
            detailOuterRt.anchorMax = new Vector2(0.695f, 0.405f);
            detailOuterRt.offsetMin = new Vector2(18f, 16f);
            detailOuterRt.offsetMax = new Vector2(-10f, -6f);

            _detailTitleText = ModalUiKit.CreateTmp(
                "DetailTitle",
                detailRt,
                _serifFont != null ? _serifFont : _sansFont,
                19f,
                ModalUiKit.GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft);
            _detailTitleText.enableAutoSizing = true;
            _detailTitleText.fontSizeMin = 12.5f;
            _detailTitleText.fontSizeMax = 17.5f;
            _detailTitleText.rectTransform.anchorMin = new Vector2(0f, 0.78f);
            _detailTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _detailTitleText.rectTransform.offsetMin = new Vector2(16f, 2f);
            _detailTitleText.rectTransform.offsetMax = new Vector2(-16f, -4f);

            _detailDescText = ModalUiKit.CreateTmp(
                "DetailDesc",
                detailRt,
                _sansFont != null ? _sansFont : _serifFont,
                16f,
                ModalUiKit.BodyIvoryColor,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                wrap: true);
            _detailDescText.enableAutoSizing = true;
            _detailDescText.fontSizeMin = 13.5f;
            _detailDescText.fontSizeMax = 16f;
            _detailDescText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _detailDescText.rectTransform.anchorMax = new Vector2(1f, 0.78f);
            _detailDescText.rectTransform.offsetMin = new Vector2(16f, 8f);
            _detailDescText.rectTransform.offsetMax = new Vector2(-16f, -2f);
            _detailDescText.lineSpacing = 3f;

            var previewGo = new GameObject("SkillCardPreviewPopover", typeof(RectTransform), typeof(SkillCardPreviewPopover));
            previewGo.transform.SetParent(_rootRect, false);
            _cardPreviewPopover = previewGo.GetComponent<SkillCardPreviewPopover>();
            _cardPreviewPopover.Initialize(_rootRect, _catalog, _serifFont, _sansFont);
            _cardPreviewPopover.BindRelay(_detailDescText);

            // Right Action Column: Shortcut Hint + Confirm CTA
            var shortcutHint = ModalUiKit.CreateTmp(
                "DraftShortcutHint",
                inner,
                _sansFont != null ? _sansFont : _serifFont,
                15.5f,
                ModalUiKit.MutedSandColor,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                wrap: true);
            shortcutHint.rectTransform.anchorMin = new Vector2(0.705f, 0.22f);
            shortcutHint.rectTransform.anchorMax = new Vector2(1f, 0.38f);
            shortcutHint.rectTransform.offsetMin = new Vector2(4f, 0f);
            shortcutHint.rectTransform.offsetMax = new Vector2(-18f, 0f);
            shortcutHint.text = "Phím 1–5: Xem nhanh thẻ Hiệp Khách\nEnter / Space: Xác nhận xuất chiến";

            _confirmButton = ModalUiKit.CreatePrimaryButton(
                "ConfirmHeroButton",
                inner,
                _catalog,
                _serifFont != null ? _serifFont : _sansFont,
                "Chọn Hiệp Khách",
                19f,
                HandleConfirmClicked,
                out _confirmButtonLabel);
            _confirmButtonLabel.enableAutoSizing = true;
            _confirmButtonLabel.fontSizeMin = 15.5f;
            _confirmButtonLabel.fontSizeMax = 19.5f;
            var confirmRt = _confirmButton.GetComponent<RectTransform>();
            confirmRt.anchorMin = new Vector2(0.705f, 0f);
            confirmRt.anchorMax = new Vector2(1f, 0f);
            confirmRt.pivot = new Vector2(0.5f, 0f);
            confirmRt.anchoredPosition = new Vector2(-8f, 22f);
            confirmRt.sizeDelta = new Vector2(-20f, 84f);
            _confirmButtonGroup = _confirmButton.gameObject.AddComponent<CanvasGroup>();
        }

        private void BuildWaitingRoleGuidePanel(RectTransform inner)
        {
            _waitingPanelObj = new GameObject("WaitingRoleGuidePanel", typeof(RectTransform));
            _waitingPanelObj.transform.SetParent(inner, false);
            var panelRt = _waitingPanelObj.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.03f, 0.425f);
            panelRt.anchorMax = new Vector2(0.97f, 0.86f);
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;

            _waitingHeadlineText = ModalUiKit.CreateTmp(
                "WaitingHeadline",
                panelRt,
                _serifFont != null ? _serifFont : _sansFont,
                20f,
                ModalUiKit.GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            _waitingHeadlineText.rectTransform.anchorMin = new Vector2(0f, 0.80f);
            _waitingHeadlineText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _waitingHeadlineText.rectTransform.offsetMin = Vector2.zero;
            _waitingHeadlineText.rectTransform.offsetMax = Vector2.zero;
            _waitingHeadlineText.text = "Đang chờ Chủ Công chọn Hiệp Khách mở đầu ván đấu...";

            var gridGo = new GameObject("RoleGuideGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(panelRt, false);
            var gridRt = gridGo.GetComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(0f, 0.02f);
            gridRt.anchorMax = new Vector2(1f, 0.78f);
            gridRt.offsetMin = Vector2.zero;
            gridRt.offsetMax = Vector2.zero;

            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.spacing = new Vector2(16f, 12f);
            grid.cellSize = new Vector2(588f, 104f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            _roleGuideCards.Clear();
            AddRoleGuideTile(gridRt, "LORD", "Chủ Công (Lộ diện · +1 Máu tối đa)", "Tiêu diệt toàn bộ Nghĩa Quân và Ám Ảnh để giữ vững đại cuộc.", "#F4A261");
            AddRoleGuideTile(gridRt, "LOYALIST", "Hộ Pháp (Ẩn thân phận)", "Bảo vệ Chủ Công sống sót và phối hợp hạ hết Nghĩa Quân, Ám Ảnh.", "#7AB4F5");
            AddRoleGuideTile(gridRt, "REBEL", "Nghĩa Quân (Ẩn thân phận)", "Hợp sức hạ gục Chủ Công để giành chiến thắng ngay lập tức.", "#F87C74");
            AddRoleGuideTile(gridRt, "SPY", "Ám Ảnh (Ẩn thân phận)", "Giữ cân bằng bàn đấu rồi trở thành người duy nhất sống sót cuối cùng.", "#CBD5E1");

            _waitingPanelObj.SetActive(false);
        }

        private void AddRoleGuideTile(Transform parent, string identityKey, string title, string desc, string colorHex)
        {
            GameObject box = ModalUiKit.CreateBorderedBox(
                $"RoleTile_{identityKey}",
                parent,
                ModalUiKit.ObsidianSubCardColor,
                ModalUiKit.BronzeSubtleColor,
                1f,
                out RectTransform tileInner);

            var titleTmp = ModalUiKit.CreateTmp(
                "RoleTitle",
                tileInner,
                _serifFont != null ? _serifFont : _sansFont,
                17f,
                ModalUiKit.GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft);
            titleTmp.rectTransform.anchorMin = new Vector2(0f, 0.56f);
            titleTmp.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            titleTmp.rectTransform.offsetMin = new Vector2(16f, 0f);
            titleTmp.rectTransform.offsetMax = new Vector2(-16f, 0f);
            titleTmp.text = $"<color={colorHex}>{title}</color>";

            var descTmp = ModalUiKit.CreateTmp(
                "RoleDesc",
                tileInner,
                _sansFont != null ? _sansFont : _serifFont,
                16f,
                ModalUiKit.BodyIvoryColor,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                wrap: true);
            descTmp.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            descTmp.rectTransform.anchorMax = new Vector2(1f, 0.56f);
            descTmp.rectTransform.offsetMin = new Vector2(16f, 0f);
            descTmp.rectTransform.offsetMax = new Vector2(-16f, 0f);
            descTmp.text = desc;

            _roleGuideCards.Add(new RoleGuideCard
            {
                IdentityKey = identityKey,
                BorderImage = box.GetComponent<Image>(),
            });
        }

        private void HighlightViewerRoleCard(string identity)
        {
            for (int i = 0; i < _roleGuideCards.Count; i++)
            {
                RoleGuideCard card = _roleGuideCards[i];
                if (card.BorderImage == null) continue;
                bool isMine = string.Equals(card.IdentityKey, identity, StringComparison.OrdinalIgnoreCase);
                card.BorderImage.color = isMine ? ModalUiKit.GoldIvoryColor : ModalUiKit.BronzeSubtleColor;
            }
        }

        private void RebuildCandidateCards(List<string> candidates, string stage)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Root != null)
                {
                    Destroy(_slots[i].Root.gameObject);
                }
            }
            _slots.Clear();

            bool hasCandidates = candidates != null && candidates.Count > 0;
            _cardsRowRect.gameObject.SetActive(hasCandidates);
            if (_waitingPanelObj != null) _waitingPanelObj.SetActive(!hasCandidates);

            if (!hasCandidates)
            {
                if (_waitingHeadlineText != null)
                {
                    string myRoleName = CuuChauLoreLookup.GetIdentityNameVi(_viewerIdentity);
                    _waitingHeadlineText.text = stage == "LORD_SELECTING"
                        ? $"Đang chờ Chủ Công chọn Hiệp Khách mở màn · Bạn giữ vai {myRoleName}"
                        : "Đang chuẩn bị danh sách Hiệp Khách...";
                }
                _focusedHeroId = null;
                UpdateInspectorAndConfirm();
                return;
            }

            float cardWidth = candidates.Count >= 5 ? 228f : 254f;
            float cardHeight = 312f;

            for (int i = 0; i < candidates.Count; i++)
            {
                string heroId = candidates[i];
                DraftCardSlot slot = CreateCardSlot(heroId, i, cardWidth, cardHeight);
                _slots.Add(slot);
            }

            string initialFocus = !string.IsNullOrEmpty(_confirmedHeroId)
                ? _confirmedHeroId
                : candidates[0];
            FocusHero(initialFocus);
        }

        private DraftCardSlot CreateCardSlot(string heroId, int index, float width, float height)
        {
            HeroLoreInfo lore = CuuChauLoreLookup.GetHeroInfo(heroId);
            TMP_FontAsset uiSans = _sansFont != null ? _sansFont : _serifFont;

            var rootGo = new GameObject($"DraftCard_{heroId}", typeof(RectTransform));
            rootGo.transform.SetParent(_cardsRowRect, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(width, height);

            var flipGo = new GameObject("FlipBody", typeof(RectTransform), typeof(Button));
            flipGo.transform.SetParent(rootRt, false);
            var flipRt = flipGo.GetComponent<RectTransform>();
            ModalUiKit.StretchFull(flipRt, 0f, 0f);

            // Selection Glow Border (Sculpted Hollow Antique-Gold 9-Slice!)
            var glowGo = new GameObject("SelectionBorder", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(flipRt, false);
            var glowRt = glowGo.GetComponent<RectTransform>();
            ModalUiKit.StretchFull(glowRt, -6f, -6f);
            var glowImg = glowGo.GetComponent<Image>();
            Sprite hollowGlow = _catalog != null ? _catalog.seatHighlightHollow9Slice : null;
            if (hollowGlow != null)
            {
                glowImg.sprite = hollowGlow;
                glowImg.type = Image.Type.Sliced;
                glowImg.fillCenter = false;
                glowImg.pixelsPerUnitMultiplier = 2.0f;
                glowImg.color = Color.white;
            }
            else
            {
                glowImg.color = ModalUiKit.GoldIvoryColor;
            }
            glowImg.raycastTarget = false;
            glowImg.enabled = false;

            // Back Face (shown while angleY > 90)
            var backGo = new GameObject("CardBackFace", typeof(RectTransform), typeof(Image));
            backGo.transform.SetParent(flipRt, false);
            var backRt = backGo.GetComponent<RectTransform>();
            ModalUiKit.StretchFull(backRt, 0f, 0f);
            backRt.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var backImg = backGo.GetComponent<Image>();
            if (_catalog != null && _catalog.cardBackCuuChau != null)
            {
                backImg.sprite = _catalog.cardBackCuuChau;
                backImg.preserveAspect = false;
                backImg.color = Color.white;
            }
            else
            {
                backImg.color = new Color(0.11f, 0.14f, 0.22f, 1f);
            }

            // Front Face
            var frontGo = new GameObject("CardFrontFace", typeof(RectTransform), typeof(Image));
            frontGo.transform.SetParent(flipRt, false);
            var frontRt = frontGo.GetComponent<RectTransform>();
            ModalUiKit.StretchFull(frontRt, 0f, 0f);
            var frameImg = frontGo.GetComponent<Image>();
            if (_catalog != null && _catalog.cardFrame9Slice != null)
            {
                frameImg.sprite = _catalog.cardFrame9Slice;
                frameImg.type = Image.Type.Sliced;
                frameImg.pixelsPerUnitMultiplier = 1.35f;
                frameImg.color = Color.white;
            }
            else
            {
                frameImg.color = ModalUiKit.ObsidianSubCardColor;
            }

            // Inner Dark Portrait Window (safe inset inside cardFrame9Slice border)
            var artBgGo = new GameObject("PortraitWindow", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            artBgGo.transform.SetParent(frontRt, false);
            var artBgRt = artBgGo.GetComponent<RectTransform>();
            artBgRt.anchorMin = new Vector2(0.085f, 0.295f);
            artBgRt.anchorMax = new Vector2(0.915f, 0.905f);
            artBgRt.offsetMin = Vector2.zero;
            artBgRt.offsetMax = Vector2.zero;
            artBgGo.GetComponent<Image>().color = new Color(0.07f, 0.058f, 0.048f, 1f);

            var monogramTmp = ModalUiKit.CreateTmp(
                "Monogram",
                artBgRt,
                _serifFont != null ? _serifFont : _sansFont,
                34f,
                new Color(0.78f, 0.65f, 0.40f, 0.38f),
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            ModalUiKit.StretchFull(monogramTmp.rectTransform, 4f, 4f);
            monogramTmp.text = ModalUiKit.BuildMonogram(lore.NameVi);

            var portraitGo = new GameObject("PortraitSprite", typeof(RectTransform), typeof(Image));
            portraitGo.transform.SetParent(artBgRt, false);
            ModalUiKit.StretchFull(portraitGo.GetComponent<RectTransform>(), 0f, 0f);
            var portraitImg = portraitGo.GetComponent<Image>();
            Sprite heroSprite = ModalUiKit.ResolveHeroSprite(_catalog, lore);
            portraitImg.sprite = heroSprite;
            portraitImg.preserveAspect = true;
            portraitImg.enabled = heroSprite != null;
            portraitImg.raycastTarget = false;
            monogramTmp.enabled = heroSprite == null;

            // Faction Seal cleanly inside top-left safe inset of PortraitWindow (NEVER touches outer card border!)
            var sealPadGo = new GameObject("FactionSealPad", typeof(RectTransform), typeof(Image));
            sealPadGo.transform.SetParent(artBgRt, false);
            var sealPadRt = sealPadGo.GetComponent<RectTransform>();
            sealPadRt.anchorMin = new Vector2(0f, 1f);
            sealPadRt.anchorMax = new Vector2(0f, 1f);
            sealPadRt.pivot = new Vector2(0f, 1f);
            sealPadRt.anchoredPosition = new Vector2(6f, -6f);
            sealPadRt.sizeDelta = new Vector2(34f, 34f);
            var sealPadImg = sealPadGo.GetComponent<Image>();
            sealPadImg.color = ModalUiKit.GetFactionBadgeBgColor(lore.FactionCode);
            sealPadImg.raycastTarget = false;

            var sealGo = new GameObject("FactionSeal", typeof(RectTransform), typeof(Image));
            sealGo.transform.SetParent(sealPadRt, false);
            ModalUiKit.StretchFull(sealGo.GetComponent<RectTransform>(), 2f, 2f);
            var sealImg = sealGo.GetComponent<Image>();
            Sprite factionSprite = _catalog != null ? _catalog.GetFactionSprite(lore.FactionCode) : null;
            sealImg.sprite = factionSprite;
            sealImg.preserveAspect = true;
            sealImg.enabled = factionSprite != null;
            sealImg.raycastTarget = false;

            // Keyboard shortcut index pill top-right inside PortraitWindow ([1]..[5])
            if (index < 5)
            {
                var keyGo = new GameObject("HotkeyBadge", typeof(RectTransform), typeof(Image));
                keyGo.transform.SetParent(artBgRt, false);
                var keyRt = keyGo.GetComponent<RectTransform>();
                keyRt.anchorMin = new Vector2(1f, 1f);
                keyRt.anchorMax = new Vector2(1f, 1f);
                keyRt.pivot = new Vector2(1f, 1f);
                keyRt.anchoredPosition = new Vector2(-6f, -6f);
                keyRt.sizeDelta = new Vector2(28f, 24f);
                var keyBg = keyGo.GetComponent<Image>();
                keyBg.color = new Color(0.04f, 0.035f, 0.03f, 0.84f);
                keyBg.raycastTarget = false;

                var keyTmp = ModalUiKit.CreateTmp(
                    "KeyText",
                    keyRt,
                    _monoFont != null ? _monoFont : uiSans,
                    15f,
                    ModalUiKit.MutedSandColor,
                    FontStyles.Bold,
                    TextAlignmentOptions.Center);
                ModalUiKit.StretchFull(keyTmp.rectTransform, 2f, 1f);
                keyTmp.text = $"{index + 1}";
            }

            // Gold `Hợp Chủ Công` Tag on Lord Candidate heroes when viewer is LORD!
            if (_isViewerLord && lore.IsLordCandidate)
            {
                var lordTagGo = new GameObject("LordRecommendedTag", typeof(RectTransform), typeof(Image));
                lordTagGo.transform.SetParent(artBgRt, false);
                var ltRt = lordTagGo.GetComponent<RectTransform>();
                ltRt.anchorMin = new Vector2(0.22f, 1f);
                ltRt.anchorMax = new Vector2(0.83f, 1f);
                ltRt.pivot = new Vector2(0.5f, 1f);
                ltRt.anchoredPosition = new Vector2(0f, -6f);
                ltRt.sizeDelta = new Vector2(0f, 24f);
                var ltBg = lordTagGo.GetComponent<Image>();
                ltBg.color = new Color(0.32f, 0.22f, 0.06f, 0.94f);
                ltBg.raycastTarget = false;

                string starMark = ModalUiKit.FormatStars(1, uiSans);
                var ltTmp = ModalUiKit.CreateTmp(
                    "LordTagText",
                    ltRt,
                    uiSans,
                    15f,
                    ModalUiKit.GoldIvoryColor,
                    FontStyles.Bold,
                    TextAlignmentOptions.Center);
                ltTmp.enableAutoSizing = true;
                ltTmp.fontSizeMin = 11.5f;
                ltTmp.fontSizeMax = 14f;
                ModalUiKit.StretchFull(ltTmp.rectTransform, 4f, 1f);
                ltTmp.text = $"{starMark} Hợp Chủ Công";
            }

            // Difficulty + RoleTag Pill at bottom of PortraitWindow
            var roleStripGo = new GameObject("DifficultyRoleStrip", typeof(RectTransform), typeof(Image));
            roleStripGo.transform.SetParent(artBgRt, false);
            var roleStripRt = roleStripGo.GetComponent<RectTransform>();
            roleStripRt.anchorMin = new Vector2(0f, 0f);
            roleStripRt.anchorMax = new Vector2(1f, 0.20f);
            roleStripRt.offsetMin = Vector2.zero;
            roleStripRt.offsetMax = Vector2.zero;
            var roleStripBg = roleStripGo.GetComponent<Image>();
            roleStripBg.color = new Color(0.035f, 0.030f, 0.025f, 0.90f);
            roleStripBg.raycastTarget = false;

            var roleTmp = ModalUiKit.CreateTmp(
                "DifficultyRoleText",
                roleStripRt,
                uiSans,
                13.5f,
                ModalUiKit.BodyIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            roleTmp.enableAutoSizing = true;
            roleTmp.fontSizeMin = 9.5f;
            roleTmp.fontSizeMax = 13.5f;
            ModalUiKit.StretchFull(roleTmp.rectTransform, 3f, 1f);
            roleTmp.text = $"{ModalUiKit.FormatDifficultyRichText(lore.Difficulty, uiSans)} · {lore.RoleTagVi}";

            // Dark Nameplate Strip at Bottom
            var plateGo = new GameObject("NamePlate", typeof(RectTransform), typeof(Image));
            plateGo.transform.SetParent(frontRt, false);
            var plateRt = plateGo.GetComponent<RectTransform>();
            plateRt.anchorMin = new Vector2(0.065f, 0.045f);
            plateRt.anchorMax = new Vector2(0.935f, 0.285f);
            plateRt.offsetMin = Vector2.zero;
            plateRt.offsetMax = Vector2.zero;
            plateGo.GetComponent<Image>().color = ModalUiKit.ObsidianPanelColor;

            var nameTmp = ModalUiKit.CreateTmp(
                "HeroName",
                plateRt,
                _serifFont != null ? _serifFont : _sansFont,
                17.5f,
                ModalUiKit.GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            nameTmp.enableAutoSizing = true;
            nameTmp.fontSizeMin = 14f;
            nameTmp.fontSizeMax = 17.5f;
            nameTmp.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            nameTmp.rectTransform.anchorMax = new Vector2(1f, 0.97f);
            nameTmp.rectTransform.offsetMin = new Vector2(6f, 0f);
            nameTmp.rectTransform.offsetMax = new Vector2(-6f, 0f);
            nameTmp.text = lore.NameVi;

            // Choice A Faction & HP Pill (with +1 Lord HP bonus clearly displayed when viewer is Lord!)
            var metaPillGo = new GameObject("FactionHpPill", typeof(RectTransform), typeof(Image));
            metaPillGo.transform.SetParent(plateRt, false);
            var metaPillRt = metaPillGo.GetComponent<RectTransform>();
            metaPillRt.anchorMin = new Vector2(0.03f, 0.05f);
            metaPillRt.anchorMax = new Vector2(0.97f, 0.46f);
            metaPillRt.offsetMin = Vector2.zero;
            metaPillRt.offsetMax = Vector2.zero;
            var metaPillImg = metaPillGo.GetComponent<Image>();
            metaPillImg.color = ModalUiKit.GetFactionBadgeBgColor(lore.FactionCode);
            metaPillImg.raycastTarget = false;

            var metaTmp = ModalUiKit.CreateTmp(
                "HeroMeta",
                metaPillRt,
                uiSans,
                13.5f,
                ModalUiKit.GetFactionAccentColor(lore.FactionCode),
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            metaTmp.enableAutoSizing = true;
            metaTmp.fontSizeMin = 10.5f;
            metaTmp.fontSizeMax = 13.5f;
            ModalUiKit.StretchFull(metaTmp.rectTransform, 4f, 1f);
            metaTmp.text = _isViewerLord
                ? $"{lore.FactionVi} · {lore.MaxHp} -> {lore.MaxHp + 1} Máu (+1)"
                : $"{lore.FactionVi} · {lore.MaxHp} Máu";

            var btn = flipGo.GetComponent<Button>();
            btn.targetGraphic = frameImg;
            string capturedId = heroId;
            btn.onClick.AddListener(() => FocusHero(capturedId));

            var slot = new DraftCardSlot
            {
                HeroId = heroId,
                Lore = lore,
                Root = rootRt,
                FlipBody = flipRt,
                BackFace = backGo,
                FrontFace = frontGo,
                FrameImage = frameImg,
                SelectionBorder = glowImg,
                PortraitImage = portraitImg,
                MonogramText = monogramTmp,
                FactionSealImage = sealImg,
                NameText = nameTmp,
                MetaText = metaTmp,
                Button = btn,
                FlipDelay = index * FlipStaggerSec,
                FlipElapsed = 0f,
                FlipFinished = _reducedMotion,
            };

            ApplyFlipAngle(slot, _reducedMotion ? 0f : 180f);
            return slot;
        }

        private void TickCardFlip(DraftCardSlot slot, float dt)
        {
            if (slot == null || slot.FlipFinished) return;

            slot.FlipElapsed += dt;
            if (slot.FlipElapsed < slot.FlipDelay)
            {
                ApplyFlipAngle(slot, 180f);
                return;
            }

            float activeTime = slot.FlipElapsed - slot.FlipDelay;
            float t = Mathf.Clamp01(activeTime / FlipDurationSec);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float angleY = Mathf.Lerp(180f, 0f, eased);
            ApplyFlipAngle(slot, angleY);

            if (t >= 1f)
            {
                slot.FlipFinished = true;
                ApplyFlipAngle(slot, 0f);
            }
        }

        private void SnapAllCardsFaceUp()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].FlipFinished = true;
                ApplyFlipAngle(_slots[i], 0f);
            }
        }

        private static void ApplyFlipAngle(DraftCardSlot slot, float angleY)
        {
            if (slot.FlipBody != null)
            {
                slot.FlipBody.localRotation = Quaternion.Euler(0f, angleY, 0f);
            }
            bool showBack = angleY > 90f;
            if (slot.BackFace != null) slot.BackFace.SetActive(showBack);
            if (slot.FrontFace != null) slot.FrontFace.SetActive(!showBack);
        }

        private void FocusHero(string heroId)
        {
            _focusedHeroId = heroId;

            for (int i = 0; i < _slots.Count; i++)
            {
                DraftCardSlot slot = _slots[i];
                bool isFocused = string.Equals(slot.HeroId, heroId, StringComparison.OrdinalIgnoreCase);
                if (slot.SelectionBorder != null)
                {
                    slot.SelectionBorder.enabled = isFocused;
                }
                if (slot.Root != null)
                {
                    float s = isFocused ? 1.05f : 1.0f;
                    slot.Root.localScale = new Vector3(s, s, 1f);
                }
            }

            UpdateInspectorAndConfirm();
        }

        private void UpdateInspectorAndConfirm()
        {
            bool hasConfirmed = !string.IsNullOrEmpty(_confirmedHeroId);
            bool hasFocus = !string.IsNullOrEmpty(_focusedHeroId);

            if (!hasFocus)
            {
                if (_detailTitleText != null) _detailTitleText.text = "Hướng Dẫn Nhanh Trước Khi Mở Thẻ Hiệp Khách";
                if (_detailDescText != null)
                {
                    _detailDescText.text =
                        "• Chủ Công mở 5 thẻ chọn trước và được cộng +1 Máu tối đa; sau đó các ghế còn lại đồng loạt chọn 1 trong 3 thẻ.\n" +
                        "• Bạn có thể bấm nút Sổ Tay (Tab) góc trên-phải để xem trước toàn bộ 25 Hiệp Khách và 36 Mặt Bài.";
                }
                if (_confirmButton != null) _confirmButton.interactable = false;
                if (_confirmButtonGroup != null) _confirmButtonGroup.alpha = 0.45f;
                if (_confirmButtonLabel != null) _confirmButtonLabel.text = "Chờ mở thẻ Hiệp Khách";
                return;
            }

            HeroLoreInfo lore = CuuChauLoreLookup.GetHeroInfo(_focusedHeroId);
            TMP_FontAsset uiSans = _sansFont != null ? _sansFont : _serifFont;
            string factionHex = ModalUiKit.GetFactionAccentHex(lore.FactionCode);
            string hpTag = _isViewerLord
                ? $"{lore.MaxHp} -> {lore.MaxHp + 1} Máu (+1 Chủ Công)"
                : $"{lore.MaxHp} Máu";

            if (_detailTitleText != null)
            {
                _detailTitleText.text =
                    $"{lore.NameVi} · {lore.TitleVi}  <color={factionHex}>[{lore.FactionVi}]</color> · {hpTag} · {ModalUiKit.FormatDifficultyRichText(lore.Difficulty, uiSans)} · {lore.RoleTagVi}";
            }

            if (_detailDescText != null)
            {
                _cardPreviewPopover?.Hide();
                var sb = new StringBuilder(512);
                sb.Append(CuuChauLoreLookup.HighlightCardLinksRichText(lore.SkillDescVi, clickableLinkTags: true));

                if (!_isViewerLord &&
                    !string.IsNullOrEmpty(lore.SkillDescVi) &&
                    lore.SkillDescVi.IndexOf("(Minh Chủ)", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    sb.Append("\n<color=#B8A88A>[Chiêu Minh Chủ chỉ mở khi bạn là Chủ Công]</color>");
                }

                if (!string.IsNullOrWhiteSpace(lore.BeginnerTipVi))
                {
                    sb.Append("\n<color=#5CE0B5><b>Mẹo chơi:</b> ")
                      .Append(CuuChauLoreLookup.HighlightCardLinksRichText(lore.BeginnerTipVi, clickableLinkTags: true))
                      .Append("</color>");
                }

                string glossary = CuuChauLoreLookup.BuildKeywordGlossaryVi(lore.SkillDescVi);
                if (!string.IsNullOrWhiteSpace(glossary))
                {
                    sb.Append("\n<color=#D6C39A>").Append(glossary).Append("</color>");
                }

                _detailDescText.text = sb.ToString();
            }

            if (hasConfirmed)
            {
                HeroLoreInfo confirmedLore = CuuChauLoreLookup.GetHeroInfo(_confirmedHeroId);
                if (_confirmButton != null) _confirmButton.interactable = false;
                if (_confirmButtonGroup != null) _confirmButtonGroup.alpha = 0.60f;
                if (_confirmButtonLabel != null) _confirmButtonLabel.text = $"Đã Chọn · {confirmedLore.NameVi}";
            }
            else
            {
                if (_confirmButton != null) _confirmButton.interactable = true;
                if (_confirmButtonGroup != null) _confirmButtonGroup.alpha = 1f;
                if (_confirmButtonLabel != null) _confirmButtonLabel.text = $"Chọn · {lore.NameVi}";
            }
        }

        private void UpdateTimerAndProgressText()
        {
            if (_timerProgressText == null) return;
            int sec = Mathf.Max(0, Mathf.CeilToInt(_remainingSeconds));
            _timerProgressText.text = $"Còn {sec}s · Sẵn sàng: {_readyCount}/{_totalSeatCount} ghế";
            _timerProgressText.color = sec <= 5
                ? ModalUiKit.CrimsonAccentColor
                : ModalUiKit.GoldIvoryColor;
        }

        private void HandleConfirmClicked()
        {
            if (string.IsNullOrEmpty(_focusedHeroId) || !string.IsNullOrEmpty(_confirmedHeroId))
            {
                return;
            }

            string chosen = _focusedHeroId;
            _confirmedHeroId = chosen;
            UpdateInspectorAndConfirm();
            OnHeroSelected?.Invoke(chosen);
        }
    }
}
