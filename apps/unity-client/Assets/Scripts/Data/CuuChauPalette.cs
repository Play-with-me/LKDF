using System;
using UnityEngine;

namespace CuuChau.Data
{
    public enum CardCategoryTone
    {
        Basic = 0,
        Scroll = 1,
        Delayed = 2,
        Equip = 3,
    }

    public readonly struct FactionVisualTheme
    {
        public readonly string Code;
        public readonly string NameVi;
        public readonly Color EmblemColor;
        public readonly Color BrightTextOnDark;
        public readonly Color SecondaryTextOnDark;
        public readonly Color BadgeBgColor;
        public readonly Color PortraitBackdropColor;

        public FactionVisualTheme(
            string code,
            string nameVi,
            Color emblemColor,
            Color brightTextOnDark,
            Color secondaryTextOnDark,
            Color badgeBgColor,
            Color portraitBackdropColor)
        {
            Code = code;
            NameVi = nameVi;
            EmblemColor = emblemColor;
            BrightTextOnDark = brightTextOnDark;
            SecondaryTextOnDark = secondaryTextOnDark;
            BadgeBgColor = badgeBgColor;
            PortraitBackdropColor = portraitBackdropColor;
        }
    }

    public readonly struct CardCategoryVisualTheme
    {
        public readonly CardCategoryTone Tone;
        public readonly Color PillBgColor;
        public readonly Color PillBorderColor;
        public readonly Color PillTextColor;

        public CardCategoryVisualTheme(
            CardCategoryTone tone,
            Color pillBgColor,
            Color pillBorderColor,
            Color pillTextColor)
        {
            Tone = tone;
            PillBgColor = pillBgColor;
            PillBorderColor = pillBorderColor;
            PillTextColor = pillTextColor;
        }
    }

    /// <summary>
    /// Nguồn chân lý duy nhất (SSOT) cho bảng màu Cửu Châu Ẩn Kiếm (Choice A Faction Palette + 60-30-10 Gỗ Mun / Đồng Cổ / Chu Sa).
    /// Mọi cặp chữ/nền đều đạt tương phản WCAG AA/AAA (&gt;= 4.5:1 tới &gt; 10:1), tuyệt đối không dùng màu neon.
    /// </summary>
    public static class CuuChauPalette
    {
        // --- 60-30-10 Restrained Wuxia Surfaces & Typography ---
        public static readonly Color EbonySurface = Hex(0x0E, 0x0B, 0x09, 0xF5);         // #0E0B09 (60% Base)
        public static readonly Color ObsidianPlate = Hex(0x16, 0x11, 0x0E, 0xF0);        // #16110E (30% Plaque / Chip)
        public static readonly Color ObsidianHeaderBg = Hex(0x12, 0x0E, 0x0C, 0xDF);     // #120E0C (HUD Top Header)
        public static readonly Color ObsidianRankPill = Hex(0x14, 0x10, 0x0D, 0xEA);     // #14100DEA (Card Rank+Suit Pill)
        public static readonly Color AntiqueBronze = Hex(0xB8, 0x92, 0x4A, 0xE6);        // #B8924A (Cast Bronze Trim)
        public static readonly Color AntiqueBronzeMuted = Hex(0x7C, 0x5E, 0x30, 0xD8);   // #7C5E30 (Subtle 1px Inner Frame)
        public static readonly Color XuanParchment = Hex(0xE6, 0xD5, 0xB8, 0xFF);        // #E6D5B8 (Warm Xuan Paper)
        public static readonly Color ObsidianInk = Hex(0x1A, 0x12, 0x0B, 0xFF);          // #1A120B (Dark Ink on Xuan, >11:1)
        public static readonly Color CinnabarPrimary = Hex(0xB8, 0x32, 0x28, 0xFA);      // #B83228 (10% Cinnabar CTA)
        public static readonly Color GoldIvoryText = Hex(0xF5, 0xEB, 0xD6, 0xFF);        // #F5EBD6 (Primary Light Text, >12:1)
        public static readonly Color BronzeGoldText = Hex(0xDF, 0xB6, 0x64, 0xFF);       // #DFB664 (Equipped Chip Gold Text, >8:1)
        public static readonly Color MutedIvoryText = Hex(0xC8, 0xBC, 0xA6, 0xFF);       // #C8BCA6 (Secondary Text on Dark, >7.5:1)

        // --- Crisp Suit & Rank Tints on Dark Pills ---
        public static readonly Color SuitBlackOnDark = Hex(0xF5, 0xEB, 0xD6, 0xFF);      // #F5EBD6 (>12:1 on #14100D)
        public static readonly Color SuitRedBright = Hex(0xFF, 0x6B, 0x61, 0xFF);        // #FF6B61 (>6.2:1 on #14100D)

        // --- Choice A Faction Palette (Locked SSOT) ---
        public static readonly FactionVisualTheme FactionThanhVan = new(
            "THANH_VAN",
            "Thanh Vân",
            Hex(0x2F, 0xA3, 0x7C, 0xFF), // Emblem #2FA37C
            Hex(0x5E, 0xEA, 0xD4, 0xFF), // Bright Text #5EEAD4 (WCAG >= 7:1)
            Hex(0x5C, 0xE0, 0xB5, 0xFF), // Alt Bright #5CE0B5
            Hex(0x0E, 0x29, 0x22, 0xF2), // Badge Bg #0E2922
            Hex(0x0C, 0x21, 0x1B, 0xF5));

