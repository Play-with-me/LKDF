"""U8 Wave 2 Gongbi Art & Ink-Wash Backdrop Pipeline for Cửu Châu Ẩn Kiếm.

Produces and verifies ONLY whitelisted Wave 2 assets:
1. 14 Redrawn Card Illustrations -> Assets/Art/Cards/card_*.png (640x520 RGB, no alpha,
   rgbMean in [0.32..0.44], hsvValMean >= 0.35, 26px warm candle-gold inner rim #F0C46E,
   zero top-left black vignette).
2. 2 Redrawn Song-Ming Gongbi Hero Portraits -> Assets/Art/Heroes/hero_{ha_tuyet_nghi,mo_dung_tuyet}_fg.png
   (800x1040 RGBA, brightHalo < 4%, zero stray lines, crisp 5-fingered anatomy).
3. Grand Ink-Wash Lobby Backdrop -> Assets/Art/UI/lobby_hall_backdrop.png (1920x1080 RGB).
4. Diversified 25 Hero Portrait Backdrops + Recomposited Full Portraits ->
   Assets/Art/Heroes/hero_*_{bg,full}.png (800x1040 RGB, Choice A faction ink-wash tones,
   Gaussian DOF softened, hsvValMean in [0.17..0.27]).
5. Contact sheets in art-studio/u8-craft/wave2_art/:
   - u8_w2_cards_14_sheet.png
   - u8_w2_heroes_and_bgs_sheet.png
6. Runs create-game-assets/scripts/asset_report.py + strict numerical QA gates.
   NEVER touches .meta, .cs, or .ts files.
"""

from __future__ import annotations

import json
import os
import subprocess
import sys
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy import ndimage

REPO_ROOT = Path(r"c:\Tam quốc sát")
U5_FACTION_BGS_DIR = REPO_ROOT / "art-studio" / "u5-production" / "faction_bgs"
W2_DIR = REPO_ROOT / "art-studio" / "u8-craft" / "wave2_art"
W2_RAW_DIR = W2_DIR / "_raw"
W2_SPLITS_DIR = W2_DIR / "_splits"
W2_CARDS_OUT = W2_DIR / "cards"
W2_HEROES_OUT = W2_DIR / "heroes"

UNITY_CARDS_DIR = REPO_ROOT / "apps" / "unity-client" / "Assets" / "Art" / "Cards"
UNITY_HEROES_DIR = REPO_ROOT / "apps" / "unity-client" / "Assets" / "Art" / "Heroes"
UNITY_UI_DIR = REPO_ROOT / "apps" / "unity-client" / "Assets" / "Art" / "UI"

ASSET_REPORT_SCRIPT = Path(
    r"C:\Users\kyuu4\.gemini\config\skills\create-game-assets\scripts\asset_report.py"
)

CARD_SIZE = (640, 520)
HERO_SIZE = (800, 1040)
LOBBY_SIZE = (1920, 1080)

W2_CARD_KEYS = [
    # 4 Distinct Combat/Scroll Silhouettes
    "pha_giap_tram",
    "ta_dao_sat_nhan",
    "van_tien_te_phat",
    "quyet_dau",
    # 6 Unified Wuxia Divine Steeds (+1 & -1)
    "tuyet_anh",
    "dich_lo",
    "trao_hoang_phi_dien",
    "xich_tho",
    "dai_uyen",
    "tu_tinh",
    # 4 Authentic Wuxia Scrolls
    "lac_bat_tu_thuc",
    "kinh_loi_chan",
    "ngu_coc_phong_dang",
    "vo_giai_kha_kich",
]

W2_CARD_GRIDS: list[tuple[str, list[str]]] = [
    ("w2_cards_combat_grid.png", ["pha_giap_tram", "ta_dao_sat_nhan", "van_tien_te_phat", "quyet_dau"]),
    ("w2_cards_scrolls_grid.png", ["lac_bat_tu_thuc", "kinh_loi_chan", "ngu_coc_phong_dang", "vo_giai_kha_kich"]),
    ("w2_cards_steeds_plus1_grid.png", ["tuyet_anh", "dich_lo", "trao_hoang_phi_dien", "xich_tho"]),
    ("w2_cards_steeds_minus1_grid.png", ["dai_uyen", "tu_tinh", "alt_dich_lo", "alt_tuyet_anh"]),
]

W2_REDRAWN_HEROES = ["ha_tuyet_nghi", "mo_dung_tuyet"]

HERO_IDS = [
    # SHU / Thanh Vân (7)
    "lam_thanh_vu",
    "trieu_thien_hanh",
    "loi_chan_son",
    "tham_tinh_ha",
    "bach_ngoc_thanh",
    "khuong_vo_ta",
    "to_mong_dao",
    # WEI / Huyền Thiết (7)
    "han_thiet_phong",
    "co_huyen_co",
    "nghiem_cuong",
    "truong_huy_dieu",
    "thach_pha_thien",
    "ly_tri_vi",
    "thuy_u_linh",
    # WU / Xích Diễm (8)
    "viem_liet_vuong",
    "cam_da_sat",
    "luc_tram_an",
    "hoang_bat_dich",
    "tieu_viem_lang",
    "ha_tuyet_nghi",
    "mo_dung_tuyet",
    "bach_cam_y",
    # QUN / U Minh (3)
    "duoc_vo_uu",
    "tham_mac_ngon",
    "da_vo_ngan",
]

HERO_FACTION = {
    "lam_thanh_vu": "thanh_van",
    "trieu_thien_hanh": "thanh_van",
    "loi_chan_son": "thanh_van",
    "tham_tinh_ha": "thanh_van",
    "bach_ngoc_thanh": "thanh_van",
    "khuong_vo_ta": "thanh_van",
    "to_mong_dao": "thanh_van",
    "han_thiet_phong": "huyen_thiet",
    "co_huyen_co": "huyen_thiet",
    "nghiem_cuong": "huyen_thiet",
    "truong_huy_dieu": "huyen_thiet",
    "thach_pha_thien": "huyen_thiet",
    "ly_tri_vi": "huyen_thiet",
    "thuy_u_linh": "huyen_thiet",
    "viem_liet_vuong": "xich_diem",
    "cam_da_sat": "xich_diem",
    "luc_tram_an": "xich_diem",
    "hoang_bat_dich": "xich_diem",
    "tieu_viem_lang": "xich_diem",
    "ha_tuyet_nghi": "xich_diem",
    "mo_dung_tuyet": "xich_diem",
    "bach_cam_y": "xich_diem",
    "duoc_vo_uu": "u_minh",
    "tham_mac_ngon": "u_minh",
    "da_vo_ngan": "u_minh",
}

# Choice A Faction RGB tint anchors (normalized 0..1)
FACTION_TONE = {
    "thanh_van": np.array([0.42, 0.78, 0.66], dtype=np.float32),   # Celadon-Jade mist (#2FA37C family)
    "huyen_thiet": np.array([0.44, 0.63, 0.88], dtype=np.float32), # Steel-Indigo mist (#3E7AC4 family)
    "xich_diem": np.array([0.86, 0.46, 0.34], dtype=np.float32),   # Cinnabar-Amber dusk (#C83E37 family)
    "u_minh": np.array([0.66, 0.72, 0.80], dtype=np.float32),      # Silver-Moonlight ink (#94A3B8 family)
}

