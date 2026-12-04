using System;
using CuuChau.Data;
using CuuChau.Net;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CuuChau.Arena
{
    /// <summary>
    /// Lưới trang bị ngửa (Vũ Khí, Phòng Cụ, Ngựa +1, Ngựa -1) trên mỗi ghế đấu.
    /// Ẩn hoàn toàn các ô trống để triệt tiêu 32 hộp rỗng gây nhiễu thị giác;
    /// khi trang bị dùng duy nhất bảng màu Gỗ Mun & Đồng Cổ thống nhất (#16110E + #DFB664),
    /// đồng thời cho phép click xuyên lên ghế mục tiêu mà không bị nuốt sự kiện chuột.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EquipmentSlotGrid : MonoBehaviour
    {
        public enum SlotKind
        {
            Weapon = 0,
            Armor = 1,
            PlusOneHorse = 2,
            MinusOneHorse = 3,
        }

        private sealed class SlotHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public Action OnEntered;
            public Action OnExited;

            public void OnPointerEnter(PointerEventData eventData) => OnEntered?.Invoke();
            public void OnPointerExit(PointerEventData eventData) => OnExited?.Invoke();
        }

        private sealed class SlotView
        {
            public SlotKind Kind;
            public RectTransform Root;
            public Image Background;
            public Image InnerFill;
            public Image Border;
            public Image SuitIcon;
            public TextMeshProUGUI Label;
            public CardInstanceDto BoundCard;
            public string TooltipSummary;
        }

        private readonly SlotView[] _slots = new SlotView[4];
        private GridLayoutGroup _grid;
        private VisualCatalogSO _catalog;
        private TMP_FontAsset _sansFont;
        private TMP_FontAsset _monoFont;
        private bool _isViewerSeat;
        private bool _built;

        public Func<string, string> TooltipFormatter { get; set; }

        public event Action<CardInstanceDto, string, RectTransform> OnSlotHovered;
        public event Action OnSlotHoverExited;

        public void BuildHierarchyIfNeeded(VisualCatalogSO catalog, TMP_FontAsset sansFont, TMP_FontAsset monoFont)
        {
            _catalog = catalog;
            _sansFont = sansFont;
            _monoFont = monoFont;
            if (_built) return;

            var rect = transform as RectTransform;
            if (rect == null) rect = gameObject.AddComponent<RectTransform>();

            _grid = GetComponent<GridLayoutGroup>();
            if (_grid == null) _grid = gameObject.AddComponent<GridLayoutGroup>();
            _grid.startCorner = GridLayoutGroup.Corner.LowerLeft;
            _grid.startAxis = GridLayoutGroup.Axis.Vertical;
            _grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            _grid.constraintCount = 2;
            _grid.spacing = new Vector2(5f, 4f);
            _grid.childAlignment = TextAnchor.LowerLeft;
            _grid.cellSize = new Vector2(168f, 22f);

            for (int i = 0; i < 4; i++)
            {
                SlotKind kind = (SlotKind)i;
                _slots[i] = CreateSlotCell(kind);
            }

            _built = true;
            BindEquipments(null, _catalog);
        }

        public void SetIsViewerSeat(bool isViewer)
        {
            _isViewerSeat = isViewer;
            if (!_built) return;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null)
                {
                    BindSingleSlot(_slots[i], _slots[i].BoundCard);
                }
            }
        }

        public void SetCellSize(Vector2 cellSize)
        {
            if (_grid != null)
            {
                _grid.cellSize = cellSize;
            }
        }

        public void BindEquipments(PlayerEquipmentsDto equipments, VisualCatalogSO catalog)
        {
            if (catalog != null) _catalog = catalog;
            if (!_built) BuildHierarchyIfNeeded(_catalog, _sansFont, _monoFont);

            BindSingleSlot(_slots[0], equipments != null ? equipments.Weapon : null);
            BindSingleSlot(_slots[1], equipments != null ? equipments.Armor : null);
            BindSingleSlot(_slots[2], equipments != null ? equipments.PlusOneHorse : null);
            BindSingleSlot(_slots[3], equipments != null ? equipments.MinusOneHorse : null);
        }

        private void BindSingleSlot(SlotView slot, CardInstanceDto card)
        {
            if (slot == null || slot.Root == null) return;
            slot.BoundCard = card;

            bool hasCard = card != null && !string.IsNullOrEmpty(card.CardKey);
            if (!hasCard)
            {
                slot.TooltipSummary = string.Empty;
                slot.Root.gameObject.SetActive(false);
                return;
            }

            slot.Root.gameObject.SetActive(true);

            string fullDisplayName = ResolveDisplayName(card.CardKey, card.NameVi);
            string compactName = ResolveCompactName(card.CardKey, card.NameVi);
            string formattedRank = FormatCardRank(card.Rank);
            string rankPrefix = string.IsNullOrEmpty(formattedRank) ? string.Empty : $"{formattedRank} ";

            Sprite chipSprite = _catalog != null ? _catalog.chipPlaque9Slice : null;
            if (chipSprite != null)
            {
                slot.Background.sprite = chipSprite;
                slot.Background.type = Image.Type.Sliced;
                slot.Background.pixelsPerUnitMultiplier = 2.0f;
                slot.Background.color = Color.white;
                if (slot.Border != null) slot.Border.enabled = false;
                if (slot.InnerFill != null) slot.InnerFill.enabled = false;
            }
            else
            {
                slot.Background.sprite = null;
                slot.Background.type = Image.Type.Simple;
                slot.Background.color = CuuChauPalette.AntiqueBronzeMuted;
                if (slot.Border != null) slot.Border.enabled = false;
                if (slot.InnerFill != null)
                {
                    slot.InnerFill.enabled = true;
                    slot.InnerFill.color = CuuChauPalette.ObsidianPlate;
                }
            }

            slot.Label.color = CuuChauPalette.BronzeGoldText;

            Sprite suitSprite = _catalog != null ? _catalog.GetSuitSprite(card.Suit) : null;
            if (suitSprite != null)
            {
                slot.SuitIcon.sprite = suitSprite;
                slot.SuitIcon.color = CuuChauPalette.GetSuitOnDarkColor(card.Suit);
                slot.SuitIcon.enabled = true;
                slot.Label.rectTransform.offsetMin = new Vector2(20f, 0f);
            }
            else
            {
                slot.SuitIcon.enabled = false;
                slot.Label.rectTransform.offsetMin = new Vector2(8f, 0f);
            }

            if (slot.Kind == SlotKind.Weapon)
            {
                int range = GetWeaponRange(card.CardKey);
                slot.Label.text = $"{rankPrefix}T{range} · {compactName}";
                slot.TooltipSummary = BuildTooltipText(card, $"Vũ khí · Tầm đánh {range} · {rankPrefix}{fullDisplayName}");
            }
            else if (slot.Kind == SlotKind.Armor)
            {
                slot.Label.text = $"{rankPrefix}Giáp · {compactName}";
                slot.TooltipSummary = BuildTooltipText(card, $"Phòng cụ · {rankPrefix}{fullDisplayName}");
            }
            else if (slot.Kind == SlotKind.PlusOneHorse)
            {
                slot.Label.text = $"{rankPrefix}+1 · {compactName}";
                slot.TooltipSummary = BuildTooltipText(card, $"Ngựa Thủ +1 · {rankPrefix}{fullDisplayName}");
            }
            else
            {
                slot.Label.text = $"{rankPrefix}-1 · {compactName}";
                slot.TooltipSummary = BuildTooltipText(card, $"Ngựa Công -1 · {rankPrefix}{fullDisplayName}");
            }
        }

        private string BuildTooltipText(CardInstanceDto card, string defaultSummary)
        {
            if (TooltipFormatter != null && card != null)
            {
                string custom = TooltipFormatter(card.CardKey);
                if (!string.IsNullOrEmpty(custom)) return custom;
            }
            return defaultSummary;
        }

        private SlotView CreateSlotCell(SlotKind kind)
        {
            var cellGo = new GameObject($"EquipSlot_{kind}", typeof(RectTransform), typeof(Image));
            cellGo.transform.SetParent(transform, false);
            var cellRt = cellGo.GetComponent<RectTransform>();
            var bg = cellGo.GetComponent<Image>();
            bg.color = CuuChauPalette.AntiqueBronzeMuted;
            bg.raycastTarget = true;

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(cellRt, false);
            var borderRt = borderGo.GetComponent<RectTransform>();
            StretchFull(borderRt, 0f);
            var borderImg = borderGo.GetComponent<Image>();
            borderImg.color = CuuChauPalette.AntiqueBronzeMuted;
            borderImg.raycastTarget = false;
            borderImg.enabled = false;

            var innerGo = new GameObject("InnerFill", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(cellRt, false);
            var innerRt = innerGo.GetComponent<RectTransform>();
            StretchFull(innerRt, 1f);
            var innerImg = innerGo.GetComponent<Image>();
            innerImg.color = CuuChauPalette.ObsidianPlate;
            innerImg.raycastTarget = false;

            var suitGo = new GameObject("SuitIcon", typeof(RectTransform), typeof(Image));
            suitGo.transform.SetParent(cellRt, false);
            var suitRt = suitGo.GetComponent<RectTransform>();
            suitRt.anchorMin = new Vector2(0f, 0.5f);
            suitRt.anchorMax = new Vector2(0f, 0.5f);
            suitRt.pivot = new Vector2(0f, 0.5f);
            suitRt.anchoredPosition = new Vector2(5f, 0f);
            suitRt.sizeDelta = new Vector2(14f, 14f);
            var suitImg = suitGo.GetComponent<Image>();
            suitImg.preserveAspect = true;
            suitImg.raycastTarget = false;
            suitImg.enabled = false;

            var labelGo = new GameObject("SlotLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(cellRt, false);
            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(20f, 0f);
            labelRt.offsetMax = new Vector2(-4f, 0f);

            var labelTmp = labelGo.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = _sansFont != null ? _sansFont : _monoFont;
            if (font != null) labelTmp.font = font;
            labelTmp.fontSize = 14f;
            labelTmp.enableAutoSizing = true;
            labelTmp.fontSizeMin = 11.5f;
            labelTmp.fontSizeMax = 14.2f;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.color = CuuChauPalette.BronzeGoldText;
            labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
            labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
            labelTmp.overflowMode = TextOverflowModes.Truncate;
            labelTmp.raycastTarget = false;

            var slotView = new SlotView
            {
                Kind = kind,
                Root = cellRt,
                Background = bg,
                InnerFill = innerImg,
                Border = borderImg,
                SuitIcon = suitImg,
                Label = labelTmp,
            };

            var relay = cellGo.AddComponent<SlotHoverRelay>();
            relay.OnEntered = () =>
            {
                if (slotView.BoundCard == null || string.IsNullOrEmpty(slotView.BoundCard.CardKey)) return;
                OnSlotHovered?.Invoke(slotView.BoundCard, slotView.TooltipSummary, slotView.Root);
            };
            relay.OnExited = () => OnSlotHoverExited?.Invoke();

            cellGo.SetActive(false);
            return slotView;
        }

        public static string FormatCardRank(string rank)
        {
            if (string.IsNullOrWhiteSpace(rank)) return string.Empty;
            return rank.Trim().ToUpperInvariant() switch
            {
                "1" => "A",
                "11" => "J",
                "12" => "Q",
                "13" => "K",
                var r => r,
            };
        }

        public static string ResolveCompactName(string cardKey, string fallbackNameVi)
        {
            return cardKey switch
            {
                "gia_cat_lien_no" => "Liên Nỏ",
                "tu_hung_song_co_kiem" => "Song Kiếm",
                "thanh_cong_kiem" => "Xuyên Giáp",
                "han_bang_kiem" => "Hủy Bài",
                "tu_khi_hoan" => "Rút Bù",
                "thanh_long_yen_nguyet_dao" => "Đánh Tiếp",
                "truong_bat_xa_mau" => "Gộp Bài",
                "quan_thach_phu" => "Ép Trúng",
                "phuong_thien_hoa_kich" => "Họa Kích",
                "ky_lan_cung" => "Bắn Ngựa",
                "bat_quai_tran" => "Áo Né",
                "nhan_vuong_thuan" => "Khiên Đen",
                "hoan_anh_giap" => "Giáp Giảm",
                "tuyet_anh" => "Tuyết Trắng",
                "dich_lo" => "Lướt Nước",
                "trao_hoang_phi_dien" => "Cưỡi Gió",
                "xich_tho" => "Đuổi Bóng",
                "dai_uyen" => "Lửa Đỏ",
                "tu_tinh" => "Sấm Đen",
                _ => !string.IsNullOrWhiteSpace(fallbackNameVi) ? fallbackNameVi : (cardKey ?? "Trang bị"),
            };
        }

        public static int GetWeaponRange(string cardKey)
        {
            return cardKey switch
            {
                "gia_cat_lien_no" => 1,
                "tu_hung_song_co_kiem" => 2,
                "thanh_cong_kiem" => 2,
                "han_bang_kiem" => 2,
                "tu_khi_hoan" => 2,
                "thanh_long_yen_nguyet_dao" => 3,
                "truong_bat_xa_mau" => 3,
                "quan_thach_phu" => 3,
                "phuong_thien_hoa_kich" => 4,
                "ky_lan_cung" => 5,
                _ => 1,
            };
        }

        public static string ResolveDisplayName(string cardKey, string fallbackNameVi)
        {
            if (!string.IsNullOrWhiteSpace(fallbackNameVi)) return fallbackNameVi;
            return cardKey switch
            {
                "gia_cat_lien_no" => "Nỏ Liên Thanh",
                "tu_hung_song_co_kiem" => "Song Kiếm Băng",
                "thanh_cong_kiem" => "Kiếm Xuyên Giáp",
                "han_bang_kiem" => "Kiếm Hủy Bài",
                "tu_khi_hoan" => "Vòng Rút Bù",
                "thanh_long_yen_nguyet_dao" => "Đao Đánh Tiếp",
                "truong_bat_xa_mau" => "Thương Gộp Bài",
                "quan_thach_phu" => "Rìu Ép Trúng",
                "phuong_thien_hoa_kich" => "Kích Đánh 3 Người",
                "ky_lan_cung" => "Cung Bắn Ngựa",
                "bat_quai_tran" => "Áo Né Tự Động",
                "nhan_vuong_thuan" => "Khiên Chắn Đen",
                "hoan_anh_giap" => "Giáp Giảm Sát Thương",
                "tuyet_anh" => "Ngựa Tuyết Trắng",
                "dich_lo" => "Ngựa Lướt Nước",
                "trao_hoang_phi_dien" => "Ngựa Cưỡi Gió",
                "xich_tho" => "Ngựa Đuổi Bóng",
                "dai_uyen" => "Ngựa Lửa Đỏ",
                "tu_tinh" => "Ngựa Sấm Đen",
                _ => cardKey ?? "Trang bị",
            };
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