        public static readonly FactionVisualTheme FactionHuyenThiet = new(
            "HUYEN_THIET",
            "Huyền Thiết",
            Hex(0x3E, 0x7A, 0xC4, 0xFF), // Emblem #3E7AC4
            Hex(0x7D, 0xD3, 0xFC, 0xFF), // Bright Text #7DD3FC (WCAG >= 7:1)
            Hex(0x7A, 0xB4, 0xF5, 0xFF), // Alt Bright #7AB4F5
            Hex(0x10, 0x22, 0x38, 0xF2), // Badge Bg #102238
            Hex(0x0D, 0x1B, 0x2D, 0xF5));

        public static readonly FactionVisualTheme FactionXichDiem = new(
            "XICH_DIEM",
            "Xích Diễm",
            Hex(0xC8, 0x3E, 0x37, 0xFF), // Emblem #C83E37
            Hex(0xFC, 0xA5, 0xA5, 0xFF), // Bright Text #FCA5A5 (WCAG >= 7:1)
            Hex(0xF8, 0x7C, 0x74, 0xFF), // Alt Bright #F87C74
            Hex(0x36, 0x13, 0x12, 0xF2), // Badge Bg #361312
            Hex(0x2A, 0x0F, 0x0E, 0xF5));

        public static readonly FactionVisualTheme FactionUMinh = new(
            "U_MINH",
            "U Minh",
            Hex(0x94, 0xA3, 0xB8, 0xFF), // Emblem #94A3B8
            Hex(0xE2, 0xE8, 0xF0, 0xFF), // Bright Text #E2E8F0 (WCAG >= 7:1)
            Hex(0xCB, 0xD5, 0xE1, 0xFF), // Alt Bright #CBD5E1
            Hex(0x1E, 0x24, 0x2E, 0xF2), // Badge Bg #1E242E
            Hex(0x17, 0x1B, 0x23, 0xF5));

        // --- 4 Restrained Card Category Pill Themes (Zero Neon!) ---
        public static readonly CardCategoryVisualTheme CategoryBasic = new(
            CardCategoryTone.Basic,
            Hex(0x3A, 0x27, 0x18, 0xEB), // Warm Bronze lacquer
            Hex(0x8C, 0x64, 0x38, 0xD8),
            Hex(0xF7, 0xEA, 0xD2, 0xFF));

        public static readonly CardCategoryVisualTheme CategoryScroll = new(
            CardCategoryTone.Scroll,
            Hex(0x46, 0x2B, 0x11, 0xEB), // Amber-Ochre lacquer
            Hex(0xAE, 0x78, 0x32, 0xD8),
            Hex(0xFD, 0xEA, 0xBE, 0xFF));

        public static readonly CardCategoryVisualTheme CategoryDelayed = new(
            CardCategoryTone.Delayed,
            Hex(0x19, 0x31, 0x30, 0xEB), // Jade-Slate lacquer
            Hex(0x4A, 0x7C, 0x76, 0xD8),
            Hex(0xD8, 0xF1, 0xEC, 0xFF));

        public static readonly CardCategoryVisualTheme CategoryEquip = new(
            CardCategoryTone.Equip,
            Hex(0x24, 0x28, 0x2D, 0xEB), // Silver-Bronze lacquer
            Hex(0x88, 0x8E, 0x94, 0xD8),
            Hex(0xEC, 0xEF, 0xF4, 0xFF));

        // --- Restrained Delayed Tray Pills (Cinnabar / Amber-Bronze — Zero Neon Purple) ---
        public static readonly Color DelayedSealBg = Hex(0x2E, 0x14, 0x12, 0xF2);
        public static readonly Color DelayedThunderBg = Hex(0x2B, 0x1E, 0x12, 0xF2);
        public static readonly Color DelayedStarveBg = Hex(0x29, 0x1A, 0x0F, 0xF2);
        public static readonly Color DelayedPillBorder = Hex(0xB8, 0x82, 0x44, 0xCC);

        public static FactionVisualTheme GetFactionTheme(string faction)
        {
            if (string.IsNullOrWhiteSpace(faction)) return FactionUMinh;

            return faction.Trim().ToUpperInvariant() switch
            {
                "SHU" or "THANH_VAN" or "THIEN_KIEM" => FactionThanhVan,
                "WEI" or "HUYEN_THIET" => FactionHuyenThiet,
                "WU" or "XICH_DIEM" or "GIANG_NAM" => FactionXichDiem,
                "QUN" or "U_MINH" or "AN_SAT" => FactionUMinh,
                _ => FactionUMinh,
            };
        }

        public static string GetFactionNameVi(string faction) => GetFactionTheme(faction).NameVi;

