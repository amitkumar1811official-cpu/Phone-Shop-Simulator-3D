"""Street furniture + roadside props: streetlights, signals, trees, benches, bins,
hoardings, direction boards, bus queue shelters, mall parking and parked vehicles."""
import math
import random
from town_lib import add_marker, add_light
from town_parts import (streetlight, traffic_light, tree, bench, dustbin, bollard, hoarding,
                        planter_box, shrub, potted_plant)
from town_vehicle import car, motorbike, auto_rickshaw

WALK_Z = 0.18


# ===========================================================================
# STREETLIGHTS
# ===========================================================================
def _sl(B, ch, x, y, adx, ady, z, name, height=7.6, double_side=False):
    streetlight(B, ch, x, y, arm_dx=adx, arm_dy=ady, height=height, base_z=z, name=name, double_side=double_side)


def build_streetlights(B):
    ch = "PROPS_Streetlights"
    # --- Main Bazaar (y=0, sidewalk centres y=+-8.5, road edge +-7)
    south_x = [-144, -124, -106, -74, -56, -38, -20, 0, 34, 52, 72, 110, 128, 144]
    for i, x in enumerate(south_x, start=1):
        _sl(B, ch, x, -8.35, 0.0, 1.0, WALK_Z, f"MainS_{i:02d}")
    north_x = [-136, -116, -72, -54, -36, -18, -2, 32, 60, 80, 112, 132, 146]
    for i, x in enumerate(north_x, start=1):
        _sl(B, ch, x, 8.35, 0.0, -1.0, WALK_Z, f"MainN_{i:02d}")

    # --- Station Road (x=-88, road -94..-82)
    for i, y in enumerate([-64, -42, -18, 16, 42, 62], start=1):
        _sl(B, ch, -94.95, y, 1.0, 0.0, WALK_Z, f"StationW_{i:02d}")
    for i, y in enumerate([-58, -32, -14, 14, 46, 64], start=1):
        _sl(B, ch, -81.05, y, -1.0, 0.0, WALK_Z, f"StationE_{i:02d}")

    # --- Market Road (x=18, road 12..24)
    for i, y in enumerate([-62, -40, -16, 14, 46, 62], start=1):
        _sl(B, ch, 10.9, y, 1.0, 0.0, WALK_Z, f"MarketW_{i:02d}")
    for i, y in enumerate([-56, -34, -13, 18, 42, 62], start=1):
        _sl(B, ch, 25.1, y, -1.0, 0.0, WALK_Z, f"MarketE_{i:02d}")

    # --- East Road (x=98, road 93..103)
    for i, y in enumerate([-62, -40, -16, 14, 44, 62], start=1):
        _sl(B, ch, 92.0, y, 1.0, 0.0, WALK_Z, f"EastW_{i:02d}")
    for i, y in enumerate([-56, -34, -13, 18, 42, 62], start=1):
        _sl(B, ch, 104.0, y, -1.0, 0.0, WALK_Z, f"EastE_{i:02d}")

    # --- North Ring Road (y=76, road 71..81)
    for i, x in enumerate([-144, -122, -102, -74, -52, -30, -8, 36, 58, 80, 112, 134], start=1):
        _sl(B, ch, x, 70.0, 0.0, 1.0, WALK_Z, f"NRingS_{i:02d}")
    for i, x in enumerate([-138, -114, -66, -44, -22, 0, 34, 56, 78, 110, 132], start=1):
        _sl(B, ch, x, 82.0, 0.0, -1.0, WALK_Z, f"NRingN_{i:02d}")

    # --- South Ring Road (y=-74, road -79..-69)
    for i, x in enumerate([-144, -122, -102, -72, -44, -22, 2, 36, 58, 80, 112, 134], start=1):
        _sl(B, ch, x, -68.0, 0.0, -1.0, WALK_Z, f"SRingN_{i:02d}")
    for i, x in enumerate([-140, -116, -70, -48, -26, -4, 40, 62, 84, 114, 138], start=1):
        _sl(B, ch, x, -80.0, 0.0, 1.0, WALK_Z, f"SRingS_{i:02d}")


