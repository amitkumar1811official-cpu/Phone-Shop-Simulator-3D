"""Sunrise Public School — gated campus with two-storey verandah building, playground, stage and flag pole."""
import math
from town_config import FLOOR_TOP
from town_lib import add_marker, add_light
from town_parts import (water_tank, parapet, potted_plant, dustbin, bilingual_sign, gate_pillar, ac_outdoor_unit)
from town_facade import face_box, facade_window, band_rect, railing_straight, drain_pipe

SCHOOL_HI = "सनराइज़ पब्लिक स्कूल"


def _yard_wall(B, ch, p0, p1, h=1.50, mat="brick_red", thick=0.22, z=0.0, pillar_every=4.3):
    (x0, y0), (x1, y1) = p0, p1
    L = math.hypot(x1 - x0, y1 - y0)
    if L < 0.1:
        return
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    if abs(y1 - y0) < 1e-6:
        B.box(ch, mat, (cx, cy, z + h / 2), (L, thick, h), tile=2.0)
        B.box(ch, "concrete", (cx, cy, z + h + 0.035), (L + 0.06, thick + 0.10, 0.07))
    else:
        B.box(ch, mat, (cx, cy, z + h / 2), (thick, L, h), tile=2.0)
        B.box(ch, "concrete", (cx, cy, z + h + 0.035), (thick + 0.10, L + 0.06, 0.07))
    n = max(2, int(round(L / pillar_every)) + 1)
    for i in range(n):
        t = i / (n - 1)
        px, py = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        B.box(ch, "plaster_cream", (px, py, z + (h + 0.2) / 2), (0.36, 0.36, h + 0.2))
        B.box(ch, "concrete", (px, py, z + h + 0.25), (0.46, 0.46, 0.08))


def _gate_leaf(B, ch, hinge, end, z0=0.06, h=1.82, mat="navy", r=0.032):
    (x0, y0), (x1, y1) = hinge, end
    for hz in (0.14, h * 0.55, h - 0.08):
        B.tube(ch, mat, (x0, y0, z0 + hz), (x1, y1, z0 + hz), r * 1.2, sides=6)
    for i in range(9):
        t = i / 8
        px, py = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        B.tube(ch, mat, (px, py, z0 + 0.12), (px, py, z0 + h - 0.06), r, sides=6)
    B.tube(ch, mat, (x0, y0, z0 + 0.02), (x0, y0, z0 + h + 0.04), r * 1.6, sides=6)
    # spear tips
    for i in range(5):
        t = i / 4
        px, py = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        B.box(ch, "gold", (px, py, z0 + h + 0.06), (0.06, 0.06, 0.16), rot=(0, 0.785, 0))


def _door_south(B, ch, x, zbase, y=25.0, w=1.05, h=2.12, mat="darkbrown"):
    B.box(ch, mat, (x, y - 0.045, zbase + h / 2), (w, 0.075, h))
    B.box(ch, "white", (x, y - 0.045, zbase + h + 0.065), (w + 0.26, 0.12, 0.13))
    for sx in (-1, 1):
        B.box(ch, "white", (x + sx * (w / 2 + 0.065), y - 0.04, zbase + h / 2), (0.13, 0.11, h + 0.06))
    B.box(ch, "glass_blue", (x, y - 0.088, zbase + h * 0.72), (w - 0.26, 0.012, h * 0.36))
    B.box(ch, mat, (x, y - 0.092, zbase + h * 0.72), (0.05, 0.018, h * 0.40))
    B.box(ch, "gold", (x + w / 2 - 0.13, y - 0.10, zbase + h * 0.45), (0.04, 0.05, 0.16))


