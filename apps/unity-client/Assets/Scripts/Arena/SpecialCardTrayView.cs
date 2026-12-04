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
    /// Khay hiển thị các lá Ấn Chú Phán Xét trì hoãn trên ghế
    /// (Điểm Huyệt Phong Mạch, Thiên Lôi Kiếp, Đoạn Lương) bằng thẻ đồng-chu sa trầm mặc (0% tím neon),
    /// hỗ trợ rê chuột hiện SilkScrollTooltipView giải thích hiệu ứng phán xét mà không chặn click ghế.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpecialCardTrayView : MonoBehaviour
    {
        private sealed class DelayedHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public Action OnEntered;
            public Action OnExited;

            public void OnPointerEnter(PointerEventData eventData) => OnEntered?.Invoke();
            public void OnPointerExit(PointerEventData eventData) => OnExited?.Invoke();
        }

        private sealed class PillView
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Border;
            public Image Background;
            public Image SuitIcon;
            public TextMeshProUGUI Label;
            public CardInstanceDto BoundCard;
        }

        private readonly List<PillView> _pills = new();
        private HorizontalLayoutGroup _layout;
        private VisualCatalogSO _catalog;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private SilkScrollTooltipView _cachedTooltip;
        private bool _showingTooltip;
        private bool _built;

        public event Action<bool> OnTrayHoverChanged;

        public void BuildHierarchyIfNeeded(VisualCatalogSO catalog, TMP_FontAsset sansFont, TMP_FontAsset monoFont)
        {
            _catalog = catalog;
            _sansFont = sansFont;
            _monoFont = monoFont;
            if (_built) return;

            var rect = transform as RectTransform;
            if (rect == null) rect = gameObject.AddComponent<RectTransform>();

            if (GetComponent<RectMask2D>() == null)
            {
                gameObject.AddComponent<RectMask2D>();
            }

            _layout = GetComponent<HorizontalLayoutGroup>();
            if (_layout == null) _layout = gameObject.AddComponent<HorizontalLayoutGroup>();
            _layout.spacing = 4f;
            _layout.childAlignment = TextAnchor.MiddleLeft;
            _layout.childControlWidth = false;
            _layout.childControlHeight = false;
            _layout.childForceExpandWidth = false;
            _layout.childForceExpandHeight = false;

            _built = true;
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            HideTooltipIfShown();
        }

        public void BindDelayedScrolls(List<CardInstanceDto> scrolls, VisualCatalogSO catalog)
        {
            if (catalog != null) _catalog = catalog;
            if (!_built) BuildHierarchyIfNeeded(_catalog, _sansFont, _monoFont);

            if (scrolls == null || scrolls.Count == 0)
            {
                Clear();
                return;
            }

            gameObject.SetActive(true);
            EnsurePillPool(scrolls.Count);

            for (int i = 0; i < _pills.Count; i++)
            {
                PillView pill = _pills[i];
                if (i >= scrolls.Count || scrolls[i] == null)
                {
                    pill.BoundCard = null;
                    pill.Root.SetActive(false);
                    continue;
                }

                CardInstanceDto card = scrolls[i];
                pill.BoundCard = card;
                pill.Root.SetActive(true);

                bool isLightning = string.Equals(card.CardKey, "thiem_dien", StringComparison.OrdinalIgnoreCase);
                bool isStarve = string.Equals(card.CardKey, "binh_luong_thon_doan", StringComparison.OrdinalIgnoreCase);
                Color toneBg = isLightning
                    ? CuuChauPalette.DelayedThunderBg
                    : (isStarve ? CuuChauPalette.DelayedStarveBg : CuuChauPalette.DelayedSealBg);

                Sprite chipSprite = _catalog != null ? _catalog.chipPlaque9Slice : null;
                if (chipSprite != null)
                {
                    pill.Border.sprite = chipSprite;
                    pill.Border.type = Image.Type.Sliced;
                    pill.Border.pixelsPerUnitMultiplier = 2.0f;
                    pill.Border.color = isLightning
                        ? new Color(0.95f, 0.86f, 0.68f, 1f)
                        : new Color(1.00f, 0.80f, 0.72f, 1f);
                    pill.Background.enabled = false;
                }
                else
                {
                    pill.Border.sprite = null;
                    pill.Border.type = Image.Type.Simple;
                    pill.Border.color = CuuChauPalette.DelayedPillBorder;
                    pill.Background.enabled = true;
                    pill.Background.color = toneBg;
                }

                Sprite suitSprite = _catalog != null ? _catalog.GetSuitSprite(card.Suit) : null;
                if (suitSprite != null)
                {
                    pill.SuitIcon.sprite = suitSprite;
                    pill.SuitIcon.color = CuuChauPalette.GetSuitOnDarkColor(card.Suit);
                    pill.SuitIcon.enabled = true;
                    pill.Label.rectTransform.offsetMin = new Vector2(20f, 0f);
                }
                else
                {
                    pill.SuitIcon.enabled = false;
                    pill.Label.rectTransform.offsetMin = new Vector2(6f, 0f);
                }

                string shortTitle = ResolveShortScrollName(card.CardKey, card.NameVi);
                string formattedRank = EquipmentSlotGrid.FormatCardRank(card.Rank);
                string rankText = string.IsNullOrEmpty(formattedRank) ? string.Empty : $"{formattedRank} ";
                pill.Label.text = $"{rankText}{shortTitle}";
                pill.Label.color = CuuChauPalette.GoldIvoryText;
            }
        }

        public void Clear()
        {
            HideTooltipIfShown();
            for (int i = 0; i < _pills.Count; i++)
            {
                if (_pills[i].Root != null)
                {
                    _pills[i].BoundCard = null;
                    _pills[i].Root.SetActive(false);
                }
            }
            gameObject.SetActive(false);
        }

        private void EnsurePillPool(int count)
        {
            while (_pills.Count < count)
            {
                _pills.Add(CreatePill(_pills.Count));
            }
        }

        private PillView CreatePill(int index)
        {
            var go = new GameObject($"DelayedPill_{index}", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(114f, 22f);

            var border = go.GetComponent<Image>();
            border.color = CuuChauPalette.DelayedPillBorder;
            border.raycastTarget = true;

            var innerGo = new GameObject("InnerBg", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(rt, false);
            var innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(1f, 1f);
            innerRt.offsetMax = new Vector2(-1f, -1f);
            var bg = innerGo.GetComponent<Image>();
            bg.color = CuuChauPalette.DelayedSealBg;
            bg.raycastTarget = false;

            var suitGo = new GameObject("Suit", typeof(RectTransform), typeof(Image));
            suitGo.transform.SetParent(rt, false);
            var suitRt = suitGo.GetComponent<RectTransform>();
            suitRt.anchorMin = new Vector2(0f, 0.5f);
            suitRt.anchorMax = new Vector2(0f, 0.5f);
            suitRt.pivot = new Vector2(0f, 0.5f);
            suitRt.anchoredPosition = new Vector2(4f, 0f);
            suitRt.sizeDelta = new Vector2(13f, 13f);
            var suitImg = suitGo.GetComponent<Image>();
            suitImg.preserveAspect = true;
            suitImg.raycastTarget = false;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(rt, false);
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(20f, 0f);
            textRt.offsetMax = new Vector2(-4f, 0f);

            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = _sansFont != null ? _sansFont : _monoFont;
            if (font != null) tmp.font = font;
            tmp.fontSize = 13.5f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 11f;
            tmp.fontSizeMax = 13.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = CuuChauPalette.GoldIvoryText;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;

            var pill = new PillView
            {
                Root = go,
                Rect = rt,
                Border = border,
                Background = bg,
                SuitIcon = suitImg,
                Label = tmp,
            };

            var relay = go.AddComponent<DelayedHoverRelay>();
            relay.OnEntered = () => ShowDelayedScrollTooltip(pill);
            relay.OnExited = HideTooltipIfShown;

            return pill;
        }

        private void ShowDelayedScrollTooltip(PillView pill)
        {
            if (pill?.BoundCard == null || string.IsNullOrEmpty(pill.BoundCard.CardKey)) return;

            OnTrayHoverChanged?.Invoke(true);
            if (_cachedTooltip == null)
            {
                _cachedTooltip = FindAnyObjectByType<SilkScrollTooltipView>(FindObjectsInactive.Include);
            }
            if (_cachedTooltip == null) return;

            RectTransform clampContainer = _cachedTooltip.transform.parent as RectTransform;
            if (clampContainer == null) return;

            CardInstanceDto card = pill.BoundCard;
            (string titleVi, string effectVi) = ResolveFullScrollLore(card.CardKey, card.NameVi);
            string rankStr = EquipmentSlotGrid.FormatCardRank(card.Rank);
            string suitVi = FormatSuitVi(card.Suit);
            string subtitle = string.IsNullOrEmpty(rankStr)
                ? $"Cẩm Nang Chờ · {suitVi}"
                : $"Cẩm Nang Chờ · {rankStr} {suitVi}";

            Vector3 worldPos = pill.Rect != null ? pill.Rect.position : transform.position;
            Vector3 local3 = clampContainer.InverseTransformPoint(worldPos);
            float offsetY = local3.y > 160f ? -130f : 130f;

            _cachedTooltip.ShowTooltip(titleVi, subtitle, effectVi, new Vector2(local3.x, local3.y + offsetY), clampContainer);
            _showingTooltip = true;
        }

        private void HideTooltipIfShown()
        {
            if (_showingTooltip)
            {
                _showingTooltip = false;
                if (_cachedTooltip != null)
                {
                    _cachedTooltip.Hide();
                }
            }
            OnTrayHoverChanged?.Invoke(false);
        }

        private static (string TitleVi, string EffectVi) ResolveFullScrollLore(string cardKey, string fallbackNameVi)
        {
            if (string.Equals(cardKey, "binh_luong_thon_doan", StringComparison.OrdinalIgnoreCase))
            {
                return (
                    "Đoạn Lương",
                    "Đặt bùa chờ trước mặt đối thủ: đầu lượt họ phải lật 1 lá kiểm tra, nếu không ra chất Chuồn sẽ mất Pha Rút Bài.");
            }

            CardLoreInfo lore = CuuChauLoreLookup.GetCardInfo(cardKey);
            if (!string.IsNullOrEmpty(lore.NameVi) && !string.Equals(lore.NameVi, cardKey, StringComparison.OrdinalIgnoreCase))
            {
                return (lore.NameVi, lore.EffectVi);
            }

            string title = !string.IsNullOrEmpty(fallbackNameVi) ? fallbackNameVi : "Cẩm Nang Chờ";
            return (title, "Đầu lượt của người đang giữ lá bài này, lật 1 lá trên chồng bài rút để kiểm tra hiệu ứng.");
        }

        private static string FormatSuitVi(string suit)
        {
            if (string.IsNullOrWhiteSpace(suit)) return string.Empty;
            return suit.Trim().ToUpperInvariant() switch
            {
                "SPADE" => "Chất Bích",
                "CLUB" => "Chất Chuồn",
                "HEART" => "Chất Cơ",
                "DIAMOND" => "Chất Rô",
                _ => suit,
            };
        }

        private static string ResolveShortScrollName(string cardKey, string fallbackNameVi)
        {
            return cardKey switch
            {
                "lac_bat_tu_thuc" => "Khóa Lượt",
                "thiem_dien" => "Sấm Sét",
                "binh_luong_thon_doan" => "Đoạn Lương",
                _ => string.IsNullOrEmpty(fallbackNameVi) ? "Bùa Chờ" : fallbackNameVi,
            };
        }
    }
}