# ===========================================================================
# TRAFFIC LIGHTS
# ===========================================================================
def build_traffic_lights(B):
    ch = "PROPS_TrafficLights"
    mk = "PROPS_TrafficMarkers"
    # (tag, cx, road_half_width, road_sw)
    junctions = [("Station", -88.0, 6.0, 2.2), ("Market", 18.0, 6.0, 2.2), ("East", 98.0, 5.0, 2.0)]
    yoff = 7.0 + 1.5 + 0.45   # main road half + sidewalk + margin
    for (tag, cx, hw, sw) in junctions:
        xoff = hw + sw + 0.9
        corners = [
            (cx - xoff, yoff, 1.0, 0.0, "red"),
            (cx + xoff, -yoff, -1.0, 0.0, "red"),
            (cx + xoff, yoff, 0.0, -1.0, "green"),
            (cx - xoff, -yoff, 0.0, 1.0, "green"),
        ]
        for i, (px, py, adx, ady, active) in enumerate(corners, start=1):
            # concrete pad under the pole
            B.box(ch, "concrete", (px, py, WALK_Z + 0.04), (1.1, 1.1, 0.08), tile=1.0)
            traffic_light(B, ch, px, py, adx, ady, arm_len=hw + 1.6, base_z=WALK_Z, active=active)
            add_marker(f"MARKER_Traffic_{tag}_{i}", (px, py, WALK_Z + 0.3), size=0.35)
        add_marker(f"MARKER_Junction_{tag}", (cx, 0.0, 0.25), size=0.6)


# ===========================================================================
# TREES ON FOOTPATHS
# ===========================================================================
def _pit_tree(B, ch, x, y, kind, scale, seed, z=WALK_Z):
    # tree pit with soil + tiny kerb frame
    B.box(ch, "soil", (x, y, z + 0.012), (1.15, 1.15, 0.024))
    for (ox, oy, sx, sy) in ((0, 0.6, 1.3, 0.08), (0, -0.6, 1.3, 0.08), (0.6, 0, 0.08, 1.12), (-0.6, 0, 0.08, 1.12)):
        B.box(ch, "concrete", (x + ox, y + oy, z + 0.02), (sx, sy, 0.04))
    tree(B, ch, x, y, kind=kind, scale=scale, seed=seed, base_z=z + 0.01)


