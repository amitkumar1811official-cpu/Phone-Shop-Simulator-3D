"""Low-rise residential row houses filling leftover frontages of the town."""
import math
import random
from town_lib import add_marker

WALL_COLOURS = ["plaster_cream", "plaster_peach", "plaster_mint", "plaster_sky", "plaster_lemon",
                "plaster_lavender", "plaster_pink", "plaster_ochre", "plaster_terracotta", "plaster_blue",
                "plaster_sand", "plaster_white"]
ACCENT_COLOURS = ["teal", "maroon", "navy", "green", "red", "purple", "plaster_terracotta", "plaster_ochre"]


def _row_house(B, ch, s_c, W, front, D, facing, storeys, seed, z=0.0):
    """Build one row house. Facade lies on the `front` plane (y for south/north, x for east/west),
    spanning `s_c +- W/2` along X (south/north) or Y (east/west); body extends D behind it."""
    rng = random.Random(seed * 7919 + storeys * 97 + int(W * 100))
    if facing == "south":
        def P(s, v, zz): return (s, front + v, zz)
        def S(a, b, c): return (a, b, c)
    elif facing == "north":
        def P(s, v, zz): return (s, front - v, zz)
        def S(a, b, c): return (a, b, c)
    elif facing == "east":
        def P(s, v, zz): return (front - v, s, zz)
        def S(a, b, c): return (b, a, c)
    else:  # west
        def P(s, v, zz): return (front + v, s, zz)
        def S(a, b, c): return (b, a, c)

    def bx(mat, s, v, zz, a, b, c, tile=None):
        B.box(ch, mat, P(s, v, zz), S(a, b, c), tile=tile)

    wall = WALL_COLOURS[(seed + storeys) % len(WALL_COLOURS)]
    accent = ACCENT_COLOURS[seed % len(ACCENT_COLOURS)]
    accent2 = ACCENT_COLOURS[(seed + 3) % len(ACCENT_COLOURS)]
    frame = rng.choice(["wood_dark", "white", "green", "navy"])
    gf_h = 3.05
    fl_h = 2.95
    z_pl = z + 0.32
    ztop = z_pl + gf_h + (storeys - 1) * fl_h

    # ---- plinth + front steps
    bx("concrete", s_c, (D - 0.55) / 2.0, z + 0.16, W, D + 0.55, 0.32, tile=2.0)
    step_x = s_c - W * 0.20
    bx("concrete", step_x, -0.70, z + 0.07, 1.45, 0.34, 0.14)
    bx("stone_cladding", step_x, -0.52, z + 0.20, 1.35, 0.30, 0.12)

    # ---- main body
    bx(wall, s_c, D / 2.0, (z_pl + ztop) / 2.0, W, D, ztop - z_pl, tile=2.5)
    # plinth band
    bx("plaster_grey", s_c, -0.035, z_pl + 0.20, W, 0.09, 0.44)
    # floor bands
    for f in range(1, storeys):
        zf = z_pl + gf_h + (f - 1) * fl_h
        bx(accent, s_c, -0.045, zf - 0.03, W, 0.12, 0.11)
        bx(wall, s_c, -0.06, zf + 0.06, W, 0.14, 0.07)
    # top cornice
    bx(accent, s_c, -0.08, ztop - 0.05, W + 0.02, 0.20, 0.14)
    bx("concrete", s_c, -0.14, ztop + 0.01, W + 0.04, 0.30, 0.08)

    # ---- roof slab + parapet
    zr = ztop + 0.10
    bx("concrete", s_c, D / 2.0 - 0.05, zr, W + 0.08, D + 0.42, 0.14, tile=2.0)
    ph = 0.62
    zpp = zr + 0.07 + ph / 2.0
    bx(wall, s_c, -0.24, zpp, W + 0.08, 0.15, ph, tile=2.0)
    bx(wall, s_c, D + 0.14, zpp, W + 0.08, 0.15, ph, tile=2.0)
    bx(wall, s_c - W / 2.0 - 0.0, D / 2.0 - 0.05, zpp, 0.15, D + 0.30, ph, tile=2.0)
    bx(wall, s_c + W / 2.0 + 0.0, D / 2.0 - 0.05, zpp, 0.15, D + 0.30, ph, tile=2.0)
    zcp = zr + 0.07 + ph + 0.03
    bx("concrete", s_c, -0.24, zcp, W + 0.14, 0.24, 0.07)
    bx("concrete", s_c, D + 0.14, zcp, W + 0.14, 0.24, 0.07)
    bx("concrete", s_c - W / 2.0, D / 2.0 - 0.05, zcp, 0.24, D + 0.44, 0.07)
    bx("concrete", s_c + W / 2.0, D / 2.0 - 0.05, zcp, 0.24, D + 0.44, 0.07)

    # ---- staircase mumty + water tank
    mw = min(2.3, W * 0.38)
    mv = D * 0.66
    ms = s_c - W * 0.20
    bx(wall, ms, mv, zr + 0.07 + 0.75, mw, 2.5, 1.50, tile=2.0)
    bx("concrete", ms, mv, zr + 0.07 + 1.56, mw + 0.28, 2.78, 0.12, tile=1.5)
    bx("teal", ms, mv - 1.27, zr + 0.07 + 0.72, 0.72, 0.05, 1.36)   # mumty door on front
    if seed % 2 == 0:
        tx, ty, tz = P(s_c + W * 0.20, D * 0.38, zr + 0.07)
        bx("concrete", s_c + W * 0.20, D * 0.38, zr + 0.14, 1.15, 1.15, 0.16)
        B.cyl(ch, "black", (tx, ty, tz + 0.18), 0.55, 0.92, sides=10)
        B.cyl(ch, "black", (tx, ty, tz + 1.10), 0.57, 0.06, sides=10)
    # dish antenna on some roofs
    if seed % 3 == 0:
        px, py, pz = P(s_c + W / 2.0 - 0.55, D - 1.2, zr + 0.07)
        B.tube(ch, "metal_dark", (px, py, pz), (px, py, pz + 0.85), 0.035, sides=6)
        ax, ay, az = P(s_c + W / 2.0 - 0.55, D - 1.05, pz + 0.85)
        B.box(ch, "lightgrey", (ax, ay, az), (S(0.62, 0.05, 0.62) if facing in ("south", "north") else S(0.62, 0.05, 0.62)), rot=None) if False else None
        if facing in ("south", "north"):
            B.box(ch, "lightgrey", (ax, ay, az), (0.62, 0.06, 0.62), rot=(-0.5, 0, 0))
        else:
            B.box(ch, "lightgrey", (ax, ay, az), (0.06, 0.62, 0.62), rot=(0, 0.5, 0))

    # ---- facade helpers
    def win(s, zc, w, h, chhajja=True, bars=True, f_mat=None):
        fm = f_mat or frame
        # glass pane slightly recessed
        bx("glass", s, 0.015, zc, w - 0.06, 0.05, h - 0.06)
        # outer frame
        bx(fm, s, -0.025, zc + h / 2.0 + 0.035, w + 0.18, 0.12, 0.09)
        bx(fm, s, -0.025, zc - h / 2.0 - 0.035, w + 0.18, 0.12, 0.09)
        bx(fm, s - w / 2.0 - 0.035, -0.025, zc, 0.09, 0.12, h)
        bx(fm, s + w / 2.0 + 0.035, -0.025, zc, 0.09, 0.12, h)
        bx(fm, s, -0.02, zc, 0.055, 0.10, h)
        # horizontal transom
        bx(fm, s, -0.02, zc + h * 0.22, w, 0.10, 0.045)
        if bars:
            nb = 3 if w > 0.95 else 2
            for k in range(nb):
                bs = s - w / 2.0 + (k + 0.5) * w / nb
                bx("darkgrey", bs, -0.075, zc, 0.022, 0.022, h - 0.04)
        # sill
        bx("concrete", s, -0.12, zc - h / 2.0 - 0.10, w + 0.32, 0.34, 0.075)
        if chhajja:
            bx("concrete", s, -0.24, zc + h / 2.0 + 0.14, w + 0.46, 0.56, 0.075)
            bx(accent2, s, -0.50, zc + h / 2.0 + 0.10, w + 0.46, 0.035, 0.10)

    def door(s, zbase, w=1.02, h=2.10, mat="wood"):
        zc = zbase + h / 2.0
        bx("darkbrown", s, 0.02, zc, w, 0.06, h)
        bx(mat, s, -0.01, zc, w - 0.14, 0.07, h - 0.10)
        # panels
        bx("darkbrown", s, -0.05, zc + h * 0.22, w - 0.34, 0.03, h * 0.36)
        bx("darkbrown", s, -0.05, zc - h * 0.24, w - 0.34, 0.03, h * 0.30)
        # frame
        bx("white", s - w / 2.0 - 0.045, -0.02, zc, 0.10, 0.12, h + 0.10)
        bx("white", s + w / 2.0 + 0.045, -0.02, zc, 0.10, 0.12, h + 0.10)
        bx("white", s, -0.02, zbase + h + 0.06, w + 0.20, 0.12, 0.10)
        # handle
        bx("chrome", s + w * 0.30, -0.075, zbase + 1.02, 0.045, 0.05, 0.15)
        # chhajja above the door
        bx("concrete", s, -0.25, zbase + h + 0.26, w + 0.48, 0.58, 0.08)
        bx(accent2, s, -0.51, zbase + h + 0.22, w + 0.48, 0.035, 0.11)

    # ---- ground floor: door + window + nameplate
    gz = z_pl
    door(s_c - W * 0.20, gz)
    bx("navy", s_c - W * 0.20 + 0.78, -0.045, gz + 1.92, 0.36, 0.035, 0.18)
    bx("gold", s_c - W * 0.20 + 0.78, -0.065, gz + 1.99, 0.30, 0.012, 0.02)
    bx("white", s_c - W * 0.20 + 0.78, -0.065, gz + 1.88, 0.26, 0.012, 0.03)
    gwin_s = s_c + W * 0.16
    gwin_w = min(1.35, W * 0.30)
    win(gwin_s, gz + 1.55, gwin_w, 1.22)
    # small vent / AC outdoor unit for some
    if seed % 4 == 1:
        bx("lightgrey", s_c + W * 0.30, -0.20, gz + 2.60, 0.72, 0.38, 0.50)
        bx("metal_dark", s_c + W * 0.30, -0.39, gz + 2.60, 0.60, 0.02, 0.06)

    # ---- upper floors
    for f in range(1, storeys):
        zb = z_pl + gf_h + (f - 1) * fl_h
        has_balcony = ((seed + f * 3) % 4) != 0
        if has_balcony:
            bcy = zb + 0.12
            bw = W * 0.66
            bs = s_c + 0.02 * W
            bd = 0.92
            # slab
            bx("concrete", bs, -bd / 2.0 + 0.02, bcy, bw, bd + 0.06, 0.12, tile=1.5)
            bx(accent, bs, -bd + 0.0, bcy - 0.075, bw + 0.04, 0.08, 0.10)
            # railing: top rail, mid rail, posts
            rz = bcy + 0.06
            bx("metal_dark", bs, -bd - 0.02, rz + 0.92, bw + 0.06, 0.05, 0.055)
            bx("metal_dark", bs, -bd - 0.02, rz + 0.56, bw + 0.06, 0.04, 0.04)
            bx("metal_dark", bs, -bd - 0.02, rz + 0.22, bw + 0.06, 0.04, 0.04)
            np_ = 5
            for k in range(np_):
                ps = bs - bw / 2.0 + k * bw / (np_ - 1)
                bx("metal_dark", ps, -bd - 0.02, rz + 0.47, 0.045, 0.045, 0.94)
            for sgn in (-1, 1):
                ps = bs + sgn * bw / 2.0
                bx("metal_dark", ps, -bd / 2.0, rz + 0.92, 0.05, bd + 0.04, 0.055)
                bx("metal_dark", ps, -bd / 2.0, rz + 0.56, 0.04, bd + 0.04, 0.04)
                bx("metal_dark", ps, -bd / 2.0, rz + 0.22, 0.04, bd + 0.04, 0.04)
            # balcony door + window behind
            bzc = zb + 1.18
            bx("darkbrown", bs - bw * 0.22, 0.02, bzc, 0.95, 0.06, 2.02)
            bx("wood", bs - bw * 0.22, -0.01, bzc, 0.81, 0.07, 1.92)
            bx("glass_dark", bs - bw * 0.22, -0.055, bzc + 0.35, 0.58, 0.03, 0.95)
            bx("white", bs - bw * 0.22 - 0.52, -0.02, bzc, 0.09, 0.11, 2.08)
            bx("white", bs - bw * 0.22 + 0.52, -0.02, bzc, 0.09, 0.11, 2.08)
            bx("white", bs - bw * 0.22, -0.02, bzc + 1.06, 1.12, 0.11, 0.09)
            win(bs + bw * 0.25, zb + 1.62, min(0.95, bw * 0.30), 1.10, chhajja=False, bars=True)
        else:
            win(s_c - W * 0.22, zb + 1.62, min(1.15, W * 0.26), 1.20, chhajja=True)
            win(s_c + W * 0.20, zb + 1.62, min(1.15, W * 0.26), 1.20, chhajja=True)
        # small accent strip / jaali on some
        if (seed + f) % 3 == 0 and not has_balcony:
            bx(accent, s_c, -0.04, zb + fl_h - 0.18, W, 0.08, 0.16)
            for k in range(5):
                bx("plaster_white", s_c - W * 0.32 + k * W * 0.16, -0.085, zb + fl_h - 0.18, 0.10, 0.02, 0.10)
    return {"wall": wall, "top": ztop + 0.9}


