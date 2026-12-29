"""Nehru Garden (town park) + Auto Rickshaw Stand for the Indian town map."""
import math
import random
from town_lib import add_marker, add_light
from town_parts import (tree, shrub, potted_plant, planter_box, bench, dustbin, streetlight,
                        gate_pillar, awning, railing)
from town_vehicle import auto_rickshaw, car
from town_facade import face_box, sign_box

PARK = (-72.0, -34.0, -62.0, -32.0)
PARK_C = (-54.0, -47.0)


# ===========================================================================
# PARK HELPERS
# ===========================================================================
def _gate_pillar(B, ch, x, y, h=3.2, s=0.62, z=0.0, mat="plaster_cream"):
    B.box(ch, "brick_red", (x, y, z + 0.25), (s + 0.08, s + 0.08, 0.50), tile=2.0)
    B.box(ch, mat, (x, y, z + 0.50 + (h - 0.50) / 2), (s, s, h - 0.50), tile=2.5)
    B.box(ch, "concrete", (x, y, z + h + 0.07), (s + 0.18, s + 0.18, 0.14))
    B.box(ch, "gold", (x, y, z + h + 0.15), (s + 0.04, s + 0.04, 0.05))
    B.tube(ch, "metal_dark", (x, y, z + h + 0.16), (x, y, z + h + 0.40), 0.08, 0.16, sides=8)
    B.sphere(ch, "emit_warm", (x, y, z + h + 0.55), 0.19, segs=10, rings=6)


def _fence_seg(B, ch, x0, y0, x1, y1, z=0.0):
    """Low brick wall + iron railing, axis aligned."""
    if abs(x1 - x0) < 1e-3:  # along Y
        cy = (y0 + y1) / 2.0
        L = abs(y1 - y0)
        if L < 0.3:
            return
        B.box(ch, "brick_red", (x0, cy, z + 0.31), (0.26, L, 0.62), tile=2.0)
        B.box(ch, "concrete", (x0, cy, z + 0.665), (0.40, L + 0.04, 0.09))
    else:
        cx = (x0 + x1) / 2.0
        L = abs(x1 - x0)
        if L < 0.3:
            return
        B.box(ch, "brick_red", (cx, y0, z + 0.31), (L, 0.26, 0.62), tile=2.0)
        B.box(ch, "concrete", (cx, y0, z + 0.665), (L + 0.04, 0.40, 0.09))
    if L > 0.9:
        railing(B, ch, (x0, y0), (x1, y1), z=z + 0.70, h=0.72, spacing=0.95, mat="metal_dark", post_r=0.032)


def _park_lamp(B, ch, x, y, z=0.13, name=None, h=3.6):
    B.cyl(ch, "concrete", (x, y, z), 0.22, 0.26, sides=10)
    B.tube(ch, "metal_dark", (x, y, z + 0.24), (x, y, z + 0.55), 0.13, 0.10, sides=10)
    B.tube(ch, "metal_dark", (x, y, z + 0.55), (x, y, z + h), 0.075, 0.05, sides=8)
    B.tube(ch, "metal_dark", (x, y, z + h - 0.06), (x, y, z + h + 0.08), 0.09, 0.22, sides=10)
    B.sphere(ch, "emit_warm", (x, y, z + h + 0.26), 0.23, segs=10, rings=6)
    B.tube(ch, "metal_dark", (x, y, z + h + 0.45), (x, y, z + h + 0.58), 0.10, 0.03, sides=8)
    if name:
        add_marker(f"LIGHT_{name}", (x, y, z + h + 0.2), col_name="12_LightPositions", size=0.3, display="SPHERE")


def _fountain(B, ch, cx, cy, z=0.16):
    # stepped plinth
    B.cyl(ch, "concrete", (cx, cy, z), 3.35, 0.10, sides=28, tile=2.0)
    B.cyl(ch, "concrete", (cx, cy, z + 0.10), 3.05, 0.10, sides=28, tile=2.0)
    zb = z + 0.20
    # outer basin wall
    B.cyl(ch, "stone_cladding", (cx, cy, zb), 2.55, 0.62, sides=28, tile=2.0)
    B.cyl(ch, "concrete", (cx, cy, zb + 0.62), 2.72, 0.11, sides=28, tile=2.0)
    # pool water surface
    B.cyl(ch, "water", (cx, cy, zb + 0.44), 2.40, 0.05, sides=28, tile=3.0)
    # blue mosaic inner ring hint
    B.cyl(ch, "tile_bath_blue", (cx, cy, zb + 0.495), 2.42, 0.03, sides=28, tile=1.5)
    B.cyl(ch, "water", (cx, cy, zb + 0.48), 2.26, 0.075, sides=28, tile=3.0)
    # central pedestal + upper bowl
    B.cyl(ch, "stone_cladding", (cx, cy, zb + 0.40), 0.72, 0.22, sides=18, tile=1.5)
    B.cyl(ch, "stone_cladding", (cx, cy, zb + 0.62), 0.44, 1.05, sides=16, tile=1.5)
    B.cyl(ch, "concrete", (cx, cy, zb + 1.67), 1.28, 0.16, sides=22, tile=2.0)
    B.cyl(ch, "tile_bath_blue", (cx, cy, zb + 1.84), 1.14, 0.05, sides=22, tile=1.5)
    B.cyl(ch, "water", (cx, cy, zb + 1.86), 1.05, 0.045, sides=22, tile=3.0)
    # upper stem + finial
    B.cyl(ch, "stone_cladding", (cx, cy, zb + 1.87), 0.26, 0.60, sides=14, tile=1.2)
    B.cyl(ch, "concrete", (cx, cy, zb + 2.47), 0.42, 0.12, sides=14)
    B.sphere(ch, "gold", (cx, cy, zb + 2.74), 0.17, segs=10, rings=6)
    # crown jet
    B.tube(ch, "glass_blue", (cx, cy, zb + 2.62), (cx, cy, zb + 3.05), 0.07, 0.025, sides=8, caps=True)
    B.sphere(ch, "water_plain", (cx, cy, zb + 3.10), 0.11, segs=8, rings=5)
    # side jets falling from upper bowl into pool
    for k in range(10):
        a = k * math.tau / 10 + 0.2
        ca, sa = math.cos(a), math.sin(a)
        p0 = (cx + ca * 1.22, cy + sa * 1.22, zb + 1.86)
        p1 = (cx + ca * 1.62, cy + sa * 1.62, zb + 1.80)
        p2 = (cx + ca * 1.95, cy + sa * 1.95, zb + 1.15)
        p3 = (cx + ca * 2.32, cy + sa * 2.32, zb + 0.56)
        for (qa, qb, r) in ((p0, p1, 0.035), (p1, p2, 0.03), (p2, p3, 0.026)):
            B.tube(ch, "glass_blue", qa, qb, r, sides=6, caps=False)
    # small centre jets in pool
    for k in range(8):
        a = k * math.tau / 8
        ca, sa = math.cos(a), math.sin(a)
        p0 = (cx + ca * 1.0, cy + sa * 1.0, zb + 0.49)
        p1 = (cx + ca * 1.08, cy + sa * 1.08, zb + 0.82)
        p2 = (cx + ca * 1.25, cy + sa * 1.25, zb + 0.52)
        B.tube(ch, "glass_blue", p0, p1, 0.022, sides=6, caps=False)
        B.tube(ch, "glass_blue", p1, p2, 0.018, sides=6, caps=False)
    # underwater lights
    for k in range(4):
        a = k * math.tau / 4 + 0.785
        lx, ly = cx + math.cos(a) * 2.05, cy + math.sin(a) * 2.05
        B.cyl(ch, "emit_cool", (lx, ly, zb + 0.49), 0.14, 0.035, sides=10)
        B.cyl(ch, "metal_dark", (lx, ly, zb + 0.475), 0.17, 0.02, sides=10)
    add_marker("MARKER_Park_Fountain", (cx, cy, zb + 0.9), size=0.7)