def build_school(B):
    x0, x1, y0, y1 = 110.0, 142.0, 25.0, 38.0
    bx, by = 126.0, 31.5
    zf, zg, z2 = 0.20, 4.10, 7.70

    # ------------------------------------------------------------------ campus boundary & gates
    gw = "SCH_Walls"
    _yard_wall(B, gw, (106.0, 14.0), (142.0, 14.0))
    _yard_wall(B, gw, (142.0, 14.0), (142.0, 38.0))
    _yard_wall(B, gw, (142.0, 38.0), (106.0, 38.0))
    _yard_wall(B, gw, (106.0, 38.0), (106.0, 23.15))
    _yard_wall(B, gw, (106.0, 17.85), (106.0, 14.0))
    gate_pillar(B, "SCH_Gate", 106.0, 17.85, 0.0, h=2.55, mat="plaster_cream", lamp=True)
    gate_pillar(B, "SCH_Gate", 106.0, 23.15, 0.0, h=2.55, mat="plaster_cream", lamp=True)
    # name plate on south gate pillar + open iron leaves
    B.panel("SCH_Signs", "sign_school", (106.0, 22.78, 1.0), 0.0, 0.0, "west", offset=0.0) if False else None
    _gate_leaf(B, "SCH_Gates", (106.12, 18.25), (108.30, 19.20))
    _gate_leaf(B, "SCH_Gates", (106.12, 22.75), (108.30, 21.80))
    # paved entrance ramp from road edge into campus
    B.box("SCH_Ground", "concrete", (107.6, 20.5, 0.03), (3.2, 4.9, 0.06), tile=3.0)
    B.box("SCH_Ground", "tile_terrace", (107.6, 20.5, 0.062), (2.9, 4.7, 0.012), tile=2.0)

    # ------------------------------------------------------------------ playground
    gr = "SCH_Playground"
    B.box(gr, "dirt", (124.2, 19.5, 0.028), (34.4, 10.7, 0.056))
    B.box(gr, "concrete", (124.0, 19.6, 0.036), (16.6, 8.4, 0.05), tile=3.0)
    # court boundary lines
    for yy in (15.55, 23.65):
        B.box(gr, "road_white", (124.0, yy, 0.064), (16.2, 0.08, 0.01))
    for xx in (115.9, 132.1):
        B.box(gr, "road_white", (xx, 19.6, 0.064), (0.08, 8.1, 0.01))
    B.box(gr, "road_yellow", (124.0, 19.6, 0.064), (0.08, 8.1, 0.01))
    # assembly stage (SW corner) with steps
    st = "SCH_Stage"
    B.box(st, "concrete", (113.0, 16.6, 0.27), (4.5, 2.7, 0.42), tile=2.5)
    B.box(st, "plaster_red", (113.0, 16.6, 0.485), (4.56, 2.76, 0.04))
    B.box(st, "concrete", (115.6, 16.6, 0.175), (0.75, 1.9, 0.23))
    B.box(st, "plaster_blue", (111.6, 16.6, 1.0), (0.10, 1.2, 0.62)) if False else None
    # flag pole on stage
    fl = "SCH_Flag"
    B.cyl(fl, "concrete", (112.0, 17.4, 0.50), 0.22, 0.28, sides=12)
    B.tube(fl, "chrome", (112.0, 17.4, 0.50), (112.0, 17.4, 10.35), 0.065, sides=10)
    B.sphere(fl, "gold", (112.0, 17.4, 10.42), 0.12, segs=8, rings=5)
    for col, zz in (("orange", 9.72), ("white", 9.12), ("green", 8.52)):
        B.box(fl, col, (113.28, 17.4, zz), (2.5, 0.035, 0.60), rot=(0, -0.03, 0))
    B.cyl(fl, "navy", (113.28, 17.36, 9.12), 0.24, 0.02, sides=14, axis="y") if False else None
    B.box(fl, "navy", (113.28, 17.375, 9.12), (0.24, 0.012, 0.24), rot=(0, 0.785, 0))
    B.box(fl, "navy", (113.28, 17.375, 9.12), (0.24, 0.012, 0.24))

    # basketball hoop (east side of court)
    bb = "SCH_Basketball"
    B.cyl(bb, "concrete", (135.8, 19.6, 0.06), 0.26, 0.18, sides=10)
    B.tube(bb, "metal_dark", (135.8, 19.6, 0.12), (135.8, 19.6, 3.60), 0.075, sides=8)
    B.tube(bb, "metal_dark", (135.8, 19.6, 3.46), (134.56, 19.6, 3.46), 0.055, sides=8)
    B.tube(bb, "metal_dark", (135.8, 19.6, 3.0), (134.7, 19.6, 3.36), 0.04, sides=8)
    B.box(bb, "white", (134.62, 19.6, 3.50), (0.07, 1.55, 1.08))
    B.box(bb, "navy", (134.62, 19.6, 3.50), (0.075, 1.63, 0.08))
    B.box(bb, "navy", (134.62, 19.6, 3.50), (0.075, 0.08, 1.16))
    for (dy_, dz_) in ((0.0, 0.20), (0.0, -0.20), (0.26, 0.0), (-0.26, 0.0)):
        B.box(bb, "red", (134.578, 19.6 + dy_, 3.42 + dz_), (0.02, 0.55 if dy_ == 0 else 0.045,
                                                             0.045 if dz_ == 0 else 0.44))
    cxr, cyr, czr, rr = 134.02, 19.6, 3.14, 0.23
    segs = 10
    for i in range(segs):
        a0, a1 = i * 2 * math.pi / segs, (i + 1) * 2 * math.pi / segs
        B.tube(bb, "orange", (cxr + math.cos(a0) * rr, cyr + math.sin(a0) * rr, czr),
               (cxr + math.cos(a1) * rr, cyr + math.sin(a1) * rr, czr), 0.022, sides=6)
    for i in range(6):
        a = i * 2 * math.pi / 6
        B.tube(bb, "white", (cxr + math.cos(a) * rr, cyr + math.sin(a) * rr, czr - 0.01),
               (cxr + math.cos(a) * 0.13, cyr + math.sin(a) * 0.13, czr - 0.36), 0.012, sides=5)

    # ------------------------------------------------------------------ school building
    B.box("SCH_Plinth", "concrete", (bx, 31.35, 0.09), (32.6, 13.5, 0.18), tile=3.0)
    B.box("SCH_Ground", "plaster_yellow", (bx, by, (zf + zg) / 2), (32.0, 13.0, zg - zf), tile=3.0)
    B.box("SCH_Upper", "plaster_sand", (bx, by, (zg + z2) / 2), (32.0, 13.0, z2 - zg), tile=3.0)
    B.box("SCH_Bands", "plaster_white", (bx, by, zf + 0.11), (32.08, 13.08, 0.22))
    band_rect(B, "SCH_Bands", "concrete", x0, x1, y0, y1, zg + 0.10, 0.22, out=0.10, tile=2.0)
    band_rect(B, "SCH_Bands", "plaster_white", x0, x1, y0, y1, 7.36, 0.16, out=0.06)
    band_rect(B, "SCH_Bands", "concrete", x0, x1, y0, y1, z2 - 0.09, 0.24, out=0.13, tile=2.0)
    # first-floor balcony slab, support pillars, railing
    bl = "SCH_Balcony"
    B.box(bl, "concrete", (bx, 24.21, 4.095), (32.6, 1.68, 0.13), tile=3.0)
    B.box(bl, "navy", (bx, 23.395, 4.02), (32.6, 0.10, 0.36))
    B.box(bl, "gold", (bx, 23.34, 4.14), (32.6, 0.025, 0.045))
    for px in (111.2, 120.9, 131.1, 140.8):
        B.box(bl, "plaster_cream", (px, 24.28, 2.04), (0.30, 0.30, 3.96), tile=2.0)
        B.box(bl, "concrete", (px, 24.28, 0.26), (0.42, 0.42, 0.40))
    railing_straight(B, "SCH_Railing", "navy", (110.25, 23.44), (141.75, 23.44), 4.16, h=0.95, spacing=0.95, r=0.032)
    railing_straight(B, "SCH_Railing", "navy", (110.25, 23.44), (110.25, 25.0), 4.16, h=0.95, spacing=0.9, r=0.032)
    railing_straight(B, "SCH_Railing", "navy", (141.75, 23.44), (141.75, 25.0), 4.16, h=0.95, spacing=0.9, r=0.032)
    # first-floor doors & windows (south facade)
    for dx_ in (120.6, 131.4):
        _door_south(B, "SCH_Doors", dx_, 4.165, y=25.0, w=1.05, h=2.12)
    for xw in (113.6, 118.2, 123.0, 129.0, 133.8, 138.4):
        facade_window(B, "SCH_Windows", xw, y0, 6.08, 3.0, 1.82, "south", frame="white", glass="glass_blue",
                      bars=False, transom=True, sill=True, sill_mat="concrete")
    # ground-floor windows & main entrance (south facade)
    for xw in (113.8, 118.4, 134.2, 138.8):
        facade_window(B, "SCH_Windows", xw, y0, 2.06, 3.0, 1.90, "south", frame="white", glass="glass_blue",
                      bars=True, transom=True, sill=True, sill_mat="concrete", bar_mat="navy")
    en = "SCH_Entrance"
    for sx in (-1, 1):
        px = 126.0 + sx * 0.77
        B.box(en, "darkbrown", (px, 24.955, 1.58), (1.46, 0.08, 2.76))
        B.box(en, "glass_blue", (px, 24.905, 2.10), (1.02, 0.014, 1.12))
        B.box(en, "darkbrown", (px, 24.90, 2.10), (0.07, 0.02, 1.18))
        B.box(en, "glass_blue", (px, 24.905, 2.80), (1.02, 0.014, 0.30))
        B.box(en, "chrome", (126.0 + sx * 0.14, 24.88, 1.42), (0.045, 0.05, 0.24))
    B.box(en, "white", (126.0, 24.95, 3.03), (3.46, 0.18, 0.16))
    for sx in (-1, 1):
        B.box(en, "white", (126.0 + sx * 1.75, 24.96, 1.62), (0.16, 0.16, 2.86))
    B.box(en, "road_yellow", (126.0, 24.94, 0.208), (3.1, 0.45, 0.012))
    # portico canopy + pillars + steps
    po = "SCH_Portico"
    B.box(po, "white", (126.0, 23.85, 3.62), (8.7, 2.6, 0.18), tile=2.5)
    B.box(po, "plaster_blue", (126.0, 26.0 - 3.42, 3.62), (8.8, 0.10, 0.28))
    B.box(po, "gold", (126.0, 22.54, 3.50), (8.8, 0.035, 0.045))
    for px in (122.1, 129.9):
        B.box(po, "plaster_cream", (px, 22.85, 1.86), (0.36, 0.36, 3.60), tile=2.0)
        B.box(po, "navy", (px, 22.85, 0.34), (0.42, 0.42, 0.52))
        B.box(po, "concrete", (px, 22.85, 3.55), (0.48, 0.48, 0.14))
    for xx in (124.0, 128.0):
        B.box(po, "emit_warm", (xx, 23.95, 3.515), (1.4, 0.28, 0.03))
    B.box(po, "concrete", (126.0, 24.42, 0.095), (4.8, 0.46, 0.07), tile=2.0)
    B.box(po, "concrete", (126.0, 24.76, 0.13), (4.8, 0.46, 0.14), tile=2.0)
    # school gate awning emblem above main door
    add_marker("MARKER_School_Canopy", (126.0, 23.8, 4.1), size=0.5)

    # west wall name sign (faces East Road) + ground windows
    bilingual_sign(B, "SCH_Signs", "sign_school", (x0, 31.3, 6.25), 10.4, 1.10, facing="west",
                   backing="navy", hindi=SCHOOL_HI, hindi_band=0.38, hindi_size=0.28,
                   hindi_mat="hindi_white", trim="yellow", trim_t=0.055)
    for yw in (27.9, 35.0):
        facade_window(B, "SCH_Windows", x0, yw, 2.12, 2.4, 1.8, "west", frame="white", glass="glass_blue",
                      bars=True, transom=True, sill=True, sill_mat="concrete", bar_mat="navy")
    # east & north elevations
    for zc, bars in ((2.10, True), (6.08, False)):
        for yw in (28.4, 31.8, 35.2):
            facade_window(B, "SCH_Windows", x1, yw, zc, 2.6, 1.82, "east", frame="white", glass="glass_blue",
                          bars=bars, transom=True, sill=True, sill_mat="concrete", bar_mat="navy")
        for xw in (114.5, 119.3, 133.5, 138.3):
            facade_window(B, "SCH_Windows", xw, y1, zc, 2.8, 1.82, "north", frame="white", glass="glass_blue",
                          bars=bars, transom=True, sill=True, sill_mat="concrete", bar_mat="navy")

    # ------------------------------------------------------------------ rooftop
    zt = z2 + 0.18
    ro = "SCH_Roof"
    B.box(ro, "roof_concrete", (bx, by, z2 + 0.09), (32.4, 13.4, 0.18), tile=4.0)
    parapet(B, ro, x0 - 0.1, x1 + 0.1, y0 - 0.1, y1 + 0.1, zt, "plaster_sand", h=0.72, t=0.18)
    # rooftop school sign facing the playground / south
    bilingual_sign(B, "SCH_RoofSign", "sign_school", (126.0, 25.0, 8.92), 12.5, 1.32, facing="south",
                   backing="navy", hindi=SCHOOL_HI, hindi_band=0.40, hindi_size=0.29,
                   hindi_mat="hindi_white", trim="yellow", trim_t=0.055)
    for px in (121.0, 124.3, 127.7, 131.0):
        B.tube("SCH_RoofSign", "metal_dark", (px, 25.20, zt - 0.05), (px, 25.20, 9.55), 0.075, sides=8)
    for pz in (8.35, 9.40):
        B.box("SCH_RoofSign", "metal_dark", (126.0, 25.20, pz), (10.6, 0.08, 0.08))
    # mumty
    mu = "SCH_RoofTop"
    B.box(mu, "plaster_yellow", (113.2, 35.8, zt + 1.12), (3.3, 2.7, 2.24), tile=3.0)
    B.box(mu, "roof_concrete", (113.2, 35.8, zt + 2.31), (3.7, 3.1, 0.15), tile=3.0)
    B.box(mu, "darkbrown", (113.2, 34.42, zt + 0.92), (0.92, 0.08, 1.84))
    B.box(mu, "chrome", (113.50, 34.37, zt + 0.92), (0.045, 0.045, 0.15))
    B.box(mu, "concrete", (113.2, 34.2, zt + 0.10), (1.3, 0.5, 0.20))
    water_tank(B, mu, 137.6, 36.0, zt, "black", r=1.20, h=1.80)
    water_tank(B, mu, 134.2, 36.0, zt, "black", r=1.20, h=1.80)
    for r in range(2):
        for c in range(3):
            px, py = 130.4 + c * 2.15, 27.6 + r * 3.0
            for sy in (-1, 1):
                B.box(mu, "metal_dark", (px, py + sy * 0.82, zt + 0.42), (0.07, 0.07, 0.84))
            B.box(mu, "solar", (px, py, zt + 0.92), (1.9, 1.7, 0.06), rot=(0.42, 0, 0))
    for k in range(2):
        B.box(mu, "lightgrey", (121.0 + k * 3.0, 36.4, zt + 0.65), (2.0, 1.5, 1.30))
        B.cyl(mu, "metal_dark", (121.0 + k * 3.0, 36.4, zt + 1.30), 0.50, 0.12, sides=12)

    # ------------------------------------------------------------------ extras & greenery
    ex = "SCH_Extras"
    for xx in (117.0, 135.0):
        ac_outdoor_unit(B, ex, xx, 38.20, 5.95, "north")
    ac_outdoor_unit(B, ex, 110.22, 29.0, 2.4, "west") if False else None
    for (dx_, dy_) in ((x0 - 0.06, y0 - 0.06), (x1 + 0.06, y0 - 0.06), (x1 + 0.06, y1 + 0.06)):
        drain_pipe(B, ex, dx_, dy_, 0.1, z2 + 0.1, "lightgrey", 0.06)
    # potted plants at entrance, bins, tree near gate
    for px, py, sc, sd in ((124.4, 24.45, 1.25, 21), (127.6, 24.45, 1.25, 22), (110.9, 24.4, 1.5, 23)):
        potted_plant(B, ex, px, py, 0.18 if py > 24 else 0.06, sc, "green", sd)
    dustbin(B, ex, 123.3, 24.2, 0.06, "green")
    dustbin(B, ex, 128.7, 24.2, 0.06, "blue")
    # planter strips along outer courtyard east wall
    B.box(ex, "brick_red", (141.2, 27.4, 0.19), (1.0, 5.0, 0.30))
    B.box(ex, "soil", (141.2, 27.4, 0.35), (0.82, 4.8, 0.05))
    for k in range(4):
        B.sphere(ex, "leaf_light" if k % 2 else "leaf", (141.2, 25.45 + k * 1.3, 0.52), (0.38, 0.42, 0.32), segs=6, rings=3)

    # ------------------------------------------------------------------ markers & preview lights
    add_marker("MARKER_School_Gate", (104.0, 20.5, 0.22), size=0.8, display="ARROWS")
    add_marker("MARKER_School_Playground", (124.0, 19.6, 0.10), size=0.75)
    add_marker("MARKER_School_Entrance", (126.0, 23.6, 0.10), size=0.6, display="ARROWS")
    add_marker("MARKER_School_Stage", (113.0, 16.6, 0.52), size=0.5)
    add_marker("MARKER_School_Flag", (112.0, 17.4, 0.55), size=0.45)
    add_marker("MARKER_School_Basketball", (133.8, 19.6, 0.10), size=0.5)
    add_marker("MARKER_School_Sign", (109.7, 31.3, 6.25), size=0.5)
    add_marker("MARKER_School_GatePillarN", (106.0, 23.4, 1.2), size=0.35)
    add_marker("MARKER_School_GatePillarS", (106.0, 17.6, 1.2), size=0.35)
    add_marker("LIGHT_School_Canopy1", (124.0, 23.9, 3.25), col_name="12_LightPositions", size=0.28, display="SPHERE")
    add_marker("LIGHT_School_Canopy2", (128.0, 23.9, 3.25), col_name="12_LightPositions", size=0.28, display="SPHERE")
    add_marker("LIGHT_School_Gate", (106.0, 17.85, 2.95), col_name="12_LightPositions", size=0.28, display="SPHERE")
    add_marker("LIGHT_School_Gate2", (106.0, 23.15, 2.95), col_name="12_LightPositions", size=0.28, display="SPHERE")
    add_light("PL_School_Canopy", (126.0, 23.8, 3.2), energy=320, color=(1.0, 0.88, 0.72), radius=0.45)
    add_light("PL_School_Gate", (104.2, 20.5, 3.0), energy=200, color=(1.0, 0.86, 0.68), radius=0.4)
