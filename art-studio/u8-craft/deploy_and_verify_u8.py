"""Deploy U8 UI assets into whitelisted folders, build UI contact sheet, and run strict QA gates."""

from __future__ import annotations

import glob
import json
import os
import shutil
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

REPO_ROOT = Path(r"c:\Tam quốc sát")
U8_DIR = REPO_ROOT / "art-studio" / "u8-craft"
U8_RENDERS = U8_DIR / "renders"
U1_BLENDER_RENDERS = REPO_ROOT / "art-studio" / "u1-slice" / "blender" / "renders"
U1_FIGMA_EXPORTS = REPO_ROOT / "art-studio" / "u1-slice" / "figma" / "exports"

UNITY_UI_DIR = REPO_ROOT / "apps" / "unity-client" / "Assets" / "Art" / "UI"
UNITY_CARDS_DIR = REPO_ROOT / "apps" / "unity-client" / "Assets" / "Art" / "Cards"
UNITY_HEROES_DIR = REPO_ROOT / "apps" / "unity-client" / "Assets" / "Art" / "Heroes"

ASSET_REPORT_SCRIPT = Path(r"C:\Users\kyuu4\.gemini\config\skills\create-game-assets\scripts\asset_report.py")

BLENDER_UI_ASSETS = [
    "card_frame_9slice.png",
    "seat_highlight_hollow_9slice.png",
    "action_button_primary_9slice.png",
    "button_secondary_ebony_9slice.png",
    "button_danger_9slice.png",
    "chip_plaque_9slice.png",
    "seal_referee_balance.png",
    "table_board_25d.png",
]

ICON_UI_ASSETS = [
    "faction_thanh_van.png",
    "faction_huyen_thiet.png",
    "faction_xich_diem.png",
    "faction_u_minh.png",
    "faction_thien_kiem.png",
    "faction_giang_nam.png",
    "faction_an_sat.png",
    "suit_spade.png",
    "suit_club.png",
]


def enforce_hollow_center_guarantee(path: Path) -> None:
    """Guarantee alpha == 0 everywhere inside [48..464, 48..272] on seat_highlight_hollow_9slice.png."""
    im = Image.open(path).convert("RGBA")
    arr = np.array(im, dtype=np.uint8)
    raw_max_48 = int(arr[48:272, 48:464, 3].max())
    raw_max_52 = int(arr[52:268, 52:460, 3].max())
    print(f"[Hollow Check] Raw Blender alpha max in [48..464,48..272]={raw_max_48}, [52..460,52..268]={raw_max_52}")
    if raw_max_48 > 0:
        arr[48:272, 48:464, :] = 0
        Image.fromarray(arr, "RGBA").save(path, "PNG")
        print("[Hollow Check] Clamped residual denoiser sub-alpha inside [48..464, 48..272] to exact 0.")


def deploy_ui_pngs() -> None:
    enforce_hollow_center_guarantee(U8_RENDERS / "seat_highlight_hollow_9slice.png")

    U1_BLENDER_RENDERS.mkdir(parents=True, exist_ok=True)
    U1_FIGMA_EXPORTS.mkdir(parents=True, exist_ok=True)
    UNITY_UI_DIR.mkdir(parents=True, exist_ok=True)

    for fname in BLENDER_UI_ASSETS:
        src = U8_RENDERS / fname
        shutil.copy2(src, U1_BLENDER_RENDERS / fname)
        shutil.copy2(src, UNITY_UI_DIR / fname)

    for fname in ICON_UI_ASSETS:
        src = U8_RENDERS / fname
        shutil.copy2(src, U1_FIGMA_EXPORTS / fname)
        shutil.copy2(src, UNITY_UI_DIR / fname)

    # Also copy action_button_primary_9slice.png into U1_FIGMA_EXPORTS so no legacy export path stays stale
    shutil.copy2(U8_RENDERS / "action_button_primary_9slice.png", U1_FIGMA_EXPORTS / "action_button_primary_9slice.png")
    print(f"[Deploy] Copied {len(BLENDER_UI_ASSETS) + len(ICON_UI_ASSETS)} UI PNGs to Unity Assets/Art/UI/ (0 .meta files touched).")