def build_trees(B):
    ch = "PROPS_Trees"
    seq = []

    def add(x, y, kind, sc):
        seq.append((x, y, kind, sc))

    # Main Bazaar north side
    for x in [-128, -112, -68, -50, -32, -14, 65, 78, 118, 138]:
        add(x, 8.95, "neem" if abs(x) % 3 else "gulmohar", 0.95)
    # Main Bazaar south side
    for x in [-134, -114, -66, -46, -28, -10, 42, 62, 78, 118, 136]:
        add(x, -8.95, "ashoka" if (int(x) // 2) % 2 else "neem", 0.9)
    # North Ring Road: north side + a few south side
    for x in [-138, -114, -96, -70, -46, -22, 4, 32, 56, 78, 112, 136]:
        add(x, 82.2, "gulmohar" if x % 4 == 0 else "neem", 0.95)
    for x in [-140, -110, -58, -34, 46, 72, 116, 140]:
        add(x, 69.7, "ashoka", 0.85)
    # South Ring Road: south side + a few north side
    for x in [-138, -114, -68, -42, -16, 4, 34, 56, 78, 114, 140]:
        add(x, -80.3, "neem" if (int(x) // 2) % 2 else "ashoka", 0.9)
    for x in [-124, -106, -70, -40, 46, 70, 116]:
        add(x, -67.7, "gulmohar" if int(x) % 3 == 0 else "neem", 0.85)
    # Station Road east side
    for y in [-52, -26, 26, 56]:
        add(-80.9, y, "neem", 0.9)
    # Market Road west side
    for y in [-50, -26, 22, 52]:
        add(10.95, y, "ashoka" if y < 0 else "neem", 0.88)
    # East Road east side
    for y in [-48, -28, -6, 58, 64]:
        if y in (-6,):
            continue
        add(104.9, y, "neem", 0.9)
    for i, (x, y, kind, sc) in enumerate(seq, start=1):
        _pit_tree(B, ch, x, y, kind, sc, seed=100 + i * 3)


# ===========================================================================
# BENCHES, BINS, BOLLARDS
# ===========================================================================
def build_street_furniture(B):
    ch = "PROPS_StreetFurniture"
    # Benches on Main Bazaar footpaths (clear of streetlights/trees)
    benches = [(-50.0, -9.25, math.pi), (-30.0, -9.25, math.pi), (-12.0, -9.25, math.pi),
               (-60.0, 9.25, 0.0), (30.5, 9.25, 0.0), (64.0, 9.25, 0.0),
               (40.0, -9.25, math.pi), (118.0, -9.25, math.pi), (136.0, 9.25, 0.0)]
    for i, (bx, by, yaw) in enumerate(benches, start=1):
        bench(B, ch, bx, by, yaw=yaw, length=1.8, z=WALK_Z, mat="wood")
        if i <= 4:
            add_marker(f"MARKER_Bench_{i:02d}", (bx, by, WALK_Z + 0.45), size=0.35)
    # Bins near benches/corners
    bins = [(-48.4, -9.3, "green"), (-31.6, -9.3, "blue"), (-58.4, 9.3, "green"),
            (28.9, 9.3, "blue"), (65.6, 9.3, "green"), (38.4, -9.3, "blue"),
            (-79.6, -10.3, "green"), (26.4, -10.2, "blue"), (106.4, 10.3, "green"),
            (89.6, -10.2, "blue"), (26.4, 10.3, "green"), (-79.6, 10.3, "blue"),
            (10.0, -63.0, "green"), (10.0, 63.0, "blue")]
    for (bx, by, col) in bins:
        dustbin(B, ch, bx, by, WALK_Z - 0.02, col)
    # bollards along pedestrian refuge corners at Market x Main
    for (cx, cy) in ((18.0 + 8.4, 9.3), (18.0 - 8.4, -9.3), (18.0 + 8.4, -9.3), (18.0 - 8.4, 9.3)):
        for k in range(3):
            bollard(B, ch, cx - 1.1 + k * 1.1, cy + (-1.25 if cy > 0 else 1.25), WALK_Z, "yellow")


# ===========================================================================
# HOARDINGS
# ===========================================================================
def build_hoardings(B):
    ch = "PROPS_Hoardings"
    specs = [
        ("jio", (-44.0, 86.5), 8.0, 4.0, "south", 5.4),
        ("chai", (42.0, 86.5), 8.0, 4.0, "south", 5.4),
        ("offer", (-22.0, -85.5), 8.0, 4.0, "north", 5.4),
        ("jio", (54.0, -85.5), 8.0, 4.0, "north", 5.4),
    ]
    for i, (key, (x, y), w, h, facing, pole_h) in enumerate(specs, start=1):
        hoarding(B, ch, (x, y, -0.01), w, h, facing, f"sign_hoarding_{key}", pole_h=pole_h, poles=3,
                 frame="metal_dark", clearance=0.9, support="poles", backing="metal_dark")
        add_marker(f"MARKER_Hoarding_{i}", (x, y, h / 2 + pole_h + 0.9), size=0.6)


# ===========================================================================
# DIRECTION BOARDS
# ===========================================================================
def _direction_board(B, ch, x, y, z, facing, tex_keys, pw=2.7, ph=0.9, bottom=2.0):
    nx, ny = {"south": (0, -1), "north": (0, 1), "east": (1, 0), "west": (-1, 0)}[facing]
    n = len(tex_keys)
    total_h = n * ph + (n - 1) * 0.08
    top = bottom + total_h
    # two posts straddling the panel width (along the tangent direction)
    if facing in ("south", "north"):
        posts = [(x - pw / 2 + 0.14, y), (x + pw / 2 - 0.14, y)]
    else:
        posts = [(x, y - pw / 2 + 0.14), (x, y + pw / 2 - 0.14)]
    for (px, py) in posts:
        B.box(ch, "concrete", (px, py, z + 0.14), (0.34, 0.34, 0.28))
        B.tube(ch, "metal_dark", (px, py, z + 0.26), (px, py, z + top + 0.22), 0.06, 0.055, sides=8)
        B.sphere(ch, "metal_steel", (px, py, z + top + 0.26), 0.075, segs=8, rings=4)
    # backing board
    bc_z = z + bottom + total_h / 2.0
    if facing in ("south", "north"):
        B.box(ch, "navy", (x, y, bc_z), (pw + 0.16, 0.12, total_h + 0.16))
    else:
        B.box(ch, "navy", (x, y, bc_z), (0.12, pw + 0.16, total_h + 0.16))
    # stacked panels
    for i, key in enumerate(tex_keys):
        cz = z + top - ph / 2.0 - i * (ph + 0.08)
        cx = x + nx * 0.075
        cy = y + ny * 0.075
        if facing == "south":
            B.panel(ch, key, (x, y - 0.065, cz), pw, ph, "south", offset=0.006)
        elif facing == "north":
            B.panel(ch, key, (x, y + 0.065, cz), pw, ph, "north", offset=0.006)
        elif facing == "east":
            B.panel(ch, key, (x + 0.065, y, cz), pw, ph, "east", offset=0.006)
        else:
            B.panel(ch, key, (x - 0.065, y, cz), pw, ph, "west", offset=0.006)
    return top


def build_direction_boards(B):
    ch = "PROPS_DirectionBoards"
    boards = [
        # (x, y, z, facing, [keys], pw)
        (-79.4, -9.3, WALK_Z, "north", ["direction_shop", "direction_warehouse"], 2.6),
        (-95.05, -34.0, WALK_Z, "east", ["direction_warehouse"], 2.4),
        (26.3, 9.6, WALK_Z, "west", ["direction_market", "direction_north"], 2.6),
        (-144.6, -9.3, WALK_Z, "west", ["direction_main", "direction_station"], 2.6),
        (144.6, 9.3, WALK_Z, "east", ["direction_main", "direction_shop"], 2.6),
        (10.95, -48.5, WALK_Z, "east", ["direction_market", "direction_shop"], 2.4),
    ]
    for i, (x, y, z, facing, keys, pw) in enumerate(boards, start=1):
        top = _direction_board(B, ch, x, y, z, facing, keys, pw=pw)
        add_marker(f"MARKER_DirectionBoard_{i:02d}", (x, y, z + 2.4), size=0.35)


# ===========================================================================
# BUS QUEUE SHELTERS
# ===========================================================================
def _queue_shelter(B, ch, cx, cy, z, facing):
    """Small roadside bus queue shelter, 3.3m wide x 1.5m deep. facing='north' opens to road on north."""
    w, d = 3.3, 1.5
    s = 1.0 if facing == "north" else -1.0   # open direction along Y
    y_back = cy - s * d / 2.0
    y_front = cy + s * d / 2.0
    # slab
    B.box(ch, "concrete", (cx, cy, z + 0.045), (w + 0.2, d + 0.15, 0.09), tile=1.5)
    zf = z + 0.09
    # posts
    for px in (cx - w / 2 + 0.1, cx + w / 2 - 0.1):
        for py in (y_back + s * 0.08, y_front - s * 0.08):
            B.tube(ch, "metal_dark", (px, py, zf), (px, py, zf + 2.45), 0.055, sides=8)
        # side glass panels
        B.box(ch, "glass_blue", (px, cy, zf + 1.45), (0.03, d - 0.35, 1.15))
        B.box(ch, "metal_dark", (px, cy, zf + 0.82), (0.05, d - 0.2, 0.05))
        B.box(ch, "metal_dark", (px, cy, zf + 2.06), (0.05, d - 0.2, 0.05))
    # back panel with ad frame
    B.box(ch, "plaster_cream", (cx, y_back, zf + 1.25), (w - 0.25, 0.06, 2.1), tile=1.5)
    B.box(ch, "navy", (cx, y_back + s * 0.045, zf + 1.42), (w - 0.75, 0.03, 1.15))
    B.box(ch, "awning_yellow", (cx, y_back + s * 0.062, zf + 1.72), (w - 1.05, 0.02, 0.30))
    B.box(ch, "white", (cx, y_back + s * 0.062, zf + 1.38), (w - 1.15, 0.02, 0.08))
    B.box(ch, "white", (cx, y_back + s * 0.062, zf + 1.22), (w - 1.45, 0.02, 0.08))
    B.box(ch, "road_white", (cx, y_back + s * 0.062, zf + 1.02), (w - 1.25, 0.02, 0.05))
    # roof slab + fascia strip
    B.box(ch, "corrugated_blue", (cx, cy + s * 0.08, zf + 2.56), (w + 0.55, d + 0.65, 0.07), rot=(0.045 * s, 0, 0))
    B.box(ch, "navy", (cx, y_front + s * 0.38, zf + 2.45), (w + 0.5, 0.07, 0.26))
    B.box(ch, "yellow", (cx, y_front + s * 0.42, zf + 2.32), (w + 0.5, 0.03, 0.045))
    # bench along back
    bench(B, ch, cx, y_back + s * 0.42, yaw=(math.pi if facing == "north" else 0.0), length=2.4, z=zf, mat="wood")
    # bus stop pole at right side
    spx = cx + w / 2 + 0.35
    B.tube(ch, "metal_dark", (spx, y_front - s * 0.3, z), (spx, y_front - s * 0.3, z + 2.75), 0.045, sides=8)
    B.sphere(ch, "yellow", (spx, y_front - s * 0.3, z + 2.82), 0.13, segs=10, rings=5)
    bb_z = z + 2.25
    B.box(ch, "navy", (spx, y_front - s * 0.3, bb_z), (0.62, 0.06, 0.62))
    B.box(ch, "yellow", (spx, y_front - s * 0.3, bb_z + 0.20), (0.46, 0.02, 0.12))
    B.box(ch, "white", (spx, y_front - s * 0.3, bb_z), (0.40, 0.02, 0.08))
    B.box(ch, "white", (spx, y_front - s * 0.3, bb_z - 0.16), (0.30, 0.02, 0.07))


def build_bus_queue_shelters(B):
    ch = "PROPS_BusQueue"
    _queue_shelter(B, ch, -42.0, -9.2, WALK_Z, "north")
    _queue_shelter(B, ch, 69.0, 9.2, WALK_Z, "south")
    add_marker("MARKER_BusQueue_1", (-42.0, -9.0, WALK_Z + 0.3), size=0.45)
    add_marker("MARKER_BusQueue_2", (69.0, 9.0, WALK_Z + 0.3), size=0.45)


# ===========================================================================
# MALL PARKING
# ===========================================================================
def _bay_lines_x(B, ch, x_edge, y0, n, bay_w, depth, dirx, z, mat="road_white"):
    """Parking bays in a N-S row. dirx=+1 bays extend east from x_edge, -1 extend west."""
    x_in = x_edge + dirx * depth
    xm = (x_edge + x_in) / 2.0
    for i in range(n + 1):
        yy = y0 + i * bay_w
        B.box(ch, mat, (xm, yy, z), (depth, 0.11, 0.014))
    B.box(ch, mat, (x_in, y0 + n * bay_w / 2.0, z), (0.11, n * bay_w, 0.014))


def _p_sign(B, ch, x, y, z, facing):
    nx, ny = {"south": (0, -1), "north": (0, 1), "east": (1, 0), "west": (-1, 0)}[facing]
    B.tube(ch, "metal_dark", (x, y, z), (x, y, z + 2.55), 0.05, sides=8)
    B.box(ch, "blue", (x, y, z + 2.42), (0.86, 0.09, 0.86) if facing in ("south", "north") else (0.09, 0.86, 0.86))
    ox, oy = nx * 0.055, ny * 0.055
    if facing in ("south", "north"):
        B.box(ch, "white", (x - 0.16 + ox, y + oy, z + 2.42), (0.11, 0.02, 0.56))
        B.box(ch, "white", (x + 0.02 + ox, y + oy, z + 2.63), (0.30, 0.02, 0.11))
        B.box(ch, "white", (x + 0.02 + ox, y + oy, z + 2.42), (0.30, 0.02, 0.11))
        B.box(ch, "white", (x + 0.18 + ox, y + oy, z + 2.52), (0.10, 0.02, 0.30))
    else:
        B.box(ch, "white", (x + ox, y - 0.16 + oy, z + 2.42), (0.02, 0.11, 0.56))
        B.box(ch, "white", (x + ox, y + 0.02 + oy, z + 2.63), (0.02, 0.30, 0.11))
        B.box(ch, "white", (x + ox, y + 0.02 + oy, z + 2.42), (0.02, 0.30, 0.11))
        B.box(ch, "white", (x + ox, y + 0.18 + oy, z + 2.52), (0.02, 0.10, 0.30))


def build_mall_parking(B):
    x0, x1, y0, y1 = 68.0, 90.0, -62.0, -14.0
    cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
    zt = 0.03
    sl = "MALLPARK_Slab"
    B.box(sl, "asphalt", (cx, cy, zt - 0.04), (x1 - x0, y1 - y0, 0.08), tile=8.0)
    # perimeter curbs (north & south openings x 73.2..84.4)
    cw = "MALLPARK_Curbs"
    for (xa, xb) in ((x0, 73.2), (84.4, x1)):
        B.box(cw, "curb", ((xa + xb) / 2.0, y1 - 0.14, zt + 0.045), (xb - xa, 0.28, 0.11))
        B.box(cw, "curb", ((xa + xb) / 2.0, y0 + 0.14, zt + 0.045), (xb - xa, 0.28, 0.11))
    B.box(cw, "curb", (x0 + 0.14, cy, zt + 0.045), (0.28, y1 - y0, 0.11))
    B.box(cw, "curb", (x1 - 0.14, cy, zt + 0.045), (0.28, y1 - y0, 0.11))
    # raised median (two segments with pedestrian gap y -37.2..-32.8)
    md = "MALLPARK_Median"
    for (ya, yb) in ((-52.0, -37.4), (-32.6, -22.0)):
        ym = (ya + yb) / 2.0
        B.box(md, "curb", (78.8, ym, zt + 0.085), (2.16, yb - ya, 0.17), tile=1.5)
        B.box(md, "grass", (78.8, ym, zt + 0.175), (1.86, yb - ya - 0.3, 0.02), tile=3.0)
        # low hedge blobs + soil planters
        rng = random.Random(int(abs(ym) * 10))
        yy = ya + 0.6
        while yy < yb - 0.5:
            shrub(B, md, 78.8 + rng.uniform(-0.35, 0.35), yy, zt + 0.17, 0.62, "green" if rng.random() > 0.35 else "flower", int(yy * 7) + 5)
            yy += 1.15

    # bay lines
    ln = "MALLPARK_BayLines"
    lz = zt + 0.006
    # west row: two blocks split by the mall walkway
    _bay_lines_x(B, ln, 68.45, -60.6, 8, 2.75, 5.1, +1, lz)
    _bay_lines_x(B, ln, 68.45, -30.4, 5, 2.75, 5.1, +1, lz)
    # east row
    _bay_lines_x(B, ln, 89.55, -60.6, 16, 2.75, 5.1, -1, lz)

    # pedestrian walkway from mall side (x=66) across west strip to median gap & east strip
    wk = "MALLPARK_Walkway"
    B.box(wk, "sidewalk", (70.45, -35.0, zt + 0.02), (9.5, 2.6, 0.04), tile=1.8)
    B.box(wk, "sidewalk", (78.8, -35.0, zt + 0.02), (2.4, 4.6, 0.04), tile=1.8)
    B.box(wk, "sidewalk", (86.9, -35.0, zt + 0.02), (5.3, 2.6, 0.04), tile=1.8)
    # zebra bars over the driving lanes
    for k in range(5):
        B.box(wk, "road_white", (74.15 + k * 0.72, -35.0, zt + 0.045), (0.36, 2.2, 0.012))
        B.box(wk, "road_white", (82.05 + k * 0.64, -35.0, zt + 0.045), (0.32, 2.2, 0.012))
    # crossing from Main Bazaar north entrance
    B.box(wk, "sidewalk", (78.8, -12.2, 0.035), (3.0, 4.0, 0.05), tile=1.8)

    # hedge walls along west & east edges
    hg = "MALLPARK_Hedges"
    for (hy0, hy1) in ((-61.2, -38.0), (-31.2, -15.0)):
        B.box(hg, "concrete", (68.62, (hy0 + hy1) / 2.0, zt + 0.17), (0.56, hy1 - hy0, 0.34))
        B.box(hg, "green", (68.62, (hy0 + hy1) / 2.0, zt + 0.55), (0.46, hy1 - hy0 - 0.2, 0.52))
        B.box(hg, "leaf_light", (68.62, (hy0 + hy1) / 2.0, zt + 0.83), (0.38, hy1 - hy0 - 0.4, 0.10))
    B.box(hg, "concrete", (89.35, cy, zt + 0.17), (0.56, y1 - y0 - 1.2, 0.34))
    B.box(hg, "green", (89.35, cy, zt + 0.55), (0.46, y1 - y0 - 1.5, 0.52))
    B.box(hg, "leaf_light", (89.35, cy, zt + 0.83), (0.38, y1 - y0 - 1.8, 0.10))

    # painted lane chevrons / arrows at entrances
    for (ax, ay, sgn) in ((75.6, -15.6, -1), (75.6, -60.4, 1), (82.0, -15.6, 1), (82.0, -60.4, -1)):
        for k in range(2):
            yy = ay + sgn * k * 0.55
            B.box(ln, "road_white", (ax - 0.18, yy, lz + 0.055), (0.55, 0.12, 0.012), rot=(0, 0, 0.6 * sgn))
            B.box(ln, "road_white", (ax + 0.18, yy, lz + 0.055), (0.55, 0.12, 0.012), rot=(0, 0, -0.6 * sgn))
    # boundary wall stubs beside the two entrances with P sign
    for (px, py) in ((72.7, y1 - 0.2), (84.9, y1 - 0.2), (72.7, y0 + 0.2), (84.9, y0 + 0.2)):
        B.box("MALLPARK_Sign", "plaster_cream", (px, py, zt + 0.62), (0.42, 0.42, 1.24), tile=1.5)
        B.box("MALLPARK_Sign", "concrete", (px, py, zt + 1.29), (0.52, 0.52, 0.10))
    _p_sign(B, "MALLPARK_Sign", 72.7, y1 - 0.2, zt + 1.34, "north")
    _p_sign(B, "MALLPARK_Sign", 72.7, y0 + 0.2, zt + 1.34, "south")

    # lamps: 4 double-arm in median + corners
    lt = "MALLPARK_Lamps"
    for i, (lx, ly) in enumerate([(78.8, -49.0), (78.8, -40.0), (78.8, -30.2), (78.8, -24.5)], start=1):
        streetlight(B, lt, lx, ly, arm_dx=1.0, arm_dy=0.0, height=6.6, base_z=zt + 0.18, name=f"MallParkM{i}", double_side=True)
    for i, (lx, ly, adx, ady) in enumerate([(69.1, -57.0, 1.0, 0.0), (69.1, -20.0, 1.0, 0.0),
                                            (88.9, -57.0, -1.0, 0.0), (88.9, -20.0, -1.0, 0.0)], start=5):
        B.box("MALLPARK_Curbs", "curb", (lx, ly, zt + 0.2), (0.6, 0.6, 0.4))
        streetlight(B, lt, lx, ly, arm_dx=adx, arm_dy=ady, height=6.6, base_z=zt + 0.4, name=f"MallParkM{i}")
    add_light("PL_MallParking_1", (78.8, -44.0, 6.6), energy=520, color=(0.92, 0.96, 1.0), radius=0.6)
    add_light("PL_MallParking_2", (78.8, -26.0, 6.6), energy=520, color=(0.92, 0.96, 1.0), radius=0.6)

    # ------------------------------------------------------------------ parked cars
    colors_a = ["white", "silver", "red", "skyblue", "darkgrey", "cream", "teal", "maroon"]
    styles = ["sedan", "hatch", "suv", "sedan", "hatch", "van", "sedan", "suv"]
    cars = []
    # west row lower (x=70.8, facing west yaw=pi), bays start -60.6 bay 2.75
    west_low = [(0, "white", "sedan"), (1, "red", "hatch"), (3, "skyblue", "suv"), (6, "cream", "sedan"), (7, "darkgrey", "hatch")]
    for (si, col, sty) in west_low:
        yc = -60.6 + (si + 0.5) * 2.75
        cars.append(("WL", si, 70.9, yc, math.pi, col, sty))
    # west row upper (bays start -30.4)
    west_up = [(0, "teal", "sedan"), (2, "maroon", "suv"), (4, "white", "hatch")]
    for (si, col, sty) in west_up:
        yc = -30.4 + (si + 0.5) * 2.75
        cars.append(("WU", si, 70.9, yc, math.pi, col, sty))
    # east row (bays start -60.6, bay_w 2.75, facing east yaw=0)
    east = [(0, "darkgrey", "sedan"), (1, "white", "suv"), (3, "red", "sedan"), (5, "skyblue", "hatch"),
            (8, "silver", "sedan"), (10, "maroon", "hatch"), (12, "cream", "suv"), (14, "teal", "sedan")]
    for (si, col, sty) in east:
        yc = -60.6 + (si + 0.5) * 2.75
        cars.append(("E", si, 86.9, yc, 0.0, col, sty))
    unused_cols = {"silver": "white"}
    for i, (row, si, xc, yc, yaw, col, sty) in enumerate(cars, start=1):
        if col == "silver":
            col = "white"
        car(B, f"MALLPARK_Car{i:02d}", xc, yc, yaw=yaw, color=col, style=sty, z=zt)
        add_marker(f"MARKER_MallParking_Car{i:02d}", (xc, yc, zt + 0.3), size=0.3)
    # free-bay markers (for gameplay parking/delivery)
    add_marker("MARKER_MallParking_EntranceN", (78.8, -14.6, zt + 0.25), size=0.7, display="ARROWS")
    add_marker("MARKER_MallParking_EntranceS", (78.8, -61.4, zt + 0.25), size=0.7, display="ARROWS")
    add_marker("MARKER_MallParking_Center", (78.8, -35.0, zt + 0.25), size=0.6)
    add_marker("MARKER_MallParking_Walkway", (66.6, -35.0, zt + 0.25), size=0.5, display="ARROWS")


# ===========================================================================
# ROADSIDE PARKED VEHICLES
# ===========================================================================
def build_roadside_parked(B):
    ch = "PROPS_Parked"
    # Market Road east edge (x ~ 22.9), facing north (yaw=pi/2) - near mall
    car(B, ch + "_MarketCar1", 22.9, -50.0, yaw=math.pi / 2.0, color="white", style="sedan", z=0.026)
    car(B, ch + "_MarketCar2", 22.9, -56.4, yaw=math.pi / 2.0, color="blue", style="hatch", z=0.026)
    # Station Road west edge near warehouse (x=-93.1), facing north
    car(B, ch + "_StationCar1", -93.1, -24.0, yaw=math.pi / 2.0, color="white", style="van", z=0.026)
    car(B, ch + "_StationCar2", -93.1, -31.0, yaw=math.pi / 2.0, color="darkgrey", style="suv", z=0.026)
    # East Road west edge near school/hospital (x=93.9), facing south
    car(B, ch + "_EastCar1", 93.9, 50.0, yaw=-math.pi / 2.0, color="skyblue", style="sedan", z=0.026)
    car(B, ch + "_EastCar2", 93.9, 56.0, yaw=-math.pi / 2.0, color="yellow", style="hatch", z=0.026)
    # North Ring south edge near Balaji/Krishna (y=71.9? road 71..81 so edge 72.0), facing west
    car(B, ch + "_NRingCar1", 40.0, 72.1, yaw=math.pi, color="maroon", style="sedan", z=0.022)
    car(B, ch + "_NRingCar2", 34.0, 72.1, yaw=math.pi, color="white", style="hatch", z=0.022)
    # Main Bazaar south curb near mall side: one car facing west
    car(B, ch + "_MainCar1", 64.0, -5.85, yaw=math.pi, color="teal", style="hatch", z=0.02)
    # motorbikes near hero phone shop (north curb) + near Market Road
    bikes = [(36.2, 6.0, math.pi, "red"), (38.0, 6.05, math.pi, "black"), (46.6, 6.0, math.pi, "blue"),
             (10.2, -36.0, math.pi / 2.0 - 0.2, "red"), (10.15, -38.0, math.pi / 2.0 - 0.2, "skyblue"),
             (-80.4, 22.0, math.pi / 2.0, "green"), (-80.35, 24.0, math.pi / 2.0, "black"),
             (104.15, 34.0, -math.pi / 2.0, "red"), (104.1, 36.0, -math.pi / 2.0, "orange")]
    for i, (bx, by, yaw, col) in enumerate(bikes, start=1):
        motorbike(B, ch + f"_Bike{i}", bx, by, yaw=yaw, color=col, z=0.02)


# ===========================================================================
# MASTER PROPS BUILDER
# ===========================================================================
def build_props(B):
    build_streetlights(B)
    build_traffic_lights(B)
    build_trees(B)
    build_street_furniture(B)
    build_hoardings(B)
    build_direction_boards(B)
    build_bus_queue_shelters(B)
    build_mall_parking(B)
    build_roadside_parked(B)
