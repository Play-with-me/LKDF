"""U8 Choice A Synchronized Faction Seals & High-Contrast Black Suit Icons (128x128 RGBA).

Renders museum-grade 8x-supersampled (1024x1024 -> 128x128 Lanczos) emblems with analytical
35° Top-Left PBR bevel & specular lighting + synchronized SVG sources:

Choice A Faction Palette SSOT:
- Thanh Vân (`faction_thanh_van.png` + legacy `faction_thien_kiem.png`): Jade `#2FA37C`
- Huyền Thiết (`faction_huyen_thiet.png`): Steel Sapphire `#3E7AC4`
- Xích Diễm (`faction_xich_diem.png` + legacy `faction_giang_nam.png`): Cinnabar Flame `#C83E37`
- U Minh (`faction_u_minh.png` + legacy `faction_an_sat.png`): Smoky Silver-Slate `#94A3B8`

High-Contrast Black Suits (`suit_spade.png`, `suit_club.png` - 128x128 RGBA):
- Crisp faceted dark obsidian core (`#140F0C -> #281E16`)
- Bold sculpted warm gold-ivory `#F5EBD6` outer bevel/rim (~5.2px at 128px, >= 2.5px) + dark drop-edge
  and `#F5EBD6` inner relief so contrast on dark `#0F0D0B` badges exceeds 14:1 (>10:1) AND stays
  razor-sharp when tinted!
"""

from __future__ import annotations

import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

SS = 8  # 8x supersampling: 1024x1024 -> 128x128
OUT_SIZE = 128
WORK_SIZE = OUT_SIZE * SS  # 1024

U8_RENDERS_DIR = Path(r"c:\Tam quốc sát\art-studio\u8-craft\renders")
FIGMA_EXPORTS_DIR = Path(r"c:\Tam quốc sát\art-studio\u1-slice\figma\exports")
FIGMA_SVG_DIR = Path(r"c:\Tam quốc sát\art-studio\u1-slice\figma\svg")


def hex_rgb(h: str) -> np.ndarray:
    h = h.lstrip("#")
    return np.array([int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16)], dtype=np.float32) / 255.0


def s(val: float) -> float:
    return val * SS


def sp(pts: list[tuple[float, float]]) -> list[tuple[float, float]]:
    return [(x * SS, y * SS) for x, y in pts]


def cubic_bezier(p0, p1, p2, p3, steps: int = 48) -> list[tuple[float, float]]:
    out = []
    for i in range(steps + 1):
        t = i / steps
        mt = 1.0 - t
        x = (mt**3) * p0[0] + 3 * (mt**2) * t * p1[0] + 3 * mt * (t**2) * p2[0] + (t**3) * p3[0]
        y = (mt**3) * p0[1] + 3 * (mt**2) * t * p1[1] + 3 * mt * (t**2) * p2[1] + (t**3) * p3[1]
        out.append((x, y))
    return out


def quad_bezier(p0, p1, p2, steps: int = 36) -> list[tuple[float, float]]:
    out = []
    for i in range(steps + 1):
        t = i / steps
        mt = 1.0 - t
        x = (mt**2) * p0[0] + 2 * mt * t * p1[0] + (t**2) * p2[0]
        y = (mt**2) * p0[1] + 2 * mt * t * p1[1] + (t**2) * p2[1]
        out.append((x, y))
    return out


def mask_from_draw(draw_fn) -> np.ndarray:
    img = Image.new("L", (WORK_SIZE, WORK_SIZE), 0)
    draw = ImageDraw.Draw(img)
    draw_fn(draw)
    return np.array(img, dtype=np.float32) / 255.0


