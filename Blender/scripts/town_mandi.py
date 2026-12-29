"""Nagar Fruit & Vegetable Mandi — gated yard with a twin-row tin-roofed market shed, produce stalls,
weighbridge, office cabin and a delivery truck."""
import math
import random
from town_lib import add_marker, add_light, hindi_text
from town_parts import (potted_plant, dustbin, bilingual_sign, gate_pillar, crate, cardboard_box, tree)
from town_facade import face_box, sign_box, band_rect
from town_vehicle import truck, auto_rickshaw

MANDI_HI = "नगर फल एवं सब्ज़ी मंडी"
BAYS_Y = (-59.6, -54.0, -48.4, -42.8, -37.2, -31.6)
BAY_C = tuple((BAYS_Y[i] + BAYS_Y[i + 1]) / 2 for i in range(5))

# (heap colour, crate colour, name-ish) pairs per stall
STALLS = [
    ("orange", "wood_light"), ("red", "wood_light"), ("green", "green"), ("yellow", "wood_light"), ("lightgreen", "wood_light"),
    ("purple", "blue"), ("pink", "wood_light"), ("white", "wood_light"), ("orange", "wood_light"), ("red", "wood_light"),
]
KURTAS = ["white", "skyblue", "orange", "cream", "teal", "yellow", "plaster_pink", "cream", "white", "skyblue"]


def _heap(B, ch, x, y, z, w, d, col, n=8, r=0.082, seed=1):
    rng = random.Random(seed)
    for _ in range(n):
        px = x + rng.uniform(-w / 2, w / 2)
        py = y + rng.uniform(-d / 2, d / 2)
        rr = r * rng.uniform(0.82, 1.1)
        pz = z + rr * 0.74 + rng.uniform(0.0, 0.03) + (0.035 if rng.random() < 0.28 else 0.0)
        B.sphere(ch, col, (px, py, pz), rr, segs=6, rings=4)


def _sack(B, ch, x, y, z, yaw=0.0, mat="fabric_beige", w=0.72, d=0.44, h=0.30):
    B.sphere(ch, mat, (x, y, z + h / 2), (w / 2, d / 2, h / 2), segs=8, rings=5, rot=(0, 0, yaw))
    B.box(ch, "cream", (x, y, z + h - 0.015), (0.10, 0.05, 0.035), rot=(0, 0, yaw))


def _scale(B, ch, x, y, z, yaw=0.0):
    B.box(ch, "metal_steel", (x, y, z + 0.035), (0.46, 0.40, 0.07), rot=(0, 0, yaw))
    B.box(ch, "white", (x, y, z + 0.085), (0.48, 0.42, 0.035), rot=(0, 0, yaw))
    B.cyl(ch, "black", (x, y, z + 0.10), 0.13, 0.03, sides=12)
    B.cyl(ch, "white", (x, y, z + 0.128), 0.105, 0.012, sides=12)
    B.box(ch, "chrome", (x, y, z + 0.145), (0.016, 0.02, 0.095), rot=(0, 0, yaw))
    B.box(ch, "metal_steel", (x, y + 0.28, z + 0.11), (0.05, 0.16, 0.035))
    B.box(ch, "red", (x, y + 0.28, z + 0.13), (0.06, 0.05, 0.025))


def _vendor(B, ch, x, y, z, facing, kurta, accent):
    """Simple stylised stall-keeper; facing = -1 faces west (-X), +1 faces east (+X)."""
    sx = 0.11 * facing
    # lower dhoti / trousers
    B.box(ch, accent, (x, y, z + 0.56), (0.30, 0.36, 0.86))
    # torso
    B.box(ch, kurta, (x, y, z + 1.20), (0.32, 0.46, 0.56))
    B.box(ch, kurta, (x, y, z + 1.45), (0.34, 0.52, 0.12))
    # arms resting forward toward the counter
    for sy in (-1, 1):
        B.tube(ch, kurta, (x, y + sy * 0.27, z + 1.38), (x + sx * 0.8, y + sy * 0.24, z + 1.08), 0.075, 0.055, sides=6)
        B.sphere(ch, "skin", (x + sx * 0.86, y + sy * 0.24, z + 1.07), 0.055, segs=6, rings=4)
    # neck + head + hair / gamcha
    B.cyl(ch, "skin", (x, y, z + 1.48), 0.065, 0.10, sides=8)
    B.sphere(ch, "skin", (x, y, z + 1.67), (0.125, 0.115, 0.145), segs=8, rings=6)
    B.sphere(ch, "black", (x - 0.02 * facing, y, z + 1.73), (0.128, 0.118, 0.10), segs=8, rings=4)
    if accent in ("orange", "teal", "yellow"):
        # turban / gamcha cap
        B.sphere(ch, accent, (x, y, z + 1.78), (0.135, 0.13, 0.085), segs=8, rings=4)
    # simple moustache
    B.box(ch, "black", (x + sx * 0.6, y, z + 1.625), (0.025, 0.11, 0.028))


