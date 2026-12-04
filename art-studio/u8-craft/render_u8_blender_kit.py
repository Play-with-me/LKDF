"""U8 High-Craft Blender 4.2 LTS PBR Asset Kit for Cửu Châu Ẩn Kiếm.

Reuses `studio_common.py` Unified Gate #4 Physical Lighting (`35° Top-Left` warm key `#FFD9A0`
+ cool rim `#4A6B82` + AgX studio reflection dome) to render:
1. `card_frame_9slice.png` (420x592 RGBA, strict 24px 9-slice border, corner clasps inside [3..21px],
   bright uniform Xuan silk-parchment `#DEC79C -> #CAB082` filling [24..396, 24..568]).
2. `seat_highlight_hollow_9slice.png` (512x320 RGBA, strict 48px 9-slice border, 100% transparent
   center `alpha == 0` inside [48..464, 48..272], sculpted glowing antique gold-amber rim + Ruyi
   corner accents inside [4..44px]).
3. `action_button_primary_9slice.png` (360x96 RGBA, border=24px: rich cinnabar lacquer `#8F221C`
   center + sculpted cast-bronze beveled border, 0 flat cream corners).
4. `button_secondary_ebony_9slice.png` (320x88 RGBA, border=24px: deep lacquered ebony `#181310`
   center + muted antique bronze `#8E6C37` beveled border).
5. `button_danger_9slice.png` (320x88 RGBA, border=24px: dark blood-iron `#4A1412` center +
   crimson-bronze beveled border).
6. `chip_plaque_9slice.png` (240x64 RGBA, border=14px: sleek obsidian `#14100D` plaque with fine
   3px antique bronze bevel inside [2..12px]).
7. `seal_referee_balance.png` (128x128 RGBA: matching octagonal cast-bronze HUD medallion with
   crisp traditional balance-scale / command-tally relief).
8. `table_board_25d.png` (1920x1080 RGB: rich dark ebony wood `#100C0A..#1A1410`, subtle recessed
   central battle-disc bronze inlay ring, warm `35° Top-Left` studio sheen, NO orange corner flares).
"""

from __future__ import annotations

import math
import sys
from pathlib import Path

import bmesh
import bpy

U1_SCRIPTS_DIR = Path(r"c:\Tam quốc sát\art-studio\u1-slice\blender\scripts")
if str(U1_SCRIPTS_DIR) not in sys.path:
    sys.path.insert(0, str(U1_SCRIPTS_DIR))

import render_hud_seals as hud_seals  # noqa: E402
import render_table_board as table_mod  # noqa: E402
import studio_common as sc  # noqa: E402

U8_RENDERS_DIR = Path(r"c:\Tam quốc sát\art-studio\u8-craft\renders")


def save_render(scene: bpy.types.Scene, filename: str, color_depth: str = "8") -> Path:
    U8_RENDERS_DIR.mkdir(parents=True, exist_ok=True)
    out_path = U8_RENDERS_DIR / filename
    scene.render.image_settings.color_depth = color_depth
    scene.render.filepath = str(out_path)
    bpy.ops.render.render(write_still=True)
    print(f"[U8 Blender] Rendered -> {out_path}")
    return out_path


# ==============================================================================
# CUSTOM CALIBRATED U8 PBR MATERIALS
# ==============================================================================

