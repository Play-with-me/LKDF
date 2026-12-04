"""U8 Wave 1 Brightness & Cleanliness Pipeline for 36 Cards & 25 Heroes.

1. Re-exports all 36 `card_*.png` (640x520 RGB) from raw unvignetted sources WITHOUT the old
   58% top-left black vignette, applying a highlight-safe Rational-Reinhard shadow/midtone lift
   + subtle warm candle-gold inner rim so EVERY card achieves `meanVal >= 0.30` (target 0.31-0.44
   across both RGB mean and HSV Value mean) with zero blown highlights.
2. Cleans all 25 `hero_*_fg.png` (800x1040 RGBA):
   - Surgically removes the 3 stray thin stick lines protruding past the left hand/sleeve on
     `hero_ha_tuyet_nghi` via directional Gongbi sleeve-fold interpolation.
   - Removes enclosed near-white studio-paper islands trapped inside hair, hairpins, weapons,
     and sash loops (verified by dark ink/hair boundary check to protect robes & faces 100%).
   - Unmixes & color-decontaminates outer/inner bright halos so `brightHalo < 5%` on all 25 heroes.
   - Re-composites `hero_*_bg.png` and `hero_*_full.png` against softened ( Gaussian DOF ) &
     desaturated `bg_*` faction layers for clean 2.5D portrait figure-ground separation.
"""

from __future__ import annotations

import glob
import math
import os
import shutil
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy import ndimage

REPO_ROOT = Path(r"c:\Tam quốc sát")
U1_RAW_DIR = REPO_ROOT / "art-studio" / "u1-slice" / "illustrations" / "_raw"
U5_DIR = REPO_ROOT / "art-studio" / "u5-production"
U5_SPLITS_DIR = U5_DIR / "_raw" / "card_splits"
U8_DIR = REPO_ROOT / "art-studio" / "u8-craft"
U8_CARDS_OUT = U8_DIR / "cards"
U8_HEROES_OUT = U8_DIR / "heroes"

UNITY_CARDS_DIR = REPO_ROOT / "apps" / "unity-client" / "Assets" / "Art" / "Cards"
UNITY_HEROES_DIR = REPO_ROOT / "apps" / "unity-client" / "Assets" / "Art" / "Heroes"

PARENT_ARTIFACTS_DIR = Path(r"C:\Users\kyuu4\.gemini\antigravity\brain\e532a221-df0c-4bcb-95bf-d43cc847c2bf")