def _pyramid_roof(B, ch, mat, cx, cy, half, z_eave, rise, tile=2.0):
    hx = half
    apex = (cx, cy, z_eave + rise)
    c = [(cx - hx, cy - hx), (cx + hx, cy - hx), (cx + hx, cy + hx), (cx - hx, cy + hx)]
    z = z_eave
    uvs = [(0, 0), (2 * hx / tile, 0), (hx / tile, rise / tile)]
    quads = [
        [(c[0][0], c[0][1], z), (c[1][0], c[1][1], z), apex],  # south
        [(c[1][0], c[1][1], z), (c[2][0], c[2][1], z), apex],  # east
        [(c[2][0], c[2][1], z), (c[3][0], c[3][1], z), apex],  # north
        [(c[3][0], c[3][1], z), (c[0][0], c[0][1], z), apex],  # west
    ]
    for pts in quads:
        B.face(ch, mat, pts, uvs)
    # ridge caps + finial
    for i in range(4):
        p0 = (c[i][0], c[i][1], z + 0.02)
        B.tube(ch, "concrete_dark", p0, apex, 0.055, 0.045, sides=6, caps=False)
    B.sphere(ch, "gold", (cx, cy, z_eave + rise + 0.10), 0.16, segs=10, rings=6)
    B.tube(ch, "gold", (cx, cy, z_eave + rise + 0.20), (cx, cy, z_eave + rise + 0.52), 0.045, 0.012, sides=8)
    # eave fascia ring
    for i in range(4):
        a, b = c[i], c[(i + 1) % 4]
        mx, my = (a[0] + b[0]) / 2.0, (a[1] + b[1]) / 2.0
        if i % 2 == 0:
            B.box(ch, "wood_dark", (mx, my, z - 0.07), (2 * hx + 0.12, 0.10, 0.16))
        else:
            B.box(ch, "wood_dark", (mx, my, z - 0.07), (0.10, 2 * hx + 0.12, 0.16))


def _gazebo(B, ch, cx, cy, z=0.13):
    half = 2.45
    floor_h = 0.16
    zf = z + floor_h
    B.box(ch, "concrete", (cx, cy, z + floor_h / 2.0), (2 * half + 0.35, 2 * half + 0.35, floor_h), tile=2.0)
    B.box(ch, "tile_terrace", (cx, cy, zf + 0.006), (2 * half + 0.15, 2 * half + 0.15, 0.012), tile=1.8)
    # plinth step at the east side (towards path)
    B.box(ch, "concrete", (cx + half + 0.35, cy, z + 0.06), (0.6, 1.8, 0.12))
    # pillars
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = cx + sx * (half - 0.22), cy + sy * (half - 0.22)
            B.box(ch, "brick_red", (px, py, zf + 1.34), (0.34, 0.34, 2.68), tile=1.5)
            B.box(ch, "concrete", (px, py, zf + 0.10), (0.44, 0.44, 0.20))
            B.box(ch, "concrete", (px, py, zf + 2.70), (0.46, 0.46, 0.14))
            B.box(ch, "gold", (px, py, zf + 2.82), (0.38, 0.38, 0.04))
    # low balustrades on north & west sides
    for (x0, y0, x1, y1) in ((cx - half + 0.3, cy + half - 0.22, cx + half - 0.3, cy + half - 0.22),
                             (cx - half + 0.22, cy - half + 0.3, cx - half + 0.22, cy + half - 0.3)):
        mid = ((x0 + x1) / 2.0, (y0 + y1) / 2.0)
        if abs(x1 - x0) > 0.1:
            B.box(ch, "brick_red", (mid[0], mid[1], zf + 0.32), (x1 - x0, 0.16, 0.64), tile=1.5)
            B.box(ch, "concrete", (mid[0], mid[1], zf + 0.66), (x1 - x0 + 0.05, 0.24, 0.07))
            railing(B, ch, (x0, y0), (x1, y1), z=zf + 0.70, h=0.46, spacing=0.55, mat="metal_dark", post_r=0.026)
        else:
            B.box(ch, "brick_red", (mid[0], mid[1], zf + 0.32), (0.16, y1 - y0, 0.64), tile=1.5)
            B.box(ch, "concrete", (mid[0], mid[1], zf + 0.66), (0.24, y1 - y0 + 0.05, 0.07))
            railing(B, ch, (x0, y0), (x1, y1), z=zf + 0.70, h=0.46, spacing=0.55, mat="metal_dark", post_r=0.026)
    # eaves beams
    zb = zf + 2.86
    for s in (-1, 1):
        B.box(ch, "concrete", (cx, cy + s * (half - 0.1), zb), (2 * half + 0.1, 0.24, 0.22))
        B.box(ch, "concrete", (cx + s * (half - 0.1), cy, zb), (0.24, 2 * half + 0.1, 0.22))
    # stepped square roof slabs + pyramid
    B.box(ch, "concrete", (cx, cy, zb + 0.16), (2 * half + 0.55, 2 * half + 0.55, 0.12))
    B.box(ch, "wood_dark", (cx, cy, zb + 0.245), (2 * half + 0.35, 2 * half + 0.35, 0.05))
    _pyramid_roof(B, ch, "roof_terracotta", cx, cy, half - 0.05, zb + 0.30, 1.75, tile=1.6)
    # benches inside facing centre
    bench(B, ch, cx, cy + half - 0.62, yaw=math.pi, length=2.0, z=zf, mat="wood")
    bench(B, ch, cx, cy - half + 0.62, yaw=0.0, length=2.0, z=zf, mat="wood")
    bench(B, ch, cx - half + 0.62, cy, yaw=math.pi / 2.0, length=2.0, z=zf, mat="wood")
    # centre table
    B.box(ch, "wood_dark", (cx, cy, zf + 0.70), (1.1, 1.1, 0.07))
    B.box(ch, "wood", (cx, cy, zf + 0.745), (1.0, 1.0, 0.02))
    for sx in (-0.42, 0.42):
        for sy in (-0.42, 0.42):
            B.box(ch, "metal_dark", (cx + sx, cy + sy, zf + 0.35), (0.07, 0.07, 0.70))
    add_marker("MARKER_Park_Gazebo", (cx, cy, zf + 0.6), size=0.6)