        public static bool IsRedSuit(string suit)
        {
            return string.Equals(suit, "HEART", StringComparison.OrdinalIgnoreCase)
                || string.Equals(suit, "DIAMOND", StringComparison.OrdinalIgnoreCase);
        }

        public static Color GetSuitOnDarkColor(string suit) =>
            IsRedSuit(suit) ? SuitRedBright : SuitBlackOnDark;

        public static CardCategoryVisualTheme GetCardCategoryTheme(CardCategoryTone tone)
        {
            return tone switch
            {
                CardCategoryTone.Basic => CategoryBasic,
                CardCategoryTone.Scroll => CategoryScroll,
                CardCategoryTone.Delayed => CategoryDelayed,
                CardCategoryTone.Equip => CategoryEquip,
                _ => CategoryBasic,
            };
        }

        public static (CardCategoryTone Tone, string PillLabelVi) ResolveCardHeaderTag(string cardKey)
        {
            if (string.IsNullOrWhiteSpace(cardKey))
            {
                return (CardCategoryTone.Basic, "Cơ Bản · Xuất chiêu");
            }

            return cardKey.Trim().ToLowerInvariant() switch
            {
                // Cơ Bản
                "sat" => (CardCategoryTone.Basic, "Cơ Bản · Công kích"),
                "pha_giap_tram" => (CardCategoryTone.Basic, "Cơ Bản · Xuyên giáp"),
                "thiem" => (CardCategoryTone.Basic, "Cơ Bản · Né đòn"),
                "dao" => (CardCategoryTone.Basic, "Cơ Bản · Hồi máu"),

                // Cẩm Nang (Cẩm Nang Thường)
                "vo_trung_sinh_huu" => (CardCategoryTone.Scroll, "Cẩm Nang · Rút 2 lá"),
                "thuan_thu_khien_duong" => (CardCategoryTone.Scroll, "Cẩm Nang · Đoạt bài"),
                "qua_ha_sai_cau" => (CardCategoryTone.Scroll, "Cẩm Nang · Phá bài"),
                "kinh_loi_chan" => (CardCategoryTone.Scroll, "Cẩm Nang · Chấn thương"),
                "quyet_dau" => (CardCategoryTone.Scroll, "Cẩm Nang · Đấu tay đôi"),
                "ta_dao_sat_nhan" => (CardCategoryTone.Scroll, "Cẩm Nang · Mượn kiếm"),
                "nam_man_nhap_xam" => (CardCategoryTone.Scroll, "Cẩm Nang · Toàn bàn"),
                "van_tien_te_phat" => (CardCategoryTone.Scroll, "Cẩm Nang · Mưa tên"),
                "dao_vien_ket_nghia" => (CardCategoryTone.Scroll, "Cẩm Nang · Hồi chung"),
                "ngu_coc_phong_dang" => (CardCategoryTone.Scroll, "Cẩm Nang · Chia bài"),
                "vo_giai_kha_kich" or "vo_ta" => (CardCategoryTone.Scroll, "Cẩm Nang · Hóa giải"),
                "chan_khi_ho_the" => (CardCategoryTone.Scroll, "Cẩm Nang · Hồi sức"),

                // Cẩm Nang Chờ (Chờ đầu lượt)
                "lac_bat_tu_thuc" => (CardCategoryTone.Delayed, "Cẩm Nang Chờ · Khóa lượt"),
                "thiem_dien" => (CardCategoryTone.Delayed, "Cẩm Nang Chờ · Sấm sét"),
                "binh_luong_thon_doan" => (CardCategoryTone.Delayed, "Cẩm Nang Chờ · Cắt bài"),

                // Trang Bị (Vũ Khí / Giáp / Ngựa)
                "gia_cat_lien_no" => (CardCategoryTone.Equip, "Vũ Khí · Tầm 1"),
                "tu_hung_song_co_kiem" or "thanh_cong_kiem" or "han_bang_kiem" or "tu_khi_hoan" =>
                    (CardCategoryTone.Equip, "Vũ Khí · Tầm 2"),
                "thanh_long_yen_nguyet_dao" or "truong_bat_xa_mau" or "quan_thach_phu" =>
                    (CardCategoryTone.Equip, "Vũ Khí · Tầm 3"),
                "phuong_thien_hoa_kich" => (CardCategoryTone.Equip, "Vũ Khí · Tầm 4"),
                "ky_lan_cung" => (CardCategoryTone.Equip, "Vũ Khí · Tầm 5"),
                "bat_quai_tran" or "hoan_anh_giap" or "nhan_vuong_thuan" =>
                    (CardCategoryTone.Equip, "Giáp · Phòng thủ"),
                "tuyet_anh" or "dich_lo" or "trao_hoang_phi_dien" =>
                    (CardCategoryTone.Equip, "Ngựa Thủ · +1"),
                "xich_tho" or "dai_uyen" or "tu_tinh" =>
                    (CardCategoryTone.Equip, "Ngựa Công · -1"),

                _ => (CardCategoryTone.Basic, "Chiêu Thức · Cửu Châu"),
            };
        }

        private static Color Hex(byte r, byte g, byte b, byte a = 0xFF) =>
            new Color32(r, g, b, a);
    }
}