HERO_IDS = [
    "lam_thanh_vu",
    "trieu_thien_hanh",
    "loi_chan_son",
    "tham_tinh_ha",
    "bach_ngoc_thanh",
    "khuong_vo_ta",
    "to_mong_dao",
    "han_thiet_phong",
    "co_huyen_co",
    "nghiem_cuong",
    "truong_huy_dieu",
    "thach_pha_thien",
    "ly_tri_vi",
    "thuy_u_linh",
    "viem_liet_vuong",
    "cam_da_sat",
    "luc_tram_an",
    "hoang_bat_dich",
    "tieu_viem_lang",
    "ha_tuyet_nghi",
    "mo_dung_tuyet",
    "bach_cam_y",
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

CARD_KEYS = [
    "sat",
    "pha_giap_tram",
    "thiem",
    "dao",
    "vo_trung_sinh_huu",
    "thuan_thu_khien_duong",
    "qua_ha_sai_cau",
    "kinh_loi_chan",
    "quyet_dau",
    "ta_dao_sat_nhan",
    "nam_man_nhap_xam",
    "van_tien_te_phat",
    "dao_vien_ket_nghia",
    "ngu_coc_phong_dang",
    "vo_giai_kha_kich",
    "chan_khi_ho_the",
    "lac_bat_tu_thuc",
    "thiem_dien",
    "gia_cat_lien_no",
    "tu_hung_song_co_kiem",
    "thanh_cong_kiem",
    "han_bang_kiem",
    "tu_khi_hoan",
    "thanh_long_yen_nguyet_dao",
    "truong_bat_xa_mau",
    "quan_thach_phu",
    "phuong_thien_hoa_kich",
    "ky_lan_cung",
    "bat_quai_tran",
    "hoan_anh_giap",
    "tuyet_anh",
    "dich_lo",
    "trao_hoang_phi_dien",
    "xich_tho",
    "dai_uyen",
    "tu_tinh",
]

HERO_SIZE = (800, 1040)
CARD_SIZE = (640, 520)


def fit_cover(img: Image.Image, target_size: tuple[int, int], anchor_y: float = 0.5) -> Image.Image:
    tw, th = target_size
    sw, sh = img.size
    scale = max(tw / sw, th / sh)
    nw, nh = int(round(sw * scale)), int(round(sh * scale))
    resized = img.resize((nw, nh), Image.Resampling.LANCZOS)
    left = max(0, (nw - tw) // 2)
    top = int(round(max(0, nh - th) * anchor_y))
    return resized.crop((left, top, left + tw, top + th))


# ==============================================================================
# PART 1: 36 CARDS BRIGHTNESS & WARM CANDLE-GOLD RIM (NO 58% BLACK VIGNETTE)
# ==============================================================================

def resolve_raw_card_path(card_key: str) -> Path:
    # 1. U1 raw unvignetted originals (sat, dao)
    p_u1 = U1_RAW_DIR / f"card_{card_key}.png"
    if p_u1.exists():
        return p_u1
    # 2. Parent brain single raw Gongbi cards (vo_trung_sinh_huu, dich_lo, etc.)
    matches = sorted(glob.glob(str(PARENT_ARTIFACTS_DIR / f"card_{card_key}_*.jpg")))
    if matches:
        return Path(matches[-1])
    # 3. U5 2x2 sheet raw splits (all 32 remaining Gongbi cards before vignette)
    p_split = U5_SPLITS_DIR / f"split_{card_key}.png"
    if p_split.exists():
        return p_split
    raise FileNotFoundError(f"Could not find raw unvignetted source for card_{card_key}")


def build_candle_rim_mask(w: int, h: int) -> np.ndarray:
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d_left = xx
    d_right = (w - 1) - xx
    d_top = yy
    d_bot = (h - 1) - yy
    d_edge = np.minimum(np.minimum(d_left, d_right), np.minimum(d_top, d_bot))
    # Soft 26px warm candle-gold inner frame glow
    rim = np.clip(1.0 - d_edge / 26.0, 0.0, 1.0) ** 1.75
    return rim


CANDLE_RIM = build_candle_rim_mask(CARD_SIZE[0], CARD_SIZE[1])


def apply_card_grade(raw_rgb01: np.ndarray, strength_s: float) -> np.ndarray:
    """Parametric highlight-safe shadow/midtone curve controlled by s in [-0.3 .. 1.0]."""
    rgb = raw_rgb01.copy()

    if strength_s >= 0.0:
        # Warm ambient candlelit ink-silk shadow lift + Rational-Reinhard midtone curve (f(1)=1, 0 clipping!)
        lum = 0.2126 * rgb[:, :, 0] + 0.7152 * rgb[:, :, 1] + 0.0722 * rgb[:, :, 2]
        shadow_weight = (1.0 - lum) ** 2.1
        tau = 0.145 * (strength_s ** 1.25)
        warm_tint = np.array([1.07, 0.99, 0.87], dtype=np.float32)
        lifted = np.clip(rgb + (tau * shadow_weight)[:, :, None] * warm_tint[None, None, :], 0.0, 1.0)

        k = 1.0 + 2.85 * strength_s
        graded = (k * lifted) / (1.0 + (k - 1.0) * lifted)

        # Preserve rich Gongbi mineral pigment saturation in lifted midtones
        g_lum = (0.2126 * graded[:, :, 0] + 0.7152 * graded[:, :, 1] + 0.0722 * graded[:, :, 2])[:, :, None]
        sat_boost = 1.0 + 0.14 * strength_s
        graded = np.clip(g_lum + (graded - g_lum) * sat_boost, 0.0, 1.0)
    else:
        # Gentle calming if a raw card is overly bright (> 0.43)
        k = 1.0 + 0.65 * strength_s  # k < 1 slightly deepens midtones without clipping
        graded = (k * rgb) / (1.0 + (k - 1.0) * rgb)

    # Subtle warm candle-gold rim (#F0C46E) around outer 26px border
    candle_col = np.array([0.94, 0.77, 0.43], dtype=np.float32)
    rim_amt = (CANDLE_RIM * 0.075)[:, :, None]
    graded = graded + (candle_col[None, None, :] - graded) * rim_amt * (1.0 - 0.45 * graded)
    return np.clip(graded, 0.0, 1.0)


def process_all_36_cards() -> list[tuple[str, float, float]]:
    U8_CARDS_OUT.mkdir(parents=True, exist_ok=True)
    stats = []

    for ck in CARD_KEYS:
        raw_path = resolve_raw_card_path(ck)
        fitted = fit_cover(Image.open(raw_path).convert("RGB"), CARD_SIZE, anchor_y=0.5)
        raw01 = np.array(fitted, dtype=np.float32) / 255.0

        # Check baseline (s = 0.0 -> raw + subtle candle rim, zero vignette)
        base = apply_card_grade(raw01, 0.0)
        base_rgb_mean = float(base.mean())
        base_val_mean = float(base.max(axis=2).mean())

        # Target: BOTH rgbMean >= 0.312 AND hsvValMean in [0.340 .. 0.438]!
        if base_val_mean > 0.438:
            lo, hi = -0.35, 0.0
            for _ in range(14):
                mid = 0.5 * (lo + hi)
                cand = apply_card_grade(raw01, mid)
                if float(cand.max(axis=2).mean()) > 0.432:
                    hi = mid
                else:
                    lo = mid
            final01 = apply_card_grade(raw01, lo)
        elif base_rgb_mean < 0.320 or base_val_mean < 0.345:
            lo, hi = 0.0, 1.0
            for _ in range(18):
                mid = 0.5 * (lo + hi)
                cand = apply_card_grade(raw01, mid)
                rm = float(cand.mean())
                vm = float(cand.max(axis=2).mean())
                if rm < 0.322 or vm < 0.348:
                    lo = mid
                else:
                    hi = mid
            final01 = apply_card_grade(raw01, hi)
        else:
            final01 = base

        out_img = Image.fromarray(np.clip(final01 * 255.0 + 0.5, 0, 255).astype(np.uint8), "RGB")
        fname = f"card_{ck}.png"
        out_img.save(U8_CARDS_OUT / fname, "PNG")
        out_img.save(UNITY_CARDS_DIR / fname, "PNG")

        rm_f = float(final01.mean())
        vm_f = float(final01.max(axis=2).mean())
        stats.append((ck, rm_f, vm_f))
        print(f"[U8 Card] {fname:36s} rgbMean={rm_f:.3f} hsvValMean={vm_f:.3f} (src={raw_path.name})")

    return stats


# ==============================================================================
# PART 2: 25 HEROES CLEANUP, ISLAND REMOVAL, DEFRINGE & SOFTENED BG COMPOSITE
# ==============================================================================

def dist_point_to_segment(xx: np.ndarray, yy: np.ndarray, x0: float, y0: float, x1: float, y1: float) -> np.ndarray:
    dx, dy = x1 - x0, y1 - y0
    l2 = dx * dx + dy * dy + 1e-8
    t = np.clip(((xx - x0) * dx + (yy - y0) * dy) / l2, 0.0, 1.0)
    px = x0 + t * dx
    py = y0 + t * dy
    return np.sqrt((xx - px) ** 2 + (yy - py) ** 2)


def clean_ha_tuyet_nghi_three_sticks(fitted_rgb: Image.Image) -> Image.Image:
    """Surgically remove the 3 stray thin sticks protruding leftward past her fingers (800x1040 coords)."""
    arr = np.array(fitted_rgb.convert("RGB"), dtype=np.float32)
    h, w, _ = arr.shape

    # ROI around lower-left sleeve & fingers: x in [164..288], y in [716..848]
    x0_roi, x1_roi = 164, 288
    y0_roi, y1_roi = 716, 848
    yy, xx = np.mgrid[y0_roi:y1_roi, x0_roi:x1_roi].astype(np.float32)

    # 3 protruding stick segments with generous 9.2px half-width to cover ink outlines + shadows:
    d1 = dist_point_to_segment(xx, yy, 177.0, 750.5, 271.5, 745.0)
    d2 = dist_point_to_segment(xx, yy, 184.0, 792.0, 264.5, 756.0)
    d3 = dist_point_to_segment(xx, yy, 194.0, 824.0, 258.5, 770.5)

    # Also bridge the narrow pinched wedges between d1-d2-d3 so interpolation never samples between sticks
    pinched_wedge = (d1 + d2 <= 22.0) | (d2 + d3 <= 22.0)
    stick_mask = (d1 <= 9.2) | (d2 <= 9.2) | (d3 <= 9.5) | pinched_wedge

    # Protect her actual index & middle fingers on the right:
    # Finger outer boundary runs from (273.5, 737) down-left to (254.0, 777.5)
    lx0, ly0 = 273.5, 737.0
    finger_right = ((xx - lx0) * 40.5 + (yy - ly0) * 19.5) > 0.0
    # Also protect vertical robe fold below her fingers (x >= 266, y >= 775)
    robe_right = (xx >= 265.5) & (yy >= 774.0)
    finger_box = ((yy >= 735.0) & (yy <= 779.5) & finger_right) | robe_right
    stick_mask &= (~finger_box)

    # Smooth feather mask for seamless blending
    soft_mask = ndimage.gaussian_filter(stick_mask.astype(np.float32), sigma=1.4)
    soft_mask = np.clip(soft_mask * 1.45, 0.0, 1.0)
    soft_mask = np.where(finger_box, 0.0, soft_mask)

    reconstructed = arr[y0_roi:y1_roi, x0_roi:x1_roi, :].copy()

    # Clear background pocket to the right of the outer sleeve hem curve:
    # Outer sleeve edge runs from (265.5, 735) -> (245.5, 780) -> (224.5, 835) -> x_hem(y) = 265.5 - 0.43*(y - 735)
    x_hem = 265.5 - 0.435 * (yy - 735.0)
    in_bg_gap = (xx > x_hem + 1.5) & (~finger_box) & (soft_mask > 0.02)

    ys_idx, xs_idx = np.where(soft_mask > 0.01)
    for ly, lx in zip(ys_idx, xs_idx):
        gx = x0_roi + lx
        gy = y0_roi + ly
        w_blend = float(soft_mask[ly, lx])

        if in_bg_gap[ly, lx]:
            fill_c = np.array([252.0, 252.0, 250.0], dtype=np.float32)
            reconstructed[ly, lx] = arr[gy, gx] * (1.0 - w_blend) + fill_c * w_blend
            continue

        # Adaptive sleeve fold slope: -0.43 near outer hem (x~255), -0.26 deeper inside sleeve (x~185)
        t_hem = float(np.clip((gx - 185.0) / 72.0, 0.0, 1.0))
        slope = -0.26 * (1.0 - t_hem) + (-0.435) * t_hem

        up_rgb = None
        up_d = 1.0
        for step in range(1, 95):
            sy = gy - step
            sx = int(round(gx - slope * step))
            if sy < 0 or sx < 0 or sx >= w:
                break
            in_roi = (y0_roi <= sy < y1_roi) and (x0_roi <= sx < x1_roi)
            if not in_roi or not stick_mask[sy - y0_roi, sx - x0_roi]:
                samples = []
                for extra in range(1, 6):
                    ey = max(0, sy - extra)
                    ex = int(np.clip(round(gx - slope * (step + extra)), 0, w - 1))
                    if not ((y0_roi <= ey < y1_roi) and (x0_roi <= ex < x1_roi) and stick_mask[ey - y0_roi, ex - x0_roi]):
                        samples.append(arr[ey, ex])
                up_rgb = np.mean(samples, axis=0) if samples else arr[sy, sx]
                up_d = float(step)
                break

        dn_rgb = None
        dn_d = 1.0
        for step in range(1, 95):
            sy = gy + step
            sx = int(round(gx + slope * step))
            if sy >= h or sx < 0 or sx >= w:
                break
            in_roi = (y0_roi <= sy < y1_roi) and (x0_roi <= sx < x1_roi)
            if not in_roi or not stick_mask[sy - y0_roi, sx - x0_roi]:
                samples = []
                for extra in range(1, 6):
                    ey = min(h - 1, sy + extra)
                    ex = int(np.clip(round(gx + slope * (step + extra)), 0, w - 1))
                    if not ((y0_roi <= ey < y1_roi) and (x0_roi <= ex < x1_roi) and stick_mask[ey - y0_roi, ex - x0_roi]):
                        samples.append(arr[ey, ex])
                dn_rgb = np.mean(samples, axis=0) if samples else arr[sy, sx]
                dn_d = float(step)
                break

        if up_rgb is not None and dn_rgb is not None:
            w_up = dn_d / (up_d + dn_d)
            fill_c = up_rgb * w_up + dn_rgb * (1.0 - w_up)
        elif up_rgb is not None:
            fill_c = up_rgb
        elif dn_rgb is not None:
            fill_c = dn_rgb
        else:
            fill_c = arr[gy, gx]

        reconstructed[ly, lx] = arr[gy, gx] * (1.0 - w_blend) + fill_c * w_blend

    arr[y0_roi:y1_roi, x0_roi:x1_roi, :] = reconstructed
    return Image.fromarray(np.clip(arr + 0.5, 0, 255).astype(np.uint8), "RGB")


def clean_matte_and_defringe_hero(fitted_img: Image.Image, already_has_alpha: bool = False) -> Image.Image:
    """Remove studio backdrop + enclosed paper islands inside hair/weapons + unmix/defringe halos (<5%)."""
    w, h = HERO_SIZE

    if already_has_alpha:
        rgba = np.array(fitted_img.convert("RGBA"), dtype=np.float32)
        rgb = rgba[:, :, :3]
        init_alpha = rgba[:, :, 3] / 255.0
        is_bg = init_alpha < 0.04
        bg_median = np.array([248.0, 248.0, 246.0], dtype=np.float32)
    else:
        rgb = np.array(fitted_img.convert("RGB"), dtype=np.float32)
        border_samples = np.concatenate(
            [
                rgb[:6, :, :].reshape(-1, 3),
                rgb[:, :6, :].reshape(-1, 3),
                rgb[:, -6:, :].reshape(-1, 3),
            ],
            axis=0,
        )
        bg_median = np.median(border_samples, axis=0)

        dist_to_global = np.linalg.norm(rgb - bg_median[None, None, :], axis=2)
        max_c = rgb.max(axis=2)
        min_c = rgb.min(axis=2)
        sat = (max_c - min_c) / np.maximum(max_c, 1.0)

        is_near_white = (max_c >= 214.0) & (sat <= 0.14) & (dist_to_global < 58.0)
        candidate_bg = (dist_to_global <= 40.0) | is_near_white

        visited = np.zeros((h, w), dtype=bool)
        is_bg = np.zeros((h, w), dtype=bool)
        q: deque[tuple[int, int]] = deque()

        for x in range(w):
            for y in (0, 1, h - 1):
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
                        if local_diff <= 25.0 or is_near_white[ny, nx]:
                            visited[ny, nx] = True
                            is_bg[ny, nx] = True
                            q.append((ny, nx))

    # --- STEP 2: REMOVE ENCLOSED NEAR-WHITE STUDIO PAPER ISLANDS ---
    # Studio paper islands trapped inside hair strands, hairpins, weapons, sash loops, or under-arms
    # have pure bright low-saturation white AND are surrounded by dark ink outlines / hair!
    max_c = rgb.max(axis=2)
    min_c = rgb.min(axis=2)
    sat = (max_c - min_c) / np.maximum(max_c, 1.0)
    lum01 = (0.2126 * rgb[:, :, 0] + 0.7152 * rgb[:, :, 1] + 0.0722 * rgb[:, :, 2]) / 255.0
    dist_bg = np.linalg.norm(rgb - bg_median[None, None, :], axis=2)

    # Protect core inner face oval (eyes/teeth) AND tight upper-mid chest core (tham_tinh_ha feather fan!)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    face_core = (((xx - 400.0) / 88.0) ** 2 + ((yy - 215.0) / 96.0) ** 2) < 1.0
    chest_prop_core = (xx >= 316.0) & (xx <= 490.0) & (yy >= 340.0) & (yy <= 560.0)

    paper_cand = (~is_bg) & (~face_core) & (~chest_prop_core) & (min_c >= 210.0) & (sat <= 0.105) & (dist_bg <= 42.0)
    labeled, num_comp = ndimage.label(paper_cand)
    if num_comp > 0:
        slices = ndimage.find_objects(labeled)
        for comp_id, slc in enumerate(slices, start=1):
            if slc is None:
                continue
            # Expand slice by 3px to inspect surrounding boundary pixels
            y_a = max(0, slc[0].start - 3)
            y_b = min(h, slc[0].stop + 3)
            x_a = max(0, slc[1].start - 3)
            x_b = min(w, slc[1].stop + 3)

            sub_m = labeled[y_a:y_b, x_a:x_b] == comp_id
            area = int(sub_m.sum())
            if area < 6:
                continue

            sub_min_c = float(min_c[y_a:y_b, x_a:x_b][sub_m].mean())
            sub_sat = float(sat[y_a:y_b, x_a:x_b][sub_m].mean())

            dil = ndimage.binary_dilation(sub_m, iterations=3)
            ring = dil & (~sub_m) & (~is_bg[y_a:y_b, x_a:x_b])
            if not np.any(ring):
                is_bg[y_a:y_b, x_a:x_b][sub_m] = True
                continue

            ring_lums = lum01[y_a:y_b, x_a:x_b][ring]
            # Enclosed background pockets sit directly inside dark Gongbi ink outlines or dark hair!
            # (Whereas bright folds inside a cream/white robe have surrounding lum > 0.65)
            p35_ring_lum = float(np.percentile(ring_lums, 35))
            if (sub_min_c >= 224.0 and sub_sat <= 0.075 and p35_ring_lum <= 0.52) or (
                sub_min_c >= 236.0 and sub_sat <= 0.045 and p35_ring_lum <= 0.62
            ):
                # Also absorb 1px anti-aliased paper transition into the island so hole edge is crisp
                sub_bg_cand = (~is_bg[y_a:y_b, x_a:x_b]) & (min_c[y_a:y_b, x_a:x_b] >= 185.0) & (sat[y_a:y_b, x_a:x_b] <= 0.14)
                grown = ndimage.binary_dilation(sub_m, iterations=1) & sub_bg_cand
                is_bg[y_a:y_b, x_a:x_b][sub_m | grown] = True

    # --- STEP 3: HALO UNMIXING & COLOR DECONTAMINATION (< 5% brightHalo ON ALL 25 HEROES) ---
    fg_mask = ~is_bg
    dist_fg = ndimage.distance_transform_edt(fg_mask)

    v01 = max_c / 255.0
    is_bright_neutral = (v01 > 0.70) & (sat < 0.22)

    # Clean interior reference pixels: either >= 5.5px inside foreground OR dark ink/hair core (>= 1.4px & v < 0.46)
    # Including dark ink/hair cores ensures 2px wispy hair strands reference their own dark hair, not distant pale skin!
    clean_interior = ((dist_fg >= 5.5) & (~is_bright_neutral)) | ((dist_fg >= 1.4) & (v01 < 0.46))
    if not np.any(clean_interior):
        clean_interior = dist_fg >= 4.0

    _, nearest_idx = ndimage.distance_transform_edt(~clean_interior, return_indices=True)
    ref_r = rgb[:, :, 0][nearest_idx[0], nearest_idx[1]]
    ref_g = rgb[:, :, 1][nearest_idx[0], nearest_idx[1]]
    ref_b = rgb[:, :, 2][nearest_idx[0], nearest_idx[1]]
    ref_v01 = np.maximum(np.maximum(ref_r, ref_g), ref_b) / 255.0

    # Base geometric AA alpha (inward 1.25px trim removes outer JPEG paper ring cleanly)
    if already_has_alpha:
        alpha = np.clip((dist_fg - 0.65) / 1.35, 0.0, 1.0) * init_alpha
    else:
        alpha = np.clip((dist_fg - 1.25) / 1.45, 0.0, 1.0)

    # On the outer 6.8px rim, unmix white backdrop from hair wisps & ink contours!
    rim_zone = (dist_fg > 0.0) & (dist_fg < 6.8)
    halo_pixels = rim_zone & is_bright_neutral & (v01 > ref_v01 + 0.04)
    unmix_alpha = np.clip((0.96 - v01) / np.maximum(0.96 - ref_v01, 0.22), 0.0, 1.0)
    alpha = np.where(halo_pixels, np.minimum(alpha, unmix_alpha * 0.85), alpha)

    # Color-decontaminate rim pixels so semi-transparent & outer 5.5px edge carry pure ink/robe color
    decontam_band = (dist_fg > 0.0) & ((dist_fg < 5.5) | halo_pixels | (alpha < 0.96))
    whiteness_pull = np.where(
        halo_pixels | ((dist_fg < 4.2) & is_bright_neutral),
        1.0,
        np.clip((5.5 - dist_fg) / 4.0, 0.0, 1.0) * np.clip((v01 - ref_v01) * 3.2 + 0.40, 0.0, 1.0),
    )
    whiteness_pull = np.where(decontam_band, whiteness_pull, 0.0)

    out_r = rgb[:, :, 0] * (1.0 - whiteness_pull) + ref_r * whiteness_pull
    out_g = rgb[:, :, 1] * (1.0 - whiteness_pull) + ref_g * whiteness_pull
    out_b = rgb[:, :, 2] * (1.0 - whiteness_pull) + ref_b * whiteness_pull

    # Zero RGB on fully transparent pixels for clean PNG compression
    zero_a = alpha < (1.0 / 255.0)
    alpha[zero_a] = 0.0

    out = np.zeros((h, w, 4), dtype=np.uint8)
    out[:, :, 0] = np.where(zero_a, 0, np.clip(out_r + 0.5, 0, 255)).astype(np.uint8)
    out[:, :, 1] = np.where(zero_a, 0, np.clip(out_g + 0.5, 0, 255)).astype(np.uint8)
    out[:, :, 2] = np.where(zero_a, 0, np.clip(out_b + 0.5, 0, 255)).astype(np.uint8)
    out[:, :, 3] = np.clip(alpha * 255.0 + 0.5, 0, 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def grade_softened_desaturated_bg(bg_img: Image.Image, variant_idx: int) -> Image.Image:
    """Soften (Gaussian DOF) & desaturate faction BG so foreground Gongbi hero pops cleanly."""
    base = fit_cover(bg_img.convert("RGB"), HERO_SIZE, anchor_y=0.5)
    if variant_idx % 2 == 1:
        base = base.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    zoom = 1.0 + (variant_idx % 4) * 0.04
    nw, nh = int(round(HERO_SIZE[0] * zoom)), int(round(HERO_SIZE[1] * zoom))
    zoomed = base.resize((nw, nh), Image.Resampling.LANCZOS)
    dx = (variant_idx * 19) % max(1, nw - HERO_SIZE[0] + 1)
    dy = (variant_idx * 13) % max(1, nh - HERO_SIZE[1] + 1)
    cropped = zoomed.crop((dx, dy, dx + HERO_SIZE[0], dy + HERO_SIZE[1]))

    # Soft atmospheric depth-of-field blur
    softened = cropped.filter(ImageFilter.GaussianBlur(radius=2.4))
    arr = np.array(softened, dtype=np.float32)

    # Desaturate by 34% + calm brightness (0.78x) so hero silhouette & warm pigments command focus
    lum = (0.2126 * arr[:, :, 0] + 0.7152 * arr[:, :, 1] + 0.0722 * arr[:, :, 2])[:, :, None]
    arr = lum + (arr - lum) * 0.66
    warmth = ((variant_idx % 5) - 2) * 0.02
    arr[:, :, 0] *= (1.0 + warmth)
    arr[:, :, 2] *= (1.0 - warmth)
    arr *= 0.78
    return Image.fromarray(np.clip(arr + 0.5, 0, 255).astype(np.uint8), "RGB")


def resolve_raw_hero_path(hero_id: str) -> tuple[Path, bool]:
    if hero_id == "trieu_thien_hanh":
        p_u1 = U1_RAW_DIR / "hero_trieu_thien_hanh_fg.png"
        if p_u1.exists():
            return p_u1, True
    matches = sorted(glob.glob(str(PARENT_ARTIFACTS_DIR / f"raw_{hero_id}_*.jpg")))
    if matches:
        return Path(matches[-1]), False
    raise FileNotFoundError(f"Missing raw hero source for {hero_id}")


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


def process_all_25_heroes(filter_hero: str | None = None) -> list[tuple[str, float]]:
    U8_HEROES_OUT.mkdir(parents=True, exist_ok=True)
    faction_dir = U5_DIR / "faction_bgs"
    results = []

    for idx, hid in enumerate(HERO_IDS):
        if filter_hero and hid != filter_hero:
            continue
        raw_path, has_alpha = resolve_raw_hero_path(hid)
        raw_img = Image.open(raw_path)

        if has_alpha:
            fitted = fit_cover(raw_img.convert("RGBA"), HERO_SIZE, anchor_y=0.22)
            fg_clean = clean_matte_and_defringe_hero(fitted, already_has_alpha=True)
        else:
            fitted_rgb = fit_cover(raw_img.convert("RGB"), HERO_SIZE, anchor_y=0.22)
            if hid == "ha_tuyet_nghi":
                fitted_rgb = clean_ha_tuyet_nghi_three_sticks(fitted_rgb)
            fg_clean = clean_matte_and_defringe_hero(fitted_rgb, already_has_alpha=False)

        bg_src = Image.open(faction_dir / f"bg_{HERO_FACTION[hid]}.png")
        bg_soft = grade_softened_desaturated_bg(bg_src, idx)

        comp = bg_soft.convert("RGBA")
        comp.alpha_composite(fg_clean)
        comp_arr = np.array(comp.convert("RGB"), dtype=np.float32)
        y_norm = np.linspace(0.0, 1.0, HERO_SIZE[1], dtype=np.float32)[:, None, None]
        bottom_shade = np.clip((y_norm - 0.74) / 0.26, 0.0, 1.0) * 0.42
        comp_arr *= (1.0 - bottom_shade)
        full_img = Image.fromarray(np.clip(comp_arr + 0.5, 0, 255).astype(np.uint8), "RGB")

        for dest_dir in (U8_HEROES_OUT, UNITY_HEROES_DIR):
            dest_dir.mkdir(parents=True, exist_ok=True)
            fg_clean.save(dest_dir / f"hero_{hid}_fg.png", "PNG")
            bg_soft.save(dest_dir / f"hero_{hid}_bg.png", "PNG")
            full_img.save(dest_dir / f"hero_{hid}_full.png", "PNG")

        halo_pct = measure_bright_halo_pct(fg_clean)
        results.append((hid, halo_pct))
        print(f"[U8 Hero] hero_{hid}_fg.png: brightHalo={halo_pct:.2f}% (src={raw_path.name})")

    return results


def build_u8_contact_sheets() -> None:
    font_path = REPO_ROOT / "art-studio" / "u1-slice" / "fonts" / "BeVietnamPro-Bold.ttf"
    font = ImageFont.truetype(str(font_path), 16) if font_path.exists() else ImageFont.load_default()

    pad = 12
    # 1. 36 Brightened Cards Sheet
    cw, ch = 224, 182
    sheet_c = Image.new("RGB", (6 * cw + 7 * pad, 6 * (ch + 26) + 7 * pad), (18, 15, 13))
    draw_c = ImageDraw.Draw(sheet_c)
    for idx, ck in enumerate(CARD_KEYS):
        r, c = divmod(idx, 6)
        x = pad + c * (cw + pad)
        y = pad + r * (ch + 26 + pad)
        im = Image.open(UNITY_CARDS_DIR / f"card_{ck}.png").convert("RGB")
        mv = float((np.array(im, dtype=np.float32) / 255.0).mean())
        sheet_c.paste(im.resize((cw, ch), Image.Resampling.LANCZOS), (x, y))
        draw_c.text((x + 4, y + ch + 4), f"{ck} ({mv:.2f})", fill=(242, 226, 182), font=font)
    sheet_c.save(U8_DIR / "u8_cards_36_brightened_sheet.png", "PNG")

    # 2. 25 Cleaned Heroes FG over Dark Obsidian Sheet (exposes any halo instantly!) + Full Sheet
    tw, th = 220, 286
    sheet_fg = Image.new("RGB", (5 * tw + 6 * pad, 5 * (th + 26) + 6 * pad), (16, 13, 11))
    sheet_full = Image.new("RGB", (5 * tw + 6 * pad, 5 * (th + 26) + 6 * pad), (16, 13, 11))
    draw_fg = ImageDraw.Draw(sheet_fg)
    draw_full = ImageDraw.Draw(sheet_full)
    for idx, hid in enumerate(HERO_IDS):
        r, c = divmod(idx, 5)
        x = pad + c * (tw + pad)
        y = pad + r * (th + 26 + pad)

        fg_im = Image.open(UNITY_HEROES_DIR / f"hero_{hid}_fg.png").convert("RGBA")
        hpct = measure_bright_halo_pct(fg_im)
        dark_tile = Image.new("RGBA", fg_im.size, (20, 16, 13, 255))
        dark_tile.alpha_composite(fg_im)
        sheet_fg.paste(dark_tile.convert("RGB").resize((tw, th), Image.Resampling.LANCZOS), (x, y))
        draw_fg.text((x + 4, y + th + 4), f"{hid} ({hpct:.1f}%)", fill=(242, 226, 182), font=font)

        full_im = Image.open(UNITY_HEROES_DIR / f"hero_{hid}_full.png").convert("RGB")
        sheet_full.paste(full_im.resize((tw, th), Image.Resampling.LANCZOS), (x, y))
        draw_full.text((x + 4, y + th + 4), hid, fill=(242, 226, 182), font=font)

    sheet_fg.save(U8_DIR / "u8_heroes_25_fg_darkcheck_sheet.png", "PNG")
    sheet_full.save(U8_DIR / "u8_heroes_25_full_sheet.png", "PNG")
    print("[U8 Sheets] Saved u8_cards_36_brightened_sheet.png, u8_heroes_25_fg_darkcheck_sheet.png, u8_heroes_25_full_sheet.png")


def main() -> None:
    import sys
    heroes_only = "--heroes-only" in sys.argv
    single_hero = None
    if "--hero" in sys.argv:
        single_hero = sys.argv[sys.argv.index("--hero") + 1]
        heroes_only = True
    card_stats = [] if heroes_only else process_all_36_cards()
    hero_stats = process_all_25_heroes(filter_hero=single_hero)
    build_u8_contact_sheets()
    if card_stats:
        min_card_rgb = min(s[1] for s in card_stats)
        min_card_val = min(s[2] for s in card_stats)
        print(f"[U8 Cards Summary] min_card_rgbMean={min_card_rgb:.3f}, min_card_hsvVal={min_card_val:.3f}")
    max_hero_halo = max(s[1] for s in hero_stats)
    print(f"[U8 Heroes Summary] max_hero_brightHalo={max_hero_halo:.2f}%")


if __name__ == "__main__":
    main()