def _playground(B, ch, z=0.15):
    x0, x1, y0, y1 = -48.6, -36.8, -61.2, -54.0
    # sand bed with concrete edging
    B.box(ch, "plaster_sand", ((x0 + x1) / 2.0, (y0 + y1) / 2.0, z + 0.01), (x1 - x0, y1 - y0, 0.06), tile=2.0)
    for (cx, cy, sx, sy) in (((x0 + x1) / 2, y0, x1 - x0 + 0.3, 0.24), ((x0 + x1) / 2, y1, x1 - x0 + 0.3, 0.24),
                             (x0, (y0 + y1) / 2, 0.24, y1 - y0 + 0.3), (x1, (y0 + y1) / 2, 0.24, y1 - y0 + 0.3)):
        B.box(ch, "curb", (cx, cy, z + 0.05), (sx, sy, 0.12))
    zs = z + 0.04

    # ---------------- slide tower (west side)
    tx, ty = -45.6, -56.9
    plat_z = zs + 1.62
    # 4 legs + braces
    for sx in (-0.82, 0.82):
        for sy in (-0.82, 0.82):
            B.tube(ch, "metal_steel", (tx + sx, ty + sy, zs), (tx + sx, ty + sy, plat_z + 0.95), 0.065, sides=8)
            B.sphere(ch, "paint_orange", (tx + sx, ty + sy, plat_z + 1.0), 0.085, segs=8, rings=4)
    for sy in (-0.82, 0.82):
        B.tube(ch, "metal_steel", (tx - 0.82, ty + sy, zs + 0.55), (tx + 0.82, ty + sy, plat_z - 0.1), 0.035, sides=6)
        B.tube(ch, "metal_steel", (tx + 0.82, ty + sy, zs + 0.55), (tx - 0.82, ty + sy, plat_z - 0.1), 0.035, sides=6)
    # platform + guard rails (north, east, west)
    B.box(ch, "paint_orange", (tx, ty, plat_z), (1.64, 1.64, 0.09))
    B.box(ch, "wood_light", (tx, ty, plat_z + 0.048), (1.45, 1.45, 0.02))
    for (px, py, sx, sy) in ((tx, ty + 0.8, 1.64, 0.06), (tx + 0.8, ty, 0.06, 1.64), (tx - 0.8, ty, 0.06, 1.64)):
        B.box(ch, "yellow", (px, py, plat_z + 0.46), (sx, sy, 0.06))
        B.box(ch, "yellow", (px, py, plat_z + 0.88), (sx, sy, 0.06))
    for sx in (-0.8, 0.8):
        for sy in (-0.8, 0.8):
            B.tube(ch, "yellow", (tx + sx, ty + sy, plat_z + 0.05), (tx + sx, ty + sy, plat_z + 0.92), 0.035, sides=6)
            B.tube(ch, "yellow", (tx + sx, ty, plat_z + 0.9), (tx + sx, ty + sy, plat_z + 0.9), 0.03, sides=6) if False else None
    B.tube(ch, "yellow", (tx - 0.8, ty - 0.8, plat_z + 0.9), (tx - 0.8, ty + 0.8, plat_z + 0.9), 0.035, sides=6)
    B.tube(ch, "yellow", (tx + 0.8, ty - 0.8, plat_z + 0.9), (tx + 0.8, ty + 0.8, plat_z + 0.9), 0.035, sides=6)
    B.tube(ch, "yellow", (tx - 0.8, ty + 0.8, plat_z + 0.9), (tx + 0.8, ty + 0.8, plat_z + 0.9), 0.035, sides=6)
    # pitched tin canopy over platform
    B.box(ch, "corrugated_red", (tx, ty, plat_z + 2.06), (2.15, 2.15, 0.06))
    for sx in (-0.82, 0.82):
        B.tube(ch, "metal_steel", (tx + sx, ty + 0.82, plat_z + 0.1), (tx + sx, ty + 0.82, plat_z + 2.08), 0.055, sides=8)
        B.tube(ch, "metal_steel", (tx + sx, ty - 0.82, plat_z + 0.1), (tx + sx, ty - 0.82, plat_z + 2.08), 0.055, sides=8)
    # ladder steps on north side (towards fountain)
    for i in range(5):
        sz = zs + 0.30 + i * 0.31
        sy = ty + 0.82 + (4 - i) * 0.24 + 0.14
        B.box(ch, "wood_light", (tx, sy, sz), (0.78, 0.24, 0.055))
    for sx in (-0.42, 0.42):
        B.tube(ch, "paint_orange", (tx + sx, ty + 0.82, zs), (tx + sx, ty + 0.82 + 5 * 0.24 + 0.1, plat_z), 0.04, sides=8)
        B.tube(ch, "paint_orange", (tx + sx, ty + 0.82, plat_z + 0.55), (tx + sx, ty + 0.82 + 5 * 0.24 + 0.1, plat_z + 0.55), 0.035, sides=8)
    # slide chute descending south
    dy, dz = 2.55, 1.42
    L = math.hypot(dy, dz)
    ang = math.atan2(dz, dy)
    sy_mid = ty - 0.82 - dy / 2.0
    sz_mid = plat_z - dz / 2.0
    for lane_off, lane_w, mat in ((0.0, 0.82, "paint_orange"),):
        B.box(ch, mat, (tx, sy_mid, sz_mid), (lane_w, L, 0.07), rot=(ang, 0, 0))
    for sx in (-0.44, 0.44):
        B.box(ch, "yellow", (tx + sx, sy_mid, sz_mid + 0.11), (0.07, L, 0.22), rot=(ang, 0, 0))
    # chute end bumper pad
    B.box(ch, "rubber", (tx, ty - 0.82 - dy - 0.15, zs + 0.05), (1.05, 0.55, 0.09))
    # slide support post at bottom third
    B.tube(ch, "metal_steel", (tx, ty - 0.82 - dy * 0.62, zs), (tx, ty - 0.82 - dy * 0.62, plat_z - dz * 0.62 - 0.04), 0.055, sides=8)

    # ---------------- double swing (centre)
    sx_c, sy_c = -40.7, -57.8
    top_z = zs + 2.28
    for ex in (-1.55, 1.55):
        px = sx_c + ex
        B.tube(ch, "blue", (px, sy_c - 0.85, zs), (px, sy_c, top_z + 0.06), 0.06, sides=10)
        B.tube(ch, "blue", (px, sy_c + 0.85, zs), (px, sy_c, top_z + 0.06), 0.06, sides=10)
        B.tube(ch, "metal_steel", (px, sy_c - 0.55, zs + 0.06), (px, sy_c + 0.55, zs + 0.06), 0.045, sides=8)
        B.sphere(ch, "paint_red", (px, sy_c, top_z + 0.12), 0.11, segs=8, rings=5)
    B.tube(ch, "metal_steel", (sx_c - 1.66, sy_c, top_z), (sx_c + 1.66, sy_c, top_z), 0.065, sides=10)
    for i, (off, seat_mat, swing) in enumerate(((-0.68, "paint_red", 0.22), (0.68, "yellow", -0.14))):
        px = sx_c + off
        sz = zs + 0.72
        px_seat = px + swing * 0.5
        B.box(ch, seat_mat, (px_seat, sy_c, sz), (0.52, 0.22, 0.06))
        B.box(ch, "metal_steel", (px_seat, sy_c, sz + 0.035), (0.56, 0.05, 0.025)) if False else None
        for sgn in (-1, 1):
            B.tube(ch, "metal_steel", (px_seat + sgn * 0.24, sy_c - 0.08, sz + 0.02), (px + sgn * 0.03, sy_c - 0.05, top_z - 0.03), 0.014, sides=6)
            B.tube(ch, "metal_steel", (px_seat + sgn * 0.24, sy_c + 0.08, sz + 0.02), (px + sgn * 0.03, sy_c + 0.05, top_z - 0.03), 0.014, sides=6)

    # ---------------- see-saw (east)
    cx, cy = -37.95, -57.6
    B.box(ch, "concrete", (cx, cy, zs + 0.10), (0.7, 0.8, 0.20))
    B.box(ch, "blue", (cx, cy, zs + 0.36), (0.22, 0.42, 0.52))
    tilt = 0.22
    B.box(ch, "paint_green", (cx, cy, zs + 0.66), (0.34, 3.0, 0.09), rot=(tilt, 0, 0))
    B.tube(ch, "paint_orange", (cx - 0.1, cy, zs + 0.64), (cx + 0.44, cy, zs + 0.64), 0.045, sides=6)
    for k, sgn in enumerate((-1, 1)):
        sxe = cx
        sye = cy + sgn * math.cos(tilt) * 1.28
        sze = zs + 0.66 + sgn * math.sin(tilt) * 1.28
        B.box(ch, "paint_red" if k == 0 else "yellow", (cx + sgn * 0.02, sye, sze + 0.04), (0.38, 0.34, 0.07), rot=(tilt, 0, 0))
        B.tube(ch, "metal_steel", (cx, sye + sgn * 0.26 * math.cos(tilt), sze + 0.04 - sgn * 0.26 * math.sin(tilt)),
               (cx, sye + sgn * 0.26 * math.cos(tilt), sze + 0.42 - sgn * 0.26 * math.sin(tilt)), 0.028, sides=6)
        B.tube(ch, "metal_steel", (cx - 0.16, sye + sgn * 0.26 * math.cos(tilt), sze + 0.42 - sgn * 0.26 * math.sin(tilt)),
               (cx + 0.16, sye + sgn * 0.26 * math.cos(tilt), sze + 0.42 - sgn * 0.26 * math.sin(tilt)), 0.028, sides=8)
    add_marker("MARKER_Park_Playground", (-42.7, -57.6, zs + 0.4), size=0.7)