def _stall(B, idx, yc, side):
    tag = ("W" if side < 0 else "E") + (str(idx + 1) if side < 0 else str(idx + 1))
    ch = f"MANDI_Stall{tag}"
    col, crate_col = STALLS[idx] if side < 0 else STALLS[9 - idx]
    kurta = KURTAS[idx] if side < 0 else KURTAS[9 - idx]
    accent = ["orange", "teal", "white", "yellow", "skyblue"][idx] if side < 0 else ["teal", "white", "orange", "skyblue", "white"][idx]
    z0 = 0.14
    if side < 0:
        x_front, x_back = 125.9, 114.5
        cc = (125.28 + 124.55) / 2  # counter centre x
        sgn = 1.0  # aisle lies to the east (+X)
    else:
        x_front, x_back = 128.9, 140.0
        cc = (129.52 + 130.25) / 2
        sgn = -1.0  # aisle lies to the west (-X)
    y0, y1 = yc - 2.48, yc + 2.48
    face_dir = "east" if side < 0 else "west"

    # ---- floor mat & counter
    B.box(ch, "tile_terrace", (cc, yc, z0 + 0.012), (1.25, 4.9, 0.02), tile=2.0)
    cw = 1.15
    B.box(ch, "wood_light", (cc, yc, z0 + 0.37), (cw, 4.9, 0.74), tile=1.2)
    B.box(ch, "wood", (cc, yc, z0 + 0.76), (cw + 0.12, 5.02, 0.045), tile=1.2)
    B.box(ch, crate_col if crate_col != "wood_light" else "orange", (cc, yc, z0 + 0.09), (cw + 0.03, 4.92, 0.14))
    # sloped front rack (aisle side) on counter top
    top = z0 + 0.785
    # 3 crates of produce
    for k, dy in enumerate((-1.58, 0.0, 1.58)):
        cy = yc + dy
        crate(B, ch, cc, cy, top, 0.92, 1.34, 0.30, mat=crate_col, yaw=0.0)
        _heap(B, ch, cc, cy, top + 0.30, 0.72, 1.10, col, n=9, r=0.085, seed=idx * 17 + k * 7 + (3 if side > 0 else 0))
        # price tag clipped to the crate front (aisle side)
        tx = cc + sgn * 0.462
        B.box(ch, "white", (tx, cy, top + 0.11), (0.018, 0.46, 0.22))
        B.box(ch, "red", (tx + sgn * 0.011, cy, top + 0.185), (0.012, 0.40, 0.055))
        B.box(ch, "navy", (tx + sgn * 0.011, cy - 0.12, top + 0.09), (0.012, 0.11, 0.055))
        B.box(ch, "navy", (tx + sgn * 0.011, cy + 0.06, top + 0.09), (0.012, 0.20, 0.055))
    # scale on counter corner
    _scale(B, ch, cc, yc + 2.22, top)
    # small change box & paper roll
    B.box(ch, "teal", (cc - 0.25 * (1 if side < 0 else -1), yc - 2.20, top + 0.10), (0.34, 0.34, 0.20))
    B.box(ch, "gold", (cc - 0.25 * (1 if side < 0 else -1), yc - 2.20, top + 0.185), (0.06, 0.36, 0.03))
    B.cyl(ch, "white", (cc + 0.12 * (1 if side < 0 else -1), yc - 2.15, top), 0.075, 0.24, sides=8)

    # ---- vendor
    vx = 124.05 if side < 0 else 130.75
    _vendor(B, ch, vx, yc - 0.25, z0, (-1 if side > 0 else 1), kurta, accent)
    # stool behind vendor
    B.cyl(ch, "wood_light", (vx + (0.42 if side < 0 else -0.42), yc + 0.1, z0), 0.19, 0.045, sides=10)
    B.cyl(ch, "wood_light", (vx + (0.42 if side < 0 else -0.42), yc + 0.1, z0 + 0.045), 0.045, 0.42, sides=8)

    # ---- back storage: stacked crates, sacks, tarped pile
    bx = x_back + (0.95 if side < 0 else -0.95)
    for k, (dy, hgt, m) in enumerate(((yc - 1.55, 0.34, crate_col), (yc - 1.55, 0.70, "wood_light"), (yc + 0.1, 0.34, "orange" if side < 0 else "skyblue"),
                                      (yc + 1.75, 0.36, "wood_light"), (yc + 1.75, 0.72, "yellow" if side < 0 else "red"))):
        crate(B, ch, bx, dy, z0 + hgt - 0.33, 0.74, 1.30, 0.33, mat=m)
    for k in range(2):
        _sack(B, ch, bx - (0.55 if side < 0 else -0.55), yc - 0.55 + k * 0.92, z0, yaw=0.12 - k * 0.2,
              mat="fabric_beige" if k == 0 else "cardboard_plain")
    _sack(B, ch, bx - (0.55 if side < 0 else -0.55), yc + 0.15, z0 + 0.27, yaw=-0.3, mat="fabric_beige")

    # ---- hanging name board + bulb above the stall
    val_y = yc
    vb_x = x_front + sgn * 0.02
    face_box(B, ch, "navy" if idx % 2 else "teal", vb_x, val_y, 2.62,
             4.76, 0.42, face_dir, depth=0.10, out=0.05)
    face_box(B, ch, "gold", vb_x, val_y, 2.425,
             4.76, 0.045, face_dir, depth=0.05, out=0.105)
    for k in range(3):
        face_box(B, ch, "white", vb_x, yc - 1.4 + k * 1.4, 2.62,
                 0.86, 0.17, face_dir, depth=0.02, out=0.11)
    # bulb on flex wire
    lx = x_front + (0.45 if side < 0 else -0.45)
    B.tube(ch, "black", (lx, yc, 3.05), (lx, yc, 4.92), 0.008, sides=4)
    B.cyl(ch, "metal_dark", (lx, yc, 3.02), 0.16, 0.10, sides=10)
    B.sphere(ch, "emit_warm", (lx, yc, 2.96), 0.075, segs=8, rings=5)
    add_marker(f"LIGHT_Mandi_{tag}", (lx, yc, 2.86), col_name="12_LightPositions", size=0.22, display="SPHERE")
    # crates & basket out front on aisle edge (one per stall)
    if idx in (0, 2, 3):
        ocx = x_front + sgn * 0.38
        crate(B, ch, ocx, yc + 1.95, z0, 0.50, 0.72, 0.28, mat="wood_light")
        _heap(B, ch, ocx, yc + 1.95, z0 + 0.28, 0.40, 0.58, col, n=6, r=0.07,
              seed=idx * 5 + (1 if side > 0 else 0))