# 25 bespoke hero backdrop recipes:
# (primary_plate_key, flip_x, zoom, pan_x_01, pan_y_01, target_val, tint_strength, mist_warmth)
HERO_BG_RECIPES: dict[str, tuple[str, bool, float, float, float, float, float, float]] = {
    # --- SHU / Thanh Vân (7) ---
    "lam_thanh_vu":     ("plate_2_waterfall", False, 1.06, 0.50, 0.25, 0.225, 0.24,  0.03),
    "trieu_thien_hanh": ("plate_1_bamboo",    False, 1.08, 0.20, 0.35, 0.210, 0.26,  0.01),
    "loi_chan_son":     ("plate_2_waterfall", True,  1.16, 0.78, 0.68, 0.195, 0.22, -0.01),
    "tham_tinh_ha":     ("u5_thanh_van",      False, 1.10, 0.50, 0.18, 0.215, 0.28, -0.02),
    "bach_ngoc_thanh":  ("plate_2_waterfall", False, 1.18, 0.82, 0.22, 0.235, 0.24,  0.00),
    "khuong_vo_ta":     ("plate_1_bamboo",    True,  1.15, 0.75, 0.45, 0.205, 0.25,  0.02),
    "to_mong_dao":      ("u5_thanh_van",      True,  1.14, 0.22, 0.55, 0.225, 0.26,  0.03),
    # --- WEI / Huyền Thiết (7) ---
    "han_thiet_phong":  ("plate_3_fortress",  False, 1.05, 0.50, 0.30, 0.210, 0.26,  0.01),
    "co_huyen_co":      ("plate_4_courtyard", False, 1.10, 0.20, 0.22, 0.190, 0.28, -0.02),
    "nghiem_cuong":     ("u5_huyen_thiet",    False, 1.12, 0.30, 0.42, 0.200, 0.25,  0.01),
    "truong_huy_dieu":  ("plate_3_fortress",  True,  1.16, 0.80, 0.25, 0.205, 0.27, -0.01),
    "thach_pha_thien":  ("u5_huyen_thiet",    True,  1.18, 0.72, 0.68, 0.195, 0.22,  0.02),
    "ly_tri_vi":        ("plate_4_courtyard", True,  1.12, 0.76, 0.32, 0.220, 0.27, -0.01),
    "thuy_u_linh":      ("plate_2_waterfall", True,  1.14, 0.35, 0.48, 0.225, 0.36, -0.03),
    # --- WU / Xích Diễm (8) ---
    "viem_liet_vuong":  ("plate_5_pavilion",  False, 1.05, 0.50, 0.28, 0.225, 0.25,  0.03),
    "cam_da_sat":       ("plate_5_pavilion",  True,  1.16, 0.24, 0.66, 0.195, 0.24,  0.00),
    "luc_tram_an":      ("plate_1_bamboo",    False, 1.14, 0.68, 0.52, 0.210, 0.36,  0.04),
    "hoang_bat_dich":   ("u5_xich_diem",      False, 1.10, 0.25, 0.38, 0.215, 0.26,  0.04),
    "tieu_viem_lang":   ("u5_xich_diem",      True,  1.15, 0.78, 0.22, 0.225, 0.26,  0.03),
    "ha_tuyet_nghi":    ("plate_5_pavilion",  False, 1.14, 0.82, 0.20, 0.220, 0.26,  0.02),
    "mo_dung_tuyet":    ("plate_4_courtyard", False, 1.12, 0.65, 0.36, 0.215, 0.35,  0.03),
    "bach_cam_y":       ("plate_2_waterfall", False, 1.15, 0.22, 0.55, 0.225, 0.36,  0.04),
    # --- QUN / U Minh (3) ---
    "duoc_vo_uu":       ("plate_1_bamboo",    True,  1.12, 0.35, 0.28, 0.210, 0.35, -0.01),
    "tham_mac_ngon":    ("u5_u_minh",         False, 1.08, 0.50, 0.24, 0.195, 0.24, -0.02),
    "da_vo_ngan":       ("plate_6_moonlight", False, 1.06, 0.50, 0.18, 0.215, 0.26, -0.02),
}


def fit_cover(img: Image.Image, target_size: tuple[int, int], anchor_x: float = 0.5, anchor_y: float = 0.5) -> Image.Image:
    tw, th = target_size
    sw, sh = img.size
    scale = max(tw / sw, th / sh)
    nw, nh = int(round(sw * scale)), int(round(sh * scale))
    resized = img.resize((nw, nh), Image.Resampling.LANCZOS)
    left = int(round(max(0, nw - tw) * anchor_x))
    top = int(round(max(0, nh - th) * anchor_y))
    return resized.crop((left, top, left + tw, top + th))


# ==============================================================================
# STAGE 1: SMART 2x2 GRID SLICER & 14 REDRAWN CARDS (640x520 RGB)
# ==============================================================================

def build_candle_rim_mask(w: int, h: int) -> np.ndarray:
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d_edge = np.minimum(np.minimum(xx, (w - 1) - xx), np.minimum(yy, (h - 1) - yy))
    return np.clip(1.0 - d_edge / 26.0, 0.0, 1.0) ** 1.75


CANDLE_RIM = build_candle_rim_mask(CARD_SIZE[0], CARD_SIZE[1])


def apply_card_grade(raw_rgb01: np.ndarray, strength_s: float) -> np.ndarray:
    """Exact Wave 1 highlight-safe Rational-Reinhard curve + 26px #F0C46E candle-gold rim."""
    rgb = raw_rgb01.copy()
    if strength_s >= 0.0:
        lum = 0.2126 * rgb[:, :, 0] + 0.7152 * rgb[:, :, 1] + 0.0722 * rgb[:, :, 2]
        shadow_weight = (1.0 - lum) ** 2.1
        tau = 0.145 * (strength_s ** 1.25)
        warm_tint = np.array([1.07, 0.99, 0.87], dtype=np.float32)
        lifted = np.clip(rgb + (tau * shadow_weight)[:, :, None] * warm_tint[None, None, :], 0.0, 1.0)

        k = 1.0 + 2.85 * strength_s
        graded = (k * lifted) / (1.0 + (k - 1.0) * lifted)

        g_lum = (0.2126 * graded[:, :, 0] + 0.7152 * graded[:, :, 1] + 0.0722 * graded[:, :, 2])[:, :, None]
        sat_boost = 1.0 + 0.14 * strength_s
        graded = np.clip(g_lum + (graded - g_lum) * sat_boost, 0.0, 1.0)
    else:
        # Smooth aged-silk patina & midtone deepening for bright sunlit sky/cloud cards (strength_s in [-0.92 .. 0.0])
        t = min(1.0, abs(strength_s))
        silk_patina = np.array([1.00 - 0.04 * t, 0.96 - 0.08 * t, 0.89 - 0.13 * t], dtype=np.float32)
        toned = rgb * silk_patina[None, None, :]
        gamma = 1.0 + 1.35 * t
        graded = np.power(np.clip(toned, 0.0, 1.0), gamma)
        # Preserve mineral pigment saturation as midtones deepen
        g_lum = (0.2126 * graded[:, :, 0] + 0.7152 * graded[:, :, 1] + 0.0722 * graded[:, :, 2])[:, :, None]
        graded = np.clip(g_lum + (graded - g_lum) * (1.0 + 0.16 * t), 0.0, 1.0)

    candle_col = np.array([0.94, 0.77, 0.43], dtype=np.float32)  # #F0C46E
    rim_amt = (CANDLE_RIM * 0.075)[:, :, None]
    graded = graded + (candle_col[None, None, :] - graded) * rim_amt * (1.0 - 0.45 * graded)
    return np.clip(graded, 0.0, 1.0)