def _park_office(B, ch, z=0.13):
    x0, x1, y0, y1 = -70.7, -65.9, -37.8, -33.9
    cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
    h = 2.75
    zf = 0.16
    B.box(ch, "concrete", (cx, cy, z + 0.08), (x1 - x0 + 0.4, y1 - y0 + 0.4, 0.16), tile=2.0)
    # walls
    B.box(ch, "plaster_cream", (cx, cy, zf + h / 2.0), (x1 - x0, y1 - y0, h), tile=2.5)
    # plinth band + top band
    B.box(ch, "plaster_peach", (cx, cy, zf + 0.38), (x1 - x0 + 0.05, y1 - y0 + 0.05, 0.76), tile=2.0)
    B.box(ch, "plaster_peach", (cx, cy, zf + h - 0.14), (x1 - x0 + 0.08, y1 - y0 + 0.08, 0.28), tile=2.0)
    # flat roof + parapet
    B.box(ch, "concrete", (cx, cy, zf + h + 0.07), (x1 - x0 + 0.55, y1 - y0 + 0.55, 0.14), tile=2.5)
    for (px, py, sx, sy) in ((cx, y0 - 0.22, x1 - x0 + 0.55, 0.12), (cx, y1 + 0.22, x1 - x0 + 0.55, 0.12),
                             (x0 - 0.22, cy, 0.12, y1 - y0 + 0.08), (x1 + 0.22, cy, 0.12, y1 - y0 + 0.08)):
        B.box(ch, "plaster_peach", (px, py, zf + h + 0.32), (sx, sy, 0.36))
    # door on east face (x1)
    dy = -35.6
    face_box(B, ch, "teal", x1, dy, zf + 1.02, 1.02, 2.04, "east", depth=0.10, out=0.03)
    face_box(B, ch, "wood_dark", x1, dy, zf + 2.10, 1.24, 0.12, "east", depth=0.16, out=0.06)
    for sy in (-0.34, 0.34):
        face_box(B, ch, "teal", x1, dy + sy, zf + 1.10, 0.38, 0.82, "east", depth=0.05, out=0.055)
    B.sphere(ch, "gold", (x1 + 0.09, dy - 0.36, zf + 1.00), 0.045, segs=8, rings=4)
    # window on east face + south face
    from town_parts import window_x, window_y
    window_y(B, ch, x1, -34.75, zf + 1.62, 1.05, 1.05, glass="glass", frame="wood_dark", bars=True,
             sill=True, transom=True, sill_mat="concrete")
    window_x(B, ch, cx - 0.55, y0, zf + 1.62, 1.15, 1.05, glass="glass", frame="wood_dark", bars=True,
             sill=True, transom=True, sill_mat="concrete")
    # awning over east door
    B.box(ch, "awning_green", (x1 + 0.48, dy, zf + 2.36), (1.0, 1.9, 0.06), rot=(0, 0.32, 0))
    for sy in (-0.85, 0.85):
        B.tube(ch, "metal_dark", (x1 + 0.03, dy + sy, zf + 2.12), (x1 + 0.9, dy + sy, zf + 2.20), 0.022, sides=6)
    # sign board on east face above awning
    B.box(ch, "navy", (x1 + 0.06, -36.4, zf + 2.42), (0.10, 1.55, 0.42))
    B.box(ch, "gold", (x1 + 0.12, -36.4, zf + 2.62), (0.02, 1.5, 0.035))
    B.box(ch, "gold", (x1 + 0.12, -36.4, zf + 2.22), (0.02, 1.5, 0.035))
    # bench + potted plants outside office (east)
    bench(B, ch, x1 + 0.95, -36.9, yaw=-math.pi / 2.0, length=1.6, z=zf, mat="wood")
    potted_plant(B, ch, x1 + 0.45, -34.35, zf, 0.95, "flower", 11)
    add_marker("MARKER_Park_Office", (x1 + 0.9, -35.4, zf + 0.3), size=0.5)


