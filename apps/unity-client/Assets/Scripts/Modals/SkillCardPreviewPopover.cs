using System;
using CuuChau.Cards;
using CuuChau.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CuuChau.Modals
{
    /// <summary>
    /// Bắt sự kiện rà chuột lên các liên kết &lt;link="card:..."&gt; trong văn bản kỹ năng Hiệp Khách
    /// và truyền (cardKey, pointerScreenPos) tới khung xem trước lá bài tương ứng.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class TmpCardLinkHoverRelay : MonoBehaviour,
        IPointerMoveHandler,
        IPointerExitHandler
    {
        private TextMeshProUGUI _tmp;
        private Canvas _rootCanvas;
        private string _activeCardKey = string.Empty;

        public event Action<string, Vector2> OnCardLinkHovered;
        public event Action OnCardLinkHoverExited;

        private void Awake()
        {
            _tmp = GetComponent<TextMeshProUGUI>();
            _rootCanvas = GetComponentInParent<Canvas>();
        }

        private void OnDisable()
        {
            ClearHoverState();
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (_tmp == null) _tmp = GetComponent<TextMeshProUGUI>();
            if (_tmp == null || eventData == null)
            {
                ClearHoverState();
                return;
            }

            Camera cam = ResolveEventCamera(eventData);
            int linkIndex = TMP_TextUtilities.FindIntersectingLink(_tmp, eventData.position, cam);
            if (linkIndex < 0 || _tmp.textInfo == null || linkIndex >= _tmp.textInfo.linkCount)
            {
                ClearHoverState();
                return;
            }

            TMP_LinkInfo linkInfo = _tmp.textInfo.linkInfo[linkIndex];
            string linkId = linkInfo.GetLinkID();
            const string prefix = "card:";
            if (string.IsNullOrEmpty(linkId) || !linkId.StartsWith(prefix, StringComparison.Ordinal))
            {
                ClearHoverState();
                return;
            }

            string cardKey = linkId.Substring(prefix.Length);
            if (string.IsNullOrEmpty(cardKey))
            {
                ClearHoverState();
                return;
            }

            _activeCardKey = cardKey;
            OnCardLinkHovered?.Invoke(cardKey, eventData.position);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ClearHoverState();
        }

        private void ClearHoverState()
        {
            if (!string.IsNullOrEmpty(_activeCardKey))
            {
                _activeCardKey = string.Empty;
                OnCardLinkHoverExited?.Invoke();
            }
        }

        private Camera ResolveEventCamera(PointerEventData eventData)
        {
            if (eventData.pressEventCamera != null) return eventData.pressEventCamera;
            if (eventData.enterEventCamera != null) return eventData.enterEventCamera;
            if (_rootCanvas == null) _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas == null || _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
            return _rootCanvas.worldCamera != null ? _rootCanvas.worldCamera : Camera.main;
        }
    }

    /// <summary>
    /// Hộp nổi xem trước lá bài (hình minh họa khung Tuyên Giấy + loại bài + số lượng + mô tả cổ phong)
    /// bật ngay khi người chơi đưa chuột vào tên lá bài đổi màu bên trong mô tả kỹ năng Tướng.
    /// Toàn bộ thành phần con tắt raycastTarget để không bao giờ giật nhấp nháy lúc rà chuột.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SkillCardPreviewPopover : MonoBehaviour
    {
        private static readonly Vector2 PanelSize = new(448f, 206f);

        private RectTransform _rootRect;
        private RectTransform _clampContainer;
        private Canvas _rootCanvas;
        private VisualCatalogSO _catalog;
        private TMP_FontAsset _serifFont;
        private TMP_FontAsset _sansFont;

        private Image _cardFrameImg;
        private Image _cardArtImg;
        private TextMeshProUGUI _miniCardTitleText;
        private TextMeshProUGUI _miniCardCatText;
        private Image _miniCardCatBg;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _metaText;
        private TextMeshProUGUI _descText;

        private string _currentCardKey = string.Empty;
        private bool _built;

        public string CurrentCardKey => _currentCardKey;
        public bool IsShowing => gameObject.activeSelf && !string.IsNullOrEmpty(_currentCardKey);

        public void Initialize(
            RectTransform clampContainer,
            VisualCatalogSO catalog,
            TMP_FontAsset serifFont,
            TMP_FontAsset sansFont)
        {
            _clampContainer = clampContainer;
            _catalog = catalog;
            _serifFont = serifFont;
            _sansFont = sansFont;
            _rootCanvas = clampContainer != null ? clampContainer.GetComponentInParent<Canvas>() : GetComponentInParent<Canvas>();
            BuildIfNeeded();
            Hide();
        }

        public void BindRelay(TextMeshProUGUI tmp)
        {
            if (tmp == null) return;
            tmp.raycastTarget = true;
            tmp.richText = true;
            var relay = tmp.GetComponent<TmpCardLinkHoverRelay>();
            if (relay == null) relay = tmp.gameObject.AddComponent<TmpCardLinkHoverRelay>();
            relay.OnCardLinkHovered -= HandleLinkHovered;
            relay.OnCardLinkHovered += HandleLinkHovered;
            relay.OnCardLinkHoverExited -= Hide;
            relay.OnCardLinkHoverExited += Hide;
        }

        public void ShowCardPreview(string cardKey, Vector2 pointerScreenPos)
        {
            if (string.IsNullOrWhiteSpace(cardKey))
            {
                Hide();
                return;
            }

            BuildIfNeeded();
            if (!string.Equals(_currentCardKey, cardKey, StringComparison.Ordinal))
            {
                _currentCardKey = cardKey;
                BindCardData(cardKey);
            }

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            PositionNearScreenPoint(pointerScreenPos);
        }

        public void Hide()
        {
            _currentCardKey = string.Empty;
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void HandleLinkHovered(string cardKey, Vector2 screenPos)
        {
            ShowCardPreview(cardKey, screenPos);
        }

        private void BindCardData(string cardKey)
        {
            CardLoreInfo lore = CuuChauLoreLookup.GetCardInfo(cardKey);
            Sprite art = _catalog != null ? _catalog.FindCardArt(cardKey) : null;
            if (_cardArtImg != null)
            {
                _cardArtImg.sprite = art;
                _cardArtImg.enabled = art != null;
            }
            if (_miniCardTitleText != null)
            {
                _miniCardTitleText.text = lore.NameVi;
            }
            (CardCategoryTone catTone, string pillLabelVi) = CuuChauPalette.ResolveCardHeaderTag(cardKey);
            CardCategoryVisualTheme catTheme = CuuChauPalette.GetCardCategoryTheme(catTone);
            if (_miniCardCatBg != null) _miniCardCatBg.color = catTheme.PillBgColor;
            if (_miniCardCatText != null)
            {
                _miniCardCatText.text = pillLabelVi;
                _miniCardCatText.color = catTheme.PillTextColor;
            }

            if (_titleText != null) _titleText.text = lore.NameVi;
            if (_metaText != null) _metaText.text = $"{lore.CategoryVi} · {lore.DeckCount} lá trong bộ bài";
            if (_descText != null) _descText.text = lore.EffectVi;
        }

        private void PositionNearScreenPoint(Vector2 screenPos)
        {
            if (_rootRect == null) _rootRect = GetComponent<RectTransform>();
            if (_clampContainer == null)
            {
                _rootRect.anchoredPosition = Vector2.zero;
                return;
            }

            Camera cam = (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? (_rootCanvas.worldCamera != null ? _rootCanvas.worldCamera : Camera.main)
                : null;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_clampContainer, screenPos, cam, out Vector2 localPt))
            {
                localPt = Vector2.zero;
            }

            Rect bounds = _clampContainer.rect;
            float halfW = PanelSize.x * 0.5f;
            float halfH = PanelSize.y * 0.5f;
            const float margin = 16f;

            // Ưu tiên hiện phía trên con trỏ; nếu sát mép trên thì lật xuống dưới
            Vector2 desired = localPt + new Vector2(0f, halfH + 22f);
            if (desired.y + halfH > bounds.yMax - margin)
            {
                desired.y = localPt.y - (halfH + 22f);
            }

            float minX = bounds.xMin + margin + halfW;
            float maxX = bounds.xMax - margin - halfW;
            float minY = bounds.yMin + margin + halfH;
            float maxY = bounds.yMax - margin - halfH;

            desired.x = minX <= maxX ? Mathf.Clamp(desired.x, minX, maxX) : bounds.center.x;
            desired.y = minY <= maxY ? Mathf.Clamp(desired.y, minY, maxY) : bounds.center.y;
            _rootRect.anchoredPosition = desired;
        }

        private void BuildIfNeeded()
        {
            if (_built) return;
            _built = true;

            _rootRect = GetComponent<RectTransform>();
            _rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            _rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            _rootRect.pivot = new Vector2(0.5f, 0.5f);
            _rootRect.sizeDelta = PanelSize;

            var outerImg = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            outerImg.color = CuuChauPalette.AntiqueBronze;
            outerImg.raycastTarget = false;

            var innerGo = new GameObject("InnerPanel", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(_rootRect, false);
            var innerRt = innerGo.GetComponent<RectTransform>();
            ModalUiKit.StretchFull(innerRt, 1.5f, 1.5f);
            var innerImg = innerGo.GetComponent<Image>();
            innerImg.color = new Color(0.055f, 0.044f, 0.036f, 0.985f);
            innerImg.raycastTarget = false;

            // Left: Miniature Visual Card (126x178) showing exact card face
            var miniGo = new GameObject("MiniCard", typeof(RectTransform), typeof(Image));
            miniGo.transform.SetParent(innerRt, false);
            var miniRt = miniGo.GetComponent<RectTransform>();
            miniRt.anchorMin = new Vector2(0f, 0.5f);
            miniRt.anchorMax = new Vector2(0f, 0.5f);
            miniRt.pivot = new Vector2(0f, 0.5f);
            miniRt.anchoredPosition = new Vector2(12f, 0f);
            miniRt.sizeDelta = new Vector2(126f, 178f);

            _cardFrameImg = miniGo.GetComponent<Image>();
            if (_catalog != null && _catalog.cardFrame9Slice != null)
            {
                _cardFrameImg.sprite = _catalog.cardFrame9Slice;
                _cardFrameImg.type = Image.Type.Sliced;
                _cardFrameImg.pixelsPerUnitMultiplier = 1.9f;
                _cardFrameImg.color = Color.white;
            }
            else
            {
                _cardFrameImg.color = CuuChauPalette.XuanParchment;
            }
            _cardFrameImg.raycastTarget = false;

            var artBorderGo = new GameObject("ArtBorder", typeof(RectTransform), typeof(Image));
            artBorderGo.transform.SetParent(miniRt, false);
            var artBorderRt = artBorderGo.GetComponent<RectTransform>();
            artBorderRt.anchorMin = new Vector2(0.5f, 0.5f);
            artBorderRt.anchorMax = new Vector2(0.5f, 0.5f);
            artBorderRt.anchoredPosition = new Vector2(0f, -20f);
            artBorderRt.sizeDelta = new Vector2(102f, 96f);
            var abImg = artBorderGo.GetComponent<Image>();
            abImg.color = CuuChauPalette.AntiqueBronzeMuted;
            abImg.raycastTarget = false;

            var artGo = new GameObject("CardArt", typeof(RectTransform), typeof(Image));
            artGo.transform.SetParent(miniRt, false);
            var artRt = artGo.GetComponent<RectTransform>();
            artRt.anchorMin = new Vector2(0.5f, 0.5f);
            artRt.anchorMax = new Vector2(0.5f, 0.5f);
            artRt.anchoredPosition = new Vector2(0f, -20f);
            artRt.sizeDelta = new Vector2(100f, 94f);
            _cardArtImg = artGo.GetComponent<Image>();
            _cardArtImg.preserveAspect = false;
            _cardArtImg.raycastTarget = false;

            _miniCardTitleText = ModalUiKit.CreateTmp(
                "MiniTitle",
                miniRt,
                _serifFont != null ? _serifFont : _sansFont,
                13.5f,
                CuuChauPalette.ObsidianInk,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                wrap: true);
            _miniCardTitleText.enableAutoSizing = true;
            _miniCardTitleText.fontSizeMin = 10.5f;
            _miniCardTitleText.fontSizeMax = 13.5f;
            _miniCardTitleText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            _miniCardTitleText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _miniCardTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _miniCardTitleText.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            _miniCardTitleText.rectTransform.sizeDelta = new Vector2(104f, 32f);

            var pillGo = new GameObject("CatPill", typeof(RectTransform), typeof(Image));
            pillGo.transform.SetParent(miniRt, false);
            var pillRt = pillGo.GetComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(0.5f, 0.5f);
            pillRt.anchorMax = new Vector2(0.5f, 0.5f);
            pillRt.anchoredPosition = new Vector2(0f, 39f);
            pillRt.sizeDelta = new Vector2(100f, 18f);
            _miniCardCatBg = pillGo.GetComponent<Image>();
            _miniCardCatBg.color = CuuChauPalette.ObsidianPlate;
            _miniCardCatBg.raycastTarget = false;

            _miniCardCatText = ModalUiKit.CreateTmp(
                "CatLabel",
                pillRt,
                _sansFont != null ? _sansFont : _serifFont,
                10.5f,
                CuuChauPalette.GoldIvoryText,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                wrap: false);
            _miniCardCatText.enableAutoSizing = true;
            _miniCardCatText.fontSizeMin = 8.5f;
            _miniCardCatText.fontSizeMax = 10.5f;
            ModalUiKit.StretchFull(_miniCardCatText.rectTransform, 4f, 1f);

            // Right: Title + Category + Rewritten Medieval Explanation
            float rightLeft = 150f;
            _titleText = ModalUiKit.CreateTmp(
                "PreviewCardTitle",
                innerRt,
                _serifFont != null ? _serifFont : _sansFont,
                19f,
                CuuChauPalette.GoldIvoryText,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                wrap: false);
            _titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _titleText.rectTransform.offsetMin = new Vector2(rightLeft, -40f);
            _titleText.rectTransform.offsetMax = new Vector2(-14f, -12f);

            _metaText = ModalUiKit.CreateTmp(
                "PreviewCardMeta",
                innerRt,
                _sansFont != null ? _sansFont : _serifFont,
                13.5f,
                CuuChauPalette.BronzeGoldText,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                wrap: false);
            _metaText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _metaText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _metaText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _metaText.rectTransform.offsetMin = new Vector2(rightLeft, -62f);
            _metaText.rectTransform.offsetMax = new Vector2(-14f, -40f);

            var sepGo = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            sepGo.transform.SetParent(innerRt, false);
            var sepRt = sepGo.GetComponent<RectTransform>();
            sepRt.anchorMin = new Vector2(0f, 1f);
            sepRt.anchorMax = new Vector2(1f, 1f);
            sepRt.offsetMin = new Vector2(rightLeft, -68f);
            sepRt.offsetMax = new Vector2(-14f, -67f);
            var sepImg = sepGo.GetComponent<Image>();
            sepImg.color = ModalUiKit.BronzeSubtleColor;
            sepImg.raycastTarget = false;

            _descText = ModalUiKit.CreateTmp(
                "PreviewCardDesc",
                innerRt,
                _sansFont != null ? _sansFont : _serifFont,
                15f,
                CuuChauPalette.GoldIvoryText,
                FontStyles.Normal,
                TextAlignmentOptions.TopLeft,
                wrap: true);
            _descText.enableAutoSizing = true;
            _descText.fontSizeMin = 12.5f;
            _descText.fontSizeMax = 15f;
            _descText.lineSpacing = 3f;
            _descText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _descText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _descText.rectTransform.offsetMin = new Vector2(rightLeft, 12f);
            _descText.rectTransform.offsetMax = new Vector2(-14f, -74f);
        }
    }
}