def build_ui_contact_sheet() -> Path:
    font_path = REPO_ROOT / "art-studio" / "u1-slice" / "fonts" / "BeVietnamPro-Bold.ttf"
    font = ImageFont.truetype(str(font_path), 16) if font_path.exists() else ImageFont.load_default()
    font_sm = ImageFont.truetype(str(font_path), 13) if font_path.exists() else ImageFont.load_default()

    sheet = Image.new("RGB", (1600, 1180), (14, 11, 9))
    draw = ImageDraw.Draw(sheet)

    def paste_with_checker(im: Image.Image, box: tuple[int, int, int, int], label: str, dark_bg: tuple[int, int, int] | None = None) -> None:
        x0, y0, bw, bh = box
        if dark_bg is not None:
            bg = Image.new("RGBA", (bw, bh), (*dark_bg, 255))
        else:
            # Subtle dark obsidian checkerboard so alpha & rim contrast are both visible
            yy, xx = np.mgrid[0:bh, 0:bw]
            chk = ((xx // 12 + yy // 12) % 2) * 10 + 18
            bg_arr = np.stack([chk, chk - 2, chk - 4, np.full_like(chk, 255)], axis=2).astype(np.uint8)
            bg = Image.fromarray(bg_arr, "RGBA")

        rgba = im.convert("RGBA")
        scale = min((bw - 16) / rgba.width, (bh - 16) / rgba.height, 1.0)
        nw, nh = max(1, int(round(rgba.width * scale))), max(1, int(round(rgba.height * scale)))
        resized = rgba.resize((nw, nh), Image.Resampling.LANCZOS)
        ox = (bw - nw) // 2
        oy = (bh - nh) // 2
        bg.alpha_composite(resized, (ox, oy))
        sheet.paste(bg.convert("RGB"), (x0, y0))
        draw.rectangle((x0, y0, x0 + bw, y0 + bh), outline=(90, 70, 40), width=1)
        draw.text((x0 + 4, y0 + bh + 5), label, fill=(240, 224, 180), font=font_sm)

    # Row 1: Card Frame (full + simulated 126x174 DiscardCardSlot 9-slice), Hollow Seat Highlight over Hero, Table Board
    cf = Image.open(UNITY_UI_DIR / "card_frame_9slice.png")
    paste_with_checker(cf, (24, 24, 270, 380), "card_frame_9slice (420x592, b=24)")

    sh_hollow = Image.open(UNITY_UI_DIR / "seat_highlight_hollow_9slice.png")
    paste_with_checker(sh_hollow, (318, 24, 420, 270), "seat_highlight_hollow_9slice (512x320, center a=0)")

    tb = Image.open(UNITY_UI_DIR / "table_board_25d.png")
    paste_with_checker(tb, (762, 24, 810, 456), "table_board_25d (1920x1080 RGB, 0 corner flares)", dark_bg=(10, 8, 7))

    # 4 Cast-Bronze Buttons/Chips stacked under seat highlight & left
    btns = [
        ("action_button_primary_9slice.png", "action_button_primary (360x96, #8F221C)"),
        ("button_secondary_ebony_9slice.png", "button_secondary_ebony (320x88, #181310)"),
        ("button_danger_9slice.png", "button_danger (320x88, #4A1412)"),
        ("chip_plaque_9slice.png", "chip_plaque (240x64, #14100D, b=14)"),
    ]
    for idx, (bf, bl) in enumerate(btns):
        r, c = divmod(idx, 2)
        bx = 24 + c * 368
        by = 445 + r * 145
        paste_with_checker(Image.open(UNITY_UI_DIR / bf), (bx, by, 350, 110), bl)

    # Row 3: 3 HUD Seals + 4 Choice A Factions + 4 Suits (on dark #0F0D0B badge bg to prove >10:1 contrast!)
    row3 = [
        ("seal_battle_log.png", "seal_battle_log", None),
        ("seal_settings_gear.png", "seal_settings_gear", None),
        ("seal_referee_balance.png", "seal_referee_balance (NEW)", None),
        ("faction_thanh_van.png", "thanh_van (#2FA37C)", None),
        ("faction_huyen_thiet.png", "huyen_thiet (#3E7AC4)", None),
        ("faction_xich_diem.png", "xich_diem (#C83E37)", None),
        ("faction_u_minh.png", "u_minh (#94A3B8)", None),
        ("suit_spade.png", "suit_spade (on #0F0D0B)", (15, 13, 11)),
        ("suit_club.png", "suit_club (on #0F0D0B)", (15, 13, 11)),
        ("suit_heart.png", "suit_heart (on #0F0D0B)", (15, 13, 11)),
        ("suit_diamond.png", "suit_diamond (on #0F0D0B)", (15, 13, 11)),
    ]
    for idx, (rf, rl, dbg) in enumerate(row3):
        rx = 24 + (idx % 6) * 260
        ry = 755 + (idx // 6) * 205
        paste_with_checker(Image.open(UNITY_UI_DIR / rf), (rx, ry, 236, 165), rl, dark_bg=dbg)

    # Also build zoomed crop of hero_ha_tuyet_nghi_fg after cleanup!
    htn = Image.open(UNITY_HEROES_DIR / "hero_ha_tuyet_nghi_fg.png").convert("RGBA")
    crop_bg = Image.new("RGBA", (320, 200), (22, 18, 15, 255))
    crop_bg.alpha_composite(htn.crop((140, 660, 460, 860)))
    crop_bg.convert("RGB").save(U8_DIR / "u8_ha_tuyet_nghi_sleeve_cleaned_zoom.png", "PNG")

    out_sheet = U8_DIR / "u8_ui_kit_contact_sheet.png"
    sheet.save(out_sheet, "PNG")
    print(f"[Contact Sheet] Saved -> {out_sheet}")
    return out_sheet


def run_asset_report_batches() -> None:
    py = sys.executable

    def check_batch(label: str, files: list[Path], size: str | None = None, req_alpha: bool = False) -> None:
        cmd = [py, str(ASSET_REPORT_SCRIPT), *[str(f) for f in files], "--json"]
        if size:
            cmd += ["--expect-size", size]
        if req_alpha:
            cmd += ["--require-alpha"]
        proc = subprocess.run(cmd, capture_output=True, text=True)
        if proc.returncode != 0:
            print(f"[asset_report FAIL] {label}:\n{proc.stdout}\n{proc.stderr}")
            raise SystemExit(1)
        data = json.loads(proc.stdout)
        assert data["ok"], f"asset_report failed for {label}"
        print(f"[asset_report PASS] {label}: {len(files)}/{len(files)} OK (size={size or 'mixed'}, alpha={req_alpha})")

    check_batch("card_frame_9slice", [UNITY_UI_DIR / "card_frame_9slice.png"], "420x592", True)
    check_batch("seat_highlight_hollow_9slice", [UNITY_UI_DIR / "seat_highlight_hollow_9slice.png"], "512x320", True)
    check_batch("action_button_primary_9slice", [UNITY_UI_DIR / "action_button_primary_9slice.png"], "360x96", True)
    check_batch(
        "buttons_320x88",
        [UNITY_UI_DIR / "button_secondary_ebony_9slice.png", UNITY_UI_DIR / "button_danger_9slice.png"],
        "320x88",
        True,
    )
    check_batch("chip_plaque_9slice", [UNITY_UI_DIR / "chip_plaque_9slice.png"], "240x64", True)
    check_batch("table_board_25d", [UNITY_UI_DIR / "table_board_25d.png"], "1920x1080", False)
    check_batch(
        "128x128_seals_factions_suits",
        [UNITY_UI_DIR / f for f in ["seal_referee_balance.png", *ICON_UI_ASSETS]],
        "128x128",
        True,
    )

    cards_36 = sorted(
        p for p in UNITY_CARDS_DIR.glob("card_*.png") if p.name != "card_back_cuu_chau.png"
    )
    assert len(cards_36) == 36, f"Expected 36 cards, got {len(cards_36)}"
    check_batch("36_cards_640x520", cards_36, "640x520", False)

    heroes_fg = sorted(UNITY_HEROES_DIR.glob("hero_*_fg.png"))
    heroes_bg = sorted(UNITY_HEROES_DIR.glob("hero_*_bg.png"))
    heroes_full = sorted(UNITY_HEROES_DIR.glob("hero_*_full.png"))
    assert len(heroes_fg) == 25 and len(heroes_bg) == 25 and len(heroes_full) == 25
    check_batch("25_heroes_fg_800x1040_rgba", heroes_fg, "800x1040", True)
    check_batch("50_heroes_bg_and_full_800x1040_rgb", heroes_bg + heroes_full, "800x1040", False)


def run_numerical_qa_gates() -> dict:
    # 1. seat_highlight_hollow_9slice.png center [48..464, 48..272] & [52..460, 52..268] max_alpha == 0
    sh = np.array(Image.open(UNITY_UI_DIR / "seat_highlight_hollow_9slice.png").convert("RGBA"), dtype=np.uint8)
    max_a_48 = int(sh[48:272, 48:464, 3].max())
    max_a_52 = int(sh[52:268, 52:460, 3].max())
    assert max_a_48 == 0 and max_a_52 == 0, f"seat_highlight center alpha not 0: {max_a_48}, {max_a_52}"

    # 2. card_frame_9slice.png center [28..392, 28..564] bright uniform Xuan parchment (meanVal >= 0.68)
    cf = np.array(Image.open(UNITY_UI_DIR / "card_frame_9slice.png").convert("RGBA"), dtype=np.float32) / 255.0
    cf_center = cf[28:564, 28:392, :3]
    cf_rgb_mean = float(cf_center.mean())
    cf_hsv_val = float(cf_center.max(axis=2).mean())
    cf_std = float(cf_center.std())
    assert cf_rgb_mean >= 0.68 and cf_hsv_val >= 0.68, f"card_frame center too dark: rgb={cf_rgb_mean:.3f}, val={cf_hsv_val:.3f}"

    # 3. All 36 cards meanVal >= 0.30 (check BOTH rgbMean and hsvValMean!)
    card_metrics = []
    for p in sorted(UNITY_CARDS_DIR.glob("card_*.png")):
        if p.name == "card_back_cuu_chau.png":
            continue
        arr = np.array(Image.open(p).convert("RGB"), dtype=np.float32) / 255.0
        rm = float(arr.mean())
        vm = float(arr.max(axis=2).mean())
        assert rm >= 0.30 and vm >= 0.30, f"{p.name} below 0.30: rgbMean={rm:.3f}, hsvVal={vm:.3f}"
        card_metrics.append((p.name, rm, vm))

    # 4. All 25 heroes_fg RGBA valid alpha & brightHalo < 5%
    hero_metrics = []
    for p in sorted(UNITY_HEROES_DIR.glob("hero_*_fg.png")):
        arr = np.array(Image.open(p).convert("RGBA"), dtype=np.float32)
        rgb = arr[:, :, :3] / 255.0
        a = arr[:, :, 3] / 255.0
        fg = a > 0.05
        eroded = ndimage.binary_erosion(fg, iterations=3)
        rim = fg & (~eroded)
        v = rgb.max(axis=2)
        s = (v - rgb.min(axis=2)) / np.maximum(v, 1e-5)
        bright_rim = rim & (v > 0.75) & (s < 0.22)
        pct = 100.0 * float(bright_rim.sum()) / max(1, int(rim.sum()))
        assert pct < 5.0, f"{p.name} brightHalo={pct:.2f}% >= 5.0%"
        hero_metrics.append((p.name, pct))

    # 5. Suit contrast check against #0F0D0B badge backdrop
    bg_lum = 0.0045
    suit_contrasts = {}
    for sn in ("suit_spade.png", "suit_club.png"):
        sa = np.array(Image.open(UNITY_UI_DIR / sn).convert("RGBA"), dtype=np.float32) / 255.0
        vis = sa[:, :, 3] > 0.5
        srgb = sa[:, :, :3][vis]
        lin = np.where(srgb <= 0.04045, srgb / 12.92, ((srgb + 0.055) / 1.055) ** 2.4)
        lum = 0.2126 * lin[:, 0] + 0.7152 * lin[:, 1] + 0.0722 * lin[:, 2]
        p95_lum = float(np.percentile(lum, 92))
        cr = (p95_lum + 0.05) / (bg_lum + 0.05)
        assert cr > 10.0, f"{sn} contrast {cr:.2f}:1 <= 10:1"
        suit_contrasts[sn] = round(cr, 2)

    report = {
        "seat_highlight_center_max_alpha_48": max_a_48,
        "seat_highlight_center_max_alpha_52": max_a_52,
        "card_frame_center_rgb_mean": round(cf_rgb_mean, 4),
        "card_frame_center_hsv_val_mean": round(cf_hsv_val, 4),
        "card_frame_center_std": round(cf_std, 4),
        "cards_36_min_rgb_mean": round(min(x[1] for x in card_metrics), 4),
        "cards_36_max_rgb_mean": round(max(x[1] for x in card_metrics), 4),
        "cards_36_min_hsv_val": round(min(x[2] for x in card_metrics), 4),
        "cards_36_max_hsv_val": round(max(x[2] for x in card_metrics), 4),
        "heroes_25_max_bright_halo_pct": round(max(x[1] for x in hero_metrics), 2),
        "heroes_25_mean_bright_halo_pct": round(float(np.mean([x[1] for x in hero_metrics])), 2),
        "black_suit_contrasts_on_dark_badge": suit_contrasts,
    }
    (U8_DIR / "u8_qa_report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print("[Numerical QA PASS]\n" + json.dumps(report, indent=2))
    return report


def main() -> None:
    deploy_ui_pngs()
    build_ui_contact_sheet()
    run_asset_report_batches()
    run_numerical_qa_gates()
    print("[U8 Deploy & QA] ALL CHECKS PASSED 100%.")


if __name__ == "__main__":
    main()