# ===========================================================================
# PUBLIC PARK
# ===========================================================================
def build_park(B):
    x0, x1, y0, y1 = PARK
    cx, cy = PARK_C
    z = 0.13
    lawn = "PARK_Lawn"
    # base soil slab + lawn
    B.box(lawn, "soil", ((x0 + x1) / 2.0, (y0 + y1) / 2.0, 0.02), (x1 - x0 - 0.3, y1 - y0 - 0.3, 0.10))
    B.box(lawn, "grass", ((x0 + x1) / 2.0, (y0 + y1) / 2.0, 0.085), (x1 - x0 - 0.6, y1 - y0 - 0.6, 0.09), tile=6.0)

    # ------------------------------------------------------------------ plaza + paths
    plz = "PARK_Plaza"
    B.cyl(plz, "sidewalk", (cx, cy, z + 0.005), 6.45, 0.045, sides=32, tile=2.0)
    B.cyl(plz, "concrete", (cx, cy, z + 0.005), 6.65, 0.032, sides=32, tile=2.0)
    for k in range(24):
        a = k * math.tau / 24.0
        tx, ty = cx + math.cos(a) * 3.62, cy + math.sin(a) * 3.62
        B.box(plz, "tile_terrace" if k % 2 == 0 else "brick_red", (tx, ty, z + 0.054), (0.62, 0.30, 0.012), rot=(0, 0, a + math.pi / 2.0))

    path_t = 0.042
    path_z = z + 0.005
    # east path to main gate
    B.box("PARK_Paths", "concrete", ((x1 + cx) / 2.0 - 0.2, cy, path_z), (x1 - cx + 0.4, 2.75, path_t), tile=2.0)
    B.box("PARK_Paths", "sidewalk", ((x1 + cx) / 2.0 - 0.2, cy, path_z + 0.030), (x1 - cx + 0.4, 2.45, 0.022), tile=2.0)
    # south path from south gate to plaza
    B.box("PARK_Paths", "concrete", (cx, (y0 + cy) / 2.0 - 0.15, path_z), (2.75, cy - y0 + 0.3, path_t), tile=2.0)
    B.box("PARK_Paths", "sidewalk", (cx, (y0 + cy) / 2.0 - 0.15, path_z + 0.030), (2.45, cy - y0 + 0.3, 0.022), tile=2.0)
    # west path to gazebo
    B.box("PARK_Paths", "concrete", (-61.0, cy, path_z), (5.2, 2.35, path_t), tile=2.0)
    B.box("PARK_Paths", "sidewalk", (-61.0, cy, path_z + 0.030), (5.2, 2.05, 0.022), tile=2.0)
    # north path to north lawn / office
    B.box("PARK_Paths", "concrete", (cx, -39.6, path_z), (2.1, 11.2, path_t), tile=2.0)
    B.box("PARK_Paths", "sidewalk", (cx, -39.6, path_z + 0.030), (1.8, 11.2, 0.022), tile=2.0)
    # branch to office
    B.box("PARK_Paths", "sidewalk", (-58.3, -36.85, path_z + 0.030), (12.4, 1.5, 0.022), tile=2.0)
    B.box("PARK_Paths", "concrete", (-58.3, -36.85, path_z), (12.7, 1.8, path_t), tile=2.0)
    # branch to playground
    B.box("PARK_Paths", "sidewalk", (-42.7, -53.3, path_z + 0.030), (11.6, 1.5, 0.022), tile=2.0)
    B.box("PARK_Paths", "concrete", (-42.7, -53.3, path_z), (11.9, 1.8, path_t), tile=2.0)
    B.box("PARK_Paths", "sidewalk", (-48.9, -52.2, path_z + 0.030), (1.5, 3.4, 0.022), tile=2.0)
    B.box("PARK_Paths", "concrete", (-48.9, -52.2, path_z), (1.8, 3.7, path_t), tile=2.0)

    # outside approaches (connect gates to town footpath network)
    B.box("PARK_Approach", "sidewalk", (x1 + 3.2, cy, 0.065), (6.6, 2.9, 0.045), tile=2.0)
    B.box("PARK_Approach", "sidewalk", (cx, y0 - 2.6, 0.065), (2.9, 5.6, 0.045), tile=2.0)

    # ------------------------------------------------------------------ boundary wall + gates
    wl = "PARK_Walls"
    # south wall with gate gap x[-55.75,-52.25]
    _fence_seg(B, wl, x0, y0, -55.75, y0)
    _fence_seg(B, wl, -52.25, y0, x1, y0)
    # north wall
    _fence_seg(B, wl, x0, y1, x1, y1)
    # west wall
    _fence_seg(B, wl, x0, y0, x0, y1)
    # east wall with gate gap y[-50.15,-44.85]
    _fence_seg(B, wl, x1, y0, x1, -50.15)
    _fence_seg(B, wl, x1, -44.85, x1, y1)
    # corner piers
    for (px, py) in ((x0, y0), (x1, y0), (x0, y1), (x1, y1), (x0, -50.15), (x0, -44.85), (x0, -47.0)):
        if px == x0 and py == -47.0:
            continue
        B.box(wl, "plaster_cream", (px, py, 0.90), (0.46, 0.46, 1.80), tile=2.0)
        B.box(wl, "concrete", (px, py, 1.86), (0.56, 0.56, 0.12))
        B.box(wl, "brick_red", (px, py, 0.24), (0.52, 0.52, 0.48), tile=1.6)

    # ------------------------------------------------------------------ east main gate + arch sign
    gt = "PARK_Gate"
    gy0, gy1 = -50.15, -44.85
    _gate_pillar(B, gt, x1, gy0, h=3.25, s=0.62)
    _gate_pillar(B, gt, x1, gy1, h=3.25, s=0.62)
    # sign board spanning the pillars
    sz = 4.38
    B.box(gt, "navy", (x1, cy, sz), (0.22, 6.75, 1.87))
    B.box(gt, "gold", (x1, cy, sz + 0.965), (0.30, 6.85, 0.075))
    B.box(gt, "gold", (x1, cy, sz - 0.965), (0.30, 6.85, 0.075))
    B.panel(gt, "sign_park", (x1 + 0.112, cy, sz), 6.35, 6.35 / 4.0, "east", offset=0.006)
    B.panel(gt, "sign_park", (x1 - 0.112, cy, sz), 6.35, 6.35 / 4.0, "west", offset=0.006)
    # brackets from pillars up to sign
    for py in (gy0, gy1):
        B.box(gt, "metal_dark", (x1, py, 3.52), (0.24, 0.24, 0.46))
    add_marker("MARKER_Park_Entrance", (x1 + 0.5, cy, 0.22), size=0.7, display="ARROWS")
    add_marker("MARKER_Park_Sign", (x1 + 0.3, cy, sz), size=0.6)

    # south gate
    sg = "PARK_SouthGate"
    _gate_pillar(B, sg, -55.75, y0, h=2.55, s=0.46)
    _gate_pillar(B, sg, -52.25, y0, h=2.55, s=0.46)
    B.box(sg, "navy", (cx, y0, 2.98), (3.55, 0.16, 0.80))
    B.box(sg, "gold", (cx, y0, 3.40), (3.62, 0.20, 0.045))
    B.box(sg, "gold", (cx, y0, 2.56), (3.62, 0.20, 0.045))
    B.panel(sg, "sign_park", (cx, y0 - 0.086, 2.98), 2.72, 0.68, "south", offset=0.006)
    # open iron gate leaves (swung inward along path)
    for sgn in (-1, 1):
        gx = cx + sgn * 1.78
        for k in range(6):
            B.tube(sg, "metal_dark", (gx, y0 + 0.22 + k * 0.30, 0.20), (gx, y0 + 0.22 + k * 0.30, 1.55), 0.022, sides=6)
        B.tube(sg, "metal_dark", (gx, y0 + 0.22, 1.5), (gx, y0 + 1.82, 1.5), 0.028, sides=6)
        B.tube(sg, "metal_dark", (gx, y0 + 0.22, 0.45), (gx, y0 + 1.82, 0.45), 0.028, sides=6)
    add_marker("MARKER_Park_SouthGate", (cx, y0 - 0.4, 0.22), size=0.5)

    # ------------------------------------------------------------------ fountain
    _fountain(B, "PARK_Fountain", cx, cy, z=z + 0.05)

    # ------------------------------------------------------------------ benches around plaza
    for i, deg in enumerate((20, 65, 115, 160, 205, 250, 295, 340), start=1):
        a = math.radians(deg)
        bx, by = cx + math.cos(a) * 8.05, cy + math.sin(a) * 8.05
        bench(B, "PARK_Benches", bx, by, yaw=a - math.pi / 2.0, length=1.9, z=z, mat="wood")
        if i <= 4:
            add_marker(f"MARKER_Park_Bench_{i:02d}", (bx, by, z + 0.45), size=0.4)

    # ------------------------------------------------------------------ gazebo, playground, office
    _gazebo(B, "PARK_Gazebo", -66.0, -47.0, z=z)
    _playground(B, "PARK_Playground", z=z + 0.015)
    _park_office(B, "PARK_Office", z=z)

    # ------------------------------------------------------------------ trees, planters, bins
    vt = "PARK_Trees"
    trees = [(-58.5, -36.5, "neem", 1.18, 1), (-43.5, -36.5, "gulmohar", 1.08, 2),
             (-38.2, -40.6, "palm", 1.0, 3), (-69.3, -43.0, "ashoka", 1.05, 4),
             (-58.2, -58.8, "neem", 1.18, 5), (-37.8, -35.0, "palm", 0.95, 6),
             (-70.0, -59.6, "gulmohar", 0.92, 7), (-43.2, -41.6, "ashoka", 0.92, 8),
             (-36.2, -33.6, "palm", 0.86, 9), (-62.5, -34.3, "neem", 0.95, 10),
             (-35.6, -59.4, "neem", 0.9, 11)]
    for (tx, ty, kind, sc, sd) in trees:
        tree(B, vt, tx, ty, kind=kind, scale=sc, seed=sd, base_z=z)

    pl = "PARK_Planters"
    planter_box(B, pl, -40.6, -35.4, -44.3, -43.5, z=z, h=0.42, mat="brick_red", seed=21)
    planter_box(B, pl, -40.6, -35.4, -51.5, -50.7, z=z, h=0.42, mat="brick_red", seed=22)
    planter_box(B, pl, -51.0, -45.4, -33.9, -33.1, z=z, h=0.45, mat="brick_red", seed=23)
    planter_box(B, pl, -64.0, -57.4, -61.0, -60.2, z=z, h=0.45, mat="brick_red", seed=24)
    for (bx, by, col) in ((-47.6, -44.7, "green"), (-56.0, -54.8, "blue"), (-60.4, -42.6, "green"), (-36.6, -43.4, "blue")):
        dustbin(B, pl, bx, by, z, col)

    # ------------------------------------------------------------------ lamps
    lt = "PARK_Lamps"
    lamp_pos = [(cx + math.cos(math.radians(a)) * 9.7, cy + math.sin(math.radians(a)) * 9.7) for a in (45, 135, 225, 315)]
    lamp_pos += [(x1 - 1.2, cy + 3.4), (cx + 3.0, y0 + 1.2), (-59.8, -40.0), (-42.8, -42.8)]
    for i, (lx, ly) in enumerate(lamp_pos, start=1):
        _park_lamp(B, lt, lx, ly, z=z, name=f"Park_{i:02d}")
    add_light("PL_Park_1", (cx - 2.0, cy + 2.0, 6.2), energy=520, color=(1.0, 0.86, 0.66), radius=0.6)
    add_light("PL_Park_2", (-43.0, -52.0, 5.6), energy=420, color=(1.0, 0.86, 0.66), radius=0.6)
    add_light("PL_Park_Gate", (x1 + 2.2, cy, 4.4), energy=240, color=(1.0, 0.88, 0.72), radius=0.4)