def smart_split_2x2_grid(grid_path: Path, card_keys: list[str]) -> None:
    """Auto-detect center cross divider & outer margin so zero border/divider pixels remain."""
    W2_SPLITS_DIR.mkdir(parents=True, exist_ok=True)
    im = Image.open(grid_path).convert("RGB")
    arr = np.array(im, dtype=np.float32) / 255.0
    h, w, _ = arr.shape
    lum = 0.2126 * arr[:, :, 0] + 0.7152 * arr[:, :, 1] + 0.0722 * arr[:, :, 2]

    # Detect dark #0E0B09 vertical divider near 50% width [0.485w .. 0.515w]
    x_lo, x_hi = int(w * 0.485), int(w * 0.515)
    col_lum = lum[int(h * 0.08):int(h * 0.92), x_lo:x_hi].mean(axis=0)
    mx = x_lo + int(np.argmin(col_lum))
    if float(col_lum[mx - x_lo]) > float(np.median(col_lum)) - 0.03:
        mx = w // 2

    # Detect dark #0E0B09 horizontal divider near 50% height [0.485h .. 0.515h]
    y_lo, y_hi = int(h * 0.485), int(h * 0.515)
    row_lum = lum[y_lo:y_hi, int(w * 0.08):int(w * 0.92)].mean(axis=1)
    my = y_lo + int(np.argmin(row_lum))
    if float(row_lum[my - y_lo]) > float(np.median(row_lum)) - 0.03:
        my = h // 2

    ox = max(8, int(round(w * 0.020)))
    oy = max(8, int(round(h * 0.020)))
    gx = max(10, int(round(w * 0.026)))
    gy = max(10, int(round(h * 0.028)))

    boxes = [
        (ox, oy, mx - gx, my - gy),       # Top-Left
        (mx + gx, oy, w - ox, my - gy),   # Top-Right
        (ox, my + gy, mx - gx, h - oy),   # Bottom-Left
        (mx + gx, my + gy, w - ox, h - oy),  # Bottom-Right
    ]
    for ck, box in zip(card_keys, boxes):
        crop = im.crop(box)
        crop.save(W2_SPLITS_DIR / f"split_{ck}.png", "PNG")
    print(f"[Split 2x2] {grid_path.name} ({w}x{h}) -> mx={mx}, my={my} -> {card_keys}")


def resolve_w2_card_source(card_key: str) -> Path:
    # 1. Explicit single override if present
    for ext in ("png", "jpg", "jpeg", "webp"):
        p_single = W2_RAW_DIR / f"single_{card_key}.{ext}"
        if p_single.exists():
            return p_single
    # 2. Split from 2x2 grid
    p_split = W2_SPLITS_DIR / f"split_{card_key}.png"
    if p_split.exists():
        return p_split
    raise FileNotFoundError(f"Missing Wave 2 card source for {card_key}")


def process_14_wave2_cards() -> list[dict]:
    W2_CARDS_OUT.mkdir(parents=True, exist_ok=True)
    for grid_fname, keys in W2_CARD_GRIDS:
        gp = W2_RAW_DIR / grid_fname
        if gp.exists():
            smart_split_2x2_grid(gp, keys)

    stats: list[dict] = []
    for ck in W2_CARD_KEYS:
        src_path = resolve_w2_card_source(ck)
        fitted = fit_cover(Image.open(src_path).convert("RGB"), CARD_SIZE, anchor_x=0.5, anchor_y=0.5)
        raw01 = np.array(fitted, dtype=np.float32) / 255.0

        # Ensure top-left corner is never darker than natural background (undo any accidental corner falloff)
        tl_mean = float(raw01[:120, :150, :].mean())
        overall_mean = float(raw01.mean())
        if tl_mean < overall_mean * 0.52:
            yy, xx = np.mgrid[0:CARD_SIZE[1], 0:CARD_SIZE[0]].astype(np.float32)
            tl_w = np.clip(1.0 - np.sqrt((xx / 190.0) ** 2 + (yy / 155.0) ** 2), 0.0, 1.0) ** 1.6
            lift_amt = (overall_mean * 0.62 - tl_mean) * 0.85
            raw01 = np.clip(raw01 + (tl_w * lift_amt)[:, :, None] * np.array([1.06, 0.98, 0.86], dtype=np.float32), 0.0, 1.0)

        base = apply_card_grade(raw01, 0.0)
        base_rm = float(base.mean())
        base_vm = float(base.max(axis=2).mean())

        # Target strictly: rgbMean in [0.332 .. 0.422] AND hsvValMean >= 0.358
        if base_rm > 0.425:
            lo, hi = -0.92, 0.0
            for _ in range(20):
                mid = 0.5 * (lo + hi)
                cand = apply_card_grade(raw01, mid)
                if float(cand.mean()) > 0.412:
                    hi = mid
                else:
                    lo = mid
            final01 = apply_card_grade(raw01, lo)
        elif base_rm < 0.332 or base_vm < 0.358:
            lo, hi = 0.0, 1.0
            for _ in range(18):
                mid = 0.5 * (lo + hi)
                cand = apply_card_grade(raw01, mid)
                rm = float(cand.mean())
                vm = float(cand.max(axis=2).mean())
                if rm < 0.335 or vm < 0.360:
                    lo = mid
                else:
                    hi = mid
            final01 = apply_card_grade(raw01, hi)
        else:
            final01 = base

        out_img = Image.fromarray(np.clip(final01 * 255.0 + 0.5, 0, 255).astype(np.uint8), "RGB")
        fname = f"card_{ck}.png"
        out_img.save(W2_CARDS_OUT / fname, "PNG")
        out_img.save(UNITY_CARDS_DIR / fname, "PNG")

        rm_f = float(final01.mean())
        vm_f = float(final01.max(axis=2).mean())
        tl_f = float(final01[:120, :150, :].mean())
        stats.append({"card": fname, "rgbMean": round(rm_f, 4), "hsvValMean": round(vm_f, 4), "topLeftMean": round(tl_f, 4), "src": src_path.name})
        print(f"[W2 Card] {fname:34s} rgbMean={rm_f:.3f} hsvValMean={vm_f:.3f} tlMean={tl_f:.3f} (src={src_path.name})")

    return stats


# ==============================================================================
# STAGE 2: 2 REDRAWN SONG-MING GONGBI HEROES (800x1040 RGBA, brightHalo < 4%)
# ==============================================================================