def _row_block(B, ch, span0, span1, front, D, facing, storeys_list, seed):
    n = len(storeys_list)
    uw = (span1 - span0) / n
    for i, st in enumerate(storeys_list):
        sc = span0 + (i + 0.5) * uw
        _row_house(B, ch, sc, uw, front, D, facing, st, seed + i * 13, z=0.0)
    # marker at block facade centre
    cx = (span0 + span1) / 2.0
    if facing in ("south", "north"):
        add_marker(f"MARKER_{ch}", (cx, front, 0.35), size=0.6)
    else:
        add_marker(f"MARKER_{ch}", (front, cx, 0.35), size=0.6)


def build_rowhouses(B):
    blocks = [
        # chunk, span0, span1, front, depth, facing, storeys per unit, seed
        ("ROWH_MainSouthW", -149.5, -134.0, -12.6, 13.0, "north", [2, 3], 11),
        ("ROWH_MainNorthGap", 27.5, 33.6, 11.8, 12.5, "south", [3], 21),
        ("ROWH_StationWest", -12.0, 12.4, -98.0, 12.0, "east", [2, 3, 3], 31),
        ("ROWH_StationGap", 31.8, 39.8, -98.0, 11.0, "east", [3], 41),
        ("ROWH_MarketSouth", -64.0, -50.0, 8.55, 13.0, "east", [3, 2], 51),
        ("ROWH_MarketNorth", 39.5, 66.0, 8.55, 15.0, "east", [2, 3, 3], 61),
        ("ROWH_NRingWest", -97.0, -72.5, 68.2, 11.8, "north", [2, 3, 2], 71),
        ("ROWH_NRingEast", -44.0, 26.0, 68.2, 11.8, "north", [3, 2, 3, 2, 3, 3, 2, 3], 81),
    ]
    for (ch, s0, s1, front, D, facing, st, seed) in blocks:
        _row_block(B, ch, s0, s1, front, D, facing, st, seed)

    # approach paving strips from frontage to footpaths
    ap = "ROWH_Approach"
    B.box(ap, "sidewalk", (-141.75, -11.3, 0.032), (15.5, 2.6, 0.064), tile=2.0)
    B.box(ap, "sidewalk", (30.55, 10.9, 0.032), (6.1, 1.8, 0.064), tile=2.0)
    B.box(ap, "sidewalk", (-97.15, 0.2, 0.032), (1.7, 24.4, 0.064), tile=2.0)
    B.box(ap, "sidewalk", (-97.15, 35.8, 0.032), (1.7, 8.0, 0.064), tile=2.0)
    B.box(ap, "sidewalk", (8.82, -57.0, 0.032), (0.58, 14.0, 0.064), tile=2.0)
    B.box(ap, "sidewalk", (8.82, 52.75, 0.032), (0.58, 26.5, 0.064), tile=2.0)
    B.box(ap, "sidewalk", (-84.75, 68.62, 0.032), (24.5, 0.88, 0.064), tile=2.0)
    B.box(ap, "sidewalk", (-9.0, 68.62, 0.032), (70.0, 0.88, 0.064), tile=2.0)