def create_xuan_parchment_u8_material(name: str = "XuanSilkParchmentU8") -> bpy.types.Material:
    """Bright warm Xuan silk-parchment (#DEC79C -> #CAB082) calibrated under AgX so meanVal >= 0.74."""
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.86
    bsdf.inputs["Specular IOR Level"].default_value = 0.08
    bsdf.inputs["Sheen Weight"].default_value = 0.18
    bsdf.inputs["Sheen Roughness"].default_value = 0.60
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    tex_coord = nt.nodes.new("ShaderNodeTexCoord")

    wave_h = nt.nodes.new("ShaderNodeTexWave")
    wave_h.wave_type = "BANDS"
    wave_h.bands_direction = "Y"
    wave_h.inputs["Scale"].default_value = 135.0
    wave_h.inputs["Distortion"].default_value = 0.45
    nt.links.new(tex_coord.outputs["Object"], wave_h.inputs["Vector"])

    wave_v = nt.nodes.new("ShaderNodeTexWave")
    wave_v.wave_type = "BANDS"
    wave_v.bands_direction = "X"
    wave_v.inputs["Scale"].default_value = 135.0
    wave_v.inputs["Distortion"].default_value = 0.45
    nt.links.new(tex_coord.outputs["Object"], wave_v.inputs["Vector"])

    weave_add = nt.nodes.new("ShaderNodeMath")
    weave_add.operation = "ADD"
    nt.links.new(wave_h.outputs["Fac"], weave_add.inputs[0])
    nt.links.new(wave_v.outputs["Fac"], weave_add.inputs[1])

    weave_half = nt.nodes.new("ShaderNodeMath")
    weave_half.operation = "MULTIPLY"
    weave_half.inputs[1].default_value = 0.5
    nt.links.new(weave_add.outputs["Value"], weave_half.inputs[0])

    # High-frequency tile-safe Xuan fiber variation
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 55.0
    noise.inputs["Detail"].default_value = 5.0
    noise.inputs["Roughness"].default_value = 0.55
    nt.links.new(tex_coord.outputs["Object"], noise.inputs["Vector"])

    mix_col = nt.nodes.new("ShaderNodeMix")
    mix_col.data_type = "RGBA"
    mix_col.inputs["A"].default_value = sc.hex_to_rgba("#D4BC8E")
    mix_col.inputs["B"].default_value = sc.hex_to_rgba("#EAD5AB")
    nt.links.new(noise.outputs["Fac"], mix_col.inputs["Factor"])
    nt.links.new(mix_col.outputs["Result"], bsdf.inputs["Base Color"])

    # Calibrated gentle warm paper bounce so AgX preserves bright #DEC79C -> #CAB082 parchment
    bsdf.inputs["Emission Color"].default_value = sc.hex_to_rgba("#DEC79C")
    bsdf.inputs["Emission Strength"].default_value = 0.24

    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.018
    bump.inputs["Distance"].default_value = 0.002
    nt.links.new(weave_half.outputs["Value"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def create_tinted_bronze_material(
    name: str,
    dark_hex: str,
    mid_hex: str,
    bright_hex: str,
    roughness_base: float = 0.27,
    emission_hex: str | None = None,
    emission_strength: float = 0.0,
) -> bpy.types.Material:
    """Custom alloy cast-bronze (antique gold, muted bronze #8E6C37, crimson-bronze, or glowing amber-gold)."""
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = 0.90
    bsdf.inputs["Anisotropic"].default_value = 0.22
    bsdf.inputs["Coat Weight"].default_value = 0.14
    bsdf.inputs["Coat Roughness"].default_value = 0.24
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    tex_coord = nt.nodes.new("ShaderNodeTexCoord")
    geom = nt.nodes.new("ShaderNodeNewGeometry")
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.samples = 16
    ao.inputs["Distance"].default_value = 0.14

    noise_fine = nt.nodes.new("ShaderNodeTexNoise")
    noise_fine.inputs["Scale"].default_value = 95.0
    noise_fine.inputs["Detail"].default_value = 7.0
    noise_fine.inputs["Roughness"].default_value = 0.62
    nt.links.new(tex_coord.outputs["Object"], noise_fine.inputs["Vector"])

    point_ramp = nt.nodes.new("ShaderNodeMapRange")
    point_ramp.inputs["From Min"].default_value = 0.45
    point_ramp.inputs["From Max"].default_value = 0.58
    nt.links.new(geom.outputs["Pointiness"], point_ramp.inputs["Value"])

    mix_factor = nt.nodes.new("ShaderNodeMath")
    mix_factor.operation = "MULTIPLY"
    nt.links.new(ao.outputs["AO"], mix_factor.inputs[0])
    nt.links.new(point_ramp.outputs["Result"], mix_factor.inputs[1])

    add_noise = nt.nodes.new("ShaderNodeMath")
    add_noise.operation = "MULTIPLY_ADD"
    add_noise.inputs[1].default_value = 0.16
    nt.links.new(noise_fine.outputs["Fac"], add_noise.inputs[0])
    nt.links.new(mix_factor.outputs["Value"], add_noise.inputs[2])

    col_ramp = nt.nodes.new("ShaderNodeValToRGB")
    cr = col_ramp.color_ramp
    cr.elements[0].position = 0.05
    cr.elements[0].color = sc.hex_to_rgba(dark_hex)
    cr.elements[1].position = 0.88
    cr.elements[1].color = sc.hex_to_rgba(bright_hex)
    e_mid = cr.elements.new(0.46)
    e_mid.color = sc.hex_to_rgba(mid_hex)
    nt.links.new(add_noise.outputs["Value"], col_ramp.inputs["Fac"])
    nt.links.new(col_ramp.outputs["Color"], bsdf.inputs["Base Color"])

    rough_map = nt.nodes.new("ShaderNodeMapRange")
    rough_map.inputs["From Min"].default_value = 0.0
    rough_map.inputs["From Max"].default_value = 1.0
    rough_map.inputs["To Min"].default_value = min(0.72, roughness_base + 0.20)
    rough_map.inputs["To Max"].default_value = max(0.13, roughness_base - 0.08)
    nt.links.new(add_noise.outputs["Value"], rough_map.inputs["Value"])
    nt.links.new(rough_map.outputs["Result"], bsdf.inputs["Roughness"])

    if emission_hex and emission_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = sc.hex_to_rgba(emission_hex)
        bsdf.inputs["Emission Strength"].default_value = emission_strength

    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.040
    bump.inputs["Distance"].default_value = 0.004
    nt.links.new(noise_fine.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def create_lacquer_button_center_material(
    name: str,
    color_a: str,
    color_b: str,
    emission_hex: str,
    emission_strength: float = 0.22,
    roughness: float = 0.46,
    coat_weight: float = 0.35,
) -> bpy.types.Material:
    """Rich urushi cinnabar / lacquered ebony / blood-iron / obsidian center field for 9-slice buttons."""
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = 0.04
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Specular IOR Level"].default_value = 0.24
    bsdf.inputs["Coat Weight"].default_value = coat_weight
    bsdf.inputs["Coat Roughness"].default_value = 0.22
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    tex_coord = nt.nodes.new("ShaderNodeTexCoord")
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 60.0
    noise.inputs["Detail"].default_value = 5.0
    nt.links.new(tex_coord.outputs["Object"], noise.inputs["Vector"])

    wave = nt.nodes.new("ShaderNodeTexWave")
    wave.wave_type = "BANDS"
    wave.bands_direction = "X"
    wave.inputs["Scale"].default_value = 85.0
    wave.inputs["Distortion"].default_value = 0.9
    nt.links.new(tex_coord.outputs["Object"], wave.inputs["Vector"])

    mix_col = nt.nodes.new("ShaderNodeMix")
    mix_col.data_type = "RGBA"
    mix_col.inputs["A"].default_value = sc.hex_to_rgba(color_a)
    mix_col.inputs["B"].default_value = sc.hex_to_rgba(color_b)
    nt.links.new(noise.outputs["Fac"], mix_col.inputs["Factor"])
    nt.links.new(mix_col.outputs["Result"], bsdf.inputs["Base Color"])

    bsdf.inputs["Emission Color"].default_value = sc.hex_to_rgba(emission_hex)
    bsdf.inputs["Emission Strength"].default_value = emission_strength

    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.016
    bump.inputs["Distance"].default_value = 0.002
    nt.links.new(wave.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


# ==============================================================================
# 1. CARD FRAME 9-SLICE (420x592 RGBA, STRICT 24PX BORDER)
# ==============================================================================

def add_compact_card_corners_24px(w_px: int, h_px: int, mat_bronze: bpy.types.Material) -> None:
    """Sculpted corner clasps, micro-Ruyi cusps & pearl rivets strictly inside [3.0px .. 20.8px] (< 24px!)."""
    hw = (w_px * 0.5) / sc.PPU
    hh = (h_px * 0.5) / sc.PPU

    # All coordinates (ux, uy) are pixel distances inward from canvas edge: strictly in [3.2 .. 20.4]!
    clasp_px = [
        (3.2, 6.2),
        (6.2, 3.2),
        (20.4, 3.2),
        (18.6, 8.8),
        (9.6, 9.6),
        (8.8, 18.6),
        (3.2, 20.4),
    ]

    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            tag = f"{'R' if sx > 0 else 'L'}{'T' if sy > 0 else 'B'}"
            bm = bmesh.new()
            v_bot = []
            v_top = []
            cx_avg = sum(p[0] for p in clasp_px) / len(clasp_px)
            cy_avg = sum(p[1] for p in clasp_px) / len(clasp_px)
            for ux, uy in clasp_px:
                wx = sx * (hw - ux / sc.PPU)
                wy = sy * (hh - uy / sc.PPU)
                v_bot.append(bm.verts.new((wx, wy, 0.070)))
                ux_in = ux + (cx_avg - ux) * 0.14
                uy_in = uy + (cy_avg - uy) * 0.14
                v_top.append(bm.verts.new((sx * (hw - ux_in / sc.PPU), sy * (hh - uy_in / sc.PPU), 0.132)))

            bm.faces.new(v_top if sx * sy < 0 else list(reversed(v_top)))
            n = len(clasp_px)
            for i in range(n):
                inext = (i + 1) % n
                bm.faces.new((v_bot[i], v_bot[inext], v_top[inext], v_top[i]))
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            mesh = bpy.data.meshes.new(f"U8CardClasp_{tag}")
            bm.to_mesh(mesh)
            bm.free()
            obj = bpy.data.objects.new(f"U8CardClasp_{tag}", mesh)
            obj.data.materials.append(mat_bronze)
            bpy.context.scene.collection.objects.link(obj)

            # Delicate Ruyi inner corner cusp strictly inside [9.5 .. 19.6] px (max radius 0.9px -> <= 20.5px!)
            cusp_px = [
                (9.8, 17.5, 0.118, 0.75),
                (13.2, 13.2, 0.134, 1.05),
                (18.4, 18.4, 0.138, 1.10),
                (13.2, 13.2, 0.134, 1.05),
                (17.5, 9.8, 0.118, 0.75),
            ]
            pts = [
                (sx * (hw - ux / sc.PPU), sy * (hh - uy / sc.PPU), z, r / sc.PPU)
                for ux, uy, z, r in cusp_px
            ]
            sc.add_tapered_curve(f"U8CardCusp_{tag}", pts, mat_bronze, resolution_u=14)

            # Corner bronze pearl rivet at (7.0px, 7.0px), radius 1.7px -> [5.3..8.7px]
            bpy.ops.mesh.primitive_uv_sphere_add(
                segments=24,
                ring_count=12,
                radius=1.7 / sc.PPU,
                location=(sx * (hw - 7.0 / sc.PPU), sy * (hh - 7.0 / sc.PPU), 0.138),
            )
            stud = bpy.context.active_object
            stud.name = f"U8CardPearl_{tag}"
            stud.scale = (1.0, 1.0, 0.55)
            stud.data.materials.append(mat_bronze)
            sc.finalize_smooth(stud)


def render_u8_card_frame_9slice() -> Path:
    """card_frame_9slice.png (420x592 RGBA, strict 24px 9-slice border)."""
    w_px, h_px = 420, 592
    scene = sc.init_scene(w_px, h_px, transparent=True, samples=80)

    mat_bronze = sc.create_antique_bronze_material("U8CardBronze", brightness=1.06, roughness_base=0.26)
    mat_ebony = sc.create_lacquered_ebony_material(
        "U8CardEbony",
        color_dark="#120D0A",
        color_grain="#2A1C13",
        roughness=0.28,
        coat_weight=0.44,
    )
    mat_xuan = create_xuan_parchment_u8_material("U8CardXuanParchment")

    # 2.0px clean outer transparent margin -> outer frame = 416 x 588 px (4.16 x 5.88 m)
    outer_w = (w_px - 4) / sc.PPU
    outer_h = (h_px - 4) / sc.PPU

    # Warm Xuan silk-parchment panel spanning [17..403, 17..575] px -> fills 100% of [24..396, 24..568]!
    xuan_panel = sc.create_flat_panel("U8CardXuanPanel", (w_px - 34) / sc.PPU, (h_px - 34) / sc.PPU, z=0.010)
    xuan_panel.data.materials.append(mat_xuan)

    # Outer bronze beveled rim: u = 0.000 .. 0.056 -> px 2.0 .. 7.6
    outer_rim_prof = [
        (0.000, 0.000),
        (0.016, 0.096),
        (0.042, 0.106),
        (0.058, 0.072),
    ]
    outer_rim = sc.create_mitered_rect_frame("U8CardOuterRim", outer_w, outer_h, outer_rim_prof, chamfer_corner=0.030)
    outer_rim.data.materials.append(mat_bronze)
    sc.finalize_smooth(outer_rim, split_miter_deg=28.0)

    # Dark lacquered ebony cove rail: u = 0.054 .. 0.150 -> px 7.4 .. 17.0
    ebony_prof = [
        (0.054, 0.070),
        (0.074, 0.092),
        (0.108, 0.096),
        (0.136, 0.082),
        (0.150, 0.058),
    ]
    ebony_rail = sc.create_mitered_rect_frame("U8CardEbonyRail", outer_w, outer_h, ebony_prof, chamfer_corner=0.030)
    ebony_rail.data.materials.append(mat_ebony)
    sc.finalize_smooth(ebony_rail, split_miter_deg=28.0)

    # Inner stepped antique bronze fillet: u = 0.146 .. 0.196 -> px 16.6 .. 21.6 (strictly < 24px!, crisp 90-deg miter)
    inner_rim_prof = [
        (0.146, 0.058),
        (0.162, 0.088),
        (0.180, 0.082),
        (0.196, 0.010),
    ]
    inner_rim = sc.create_mitered_rect_frame("U8CardInnerRim", outer_w, outer_h, inner_rim_prof, chamfer_corner=0.0)
    inner_rim.data.materials.append(mat_bronze)
    sc.finalize_smooth(inner_rim, split_miter_deg=28.0)

    add_compact_card_corners_24px(w_px, h_px, mat_bronze)
    return save_render(scene, "card_frame_9slice.png")


# ==============================================================================
# 2. SEAT HIGHLIGHT HOLLOW 9-SLICE (512x320 RGBA, STRICT 48PX BORDER, HOLLOW CENTER)
# ==============================================================================

def create_translucent_amber_aura_material(name: str = "AmberGlowSkirt") -> bpy.types.Material:
    """Soft emissive translucent gold-amber halo skirt confined inside [4..43px] border band."""
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    mix_sh = nt.nodes.new("ShaderNodeMixShader")
    transp = nt.nodes.new("ShaderNodeBsdfTransparent")
    emis = nt.nodes.new("ShaderNodeEmission")
    emis.inputs["Color"].default_value = sc.hex_to_rgba("#FFBE42")
    emis.inputs["Strength"].default_value = 1.85

    # Vertex color / UV V-driven soft falloff (we store alpha weight in UV.x!)
    uv_node = nt.nodes.new("ShaderNodeUVMap")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(uv_node.outputs["UV"], sep.inputs["Vector"])

    pow_node = nt.nodes.new("ShaderNodeMath")
    pow_node.operation = "POWER"
    pow_node.inputs[1].default_value = 1.8
    nt.links.new(sep.outputs["X"], pow_node.inputs[0])

    mult_node = nt.nodes.new("ShaderNodeMath")
    mult_node.operation = "MULTIPLY"
    mult_node.inputs[1].default_value = 0.52
    nt.links.new(pow_node.outputs["Value"], mult_node.inputs[0])

    nt.links.new(mult_node.outputs["Value"], mix_sh.inputs["Fac"])
    nt.links.new(transp.outputs["BSDF"], mix_sh.inputs[1])
    nt.links.new(emis.outputs["Emission"], mix_sh.inputs[2])
    nt.links.new(mix_sh.outputs["Shader"], out.inputs["Surface"])
    return mat


def add_mitered_uv_glow_skirt(
    name: str,
    outer_w: float,
    outer_h: float,
    u_start: float,
    u_end: float,
    alpha_start: float,
    alpha_end: float,
    chamfer: float,
    z: float,
    material: bpy.types.Material,
) -> bpy.types.Object:
    """Create a chamfered rectangular ring skirt with UV.x interpolated from alpha_start to alpha_end."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    hw, hh = outer_w * 0.5, outer_h * 0.5
    k = math.sqrt(2.0) - 1.0
    c = chamfer

    pts_fn = [
        lambda u: (-(hw - c - k * u), +(hh - u)),
        lambda u: (+(hw - c - k * u), +(hh - u)),
        lambda u: (+(hw - u), +(hh - c - k * u)),
        lambda u: (+(hw - u), -(hh - c - k * u)),
        lambda u: (+(hw - c - k * u), -(hh - u)),
        lambda u: (-(hw - c - k * u), -(hh - u)),
        lambda u: (-(hw - u), -(hh - c - k * u)),
        lambda u: (-(hw - u), +(hh - c - k * u)),
    ]

    steps = 6
    us = [u_start + (u_end - u_start) * (i / steps) for i in range(steps + 1)]
    ws = [alpha_start + (alpha_end - alpha_start) * (i / steps) for i in range(steps + 1)]

    rings = []
    for fn in pts_fn:
        rings.append([bm.verts.new((*fn(u), z)) for u in us])

    n_r = len(rings)
    for r_i in range(n_r):
        r_next = (r_i + 1) % n_r
        for s_i in range(steps):
            v1 = rings[r_i][s_i]
            v2 = rings[r_next][s_i]
            v3 = rings[r_next][s_i + 1]
            v4 = rings[r_i][s_i + 1]
            f = bm.faces.new((v1, v4, v3, v2))
            w_a, w_b = ws[s_i], ws[s_i + 1]
            f.loops[0][uv_layer].uv = (w_a, 0.0)
            f.loops[1][uv_layer].uv = (w_b, 0.0)
            f.loops[2][uv_layer].uv = (w_b, 1.0)
            f.loops[3][uv_layer].uv = (w_a, 1.0)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(material)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def render_u8_seat_highlight_hollow_9slice() -> Path:
    """seat_highlight_hollow_9slice.png (512x320 RGBA, border=48px, 100% hollow center [48..464, 48..272])."""
    w_px, h_px = 512, 320
    scene = sc.init_scene(w_px, h_px, transparent=True, samples=80)
    scene.render.filter_size = 1.20

    mat_gold_glow = create_tinted_bronze_material(
        "U8SeatHighlightGold",
        dark_hex="#6E470E",
        mid_hex="#E2A42E",
        bright_hex="#FFF0B8",
        roughness_base=0.20,
        emission_hex="#FFB938",
        emission_strength=0.42,
    )
    mat_aura = create_translucent_amber_aura_material("U8SeatAmberAura")

    # Outer glow starts at px 4.0 -> outer_w = 504px (5.04m), outer_h = 312px (3.12m)
    outer_w = (w_px - 8) / sc.PPU
    outer_h = (h_px - 8) / sc.PPU
    hw = (w_px * 0.5) / sc.PPU
    hh = (h_px * 0.5) / sc.PPU

    # 1. Soft outer aura skirt: u = 0.00 .. 0.065 -> px 4.0 .. 10.5
    add_mitered_uv_glow_skirt(
        "SeatHighlightOuterAura",
        outer_w,
        outer_h,
        u_start=0.000,
        u_end=0.065,
        alpha_start=0.0,
        alpha_end=1.0,
        chamfer=0.11,
        z=0.005,
        material=mat_aura,
    )

    # 2. Inner soft aura skirt: u = 0.235 .. 0.375 -> px 27.5 .. 41.5 (chamfer >= u_end*0.65 avoids corner cross; fades before px 46!)
    add_mitered_uv_glow_skirt(
        "SeatHighlightInnerAura",
        outer_w,
        outer_h,
        u_start=0.235,
        u_end=0.375,
        alpha_start=0.90,
        alpha_end=0.0,
        chamfer=0.25,
        z=0.005,
        material=mat_aura,
    )

    # 3. Sculpted 3D Imperial Gold-Amber double-ridge molding: u = 0.055 .. 0.245 -> px 9.5 .. 28.5
    rim_prof = [
        (0.055, 0.010),
        (0.082, 0.115),
        (0.125, 0.132),
        (0.150, 0.082),
        (0.175, 0.082),
        (0.198, 0.122),
        (0.222, 0.105),
        (0.245, 0.010),
    ]
    rim = sc.create_mitered_rect_frame("SeatHighlightGoldRim", outer_w, outer_h, rim_prof, chamfer_corner=0.11)
    rim.data.materials.append(mat_gold_glow)
    sc.finalize_smooth(rim, split_miter_deg=28.0)

    # 4. 4 Sculpted Ruyi corner brackets & pearl studs strictly inside [7.5 .. 42.5] px (< 44px!)
    bracket_px = [
        (7.5, 19.0),
        (19.0, 7.5),
        (42.0, 7.5),
        (39.5, 16.5),
        (22.5, 19.5),
        (19.5, 22.5),
        (16.5, 39.5),
        (7.5, 42.0),
    ]
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            tag = f"{'R' if sx > 0 else 'L'}{'T' if sy > 0 else 'B'}"
            bm = bmesh.new()
            vb, vt = [], []
            cx_a = sum(p[0] for p in bracket_px) / len(bracket_px)
            cy_a = sum(p[1] for p in bracket_px) / len(bracket_px)
            for ux, uy in bracket_px:
                vb.append(bm.verts.new((sx * (hw - ux / sc.PPU), sy * (hh - uy / sc.PPU), 0.085)))
                ux_i = ux + (cx_a - ux) * 0.12
                uy_i = uy + (cy_a - uy) * 0.12
                vt.append(bm.verts.new((sx * (hw - ux_i / sc.PPU), sy * (hh - uy_i / sc.PPU), 0.155)))
            bm.faces.new(vt if sx * sy < 0 else list(reversed(vt)))
            for i in range(len(bracket_px)):
                inext = (i + 1) % len(bracket_px)
                bm.faces.new((vb[i], vb[inext], vt[inext], vt[i]))
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            m = bpy.data.meshes.new(f"SeatHighlightCorner_{tag}")
            bm.to_mesh(m)
            bm.free()
            ob = bpy.data.objects.new(f"SeatHighlightCorner_{tag}", m)
            ob.data.materials.append(mat_gold_glow)
            bpy.context.scene.collection.objects.link(ob)

            # Ruyi diagonal cloud flourish inside [16..39] px (< 44px!)
            cusp_px = [
                (16.5, 31.0, 0.145, 1.3),
                (23.5, 23.5, 0.165, 2.0),
                (33.5, 33.5, 0.170, 2.1),
                (23.5, 23.5, 0.165, 2.0),
                (31.0, 16.5, 0.145, 1.3),
            ]
            pts = [
                (sx * (hw - ux / sc.PPU), sy * (hh - uy / sc.PPU), z, r / sc.PPU)
                for ux, uy, z, r in cusp_px
            ]
            sc.add_tapered_curve(f"SeatHighlightRuyi_{tag}", pts, mat_gold_glow, resolution_u=16)

            # Luminous gold corner pearl at (15.5px, 15.5px)
            bpy.ops.mesh.primitive_uv_sphere_add(
                segments=24,
                ring_count=12,
                radius=2.8 / sc.PPU,
                location=(sx * (hw - 15.5 / sc.PPU), sy * (hh - 15.5 / sc.PPU), 0.165),
            )
            stud = bpy.context.active_object
            stud.name = f"SeatHighlightStud_{tag}"
            stud.scale = (1.0, 1.0, 0.55)
            stud.data.materials.append(mat_gold_glow)
            sc.finalize_smooth(stud)

    return save_render(scene, "seat_highlight_hollow_9slice.png")


# ==============================================================================
# 3. 4-VARIANT CAST-BRONZE & LACQUERED-EBONY 9-SLICE BUTTONS / CHIPS
# ==============================================================================

def render_u8_button_variant(
    filename: str,
    w_px: int,
    h_px: int,
    border_px: int,
    center_mat_fn,
    rim_mat_fn,
    is_compact_chip: bool = False,
) -> Path:
    scene = sc.init_scene(w_px, h_px, transparent=True, samples=80)
    mat_center = center_mat_fn()
    mat_rim = rim_mat_fn()
    mat_groove = sc.create_dark_patina_recess_material(f"Groove_{filename}")

    margin_px = 2.0
    outer_w = (w_px - 2.0 * margin_px) / sc.PPU
    outer_h = (h_px - 2.0 * margin_px) / sc.PPU
    hw = (w_px * 0.5) / sc.PPU
    hh = (h_px * 0.5) / sc.PPU

    if is_compact_chip:
        # chip_plaque_9slice.png: 240x64, border=14px -> fine 3px-to-4px bevel strictly inside [2..12px]!
        chamfer = 5.5 / sc.PPU
        panel = sc.create_flat_panel(
            "ChipCenterPanel",
            (w_px - 14.0) / sc.PPU,
            (h_px - 14.0) / sc.PPU,
            z=0.012,
            chamfer=3.5 / sc.PPU,
        )
        panel.data.materials.append(mat_center)

        # Fine sculpted antique bronze bevel: u = 0.000 .. 0.092 -> px 2.0 .. 11.2 (strictly inside [2..12px]!)
        rim_prof = [
            (0.000, 0.000),
            (0.014, 0.075),
            (0.046, 0.082),
            (0.064, 0.048),
            (0.078, 0.062),
            (0.094, 0.012),
        ]
        rim = sc.create_mitered_rect_frame("ChipBronzeRim", outer_w, outer_h, rim_prof, chamfer_corner=chamfer)
        rim.data.materials.append(mat_rim)
        sc.finalize_smooth(rim, split_miter_deg=28.0)

        # Micro corner studs at (6.8px, 6.8px), radius 1.3px -> [5.5..8.1px] <= 12px!
        for sx in (-1.0, 1.0):
            for sy in (-1.0, 1.0):
                bpy.ops.mesh.primitive_uv_sphere_add(
                    segments=20,
                    ring_count=10,
                    radius=1.35 / sc.PPU,
                    location=(sx * (hw - 6.8 / sc.PPU), sy * (hh - 6.8 / sc.PPU), 0.086),
                )
                stud = bpy.context.active_object
                stud.scale = (1.0, 1.0, 0.52)
                stud.data.materials.append(mat_rim)
                sc.finalize_smooth(stud)
    else:
        # Primary (360x96) / Secondary (320x88) / Danger (320x88), border = 24px
        # All chamfers, rails, and corner brackets strictly inside [2.0 .. 21.5px] (< 24px)!
        chamfer = 8.0 / sc.PPU
        panel = sc.create_flat_panel(
            "BtnCenterPanel",
            (w_px - 24.0) / sc.PPU,
            (h_px - 24.0) / sc.PPU,
            z=0.015,
            chamfer=4.5 / sc.PPU,
        )
        panel.data.materials.append(mat_center)

        # Outer sculpted cast-bronze beveled border: u = 0.000 .. 0.095 -> px 2.0 .. 11.5
        outer_prof = [
            (0.000, 0.000),
            (0.020, 0.096),
            (0.062, 0.108),
            (0.095, 0.042),
        ]
        outer_rim = sc.create_mitered_rect_frame("BtnOuterBronze", outer_w, outer_h, outer_prof, chamfer_corner=chamfer)
        outer_rim.data.materials.append(mat_rim)
        sc.finalize_smooth(outer_rim, split_miter_deg=28.0)

        # Recessed patina channel: u = 0.092 .. 0.122 -> px 11.2 .. 14.2 (clean miter under corner clasps)
        groove_prof = [
            (0.092, 0.042),
            (0.107, 0.032),
            (0.122, 0.042),
        ]
        groove = sc.create_mitered_rect_frame("BtnPatinaGroove", outer_w, outer_h, groove_prof, chamfer_corner=0.0)
        groove.data.materials.append(mat_groove)

        # Inner bronze pinstripe fillet: u = 0.120 .. 0.158 -> px 14.0 .. 17.8 (< 24px!, crisp 90-deg miter = 0 corner cross!)
        inner_prof = [
            (0.120, 0.042),
            (0.135, 0.078),
            (0.148, 0.074),
            (0.162, 0.015),
        ]
        inner_rim = sc.create_mitered_rect_frame("BtnInnerFillet", outer_w, outer_h, inner_prof, chamfer_corner=0.0)
        inner_rim.data.materials.append(mat_rim)
        sc.finalize_smooth(inner_rim, split_miter_deg=28.0)

        # Sculpted 3D cast-bronze corner armor clasps & rivets strictly inside [3.0 .. 21.2px] (< 24px!), NO cream corners!
        clasp_px = [
            (2.8, 10.2),
            (10.2, 2.8),
            (21.2, 2.8),
            (19.5, 9.2),
            (11.2, 11.2),
            (9.2, 19.5),
            (2.8, 21.2),
        ]
        for sx in (-1.0, 1.0):
            for sy in (-1.0, 1.0):
                tag = f"{'R' if sx > 0 else 'L'}{'T' if sy > 0 else 'B'}"
                bm = bmesh.new()
                vb, vt = [], []
                cx_a = sum(p[0] for p in clasp_px) / len(clasp_px)
                cy_a = sum(p[1] for p in clasp_px) / len(clasp_px)
                for ux, uy in clasp_px:
                    vb.append(bm.verts.new((sx * (hw - ux / sc.PPU), sy * (hh - uy / sc.PPU), 0.075)))
                    ux_i = ux + (cx_a - ux) * 0.14
                    uy_i = uy + (cy_a - uy) * 0.14
                    vt.append(bm.verts.new((sx * (hw - ux_i / sc.PPU), sy * (hh - uy_i / sc.PPU), 0.132)))
                bm.faces.new(vt if sx * sy < 0 else list(reversed(vt)))
                for i in range(len(clasp_px)):
                    inext = (i + 1) % len(clasp_px)
                    bm.faces.new((vb[i], vb[inext], vt[inext], vt[i]))
                bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
                m = bpy.data.meshes.new(f"BtnCornerClasp_{tag}")
                bm.to_mesh(m)
                bm.free()
                ob = bpy.data.objects.new(f"BtnCornerClasp_{tag}", m)
                ob.data.materials.append(mat_rim)
                bpy.context.scene.collection.objects.link(ob)

                bpy.ops.mesh.primitive_uv_sphere_add(
                    segments=22,
                    ring_count=12,
                    radius=1.8 / sc.PPU,
                    location=(sx * (hw - 9.8 / sc.PPU), sy * (hh - 9.8 / sc.PPU), 0.138),
                )
                rivet = bpy.context.active_object
                rivet.scale = (1.0, 1.0, 0.52)
                rivet.data.materials.append(mat_rim)
                sc.finalize_smooth(rivet)

    _ = border_px
    return save_render(scene, filename)


def render_all_u8_buttons() -> list[Path]:
    out = []
    # 1. Primary Cinnabar (#8F221C) + Sculpted Antique Cast-Bronze
    out.append(
        render_u8_button_variant(
            "action_button_primary_9slice.png",
            360,
            96,
            24,
            center_mat_fn=lambda: create_lacquer_button_center_material(
                "BtnCinnabarCenter",
                color_a="#7E1C17",
                color_b="#A12821",
                emission_hex="#8F221C",
                emission_strength=0.26,
                roughness=0.40,
                coat_weight=0.42,
            ),
            rim_mat_fn=lambda: sc.create_antique_bronze_material("BtnPrimaryBronze", brightness=1.08, roughness_base=0.25),
        )
    )
    # 2. Secondary Deep Lacquered Ebony (#181310) + Muted Antique Bronze (#8E6C37)
    out.append(
        render_u8_button_variant(
            "button_secondary_ebony_9slice.png",
            320,
            88,
            24,
            center_mat_fn=lambda: create_lacquer_button_center_material(
                "BtnEbonyCenter",
                color_a="#15100D",
                color_b="#1E1814",
                emission_hex="#181310",
                emission_strength=0.22,
                roughness=0.52,
                coat_weight=0.28,
            ),
            rim_mat_fn=lambda: create_tinted_bronze_material(
                "BtnMutedBronze",
                dark_hex="#261B0D",
                mid_hex="#8E6C37",
                bright_hex="#C9A362",
                roughness_base=0.31,
            ),
        )
    )
    # 3. Danger Dark Blood-Iron (#4A1412) + Crimson-Bronze
    out.append(
        render_u8_button_variant(
            "button_danger_9slice.png",
            320,
            88,
            24,
            center_mat_fn=lambda: create_lacquer_button_center_material(
                "BtnBloodIronCenter",
                color_a="#3E100E",
                color_b="#571816",
                emission_hex="#4A1412",
                emission_strength=0.24,
                roughness=0.46,
                coat_weight=0.34,
            ),
            rim_mat_fn=lambda: create_tinted_bronze_material(
                "BtnCrimsonBronze",
                dark_hex="#2D0D0B",
                mid_hex="#9A4834",
                bright_hex="#DF9666",
                roughness_base=0.28,
            ),
        )
    )
    # 4. Chip Plaque Sleek Obsidian (#14100D) + Fine 3px Antique Bronze Bevel
    out.append(
        render_u8_button_variant(
            "chip_plaque_9slice.png",
            240,
            64,
            14,
            center_mat_fn=lambda: create_lacquer_button_center_material(
                "ChipObsidianCenter",
                color_a="#120E0B",
                color_b="#17120F",
                emission_hex="#14100D",
                emission_strength=0.22,
                roughness=0.58,
                coat_weight=0.22,
            ),
            rim_mat_fn=lambda: sc.create_antique_bronze_material("ChipFineBronze", brightness=1.02, roughness_base=0.27),
            is_compact_chip=True,
        )
    )
    return out


# ==============================================================================
# 4. SEAL REFEREE BALANCE (128x128 RGBA, MATCHING HUD SEALS)
# ==============================================================================

def build_crescent_pan(
    name: str,
    cx: float,
    cy: float,
    w: float,
    h: float,
    z_bot: float,
    z_top: float,
    material: bpy.types.Material,
) -> None:
    """Bold cast-bronze scale pan (wide shallow trapezoidal boat bowl) readable at 48x48px."""
    bm = bmesh.new()
    hw = w * 0.5
    pts_outer = [
        (cx - hw, cy + h * 0.48),
        (cx + hw, cy + h * 0.48),
        (cx + hw * 0.72, cy - h * 0.52),
        (cx - hw * 0.72, cy - h * 0.52),
    ]
    vb = [bm.verts.new((px, py, z_bot)) for px, py in pts_outer]
    vt = [
        bm.verts.new((cx + (px - cx) * 0.84, cy + (py - cy) * 0.78, z_top))
        for px, py in pts_outer
    ]
    bm.faces.new(list(reversed(vt)))
    for i in range(4):
        inext = (i + 1) % 4
        bm.faces.new((vb[i], vt[i], vt[inext], vb[inext]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m = bpy.data.meshes.new(name)
    bm.to_mesh(m)
    bm.free()
    ob = bpy.data.objects.new(name, m)
    ob.data.materials.append(material)
    bpy.context.scene.collection.objects.link(ob)


def build_referee_balance_relief(mat_emblem: bpy.types.Material, mat_dark: bpy.types.Material) -> None:
    """Traditional Imperial Command-Tally & Balance Scale relief on octagonal dark patina field."""
    # 1. Stepped bronze pedestal base at bottom
    hud_seals.build_beveled_box(
        "RefScaleBaseLower",
        cx=0.0,
        cy=-0.285,
        w=0.38,
        h=0.075,
        z_bot=0.045,
        z_top=0.178,
        bevel_xy=0.016,
        material=mat_emblem,
    )
    hud_seals.build_beveled_box(
        "RefScaleBaseUpper",
        cx=0.0,
        cy=-0.225,
        w=0.24,
        h=0.055,
        z_bot=0.045,
        z_top=0.182,
        bevel_xy=0.012,
        material=mat_emblem,
    )

    # 2. Central upright command-tally post
    hud_seals.build_beveled_box(
        "RefScalePillar",
        cx=0.0,
        cy=0.015,
        w=0.088,
        h=0.46,
        z_bot=0.045,
        z_top=0.184,
        bevel_xy=0.016,
        material=mat_emblem,
    )

    # 3. Horizontal balance beam across top
    hud_seals.build_beveled_box(
        "RefScaleBeam",
        cx=0.0,
        cy=0.175,
        w=0.66,
        h=0.072,
        z_bot=0.045,
        z_top=0.188,
        bevel_xy=0.016,
        material=mat_emblem,
    )

    # Flared dragon-cloud beam end caps
    for sx in (-1.0, 1.0):
        bpy.ops.mesh.primitive_uv_sphere_add(
            segments=24,
            ring_count=12,
            radius=0.046,
            location=(sx * 0.325, 0.175, 0.182),
        )
        cap = bpy.context.active_object
        cap.scale = (1.0, 1.0, 0.55)
        cap.data.materials.append(mat_emblem)
        sc.finalize_smooth(cap)

    # 4. Top diamond command finial + central fulcrum ring with dark bore
    bm_d = bmesh.new()
    d_pts = [(0.0, 0.345), (0.072, 0.270), (0.0, 0.205), (-0.072, 0.270)]
    vb = [bm_d.verts.new((px, py, 0.045)) for px, py in d_pts]
    vt = [bm_d.verts.new((px * 0.72, 0.275 + (py - 0.275) * 0.72, 0.192)) for px, py in d_pts]
    bm_d.faces.new(list(reversed(vt)))
    for i in range(4):
        inext = (i + 1) % 4
        bm_d.faces.new((vb[i], vt[i], vt[inext], vb[inext]))
    bmesh.ops.recalc_face_normals(bm_d, faces=bm_d.faces)
    md = bpy.data.meshes.new("RefScaleCrown")
    bm_d.to_mesh(md)
    bm_d.free()
    od = bpy.data.objects.new("RefScaleCrown", md)
    od.data.materials.append(mat_emblem)
    bpy.context.scene.collection.objects.link(od)

    bpy.ops.mesh.primitive_cylinder_add(
        vertices=36,
        radius=0.078,
        depth=0.148,
        location=(0.0, 0.175, 0.120),
    )
    hub = bpy.context.active_object
    hub.data.materials.append(mat_emblem)
    sc.finalize_smooth(hub)

    bpy.ops.mesh.primitive_cylinder_add(
        vertices=28,
        radius=0.032,
        depth=0.040,
        location=(0.0, 0.175, 0.182),
    )
    bore = bpy.context.active_object
    bore.data.materials.append(mat_dark)

    # 5. Twin suspended scale pans + bold V-hangers on Left & Right
    for sx, tag in ((-1.0, "L"), (1.0, "R")):
        px_c = sx * 0.245
        py_pan = -0.075
        # Twin suspension rods from beam end (px_c, 0.155) to pan rim (px_c ± 0.085, -0.045)
        for dx_pan in (-0.078, 0.078):
            pts = [
                (px_c, 0.155, 0.145, 0.022),
                (px_c + dx_pan * 0.55, 0.055, 0.148, 0.022),
                (px_c + dx_pan, -0.045, 0.150, 0.022),
            ]
            sc.add_tapered_curve(f"RefHanger_{tag}_{dx_pan:+.2f}", pts, mat_emblem, resolution_u=10)

        build_crescent_pan(
            f"RefScalePan_{tag}",
            cx=px_c,
            cy=py_pan,
            w=0.235,
            h=0.095,
            z_bot=0.045,
            z_top=0.186,
            material=mat_emblem,
        )


def render_u8_seal_referee_balance() -> Path:
    scene = sc.init_scene(128, 128, transparent=True, samples=96)
    mat_bronze_rim = sc.create_antique_bronze_material("SealOuterBronze", brightness=0.95, roughness_base=0.30)
    mat_bronze_emblem = sc.create_antique_bronze_material(
        "SealPolishedEmblem",
        brightness=1.24,
        roughness_base=0.21,
        patina_strength=0.34,
    )
    mat_dark_plate = sc.create_dark_patina_recess_material("SealDarkOxidizedPlate")

    hud_seals.build_octagonal_seal_base(mat_bronze_rim, mat_dark_plate)
    build_referee_balance_relief(mat_bronze_emblem, mat_dark_plate)
    return save_render(scene, "seal_referee_balance.png")


# ==============================================================================
# 5. TABLE BOARD 2.5D (1920x1080 RGB, NO ORANGE CORNER FLARES!)
# ==============================================================================

def create_dark_ebony_playfield_material() -> bpy.types.Material:
    """Rich dark ebony war-table wood (#100C0A .. #1A1410) with subtle warm 35° Top-Left studio sheen."""
    mat = bpy.data.materials.new(name="EbonyWarTablePlayfield")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = 0.02
    bsdf.inputs["Roughness"].default_value = 0.54
    bsdf.inputs["Specular IOR Level"].default_value = 0.22
    bsdf.inputs["Coat Weight"].default_value = 0.16
    bsdf.inputs["Coat Roughness"].default_value = 0.34
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    tex_coord = nt.nodes.new("ShaderNodeTexCoord")
    mapping = nt.nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = (1.4, 9.5, 2.0)
    nt.links.new(tex_coord.outputs["Object"], mapping.inputs["Vector"])

    wave = nt.nodes.new("ShaderNodeTexWave")
    wave.wave_type = "BANDS"
    wave.bands_direction = "Y"
    wave.inputs["Scale"].default_value = 2.8
    wave.inputs["Distortion"].default_value = 3.8
    wave.inputs["Detail"].default_value = 6.0
    nt.links.new(mapping.outputs["Vector"], wave.inputs["Vector"])

    noise_macro = nt.nodes.new("ShaderNodeTexNoise")
    noise_macro.inputs["Scale"].default_value = 1.8
    noise_macro.inputs["Detail"].default_value = 5.0
    nt.links.new(tex_coord.outputs["Object"], noise_macro.inputs["Vector"])

    mix_fac = nt.nodes.new("ShaderNodeMath")
    mix_fac.operation = "MULTIPLY_ADD"
    mix_fac.inputs[1].default_value = 0.55
    nt.links.new(wave.outputs["Fac"], mix_fac.inputs[0])
    nt.links.new(noise_macro.outputs["Fac"], mix_fac.inputs[2])

    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.18
    ramp.color_ramp.elements[0].color = sc.hex_to_rgba("#100C0A")
    ramp.color_ramp.elements[1].position = 0.92
    ramp.color_ramp.elements[1].color = sc.hex_to_rgba("#1C1510")
    nt.links.new(mix_fac.outputs["Value"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])

    # Gentle calibrated floor so AgX preserves deep warm ebony #100C0A..#1A1410
    bsdf.inputs["Emission Color"].default_value = sc.hex_to_rgba("#120E0B")
    bsdf.inputs["Emission Strength"].default_value = 0.19

    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.028
    bump.inputs["Distance"].default_value = 0.004
    nt.links.new(wave.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def build_clean_ebony_table_perimeter(mat_ebony: bpy.types.Material, mat_bronze: bpy.types.Material) -> None:
    """Clean carved dark ebony outer war-table frame + flush low-key bronze corner clasps (0 orange flares!)."""
    w, h = 19.20, 10.80

    ebony_profile = [
        (0.00, 0.22),
        (0.14, 0.24),
        (0.46, 0.22),
        (0.56, 0.12),
        (0.66, 0.03),
        (0.72, 0.00),
    ]
    border = sc.create_mitered_rect_frame("TableCleanEbonyRail", w + 0.16, h + 0.16, ebony_profile, chamfer_corner=0.0)
    border.data.materials.append(mat_ebony)
    sc.finalize_smooth(border, split_miter_deg=28.0)

    bronze_trim_profile = [
        (0.53, 0.125),
        (0.555, 0.148),
        (0.590, 0.144),
        (0.612, 0.105),
    ]
    trim = sc.create_mitered_rect_frame("TableCleanBronzeInlay", w + 0.16, h + 0.16, bronze_trim_profile, chamfer_corner=0.0)
    trim.data.materials.append(mat_bronze)
    sc.finalize_smooth(trim, split_miter_deg=28.0)

    # Subtle flush corner L-brackets in muted dark bronze (NO braziers, NO orange point lights!)
    hw, hh = w * 0.5, h * 0.5
    clasp_m = [
        (0.04, 0.04),
        (1.05, 0.04),
        (0.95, 0.34),
        (0.36, 0.36),
        (0.34, 0.95),
        (0.04, 1.05),
    ]
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            tag = f"{'R' if sx > 0 else 'L'}{'T' if sy > 0 else 'B'}"
            bm = bmesh.new()
            vb = [bm.verts.new((sx * (hw - ux), sy * (hh - uy), 0.225)) for ux, uy in clasp_m]
            vt = [bm.verts.new((sx * (hw - (ux + 0.015)), sy * (hh - (uy + 0.015)), 0.255)) for ux, uy in clasp_m]
            bm.faces.new(vt if sx * sy > 0 else list(reversed(vt)))
            for i in range(len(clasp_m)):
                inext = (i + 1) % len(clasp_m)
                bm.faces.new((vb[i], vb[inext], vt[inext], vt[i]))
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            m = bpy.data.meshes.new(f"TableFlushCorner_{tag}")
            bm.to_mesh(m)
            bm.free()
            ob = bpy.data.objects.new(f"TableFlushCorner_{tag}", m)
            ob.data.materials.append(mat_bronze)
            bpy.context.scene.collection.objects.link(ob)


def render_u8_table_board_25d() -> Path:
    scene = sc.init_scene(1920, 1080, transparent=False, samples=64)
    for obj in scene.objects:
        if obj.type == "LIGHT" and "KeyLight" in obj.name:
            obj.data.energy = 1.95
        elif obj.type == "LIGHT" and "KeySoftSpec" in obj.name:
            obj.data.energy = 0.85
        elif obj.type == "LIGHT" and "RimLight" in obj.name:
            obj.data.energy = 0.72
    scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.46

    mat_playfield = create_dark_ebony_playfield_material()
    mat_ebony_rail = sc.create_lacquered_ebony_material(
        "TableCarvedEbonyU8",
        color_dark="#100C0A",
        color_grain="#221812",
        roughness=0.38,
        coat_weight=0.32,
    )
    mat_bronze_subtle = sc.create_antique_bronze_material(
        "TableEngravedBronzeU8",
        brightness=0.52,
        roughness_base=0.38,
        patina_strength=0.78,
    )
    mat_bronze_rail = sc.create_antique_bronze_material(
        "TableRailBronzeU8",
        brightness=0.62,
        roughness_base=0.35,
        patina_strength=0.70,
    )
    mat_recess = sc.create_dark_patina_recess_material("TableTrenchDarkU8")

    board = sc.create_flat_panel("EbonyPlayfieldU8", 19.40, 11.00, z=0.0)
    board.data.materials.append(mat_playfield)

    table_mod.build_table_medallion(mat_bronze_subtle, mat_recess)
    build_clean_ebony_table_perimeter(mat_ebony_rail, mat_bronze_rail)
    return save_render(scene, "table_board_25d.png")


def main() -> None:
    only_frames = "--frames-only" in sys.argv
    render_u8_card_frame_9slice()
    render_u8_seat_highlight_hollow_9slice()
    render_all_u8_buttons()
    if not only_frames:
        render_u8_seal_referee_balance()
        render_u8_table_board_25d()
    print("[U8 Blender] PBR ASSETS RENDERED SUCCESSFULLY.")


if __name__ == "__main__":
    main()