def build_mandi(B):
    # ------------------------------------------------------------------ yard slab & markings
    B.box("MANDI_Slab", "concrete", (124.2, -45.0, 0.065), (37.6, 34.8, 0.13), tile=3.0)
    B.box("MANDI_Slab", "asphalt", (109.6, -45.2, 0.132), (7.6, 32.8, 0.014), tile=4.0) if False else None
    # internal lane from gate to shed
    B.box("MANDI_Lane", "concrete_dark", (109.9, -45.2, 0.133), (7.2, 33.0, 0.012), tile=3.0)
    for yy in (-57.0, -51.0, -45.0, -39.0, -33.0):
        B.box("MANDI_Lane", "road_yellow", (109.9, yy, 0.141), (6.2, 0.10, 0.010))
    B.box("MANDI_Lane", "road_white", (106.6, -45.0, 0.142), (0.35, 9.0, 0.010))

    # ------------------------------------------------------------------ entrance gate
    gt = "MANDI_Gate"
    gate_pillar(B, gt, 106.1, -49.65, 0.0, h=4.55, mat="plaster_cream", lamp=True)
    gate_pillar(B, gt, 106.1, -40.35, 0.0, h=4.55, mat="plaster_cream", lamp=True)
    for py in (-49.65, -40.35):
        B.box(gt, "yellow", (106.1, py, 4.62), (0.72, 0.72, 0.16))
        B.box(gt, "plaster_cream", (106.1, py, 3.62), (0.60, 0.60, 0.10))
    B.box(gt, "metal_dark", (106.1, -45.0, 4.52), (0.34, 10.1, 0.44))
    B.box(gt, "gold", (105.91, -45.0, 4.32), (0.03, 10.1, 0.045))
    # rolled-up gate leaves hint (open) + side grills
    for yy, L in ((-49.3, 1.1), (-40.7, 1.1)):
        for k in range(6):
            B.tube(gt, "metal_dark", (106.25, yy, 0.35 + k * 0.42), (106.25, yy + (-L if yy < -45 else L), 0.35 + k * 0.42), 0.022, sides=6)
    bilingual_sign(B, gt, "sign_mandi", (105.94, -45.0, 5.46), 8.6, 8.6 / 11.76, facing="west",
                   backing="navy", hindi=MANDI_HI, hindi_band=0.44, hindi_size=0.30,
                   hindi_mat="hindi_white", trim="yellow", trim_t=0.06)
    # open gate wings (swung inward along the lane)
    for sy, yy in ((-1, -49.2), (1, -40.8)):
        B.tube(gt, "metal_dark", (106.25, yy, 0.20), (106.25, yy, 3.95), 0.06, sides=8)
        for k in range(5):
            B.tube(gt, "metal_dark", (106.25, yy, 0.5 + k * 0.72), (109.2, yy - sy * 0.5, 0.5 + k * 0.72), 0.022, sides=6)
        B.tube(gt, "metal_dark", (109.2, yy - sy * 0.5, 0.3), (109.2, yy - sy * 0.5, 3.65), 0.03, sides=6)
    dustbin(B, "MANDI_Gate", 106.9, -49.2, 0.13, "green")
    dustbin(B, "MANDI_Gate", 106.9, -40.8, 0.13, "blue")
    potted_plant(B, "MANDI_Gate", 107.0, -48.4, 0.13, 1.5, "green", 51)
    potted_plant(B, "MANDI_Gate", 107.0, -41.6, 0.13, 1.5, "green", 52)

    # ------------------------------------------------------------------ market shed structure
    z0 = 0.14
    sh = "MANDI_Shed"
    xw, xe, xc = 113.8, 140.2, 127.0
    ys, yn = -60.2, -31.0
    # columns + trusses at bay boundaries
    for bi, yb in enumerate(BAYS_Y):
        for cx in (114.25, 126.05, 128.75, 139.75):
            B.cyl(sh, "concrete", (cx, yb, z0), 0.22, 0.24, sides=10)
            B.tube(sh, "metal_steel", (cx, yb, z0 + 0.2), (cx, yb, 4.0), 0.095, 0.08, sides=8)
        # tie + rafters
        B.tube("MANDI_Truss", "metal_dark", (114.25, yb, 3.92), (139.75, yb, 3.92), 0.06, sides=8)
        B.tube("MANDI_Truss", "metal_dark", (xw - 0.2, yb, 3.98), (xc, yb, 5.10), 0.06, sides=8)
        B.tube("MANDI_Truss", "metal_dark", (xc, yb, 5.10), (xe + 0.2, yb, 3.98), 0.06, sides=8)
        for dx in (-10.5, -7.0, -3.5, 3.5, 7.0, 10.5):
            px = xc + dx
            zt = 3.92 + (13.2 - abs(dx)) / 13.2 * 1.02
            B.tube("MANDI_Truss", "metal_dark", (px, yb, 3.92), (px, yb, zt), 0.038, sides=6)
        for sx in (-1, 1):
            for k in range(4):
                xa = xc + sx * (2.2 + k * 3.4)
                xb = xc + sx * (2.2 + (k + 1) * 3.4)
                za = 3.92 + max(0.0, 0.72 - k * 0.20)
                zb = 3.92 + max(0.05, 0.72 - (k + 1) * 0.20)
                if k % 2 == 0:
                    B.tube("MANDI_Truss", "metal_dark", (xa, yb, 4.20 + (0.4 - k * 0.1)), (xb, yb, 4.35 + (0.4 - k * 0.1)), 0.028, sides=5)
    # eave purlins
    for px in (114.3, 127.0, 139.7):
        B.box("MANDI_Roof", "metal_dark", (px, -45.6, 4.06 if px != 127.0 else 5.15), (0.12, 29.8, 0.10))
    # gabled corrugated roof
    B.gable_roof("MANDI_Roof", "corrugated_grey", xw, xe, ys, yn, 4.08, 1.08, ridge="y", overhang=0.45)
    B.box("MANDI_Roof", "metal_steel", (xc, -45.6, 5.21), (0.44, 30.0, 0.10))
    # translucent skylight strips on both slopes
    rise, half = 1.08, 13.65
    for sx in (-1, 1):
        for off in (4.2, 8.6):
            px = xc + sx * off
            pz = 4.08 + (half - off) / half * rise + 0.045
            ang = sx * math.atan2(rise, half)
            B.box("MANDI_Roof", "glass_blue", (px, -45.6, pz), (0.85, 28.6, 0.03), rot=(0, ang, 0))
    # partitions between stalls + end walls
    for yb in BAYS_Y[1:-1]:
        B.box("MANDI_Partitions", "brick_red", (119.6, yb, z0 + 1.12), (10.0, 0.14, 2.24), tile=2.0)
        B.box("MANDI_Partitions", "brick_red", (135.2, yb, z0 + 1.12), (10.0, 0.14, 2.24), tile=2.0)
        B.box("MANDI_Partitions", "plaster_cream", (119.6, yb, z0 + 2.28), (10.04, 0.20, 0.08))
        B.box("MANDI_Partitions", "plaster_cream", (135.2, yb, z0 + 2.28), (10.04, 0.20, 0.08))
    for yb in (BAYS_Y[0], BAYS_Y[-1]):
        B.box("MANDI_Partitions", "brick_red", (119.6, yb, z0 + 1.14), (10.0, 0.18, 2.28), tile=2.0)
        B.box("MANDI_Partitions", "brick_red", (135.2, yb, z0 + 1.14), (10.0, 0.18, 2.28), tile=2.0)
    # back walls of stalls (brick with plaster dado)
    for (bx, bw) in ((114.42, 0.20), (140.08, 0.20)):
        B.box("MANDI_BackWall", "brick_red", (bx, -45.6, z0 + 1.30), (bw, 28.9, 2.60), tile=2.0)
        B.box("MANDI_BackWall", "plaster_cream", (bx, -45.6, z0 + 2.62), (bw + 0.08, 28.94, 0.08))
    # central aisle paving, drain channel, signboard
    B.box("MANDI_Aisle", "tile_terrace", (127.4, -45.6, z0 + 0.012), (2.42, 28.4, 0.018), tile=2.0)
    for ax in (126.22, 128.58):
        B.box("MANDI_Aisle", "brick_red", (ax, -45.6, z0 + 0.016), (0.14, 28.4, 0.02))
    # overhead aisle direction board hanging from trusses
    B.box("MANDI_Aisle", "navy", (127.4, -45.6, 3.55), (0.08, 5.2, 0.62))
    for i in range(3):
        B.box("MANDI_Aisle", [("orange", "फल"), ("green", "सब्ज़ी"), ("yellow", "प्याज़")][i][0],
              (127.345, -47.3 + i * 1.7, 3.55), (0.02, 1.2, 0.30))
    # front fascia strip facing the road side (west eave)
    B.box("MANDI_Shed", "navy", (xw - 0.5, -45.6, 4.02), (0.10, 29.2, 0.34))
    B.box("MANDI_Shed", "yellow", (xw - 0.56, -45.6, 3.83), (0.04, 29.2, 0.045))
    # gutter & downpipes
    B.box("MANDI_Shed", "metal_steel", (xw - 0.52, -45.6, 3.96), (0.18, 29.8, 0.10))
    for yy in (-59.0, -45.6, -32.2):
        B.tube("MANDI_Shed", "metal_steel", (xw - 0.5, yy, z0), (xw - 0.5, yy, 3.9), 0.06, sides=8)

    # ten stalls
    for i in range(5):
        _stall(B, i, BAY_C[i], -1)
        _stall(B, i, BAY_C[i], 1)

    # ------------------------------------------------------------------ office cabin (NW)
    of = "MANDI_Office"
    ox0, ox1, oy0, oy1 = 107.6, 112.8, -35.8, -29.4
    ocx, ocy = (ox0 + ox1) / 2, (oy0 + oy1) / 2
    B.box("MANDI_OfficePlinth", "concrete", (ocx, ocy, 0.19), (5.5, 6.7, 0.12), tile=2.0)
    B.box(of, "plaster_yellow", (ox0 + 0.1, ocy, 1.84), (0.2, 6.4, 3.18), tile=3.0)
    B.box(of, "plaster_yellow", (ox1 - 0.1, ocy, 1.84), (0.2, 6.4, 3.18), tile=3.0)
    B.box(of, "plaster_yellow", (ocx, oy0 + 0.1, 1.84), (5.0, 0.2, 3.18), tile=3.0)
    B.box(of, "plaster_yellow", (ocx, oy1 - 0.1, 1.84), (5.0, 0.2, 3.18), tile=3.0)
    B.box("MANDI_OfficePlinth", "plaster_white", (ocx, ocy, 3.50), (5.8, 7.1, 0.14), tile=2.0)
    # sloped tin roof
    B.box("MANDI_OfficePlinth", "corrugated_blue", (ocx - 0.12, ocy, 3.78), (6.3, 7.4, 0.07), rot=(0, -0.10, 0))
    B.box("MANDI_OfficePlinth", "metal_dark", (ocx - 3.25, ocy, 3.46), (0.10, 7.4, 0.16))
    # counter window on west face
    face_box(B, of, "darkbrown", ox0, ocy + 0.3, 1.78, 2.6, 1.05, "west", depth=0.08, out=0.04)
    face_box(B, of, "glass", ox0, ocy + 0.3, 1.92, 2.48, 0.76, "west", depth=0.03, out=0.085)
    face_box(B, of, "wood", ox0, ocy + 0.3, 1.20, 3.0, 0.07, "west", depth=0.52, out=0.26)
    face_box(B, of, "navy", ox0, ocy + 0.3, 2.82, 3.6, 0.44, "west", depth=0.12, out=0.06)
    hindi_text("MANDI_OfficeSign", "मंडी कार्यालय", (ox0 - 0.135, ocy + 0.3, 2.82), size=0.27, facing="west",
               mat="hindi_white", extrude=0.012)
    # door on south side
    B.box(of, "teal", (ocx + 1.2, oy0 - 0.01, 1.22), (0.95, 0.06, 2.05))
    B.box(of, "white", (ocx + 1.2, oy0 - 0.02, 2.30), (1.15, 0.08, 0.10))
    B.box(of, "glass", (ocx + 1.2, oy0 - 0.045, 1.66), (0.55, 0.02, 0.62))
    B.box(of, "chrome", (ocx + 0.86, oy0 - 0.06, 1.15), (0.04, 0.05, 0.16))
    B.box(of, "concrete", (ocx + 1.2, oy0 - 0.42, 0.24), (1.3, 0.7, 0.12))
    face_box(B, "MANDI_OfficeSigns", "white", ox0, ocy - 2.2, 2.0, 1.1, 0.8, "west", depth=0.04, out=0.05)
    B.panel("MANDI_OfficeSigns", "poster_emi", (ox0 - 0.085, ocy - 2.2, 2.0), 0.94, 0.66, "west", offset=0.0)
    edit_marker_pos = (ox0 - 0.9, ocy + 1.3, 0.16)

    # ------------------------------------------------------------------ weighbridge + storage
    wb = "MANDI_Weighbridge"
    B.box(wb, "concrete", (110.2, -43.2, z0 + 0.05), (5.0, 2.9, 0.10), tile=2.0)
    B.box(wb, "metal_steel", (110.2, -43.2, z0 + 0.115), (4.7, 2.6, 0.03))
    B.box(wb, "road_yellow", (110.2, -44.52, z0 + 0.132), (4.7, 0.10, 0.010))
    B.box(wb, "road_yellow", (110.2, -41.88, z0 + 0.132), (4.7, 0.10, 0.010))
    for px in (108.6, 111.8):
        B.tube(wb, "metal_steel", (px, -41.4, z0), (px, -41.4, z0 + 0.95), 0.05, sides=8)
    B.box(wb, "darkgrey", (111.8, -41.36, z0 + 1.02), (0.36, 0.12, 0.24))
    B.box(wb, "emit_green", (111.8, -41.29, z0 + 1.02), (0.28, 0.02, 0.15))
    add_marker("MARKER_Mandi_Weighbridge", (110.2, -43.2, z0 + 0.2), size=0.55)

    st = "MANDI_Storage"
    for r in range(2):
        for c in range(3):
            crate(B, st, 108.5 + c * 0.78, -37.4 - r * 0.86, z0 + 0.33 * (1 if (r + c) % 2 == 0 else 2) - 0.33,
                  0.72, 0.80, 0.33, mat=["wood_light", "yellow", "skyblue"][(r + c) % 3])
    crate(B, st, 107.9, -38.8, z0, 0.92, 0.72, 0.34, mat="wood_light")
    _heap(B, st, 107.9, -38.8, z0 + 0.34, 0.74, 0.56, "green", n=9, r=0.085, seed=71)
    # tarp-covered heap beside the truck lane
    B.sphere(st, "awning_blue", (111.7, -58.9, z0 + 0.40), (0.95, 1.25, 0.56), segs=10, rings=6)
    B.sphere(st, "awning_blue", (111.4, -57.2, z0 + 0.34), (0.72, 0.85, 0.46), segs=8, rings=5)
    _sack(st, 112.4, -34.0, z0) if False else None
    _sack(B, st, 107.2, -56.0, z0, yaw=0.2)
    _sack(B, st, 107.9, -55.6, z0, yaw=-0.1, mat="cardboard_plain")
    _sack(B, st, 107.5, -55.8, z0 + 0.27, yaw=0.08)
    _sack(B, st, 112.3, -33.9, z0, yaw=0.1)
    _sack(B, st, 112.4, -33.9, z0 + 0.27, yaw=-0.12, mat="fabric_beige")

    # delivery truck inside the yard (facing gate / south)
    truck(B, "MANDI_Truck", 110.0, -52.6, yaw=math.pi / 2, cab_color="orange", box_color="white", z=z0)
    # crates on truck bed edge + tailgate sign
    B.box("MANDI_Truck", "green", (110.0, -53.6, z0 + 2.18), (2.0, 2.4, 0.04))
    B.box("MANDI_Truck", "cardboard", (110.0, -54.2, z0 + 2.42), (0.6, 0.5, 0.42))
    B.box("MANDI_Truck", "cardboard", (110.55, -54.1, z0 + 2.40), (0.52, 0.52, 0.40))
    # hand cart (thela) parked near the gate lane
    hc = "MANDI_Cart"
    cx, cy = 112.6, -38.6
    B.box(hc, "wood", (cx, cy, z0 + 0.62), (1.15, 1.75, 0.06))
    for sx in (-0.5, 0.5):
        B.tube(hc, "metal_dark", (cx + sx, cy - 0.25, z0 + 0.60), (cx + sx, cy - 0.25, z0 + 0.44), 0.16, sides=12)
    B.tube(hc, "metal_dark", (cx, cy - 0.25, z0 + 0.44), (cx + 0.42, cy - 0.25, z0 + 0.44), 0.035, sides=6)
    B.tube(hc, "metal_dark", (cx, cy - 0.25, z0 + 0.44), (cx - 0.42, cy - 0.25, z0 + 0.44), 0.035, sides=6)
    for sx in (-0.36, 0.36):
        B.tube(hc, "wood", (cx + sx, cy + 0.82, z0 + 0.62), (cx + sx, cy + 1.65, z0 + 0.92), 0.035, sides=6)
        B.tube(hc, "wood", (cx + sx, cy + 0.2, z0 + 0.62), (cx + sx, cy + 1.35, z0 + 0.44), 0.03, sides=6)
    crate(B, hc, cx, cy - 0.35, z0 + 0.65, 0.78, 0.72, 0.32, mat="wood_light")
    _heap(B, hc, cx, cy - 0.35, z0 + 0.97, 0.6, 0.56, "orange", n=8, r=0.085, seed=88)
    crate(B, hc, cx, cy + 0.48, z0 + 0.65, 0.78, 0.72, 0.32, mat="yellow")
    _heap(B, hc, cx, cy + 0.48, z0 + 0.97, 0.6, 0.56, "red", n=8, r=0.08, seed=89)

    # ------------------------------------------------------------------ boundary walls
    wl = "MANDI_Walls"
    def wall_seg(x0, x1, y0, y1):
        cxw, cyw = (x0 + x1) / 2, (y0 + y1) / 2
        L = max(x1 - x0, y1 - y0)
        if x1 - x0 >= y1 - y0:
            B.box(wl, "brick_red", (cxw, cyw, 0.79), (L, 0.24, 1.34), tile=2.0)
            B.box(wl, "concrete", (cxw, cyw, 1.50), (L + 0.06, 0.36, 0.08))
            n = max(2, int(round(L / 5.8)) + 1)
            for i in range(n):
                px = x0 + (x1 - x0) * i / (n - 1)
                B.box(wl, "plaster_cream", (px, cyw, 0.86), (0.40, 0.40, 1.72))
                B.box(wl, "concrete", (px, cyw, 1.76), (0.5, 0.5, 0.09))
        else:
            B.box(wl, "brick_red", (cxw, cyw, 0.79), (0.24, L, 1.34), tile=2.0)
            B.box(wl, "concrete", (cxw, cyw, 1.50), (0.36, L + 0.06, 0.08))
            n = max(2, int(round(L / 5.8)) + 1)
            for i in range(n):
                py = y0 + (y1 - y0) * i / (n - 1)
                B.box(wl, "plaster_cream", (cxw, py, 0.86), (0.40, 0.40, 1.72))
                B.box(wl, "concrete", (cxw, py, 1.76), (0.5, 0.5, 0.09))
    wall_seg(105.92, 106.16, -62.3, -49.9)
    wall_seg(105.92, 106.16, -40.1, -27.7)
    wall_seg(105.9, 142.6, -27.82, -27.58)
    wall_seg(105.9, 142.6, -62.42, -62.18)
    wall_seg(142.38, 142.62, -62.3, -27.8)

    # ------------------------------------------------------------------ greenery & extras
    gr = "MANDI_Greenery"
    tree(B, gr, 141.2, -29.6, kind="neem", scale=1.15, seed=62, base_z=0.14)
    tree(B, gr, 141.4, -61.2, kind="ashoka", scale=1.0, seed=63, base_z=0.14)
    tree(B, gr, 108.0, -28.8, kind="neem", scale=1.0, seed=64, base_z=0.02)
    tree(B, gr, 132.0, -28.6, kind="gulmohar", scale=1.0, seed=65, base_z=0.02)
    for k in range(4):
        potted_plant(B, gr, 112.0 + k * 1.6, -36.6, 0.14, 1.15, "flower", 66 + k)
    potted_plant(B, gr, 112.6, -29.8, 0.14, 1.3, "green", 70)
    dustbin(B, gr, 126.1, -60.6, 0.14, "green")
    dustbin(B, gr, 128.7, -31.3, 0.14, "blue")

    # ------------------------------------------------------------------ markers & preview lights
    add_marker("MARKER_Mandi_Gate", (104.6, -45.0, 0.22), size=0.85, display="ARROWS")
    add_marker("MARKER_Mandi_Aisle", (127.4, -45.6, z0 + 0.08), size=0.7)
    add_marker("MARKER_Mandi_StallW1", (124.2, BAY_C[0], z0 + 0.08), size=0.45)
    add_marker("MARKER_Mandi_StallW3", (124.2, BAY_C[2], z0 + 0.08), size=0.45)
    add_marker("MARKER_Mandi_StallE3", (130.6, BAY_C[2], z0 + 0.08), size=0.45)
    add_marker("MARKER_Mandi_StallE5", (130.6, BAY_C[4], z0 + 0.08), size=0.45)
    add_marker("MARKER_Mandi_Office", (ox0 - 0.9, ocy + 0.6, 0.22), size=0.5)
    add_marker("MARKER_Mandi_Truck", (107.2, -52.0, 0.22), size=0.55)
    add_marker("MARKER_Mandi_Cart", (111.4, -38.6, 0.22), size=0.45)
    add_marker("MARKER_Mandi_Sign", (105.7, -45.0, 5.46), size=0.6)
    add_light("PL_Mandi_Aisle1", (127.4, -56.6, 3.6), energy=420, color=(1.0, 0.9, 0.76), radius=0.55)
    add_light("PL_Mandi_Aisle2", (127.4, -45.6, 3.6), energy=460, color=(1.0, 0.9, 0.76), radius=0.55)
    add_light("PL_Mandi_Aisle3", (127.4, -34.6, 3.6), energy=420, color=(1.0, 0.9, 0.76), radius=0.55)
    add_light("PL_Mandi_Gate", (107.4, -45.0, 4.4), energy=260, color=(1.0, 0.88, 0.7), radius=0.45)