def shade_3d_bevel_layer(
    mask: np.ndarray,
    col_dark: str,
    col_mid: str,
    col_bright: str,
    bevel_px_128: float = 4.0,
    spec_strength: float = 0.42,
    rim_strength: float = 0.18,
) -> tuple[np.ndarray, np.ndarray]:
    """Compute 35° Top-Left lit PBR-style beveled metallic/gemstone RGB + AA alpha from a 1024x1024 mask."""
    binary = mask >= 0.5
    dist = ndimage.distance_transform_edt(binary)
    bevel_w = max(2.0, bevel_px_128 * SS)

    # Smooth plateau heightfield (0 at edge -> 1 at bevel_w inward)
    h_raw = np.clip(dist / bevel_w, 0.0, 1.0)
    height = 0.5 - 0.5 * np.cos(h_raw * math.pi)
    height = ndimage.gaussian_filter(height, sigma=0.9 * SS * 0.25)

    gy, gx = np.gradient(height * bevel_w * 0.55)
    # Image Y points down; world +Y points up -> ny = -gy, nx = -gx
    nx = -gx
    ny = gy
    nz = np.ones_like(nx)
    norm = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-6
    nx /= norm
    ny /= norm
    nz /= norm

    # Gate #4 Unified 35° Top-Left Key (-0.4055, +0.4055, +0.8192) & Bottom-Right Cool Rim (+0.54, -0.54, +0.64)
    key_dot = np.clip(nx * (-0.4055) + ny * 0.4055 + nz * 0.8192, 0.0, 1.0)
    rim_dot = np.clip(nx * 0.54 + ny * (-0.54) + nz * 0.64, 0.0, 1.0)

    # Directional gradient across face so flat top surfaces also carry subtle 35° Top-Left sheen
    yy, xx = np.mgrid[0:WORK_SIZE, 0:WORK_SIZE].astype(np.float32) / WORK_SIZE
    planar = np.clip(0.58 + (0.5 - xx) * 0.42 + (0.5 - yy) * 0.42, 0.0, 1.0)

    c_d = hex_rgb(col_dark)
    c_m = hex_rgb(col_mid)
    c_b = hex_rgb(col_bright)

    # Blend dark->mid->bright from combined normal key + planar gradient
    t = np.clip(key_dot * 0.68 + planar * 0.36 - 0.12, 0.0, 1.0)
    rgb = np.where(
        t[:, :, None] < 0.5,
        c_d[None, None, :] + (c_m - c_d)[None, None, :] * (t[:, :, None] * 2.0),
        c_m[None, None, :] + (c_b - c_m)[None, None, :] * ((t[:, :, None] - 0.5) * 2.0),
    )

    # Crisp specular highlight along top-left bevel ridge
    half_vec = np.array([-0.24, 0.24, 0.94], dtype=np.float32)
    half_vec /= np.linalg.norm(half_vec)
    spec = np.clip(nx * half_vec[0] + ny * half_vec[1] + nz * half_vec[2], 0.0, 1.0) ** 22.0
    bevel_zone = np.clip(1.0 - np.abs(h_raw - 0.45) * 2.0, 0.0, 1.0)
    rgb += hex_rgb("#FFF5D6")[None, None, :] * (spec * bevel_zone * spec_strength)[:, :, None]

    # Subtle cool slate rim catchlight on bottom-right bevel
    rgb += hex_rgb("#94B8D6")[None, None, :] * ((rim_dot ** 6.0) * bevel_zone * rim_strength)[:, :, None]

    return np.clip(rgb, 0.0, 1.0), mask


