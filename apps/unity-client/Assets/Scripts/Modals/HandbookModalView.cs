using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using CuuChau.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CuuChau.Modals
{
    /// <summary>
    /// Sổ Tay Cửu Châu 3 Tab dùng chung giữa Sảnh, Phòng Chờ, Chọn Tướng và Bàn Đấu:
    /// - Tab 0: Luật &amp; Phím Tắt (mở đầu bằng Bảng Tóm Tắt Nhanh 6 Pha &amp; 4 Thân Phận cho tân thủ, fontSize &gt;= 16f)
    /// - Tab 1: 36 Mặt Bài (112 Lá) + Ô Tìm Nhanh không dấu + Chip lọc nhanh (`Tất cả`, `Cơ Bản`, `Bí Kíp`, `Ấn Chú`, `Trang Bị`)
    /// - Tab 2: 25 Hiệp Khách + Ô Tìm Nhanh không dấu + Chip lọc nhanh (`Tất cả`, `Cơ Bản`, `Thanh Vân`, `Huyền Thiết`, `Xích Diễm`, `U Minh`) kèm màu Choice A &amp; Mẹo chơi.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HandbookModalView : MonoBehaviour
    {
        private sealed class FilterChipVisual
        {
            public string FilterKey;
            public Button Button;
            public Image BgImage;
            public Image BorderImage;
            public TextMeshProUGUI Label;
            public Color AccentColor;
        }

        private sealed class FilterableCardRow
        {
            public CardLoreInfo Info;
            public GameObject RowObject;
            public string NormalizedSearchBlob;
        }

        private sealed class FilterableHeroRow
        {
            public HeroLoreInfo Info;
            public GameObject RowObject;
            public string NormalizedSearchBlob;
        }

        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private bool _initialized;

        private RectTransform _rootRect;
        private readonly Button[] _tabButtons = new Button[3];
        private readonly Image[] _tabBgImages = new Image[3];
        private readonly TextMeshProUGUI[] _tabLabels = new TextMeshProUGUI[3];

        private GameObject _searchBarRowObj;
        private TMP_InputField _searchInput;
        private RectTransform _searchInputRect;
        private Button _clearSearchBtn;
        private Image _clearSearchBtnBg;
        private GameObject _emptySearchCardObj;
        private TextMeshProUGUI _emptySearchLabel;
        private string _searchQuery = string.Empty;
        private string[] _normalizedQueryTokens = Array.Empty<string>();

        private GameObject _cardFilterBarObj;
        private GameObject _heroFilterBarObj;
        private readonly List<FilterChipVisual> _cardFilterChips = new();
        private readonly List<FilterChipVisual> _heroFilterChips = new();
        private readonly List<FilterableCardRow> _cardRows = new();
        private readonly List<FilterableHeroRow> _heroRows = new();
        private string _activeCardFilter = "ALL";
        private string _activeHeroFilter = "ALL";

        private ScrollRect _scrollRect;
        private RectTransform _scrollViewportRect;
        private RectTransform _contentRect;
        private readonly GameObject[] _tabContainers = new GameObject[3];
        private SkillCardPreviewPopover _cardPreviewPopover;
        private int _currentTab = -1;

        public event Action OnCloseRequested;

        public string CurrentSearchQuery => _searchQuery;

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
            ApplyCardFilter("ALL");
            ApplyHeroFilter("ALL");
            SelectTab(0);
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
                if (_currentTab < 0) SelectTab(0);
            }
        }

        public void SetSearchQuery(string query)
        {
            if (!_initialized) InitializeView(_catalog, _serifFont, _sansFont, _monoFont);

            string safeQuery = string.IsNullOrWhiteSpace(query) ? string.Empty : query;
            _searchQuery = safeQuery;
            _normalizedQueryTokens = TokenizeNormalizedQuery(safeQuery);

            if (_searchInput != null && _searchInput.text != safeQuery)
            {
                _searchInput.SetTextWithoutNotify(safeQuery);
            }

            UpdateClearSearchButtonState();
            RefreshFilteredRowsAndEmptyState(resetScrollTop: true);
        }

        public static string RemoveVietnameseDiacritics(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;

            string decomposed = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            bool prevSpace = false;

            for (int i = 0; i < decomposed.Length; i++)
            {
                char ch = decomposed[i];
                UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if (ch == 'đ' || ch == 'Đ')
                {
                    ch = 'd';
                }
                else
                {
                    ch = char.ToLowerInvariant(ch);
                }

                if (char.IsWhiteSpace(ch) || ch == '_' || ch == '-' || ch == '·' || ch == '•')
                {
                    if (!prevSpace && sb.Length > 0)
                    {
                        sb.Append(' ');
                        prevSpace = true;
                    }
                }
                else
                {
                    sb.Append(ch);
                    prevSpace = false;
                }
            }

            if (sb.Length > 0 && sb[sb.Length - 1] == ' ')
            {
                sb.Length -= 1;
            }

            return sb.ToString();
        }

        public void SelectTab(int tabIndex)
        {
            if (!_initialized) InitializeView(_catalog, _serifFont, _sansFont, _monoFont);

            _cardPreviewPopover?.Hide();
            int clamped = Mathf.Clamp(tabIndex, 0, 2);
            _currentTab = clamped;

            for (int i = 0; i < 3; i++)
            {
                bool active = i == clamped;
                if (_tabContainers[i] != null)
                {
                    _tabContainers[i].SetActive(active);
                }
                if (_tabBgImages[i] != null)
                {
                    _tabBgImages[i].color = active
                        ? ModalUiKit.CinnabarFillColor
                        : ModalUiKit.SecondaryBtnColor;
                }
                if (_tabLabels[i] != null)
                {
                    _tabLabels[i].color = active
                        ? ModalUiKit.CinnabarTextColor
                        : ModalUiKit.GoldIvoryColor;
                }
            }

            bool showCardChips = clamped == 1;
            bool showHeroChips = clamped == 2;
            bool showSearchAndChips = showCardChips || showHeroChips;

            if (_searchBarRowObj != null) _searchBarRowObj.SetActive(showSearchAndChips);
            if (_cardFilterBarObj != null) _cardFilterBarObj.SetActive(showCardChips);
            if (_heroFilterBarObj != null) _heroFilterBarObj.SetActive(showHeroChips);

            if (_scrollViewportRect != null)
            {
                float topInset = showSearchAndChips ? -208f : -118f;
                _scrollViewportRect.offsetMax = new Vector2(-20f, topInset);
            }

            RefreshFilteredRowsAndEmptyState(resetScrollTop: true);
        }

        private void RebuildScrollLayoutAndResetTop()
        {
            if (_contentRect != null)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRect);
            }
            if (_scrollRect != null)
            {
                _scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void BuildHierarchy()
        {
            _rootRect = ModalUiKit.EnsureRootStretch(gameObject);
            ModalUiKit.CreateModalShell(
                _rootRect,
                "HandbookPanel",
                new Vector2(1180f, 716f),
                _catalog,
                out RectTransform inner);

            // Header
            var titleTmp = ModalUiKit.CreateTmp(
                "HandbookTitle",
                inner,
                _serifFont != null ? _serifFont : _sansFont,
                24f,
                ModalUiKit.GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft);
            titleTmp.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleTmp.rectTransform.anchorMax = new Vector2(0.75f, 1f);
            titleTmp.rectTransform.pivot = new Vector2(0f, 1f);
            titleTmp.rectTransform.anchoredPosition = new Vector2(22f, -14f);
            titleTmp.rectTransform.sizeDelta = new Vector2(0f, 42f);
            titleTmp.text = "SỔ TAY CỬU CHÂU ẨN KIẾM";

            Button closeBtn = ModalUiKit.CreateSecondaryButton(
                "CloseHandbookBtn",
                inner,
                _sansFont != null ? _sansFont : _serifFont,
                "Đóng Sổ Tay",
                16f,
                ModalUiKit.SecondaryBtnColor,
                () => OnCloseRequested?.Invoke(),
                out _,
                out _,
                _catalog,
                "buttonSecondaryEbony9Slice");
            var closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-20f, -14f);
            closeRt.sizeDelta = new Vector2(154f, 42f);

            // 3 Main Tab Buttons
            var tabBarGo = new GameObject("TabBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabBarGo.transform.SetParent(inner, false);
            var tabBarRt = tabBarGo.GetComponent<RectTransform>();
            tabBarRt.anchorMin = new Vector2(0f, 1f);
            tabBarRt.anchorMax = new Vector2(1f, 1f);
            tabBarRt.pivot = new Vector2(0.5f, 1f);
            tabBarRt.anchoredPosition = new Vector2(0f, -64f);
            tabBarRt.sizeDelta = new Vector2(-40f, 44f);

            var tabLayout = tabBarGo.GetComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 12f;
            tabLayout.childControlWidth = true;
            tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = true;
            tabLayout.childForceExpandHeight = true;

            string[] tabTitles =
            {
                "Luật & Phím Tắt",
                "36 Mặt Bài (112 Lá)",
                "25 Hiệp Khách",
            };

            for (int i = 0; i < 3; i++)
            {
                int capturedIdx = i;
                _tabButtons[i] = ModalUiKit.CreateSecondaryButton(
                    $"TabBtn_{i}",
                    tabBarRt,
                    _serifFont != null ? _serifFont : _sansFont,
                    tabTitles[i],
                    17f,
                    ModalUiKit.SecondaryBtnColor,
                    () => SelectTab(capturedIdx),
                    out _tabBgImages[i],
                    out _tabLabels[i]);
            }

            // Instant Vietnamese Search Row + Filter Chip Bars for Tab 1 (Cards) & Tab 2 (Heroes)
            BuildSearchBarRow(inner);
            BuildCardFilterBar(inner);
            BuildHeroFilterBar(inner);

            // ScrollRect + RectMask2D Content Area
            _scrollRect = ModalUiKit.CreateVerticalScrollArea(
                "HandbookScrollView",
                inner,
                spacing: 12f,
                padding: new RectOffset(16, 16, 14, 18),
                out _contentRect);
            _scrollViewportRect = _scrollRect.GetComponent<RectTransform>();
            _scrollViewportRect.anchorMin = Vector2.zero;
            _scrollViewportRect.anchorMax = Vector2.one;
            _scrollViewportRect.offsetMin = new Vector2(20f, 18f);
            _scrollViewportRect.offsetMax = new Vector2(-20f, -118f);

            _tabContainers[0] = CreateTabSection("Tab0_RulesAndShortcuts");
            _tabContainers[1] = CreateTabSection("Tab1_Cards112");
            _tabContainers[2] = CreateTabSection("Tab2_Heroes25");
            BuildEmptySearchCard(_contentRect);

            var previewGo = new GameObject("SkillCardPreviewPopover", typeof(RectTransform), typeof(SkillCardPreviewPopover));
            previewGo.transform.SetParent(_rootRect, false);
            _cardPreviewPopover = previewGo.GetComponent<SkillCardPreviewPopover>();
            _cardPreviewPopover.Initialize(_rootRect, _catalog, _serifFont, _sansFont);

            _scrollRect.onValueChanged.AddListener(_ => _cardPreviewPopover?.Hide());

            PopulateRulesTab(_tabContainers[0].transform);
            PopulateCardsTab(_tabContainers[1].transform);
            PopulateHeroesTab(_tabContainers[2].transform);
        }

        private void BuildSearchBarRow(RectTransform inner)
        {
            _searchBarRowObj = new GameObject("SearchBarRow", typeof(RectTransform));
            _searchBarRowObj.transform.SetParent(inner, false);
            var rowRt = _searchBarRowObj.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(1f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = new Vector2(0f, -116f);
            rowRt.sizeDelta = new Vector2(-40f, 38f);

            TMP_FontAsset uiSans = _sansFont != null ? _sansFont : _serifFont;

            var inputGo = new GameObject("SearchInputField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            inputGo.transform.SetParent(rowRt, false);
            _searchInputRect = inputGo.GetComponent<RectTransform>();
            _searchInputRect.anchorMin = Vector2.zero;
            _searchInputRect.anchorMax = Vector2.one;
            _searchInputRect.pivot = new Vector2(0.5f, 0.5f);
            _searchInputRect.offsetMin = Vector2.zero;
            _searchInputRect.offsetMax = Vector2.zero;

            var borderImg = inputGo.GetComponent<Image>();
            borderImg.color = ModalUiKit.BronzeMutedColor;

            var innerBgGo = new GameObject("InputBg", typeof(RectTransform), typeof(Image));
            innerBgGo.transform.SetParent(_searchInputRect, false);
            ModalUiKit.StretchFull(innerBgGo.GetComponent<RectTransform>(), 1f, 1f);
            var innerBgImg = innerBgGo.GetComponent<Image>();
            innerBgImg.color = new Color(0.035f, 0.030f, 0.025f, 0.98f);
            innerBgImg.raycastTarget = false;

            var textAreaGo = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            textAreaGo.transform.SetParent(innerBgGo.transform, false);
            var textAreaRt = textAreaGo.GetComponent<RectTransform>();
            ModalUiKit.StretchFull(textAreaRt, 14f, 4f);

            var placeholderTmp = ModalUiKit.CreateTmp(
                "Placeholder",
                textAreaRt,
                uiSans,
                15f,
                new Color(0.70f, 0.63f, 0.50f, 0.76f),
                FontStyles.Italic,
                TextAlignmentOptions.MidlineLeft,
                wrap: false);
            ModalUiKit.StretchFull(placeholderTmp.rectTransform, 0f, 0f);
            placeholderTmp.text = "Tìm nhanh tên bài, hiệp khách, kỹ năng, cơ chế...";

            var textTmp = ModalUiKit.CreateTmp(
                "Text",
                textAreaRt,
                uiSans,
                15.5f,
                ModalUiKit.GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                wrap: false);
            ModalUiKit.StretchFull(textTmp.rectTransform, 0f, 0f);
            textTmp.text = string.Empty;

            _searchInput = inputGo.GetComponent<TMP_InputField>();
            _searchInput.targetGraphic = borderImg;
            _searchInput.textViewport = textAreaRt;
            _searchInput.textComponent = textTmp;
            _searchInput.placeholder = placeholderTmp;
            if (uiSans != null) _searchInput.fontAsset = uiSans;
            _searchInput.pointSize = 15.5f;
            _searchInput.characterLimit = 64;
            _searchInput.caretColor = ModalUiKit.GoldIvoryColor;
            _searchInput.customCaretColor = true;
            _searchInput.caretWidth = 2;
            _searchInput.selectionColor = new Color(0.722f, 0.561f, 0.278f, 0.35f);
            _searchInput.lineType = TMP_InputField.LineType.SingleLine;
            _searchInput.onValueChanged.AddListener(HandleSearchInputChanged);

            _clearSearchBtn = ModalUiKit.CreateSecondaryButton(
                "ClearSearchBtn",
                rowRt,
                uiSans,
                "[Xóa]",
                15f,
                ModalUiKit.SecondaryBtnColor,
                () => SetSearchQuery(string.Empty),
                out _clearSearchBtnBg,
                out TextMeshProUGUI clearLbl,
                _catalog,
                "buttonSecondaryEbony9Slice");
            if (_clearSearchBtnBg != null && _clearSearchBtnBg.sprite != null)
            {
                _clearSearchBtnBg.type = Image.Type.Sliced;
                _clearSearchBtnBg.pixelsPerUnitMultiplier = 2.35f;
            }
            if (clearLbl != null)
            {
                clearLbl.color = ModalUiKit.GoldIvoryColor;
            }
            var clearRt = _clearSearchBtn.GetComponent<RectTransform>();
            clearRt.anchorMin = new Vector2(1f, 0.5f);
            clearRt.anchorMax = new Vector2(1f, 0.5f);
            clearRt.pivot = new Vector2(1f, 0.5f);
            clearRt.anchoredPosition = Vector2.zero;
            clearRt.sizeDelta = new Vector2(88f, 36f);

            UpdateClearSearchButtonState();
            _searchBarRowObj.SetActive(false);
        }

        private void BuildEmptySearchCard(Transform parent)
        {
            _emptySearchCardObj = new GameObject(
                "EmptySearchStateCard",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            _emptySearchCardObj.transform.SetParent(parent, false);

            var img = _emptySearchCardObj.GetComponent<Image>();
            img.color = ModalUiKit.ObsidianSubCardColor;

            var outline = _emptySearchCardObj.AddComponent<Outline>();
            outline.effectColor = ModalUiKit.BronzeMutedColor;
            outline.effectDistance = new Vector2(1f, -1f);

            var le = _emptySearchCardObj.GetComponent<LayoutElement>();
            le.minHeight = 96f;
            le.preferredHeight = 96f;

            var vlg = _emptySearchCardObj.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 22, 22);
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            var btn = _emptySearchCardObj.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => SetSearchQuery(string.Empty));

            _emptySearchLabel = ModalUiKit.CreateTmp(
                "EmptySearchLabel",
                _emptySearchCardObj.transform,
                _sansFont != null ? _sansFont : _serifFont,
                16.5f,
                ModalUiKit.MutedSandColor,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                wrap: true);
            _emptySearchLabel.text = "Không tìm thấy mục nào khớp từ khóa — bấm [Xóa] để xem lại toàn bộ.";

            _emptySearchCardObj.SetActive(false);
        }

        private void HandleSearchInputChanged(string rawQuery)
        {
            _searchQuery = string.IsNullOrWhiteSpace(rawQuery) ? string.Empty : rawQuery;
            _normalizedQueryTokens = TokenizeNormalizedQuery(_searchQuery);
            UpdateClearSearchButtonState();
            RefreshFilteredRowsAndEmptyState(resetScrollTop: true);
        }

        private void UpdateClearSearchButtonState()
        {
            bool hasQuery = !string.IsNullOrEmpty(_searchQuery);
            if (_clearSearchBtn != null)
            {
                _clearSearchBtn.gameObject.SetActive(hasQuery);
            }
            if (_searchInputRect != null)
            {
                _searchInputRect.offsetMax = new Vector2(hasQuery ? -96f : 0f, 0f);
            }
        }

        private void BuildCardFilterBar(RectTransform inner)
        {
            _cardFilterBarObj = new GameObject("CardFilterBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            _cardFilterBarObj.transform.SetParent(inner, false);
            var rt = _cardFilterBarObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -160f);
            rt.sizeDelta = new Vector2(-40f, 40f);

            var hlg = _cardFilterBarObj.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            _cardFilterChips.Clear();
            AddFilterChip(_cardFilterChips, rt, "ALL", "Tất cả (36)", ModalUiKit.GoldIvoryColor, ApplyCardFilter);
            AddFilterChip(_cardFilterChips, rt, "BASIC", "Cơ Bản", ModalUiKit.GoldIvoryColor, ApplyCardFilter);
            AddFilterChip(_cardFilterChips, rt, "SCROLL", "Cẩm Nang", ModalUiKit.EmeraldAccentColor, ApplyCardFilter);
            AddFilterChip(_cardFilterChips, rt, "DELAYED", "Cẩm Nang Chờ", ModalUiKit.AmberAccentColor, ApplyCardFilter);
            AddFilterChip(_cardFilterChips, rt, "EQUIP", "Trang Bị", ModalUiKit.FactionHuyenThietAccent, ApplyCardFilter);
            _cardFilterBarObj.SetActive(false);
        }

        private void BuildHeroFilterBar(RectTransform inner)
        {
            _heroFilterBarObj = new GameObject("HeroFilterBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            _heroFilterBarObj.transform.SetParent(inner, false);
            var rt = _heroFilterBarObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -160f);
            rt.sizeDelta = new Vector2(-40f, 40f);

            var hlg = _heroFilterBarObj.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            TMP_FontAsset uiSans = _sansFont != null ? _sansFont : _serifFont;
            string star = ModalUiKit.FormatStars(1, uiSans);

            _heroFilterChips.Clear();
            AddFilterChip(_heroFilterChips, rt, "ALL", "Tất cả (25)", ModalUiKit.GoldIvoryColor, ApplyHeroFilter);
            AddFilterChip(_heroFilterChips, rt, "EASY", $"{star} Cơ Bản", ModalUiKit.EmeraldAccentColor, ApplyHeroFilter);
            AddFilterChip(_heroFilterChips, rt, "SHU", "Thanh Vân", ModalUiKit.FactionThanhVanAccent, ApplyHeroFilter);
            AddFilterChip(_heroFilterChips, rt, "WEI", "Huyền Thiết", ModalUiKit.FactionHuyenThietAccent, ApplyHeroFilter);
            AddFilterChip(_heroFilterChips, rt, "WU", "Xích Diễm", ModalUiKit.FactionXichDiemAccent, ApplyHeroFilter);
            AddFilterChip(_heroFilterChips, rt, "QUN", "U Minh", ModalUiKit.FactionUMinhAccent, ApplyHeroFilter);
            _heroFilterBarObj.SetActive(false);
        }

        private void AddFilterChip(
            List<FilterChipVisual> list,
            Transform parent,
            string key,
            string label,
            Color accentColor,
            Action<string> onSelected)
        {
            var go = new GameObject($"Chip_{key}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var borderImg = go.GetComponent<Image>();
            borderImg.color = ModalUiKit.BronzeMutedColor;

            var innerGo = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(go.transform, false);
            ModalUiKit.StretchFull(innerGo.GetComponent<RectTransform>(), 1f, 1f);
            var bgImg = innerGo.GetComponent<Image>();
            Sprite chipSprite = ModalUiKit.TryGetCatalogSprite(_catalog, "chipPlaque9Slice");
            if (chipSprite != null)
            {
                bgImg.sprite = chipSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.pixelsPerUnitMultiplier = 2.15f;
            }
            bgImg.color = ModalUiKit.ObsidianSubCardColor;
            bgImg.raycastTarget = false;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = borderImg;
            string capturedKey = key;
            btn.onClick.AddListener(() => onSelected?.Invoke(capturedKey));

            var labelTmp = ModalUiKit.CreateTmp(
                "Label",
                innerGo.transform,
                _sansFont != null ? _sansFont : _serifFont,
                15.5f,
                accentColor,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            labelTmp.enableAutoSizing = true;
            labelTmp.fontSizeMin = 12.8f;
            labelTmp.fontSizeMax = 15.5f;
            ModalUiKit.StretchFull(labelTmp.rectTransform, 6f, 2f);
            labelTmp.text = label;

            list.Add(new FilterChipVisual
            {
                FilterKey = key,
                Button = btn,
                BgImage = bgImg,
                BorderImage = borderImg,
                Label = labelTmp,
                AccentColor = accentColor,
            });
        }

        private void ApplyCardFilter(string filterKey)
        {
            _activeCardFilter = string.IsNullOrEmpty(filterKey) ? "ALL" : filterKey;
            RefreshChipVisuals(_cardFilterChips, _activeCardFilter);
            RefreshFilteredRowsAndEmptyState(resetScrollTop: _currentTab == 1);
        }

        private static bool MatchesCardFilter(CardLoreInfo info, string filterKey)
        {
            if (filterKey == "ALL") return true;
            string cat = info.CategoryVi ?? string.Empty;
            return filterKey switch
            {
                "BASIC" => cat.IndexOf("Cơ Bản", StringComparison.OrdinalIgnoreCase) >= 0,
                "SCROLL" => cat.IndexOf("Cẩm Nang Chờ", StringComparison.OrdinalIgnoreCase) < 0
                         && cat.IndexOf("Cẩm Nang Thời Gian", StringComparison.OrdinalIgnoreCase) < 0
                         && cat.IndexOf("Cẩm Nang", StringComparison.OrdinalIgnoreCase) >= 0,
                "DELAYED" => cat.IndexOf("Cẩm Nang Chờ", StringComparison.OrdinalIgnoreCase) >= 0
                          || cat.IndexOf("Cẩm Nang Thời Gian", StringComparison.OrdinalIgnoreCase) >= 0,
                "EQUIP" => cat.IndexOf("Vũ Khí", StringComparison.OrdinalIgnoreCase) >= 0
                        || cat.IndexOf("Phòng Cụ", StringComparison.OrdinalIgnoreCase) >= 0
                        || cat.IndexOf("Ngựa Thủ", StringComparison.OrdinalIgnoreCase) >= 0
                        || cat.IndexOf("Ngựa Công", StringComparison.OrdinalIgnoreCase) >= 0
                        || cat.IndexOf("Khinh Công", StringComparison.OrdinalIgnoreCase) >= 0
                        || cat.IndexOf("Thân Pháp -1", StringComparison.OrdinalIgnoreCase) >= 0,
                _ => true,
            };
        }

        private void ApplyHeroFilter(string filterKey)
        {
            _activeHeroFilter = string.IsNullOrEmpty(filterKey) ? "ALL" : filterKey;
            RefreshChipVisuals(_heroFilterChips, _activeHeroFilter);
            RefreshFilteredRowsAndEmptyState(resetScrollTop: _currentTab == 2);
        }

        private void RefreshFilteredRowsAndEmptyState(bool resetScrollTop)
        {
            int visibleCardCount = 0;
            for (int i = 0; i < _cardRows.Count; i++)
            {
                FilterableCardRow item = _cardRows[i];
                if (item.RowObject == null) continue;
                bool visible = MatchesCardFilter(item.Info, _activeCardFilter) &&
                               MatchesNormalizedTokens(item.NormalizedSearchBlob, _normalizedQueryTokens);
                if (item.RowObject.activeSelf != visible)
                {
                    item.RowObject.SetActive(visible);
                }
                if (visible) visibleCardCount++;
            }

            int visibleHeroCount = 0;
            for (int i = 0; i < _heroRows.Count; i++)
            {
                FilterableHeroRow item = _heroRows[i];
                if (item.RowObject == null) continue;
                bool visible = MatchesHeroFilter(item.Info, _activeHeroFilter) &&
                               MatchesNormalizedTokens(item.NormalizedSearchBlob, _normalizedQueryTokens);
                if (item.RowObject.activeSelf != visible)
                {
                    item.RowObject.SetActive(visible);
                }
                if (visible) visibleHeroCount++;
            }

            if (_emptySearchCardObj != null)
            {
                bool showEmpty = (_currentTab == 1 && visibleCardCount == 0) ||
                                 (_currentTab == 2 && visibleHeroCount == 0);
                if (_emptySearchCardObj.activeSelf != showEmpty)
                {
                    _emptySearchCardObj.SetActive(showEmpty);
                }
            }

            if (resetScrollTop)
            {
                RebuildScrollLayoutAndResetTop();
            }
            else if (_contentRect != null)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRect);
            }
        }

        private static string[] TokenizeNormalizedQuery(string query)
        {
            string normalized = RemoveVietnameseDiacritics(query);
            if (string.IsNullOrEmpty(normalized))
            {
                return Array.Empty<string>();
            }
            return normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        }

        private static bool MatchesNormalizedTokens(string normalizedBlob, string[] queryTokens)
        {
            if (queryTokens == null || queryTokens.Length == 0) return true;
            if (string.IsNullOrEmpty(normalizedBlob)) return false;

            for (int i = 0; i < queryTokens.Length; i++)
            {
                if (normalizedBlob.IndexOf(queryTokens[i], StringComparison.Ordinal) < 0)
                {
                    return false;
                }
            }
            return true;
        }

        private static string BuildCardSearchBlob(CardLoreInfo info)
        {
            (_, string pillLabelVi) = CuuChauPalette.ResolveCardHeaderTag(info.CardKey);
            string glossaryVi = CuuChauLoreLookup.BuildKeywordGlossaryVi(info.EffectVi);
            string extraTags = string.Empty;
            if (!string.IsNullOrEmpty(info.EffectVi) &&
                (info.EffectVi.IndexOf("hồi 1 máu", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 info.EffectVi.IndexOf("hồi lại 1 máu", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                extraTags = "hồi máu cứu mạng trị thương sinh lực";
            }
            if (!string.IsNullOrEmpty(info.CategoryVi) &&
                info.CategoryVi.IndexOf("Cẩm Nang", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                extraTags += " bí kíp ấn chú bùa";
            }

            return RemoveVietnameseDiacritics(
                $"{info.CardKey} {info.NameVi} {info.CategoryVi} {pillLabelVi} {info.EffectVi} {glossaryVi} {extraTags}");
        }

        private static string BuildHeroSearchBlob(HeroLoreInfo info)
        {
            string diffVi = CuuChauLoreLookup.GetDifficultyLabelVi(info.Difficulty);
            string factionVi = CuuChauPalette.GetFactionNameVi(info.FactionCode);
            string lordTag = info.IsLordCandidate ? "Hợp Chủ Công Minh Chủ" : string.Empty;
            string glossaryVi = CuuChauLoreLookup.BuildKeywordGlossaryVi(info.SkillDescVi);

            return RemoveVietnameseDiacritics(
                $"{info.HeroId} {info.LegacyId} {info.NameVi} {info.TitleVi} {info.FactionVi} {factionVi} {diffVi} {info.RoleTagVi} {info.SkillNameVi} {info.SkillDescVi} {info.BeginnerTipVi} {lordTag} {glossaryVi}");
        }

        private static bool MatchesHeroFilter(HeroLoreInfo info, string filterKey)
        {
            if (filterKey == "ALL") return true;
            if (filterKey == "EASY") return info.Difficulty <= 1;
            return string.Equals(info.FactionCode, filterKey, StringComparison.OrdinalIgnoreCase);
        }

        private static void RefreshChipVisuals(List<FilterChipVisual> chips, string activeKey)
        {
            for (int i = 0; i < chips.Count; i++)
            {
                FilterChipVisual chip = chips[i];
                bool active = string.Equals(chip.FilterKey, activeKey, StringComparison.OrdinalIgnoreCase);
                if (chip.BgImage != null)
                {
                    chip.BgImage.color = active ? ModalUiKit.ActiveChipFillColor : ModalUiKit.ObsidianSubCardColor;
                }
                if (chip.BorderImage != null)
                {
                    chip.BorderImage.color = active ? ModalUiKit.GoldIvoryColor : ModalUiKit.BronzeMutedColor;
                }
                if (chip.Label != null)
                {
                    chip.Label.color = active ? ModalUiKit.CinnabarTextColor : chip.AccentColor;
                }
            }
        }

        private GameObject CreateTabSection(string name)
        {
            var go = new GameObject(
                name,
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            go.transform.SetParent(_contentRect, false);

            var vlg = go.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = go.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return go;
        }

        private void PopulateRulesTab(Transform parent)
        {
            // Top Highlighted Quick-Start Summary for First-Time Players (fontSize >= 16f)
            AddRuleCard(
                parent,
                "Tóm Tắt Nhanh Cho Người Mới (Đọc 30 Giây Nắm Ngay Luật Cốt Lõi)",
                "• <b>Nhịp 6 Pha Mỗi Lượt:</b> 1. Chuẩn Bị -> 2. Phán Xét (lật bài giải bùa Cẩm Nang Chờ trước mặt) -> 3. Rút Bài (rút 2 lá) -> 4. Xuất Chiêu (tối đa 1 Đánh Chém + Cẩm Nang / Trang Bị) -> 5. Bỏ Bài (giữ tối đa số lá bằng Máu hiện tại) -> 6. Kết Lượt.\n" +
                "• <b>Mục Tiêu 4 Thân Phận:</b> <color=#F4A261>Chủ Công</color> (lộ diện, +1 Máu): Hạ hết Nghĩa Quân & Ám Ảnh · <color=#7AB4F5>Hộ Pháp</color>: Bảo vệ Chủ Công · <color=#F87C74>Nghĩa Quân</color>: Hạ gục Chủ Công · <color=#CBD5E1>Ám Ảnh</color>: Trụ lại sống sót cuối cùng.",
                highlighted: true);

            AddRuleCard(
                parent,
                "1. Điều Kiện Thắng & Thân Phận Chi Tiết (4–8 Người)",
                "• Chủ Công (Lật công khai đầu ván, luôn được +1 máu tối đa ở mọi bàn 4–8 người): Hạ toàn bộ Nghĩa Quân & Ám Ảnh.\n" +
                "• Hộ Pháp (Ẩn): Bảo vệ Chủ Công sống sót và tiêu diệt hết Nghĩa Quân cùng Ám Ảnh.\n" +
                "• Nghĩa Quân (Ẩn): Hạ gục Chủ Công (thắng ngay trừ khi Ám Ảnh là người duy nhất còn sống).\n" +
                "• Ám Ảnh (Ẩn): Là cao thủ duy nhất sống sót cuối cùng trên bàn đấu.");

            AddRuleCard(
                parent,
                "2. Bảng Phân Bổ Thân Phận Chuẩn",
                "• 4 người: 1 Chủ Công · 0 Hộ Pháp · 2 Nghĩa Quân · 1 Ám Ảnh\n" +
                "• 5 người: 1 Chủ Công · 1 Hộ Pháp · 2 Nghĩa Quân · 1 Ám Ảnh\n" +
                "• 6 người: 1 Chủ Công · 1 Hộ Pháp · 3 Nghĩa Quân · 1 Ám Ảnh\n" +
                "• 7 người: 1 Chủ Công · 2 Hộ Pháp · 3 Nghĩa Quân · 1 Ám Ảnh\n" +
                "• 8 người: 1 Chủ Công · 2 Hộ Pháp · 3 Nghĩa Quân · 2 Ám Ảnh");

            AddRuleCard(
                parent,
                "3. Khoảng Cách, Tầm Đánh & Thưởng Phạt Hạ Gục",
                "• Khoảng cách bàn tròn tính theo chiều ngắn nhất giữa các ghế còn sống (hiển thị sẵn nhãn Kc: X trên từng ghế).\n" +
                "• Ngựa Thủ +1 cộng thêm +1 vào khoảng cách địch nhắm tới bạn; Ngựa Công -1 giảm 1 khoảng cách bạn nhắm tới địch.\n" +
                "• Kết liễu Nghĩa Quân: Người hạ gục rút thưởng ngay 3 lá bài (tính cả khi Chủ Công hạ gục).\n" +
                "• Chủ Công hạ nhầm Hộ Pháp: Chủ Công phải bỏ toàn bộ bài trên tay và khu trang bị.");

            AddRuleCard(
                parent,
                "4. Phím Tắt & Thao Tác Nhanh",
                "• Phím số 1 đến 9: Chọn nhanh lá bài trên tay (hoặc phím 1–5 khi đang Chọn Hiệp Khách).\n" +
                "• Kéo thả bài (hoặc bấm bài rồi bấm ghế): Xuất chiêu vào mục tiêu hợp lệ; rà chuột lên lá tối để biết lý do chưa đánh được.\n" +
                "• Chuột phải vào ghế đối thủ: Đánh dấu ghi chú suy luận thân phận (? Hộ Pháp / ? Nghĩa Quân / ? Ám Ảnh).\n" +
                "• Phím Enter / Space: Xác nhận hành động chính · Phím E: Kết thúc Pha Xuất Chiêu · Phím Tab: Đóng/Mở Sổ Tay · Phím F2: Trọng Tài.");
        }

        private void PopulateCardsTab(Transform parent)
        {
            _cardRows.Clear();
            IReadOnlyList<CardLoreInfo> cards = CuuChauLoreLookup.GetAllCards();
            for (int i = 0; i < cards.Count; i++)
            {
                CardLoreInfo c = cards[i];
                GameObject row = AddCardEntryRow(parent, c);
                _cardRows.Add(new FilterableCardRow
                {
                    Info = c,
                    RowObject = row,
                    NormalizedSearchBlob = BuildCardSearchBlob(c),
                });
            }
        }

        private void PopulateHeroesTab(Transform parent)
        {
            _heroRows.Clear();
            IReadOnlyList<HeroLoreInfo> heroes = CuuChauLoreLookup.GetAllHeroes();
            for (int i = 0; i < heroes.Count; i++)
            {
                HeroLoreInfo h = heroes[i];
                GameObject row = AddHeroEntryRow(parent, h);
                _heroRows.Add(new FilterableHeroRow
                {
                    Info = h,
                    RowObject = row,
                    NormalizedSearchBlob = BuildHeroSearchBlob(h),
                });
            }
        }

        private void AddRuleCard(Transform parent, string title, string body, bool highlighted = false)
        {
            var cardGo = new GameObject(
                "RuleCard",
                typeof(RectTransform),
                typeof(Image),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            cardGo.transform.SetParent(parent, false);
            cardGo.GetComponent<Image>().color = highlighted
                ? new Color(0.125f, 0.095f, 0.068f, 0.98f)
                : ModalUiKit.ObsidianSubCardColor;

            var outline = cardGo.AddComponent<Outline>();
            outline.effectColor = highlighted ? ModalUiKit.BronzeBorderColor : ModalUiKit.BronzeSubtleColor;
            outline.effectDistance = new Vector2(1f, -1f);

            var vlg = cardGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 14, 14);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = cardGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var titleTmp = ModalUiKit.CreateTmp(
                "RuleTitle",
                cardGo.transform,
                _serifFont != null ? _serifFont : _sansFont,
                19f,
                ModalUiKit.GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.TopLeft,
                wrap: true);
            titleTmp.text = title;

            var bodyTmp = ModalUiKit.CreateTmp(
                "RuleBody",
                cardGo.transform,
                _sansFont != null ? _sansFont : _serifFont,
                16f,
                ModalUiKit.BodyIvoryColor,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                wrap: true);
            bodyTmp.lineSpacing = 4f;
            bodyTmp.text = body;
        }

        private GameObject AddCardEntryRow(Transform parent, CardLoreInfo info)
        {
            var rowGo = new GameObject(
                $"CardRow_{info.CardKey}",
                typeof(RectTransform),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(ContentSizeFitter));
            rowGo.transform.SetParent(parent, false);
            rowGo.GetComponent<Image>().color = ModalUiKit.ObsidianSubCardColor;

            var outline = rowGo.AddComponent<Outline>();
            outline.effectColor = ModalUiKit.BronzeSubtleColor;
            outline.effectDistance = new Vector2(1f, -1f);

            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 16, 12, 12);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var fitter = rowGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var thumbGo = new GameObject("Thumb", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            thumbGo.transform.SetParent(rowGo.transform, false);
            var thumbLe = thumbGo.GetComponent<LayoutElement>();
            thumbLe.preferredWidth = 58f;
            thumbLe.preferredHeight = 58f;
            thumbLe.minWidth = 58f;
            thumbLe.minHeight = 58f;
            var thumbImg = thumbGo.GetComponent<Image>();
            Sprite art = _catalog != null ? _catalog.FindCardArt(info.CardKey) : null;
            thumbImg.sprite = art;
            thumbImg.preserveAspect = true;
            thumbImg.color = art != null ? Color.white : ModalUiKit.ObsidianInsetColor;

            var colGo = new GameObject(
                "TextCol",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            colGo.transform.SetParent(rowGo.transform, false);
            var colLe = colGo.GetComponent<LayoutElement>();
            colLe.flexibleWidth = 1f;

            var colVlg = colGo.GetComponent<VerticalLayoutGroup>();
            colVlg.spacing = 4f;
            colVlg.childControlWidth = true;
            colVlg.childControlHeight = true;
            colVlg.childForceExpandWidth = true;
            colVlg.childForceExpandHeight = false;

            var titleTmp = ModalUiKit.CreateTmp(
                "CardTitle",
                colGo.transform,
                _serifFont != null ? _serifFont : _sansFont,
                18f,
                ModalUiKit.GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.TopLeft,
                wrap: true);
            titleTmp.text = $"{info.NameVi} · <color=#D6C39A>{info.CategoryVi}</color> ({info.DeckCount} lá)";

            var descTmp = ModalUiKit.CreateTmp(
                "CardEffect",
                colGo.transform,
                _sansFont != null ? _sansFont : _serifFont,
                16f,
                ModalUiKit.BodyIvoryColor,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                wrap: true);
            descTmp.lineSpacing = 3.5f;
            descTmp.text = info.EffectVi;

            return rowGo;
        }

        private GameObject AddHeroEntryRow(Transform parent, HeroLoreInfo info)
        {
            var rowGo = new GameObject(
                $"HeroRow_{info.HeroId}",
                typeof(RectTransform),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(ContentSizeFitter));
            rowGo.transform.SetParent(parent, false);
            rowGo.GetComponent<Image>().color = ModalUiKit.ObsidianSubCardColor;

            var outline = rowGo.AddComponent<Outline>();
            outline.effectColor = ModalUiKit.BronzeSubtleColor;
            outline.effectDistance = new Vector2(1f, -1f);

            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 16, 12, 12);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var fitter = rowGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var thumbGo = new GameObject("PortraitThumb", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            thumbGo.transform.SetParent(rowGo.transform, false);
            var thumbLe = thumbGo.GetComponent<LayoutElement>();
            thumbLe.preferredWidth = 70f;
            thumbLe.preferredHeight = 70f;
            thumbLe.minWidth = 70f;
            thumbLe.minHeight = 70f;
            var thumbImg = thumbGo.GetComponent<Image>();
            Sprite heroSprite = ModalUiKit.ResolveHeroSprite(_catalog, info);
            thumbImg.sprite = heroSprite;
            thumbImg.preserveAspect = true;
            thumbImg.color = heroSprite != null ? Color.white : ModalUiKit.GetFactionBadgeBgColor(info.FactionCode);

            if (heroSprite == null)
            {
                var mono = ModalUiKit.CreateTmp(
                    "Monogram",
                    thumbGo.transform,
                    _serifFont != null ? _serifFont : _sansFont,
                    20f,
                    ModalUiKit.GetFactionAccentColor(info.FactionCode),
                    FontStyles.Bold,
                    TextAlignmentOptions.Center);
                ModalUiKit.StretchFull(mono.rectTransform, 2f, 2f);
                mono.text = ModalUiKit.BuildMonogram(info.NameVi);
            }

            var colGo = new GameObject(
                "TextCol",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            colGo.transform.SetParent(rowGo.transform, false);
            var colLe = colGo.GetComponent<LayoutElement>();
            colLe.flexibleWidth = 1f;

            var colVlg = colGo.GetComponent<VerticalLayoutGroup>();
            colVlg.spacing = 4f;
            colVlg.childControlWidth = true;
            colVlg.childControlHeight = true;
            colVlg.childForceExpandWidth = true;
            colVlg.childForceExpandHeight = false;

            TMP_FontAsset uiSans = _sansFont != null ? _sansFont : _serifFont;
            string factionHex = ModalUiKit.GetFactionAccentHex(info.FactionCode);
            string diffRich = ModalUiKit.FormatDifficultyRichText(info.Difficulty, uiSans);
            string lordTag = info.IsLordCandidate ? " · <color=#F5E3AB>Hợp Chủ Công</color>" : string.Empty;

            var titleTmp = ModalUiKit.CreateTmp(
                "HeroTitle",
                colGo.transform,
                _serifFont != null ? _serifFont : _sansFont,
                18f,
                ModalUiKit.GoldIvoryColor,
                FontStyles.Bold,
                TextAlignmentOptions.TopLeft,
                wrap: true);
            titleTmp.text = $"{info.NameVi} · {info.TitleVi}  <color={factionHex}>[{info.FactionVi}]</color> · {info.MaxHp} Máu · {diffRich} · {info.RoleTagVi}{lordTag}";

            var descTmp = ModalUiKit.CreateTmp(
                "HeroSkills",
                colGo.transform,
                uiSans,
                16f,
                ModalUiKit.BodyIvoryColor,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                wrap: true);
            descTmp.lineSpacing = 3.5f;
            string highlightedSkills = CuuChauLoreLookup.HighlightCardLinksRichText(info.SkillDescVi, clickableLinkTags: true);
            descTmp.text = string.IsNullOrWhiteSpace(info.BeginnerTipVi)
                ? highlightedSkills
                : $"{highlightedSkills}\n<color=#5CE0B5><b>Mẹo chơi:</b> {CuuChauLoreLookup.HighlightCardLinksRichText(info.BeginnerTipVi, clickableLinkTags: true)}</color>";
            _cardPreviewPopover?.BindRelay(descTmp);

            return rowGo;
        }
    }
}