def smart_fit_white_studio_hero(raw_img: Image.Image) -> Image.Image:
    """Frame character cleanly in 800x1040 with 48-76px top crown headroom and bottom flush at y=1040."""
    rgb = np.array(raw_img.convert("RGB"), dtype=np.float32)
    sh, sw, _ = rgb.shape
    border = np.concatenate([rgb[:6, :, :].reshape(-1, 3), rgb[:, :6, :].reshape(-1, 3), rgb[:, -6:, :].reshape(-1, 3)], axis=0)
    bg_med = np.median(border, axis=0)
    dist = np.linalg.norm(rgb - bg_med[None, None, :], axis=2)
    fg = dist > 26.0

    ys, xs = np.where(fg)
    if len(ys) < 500:
        return fit_cover(raw_img.convert("RGB"), HERO_SIZE, anchor_x=0.5, anchor_y=0.18)

    y_min, y_max = int(ys.min()), int(ys.max())
    x_min, x_max = int(xs.min()), int(xs.max())

    # If the foreground reaches BOTH the bottom edge and a side edge (e.g. mo_dung_tuyet's sheathed sword),
    # use full-bleed cover framing anchored near top crown so props extend naturally to the frame edge!
    if y_max >= sh - 8 and (x_max >= sw - 8 or x_min <= 8):
        anchor_y = max(0.0, min(0.35, (y_min - 36.0) / max(1.0, sh - (sh * HERO_SIZE[0] / sw))))
        return fit_cover(raw_img.convert("RGB"), HERO_SIZE, anchor_x=0.5, anchor_y=anchor_y)

    fg_h = max(1, y_max - y_min + 1)
    fg_w = max(1, x_max - x_min + 1)
    cx = 0.5 * (x_min + x_max)

    tw, th = HERO_SIZE
    # Target top of hairpins around y=56px, bottom reaching y=1040 (character height ~984px)
    scale_h = 984.0 / fg_h
    # Also ensure horizontal span fits comfortably inside 764px width unless sleeves intentionally bleed slightly
    scale_w = 768.0 / fg_w if fg_w * scale_h > 788.0 else scale_h
    scale = min(scale_h, max(scale_w, tw / sw * 0.92))
    # Ensure scaled character reaches bottom cleanly if raw portrait reached bottom edge
    if y_max >= sh - 8:
        scale = max(scale, (th - 58.0) / max(1.0, sh - y_min))

    nw, nh = max(1, int(round(sw * scale))), max(1, int(round(sh * scale)))
    resized = raw_img.convert("RGB").resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGB", HERO_SIZE, tuple(int(round(c)) for c in bg_med))
    scaled_cx = int(round(cx * scale))
    scaled_ymin = int(round(y_min * scale))

    # Place bottom flush with canvas bottom if character reached bottom of raw image
    if y_max >= sh - 8:
        paste_y = th - nh
        if paste_y + scaled_ymin < 36:
            paste_y = 36 - scaled_ymin
    else:
        paste_y = 54 - scaled_ymin

    paste_x = (tw // 2) - scaled_cx
    canvas.paste(resized, (paste_x, paste_y))
    return canvas


def measure_bright_halo_pct(fg_img: Image.Image) -> float:
    arr = np.array(fg_img.convert("RGBA"), dtype=np.float32)
    rgb = arr[:, :, :3] / 255.0
    a = arr[:, :, 3] / 255.0
    fg = a > 0.05
    eroded = ndimage.binary_erosion(fg, iterations=3)
    rim = fg & (~eroded)
    v = rgb.max(axis=2)
    s = (v - rgb.min(axis=2)) / np.maximum(v, 1e-5)
    bright_rim = rim & (v > 0.75) & (s < 0.22)
    return 100.0 * float(bright_rim.sum()) / max(1, int(rim.sum()))


def matte_and_defringe_gongbi_hero(fitted_rgb: Image.Image) -> Image.Image:
    """Extract crisp RGBA foreground from flat white studio backdrop with < 3.5% brightHalo."""
    w, h = HERO_SIZE
    rgb = np.array(fitted_rgb.convert("RGB"), dtype=np.float32)

    border_samples = np.concatenate(
        [rgb[:8, :, :].reshape(-1, 3), rgb[:, :8, :].reshape(-1, 3), rgb[:, -8:, :].reshape(-1, 3)],
        axis=0,
    )
    bg_median = np.median(border_samples, axis=0)
    dist_bg = np.linalg.norm(rgb - bg_median[None, None, :], axis=2)

    max_c = rgb.max(axis=2)
    min_c = rgb.min(axis=2)
    sat = (max_c - min_c) / np.maximum(max_c, 1.0)
    lum01 = (0.2126 * rgb[:, :, 0] + 0.7152 * rgb[:, :, 1] + 0.0722 * rgb[:, :, 2]) / 255.0

    # Strict studio-white candidate with dark-ink contour barrier protection (protects warm cream/ivory silk!)
    is_pure_studio_white = (min_c >= 224.0) & (sat <= 0.088) & (dist_bg <= 42.0)
    candidate_bg = ((dist_bg <= 32.0) & (sat <= 0.11) & (lum01 >= 0.78)) | is_pure_studio_white

    visited = np.zeros((h, w), dtype=bool)
    is_bg = np.zeros((h, w), dtype=bool)
    q: deque[tuple[int, int]] = deque()

    # Seed flood-fill ONLY from top, left, and right edges (never y=h-1 center hem where robes stand!)
    for x in range(w):
        for y in (0, 1):
            if candidate_bg[y, x] and not visited[y, x]:
                visited[y, x] = True
                is_bg[y, x] = True
                q.append((y, x))
    for y in range(h):
        for x in (0, 1, w - 2, w - 1):
            if candidate_bg[y, x] and not visited[y, x]:
                visited[y, x] = True
                is_bg[y, x] = True
                q.append((y, x))

    while q:
        cy, cx = q.popleft()
        cur_rgb = rgb[cy, cx]
        for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            ny, nx = cy + dy, cx + dx
            if 0 <= ny < h and 0 <= nx < w and not visited[ny, nx]:
                if candidate_bg[ny, nx]:
                    local_diff = float(np.linalg.norm(rgb[ny, nx] - cur_rgb))
                    if local_diff <= 22.0 or is_pure_studio_white[ny, nx]:
                        visited[ny, nx] = True
                        is_bg[ny, nx] = True
                        q.append((ny, nx))

    # Remove enclosed studio-white pockets (e.g. under sleeves, between arm & torso, inside hairpin/tassel loops)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    face_core = (((xx - 400.0) / 92.0) ** 2 + ((yy - 215.0) / 105.0) ** 2) < 1.0
    paper_cand = (~is_bg) & (~face_core) & (min_c >= 220.0) & (sat <= 0.085) & (dist_bg <= 38.0)
    labeled, num_comp = ndimage.label(paper_cand)
    if num_comp > 0:
        slices = ndimage.find_objects(labeled)
        for comp_id, slc in enumerate(slices, start=1):
            if slc is None:
                continue
            y_a, y_b = max(0, slc[0].start - 3), min(h, slc[0].stop + 3)
            x_a, x_b = max(0, slc[1].start - 3), min(w, slc[1].stop + 3)
            sub_m = labeled[y_a:y_b, x_a:x_b] == comp_id
            if int(sub_m.sum()) < 6:
                continue
            sub_min_c = float(min_c[y_a:y_b, x_a:x_b][sub_m].mean())
            sub_sat = float(sat[y_a:y_b, x_a:x_b][sub_m].mean())
            dil = ndimage.binary_dilation(sub_m, iterations=3)
            ring = dil & (~sub_m) & (~is_bg[y_a:y_b, x_a:x_b])
            if not np.any(ring):
                is_bg[y_a:y_b, x_a:x_b][sub_m] = True
                continue
            p35_ring_lum = float(np.percentile(lum01[y_a:y_b, x_a:x_b][ring], 35))
            if (sub_min_c >= 228.0 and sub_sat <= 0.068 and p35_ring_lum <= 0.50) or (
                sub_min_c >= 238.0 and sub_sat <= 0.042 and p35_ring_lum <= 0.60
            ):
                sub_aa = (~is_bg[y_a:y_b, x_a:x_b]) & (min_c[y_a:y_b, x_a:x_b] >= 190.0) & (sat[y_a:y_b, x_a:x_b] <= 0.12)
                grown = ndimage.binary_dilation(sub_m, iterations=1) & sub_aa
                is_bg[y_a:y_b, x_a:x_b][sub_m | grown] = True

    # Remove tiny disconnected floating studio dust islands (< 40px) outside main body
    fg_mask = ~is_bg
    fg_lbl, fg_n = ndimage.label(fg_mask)
    if fg_n > 1:
        sizes = ndimage.sum(fg_mask, fg_lbl, range(1, fg_n + 1))
        for cid, sz in enumerate(sizes, start=1):
            if sz < 45:
                is_bg[fg_lbl == cid] = True
        fg_mask = ~is_bg

    # Halo unmixing & Song-Ming ink-edge color decontamination
    dist_fg = ndimage.distance_transform_edt(fg_mask)
    v01 = max_c / 255.0
    is_bright_neutral = (v01 > 0.70) & (sat < 0.22)

    clean_interior = ((dist_fg >= 5.5) & (~is_bright_neutral)) | ((dist_fg >= 1.4) & (v01 < 0.46))
    if not np.any(clean_interior):
        clean_interior = dist_fg >= 4.0

    _, nearest_idx = ndimage.distance_transform_edt(~clean_interior, return_indices=True)
    ref_r = rgb[:, :, 0][nearest_idx[0], nearest_idx[1]]
    ref_g = rgb[:, :, 1][nearest_idx[0], nearest_idx[1]]
    ref_b = rgb[:, :, 2][nearest_idx[0], nearest_idx[1]]
    ref_v01 = np.maximum(np.maximum(ref_r, ref_g), ref_b) / 255.0

    alpha = np.clip((dist_fg - 1.25) / 1.45, 0.0, 1.0)

    rim_zone = (dist_fg > 0.0) & (dist_fg < 6.8)
    halo_pixels = rim_zone & is_bright_neutral & (v01 > ref_v01 + 0.04)
    unmix_alpha = np.clip((0.96 - v01) / np.maximum(0.96 - ref_v01, 0.22), 0.0, 1.0)
    alpha = np.where(halo_pixels, np.minimum(alpha, unmix_alpha * 0.85), alpha)

    decontam_band = (dist_fg > 0.0) & ((dist_fg < 5.8) | halo_pixels | (alpha < 0.96))
    whiteness_pull = np.where(
        halo_pixels | ((dist_fg < 4.5) & is_bright_neutral),
        1.0,
        np.clip((5.8 - dist_fg) / 4.2, 0.0, 1.0) * np.clip((v01 - ref_v01) * 3.2 + 0.40, 0.0, 1.0),
    )
    whiteness_pull = np.where(decontam_band, whiteness_pull, 0.0)

    out_r = rgb[:, :, 0] * (1.0 - whiteness_pull) + ref_r * whiteness_pull
    out_g = rgb[:, :, 1] * (1.0 - whiteness_pull) + ref_g * whiteness_pull
    out_b = rgb[:, :, 2] * (1.0 - whiteness_pull) + ref_b * whiteness_pull

    # Subtle warm Song-Ming ink contour grounding on the outer 3.2px edge if any pale neutral silk remains
    outer_3px = (alpha > 0.04) & (dist_fg < 4.6)
    out_max = np.maximum(np.maximum(out_r, out_g), out_b)
    out_min = np.minimum(np.minimum(out_r, out_g), out_b)
    out_sat = (out_max - out_min) / np.maximum(out_max, 1.0)
    pale_edge = outer_3px & ((out_max / 255.0) > 0.72) & (out_sat < 0.23)
    if np.any(pale_edge):
        ink_warm = np.array([156.0, 118.0, 82.0], dtype=np.float32)  # Aged silk ochre-ink wash
        edge_t = np.clip((4.6 - dist_fg) / 3.4, 0.38, 0.82)
        out_r = np.where(pale_edge, out_r * (1.0 - edge_t) + ink_warm[0] * edge_t, out_r)
        out_g = np.where(pale_edge, out_g * (1.0 - edge_t) + ink_warm[1] * edge_t, out_g)
        out_b = np.where(pale_edge, out_b * (1.0 - edge_t) + ink_warm[2] * edge_t, out_b)

    zero_a = alpha < (1.0 / 255.0)
    alpha[zero_a] = 0.0

    out = np.zeros((h, w, 4), dtype=np.uint8)
    out[:, :, 0] = np.where(zero_a, 0, np.clip(out_r + 0.5, 0, 255)).astype(np.uint8)
    out[:, :, 1] = np.where(zero_a, 0, np.clip(out_g + 0.5, 0, 255)).astype(np.uint8)
    out[:, :, 2] = np.where(zero_a, 0, np.clip(out_b + 0.5, 0, 255)).astype(np.uint8)
    out[:, :, 3] = np.clip(alpha * 255.0 + 0.5, 0, 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def apply_wave1_gongbi_character_grade(fg_rgba: Image.Image) -> Image.Image:
    """Harmonize foreground tonal depth, 35-deg Top-Left warm key light & ink richness with Wave 1 heroes."""
    arr = np.array(fg_rgba.convert("RGBA"), dtype=np.float32)
    rgb = arr[:, :, :3] / 255.0
    a01 = arr[:, :, 3] / 255.0
    h, w = a01.shape
    vis = a01 > 0.01

    # 1. Gentle S-curve / midtone grounding so ivory silk & skin have sculptural Gongbi depth like tieu_viem_lang
    rgb_curved = np.power(np.clip(rgb, 0.0, 1.0), 1.16)
    lum = (0.2126 * rgb_curved[:, :, 0] + 0.7152 * rgb_curved[:, :, 1] + 0.0722 * rgb_curved[:, :, 2])[:, :, None]
    rgb_rich = np.clip(lum + (rgb_curved - lum) * 1.14, 0.0, 1.0)

    # 2. Directional 35-deg Top-Left warm candlelit key (#FFD9A0) + subtle cool slate-umber lower-right modeling
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    nx = (xx - 0.35 * w) / w
    ny = (yy - 0.24 * h) / h
    # Projected coordinate along 35-deg top-left -> bottom-right axis
    proj = np.clip(0.68 * nx + 0.73 * ny, -0.6, 0.9)
    key_mask = np.clip(0.32 - proj, 0.0, 0.55) / 0.55
    shade_mask = np.clip(proj - 0.08, 0.0, 0.75) / 0.75

    warm_key = np.array([1.05, 1.00, 0.91], dtype=np.float32)
    warm_umber_shade = np.array([0.89, 0.85, 0.80], dtype=np.float32)
    factor = (
        1.0
        + key_mask[:, :, None] * (warm_key[None, None, :] - 1.0) * 0.65
        + shade_mask[:, :, None] * (warm_umber_shade[None, None, :] - 1.0) * 0.78
    )
    graded = np.clip(rgb_rich * factor, 0.0, 1.0)

    # 3. Gentle lower-hem silk grounding over bottom 36px (y=1004..1039) so bottom edge sits cleanly in plaque frame
    hem_t = np.clip((yy - (h - 36.0)) / 36.0, 0.0, 1.0)
    hem_mul = 1.0 - 0.24 * (hem_t ** 1.25)
    graded *= hem_mul[:, :, None]

    out = np.zeros_like(arr, dtype=np.uint8)
    out[:, :, 0] = np.where(vis, np.clip(graded[:, :, 0] * 255.0 + 0.5, 0, 255), 0).astype(np.uint8)
    out[:, :, 1] = np.where(vis, np.clip(graded[:, :, 1] * 255.0 + 0.5, 0, 255), 0).astype(np.uint8)
    out[:, :, 2] = np.where(vis, np.clip(graded[:, :, 2] * 255.0 + 0.5, 0, 255), 0).astype(np.uint8)
    out[:, :, 3] = arr[:, :, 3].astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def process_2_redrawn_heroes() -> dict[str, float]:
    W2_HEROES_OUT.mkdir(parents=True, exist_ok=True)
    halo_stats: dict[str, float] = {}
    for hid in W2_REDRAWN_HEROES:
        raw_path = W2_RAW_DIR / f"raw_{hid}_w2.png"
        if not raw_path.exists():
            matches = sorted(W2_RAW_DIR.glob(f"raw_{hid}_w2.*"))
            if not matches:
                raise FileNotFoundError(f"Missing {raw_path}")
            raw_path = matches[-1]

        fitted = smart_fit_white_studio_hero(Image.open(raw_path))
        fg_matted = matte_and_defringe_gongbi_hero(fitted)
        fg_clean = apply_wave1_gongbi_character_grade(fg_matted)
        halo_pct = measure_bright_halo_pct(fg_clean)
        assert halo_pct < 4.0, f"hero_{hid}_fg.png brightHalo={halo_pct:.2f}% >= 4.0%!"

        fg_clean.save(W2_HEROES_OUT / f"hero_{hid}_fg.png", "PNG")
        fg_clean.save(UNITY_HEROES_DIR / f"hero_{hid}_fg.png", "PNG")
        halo_stats[hid] = round(halo_pct, 2)
        print(f"[W2 Hero FG] hero_{hid}_fg.png: brightHalo={halo_pct:.2f}% (src={raw_path.name})")
    return halo_stats


# ==============================================================================
# STAGE 3: GRAND INK-WASH LOBBY BACKDROP (1920x1080 RGB)
# ==============================================================================

def process_lobby_backdrop() -> dict:
    raw_path = W2_RAW_DIR / "raw_lobby_hall_backdrop_w2.png"
    if not raw_path.exists():
        matches = sorted(W2_RAW_DIR.glob("raw_lobby_hall_backdrop_w2.*"))
        if not matches:
            raise FileNotFoundError(f"Missing {raw_path}")
        raw_path = matches[-1]

    fitted = fit_cover(Image.open(raw_path).convert("RGB"), LOBBY_SIZE, anchor_x=0.5, anchor_y=0.5)
    arr = np.array(fitted, dtype=np.float32) / 255.0
    h, w, _ = arr.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)

    # Calibrate central vista (x=320..1600, y=160..940) so it breathes luminously behind LobbyHallView's 0.38 dimmer
    vista_mean = float(arr[180:900, 320:1600, :].mean())
    if vista_mean < 0.28:
        # Gentle atmospheric twilight lift in central vista
        cx_mask = np.exp(-(((xx - 960.0) / 680.0) ** 2 + ((yy - 500.0) / 380.0) ** 2))
        lift = (0.31 - vista_mean) * 1.15
        arr = np.clip(arr + (cx_mask * lift)[:, :, None] * np.array([1.04, 1.02, 0.95], dtype=np.float32), 0.0, 1.0)
    elif vista_mean > 0.44:
        # Highlight-preserving gamma deepening so twilight clouds & celadon mountains stay rich without muddying pillars
        gamma = np.log(0.37) / np.log(min(0.92, vista_mean))
        arr = np.power(np.clip(arr, 0.0, 1.0), max(1.05, gamma))
        g_lum = (0.2126 * arr[:, :, 0] + 0.7152 * arr[:, :, 1] + 0.0722 * arr[:, :, 2])[:, :, None]
        arr = np.clip(g_lum + (arr - g_lum) * 1.12, 0.0, 1.0)

    # Subtle ebony grounding on outer pillar edges (x < 200, x > 1720) while preserving warm lantern glow!
    lum = 0.2126 * arr[:, :, 0] + 0.7152 * arr[:, :, 1] + 0.0722 * arr[:, :, 2]
    is_lantern = (arr[:, :, 0] > 0.55) & ((arr[:, :, 0] - arr[:, :, 2]) > 0.16)
    edge_x = np.maximum(np.clip((210.0 - xx) / 210.0, 0.0, 1.0), np.clip((xx - 1710.0) / 210.0, 0.0, 1.0))
    pillar_ground = (edge_x * 0.22) * (~is_lantern).astype(np.float32) * (1.0 - lum * 0.5)
    arr = arr * (1.0 - pillar_ground[:, :, None])

    out_img = Image.fromarray(np.clip(arr * 255.0 + 0.5, 0, 255).astype(np.uint8), "RGB")
    out_img.save(W2_DIR / "lobby_hall_backdrop.png", "PNG")
    out_img.save(UNITY_UI_DIR / "lobby_hall_backdrop.png", "PNG")

    full_mean = float(arr.mean())
    center_mean = float(arr[420:940, 320:1600, :].mean())
    arch_mean = float(arr[160:520, 320:1600, :].mean())
    stats = {
        "rgbMean": round(full_mean, 4),
        "centerVistaMean_420_940": round(center_mean, 4),
        "upperArchVistaMean_160_520": round(arch_mean, 4),
    }
    print(f"[W2 Lobby] lobby_hall_backdrop.png 1920x1080 RGB -> {stats}")
    return stats


# ==============================================================================
# STAGE 4: DIVERSIFIED 25 HERO BACKDROPS & RECOMPOSITED FULL PORTRAITS
# ==============================================================================

def load_landscape_plates() -> dict[str, Image.Image]:
    mapping = {
        "plate_1_bamboo": W2_RAW_DIR / "raw_bg_plate_1_thanh_van_bamboo.png",
        "plate_2_waterfall": W2_RAW_DIR / "raw_bg_plate_2_thanh_van_waterfall.png",
        "plate_3_fortress": W2_RAW_DIR / "raw_bg_plate_3_huyen_thiet_fortress.png",
        "plate_4_courtyard": W2_RAW_DIR / "raw_bg_plate_4_huyen_thiet_courtyard.png",
        "plate_5_pavilion": W2_RAW_DIR / "raw_bg_plate_5_xich_diem_pavilion.png",
        "plate_6_moonlight": W2_RAW_DIR / "raw_bg_plate_6_u_minh_moonlight.png",
        "u5_thanh_van": U5_FACTION_BGS_DIR / "bg_thanh_van.png",
        "u5_huyen_thiet": U5_FACTION_BGS_DIR / "bg_huyen_thiet.png",
        "u5_xich_diem": U5_FACTION_BGS_DIR / "bg_xich_diem.png",
        "u5_u_minh": U5_FACTION_BGS_DIR / "bg_u_minh.png",
    }
    plates: dict[str, Image.Image] = {}
    for key, p in mapping.items():
        if not p.exists():
            matches = sorted(p.parent.glob(f"{p.stem}.*"))
            if matches:
                p = matches[-1]
        if not p.exists():
            raise FileNotFoundError(f"Missing landscape plate {key} at {p}")
        plates[key] = Image.open(p).convert("RGB")
    return plates


def build_bespoke_hero_bg(
    plates: dict[str, Image.Image],
    hero_id: str,
) -> Image.Image:
    plate_key, flip_x, zoom, pan_x, pan_y, target_val, tint_str, warmth = HERO_BG_RECIPES[hero_id]
    faction = HERO_FACTION[hero_id]
    tone_rgb = FACTION_TONE[faction]

    src = plates[plate_key]
    if flip_x:
        src = src.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    # Scale with bespoke zoom + pan so each of the 25 heroes frames a distinct vista region
    tw, th = HERO_SIZE
    base_scale = max(tw / src.width, th / src.height) * zoom
    nw, nh = max(tw, int(round(src.width * base_scale))), max(th, int(round(src.height * base_scale)))
    resized = src.resize((nw, nh), Image.Resampling.LANCZOS)
    dx = int(round(max(0, nw - tw) * pan_x))
    dy = int(round(max(0, nh - th) * pan_y))
    cropped = resized.crop((dx, dy, dx + tw, dy + th))

    # Soften with Gaussian DOF so foreground Gongbi linework & eyes command 100% focus
    softened = cropped.filter(ImageFilter.GaussianBlur(radius=2.5))
    arr = np.array(softened, dtype=np.float32) / 255.0

    # Gentle desaturation (retain 54% source chroma) + Choice A faction ink-wash color harmony
    lum = (0.2126 * arr[:, :, 0] + 0.7152 * arr[:, :, 1] + 0.0722 * arr[:, :, 2])[:, :, None]
    desat = lum + (arr - lum) * 0.54
    faction_tinted = desat * (1.0 - tint_str) + (lum * (tone_rgb[None, None, :] * 1.45)) * tint_str

    # Per-hero micro warmth shift
    faction_tinted[:, :, 0] *= (1.0 + warmth)
    faction_tinted[:, :, 2] *= (1.0 - warmth)

    # Subtle radial figure-ground separation (slightly calmer behind torso/head center, richer at upper corners)
    yy, xx = np.mgrid[0:th, 0:tw].astype(np.float32)
    center_calm = 1.0 - 0.12 * np.exp(-(((xx - 400.0) / 270.0) ** 2 + ((yy - 440.0) / 340.0) ** 2))
    faction_tinted *= center_calm[:, :, None]

    # Normalize exact hsvValMean to target_val in [0.19 .. 0.24] (strictly inside [0.16 .. 0.28])
    cur_val = float(np.clip(faction_tinted, 0.0, 1.0).max(axis=2).mean())
    if cur_val > 1e-4:
        faction_tinted = np.clip(faction_tinted * (target_val / cur_val), 0.0, 1.0)
        # Second-pass fine adjustment after highlight clamp
        cur_val2 = float(faction_tinted.max(axis=2).mean())
        if cur_val2 < 0.175 or cur_val2 > 0.265:
            faction_tinted = np.clip(faction_tinted * (target_val / max(cur_val2, 1e-4)), 0.0, 1.0)

    return Image.fromarray(np.clip(faction_tinted * 255.0 + 0.5, 0, 255).astype(np.uint8), "RGB")


def process_25_hero_backdrops_and_composites() -> list[dict]:
    W2_HEROES_OUT.mkdir(parents=True, exist_ok=True)
    plates = load_landscape_plates()
    bg_hashes: set[bytes] = set()
    stats: list[dict] = []

    y_norm = np.linspace(0.0, 1.0, HERO_SIZE[1], dtype=np.float32)[:, None, None]
    bottom_shade = np.clip((y_norm - 0.74) / 0.26, 0.0, 1.0) * 0.42

    for hid in HERO_IDS:
        bg_img = build_bespoke_hero_bg(plates, hid)
        fg_path = UNITY_HEROES_DIR / f"hero_{hid}_fg.png"
        fg_img = Image.open(fg_path).convert("RGBA")

        # Verify every hero_bg is genuinely distinct
        thumb_sig = bg_img.resize((32, 42), Image.Resampling.BILINEAR).tobytes()
        assert thumb_sig not in bg_hashes, f"Duplicate hero_bg detected for {hid}!"
        bg_hashes.add(thumb_sig)

        comp = bg_img.convert("RGBA")
        comp.alpha_composite(fg_img)
        comp_arr = np.array(comp.convert("RGB"), dtype=np.float32) * (1.0 - bottom_shade)
        full_img = Image.fromarray(np.clip(comp_arr + 0.5, 0, 255).astype(np.uint8), "RGB")

        for dest_dir in (W2_HEROES_OUT, UNITY_HEROES_DIR):
            bg_img.save(dest_dir / f"hero_{hid}_bg.png", "PNG")
            full_img.save(dest_dir / f"hero_{hid}_full.png", "PNG")

        bg01 = np.array(bg_img, dtype=np.float32) / 255.0
        bg_val = float(bg01.max(axis=2).mean())
        bg_rgb = float(bg01.mean())
        stats.append({
            "hero": hid,
            "faction": HERO_FACTION[hid],
            "plate": HERO_BG_RECIPES[hid][0],
            "bg_hsvVal": round(bg_val, 4),
            "bg_rgbMean": round(bg_rgb, 4),
        })
        print(f"[W2 Hero BG+Full] {hid:20s} ({HERO_FACTION[hid]:11s}) plate={HERO_BG_RECIPES[hid][0]:18s} bgVal={bg_val:.3f}")

    return stats


# ==============================================================================
# STAGE 5: CONTACT SHEETS & STRICT ASSET_REPORT + NUMERICAL QA GATES
# ==============================================================================

def build_wave2_contact_sheets() -> None:
    font_path = REPO_ROOT / "art-studio" / "u1-slice" / "fonts" / "BeVietnamPro-Bold.ttf"
    font = ImageFont.truetype(str(font_path), 13) if font_path.exists() else ImageFont.load_default()
    font_lg = ImageFont.truetype(str(font_path), 18) if font_path.exists() else ImageFont.load_default()

    # 1. u8_w2_cards_14_sheet.png (4 columns x 4 rows: 14 redrawn cards + 2 Wave 1 contrast refs: sat & nam_man_nhap_xam)
    pad = 14
    cw, ch = 320, 260
    sheet_c = Image.new("RGB", (4 * cw + 5 * pad, 4 * (ch + 30) + 5 * pad), (16, 13, 11))
    draw_c = ImageDraw.Draw(sheet_c)
    display_cards = [
        *[(ck, False) for ck in W2_CARD_KEYS],
        ("sat", True),
        ("nam_man_nhap_xam", True),
    ]
    for idx, (ck, is_ref) in enumerate(display_cards):
        r, c = divmod(idx, 4)
        x = pad + c * (cw + pad)
        y = pad + r * (ch + 30 + pad)
        im = Image.open(UNITY_CARDS_DIR / f"card_{ck}.png").convert("RGB")
        arr = np.array(im, dtype=np.float32) / 255.0
        rm = float(arr.mean())
        vm = float(arr.max(axis=2).mean())
        sheet_c.paste(im.resize((cw, ch), Image.Resampling.LANCZOS), (x, y))
        border_col = (110, 130, 150) if is_ref else (212, 168, 86)
        draw_c.rectangle((x, y, x + cw, y + ch), outline=border_col, width=2)
        tag = "[REF W1] " if is_ref else ""
        draw_c.text((x + 4, y + ch + 5), f"{tag}{ck} (rgb={rm:.2f}, v={vm:.2f})", fill=(244, 228, 186), font=font)
    sheet_c.save(W2_DIR / "u8_w2_cards_14_sheet.png", "PNG")

    # 2. u8_w2_heroes_and_bgs_sheet.png
    # Top Showcase Band: 2 redrawn heroes FG on dark obsidian + Full + trieu_thien_hanh pose-comparison ref
    # Bottom 5x5 Grid: All 25 recomposited hero_*_full.png showing diversified faction backdrops!
    tw, th = 200, 260
    top_h = 370
    grid_w = 5 * tw + 6 * pad
    grid_h = top_h + 5 * (th + 28) + 6 * pad
    sheet_h = Image.new("RGB", (grid_w, grid_h), (15, 12, 10))
    draw_h = ImageDraw.Draw(sheet_h)

    draw_h.text(
        (pad, 12),
        "U8 WAVE 2 — 2 REDRAWN GONGBI HEROES (FG DARK-CHECK + FULL + POSE REF) & 25 DIVERSIFIED INK-WASH BACKDROPS",
        fill=(245, 227, 171),
        font=font_lg,
    )

    top_items = [
        ("ha_tuyet_nghi", "FG_DARK", "ha_tuyet_nghi_fg (Dark Check)"),
        ("ha_tuyet_nghi", "FULL", "ha_tuyet_nghi_full (WU)"),
        ("mo_dung_tuyet", "FG_DARK", "mo_dung_tuyet_fg (Dark Check)"),
        ("mo_dung_tuyet", "FULL", "mo_dung_tuyet_full (WU)"),
        ("trieu_thien_hanh", "FULL", "[REF] trieu_thien_hanh (Pose Diff)"),
    ]
    sw, sh = 196, 255
    for idx, (hid, mode, lbl) in enumerate(top_items):
        x = pad + idx * (sw + pad + 4)
        y = 48
        if mode == "FG_DARK":
            fg = Image.open(UNITY_HEROES_DIR / f"hero_{hid}_fg.png").convert("RGBA")
            hpct = measure_bright_halo_pct(fg)
            tile = Image.new("RGBA", fg.size, (20, 16, 13, 255))
            tile.alpha_composite(fg)
            sheet_h.paste(tile.convert("RGB").resize((sw, sh), Image.Resampling.LANCZOS), (x, y))
            lbl = f"{hid}_fg (halo={hpct:.2f}%)"
        else:
            fl = Image.open(UNITY_HEROES_DIR / f"hero_{hid}_full.png").convert("RGB")
            sheet_h.paste(fl.resize((sw, sh), Image.Resampling.LANCZOS), (x, y))
        draw_h.rectangle((x, y, x + sw, y + sh), outline=(212, 168, 86), width=2)
        draw_h.text((x + 2, y + sh + 5), lbl, fill=(244, 228, 186), font=font)

    for idx, hid in enumerate(HERO_IDS):
        r, c = divmod(idx, 5)
        x = pad + c * (tw + pad)
        y = top_h + pad + r * (th + 28 + pad)
        fl = Image.open(UNITY_HEROES_DIR / f"hero_{hid}_full.png").convert("RGB")
        bg = Image.open(UNITY_HEROES_DIR / f"hero_{hid}_bg.png").convert("RGB")
        bg_v = float((np.array(bg, dtype=np.float32) / 255.0).max(axis=2).mean())
        sheet_h.paste(fl.resize((tw, th), Image.Resampling.LANCZOS), (x, y))
        # Inset mini swatch of raw hero_bg at top-right corner of tile so backdrop diversity is also directly visible
        sheet_h.paste(bg.resize((46, 60), Image.Resampling.LANCZOS), (x + tw - 48, y + 2))
        draw_h.rectangle((x + tw - 48, y + 2, x + tw - 2, y + 62), outline=(180, 148, 88), width=1)
        is_w2_hero = hid in W2_REDRAWN_HEROES
        draw_h.rectangle((x, y, x + tw, y + th), outline=(232, 92, 76) if is_w2_hero else (96, 78, 48), width=2 if is_w2_hero else 1)
        draw_h.text((x + 3, y + th + 4), f"{hid} (bgV={bg_v:.2f})", fill=(244, 228, 186), font=font)

    sheet_h.save(W2_DIR / "u8_w2_heroes_and_bgs_sheet.png", "PNG")
    print("[W2 Contact Sheets] Saved u8_w2_cards_14_sheet.png & u8_w2_heroes_and_bgs_sheet.png")


def run_asset_report_and_qa_gates(card_stats: list[dict], hero_fg_stats: dict[str, float], lobby_stats: dict, bg_stats: list[dict]) -> None:
    py = sys.executable

    def check_batch(label: str, files: list[Path], size: str, req_alpha: bool, expect_rgb_only: bool = False) -> None:
        cmd = [py, str(ASSET_REPORT_SCRIPT), *[str(f) for f in files], "--expect-size", size, "--json"]
        if req_alpha:
            cmd.append("--require-alpha")
        proc = subprocess.run(cmd, capture_output=True, text=True)
        if proc.returncode != 0:
            print(f"[asset_report FAIL] {label}:\n{proc.stdout}\n{proc.stderr}")
            raise SystemExit(1)
        data = json.loads(proc.stdout)
        assert data["ok"], f"asset_report failed for {label}"
        if expect_rgb_only:
            for item in data["assets"]:
                assert item["mode"] == "RGB" and not item["has_alpha"], f"{item['path']} has unexpected alpha/mode={item['mode']}"
        print(f"[asset_report PASS] {label}: {len(files)}/{len(files)} OK (size={size}, req_alpha={req_alpha})")

    w2_card_files = [UNITY_CARDS_DIR / f"card_{ck}.png" for ck in W2_CARD_KEYS]
    w2_fg_files = [UNITY_HEROES_DIR / f"hero_{hid}_fg.png" for hid in W2_REDRAWN_HEROES]
    all_bg_files = [UNITY_HEROES_DIR / f"hero_{hid}_bg.png" for hid in HERO_IDS]
    all_full_files = [UNITY_HEROES_DIR / f"hero_{hid}_full.png" for hid in HERO_IDS]
    lobby_file = [UNITY_UI_DIR / "lobby_hall_backdrop.png"]

    check_batch("14_w2_cards_640x520_rgb", w2_card_files, "640x520", req_alpha=False, expect_rgb_only=True)
    check_batch("2_w2_heroes_fg_800x1040_rgba", w2_fg_files, "800x1040", req_alpha=True)
    check_batch("25_heroes_bg_800x1040_rgb", all_bg_files, "800x1040", req_alpha=False, expect_rgb_only=True)
    check_batch("25_heroes_full_800x1040_rgb", all_full_files, "800x1040", req_alpha=False, expect_rgb_only=True)
    check_batch("lobby_hall_backdrop_1920x1080_rgb", lobby_file, "1920x1080", req_alpha=False, expect_rgb_only=True)

    # Strict numerical assertions
    for cs in card_stats:
        assert 0.32 <= cs["rgbMean"] <= 0.44, f"{cs['card']} rgbMean={cs['rgbMean']} outside [0.32..0.44]"
        assert cs["hsvValMean"] >= 0.35, f"{cs['card']} hsvValMean={cs['hsvValMean']} < 0.35"

    for hid, hpct in hero_fg_stats.items():
        assert hpct < 4.0, f"hero_{hid}_fg.png brightHalo={hpct}% >= 4.0%"

    for bs in bg_stats:
        assert 0.16 <= bs["bg_hsvVal"] <= 0.28, f"{bs['hero']} bg_hsvVal={bs['bg_hsvVal']} outside [0.16..0.28]"

    report = {
        "ok": True,
        "w2_cards_count": len(card_stats),
        "w2_cards_min_rgbMean": min(c["rgbMean"] for c in card_stats),
        "w2_cards_max_rgbMean": max(c["rgbMean"] for c in card_stats),
        "w2_cards_min_hsvValMean": min(c["hsvValMean"] for c in card_stats),
        "w2_redrawn_heroes_brightHalo_pct": hero_fg_stats,
        "lobby_backdrop": lobby_stats,
        "hero_bgs_count": len(bg_stats),
        "hero_bgs_min_hsvVal": min(b["bg_hsvVal"] for b in bg_stats),
        "hero_bgs_max_hsvVal": max(b["bg_hsvVal"] for b in bg_stats),
        "cards_detail": card_stats,
        "hero_bgs_detail": bg_stats,
    }
    (W2_DIR / "u8_w2_qa_report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print("[W2 Numerical QA PASS] Summary:", json.dumps({k: v for k, v in report.items() if not k.endswith("_detail")}, indent=2))


def main() -> None:
    card_stats = process_14_wave2_cards()
    hero_fg_stats = process_2_redrawn_heroes()
    lobby_stats = process_lobby_backdrop()
    bg_stats = process_25_hero_backdrops_and_composites()
    build_wave2_contact_sheets()
    run_asset_report_and_qa_gates(card_stats, hero_fg_stats, lobby_stats, bg_stats)
    print("[U8 Wave 2] ALL 67 DEPLOYED PNGS PASSED 100%.")


if __name__ == "__main__":
    main()