def composite_over(base_rgb: np.ndarray, base_a: np.ndarray, top_rgb: np.ndarray, top_a: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
    out_a = top_a + base_a * (1.0 - top_a)
    safe_a = np.maximum(out_a, 1e-6)
    out_rgb = (top_rgb * top_a[:, :, None] + base_rgb * base_a[:, :, None] * (1.0 - top_a[:, :, None])) / safe_a[:, :, None]
    return out_rgb, out_a


def add_drop_ao(base_rgb: np.ndarray, base_a: np.ndarray, occluder_mask: np.ndarray, radius_px_128: float = 2.6, strength: float = 0.62) -> np.ndarray:
    shifted = ndimage.shift(occluder_mask, shift=(1.2 * SS, 1.2 * SS), order=1, mode="constant", cval=0.0)
    ao = ndimage.gaussian_filter(shifted, sigma=radius_px_128 * SS * 0.45)
    ao = np.clip(ao * strength, 0.0, 0.82) * base_a
    return base_rgb * (1.0 - ao[:, :, None])


def build_octagon_pts(inset_128: float) -> list[tuple[float, float]]:
    # Octagon matching faction_*.svg: outer at inset=9 -> corner cut 24px
    i = inset_128
    cut = 24.0 * ((64.0 - i) / 55.0)
    pts = [
        (i + cut, i),
        (128.0 - i - cut, i),
        (128.0 - i, i + cut),
        (128.0 - i, 128.0 - i - cut),
        (128.0 - i - cut, 128.0 - i),
        (i + cut, 128.0 - i),
        (i, 128.0 - i - cut),
        (i, i + cut),
    ]
    return sp(pts)


def render_faction_seal_base(field_dark: str, field_mid: str, field_bright: str) -> tuple[np.ndarray, np.ndarray, np.ndarray]:
    """Render octagonal cast-bronze outer bezel + Choice A gemstone/lacquer inner field."""
    canvas_rgb = np.zeros((WORK_SIZE, WORK_SIZE, 3), dtype=np.float32)
    canvas_a = np.zeros((WORK_SIZE, WORK_SIZE), dtype=np.float32)

    # 1. Outer dark-bronze shadow rim (inset 8.0)
    m_outer_edge = mask_from_draw(lambda d: d.polygon(build_octagon_pts(8.0), fill=255))
    rgb_edge, a_edge = shade_3d_bevel_layer(m_outer_edge, "#241608", "#5E3E16", "#A87B34", bevel_px_128=2.2, spec_strength=0.25)
    canvas_rgb, canvas_a = composite_over(canvas_rgb, canvas_a, rgb_edge, a_edge)

    # 2. Main sculpted antique gold-bronze octagonal bezel (inset 9.8)
    m_bezel = mask_from_draw(lambda d: d.polygon(build_octagon_pts(9.8), fill=255))
    rgb_bezel, a_bezel = shade_3d_bevel_layer(m_bezel, "#4F3411", "#B8893A", "#F8E09E", bevel_px_128=5.2, spec_strength=0.52)
    canvas_rgb, canvas_a = composite_over(canvas_rgb, canvas_a, rgb_bezel, a_bezel)

    # 3. Inner gold fillet lip (inset 16.5)
    m_lip = mask_from_draw(lambda d: d.polygon(build_octagon_pts(16.5), fill=255))
    rgb_lip, a_lip = shade_3d_bevel_layer(m_lip, "#2E1E0A", "#7A5620", "#FCE5A6", bevel_px_128=1.8, spec_strength=0.35)
    canvas_rgb, canvas_a = composite_over(canvas_rgb, canvas_a, rgb_lip, a_lip)

    # 4. Choice A Colored Gemstone / Enamel Field (inset 18.5)
    m_field = mask_from_draw(lambda d: d.polygon(build_octagon_pts(18.5), fill=255))
    yy, xx = np.mgrid[0:WORK_SIZE, 0:WORK_SIZE].astype(np.float32) / WORK_SIZE
    # Radial 35° Top-Left sheen centered at (0.36, 0.33)
    rad = np.sqrt((xx - 0.36) ** 2 + (yy - 0.33) ** 2) / 0.56
    rad = np.clip(rad, 0.0, 1.0)
    c_b = hex_rgb(field_bright)
    c_m = hex_rgb(field_mid)
    c_d = hex_rgb(field_dark)
    field_rgb = np.where(
        rad[:, :, None] < 0.48,
        c_b[None, None, :] + (c_m - c_b)[None, None, :] * (rad[:, :, None] / 0.48),
        c_m[None, None, :] + (c_d - c_m)[None, None, :] * ((rad[:, :, None] - 0.48) / 0.52),
    )
    # Recessed inner bezel shadow around octagon edge
    dist_f = ndimage.distance_transform_edt(m_field >= 0.5) / SS
    inner_vignette = np.clip(dist_f / 6.5, 0.0, 1.0) ** 0.65
    field_rgb *= (0.58 + 0.42 * inner_vignette[:, :, None])
    canvas_rgb, canvas_a = composite_over(canvas_rgb, canvas_a, field_rgb, m_field)

    # 5. 8 Bezel Corner Rivet Studs
    oct_mid = build_octagon_pts(13.2)
    m_studs = mask_from_draw(
        lambda d: [d.ellipse((px - s(2.2), py - s(2.2), px + s(2.2), py + s(2.2)), fill=255) for px, py in oct_mid]
    )
    rgb_studs, a_studs = shade_3d_bevel_layer(m_studs, "#5C3D14", "#CFA04A", "#FFF4C8", bevel_px_128=1.6, spec_strength=0.65)
    canvas_rgb = add_drop_ao(canvas_rgb, canvas_a, m_studs, radius_px_128=1.2, strength=0.45)
    canvas_rgb, canvas_a = composite_over(canvas_rgb, canvas_a, rgb_studs, a_studs)

    return canvas_rgb, canvas_a, m_field


def stamp_emblem_layer(
    canvas_rgb: np.ndarray,
    canvas_a: np.ndarray,
    emblem_mask: np.ndarray,
    outline_hex: str,
    dark_hex: str = "#6B4818",
    mid_hex: str = "#DAB058",
    bright_hex: str = "#FFF4CA",
    bevel_px_128: float = 2.6,
    outline_px_128: float = 1.6,
) -> tuple[np.ndarray, np.ndarray]:
    """Add dark carved enamel outline + AO + sculpted 35° Top-Left metallic relief."""
    dilated = ndimage.grey_dilation(emblem_mask, size=max(3, int(round(outline_px_128 * SS * 2))))
    dilated = ndimage.gaussian_filter(dilated, sigma=0.45 * SS * 0.3)
    dilated = np.clip(dilated * 1.15, 0.0, 1.0)

    canvas_rgb = add_drop_ao(canvas_rgb, canvas_a, dilated, radius_px_128=2.8, strength=0.62)
    out_col = np.broadcast_to(hex_rgb(outline_hex)[None, None, :], canvas_rgb.shape).copy()
    canvas_rgb, canvas_a = composite_over(canvas_rgb, canvas_a, out_col, dilated * canvas_a)

    emb_rgb, emb_a = shade_3d_bevel_layer(emblem_mask, dark_hex, mid_hex, bright_hex, bevel_px_128=bevel_px_128, spec_strength=0.58)
    canvas_rgb, canvas_a = composite_over(canvas_rgb, canvas_a, emb_rgb, emb_a * canvas_a)
    return canvas_rgb, canvas_a


def draw_thick_curve(draw: ImageDraw.ImageDraw, pts_128: list[tuple[float, float]], width_128: float) -> None:
    p_ss = sp(pts_128)
    r = s(width_128 * 0.5)
    draw.line(p_ss, fill=255, width=max(1, int(round(s(width_128)))), joint="curve")
    for x, y in (p_ss[0], p_ss[-1]):
        draw.ellipse((x - r, y - r, x + r, y + r), fill=255)


# ==============================================================================
# 4 CHOICE A FACTION SEALS
# ==============================================================================

def build_faction_thanh_van() -> Image.Image:
    """Thanh Vân = Jade `#2FA37C` (#5CE0B5 -> #2FA37C -> #0E4432) + Sky-Piercing Jian & Twin Peaks."""
    rgb, a, _ = render_faction_seal_base("#0D3E2E", "#2FA37C", "#5CE0B5")

    # Twin Sword-Mountains + Swept Cloud-Qi
    def draw_peaks(d: ImageDraw.ImageDraw) -> None:
        d.polygon(sp([(24, 88), (41, 49), (55, 81), (41, 89)]), fill=255)
        d.polygon(sp([(73, 81), (87, 49), (104, 88), (87, 89)]), fill=255)
        c1 = quad_bezier((25, 95), (44, 86), (64, 95))
        c2 = quad_bezier((64, 95), (84, 86), (103, 95))
        draw_thick_curve(d, c1 + c2[1:], 4.2)

    m_peaks = mask_from_draw(draw_peaks)
    rgb, a = stamp_emblem_layer(rgb, a, m_peaks, outline_hex="#07281D", dark_hex="#684718", mid_hex="#CFA14C", bright_hex="#FCEBB8", bevel_px_128=2.4)

    # Central Sky-Piercing Jian Sword (drawn on top with crisp guard & pommel)
    def draw_jian(d: ImageDraw.ImageDraw) -> None:
        d.polygon(sp([(64, 19), (72.5, 36), (70, 72), (58, 72), (55.5, 36)]), fill=255)
        d.polygon(sp([(42, 68), (64, 75), (86, 68), (79, 79), (64, 84), (49, 79)]), fill=255)
        d.rectangle((s(60.5), s(81), s(67.5), s(96)), fill=255)
        d.polygon(sp([(64, 92), (71, 99), (64, 106), (57, 99)]), fill=255)

    m_jian = mask_from_draw(draw_jian)
    rgb, a = stamp_emblem_layer(rgb, a, m_jian, outline_hex="#062219", dark_hex="#734F1B", mid_hex="#E5BA64", bright_hex="#FFF8D8", bevel_px_128=3.0)
    return finalize_128(rgb, a)


def build_faction_huyen_thiet() -> Image.Image:
    """Huyền Thiết = Steel Sapphire `#3E7AC4` (#72AEF2 -> #3E7AC4 -> #142E54) + War Shield & Crossed Halberds."""
    rgb, a, _ = render_faction_seal_base("#132A4F", "#3E7AC4", "#72AEF2")

    # Crossed Halberds behind shield
    def draw_halberds(d: ImageDraw.ImageDraw) -> None:
        draw_thick_curve(d, [(29, 25), (97, 98)], 4.8)
        draw_thick_curve(d, [(99, 25), (31, 98)], 4.8)
        d.polygon(sp([(23, 19), (38, 27), (30, 35)]), fill=255)
        d.polygon(sp([(105, 19), (98, 35), (90, 27)]), fill=255)
        # Left & right crescent blades
        b_l = cubic_bezier((25, 35), (15, 46), (17, 62), (30, 69)) + cubic_bezier((30, 69), (37, 56), (30, 46), (34, 37))
        b_r = cubic_bezier((103, 35), (113, 46), (111, 62), (98, 69)) + cubic_bezier((98, 69), (91, 56), (98, 46), (94, 37))
        d.polygon(sp(b_l), fill=255)
        d.polygon(sp(b_r), fill=255)

    m_halb = mask_from_draw(draw_halberds)
    rgb, a = stamp_emblem_layer(rgb, a, m_halb, outline_hex="#0B1933", dark_hex="#63451A", mid_hex="#CCA04E", bright_hex="#FCEAB8", bevel_px_128=2.2)

    # Heavy Tower War-Shield
    def draw_shield(d: ImageDraw.ImageDraw) -> None:
        pts = [(42, 41), (64, 33), (86, 41), (83.5, 74)] + cubic_bezier((83.5, 74), (81, 87), (73, 96), (64, 103))[1:] + cubic_bezier((64, 103), (55, 96), (47, 87), (44.5, 74))[1:]
        d.polygon(sp(pts), fill=255)

    m_shield = mask_from_draw(draw_shield)
    rgb, a = stamp_emblem_layer(rgb, a, m_shield, outline_hex="#09152B", dark_hex="#6E4B1B", mid_hex="#E2B760", bright_hex="#FFF7D6", bevel_px_128=3.2)

    # Recessed Deep Steel-Sapphire Inner Shield Plate + Raised Gold Boss Diamond
    def draw_inner_shield(d: ImageDraw.ImageDraw) -> None:
        pts = [(50, 47), (64, 41), (78, 47), (76, 72)] + cubic_bezier((76, 72), (74.5, 81), (69.5, 88), (64, 93))[1:] + cubic_bezier((64, 93), (58.5, 88), (53.5, 81), (52, 72))[1:]
        d.polygon(sp(pts), fill=255)

    m_in = mask_from_draw(draw_inner_shield)
    in_rgb, in_a = shade_3d_bevel_layer(m_in, "#102342", "#24508A", "#4A8AD8", bevel_px_128=2.0, spec_strength=0.30)
    rgb, a = composite_over(rgb, a, in_rgb, in_a * a)

    m_boss = mask_from_draw(lambda d: d.polygon(sp([(64, 52), (74, 65), (64, 78), (54, 65)]), fill=255))
    rgb, a = stamp_emblem_layer(rgb, a, m_boss, outline_hex="#0B1933", bevel_px_128=2.2, outline_px_128=1.3)
    return finalize_128(rgb, a)


def build_faction_xich_diem() -> Image.Image:
    """Xích Diễm = Cinnabar Flame `#C83E37` (#F26D64 -> #C83E37 -> #52100D) + Sacred Five-Tongue Crimson Flame Lotus."""
    rgb, a, _ = render_faction_seal_base("#4E0F0C", "#C83E37", "#F26D64")

    # Outer Flame Wings + Twin Ember Waves
    def draw_outer_flames(d: ImageDraw.ImageDraw) -> None:
        # Left & right outer flame tongues
        f_l = cubic_bezier((56, 80), (33, 77), (22, 61), (28, 44)) + cubic_bezier((28, 44), (36, 51), (47, 58), (56, 80))
        f_r = cubic_bezier((72, 80), (95, 77), (106, 61), (100, 44)) + cubic_bezier((100, 44), (92, 51), (81, 58), (72, 80))
        # Mid-left & mid-right rising fire tongues
        m_l = cubic_bezier((60, 80), (42, 69), (37, 48), (46, 31)) + cubic_bezier((46, 31), (54, 41), (60, 56), (60, 80))
        m_r = cubic_bezier((68, 80), (86, 69), (91, 48), (82, 31)) + cubic_bezier((82, 31), (74, 41), (68, 56), (68, 80))
        for poly in (f_l, f_r, m_l, m_r):
            d.polygon(sp(poly), fill=255)
        # Twin stylized phoenix-ember base arcs
        w1 = quad_bezier((27, 89), (46, 81), (64, 89)) + quad_bezier((64, 89), (82, 97), (101, 89))[1:]
        w2 = quad_bezier((36, 98), (50, 92), (64, 98)) + quad_bezier((64, 98), (78, 104), (92, 98))[1:]
        draw_thick_curve(d, w1, 4.0)
        draw_thick_curve(d, w2, 3.2)

    m_flames = mask_from_draw(draw_outer_flames)
    rgb, a = stamp_emblem_layer(rgb, a, m_flames, outline_hex="#360806", dark_hex="#704916", mid_hex="#DFAF55", bright_hex="#FFF2C2", bevel_px_128=2.4)

    # Central Sovereign Fire Tongue + Inner Crimson Flame Core
    def draw_center_flame(d: ImageDraw.ImageDraw) -> None:
        c_f = cubic_bezier((64, 20), (80, 38), (79, 62), (64, 82)) + cubic_bezier((64, 82), (49, 62), (48, 38), (64, 20))
        d.polygon(sp(c_f), fill=255)

    m_center = mask_from_draw(draw_center_flame)
    rgb, a = stamp_emblem_layer(rgb, a, m_center, outline_hex="#360806", dark_hex="#7A5018", mid_hex="#EAC068", bright_hex="#FFF9DC", bevel_px_128=3.0)

    m_spark = mask_from_draw(
        lambda d: d.polygon(
            sp(cubic_bezier((64, 42), (71, 52), (70, 65), (64, 73)) + cubic_bezier((64, 73), (58, 65), (57, 52), (64, 42))),
            fill=255,
        )
    )
    sp_rgb, sp_a = shade_3d_bevel_layer(m_spark, "#6E1410", "#D93F36", "#FF8B7E", bevel_px_128=1.6, spec_strength=0.35)
    rgb, a = composite_over(rgb, a, sp_rgb, sp_a * a)
    return finalize_128(rgb, a)


def build_faction_u_minh() -> Image.Image:
    """U Minh = Smoky Silver-Slate `#94A3B8` (#CBD5E1 -> #7D8EA3 -> #222B3A) + Crescent Moon & Shadow Dagger."""
    rgb, a, _ = render_faction_seal_base("#202836", "#7E90A6", "#CBD5E1")

    # Crescent Moon Blade + Cold Shadow Star
    def draw_moon(d: ImageDraw.ImageDraw) -> None:
        outer_arc = cubic_bezier((77, 23), (46, 22), (25, 45), (28, 74)) + cubic_bezier((28, 74), (31, 96), (54, 107), (81, 99))[1:]
        inner_arc = cubic_bezier((81, 99), (58, 97), (43, 82), (45, 63))[1:] + cubic_bezier((45, 63), (46, 44), (60, 30), (77, 23))[1:]
        d.polygon(sp(outer_arc + inner_arc), fill=255)
        d.polygon(sp([(86, 71), (89.5, 79), (97, 82.5), (89.5, 86), (86, 94), (82.5, 86), (75, 82.5), (82.5, 79)]), fill=255)

    m_moon = mask_from_draw(draw_moon)
    rgb, a = stamp_emblem_layer(rgb, a, m_moon, outline_hex="#141A24", dark_hex="#694B1E", mid_hex="#DFB562", bright_hex="#FFF6D2", bevel_px_128=2.7)

    # Willow-Leaf Throwing Dagger (Liễu Diệp Phi Đao) crossing the crescent
    def draw_dagger(d: ImageDraw.ImageDraw) -> None:
        d.polygon(sp([(100, 26), (81, 60), (68, 47)]), fill=255)
        d.polygon(sp([(64, 41), (87, 64), (80, 67.5), (60.5, 48)]), fill=255)
        draw_thick_curve(d, [(72, 56), (60, 68)], 4.8)
        d.ellipse((s(50), s(66.5), s(62), s(78.5)), fill=255)

    m_dag = mask_from_draw(draw_dagger)
    m_hole = mask_from_draw(lambda d: d.ellipse((s(53.4), s(69.9), s(58.6), s(75.1)), fill=255))
    m_dag = np.clip(m_dag - m_hole, 0.0, 1.0)
    rgb, a = stamp_emblem_layer(rgb, a, m_dag, outline_hex="#121822", dark_hex="#6E4E1E", mid_hex="#E6BE6C", bright_hex="#FFF9DE", bevel_px_128=2.5)
    return finalize_128(rgb, a)


# ==============================================================================
# HIGH-CONTRAST BLACK SUIT ICONS (128x128 RGBA, >14:1 CONTRAST ON DARK BADGES)
# ==============================================================================

def render_black_suit_icon(core_mask: np.ndarray, inlay_mask: np.ndarray) -> Image.Image:
    """Render dark obsidian suit core with bold ~5.2px warm gold-ivory `#F5EBD6` outer bevel rim + dark drop-edge."""
    canvas_rgb = np.zeros((WORK_SIZE, WORK_SIZE, 3), dtype=np.float32)
    canvas_a = np.zeros((WORK_SIZE, WORK_SIZE), dtype=np.float32)

    # 1. Outer crisp dark obsidian drop-edge (dilate core by 6.8px) so icon also separates on light surfaces
    r_drop = int(round(6.8 * SS))
    y_g, x_g = np.ogrid[-r_drop : r_drop + 1, -r_drop : r_drop + 1]
    disk_drop = (x_g * x_g + y_g * y_g) <= (r_drop * r_drop)
    m_drop = ndimage.binary_dilation(core_mask >= 0.5, structure=disk_drop).astype(np.float32)
    m_drop = ndimage.gaussian_filter(m_drop, sigma=0.35 * SS)
    drop_col = np.broadcast_to(hex_rgb("#0A0705")[None, None, :], canvas_rgb.shape).copy()
    canvas_rgb, canvas_a = composite_over(canvas_rgb, canvas_a, drop_col, m_drop)

    # 2. Bold ~5.2px Warm Gold-Ivory `#F5EBD6` Sculpted Outer Rim (>= 2.5px -> >14:1 contrast on dark #0F0D0B badge!)
    r_ivory = int(round(5.2 * SS))
    y_i, x_i = np.ogrid[-r_ivory : r_ivory + 1, -r_ivory : r_ivory + 1]
    disk_ivory = (x_i * x_i + y_i * y_i) <= (r_ivory * r_ivory)
    m_ivory = ndimage.binary_dilation(core_mask >= 0.5, structure=disk_ivory).astype(np.float32)
    m_ivory = ndimage.gaussian_filter(m_ivory, sigma=0.30 * SS)
    rgb_ivory, a_ivory = shade_3d_bevel_layer(
        m_ivory,
        col_dark="#D8C39E",
        col_mid="#F5EBD6",
        col_bright="#FFFDF7",
        bevel_px_128=3.2,
        spec_strength=0.35,
    )
    canvas_rgb, canvas_a = composite_over(canvas_rgb, canvas_a, rgb_ivory, a_ivory)

    # 3. Crisp Faceted Dark Obsidian Suit Core (`#0E0A08 -> #241B14 -> #3B2D21`)
    rgb_core, a_core = shade_3d_bevel_layer(
        core_mask,
        col_dark="#0C0907",
        col_mid="#19130E",
        col_bright="#362A1F",
        bevel_px_128=5.5,
        spec_strength=0.28,
        rim_strength=0.12,
    )
    canvas_rgb, canvas_a = composite_over(canvas_rgb, canvas_a, rgb_core, a_core)

    # 4. Crisp Warm Gold-Ivory `#F5EBD6` Inner Sword / Plum Inlay
    rgb_inlay, a_inlay = shade_3d_bevel_layer(
        inlay_mask,
        col_dark="#CBB282",
        col_mid="#F5EBD6",
        col_bright="#FFFFFF",
        bevel_px_128=1.8,
        spec_strength=0.40,
    )
    canvas_rgb, canvas_a = composite_over(canvas_rgb, canvas_a, rgb_inlay, a_inlay * core_mask)

    return finalize_128(canvas_rgb, canvas_a)


def build_suit_spade() -> Image.Image:
    def draw_core(d: ImageDraw.ImageDraw) -> None:
        # Stem
        d.polygon(sp([(56, 80), (72, 80), (75, 101), (87, 112), (64, 116), (41, 112), (53, 101)]), fill=255)
        # Spade leaf
        leaf = (
            cubic_bezier((64, 13), (76, 30), (108, 52), (108, 74))
            + cubic_bezier((108, 74), (108, 89), (95, 98), (81, 95))[1:]
            + cubic_bezier((81, 95), (73, 93), (67.5, 88), (64, 81))[1:]
            + cubic_bezier((64, 81), (60.5, 88), (55, 93), (47, 95))[1:]
            + cubic_bezier((47, 95), (33, 98), (20, 89), (20, 74))[1:]
            + cubic_bezier((20, 74), (20, 52), (52, 30), (64, 13))[1:]
        )
        d.polygon(sp(leaf), fill=255)

    def draw_inlay(d: ImageDraw.ImageDraw) -> None:
        # Crisp bright ivory central sword spine + guard diamond so center also pops at 26x26px
        d.polygon(sp([(64, 24), (68.5, 62), (64, 74), (59.5, 62)]), fill=255)
        d.polygon(sp([(64, 73), (71.5, 81), (64, 89), (56.5, 81)]), fill=255)
        draw_thick_curve(d, [(50, 103), (64, 97), (78, 103)], 2.8)

    return render_black_suit_icon(mask_from_draw(draw_core), mask_from_draw(draw_inlay))


def build_suit_club() -> Image.Image:
    def draw_core(d: ImageDraw.ImageDraw) -> None:
        # Stem
        d.polygon(sp([(56, 79), (72, 79), (75, 101), (87, 112), (64, 116), (41, 112), (53, 101)]), fill=255)
        # 3 bold trefoil lobes + central bridge
        for cx, cy, r in ((64, 37, 23.5), (40, 71, 22.5), (88, 71, 22.5)):
            d.ellipse((s(cx - r), s(cy - r), s(cx + r), s(cy + r)), fill=255)
        d.ellipse((s(48), s(48), s(80), s(82)), fill=255)

    def draw_inlay(d: ImageDraw.ImageDraw) -> None:
        # Bold ivory 3-petal iron-plum inlay + central ring
        d.polygon(sp(cubic_bezier((64, 39), (69, 48), (69, 56), (64, 62)) + cubic_bezier((64, 62), (59, 56), (59, 48), (64, 39))), fill=255)
        d.polygon(sp(cubic_bezier((43, 73), (50, 66), (57, 64), (62, 65)) + cubic_bezier((62, 65), (59, 71), (52, 75), (43, 73))), fill=255)
        d.polygon(sp(cubic_bezier((85, 73), (76, 75), (69, 71), (66, 65)) + cubic_bezier((66, 65), (71, 64), (78, 66), (85, 73))), fill=255)
        d.ellipse((s(56.2), s(56.2), s(71.8), s(71.8)), fill=255)
        draw_thick_curve(d, [(50, 103), (64, 97), (78, 103)], 2.8)

    m_in = mask_from_draw(draw_inlay)
    m_bore = mask_from_draw(lambda d: d.ellipse((s(60.8), s(60.8), s(67.2), s(67.2)), fill=255))
    return render_black_suit_icon(mask_from_draw(draw_core), np.clip(m_in - m_bore, 0.0, 1.0))


def finalize_128(rgb: np.ndarray, a: np.ndarray) -> Image.Image:
    rgba = np.zeros((WORK_SIZE, WORK_SIZE, 4), dtype=np.uint8)
    rgba[:, :, :3] = np.clip(rgb * 255.0 + 0.5, 0, 255).astype(np.uint8)
    rgba[:, :, 3] = np.clip(a * 255.0 + 0.5, 0, 255).astype(np.uint8)
    hi = Image.fromarray(rgba, "RGBA")
    # Premultiplied Lanczos downsample prevents dark/light fringe on alpha borders!
    arr_f = np.array(hi, dtype=np.float32)
    alpha_f = arr_f[:, :, 3:4] / 255.0
    premult = np.concatenate([arr_f[:, :, :3] * alpha_f, arr_f[:, :, 3:4]], axis=2)
    premult_img = Image.fromarray(np.clip(premult + 0.5, 0, 255).astype(np.uint8), "RGBA")
    down = premult_img.resize((OUT_SIZE, OUT_SIZE), Image.Resampling.LANCZOS)
    d_arr = np.array(down, dtype=np.float32)
    d_a = d_arr[:, :, 3:4] / 255.0
    unpremult_rgb = np.where(d_a > 1e-3, d_arr[:, :, :3] / np.maximum(d_a, 1e-3), 0.0)
    out = np.zeros((OUT_SIZE, OUT_SIZE, 4), dtype=np.uint8)
    out[:, :, :3] = np.clip(unpremult_rgb + 0.5, 0, 255).astype(np.uint8)
    out[:, :, 3] = np.clip(d_arr[:, :, 3] + 0.5, 0, 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def main() -> None:
    U8_RENDERS_DIR.mkdir(parents=True, exist_ok=True)
    FIGMA_EXPORTS_DIR.mkdir(parents=True, exist_ok=True)

    thanh_van = build_faction_thanh_van()
    huyen_thiet = build_faction_huyen_thiet()
    xich_diem = build_faction_xich_diem()
    u_minh = build_faction_u_minh()
    spade = build_suit_spade()
    club = build_suit_club()

    outputs = {
        # 4 Choice A canonical names
        "faction_thanh_van.png": thanh_van,
        "faction_huyen_thiet.png": huyen_thiet,
        "faction_xich_diem.png": xich_diem,
        "faction_u_minh.png": u_minh,
        # Legacy aliases synchronized to Choice A SSOT
        "faction_thien_kiem.png": thanh_van,
        "faction_giang_nam.png": xich_diem,
        "faction_an_sat.png": u_minh,
        # High-contrast black suits
        "suit_spade.png": spade,
        "suit_club.png": club,
    }

    for fname, img in outputs.items():
        p1 = U8_RENDERS_DIR / fname
        p2 = FIGMA_EXPORTS_DIR / fname
        img.save(p1, "PNG")
        img.save(p2, "PNG")
        print(f"[U8 Factions & Suits] Saved -> {p1.name} ({img.size[0]}x{img.size[1]} {img.mode})")


if __name__ == "__main__":
    main()
