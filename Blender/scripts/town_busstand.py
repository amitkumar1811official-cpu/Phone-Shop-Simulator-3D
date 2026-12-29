"""Nagar Bus Stand — open bays, blue-roofed passenger shelter, enquiry kiosk and roof name board."""
import math
from town_lib import add_marker, add_light
from town_parts import (potted_plant, planter_box, dustbin, bollard, bilingual_sign, gate_pillar, ac_outdoor_unit)
from town_facade import face_box, railing_straight
from town_vehicle import bus

BUS_HI = "नगर बस स्टैंड"


def _shelter(B):
    ch = "BUSSTOP_Shelter"
    # raised platform under the shelter
    B.box(ch, "concrete", (130.35, -18.0, 0.145), (17.7, 13.6, 0.055), tile=3.0)
    B.box(ch, "tile_terrace", (130.35, -18.0, 0.176), (17.3, 13.2, 0.012), tile=2.0)
    # columns
    cols = [(122.2, y) for y in (-24.2, -21.0, -17.8, -14.6, -11.8)] + \
           [(130.4, y) for y in (-24.2, -17.8, -11.8)] + \
           [(138.5, y) for y in (-24.2, -21.0, -17.8, -14.6, -11.8)]
    for (cx, cy) in cols:
        B.cyl(ch, "concrete", (cx, cy, 0.18), 0.20, 0.24, sides=10)
        B.tube(ch, "metal_steel", (cx, cy, 0.42), (cx, cy, 3.45), 0.095, 0.075, sides=8)
        B.box(ch, "metal_dark", (cx, cy, 3.42), (0.26, 0.26, 0.12))
    # roof purlins + butterfly corrugated roof
    for cy in (-24.6, -21.2, -18.0, -14.8, -11.4):
        B.box(ch, "metal_dark", (130.35, cy, 3.44), (17.9, 0.10, 0.14))
    # west slope (low at x=121.0, high at 130.4)
    B.box(ch, "corrugated_blue", (125.75, -18.0, 3.80), (9.62, 14.9, 0.07), rot=(0, -0.085, 0))
    # east slope (high at 130.4, low at 139.8)
    B.box(ch, "corrugated_green", (135.05, -18.0, 3.86), (9.62, 14.9, 0.07), rot=(0, 0.052, 0))
    # ridge capping + translucent skylight strips
    B.box(ch, "metal_steel", (130.4, -18.0, 4.14), (0.42, 14.96, 0.10))
    for k in range(5):
        sy = -23.4 + k * 2.7
        B.box(ch, "glass_blue", (125.25, sy, 3.80), (0.62, 2.0, 0.03), rot=(0, -0.085, 0))
        B.box(ch, "glass_blue", (135.45, sy, 3.87), (0.62, 2.0, 0.03), rot=(0, 0.052, 0))
    # west fascia + gold trim
    B.box(ch, "navy", (121.25, -18.0, 3.18), (0.14, 14.5, 0.42))
    B.box(ch, "gold", (121.16, -18.0, 2.985), (0.035, 14.5, 0.05))
    B.box(ch, "gold", (121.16, -18.0, 3.375), (0.035, 14.5, 0.05))
    # east & side fascia
    B.box(ch, "navy", (139.55, -18.0, 3.54), (0.14, 14.5, 0.36))
    for sy in (-24.9, -11.1):
        B.box(ch, "navy", (130.4, sy, 3.60), (18.4, 0.12, 0.30), rot=(0, 0.02, 0))
    # gutter downpipes
    for (px, py) in ((121.6, -25.0), (121.6, -11.0), (139.3, -25.0), (139.3, -11.0)):
        B.tube(ch, "metal_steel", (px, py, 0.20), (px, py, 3.3), 0.055, sides=8)
    # lighting on the underside
    lt = "BUSSTOP_Lights"
    for lx in (125.4, 130.4, 134.8):
        for ly in (-22.2, -18.0, -13.8):
            B.box(lt, "metal_dark", (lx, ly, 3.93 if lx > 130 else 3.74), (1.3, 0.32, 0.06))
            B.box(lt, "emit_cool", (lx, ly, 3.885 if lx > 130 else 3.695), (1.18, 0.24, 0.03))
    for tz, sy in ((2.28, 1), (2.28, 0), (2.28, -1), (2.28, 2)):
        pass

    # -------------------------------------------------------------- roof name board
    sg = "BUSSTOP_Sign"
    bilingual_sign(B, sg, "sign_busstand", (121.62, -18.0, 5.32), 9.0, 3.0, facing="west",
                   backing="navy", hindi=BUS_HI, hindi_band=0.52, hindi_size=0.40,
                   hindi_mat="hindi_white", trim="gold", trim_t=0.065)
    for py in (-22.2, -18.0, -13.8):
        B.tube(sg, "metal_dark", (121.72, py, 3.3), (121.72, py, 7.45), 0.085, sides=8)
        B.tube(sg, "metal_dark", (121.72, py, 4.15), (130.0, py, 4.05), 0.055, sides=8)
    for pz in (4.25, 6.95):
        B.box(sg, "metal_dark", (121.72, -18.0, pz), (0.09, 12.9, 0.08))
    # two back braces
    for py in (-22.2, -13.8):
        B.tube(sg, "metal_dark", (121.72, py, 7.2), (126.6, py, 4.0), 0.05, sides=8)

    # -------------------------------------------------------------- enquiry / ticket kiosk
    kw = "BUSSTOP_Kiosk"
    kx0, kx1, ky0, ky1 = 133.9, 138.6, -24.5, -19.3
    kcx, kcy = (kx0 + kx1) / 2, (ky0 + ky1) / 2
    kz0, kz1 = 0.18, 2.95
    B.box(kw, "plaster_cream", (kx0 + 0.1, kcy, (kz0 + kz1) / 2), (0.2, ky1 - ky0, kz1 - kz0), tile=3.0)
    B.box(kw, "plaster_cream", (kx1 - 0.1, kcy, (kz0 + kz1) / 2), (0.2, ky1 - ky0, kz1 - kz0), tile=3.0)
    B.box(kw, "plaster_cream", (kcx, ky0 + 0.1, (kz0 + kz1) / 2), (kx1 - kx0, 0.2, kz1 - kz0), tile=3.0)
    B.box(kw, "plaster_cream", (kcx, ky1 - 0.1, (kz0 + kz1) / 2), (kx1 - kx0, 0.2, kz1 - kz0), tile=3.0)
    B.box(kw, "navy", (kcx, kcy, kz0 + 0.09), (kx1 - kx0 - 0.3, ky1 - ky0 - 0.3, 0.18))
    B.box(kw, "plaster_white", (kcx, kcy, kz1 + 0.09), (kx1 - kx0 + 0.9, ky1 - ky0 + 0.9, 0.18), tile=3.0)
    # counter window on the west face (facing shelter)
    face_box(B, kw, "darkgrey", kx0, kcy, 1.86, 3.1, 1.05, "west", depth=0.06, out=0.03)
    face_box(B, kw, "glass", kx0, kcy, 1.98, 3.0, 0.82, "west", depth=0.03, out=0.06)
    face_box(B, kw, "wood", kx0, kcy, 1.31, 3.5, 0.07, "west", depth=0.52, out=0.26)
    face_box(B, kw, "navy", kx0, kcy, 2.62, 4.6, 0.50, "west", depth=0.12, out=0.06)
    face_box(B, kw, "gold", kx0, kcy, 2.36, 4.6, 0.045, "west", depth=0.05, out=0.125)
    B.panel(kw, "poster_exchange", (kx0 - 0.86, -22.75, 1.72), 0.78, 1.04, "west", offset=0.0)
    B.panel(kw, "poster_5g", (kx0 - 0.86, -21.1, 1.72), 0.78, 1.04, "west", offset=0.0)
    B.box(kw, "glass_blue", (kx0 - 0.85, kcy, 1.72), (0.05, 2.5, 1.2))
    # clock on kiosk facade
    B.tube("BUSSTOP_Clock", "white", (kx0 - 0.04, -22.4, 2.66), (kx0 - 0.09, -22.4, 2.66), 0.24, sides=16)
    B.tube("BUSSTOP_Clock", "navy", (kx0 - 0.09, -22.4, 2.66), (kx0 - 0.115, -22.4, 2.66), 0.19, sides=16)
    B.box("BUSSTOP_Clock", "white", (kx0 - 0.115, -22.4, 2.73), (0.015, 0.035, 0.16))
    B.box("BUSSTOP_Clock", "white", (kx0 - 0.118, -22.31, 2.66), (0.015, 0.17, 0.035))
    add_marker("MARKER_BusStand_Enquiry", (kx0 - 0.9, kcy + 1.6, 0.22), size=0.5)

    # -------------------------------------------------------------- benches
    bch = "BUSSTOP_Benches"
    for row_x, ys in ((128.6, (-23.0, -19.6, -16.2, -12.8)), (132.5, (-23.0, -19.6, -16.2))):
        for by in ys:
            from town_parts import bench
            bench(B, bch, row_x, by, yaw=-math.pi / 2, length=2.4, z=0.182, mat="wood")
    # low table between rows
    B.box(bch, "metal_dark", (130.55, -21.3, 0.182 + 0.42), (0.65, 1.3, 0.05))
    B.box(bch, "glass", (130.55, -21.3, 0.182 + 0.455), (0.72, 1.36, 0.02))
    for sx in (-0.24, 0.24):
        for sy in (-0.55, 0.55):
            B.box(bch, "metal_dark", (130.55 + sx, -21.3 + sy, 0.182 + 0.21), (0.045, 0.045, 0.42))
    for i in range(3):
        B.box(bch, ["white", "pink", "skyblue"][i], (130.42 + i * 0.11, -21.3 - 0.2 + i * 0.18, 0.182 + 0.485),
              (0.22, 0.30, 0.03), rot=(0, 0, 0.15 - i * 0.12))

    # -------------------------------------------------------------- front railing + bollards
    for (y0, y1) in ((-24.3, -21.2), (-20.8, -15.2), (-14.8, -11.9)):
        railing_straight(B, "BUSSTOP_Railing", "metal_steel", (121.55, y0), (121.55, y1), 0.18, h=0.92, spacing=0.55, r=0.028)
    for by in (-20.95, -15.0):
        bollard(B, "BUSSTOP_Railing", 121.55, by, 0.18, "yellow")
    # yellow boarding strip
    B.box("BUSSTOP_Railing", "road_yellow", (122.3, -18.0, 0.183), (0.18, 13.0, 0.012))
    B.box("BUSSTOP_Railing", "road_yellow", (121.55, -18.0, 0.183), (8.2, 0.18, 0.012)) if False else None

    # -------------------------------------------------------------- greenery & bins
    planter_box(B, "BUSSTOP_Green", 138.95, 139.85, -24.4, -11.6, z=0.18, h=0.45, mat="concrete", seed=7)
    dustbin(B, "BUSSTOP_Green", 122.1, -24.55, 0.18, "green")
    dustbin(B, "BUSSTOP_Green", 122.1, -11.5, 0.18, "blue")
    potted_plant(B, "BUSSTOP_Green", 138.8, -19.2, 0.18, 1.4, "green", 31) if False else None
    # notice boards on kiosk south side
    B.box("BUSSTOP_Kiosk", "white", (136.2, ky0 - 0.02, 1.95), (3.2, 0.05, 1.1))
    for i in range(3):
        B.box("BUSSTOP_Kiosk", ["orange", "teal", "navy"][i], (135.1 + i * 1.1, ky0 - 0.055, 2.32), (0.9, 0.012, 0.14))
        for r in range(4):
            B.box("BUSSTOP_Kiosk", "darkgrey", (135.1 + i * 1.1, ky0 - 0.055, 2.12 - r * 0.15), (0.78, 0.012, 0.035))


