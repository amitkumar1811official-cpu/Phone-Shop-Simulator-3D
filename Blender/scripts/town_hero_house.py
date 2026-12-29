"""Enterable player house ('My Home'): yard, porch, living room, bedroom, kitchen, bathroom, study."""
import math
import random
from town_config import FLOOR_TOP, PLOT_TOP, SIDEWALK_TOP
from town_lib import add_marker, add_light
from town_parts import (wall_with_openings, window_x, window_y, bilingual_sign, ac_outdoor_unit, water_tank,
                        parapet, potted_plant, shrub, planter_box, compound_wall, gate_pillar)
from town_furniture import (shelf_unit, computer_desk_set, office_chair, sofa, tv_unit, bed, wardrobe, dining_set,
                            fridge, toilet, wash_basin, ceiling_fan, ceiling_light, bookshelf, rug)
from town_vehicle import lbox

X0, X1, Y0, Y1 = -68.0, -48.0, 39.6, 56.8
YARD = (-70.6, -45.4, 37.85, 59.2)


def _wood_door(B, hinge, angle_deg, width, height, zf, chunk="HOUSE_Doors"):
    ang = math.radians(angle_deg)
    hx, hy = hinge
    cx = hx + math.cos(ang) * width / 2
    cy = hy + math.sin(ang) * width / 2
    B.box(chunk, "wood_dark", (cx, cy, zf + height / 2), (width, 0.055, height), rot=(0, 0, ang))
    # raised panels on both faces
    for dy in (-0.035, 0.035):
        for px, pz, sh in ((width / 2, height * 0.28, height * 0.36), (width / 2, height * 0.72, height * 0.36)):
            lbox(B, chunk, "wood", hx, hy, ang, px, dy, zf + pz, (width * 0.68, 0.025, sh), zbase=0)
    # brass handle + kick plate
    lbox(B, chunk, "brass", hx, hy, ang, width - 0.13, -0.06, zf + 1.02, (0.045, 0.055, 0.16), zbase=0)
    lbox(B, chunk, "brass", hx, hy, ang, width - 0.13, 0.06, zf + 1.02, (0.045, 0.055, 0.16), zbase=0)
    lbox(B, chunk, "brass", hx, hy, ang, width / 2, 0.0, zf + 0.12, (width * 0.92, 0.065, 0.08), zbase=0)