# ===========================================================================
# AUTO RICKSHAW STAND
# ===========================================================================
AUTO_RECT = (-28.0, -6.0, -45.0, -30.0)


def _autostand_shelter(B, ch, z=0.06):
    # shelter along west edge x[-27.4,-24.5], y[-41.5,-32.5]
    xa, xb = -27.35, -24.45
    ya, yb = -41.4, -32.6
    cy = (ya + yb) / 2.0
    cx = (xa + xb) / 2.0
    # slab
    B.box(ch, "tile_shop_grey", (cx, cy, z + 0.03), (3.3, 9.3, 0.06), tile=2.0)
    # posts
    for py in (ya + 0.45, cy, yb - 0.45):
        for px in (xa + 0.3, xb - 0.3):
            B.box(ch, "concrete", (px, py, z + 0.15), (0.34, 0.34, 0.30))
            B.tube(ch, "metal_dark", (px, py, z + 0.30), (px, py, z + 2.92), 0.085, 0.07, sides=8)
    # roof (slight single slope towards east) + fascia
    B.box(ch, "corrugated_green", (cx + 0.05, cy, z + 3.02), (4.0, 9.8, 0.08), rot=(0, 0.07, 0))
    B.box(ch, "navy", (cx + 0.05, cy, z + 2.86), (4.05, 9.85, 0.10), rot=(0, 0.07, 0)) if False else None
    B.box(ch, "navy", (xb + 0.2, cy, z + 2.86), (0.09, 9.8, 0.24))
    B.box(ch, "gold", (xb + 0.25, cy, z + 2.74), (0.03, 9.8, 0.045))
    for py in (ya - 0.05, yb + 0.05):
        B.box(ch, "navy", (cx + 0.05, py, z + 2.98), (3.9, 0.08, 0.22))
    # rear wall panels (west side) with slats
    for i, py in enumerate((ya + 1.1, cy, yb - 1.1)):
        B.box(ch, "plaster_cream", (xa + 0.06, py, z + 1.35), (0.10, 2.6, 1.9), tile=2.0)
        B.box(ch, "paint_green", (xa + 0.125, py, z + 0.75), (0.03, 2.6, 0.55))
        B.box(ch, "white", (xa + 0.13, py, z + 1.75), (0.03, 2.3, 0.72))
        # poster frame (plain colours)
        B.box(ch, "teal", (xa + 0.15, py, z + 1.75), (0.02, 1.3, 0.52))
        B.box(ch, "yellow", (xa + 0.165, py, z + 1.88), (0.015, 1.0, 0.10))
        B.box(ch, "white", (xa + 0.165, py, z + 1.68), (0.015, 1.1, 0.06))
        B.box(ch, "white", (xa + 0.165, py, z + 1.56), (0.015, 0.8, 0.06))
    # benches facing east inside
    bench(B, ch, xa + 0.62, ya + 1.5, yaw=math.pi / 2.0, length=1.9, z=z + 0.06, mat="wood")
    bench(B, ch, xa + 0.62, cy + 0.2, yaw=math.pi / 2.0, length=1.9, z=z + 0.06, mat="wood")
    bench(B, ch, xa + 0.62, yb - 1.2, yaw=math.pi / 2.0, length=1.9, z=z + 0.06, mat="wood")
    # tube lights under roof
    for py in (cy - 2.6, cy + 2.6):
        B.box(ch, "white", (cx, py, z + 2.88), (0.22, 1.25, 0.07))
        B.box(ch, "emit_cool", (cx, py, z + 2.84), (0.16, 1.12, 0.03))
    add_marker("MARKER_AutoStand_Wait", (cx + 0.4, cy, z + 0.4), size=0.6)