def build_busstand(B):
    # ------------------------------------------------------------------ site slab
    B.box("BUSSTOP_Slab", "concrete", (123.0, -18.0, 0.065), (36.0, 15.2, 0.13), tile=3.0)
    B.box("BUSSTOP_Slab", "curb", (104.95, -18.0, 0.10), (0.22, 15.2, 0.20))
    # bus bays paving + bay markings
    for bx in (108.3, 112.1, 115.9, 119.7):
        B.box("BUSSTOP_BayLines", "road_yellow", (bx, -18.3, 0.134), (0.12, 12.6, 0.012))
    B.box("BUSSTOP_BayLines", "road_white", (113.95, -12.05, 0.134), (11.7, 0.14, 0.012))
    B.box("BUSSTOP_BayLines", "road_white", (113.95, -24.55, 0.134), (11.7, 0.14, 0.012))
    for bx in (110.2, 114.0, 117.8):
        B.box("BUSSTOP_BayLines", "road_white", (bx, -19.6, 0.134), (0.75, 2.3, 0.012))
    for bx in (110.2, 114.0, 117.8):
        B.box("BUSSTOP_BayLines", "road_white", (bx - 0.22, -19.9, 0.142), (0.14, 0.62, 0.012), rot=(0, 0, -0.6))
        B.box("BUSSTOP_BayLines", "road_white", (bx + 0.22, -19.9, 0.142), (0.14, 0.62, 0.012), rot=(0, 0, 0.6))
    # kerb edge along road
    B.box("BUSSTOP_Slab", "curb", (105.05, -18.0, 0.09), (0.2, 15.4, 0.18))
    # yellow no-horn / slow paint block on the road edge
    for k in range(7):
        B.box("BUSSTOP_BayLines", "road_yellow", (105.55, -24.2 + k * 2.1, 0.132), (0.55, 1.1, 0.012))

    # parked city buses (z=0.13 sits on slab)
    bus(B, "BUSSTOP_Bus1", 110.2, -18.3, yaw=math.pi / 2, color="skyblue", accent="navy", z=0.13, kind="city")
    bus(B, "BUSSTOP_Bus2", 114.0, -18.3, yaw=math.pi / 2, color="green", accent="white", z=0.13, kind="city")
    # destination board on bus 1 front
    B.box("BUSSTOP_Bus1", "black", (110.2, -13.17, 2.86), (1.35, 0.035, 0.26))
    B.box("BUSSTOP_Bus1", "emit_orange", (110.2, -13.19, 2.86), (1.15, 0.02, 0.14))
    B.box("BUSSTOP_Bus2", "black", (114.0, -13.17, 2.86), (1.35, 0.035, 0.26))
    B.box("BUSSTOP_Bus2", "emit_orange", (114.0, -13.19, 2.86), (1.1, 0.02, 0.14))
    # roof AC pods
    for bx in (110.2, 114.0):
        B.box("BUSSTOP_Bus1" if bx < 112 else "BUSSTOP_Bus2", "white", (bx, -19.4, 3.51), (1.5, 2.2, 0.24))

    _shelter(B)

    # ------------------------------------------------------------------ boundary walls
    wl = "BUSSTOP_Walls"
    for (y, x0, x1) in ((-10.85, 122.2, 139.6), (-25.15, 105.4, 122.2)):
        B.box(wl, "brick_red", ((x0 + x1) / 2, y, 0.72), (x1 - x0, 0.24, 1.24), tile=2.0)
        B.box(wl, "concrete", ((x0 + x1) / 2, y, 1.39), (x1 - x0 + 0.08, 0.36, 0.08))
    B.box(wl, "brick_red", (139.85, -18.0, 0.72), (0.24, 14.5, 1.24), tile=2.0)
    B.box(wl, "concrete", (139.85, -18.0, 1.39), (0.36, 14.6, 0.08))
    for (px, py) in ((122.3, -10.85), (130.9, -10.85), (139.6, -10.85), (122.3, -25.15), (139.6, -25.15),
                     (105.5, -25.15), (139.85, -18.0), (139.85, -11.0), (139.85, -25.0)):
        B.box(wl, "plaster_cream", (px, py, 0.82), (0.40, 0.40, 1.64))
        B.box(wl, "concrete", (px, py, 1.70), (0.5, 0.5, 0.10))
    # entry name plate on the corner pillar facing the road
    from town_facade import sign_box
    sign_box(B, "BUSSTOP_WallSign", "sign_busstand", 105.32, -25.15, 1.15, 1.6, 1.6 / 3.0, "west",
             backing="navy", pad=0.08, depth=0.05, offset=0.0, backing_depth=0.08, trim="yellow", trim_t=0.03)

    # planters along the south wall and north-east corner
    planter_box(B, "BUSSTOP_Green", 133.2, 138.8, -10.55, -9.95, z=0.10, h=0.45, mat="brick_red", seed=15) if False else None
    # a couple of trees outside the north wall for shade
    from town_parts import tree
    tree(B, "BUSSTOP_Green", 127.0, -9.4, kind="neem", scale=1.15, seed=41, base_z=0.02)
    tree(B, "BUSSTOP_Green", 136.2, -9.4, kind="gulmohar", scale=1.0, seed=42, base_z=0.02)

    # ------------------------------------------------------------------ markers & preview lights
    add_marker("MARKER_BusStand_Shelter", (129.8, -18.0, 0.24), size=0.8)
    add_marker("MARKER_BusStand_Bay1", (110.2, -14.0, 0.20), size=0.55)
    add_marker("MARKER_BusStand_Bay2", (114.0, -14.0, 0.20), size=0.55)
    add_marker("MARKER_BusStand_Bay3", (117.8, -18.0, 0.20), size=0.55)
    add_marker("MARKER_BusStand_Entrance", (105.6, -12.0, 0.20), size=0.7, display="ARROWS")
    add_marker("MARKER_BusStand_Sign", (121.4, -18.0, 5.3), size=0.6)
    for i, (lx, ly, lz) in enumerate([(125.4, -22.2, 3.55), (125.4, -13.8, 3.55), (130.4, -18.0, 3.62),
                                      (134.8, -22.2, 3.60), (134.8, -18.0, 3.60), (134.8, -13.8, 3.60)], start=1):
        add_marker(f"LIGHT_BusStand_{i:02d}", (lx, ly, lz), col_name="12_LightPositions", size=0.3, display="SPHERE")
    add_light("PL_BusStand_1", (126.0, -18.0, 3.5), energy=380, color=(0.95, 0.97, 1.0), radius=0.5)
    add_light("PL_BusStand_2", (133.5, -18.0, 3.5), energy=380, color=(0.95, 0.97, 1.0), radius=0.5)
    add_light("PL_BusStand_Kiosk", (132.6, -21.8, 2.6), energy=180, color=(1.0, 0.86, 0.7), radius=0.35)