def build_house(B):
    x0, x1, y0, y1 = X0, X1, Y0, Y1
    zf = FLOOR_TOP
    t = 0.24
    zt = 3.40  # wall top (roof slab bottom)
    ycw = y0 + t / 2
    yce = y1 - t / 2
    xcw = x0 + t / 2
    xce = x1 - t / 2
    xp = -56.12      # vertical interior partition centre
    yp_lb = 47.20    # living / bedroom partition centre
    yp_kb = 46.12    # kitchen / bathroom partition centre
    yp_bs = 49.90    # bathroom / study partition centre

    # ---------------- yard, boundary, gate ----------------
    B.box("HOUSE_Yard", "dirt", ((YARD[0] + YARD[1]) / 2, (YARD[2] + YARD[3]) / 2, 0.04), (YARD[1] - YARD[0], YARD[3] - YARD[2], 0.10))
    compound_wall(B, "HOUSE_YardWall", YARD[0], YARD[1], YARD[2], YARD[3], h=1.22, mat="brick_red",
                  thick=0.22, gap_front=(-59.45, -56.35), z=0.09)
    gate_pillar(B, "HOUSE_Gate", -59.6, YARD[2], 0.09, h=2.18, mat="plaster_cream")
    gate_pillar(B, "HOUSE_Gate", -56.2, YARD[2], 0.09, h=2.18, mat="plaster_cream")
    # paver path from gate to porch + porch slab
    B.box("HOUSE_Yard", "tile_shop_cream", (-57.9, 38.75, 0.145), (2.9, 1.85, 0.09), tile=2.4)
    # lawns & flower beds
    B.box("HOUSE_Yard", "grass", (-64.0, 38.55, 0.10), (11.2, 1.10, 0.05), tile=6.0)
    B.box("HOUSE_Yard", "grass", (-51.8, 38.60, 0.10), (9.4, 1.20, 0.05), tile=6.0)
    planter_box(B, "HOUSE_Garden", -69.9, -62.6, 38.25, 39.0, 0.10, h=0.35, mat="brick_red", seed=5)
    planter_box(B, "HOUSE_Garden", -55.4, -46.2, 38.3, 39.0, 0.10, h=0.35, mat="brick_red", seed=6)
    shrub(B, "HOUSE_Garden", -69.4, 40.2, 0.10, 1.2, "flower", 21)
    shrub(B, "HOUSE_Garden", -69.2, 57.2, 0.10, 1.35, "green", 22)
    shrub(B, "HOUSE_Garden", -46.5, 40.6, 0.10, 1.2, "flower", 23)
    shrub(B, "HOUSE_Garden", -46.6, 57.6, 0.10, 1.3, "green", 24)
    potted_plant(B, "HOUSE_Garden", -60.9, 38.9, 0.20, 1.05, "flower", 3)
    potted_plant(B, "HOUSE_Garden", -55.3, 39.0, 0.20, 1.05, "green", 4)
    # open iron gate leaves (decorative, parked inward along path edges)
    for (gx, ang) in ((-59.3, math.radians(-100)), (-56.5, math.radians(-80))):
        B.box("HOUSE_Gate", "metal_dark", (gx + math.cos(ang) * 0.7, 38.0 + math.sin(ang) * 0.7, 1.05), (1.4, 0.05, 0.06), rot=(0, 0, ang))
        B.box("HOUSE_Gate", "metal_dark", (gx + math.cos(ang) * 0.7, 38.0 + math.sin(ang) * 0.7, 0.62), (1.4, 0.04, 0.04), rot=(0, 0, ang))
        for i in range(6):
            bx = gx + math.cos(ang) * (0.12 + i * 0.25)
            by = 38.0 + math.sin(ang) * (0.12 + i * 0.25)
            B.tube("HOUSE_Gate", "metal_dark", (bx, by, 0.30), (bx, by, 1.12), 0.022, sides=6)
    # nameplate
    bilingual_sign(B, "HOUSE_Gate", "sign_house", (-54.0, YARD[2] - 0.12, 0.83), 1.85, 0.60,
                   facing="south", backing="darkbrown", hindi=None, trim=None)

    # ---------------- foundation / floor ----------------
    B.box("HOUSE_Floor", "tile_house_ivory", ((x0 + x1) / 2, (y0 + y1) / 2, 0.10), (x1 - x0, y1 - y0, 0.20), tile=2.4)
    # room floor overlays
    B.box("HOUSE_Floor", "tile_kitchen", ((xp + t / 2 + x1 - t) / 2, (y0 + t + yp_kb - 0.10) / 2, zf + 0.004),
          (x1 - t - (xp + t / 2), yp_kb - 0.10 - (y0 + t), 0.016), tile=2.0)
    B.box("HOUSE_Floor", "tile_bath_blue", ((xp + t / 2 + x1 - t) / 2, (yp_kb + 0.10 + yp_bs - 0.10) / 2, zf + 0.004),
          (x1 - t - (xp + t / 2), yp_bs - yp_kb - 0.20, 0.016), tile=2.0)
    B.box("HOUSE_Floor", "wood", ((xp + t / 2 + x1 - t) / 2, (yp_bs + 0.10 + y1 - t) / 2, zf + 0.004),
          (x1 - t - (xp + t / 2), y1 - t - (yp_bs + 0.10), 0.016), tile=1.2)
    # porch / steps
    B.box("HOUSE_Porch", "tile_shop_grey", (-58.2, 39.00, 0.07), (4.8, 1.28, 0.18))
    B.box("HOUSE_Porch", "concrete", (-58.2, 38.34, 0.045), (4.9, 0.30, 0.09))

    # ---------------- exterior walls with openings ----------------
    front_openings = [(-66.5, -63.5, 1.25, 2.55), (-58.9, -57.5, zf, 2.45), (-54.2, -51.2, 1.40, 2.50)]
    wall_with_openings(B, "HOUSE_Shell", "plaster_cream", "x", ycw, x0, x1, zf, zt, t, front_openings)
    back_openings = [(-66.6, -63.6, 1.30, 2.55), (-53.4, -50.8, 1.30, 2.50)]
    wall_with_openings(B, "HOUSE_Shell", "plaster_cream", "x", yce, x0, x1, zf, zt, t, back_openings)
    west_openings = [(42.2, 44.8, 1.25, 2.55), (49.8, 51.2, 1.25, 2.55)]
    wall_with_openings(B, "HOUSE_Shell", "plaster_cream", "y", xcw, y0, y1, zf, zt, t, west_openings)
    east_openings = [(42.0, 44.2, 1.50, 2.50), (47.3, 49.1, 2.15, 2.80), (53.0, 55.2, 1.30, 2.50)]
    wall_with_openings(B, "HOUSE_Shell", "plaster_cream", "y", xce, y0, y1, zf, zt, t, east_openings)
    # stone plinth band on exterior
    for (bx, by, sx, sy) in [((x0 + x1) / 2, y0 - 0.01, x1 - x0 + 0.08, 0.08), ((x0 + x1) / 2, y1 + 0.01, x1 - x0 + 0.08, 0.08),
                             (x0 - 0.01, (y0 + y1) / 2, 0.08, y1 - y0), (x1 + 0.01, (y0 + y1) / 2, 0.08, y1 - y0)]:
        B.box("HOUSE_Exterior", "stone_cladding", (bx, by, 0.62), (sx, sy, 0.84), tile=2.0)
    # exterior accent bands (terracotta)
    B.box("HOUSE_Exterior", "plaster_terracotta", ((x0 + x1) / 2, y0 - 0.012, 3.10), (x1 - x0 + 0.05, 0.05, 0.22))
    B.box("HOUSE_Exterior", "plaster_terracotta", ((x0 + x1) / 2, y1 + 0.012, 3.10), (x1 - x0 + 0.05, 0.05, 0.22))
    B.box("HOUSE_Exterior", "plaster_terracotta", (x0 - 0.012, (y0 + y1) / 2, 3.10), (0.05, y1 - y0, 0.22))
    B.box("HOUSE_Exterior", "plaster_terracotta", (x1 + 0.012, (y0 + y1) / 2, 3.10), (0.05, y1 - y0, 0.22))

    # windows (glass + frames + grilles)
    window_x(B, "HOUSE_Windows", -65.0, ycw, 1.90, 3.0, 1.30, glass="glass", frame="darkbrown", sill_mat="concrete")
    window_x(B, "HOUSE_Windows", -52.7, ycw, 1.95, 3.0, 1.10, glass="glass", frame="darkbrown", sill_mat="concrete")
    window_x(B, "HOUSE_Windows", -65.1, yce, 1.925, 3.0, 1.25, glass="glass", frame="darkbrown", sill_mat="concrete")
    window_x(B, "HOUSE_Windows", -52.1, yce, 1.90, 2.6, 1.20, glass="glass", frame="darkbrown", sill_mat="concrete")
    window_y(B, "HOUSE_Windows", xcw, 43.5, 1.90, 2.6, 1.30, glass="glass", frame="darkbrown", sill_mat="concrete")
    window_y(B, "HOUSE_Windows", xcw, 50.5, 1.90, 1.4, 1.30, glass="glass", frame="darkbrown", sill_mat="concrete")
    window_y(B, "HOUSE_Windows", xce, 43.1, 2.00, 2.2, 1.0, glass="glass", frame="darkbrown", sill_mat="concrete")
    window_y(B, "HOUSE_Windows", xce, 48.2, 2.475, 1.8, 0.65, glass="glass_blue", frame="white", bars=True, transom=False, sill_mat="concrete")
    window_y(B, "HOUSE_Windows", xce, 54.1, 1.90, 2.2, 1.20, glass="glass", frame="darkbrown", sill_mat="concrete")
    # front door frame + open wooden door + porch roof
    for xx in (-58.97, -57.43):
        B.box("HOUSE_Porch", "darkbrown", (xx, ycw - 0.02, zf + 1.17), (0.14, 0.32, 2.34))
    B.box("HOUSE_Porch", "darkbrown", (-58.2, ycw - 0.02, 2.49), (1.80, 0.34, 0.14))
    _wood_door(B, (-58.82, 39.90), 79.0, 1.30, 2.20, zf)
    B.box("HOUSE_Porch", "concrete", (-58.2, 38.95, 2.77), (5.0, 1.55, 0.16))
    for xx in (-60.35, -56.05):
        B.box("HOUSE_Porch", "plaster_cream", (xx, 38.38, zf + 1.27), (0.26, 0.26, 2.54))
        B.box("HOUSE_Porch", "concrete", (xx, 38.38, zf + 0.14), (0.34, 0.34, 0.28))
    B.box("HOUSE_Porch", "emit_warm", (-58.2, 38.85, 2.675), (0.36, 0.36, 0.035))
    # doorbell / nameplate light
    B.box("HOUSE_Porch", "emit_warm", (-57.2, y0 - 0.04, 2.1), (0.11, 0.08, 0.16))
    B.box("HOUSE_Porch", "black", (-57.2, y0 - 0.04, 2.15), (0.16, 0.12, 0.24))

    # ---------------- interior partitions ----------------
    # vertical partition x = xp, full depth of interior
    v_open = [(41.0, 42.4, zf, 2.30), (47.7, 48.9, zf, 2.25), (53.0, 54.2, zf, 2.25)]
    wall_with_openings(B, "HOUSE_Partitions", "plaster_cream", "y", xp, y0 + t, y1 - t, zf, zt, 0.24, v_open)
    # living / bedroom wall (west side)
    wall_with_openings(B, "HOUSE_Partitions", "plaster_cream", "x", yp_lb, x0 + t, xp - 0.12, zf, zt, 0.22,
                       [(-60.3, -59.0, zf, 2.30)])
    # kitchen / bathroom & bathroom / study walls (east side)
    wall_with_openings(B, "HOUSE_Partitions", "plaster_cream", "x", yp_kb, xp + 0.12, x1 - t, zf, zt, 0.20)
    wall_with_openings(B, "HOUSE_Partitions", "plaster_cream", "x", yp_bs, xp + 0.12, x1 - t, zf, zt, 0.20)
    # interior door leaves (open) for bedroom / bathroom / study
    # bedroom door leaf hinged at west jamb, swung into bedroom
    lbox_door = lambda hinge, ang, w, h, mat="wood": _wood_door(B, hinge, ang, w, h, zf, chunk="HOUSE_Doors")
    lbox_door((-60.26, yp_lb + 0.11), 86.0, 1.22, 2.14)
    lbox_door((xp + 0.12, 47.68), 15.0, 1.14, 2.08)     # bathroom door swung into bathroom (+x)
    lbox_door((xp + 0.12, 53.0), 20.0, 1.15, 2.08)      # study door swung into study
    # kitchen doorway open (no leaf)
    # door frames
    for (yy, op, ax) in [(yp_lb, (-60.3, -59.0), "x"), (yp_kb, None, None)]:
        pass
    for (xx, zz) in [(xp, 2.31), (xp, 2.27), (xp, 2.27)]:
        pass

    # ---------------- structure accents: TV wall, paint ----------------
    B.box("HOUSE_Decor", "plaster_ochre", (-63.4, yp_lb - 0.115, zf + 1.55), (4.3, 0.025, 2.75))
    # wooden battens on TV accent wall
    for i in range(9):
        bx = -65.4 + i * 0.5
        B.box("HOUSE_Decor", "wood_dark", (bx, yp_lb - 0.135, zf + 1.55), (0.045, 0.025, 2.70))
    # bedroom accent panel behind bed (west wall, facing east)
    B.box("HOUSE_Decor", "plaster_sand", (x0 + t + 0.02, 52.5, zf + 1.7), (0.025, 4.4, 2.9))
    for i in range(5):
        B.box("HOUSE_Decor", "wood", (x0 + t + 0.04, 50.8 + i * 0.85, zf + 1.7), (0.025, 0.06, 2.8))

    # ---------------- roof slab, terrace, parapet ----------------
    B.box("HOUSE_Roof", "plaster_white", ((x0 + x1) / 2, (y0 + y1) / 2, zt + 0.12), (20.5, 17.5, 0.24))
    B.box("HOUSE_Roof", "tile_terrace", ((x0 + x1) / 2, (y0 + y1) / 2, zt + 0.255), (20.3, 17.3, 0.035), tile=2.5)
    parapet(B, "HOUSE_Parapet", x0 - 0.2, x1 + 0.2, y0 - 0.2, y1 + 0.2, zt + 0.27, "plaster_cream", h=0.86, t=0.17)
    # roof details: water tank, solar panels, drying rack, AC
    water_tank(B, "HOUSE_RoofDetails", -66.0, 55.7, zt + 0.27, "black", r=0.80, h=1.30)
    for row, (px, py) in enumerate([(-52.6, 54.6), (-50.0, 54.6)]):
        B.box("HOUSE_RoofDetails", "metal_steel", (px, py, zt + 0.78), (2.05, 0.06, 0.06))
        B.box("HOUSE_RoofDetails", "metal_steel", (px, py - 0.7, zt + 0.42), (0.08, 0.08, 0.48))
        B.box("HOUSE_RoofDetails", "metal_steel", (px, py + 0.7, zt + 0.78), (0.08, 0.08, 0.30))
        B.box("HOUSE_RoofDetails", "solar", (px, py, zt + 1.17), (2.1, 1.55, 0.06), rot=(math.radians(24), 0, 0))
    # small terrace garden + drying stand
    for i, px in enumerate([-64.0, -62.8, -61.6]):
        potted_plant(B, "HOUSE_RoofDetails", px, 43.0, zt + 0.27, 1.15, "flower" if i == 1 else "green", 30 + i)
    B.tube("HOUSE_RoofDetails", "metal_steel", (-55.0, 44.5, zt + 0.27), (-55.0, 44.5, zt + 2.0), 0.035, sides=6)
    B.tube("HOUSE_RoofDetails", "metal_steel", (-52.6, 44.5, zt + 0.27), (-52.6, 44.5, zt + 2.0), 0.035, sides=6)
    for zz in (1.35, 1.95):
        B.tube("HOUSE_RoofDetails", "metal_steel", (-55.0, 44.5, zt + zz), (-52.6, 44.5, zt + zz), 0.02, sides=6)
    for i, col in enumerate(["maroon", "teal", "yellow"]):
        B.box("HOUSE_RoofDetails", col, (-54.3 + i * 0.55, 44.5, zt + 1.46), (0.42, 0.025, 0.62))
    ac_outdoor_unit(B, "HOUSE_RoofDetails", -49.0, 41.0, zt + 0.72, "south")

    # exterior AC units + drain pipes
    ac_outdoor_unit(B, "HOUSE_Exterior", x0 - 0.20, 53.0, 2.95, "west")
    ac_outdoor_unit(B, "HOUSE_Exterior", x1 + 0.20, 40.9, 3.0, "east")
    for (px, py) in [(x0 - 0.06, y0 - 0.06), (x1 + 0.06, y0 - 0.06), (x1 + 0.06, y1 + 0.06), (x0 - 0.06, y1 + 0.06)]:
        B.tube("HOUSE_Exterior", "lightgrey", (px, py, 0.02), (px, py, zt + 0.35), 0.05, sides=8)

    # =====================================================================
    # LIVING ROOM  x[-67.76, -56.24] y[39.84, 47.09]
    # =====================================================================
    ck = "HOUSE_Living"
    rug(B, ck, -63.4, 43.7, zf + 0.02, 3.7, 2.8, 0.0, "fabric_maroon", "fabric_beige")
    sofa(B, ck, -63.4, 42.45, zf, yaw=math.pi, w=2.65, mat="fabric_teal")
    # coffee table
    B.box(ck, "wood", (-63.4, 44.35, zf + 0.40), (1.28, 0.66, 0.055))
    B.box(ck, "glass", (-63.4, 44.35, zf + 0.435), (1.10, 0.52, 0.018))
    for sx in (-1, 1):
        for sy in (-1, 1):
            B.box(ck, "wood_dark", (-63.4 + sx * 0.55, 44.35 + sy * 0.25, zf + 0.20), (0.055, 0.055, 0.38))
    B.box(ck, "wood_dark", (-63.4, 44.35, zf + 0.14), (1.12, 0.48, 0.035))
    # magazines + remote on coffee table
    B.box(ck, "white", (-63.7, 44.3, zf + 0.455), (0.28, 0.21, 0.02), rot=(0, 0, 0.25))
    B.box(ck, "orange", (-63.68, 44.3, zf + 0.47), (0.24, 0.17, 0.01), rot=(0, 0, 0.12))
    B.box(ck, "black", (-63.05, 44.45, zf + 0.46), (0.05, 0.17, 0.022), rot=(0, 0, -0.3))
    # single armchair facing west
    sofa(B, ck, -60.2, 44.05, zf, yaw=math.pi / 2, w=1.15, mat="fabric_maroon")
    # TV unit on partition wall + wall AC above
    tv_unit(B, ck, -63.4, 46.78, zf, yaw=0.0, w=2.25)
    B.box(ck, "white", (-63.4, yp_lb - 0.28, zf + 2.72), (1.05, 0.26, 0.31))
    B.box(ck, "darkgrey", (-63.4, yp_lb - 0.42, zf + 2.64), (0.86, 0.025, 0.045))
    # side table + lamp near west wall
    B.box(ck, "wood_dark", (-66.6, 45.9, zf + 0.25), (0.58, 0.58, 0.50))
    B.cyl(ck, "brass", (-66.6, 45.9, zf + 0.50), 0.07, 0.36, sides=10, r2=0.03)
    B.cyl(ck, "fabric_beige", (-66.6, 45.9, zf + 0.82), 0.21, 0.26, r2=0.14, sides=12, caps=False)
    B.cyl(ck, "emit_warm", (-66.6, 45.9, zf + 0.86), 0.10, 0.14, sides=10)
    # bookshelf on west wall facing east
    bookshelf(B, ck, -67.50, 45.6, zf, yaw=math.pi / 2, w=1.75, h=2.05, d=0.34, seed=31)
    # shoe cabinet + mirror near entrance on partition wall (west face, south of kitchen door)
    B.box(ck, "wood_light", (-56.56, 40.55, zf + 0.48), (0.32, 0.86, 0.96))
    B.box(ck, "wood_dark", (-56.56, 40.55, zf + 0.97), (0.36, 0.92, 0.045))
    B.box(ck, "glass", (-56.38, 40.55, zf + 1.78), (0.025, 0.72, 0.96))
    B.box(ck, "wood_dark", (-56.41, 40.55, zf + 1.78), (0.035, 0.82, 1.06))
    B.box(ck, "glass", (-56.385, 40.55, zf + 1.78), (0.02, 0.72, 0.96))
    # potted plant near TV
    potted_plant(B, ck, -66.9, 40.35, zf, 1.2, "green", 11)
    # curtains
    for (cx, cy, w, mat) in [(-67.55, 43.5, 0.26, "fabric_maroon"), (-60.6, 40.08, 0.28, "fabric_maroon"), (-55.0, 40.06, 0.0, "fabric_maroon")]:
        if w > 0:
            B.box(ck, mat, (cx, cy, zf + 1.92), (0.10 if cy > 41 else w, 0.9 if cy > 41 and cx < -67 else 0.12, 1.62))
    # explicitly add curtains for front living window (west side of front wall) & west window
    for sx in (-1, 1):
        B.box(ck, "fabric_maroon", (-65.0 + sx * 1.64, 39.93, zf + 1.92), (0.34, 0.10, 1.68))
    B.box(ck, "fabric_maroon", (-67.64, 43.5, zf + 1.92), (0.10, 0.34, 1.68))
    B.box(ck, "fabric_maroon", (-67.64, 44.5, zf + 1.92), (0.10, 0.20, 1.68))
    B.tube(ck, "chrome", (-65.0, 39.95, zf + 2.78), (-65.0, 39.95, zf + 2.78), 0.015, sides=6)
    # ceiling light + fan + light marker
    ceiling_fan(B, ck, -63.0, 43.4, zt - 0.18, "white")
    ceiling_light(B, "HOUSE_Lighting", -60.6, 43.2, zt - 0.06, "emit_warm", 0.55, 0.55)
    ceiling_light(B, "HOUSE_Lighting", -65.5, 45.2, zt - 0.06, "emit_warm", 0.32, 0.32)
    add_marker("LIGHT_House_01", (-60.6, 43.2, zt - 0.35), col_name="12_LightPositions", size=0.3, display="SPHERE")
    add_light("PL_House_Living", (-61.0, 43.4, zt - 0.35), energy=170, color=(1.0, 0.80, 0.60), radius=0.4)
    add_marker("MARKER_HouseSofa", (-63.4, 42.5, zf + 0.55), size=0.4, display="ARROWS")

    # =====================================================================
    # BEDROOM  x[-67.76, -56.36] y[47.31, 56.56]
    # =====================================================================
    cb = "HOUSE_Bedroom"
    bed(B, cb, -66.55, 52.5, zf, yaw=0.0, mat_sheet="fabric_beige", mat_blanket="fabric_teal", w=1.75, L=2.15)
    rug(B, cb, -64.6, 52.5, zf + 0.02, 3.6, 2.7, 0.0, "fabric_grey", "fabric_beige")
    # nightstands + bedside lamps
    for (ny, lamp_on) in ((50.95, True), (54.05, True)):
        B.box(cb, "wood_dark", (-67.30, ny, zf + 0.28), (0.52, 0.52, 0.56))
        B.box(cb, "wood_light", (-67.03, ny, zf + 0.44), (0.025, 0.44, 0.18))
        B.box(cb, "chrome", (-67.02, ny, zf + 0.44), (0.03, 0.14, 0.025))
        B.cyl(cb, "brass", (-67.30, ny, zf + 0.56), 0.035, 0.16, sides=8)
        B.cyl(cb, "fabric_beige", (-67.30, ny, zf + 0.70), 0.14, 0.16, r2=0.08, sides=10, caps=False)
        B.cyl(cb, "emit_warm", (-67.30, ny, zf + 0.73), 0.065, 0.10, sides=8)
    # wardrobe on north wall
    wardrobe(B, cb, -60.4, 56.21, zf, yaw=0.0, w=2.45, h=2.25, d=0.60, mat="wood_dark", panel="wood_light")
    # dresser + mirror on north wall east corner
    B.box(cb, "wood_dark", (-57.5, 56.22, zf + 0.42), (1.45, 0.50, 0.84))
    B.box(cb, "wood_light", (-57.5, 55.96, zf + 0.42), (1.32, 0.02, 0.68))
    for i in (-1, 1):
        B.box(cb, "chrome", (-57.5 + i * 0.34, 55.94, zf + 0.55), (0.20, 0.025, 0.025))
    B.box(cb, "wood_dark", (-57.5, 56.35, zf + 1.55), (1.15, 0.06, 1.05))
    B.box(cb, "glass", (-57.5, 56.31, zf + 1.55), (1.03, 0.025, 0.93))
    # wall TV on living partition, facing north
    B.panel(cb, "emit_screen", (-62.4, yp_lb + 0.125, zf + 2.12), 1.15, 0.66, "north", offset=0.03)
    B.box(cb, "black", (-62.4, yp_lb + 0.12, zf + 2.12), (1.24, 0.05, 0.74))
    B.panel(cb, "emit_screen", (-62.4, yp_lb + 0.15, zf + 2.12), 1.12, 0.62, "north", offset=0.0)
    # reading corner chair by window
    sofa(B, cb, -60.0, 50.0, zf, yaw=math.pi * 0.75, w=0.95, mat="fabric_beige")
    B.box(cb, "wood", (-60.4, 51.0, zf + 0.36), (0.46, 0.46, 0.045))
    B.box(cb, "wood_dark", (-60.4, 51.0, zf + 0.18), (0.08, 0.08, 0.34))
    B.box(cb, "white", (-60.4, 51.0, zf + 0.395), (0.22, 0.16, 0.035))
    # curtains on back and west windows
    for sx in (-1, 1):
        B.box(cb, "fabric_teal", (-65.1 + sx * 1.64, 56.51, zf + 1.92), (0.32, 0.08, 1.62))
    B.box(cb, "fabric_teal", (-67.62, 50.5, zf + 1.92), (0.08, 0.25, 1.62))
    B.box(cb, "fabric_teal", (-67.62, 49.3, zf + 1.92), (0.08, 0.25, 1.62))
    # ceiling fan + light
    ceiling_fan(B, cb, -62.0, 52.0, zt - 0.18, "white")
    ceiling_light(B, "HOUSE_Lighting", -61.2, 52.2, zt - 0.06, "emit_warm", 0.50, 0.50)
    add_marker("LIGHT_House_02", (-61.2, 52.2, zt - 0.35), col_name="12_LightPositions", size=0.3, display="SPHERE")
    add_light("PL_House_Bedroom", (-62.0, 52.3, zt - 0.35), energy=175, color=(1.0, 0.78, 0.56), radius=0.4)
    add_marker("MARKER_HouseBed", (-65.6, 52.5, zf + 0.68), size=0.45, display="ARROWS")

    # =====================================================================
    # KITCHEN  x[-56.0, -48.24] y[39.84, 46.02]
    # =====================================================================
    ck = "HOUSE_Kitchen"
    # base cabinets along south wall (under window) and east wall
    B.box(ck, "wood_light", (-51.35, 40.17, zf + 0.40), (6.25, 0.62, 0.80))
    B.box(ck, "concrete", (-51.35, 40.16, zf + 0.825), (6.35, 0.66, 0.055))
    # cabinets along east wall
    B.box(ck, "wood_light", (xce - 0.31, 42.55, zf + 0.40), (0.62, 4.85, 0.80))
    B.box(ck, "concrete", (xce - 0.32, 42.55, zf + 0.825), (0.66, 4.95, 0.055))
    # cabinet door fronts (south run facing north into kitchen)
    for i in range(5):
        dx = -54.05 + i * 1.22
        B.box(ck, "wood", (dx, 40.50, zf + 0.42), (1.08, 0.025, 0.66))
        B.box(ck, "chrome", (dx, 40.53, zf + 0.52), (0.18, 0.035, 0.03))
    # east run fronts facing west
    for i in range(4):
        dy = 40.55 + i * 1.15
        B.box(ck, "wood", (xce - 0.635, dy, zf + 0.42), (0.025, 1.02, 0.66))
        B.box(ck, "chrome", (xce - 0.67, dy, zf + 0.52), (0.035, 0.18, 0.03))
    # sink (under window) + faucet
    B.box(ck, "metal_steel", (-52.7, 40.18, zf + 0.842), (0.82, 0.48, 0.035))
    B.box(ck, "darkgrey", (-52.7, 40.18, zf + 0.86), (0.72, 0.38, 0.018))
    B.tube(ck, "chrome", (-52.7, 39.94, zf + 0.85), (-52.7, 39.94, zf + 1.13), 0.022, sides=8)
    B.tube(ck, "chrome", (-52.7, 39.94, zf + 1.13), (-52.7, 40.22, zf + 1.17), 0.018, sides=8)
    B.tube(ck, "chrome", (-52.7, 40.22, zf + 1.17), (-52.7, 40.22, zf + 1.09), 0.016, sides=8)
    # hob + chimney on south run (right of window)
    B.box(ck, "black", (-49.4, 40.16, zf + 0.86), (0.70, 0.48, 0.02))
    for (dx, dy) in [(-0.17, -0.10), (0.17, -0.10), (-0.17, 0.11), (0.17, 0.11)]:
        B.cyl(ck, "darkgrey", (-49.4 + dx, 40.16 + dy, zf + 0.87), 0.085, 0.015, sides=12)
    B.box(ck, "metal_steel", (-49.4, 39.79, zf + 1.82), (0.74, 0.34, 0.36))
    B.box(ck, "metal_dark", (-49.4, 39.84, zf + 2.46), (0.26, 0.26, 0.92))
    # upper cabinets along east wall + backsplash
    B.box(ck, "tile_bath_blue", (xce - 0.015, 42.55, zf + 1.35), (0.02, 4.9, 0.62))
    B.box(ck, "tile_kitchen", (-51.35, 39.86, zf + 1.35), (6.25, 0.02, 0.62))
    B.box(ck, "wood_dark", (xce - 0.18, 43.0, zf + 1.88), (0.34, 3.6, 0.72))
    for i in range(3):
        B.box(ck, "wood_light", (xce - 0.36, 41.8 + i * 1.18, zf + 1.88), (0.025, 1.10, 0.64))
        B.box(ck, "chrome", (xce - 0.385, 41.8 + i * 1.18, zf + 1.68), (0.03, 0.16, 0.025))
    # fridge at north end of east wall
    fridge(B, ck, xce - 0.42, 45.55, zf, yaw=-math.pi / 2, color="lightgrey")
    # dining table + 4 chairs
    dining_set(B, ck, -52.15, 44.0, zf, yaw=0.0, w=1.55, d=0.92, seats=4, mat="wood", metal="metal_dark")
    # tabletop items: fruit bowl / steel utensils
    B.cyl(ck, "metal_steel", (-52.15, 44.0, zf + 0.795), 0.16, 0.065, r2=0.20, sides=14)
    for i, col in enumerate(["orange", "red", "yellow"]):
        B.sphere(ck, col, (-52.20 + i * 0.07, 43.97 + (i % 2) * 0.06, zf + 0.88), 0.05, segs=8, rings=4)
    # microwave on south counter left? place on counter near east corner
    B.box(ck, "lightgrey", (-48.95, 40.18, zf + 1.02), (0.58, 0.38, 0.31))
    B.box(ck, "black", (-48.88, 39.98, zf + 1.03), (0.36, 0.02, 0.21))
    B.box(ck, "emit_green", (-49.18, 39.985, zf + 1.03), (0.035, 0.015, 0.02))
    # curtains for kitchen window
    for sx in (-1, 1):
        B.box(ck, "fabric_yellow", (-52.7 + sx * 1.62, 39.94, zf + 1.9), (0.27, 0.08, 1.42))
    # bin in corner, spice jars on counter
    B.cyl(ck, "steel", (-55.5, 40.25, zf + 0.86), 0.11, 0.24, sides=10)
    for i in range(4):
        B.cyl(ck, ["red", "yellow", "green", "brown"][i], (-53.9 + i * 0.17, 40.0, zf + 0.87), 0.05, 0.17, sides=8)
    ceiling_light(B, "HOUSE_Lighting", -52.1, 43.2, zt - 0.06, "emit_cool", 0.55, 0.55)
    add_marker("LIGHT_House_03", (-52.1, 43.2, zt - 0.35), col_name="12_LightPositions", size=0.3, display="SPHERE")
    add_light("PL_House_Kitchen", (-52.1, 43.2, zt - 0.35), energy=150, color=(0.9, 0.95, 1.0), radius=0.35)

    # =====================================================================
    # BATHROOM  x[-56.0, -48.24] y[46.22, 49.80]
    # =====================================================================
    cba = "HOUSE_Bathroom"
    # mirror + basin on the south wall (yp_kb north face) facing north
    wash_basin(B, cba, -55.0, yp_kb + 0.36, zf, yaw=math.pi, color="white")
    # toilet against north wall
    toilet(B, cba, -54.4, yp_bs - 0.52, zf, yaw=0.0, color="white")
    # washing machine against north wall
    B.box(cba, "white", (-52.8, yp_bs - 0.43, zf + 0.50), (0.72, 0.66, 0.98))
    B.cyl(cba, "darkgrey", (-52.8, yp_bs - 0.78, zf + 0.54), 0.23, 0.035, sides=14)
    B.tube(cba, "steel", (-52.8, yp_bs - 0.82, zf + 0.54), (-52.8, yp_bs - 0.82, zf + 0.56), 0.16, sides=12)
    B.box(cba, "emit_blue", (-52.55, yp_bs - 0.765, zf + 0.86), (0.10, 0.02, 0.035))
    # shower zone on east side with glass partition
    B.box(cba, "glass", (-51.0, 48.15, zf + 1.05), (0.035, 2.45, 2.05))
    B.box(cba, "chrome", (-51.0, 48.15, zf + 2.09), (0.055, 2.5, 0.045))
    B.box(cba, "chrome", (-51.0, 48.15, zf + 0.035), (0.055, 2.5, 0.045))
    B.box(cba, "chrome", (-51.0, 49.39, zf + 1.07), (0.055, 0.055, 2.06))
    B.tube(cba, "chrome", (xce - 0.03, 48.3, zf + 2.12), (xce - 0.42, 48.3, zf + 2.12), 0.025, sides=8)
    B.cyl(cba, "chrome", (xce - 0.42, 48.3, zf + 2.06), 0.14, 0.045, r2=0.12, sides=14)
    B.tube(cba, "chrome", (xce - 0.04, 48.3, zf + 0.95), (xce - 0.04, 48.3, zf + 1.35), 0.025, sides=8)
    B.box(cba, "chrome", (xce - 0.06, 48.3, zf + 1.2), (0.06, 0.26, 0.08))
    # shower floor slope strip + drain
    B.box(cba, "tile_bath_blue", (-49.6, 48.15, zf + 0.024), (2.6, 3.4, 0.012))
    B.box(cba, "chrome", (-49.9, 48.15, zf + 0.034), (0.12, 0.12, 0.012))
    # geyser, towel rail, bucket + mug
    B.box(cba, "white", (-55.35, 49.58, zf + 2.2), (0.62, 0.28, 0.42))
    B.tube(cba, "chrome", (-55.35, 49.5, zf + 1.95), (-55.35, 49.75, zf + 1.95), 0.02, sides=6)
    B.tube(cba, "chrome", (-55.6, 48.0, zf + 1.35), (-54.2, 48.0, zf + 1.35), 0.018, sides=6)
    B.box(cba, "fabric_teal", (-55.1, 48.0, zf + 1.12), (0.30, 0.06, 0.42))
    B.box(cba, "fabric_beige", (-54.6, 48.0, zf + 1.15), (0.30, 0.06, 0.36))
    B.cyl(cba, "blue", (-50.45, 46.65, zf), 0.16, 0.34, r2=0.20, sides=12)
    B.cyl(cba, "skyblue", (-50.0, 46.65, zf + 0.20), 0.06, 0.12, r2=0.075, sides=10)
    B.cyl(cba, "teal", (-55.1, 46.55, zf), 0.12, 0.26, r2=0.15, sides=10)
    ceiling_light(B, "HOUSE_Lighting", -52.2, 48.0, zt - 0.06, "emit_cool", 0.42, 0.42)
    add_marker("LIGHT_House_04", (-52.2, 48.0, zt - 0.35), col_name="12_LightPositions", size=0.3, display="SPHERE")
    add_light("PL_House_Bath", (-52.2, 48.0, zt - 0.35), energy=120, color=(0.86, 0.94, 1.0), radius=0.3)

    # =====================================================================
    # STUDY  x[-56.0, -48.24] y[50.0, 56.56]
    # =====================================================================
    cs = "HOUSE_Study"
    computer_desk_set(B, cs, -52.6, 56.10, zf, yaw=0.0, marker="MARKER_HouseComputer", screens=1, tower=True)
    office_chair(B, cs, -52.6, 55.12, zf, yaw=0.0, mat="black")
    bookshelf(B, cs, xce - 0.34, 52.6, zf, yaw=-math.pi / 2, w=2.2, h=2.1, d=0.36, seed=77)
    # storage cabinet on west wall facing east
    B.box(cs, "wood_dark", (xp + 0.38, 55.6, zf + 0.55), (0.46, 1.5, 1.10))
    B.box(cs, "wood", (xp + 0.62, 55.6, zf + 0.55), (0.025, 1.34, 0.90))
    B.box(cs, "chrome", (xp + 0.645, 55.25, zf + 0.58), (0.025, 0.035, 0.18))
    B.box(cs, "chrome", (xp + 0.645, 55.95, zf + 0.58), (0.025, 0.035, 0.18))
    # printer/fax table top box + papers
    B.box(cs, "lightgrey", (-53.9, 56.05, zf + 0.89), (0.44, 0.36, 0.22))
    B.box(cs, "white", (-53.9, 56.0, zf + 1.02), (0.30, 0.22, 0.015))
    B.box(cs, "white", (-53.55, 56.1, zf + 0.80), (0.26, 0.34, 0.02), rot=(0, 0, 0.12))
    rug(B, cs, -52.4, 53.0, zf + 0.02, 2.8, 2.0, 0.0, "fabric_teal", "fabric_beige")
    potted_plant(B, cs, -49.0, 50.6, zf, 1.1, "green", 44)
    for sx in (-1, 1):
        B.box(cs, "fabric_beige", (-52.1 + sx * 1.5, 56.50, zf + 1.9), (0.32, 0.08, 1.42))
        B.box(cs, "fabric_beige", (xce - 0.075, 54.1 + sx * 1.28, zf + 1.9), (0.08, 0.28, 1.42))
    ceiling_light(B, "HOUSE_Lighting", -52.2, 53.2, zt - 0.06, "emit_white", 0.50, 0.50)
    add_marker("LIGHT_House_05", (-52.2, 53.2, zt - 0.35), col_name="12_LightPositions", size=0.3, display="SPHERE")
    add_light("PL_House_Study", (-52.4, 53.3, zt - 0.35), energy=155, color=(1.0, 0.90, 0.78), radius=0.35)

    # ---------------- markers / porch light ----------------
    add_marker("MARKER_HouseGate", (-57.9, 37.4, 0.25), size=0.5, display="ARROWS")
    add_marker("MARKER_HouseEntrance", (-58.2, 38.55, 0.30), size=0.5, display="ARROWS")
    add_marker("MARKER_HouseSpawn", (-58.2, 41.2, zf + 0.05), size=0.5)
    add_marker("MARKER_HouseYard", (-52.0, 39.0, 0.25), size=0.5)
    add_marker("MARKER_HouseRoof", (-58.0, 50.0, zt + 0.3), size=0.5)
    add_marker("LIGHT_House_06", (-58.2, 38.85, 2.55), col_name="12_LightPositions", size=0.25, display="SPHERE")
    add_light("PL_House_Porch", (-58.2, 38.7, 2.55), energy=55, color=(1.0, 0.76, 0.52), radius=0.25)