def _tea_kiosk(B, ch, z=0.06):
    # NE corner kiosk x[-10.3,-6.4], y[-34.9,-31.2]; counter faces south
    x0, x1, y0, y1 = -10.25, -6.45, -34.85, -31.25
    cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
    B.box(ch, "tile_shop_cream", (cx, cy, z + 0.07), (x1 - x0 + 0.3, y1 - y0 + 0.3, 0.14), tile=2.0)
    # back + side walls
    B.box(ch, "wood", (cx, y1 - 0.08, z + 1.35), (x1 - x0, 0.12, 2.5), tile=1.5)
    B.box(ch, "wood", (x0 + 0.06, cy, z + 1.35), (0.12, y1 - y0, 2.5), tile=1.5)
    B.box(ch, "wood", (x1 - 0.06, cy, z + 1.35), (0.12, y1 - y0, 2.5), tile=1.5)
    # front counter (south)
    B.box(ch, "wood_dark", (cx, y0 + 0.12, z + 0.58), (x1 - x0 - 0.1, 0.26, 1.02))
    B.box(ch, "steel", (cx, y0 + 0.12, z + 1.11), (x1 - x0, 0.38, 0.06))
    # glass sneeze guard + support posts above counter
    for px in (x0 + 0.15, x1 - 0.15):
        B.tube(ch, "metal_steel", (px, y0 + 0.15, z + 1.14), (px, y0 + 0.15, z + 2.15), 0.03, sides=6)
    B.box(ch, "glass_blue", (cx, y0 + 0.15, z + 1.72), (x1 - x0 - 0.35, 0.02, 0.72))
    # roof + awning
    B.box(ch, "corrugated_blue", (cx, cy, z + 2.66), (x1 - x0 + 0.9, y1 - y0 + 0.8, 0.07), rot=(0.05, 0, 0))
    B.box(ch, "awning_yellow", (cx, y0 - 0.55, z + 2.36), (x1 - x0 + 0.25, 1.35, 0.045), rot=(0.30, 0, 0))
    B.box(ch, "awning_yellow", (cx, y0 - 1.15, z + 2.13), (x1 - x0 + 0.25, 0.05, 0.22))
    for px in (x0, x1):
        B.tube(ch, "metal_dark", (px, y0, z + 2.35), (px, y0 - 1.15, z + 2.12), 0.028, sides=6)
    # sign board above awning fabric
    B.box(ch, "navy", (cx, y0 - 0.02, z + 2.52), (x1 - x0 - 0.2, 0.10, 0.40))
    # tea kettle, glasses, jars, stove on counter
    B.tube(ch, "steel", (cx - 1.15, y0 + 0.12, z + 1.14), (cx - 1.15, y0 + 0.12, z + 1.30), 0.16, 0.19, sides=12)
    B.tube(ch, "steel", (cx - 1.15, y0 + 0.12, z + 1.30), (cx - 1.15, y0 + 0.12, z + 1.48), 0.19, 0.12, sides=12)
    B.sphere(ch, "black", (cx - 1.15, y0 + 0.12, z + 1.50), 0.05, segs=8, rings=4)
    B.tube(ch, "steel", (cx - 1.15, y0 + 0.25, z + 1.36), (cx - 0.92, y0 + 0.36, z + 1.46), 0.03, 0.022, sides=6)
    for k in range(4):
        B.tube(ch, "glass_blue" if k % 2 else "steel", (cx - 0.45 + k * 0.22, y0 + 0.05, z + 1.14), (cx - 0.45 + k * 0.22, y0 + 0.05, z + 1.27), 0.055, 0.045, sides=8)
    for k in range(3):
        B.cyl(ch, "glass_blue", (cx + 0.55 + k * 0.28, y0 + 0.16, z + 1.14), 0.10, 0.30, sides=10)
        B.cyl(ch, "steel", (cx + 0.55 + k * 0.28, y0 + 0.16, z + 1.44), 0.105, 0.035, sides=10)
    B.box(ch, "darkgrey", (cx + 0.95, y0 + 0.08, z + 1.19), (0.55, 0.32, 0.10))
    B.cyl(ch, "brown", (cx + 0.95, y0 + 0.08, z + 1.24), 0.16, 0.12, sides=12)
    # shelves on back wall with jars / packets
    for sz in (z + 1.25, z + 1.70, z + 2.12):
        B.box(ch, "wood_light", (cx, y1 - 0.22, sz), (2.9, 0.24, 0.05))
        for k in range(9):
            jx = cx - 1.3 + k * 0.32
            if sz > z + 2.0 and k % 3 == 1:
                continue
            B.cyl(ch, ["orange", "red", "yellow", "green", "cream", "maroon"][(k + int(sz * 10)) % 6], (jx, y1 - 0.22, sz + 0.025), 0.085, 0.17 + 0.03 * (k % 3), sides=8)
    # a bench + small table in front (south)
    bench(B, ch, x0 + 0.9, y0 - 1.6, yaw=0.0, length=1.5, z=z, mat="wood")
    B.box(ch, "wood", (x0 + 2.6, y0 - 1.55, z + 0.66), (0.9, 0.9, 0.05))
    B.tube(ch, "metal_dark", (x0 + 2.6, y0 - 1.55, z), (x0 + 2.6, y0 - 1.55, z + 0.66), 0.05, sides=8)
    add_marker("MARKER_AutoStand_TeaStall", (cx, y0 - 0.8, z + 0.3), size=0.45)


def build_auto_stand(B):
    x0, x1, y0, y1 = AUTO_RECT
    cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
    zs = 0.06
    slab = "AUTOSTAND_Slab"
    B.box(slab, "concrete", (cx, cy, (zs - 0.03) / 2.0 - 0.015), (x1 - x0, y1 - y0, zs + 0.03), tile=3.0)
    B.box(slab, "curb", ((x0 + x1) / 2.0, y0 - 0.06, 0.04), (x1 - x0 + 0.24, 0.16, 0.10))
    B.box(slab, "curb", ((x0 + x1) / 2.0, y1 + 0.06, 0.04), (x1 - x0 + 0.24, 0.16, 0.10))
    B.box(slab, "curb", (x0 - 0.06, cy, 0.04), (0.16, y1 - y0, 0.10))
    B.box(slab, "curb", (x1 + 0.06, cy, 0.04), (0.16, y1 - y0, 0.10))
    # approaches
    B.box("AUTOSTAND_Approach", "sidewalk", (1.2, -37.9, 0.028), (14.8, 3.1, 0.056), tile=2.0)
    B.box("AUTOSTAND_Approach", "sidewalk", (-31.0, -47.5, 0.028), (6.4, 2.9, 0.056), tile=2.0)

    # ------------------------------------------------------------------ painted bays
    ln = "AUTOSTAND_BayLines"
    lz = zs + 0.004
    # north row autos (facing south)
    nx_list = [-22.8, -20.0, -17.2, -14.4, -11.6]
    ny = -33.5
    for i in range(len(nx_list) + 1):
        bx = nx_list[0] - 1.4 + i * 2.8
        B.box(ln, "road_white", (bx, -33.6, lz), (0.10, 3.3, 0.012))
    B.box(ln, "road_white", ((nx_list[0] + nx_list[-1]) / 2.0, -35.25, lz), (nx_list[-1] - nx_list[0] + 2.8, 0.10, 0.012))
    B.box(ln, "road_yellow", ((nx_list[0] + nx_list[-1]) / 2.0, -31.95, lz), (nx_list[-1] - nx_list[0] + 2.8, 0.10, 0.012))
    # south row autos (facing north)
    sx_list = [-22.0, -19.2, -16.4, -13.6]
    sy = -42.2
    for i in range(len(sx_list) + 1):
        bx = sx_list[0] - 1.4 + i * 2.8
        B.box(ln, "road_white", (bx, -42.1, lz), (0.10, 3.3, 0.012))
    B.box(ln, "road_white", ((sx_list[0] + sx_list[-1]) / 2.0, -40.45, lz), (sx_list[-1] - sx_list[0] + 2.8, 0.10, 0.012))
    B.box(ln, "road_yellow", ((sx_list[0] + sx_list[-1]) / 2.0, -43.75, lz), (sx_list[-1] - sx_list[0] + 2.8, 0.10, 0.012))
    # taxi bay east
    for tx in (-11.1, -8.35, -5.6):
        pass
    B.box(ln, "road_white", (-11.0, -41.8, lz), (0.10, 4.8, 0.012))
    B.box(ln, "road_white", (-6.6, -41.8, lz), (0.10, 4.8, 0.012))
    B.box(ln, "road_white", (-8.8, -44.2, lz), (4.5, 0.10, 0.012))
    B.box(ln, "road_yellow", (-8.8, -39.4, lz), (4.5, 0.10, 0.012))
    # zebra walk from east approach to shelter
    B.box(ln, "road_yellow", ((-6.0 + 2.8) / 2.0, -37.9, lz), (8.8, 0.10, 0.012)) if False else None

    # ------------------------------------------------------------------ vehicles
    auto_rickshaw(B, "AUTOSTAND_Auto1", nx_list[0], ny, yaw=-math.pi / 2.0, body="yellow", canopy="green", z=zs)
    auto_rickshaw(B, "AUTOSTAND_Auto2", nx_list[1], ny, yaw=-math.pi / 2.0, body="green", canopy="yellow", z=zs)
    auto_rickshaw(B, "AUTOSTAND_Auto3", nx_list[2], ny, yaw=-math.pi / 2.0, body="yellow", canopy="green", z=zs)
    auto_rickshaw(B, "AUTOSTAND_Auto4", nx_list[3], ny, yaw=-math.pi / 2.0, body="black", canopy="yellow", z=zs)
    auto_rickshaw(B, "AUTOSTAND_Auto5", nx_list[4], ny - 0.25, yaw=-math.pi / 2.0 + 0.06, body="yellow", canopy="green", z=zs)
    auto_rickshaw(B, "AUTOSTAND_Auto6", sx_list[0], sy, yaw=math.pi / 2.0, body="yellow", canopy="green", z=zs)
    auto_rickshaw(B, "AUTOSTAND_Auto7", sx_list[1], sy, yaw=math.pi / 2.0, body="green", canopy="yellow", z=zs)
    auto_rickshaw(B, "AUTOSTAND_Auto8", sx_list[2], sy - 0.1, yaw=math.pi / 2.0 - 0.05, body="yellow", canopy="green", z=zs)
    auto_rickshaw(B, "AUTOSTAND_Auto9", sx_list[3], sy, yaw=math.pi / 2.0, body="yellow", canopy="blue", z=zs)
    car(B, "AUTOSTAND_Taxi1", -9.85, -41.85, yaw=-math.pi / 2.0, color="white", style="sedan", z=zs)
    car(B, "AUTOSTAND_Taxi2", -7.25, -41.85, yaw=-math.pi / 2.0, color="yellow", style="sedan", z=zs)
    # taxi roof signs
    for (tx, ty) in ((-9.85, -41.85), (-7.25, -41.85)):
        # user-pack sedan roof is ~1.40 m above ground (wheels included)
        B.box("AUTOSTAND_TaxiSigns", "yellow", (tx, ty, zs + 1.43), (0.22, 0.62, 0.16))
        B.box("AUTOSTAND_TaxiSigns", "black", (tx, ty, zs + 1.435), (0.23, 0.46, 0.05))

    # ------------------------------------------------------------------ shelter + tea kiosk
    _autostand_shelter(B, "AUTOSTAND_Shelter", z=zs)
    _tea_kiosk(B, "AUTOSTAND_TeaStall", z=zs)

    # ------------------------------------------------------------------ entrance gantry sign (faces south)
    gt = "AUTOSTAND_Sign"
    gy = y0 - 0.15
    px0, px1 = cx - 4.5, cx + 4.5
    for px in (px0, px1):
        B.box(gt, "concrete", (px, gy, zs + 0.22), (0.52, 0.52, 0.44))
        B.tube(gt, "metal_dark", (px, gy, zs + 0.4), (px, gy, 5.55), 0.14, 0.11, sides=10)
        B.box(gt, "navy", (px, gy, 5.60), (0.30, 0.30, 0.14))
        B.sphere(gt, "emit_warm", (px, gy, 5.78), 0.16, segs=8, rings=5)
    sw, sh = 7.5, 2.5
    szc = 4.28
    B.box(gt, "navy", (cx, gy, szc), (sw + 0.45, 0.24, sh + 0.42))
    B.box(gt, "gold", (cx, gy, szc + sh / 2.0 + 0.19), (sw + 0.55, 0.30, 0.08))
    B.box(gt, "gold", (cx, gy, szc - sh / 2.0 - 0.19), (sw + 0.55, 0.30, 0.08))
    B.box(gt, "gold", (cx - sw / 2.0 - 0.20, gy, szc), (0.08, 0.30, sh + 0.30))
    B.box(gt, "gold", (cx + sw / 2.0 + 0.20, gy, szc), (0.08, 0.30, sh + 0.30))
    B.panel(gt, "sign_autostand", (cx, gy - 0.126, szc), sw, sh, "south", offset=0.008)
    B.panel(gt, "sign_autostand", (cx, gy + 0.126, szc), sw, sh, "north", offset=0.008)
    # small vertical traffic-style sign board near east approach
    B.tube(gt, "metal_dark", (-5.2, -39.0, zs), (-5.2, -39.0, zs + 2.6), 0.05, sides=8)
    B.box(gt, "yellow", (-5.2, -39.0, zs + 2.35), (0.76, 0.07, 0.76))
    B.box(gt, "black", (-5.2, -39.045, zs + 2.35), (0.60, 0.03, 0.60))
    B.box(gt, "yellow", (-5.2, -39.065, zs + 2.35), (0.44, 0.02, 0.44))
    add_marker("MARKER_AutoStand_Entrance", (cx, y0 - 1.4, zs + 0.3), size=0.7, display="ARROWS")
    add_marker("MARKER_AutoStand_Sign", (cx, gy, szc), size=0.7)
    for i, (ax, ay) in enumerate([(nx_list[0], ny), (nx_list[1], ny), (nx_list[2], ny), (nx_list[3], ny),
                                  (nx_list[4], ny), (sx_list[0], sy), (sx_list[1], sy), (sx_list[2], sy), (sx_list[3], sy)], start=1):
        add_marker(f"MARKER_AutoStand_Auto{i:02d}", (ax, ay, zs + 0.3), size=0.35)
    add_marker("MARKER_AutoStand_Taxi1", (-9.85, -41.85, zs + 0.3), size=0.4)
    add_marker("MARKER_AutoStand_Taxi2", (-7.25, -41.85, zs + 0.4), size=0.4)

    # ------------------------------------------------------------------ lights
    lt = "AUTOSTAND_Lamps"
    lamp_specs = [(-27.1, -44.3, 0.0, 1.0, "AutoStand_1"), (-6.9, -44.4, 0.0, 1.0, "AutoStand_2"),
                  (-27.1, -30.8, 2.2, 0.0, "AutoStand_3")]
    for (lx, ly, adx, ady, nm) in lamp_specs:
        streetlight(B, lt, lx, ly, arm_dx=adx, arm_dy=ady, height=5.6, base_z=zs, name=nm)
    add_light("PL_AutoStand_1", (cx - 4.0, cy - 3.0, 5.4), energy=460, color=(1.0, 0.88, 0.72), radius=0.55)
    add_light("PL_AutoStand_2", (cx + 4.5, cy + 2.5, 5.2), energy=420, color=(1.0, 0.88, 0.72), radius=0.55)
    add_light("PL_AutoStand_Shelter", (-25.8, -37.0, 2.7), energy=160, color=(0.92, 0.96, 1.0), radius=0.35)
    add_light("PL_AutoStand_Kiosk", (-8.3, -33.8, 2.3), energy=140, color=(1.0, 0.84, 0.66), radius=0.3)
