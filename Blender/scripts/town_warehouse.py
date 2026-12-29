"""Enterable Phone Shop Simulator warehouse (corrugated shed + racks + dispatch office)."""
import math
import random
from town_config import FLOOR_TOP, SIDEWALK_TOP
from town_lib import add_marker, add_light
from town_parts import (wall_with_openings, window_x, bilingual_sign, ac_outdoor_unit, water_tank,
                        parapet, potted_plant, dustbin, bollard, cardboard_box, crate)
from town_furniture import (warehouse_rack, shelf_unit, computer_desk_set, office_chair, ceiling_light,
                            tube_light, ceiling_fan)

X0, X1, Y0, Y1 = -132.0, -102.0, -42.0, -14.0
SHOP_NAME_HI = "फ़ोन शॉप सिम्युलेटर"


def _cabinet(B, chunk, x, y, z, yaw=0.0, w=0.9, d=0.5, h=1.35, doors=2, mat="lightgrey"):
    from town_vehicle import lbox
    lbox(B, chunk, mat, x, y, yaw, 0, 0, z + h / 2, (w, d, h), zbase=0)
    lbox(B, chunk, "darkgrey", x, y, yaw, 0, 0, z + 0.04, (w - 0.04, d - 0.04, 0.08), zbase=0)
    for i in range(doors):
        dx = (-w / 2 + w / (2 * doors)) + i * w / doors
        lbox(B, chunk, "white", x, y, yaw, dx, -d / 2 - 0.008, z + h * 0.55, (w / doors - 0.04, 0.015, h * 0.82), zbase=0)
        lbox(B, chunk, "chrome", x, y, yaw, dx + (w / doors - 0.10) / 2 * (1 if i == 0 else -1), -d / 2 - 0.03,
             z + h * 0.55, (0.035, 0.035, 0.14), zbase=0)
    for lv in range(3):
        lbox(B, chunk, "darkgrey", x, y, yaw, 0, -d / 2 - 0.018, z + 0.28 + lv * 0.09, (w * 0.72, 0.02, 0.035), zbase=0)


def build_warehouse(B):
    x0, x1, y0, y1 = X0, X1, Y0, Y1
    zf = FLOOR_TOP
    t = 0.22
    zt = 6.40
    H = zt - zf

    # ---------------- site slab, apron & yard markings ----------------
    B.box("WARE_Floor", "concrete", ((x0 + x1) / 2, (y0 + y1) / 2, zf / 2), (x1 - x0, y1 - y0, zf), tile=3.0)
    B.box("WARE_Apron", "concrete_dark", ((x0 + x1) / 2, y1 + 2.0, 0.075), (x1 - x0 + 2.0, 4.0, 0.15), tile=3.0)
    # yellow safety bay outside shutter
    for sx in (-1, 1):
        B.box("WARE_Apron", "road_yellow", (-115.5 + sx * 6.4, y1 + 2.0, 0.153), (0.16, 3.8, 0.012))
    B.box("WARE_Apron", "road_yellow", (-115.5, y1 + 3.85, 0.153), (12.9, 0.16, 0.012))
    # hatched keep-clear area
    for i in range(7):
        B.box("WARE_Apron", "road_yellow", (-121.0 + i * 1.8, y1 + 1.45, 0.154), (0.14, 2.3, 0.01), rot=(0, 0, 0.5))
    # green parking bay on west side of apron
    for sx in (-1, 1):
        B.box("WARE_Apron", "road_white", (x0 + 2.5 + sx * 1.5, y1 + 2.2, 0.153), (0.10, 3.3, 0.012))
    B.box("WARE_Apron", "road_white", (x0 + 2.5, y1 + 3.85, 0.153), (3.1, 0.10, 0.012))
    # ramp kerb edges
    for xx in (x0 - 0.9, x1 + 0.9):
        B.box("WARE_Apron", "concrete", (xx, y1 + 2.0, 0.12), (0.24, 4.0, 0.24))

    # ---------------- exterior walls ----------------
    yc_front = y1 - t / 2
    yc_back = y0 + t / 2
    xc_w = x0 + t / 2
    xc_e = x1 - t / 2
    front_openings = [(-121.5, -109.5, zf, zf + 4.85), (-129.4, -128.0, zf, zf + 2.40),
                      (-127.0, -124.8, 1.82, 3.22)]
    wall_with_openings(B, "WARE_Shell", "corrugated_grey", "x", yc_front, x0, x1, zf, zt, t, front_openings)
    wall_with_openings(B, "WARE_Shell", "corrugated_grey", "x", yc_back, x0, x1, zf, zt, t)
    wall_with_openings(B, "WARE_Shell", "corrugated_grey", "y", xc_w, y0, y1, zf, zt, t)
    wall_with_openings(B, "WARE_Shell", "corrugated_grey", "y", xc_e, y0, y1, zf, zt, t)
    # blue industrial dado band on the outside of walls
    for (bx, by, sx, sy) in [((x0 + x1) / 2, y1 + 0.015, x1 - x0 + 0.06, 0.04),
                             ((x0 + x1) / 2, y0 - 0.015, x1 - x0 + 0.06, 0.04),
                             (x0 - 0.015, (y0 + y1) / 2, 0.04, y1 - y0),
                             (x1 + 0.015, (y0 + y1) / 2, 0.04, y1 - y0)]:
        B.box("WARE_Exterior", "blue", (bx, by, zf + 0.52), (sx, sy, 0.92), tile=1.5)
        B.box("WARE_Exterior", "white", (bx, by, zf + 1.01), (sx, sy, 0.06))
    # corner pilasters + concrete plinth
    for (cx, cy) in [(x0, y0), (x1, y0), (x0, y1), (x1, y1)]:
        B.box("WARE_Exterior", "concrete", (cx, cy, zt / 2 + 0.05), (0.44, 0.44, zt + 0.1), tile=2.0)

    # ---------------- roof + ceiling ----------------
    B.gable_roof("WARE_Roof", "corrugated_blue", x0 - 0.30, x1 + 0.30, y0 - 0.30, y1 + 0.30, zt, 2.05,
                 ridge="x", tile=2.5, overhang=0.42)
    # ridge cap and roof vents
    B.box("WARE_Roof", "metal_dark", ((x0 + x1) / 2, (y0 + y1) / 2, zt + 2.09), (x1 - x0 + 0.95, 0.42, 0.10))
    for i, vx in enumerate([-126.0, -118.5, -111.0, -104.5]):
        B.cyl("WARE_Roof", "metal_steel", (vx, (y0 + y1) / 2, zt + 2.12), 0.26, 0.42, sides=10)
        B.cyl("WARE_Roof", "metal_dark", (vx, (y0 + y1) / 2, zt + 2.54), 0.34, 0.10, sides=10)
        B.tube("WARE_Roof", "metal_dark", (vx - 0.36, (y0 + y1) / 2, zt + 2.62),
               (vx + 0.36, (y0 + y1) / 2, zt + 2.62), 0.345, sides=10, caps=True)
    # flat insulated ceiling under the pitched roof (blocks sky from inside)
    B.box("WARE_Ceiling", "metal_steel", ((x0 + x1) / 2, (y0 + y1) / 2, zt - 0.09), (x1 - x0 - 2 * t, y1 - y0 - 2 * t, 0.12),
          skip=("t",))
    # steel roof trusses under ceiling (decorative columns + beams)
    for tx in (x0 + 6.0, (x0 + x1) / 2, x1 - 6.0):
        B.box("WARE_Structure", "metal_dark", (tx, (y0 + y1) / 2, zt - 0.30), (0.14, y1 - y0 - 2 * t, 0.28))
        for sy in (-1, 1):
            B.box("WARE_Structure", "metal_dark", (tx, (y0 + y1) / 2 + sy * 8.4, zt - 0.16), (0.14, 0.14, 0.12))
    for cy in (y0 + 8.2, (y0 + y1) / 2, y1 - 8.2):
        for cx in (-126.5, -107.5):
            B.box("WARE_Structure", "metal_steel", (cx, cy, (zf + zt - 0.2) / 2), (0.22, 0.22, zt - 0.2 - zf))
            B.box("WARE_Structure", "concrete", (cx, cy, zf + 0.10), (0.38, 0.38, 0.20))

    # ---------------- front signage, shutter & exterior door/window ----------------
    bilingual_sign(B, "WARE_Sign", "sign_warehouse", (-115.5, y1, 5.67), 9.5, 0.86, facing="north",
                   backing="metal_dark", hindi=SHOP_NAME_HI, hindi_band=0.34, hindi_size=0.27,
                   hindi_mat="hindi_white", trim="orange", trim_t=0.065)
    add_marker("MARKER_WarehouseSign", (-115.5, y1 + 0.5, 5.7), size=0.6)
    # dark fascia strip behind sign
    B.box("WARE_Sign", "metal_dark", (-115.5, y1 + 0.02, 5.67), (9.95, 0.08, 1.36))
    # orange-white accent chevrons on both sides of sign
    for sx in (-1, 1):
        for k in range(4):
            B.box("WARE_Sign", "orange" if k % 2 == 0 else "white",
                  (-115.5 + sx * (5.35 + k * 0.28), y1 + 0.03, 5.67), (0.20, 0.05, 1.15), rot=(0, 0.28 * sx, 0))

    # roller shutter rolled up in a drum above opening
    B.box("WARE_Shutter", "shutter", (-115.5, y1 + 0.04, zf + 5.12), (12.65, 0.46, 0.52))
    for k in range(4):
        B.box("WARE_Shutter", "metal_steel", (-115.5, y1 + 0.285, zf + 4.95 + k * 0.11), (12.45, 0.035, 0.035))
    # shutter guide rails + hazard stripes
    for xx in (-121.68, -109.32):
        B.box("WARE_Shutter", "metal_dark", (xx, y1 + 0.02, zf + 2.47), (0.34, 0.32, 4.98))
        B.box("WARE_Shutter", "metal_steel", (xx, y1 + 0.20, zf + 2.47), (0.12, 0.04, 4.85))
        for k in range(12):
            B.box("WARE_Shutter", "yellow" if k % 2 == 0 else "black", (xx, y1 + 0.185, zf + 0.22 + k * 0.40),
                  (0.27, 0.03, 0.40))
    # rubber bumpers + low kerb at opening
    for xx in (-121.5, -109.5):
        B.box("WARE_Shutter", "black", (xx, y1 + 0.20, zf + 0.55), (0.24, 0.22, 0.62))
    B.box("WARE_Shutter", "yellow", (-115.5, y1 + 0.02, zf + 0.012), (12.1, 0.22, 0.025))
    add_marker("MARKER_WarehouseEntrance", (-115.5, y1 + 1.2, 0.28), size=0.65, display="ARROWS")
    add_marker("MARKER_WarehouseShutter", (-115.5, y1 + 0.3, zf + 4.2), size=0.5)
    add_marker("MARKER_WarehouseDock", (-115.5, y1 + 4.3, 0.28), size=0.7, display="ARROWS")

    # office door + window on north facade
    B.box("WARE_FrontOffice", "metal_dark", (-128.7, y1 - t / 2, zf + 1.20), (1.44, 0.26, 2.44))
    B.box("WARE_FrontOffice", "teal", (-128.7, y1 - 0.005, zf + 1.17), (1.20, 0.09, 2.22))
    B.box("WARE_FrontOffice", "glass", (-128.7, y1 + 0.045, zf + 1.68), (0.74, 0.025, 0.86))
    B.box("WARE_FrontOffice", "glass", (-128.7, y1 - 0.055, zf + 1.68), (0.74, 0.025, 0.86))
    B.box("WARE_FrontOffice", "chrome", (-128.18, y1 + 0.07, zf + 1.10), (0.055, 0.06, 0.20))
    B.box("WARE_FrontOffice", "white", (-128.7, y1 + 0.06, zf + 0.46), (0.72, 0.02, 0.22))
    B.box("WARE_FrontOffice", "emit_warm", (-128.7, y1 + 0.10, zf + 2.56), (0.42, 0.16, 0.09))
    B.box("WARE_FrontOffice", "metal_dark", (-128.7, y1 + 0.62, zf + 2.82), (1.95, 1.28, 0.10))
    for sx in (-1, 1):
        B.tube("WARE_FrontOffice", "metal_dark", (-128.7 + sx * 0.82, y1 + 0.05, zf + 2.30),
               (-128.7 + sx * 0.82, y1 + 1.06, zf + 2.78), 0.028, sides=6)
    # glass & frame for the office front window
    window_x(B, "WARE_FrontOffice", -125.9, y1 - t / 2, 2.52, 2.12, 1.34, glass="glass_blue", frame="white",
             bars=True, transom=True, sill_mat="concrete")
    B.box("WARE_FrontOffice", "emit_warm", (-125.9, y1 + 0.04, 3.34), (0.46, 0.12, 0.07))

    # exterior fixtures: tank, AC, pipes, lamps, bins, plants
    water_tank(B, "WARE_Exterior", x1 - 2.2, y0 + 2.2, zf, "black", r=1.05, h=1.60)
    ac_outdoor_unit(B, "WARE_Exterior", x0 - 0.22, y0 + 9.0, 3.35, "west")
    ac_outdoor_unit(B, "WARE_Exterior", x0 - 0.22, y0 + 10.1, 3.35, "west")
    ac_outdoor_unit(B, "WARE_Exterior", x1 + 0.22, y0 + 8.0, 3.35, "east")
    for (px, py) in [(x0 - 0.08, y0 - 0.08), (x1 + 0.08, y0 - 0.08), (x1 + 0.08, y1 + 0.08), (x0 - 0.08, y1 + 0.08)]:
        B.tube("WARE_Exterior", "lightgrey", (px, py, 0.02), (px, py, zt + 0.16), 0.065, sides=8)
    # wall lamps above shutter + around yard
    for lx in (-122.8, -115.5, -108.2):
        B.box("WARE_Exterior", "metal_dark", (lx, y1 + 0.26, zf + 5.03), (0.46, 0.42, 0.16))
        B.box("WARE_Exterior", "emit_warm", (lx, y1 + 0.28, zf + 4.93), (0.36, 0.30, 0.035))
    # exterior electrical meter, conduit & notice board
    B.box("WARE_Exterior", "lightgrey", (x1 + 0.09, y1 - 1.6, 2.25), (0.16, 0.62, 0.80))
    B.box("WARE_Exterior", "black", (x1 + 0.18, y1 - 1.6, 2.42), (0.02, 0.30, 0.24))
    B.tube("WARE_Exterior", "metal_dark", (x1 + 0.09, y1 - 1.6, 2.65), (x1 + 0.09, y1 - 1.6, zf + 5.6), 0.03, sides=6)
    B.box("WARE_Exterior", "board_bulletin" if False else "wood", (x1 + 0.09, y1 - 3.2, 1.75), (0.10, 1.25, 1.05))
    B.box("WARE_Exterior", "white", (x1 + 0.15, y1 - 3.2, 1.75), (0.02, 1.06, 0.86))
    for i, col in enumerate(["red", "blue", "yellow", "green"]):
        B.box("WARE_Exterior", col, (x1 + 0.17, y1 - 3.56 + i * 0.24, 1.90 + (i % 2) * 0.18), (0.012, 0.18, 0.22))
    # plants, bins, bollards
    potted_plant(B, "WARE_Exterior", -129.7, y1 + 0.7, SIDEWALK_TOP, 1.3, "green", 3)
    potted_plant(B, "WARE_Exterior", -124.2, y1 + 0.7, SIDEWALK_TOP, 1.3, "green", 4)
    dustbin(B, "WARE_Exterior", -131.2, y1 + 1.1, SIDEWALK_TOP, "blue")
    dustbin(B, "WARE_Exterior", -123.2, y1 + 0.9, SIDEWALK_TOP, "green")
    for bx in (-122.4, -118.5, -115.5, -112.5, -108.6):
        bollard(B, "WARE_Exterior", bx, y1 + 4.15, 0.15, "yellow")

    # =====================================================================
    # OFFICE CABIN  x[-131.68, -123.2] y[-21.55, -14.3]
    # =====================================================================
    co = "WARE_Office"
    cabin_x0, cabin_x1, cabin_y0 = x0 + t, -123.2, -21.5
    cabin_zt = 3.62
    B.box("WARE_OfficeFloor", "tile_shop_grey", ((cabin_x0 + cabin_x1) / 2, (cabin_y0 + y1 - t) / 2, zf + 0.004),
          (cabin_x1 - cabin_x0, (y1 - t) - cabin_y0, 0.016), tile=2.4)
    # partition walls (south wall with doorway + window, east wall with window)
    wall_with_openings(B, "WARE_OfficeWalls", "plaster_white", "x", cabin_y0, cabin_x0, cabin_x1, zf, cabin_zt, 0.12,
                       [(-127.25, -125.95, zf, zf + 2.20), (-130.9, -128.7, 1.68, 3.04)])
    wall_with_openings(B, "WARE_OfficeWalls", "plaster_white", "y", cabin_x1, cabin_y0, y1 - t, zf, cabin_zt, 0.12,
                       [(-19.65, -17.65, 1.68, 3.04)])
    # glass in interior windows + frames
    B.box("WARE_OfficeWalls", "glass", (-129.8, cabin_y0, 2.36), (2.14, 0.035, 1.30))
    B.box("WARE_OfficeWalls", "navy", (-129.8, cabin_y0 - 0.055, 1.70), (2.26, 0.11, 0.07))
    B.box("WARE_OfficeWalls", "navy", (-129.8, cabin_y0 - 0.055, 3.02), (2.26, 0.11, 0.07))
    for xx in (-130.89, -128.71, -129.8):
        B.box("WARE_OfficeWalls", "navy", (xx, cabin_y0 - 0.055, 2.36), (0.065, 0.11, 1.36))
    B.box("WARE_OfficeWalls", "glass", (cabin_x1, -18.65, 2.36), (0.035, 1.94, 1.30))
    B.box("WARE_OfficeWalls", "navy", (cabin_x1, -18.65, 1.70), (0.11, 2.06, 0.07))
    B.box("WARE_OfficeWalls", "navy", (cabin_x1, -18.65, 3.02), (0.11, 2.06, 0.07))
    for yy in (-17.66, -19.64, -18.65):
        B.box("WARE_OfficeWalls", "navy", (cabin_x1, yy, 2.36), (0.11, 0.065, 1.36))
    # doorway frame (south wall)
    for xx in (-127.31, -125.89):
        B.box("WARE_OfficeWalls", "navy", (xx, cabin_y0, zf + 1.10), (0.09, 0.20, 2.20))
    B.box("WARE_OfficeWalls", "navy", (-126.6, cabin_y0, zf + 2.21), (1.50, 0.20, 0.09))
    B.box("WARE_OfficeWalls", "wood_dark", (-125.98, cabin_y0 - 0.02, zf + 1.08), (0.05, 0.10, 0.26))
    # cabin ceiling slab (roof of office box) + room sign
    B.box("WARE_OfficeWalls", "plaster_cream", ((cabin_x0 + cabin_x1) / 2, (cabin_y0 + y1 - t) / 2, cabin_zt + 0.06),
          (cabin_x1 - cabin_x0 + 0.2, (y1 - t) - cabin_y0 + 0.2, 0.14))
    # green cross / office board on outside south wall near doorway
    B.panel("WARE_OfficeWalls", "sign_stockroom", (-124.9, cabin_y0 - 0.066, 2.62), 1.7, 0.23, "south", offset=0.004)
    # cabin air-conditioner (indoor split unit) + fan + lights
    B.box(co, "white", (-124.3, -14.75, 2.93), (1.10, 0.26, 0.32))
    B.box(co, "darkgrey", (-124.3, -14.89, 2.86), (0.88, 0.025, 0.06))
    ceiling_fan(B, "WARE_OfficeLights", -127.2, -18.0, 3.42, "white")
    ceiling_light(B, "WARE_OfficeLights", -129.9, -18.6, 3.54, "emit_cool", 0.5, 0.5)
    ceiling_light(B, "WARE_OfficeLights", -125.2, -17.0, 3.54, "emit_cool", 0.5, 0.5)
    add_marker("LIGHT_Warehouse_Office", (-127.4, -17.8, 3.12), col_name="12_LightPositions", size=0.28, display="SPHERE")
    add_light("PL_Warehouse_Office1", (-128.0, -17.6, 3.15), energy=170, color=(0.9, 0.95, 1.0), radius=0.35)
    add_light("PL_Warehouse_Office2", (-126.2, -15.7, 2.65), energy=90, color=(0.9, 0.95, 1.0), radius=0.3)

    # office furniture
    computer_desk_set(B, co, -126.0, -15.35, zf, yaw=0.0, marker="MARKER_WarehouseOfficePC", screens=1, tower=True)
    office_chair(B, co, -126.0, -16.40, zf, yaw=0.0, mat="black")
    # second desk along west wall, facing west
    B.box(co, "wood_dark", (-130.55, -18.05, zf + 0.76), (0.82, 1.75, 0.065))
    for sy in (-1, 1):
        for sx in (-1, 1):
            B.box(co, "metal_dark", (-130.55 + sx * 0.33, -18.05 + sy * 0.80, zf + 0.37), (0.065, 0.065, 0.74))
    B.box(co, "black", (-130.85, -18.45, zf + 1.10), (0.06, 0.52, 0.33))
    B.box(co, "emit_screen", (-130.88, -18.45, zf + 1.10), (0.02, 0.46, 0.27))
    B.box(co, "darkgrey", (-130.72, -18.45, zf + 0.80), (0.24, 0.28, 0.025))
    B.box(co, "black", (-130.85, -18.45, zf + 0.94), (0.07, 0.10, 0.30))
    office_chair(B, co, -129.62, -18.05, zf, yaw=math.pi / 2, mat="black")
    # files, phone, ledger, mug, lamp
    B.box(co, "white", (-130.55, -17.25, zf + 0.805), (0.34, 0.26, 0.035), rot=(0, 0, 0.12))
    B.box(co, "blue", (-130.58, -17.25, zf + 0.83), (0.30, 0.22, 0.025), rot=(0, 0, -0.08))
    B.box(co, "black", (-130.70, -17.82, zf + 0.82), (0.18, 0.10, 0.045))
    B.cyl(co, "white", (-130.38, -17.72, zf + 0.79), 0.045, 0.10, sides=10)
    # filing cabinets along the south wall (east of doorway)
    _cabinet(B, co, -125.0, cabin_y0 + 0.31, zf, yaw=0.0, w=0.85, d=0.50, h=1.32, doors=2)
    _cabinet(B, co, -124.05, cabin_y0 + 0.31, zf, yaw=0.0, w=0.85, d=0.50, h=1.32, doors=2)
    # whiteboard & notice board on south wall west of window
    B.box(co, "metal_steel", (-130.7, cabin_y0 + 0.075, 2.12), (0.62, 0.035, 1.12))
    B.box(co, "white", (-130.7, cabin_y0 + 0.098, 2.12), (0.55, 0.018, 1.04))
    for i, col in enumerate(["red", "blue", "green"]):
        B.box(co, col, (-130.77 + i * 0.08, cabin_y0 + 0.112, 2.30 - i * 0.12), (0.05, 0.012, 0.16))
    B.box(co, "white", (-130.7, cabin_y0 + 0.112, 1.70), (0.55, 0.012, 0.05))
    # water cooler in corner
    B.box(co, "white", (-124.2, -20.75, zf + 0.52), (0.42, 0.42, 1.04))
    B.tube(co, "water_plain", (-124.2, -20.75, zf + 1.06), (-124.2, -20.75, zf + 1.42), 0.145, 0.09, sides=10)
    B.box(co, "emit_blue", (-124.2, -20.98, zf + 0.78), (0.18, 0.025, 0.10))
    # room markers
    add_marker("MARKER_WarehouseOfficeDoor", (-126.6, cabin_y0 - 0.6, zf + 0.05), size=0.45, display="ARROWS")
    add_marker("MARKER_WarehouseOffice", (-127.6, -18.2, zf + 0.05), size=0.5)
    add_marker("MARKER_WarehouseOfficeChair", (-126.0, -16.9, zf + 0.05), size=0.35)

    # =====================================================================
    # MAIN STORAGE FLOOR
    # =====================================================================
    # safety walkway from shutter into aisle
    for sx in (-1, 1):
        B.box("WARE_FloorMarks", "road_yellow", (-115.5 + sx * 2.3, -21.8, zf + 0.008), (0.14, 14.6, 0.014))
    B.box("WARE_FloorMarks", "road_yellow", (-115.5, -29.1, zf + 0.008), (4.6, 0.14, 0.014))
    # rack bay ids painted on floor
    for i, bx in enumerate([-127.0, -124.6, -121.0, -118.5, -116.0, -112.0]):
        B.box("WARE_FloorMarks", "road_white", (bx, -39.7, zf + 0.007), (0.95, 0.55, 0.010))
    # pedestrian aisle across rack fronts
    B.box("WARE_FloorMarks", "road_yellow", (-117.0, -37.4, zf + 0.008), (25.0, 0.12, 0.012))

    # heavy-duty pallet racks
    warehouse_rack(B, "WARE_Racks", -116.5, -41.13, zf, yaw=math.pi, bays=5, bay_w=2.5, depth=1.1, h=4.9,
                   levels=3, box_fill=0.84, seed=301)
    warehouse_rack(B, "WARE_Racks", -102.86, -34.0, zf, yaw=-math.pi / 2, bays=4, bay_w=2.5, depth=1.1, h=4.9,
                   levels=3, box_fill=0.78, seed=302)
    warehouse_rack(B, "WARE_Racks", -131.14, -32.0, zf, yaw=math.pi / 2, bays=4, bay_w=2.5, depth=1.1, h=4.9,
                   levels=3, box_fill=0.76, seed=303)
    warehouse_rack(B, "WARE_Racks", -118.5, -35.35, zf, yaw=0.0, bays=4, bay_w=2.5, depth=1.1, h=4.9,
                   levels=3, box_fill=0.82, seed=304)
    warehouse_rack(B, "WARE_Racks", -118.5, -30.65, zf, yaw=math.pi, bays=4, bay_w=2.5, depth=1.1, h=4.9,
                   levels=3, box_fill=0.74, seed=305)
    # rack top labels (colored bin markers) for quick bay identification
    for i, bx in enumerate([-121.25, -118.75, -116.25, -113.75]):
        B.box("WARE_Racks", "yellow", (bx, -35.94, zf + 4.63), (0.52, 0.06, 0.24))
        B.box("WARE_Racks", "black", (bx, -35.975, zf + 4.63), (0.12, 0.02, 0.16))
    # rack markers
    for i, (mx, my) in enumerate([(-122.5, -40.2), (-118.75, -40.2), (-115.0, -40.2), (-111.25, -40.2),
                                   (-103.5, -36.5), (-103.5, -31.5), (-130.4, -34.0), (-130.4, -29.0),
                                   (-121.5, -27.6), (-115.5, -27.6)], start=1):
        add_marker(f"MARKER_WarehouseRack_{i:02d}", (mx, my, zf + 0.05), size=0.35, display="CUBE")

    # staging pallets + cartons near the shutter (kept clear of centre walkway)
    rng = random.Random(88)
    def pallet_stack(px, py, cols, rows, levels, yaw=0.0, seed=1):
        B.box("WARE_Stock", "wood_light", (px, py, zf + 0.075), (cols * 0.62 + 0.50, rows * 0.52 + 0.24, 0.15))
        for lv in range(levels):
            for c in range(cols):
                for r in range(rows):
                    if rng.random() < 0.14:
                        continue
                    w, d, h = 0.56 + rng.uniform(-0.04, 0.04), 0.46 + rng.uniform(-0.03, 0.03), rng.uniform(0.30, 0.38)
                    ox = (c - (cols - 1) / 2) * 0.62 + rng.uniform(-0.025, 0.025)
                    oy = (r - (rows - 1) / 2) * 0.52 + rng.uniform(-0.025, 0.025)
                    cwx = px + ox * math.cos(yaw) - oy * math.sin(yaw)
                    cwy = py + ox * math.sin(yaw) + oy * math.cos(yaw)
                    B.box("WARE_Stock", "cardboard", (cwx, cwy, zf + 0.16 + h / 2 + lv * 0.355), (w, d, h), rot=(0, 0, yaw))
                    B.box("WARE_Stock", "cream", (cwx, cwy, zf + 0.16 + h + lv * 0.355 - 0.004), (w * 0.16, d + 0.01, 0.012), rot=(0, 0, yaw))
                    # barcode label on outer side
                    lx = cwx - math.sin(yaw) * (-d / 2 - 0.006) * 0  # no-op to keep simple
                    if c == cols - 1:
                        B.box("WARE_Stock", "white", (cwx + math.sin(yaw) * 0 + 0.0, cwy - (d / 2 + 0.006), zf + 0.16 + h * 0.56 + lv * 0.355),
                              (w * 0.36, 0.012, h * 0.34), rot=(0, 0, yaw))

    pallet_stack(-109.1, -18.2, cols=2, rows=2, levels=2, yaw=0.0)
    pallet_stack(-111.8, -19.4, cols=2, rows=1, levels=2, yaw=0.12)
    pallet_stack(-104.9, -26.3, cols=2, rows=2, levels=2, yaw=math.pi / 2)
    pallet_stack(-107.6, -37.9, cols=1, rows=2, levels=2, yaw=0.0)
    pallet_stack(-128.8, -39.8, cols=2, rows=2, levels=1, yaw=0.04)
    # loose cartons around staging
    for (bx, by, cnt, yaw) in [(-107.9, -20.4, 3, 0.1), (-105.2, -24.4, 2, -0.2), (-109.6, -24.8, 2, 0.3),
                               (-127.6, -38.1, 2, 0.05), (-124.5, -24.2, 2, 0.0), (-121.4, -23.8, 1, 0.2)]:
        for k in range(cnt):
            cardboard_box(B, "WARE_Stock", bx, by, zf + k * 0.31, 0.58, 0.44, 0.31, yaw=yaw + (k % 2) * 0.08, label=None)

    # packing / dispatch table on the east-front side
    tx, ty = -106.2, -21.6
    B.box("WARE_Dispatch", "metal_steel", (tx, ty, zf + 0.84), (2.6, 1.15, 0.07))
    B.box("WARE_Dispatch", "metal_dark", (tx, ty, zf + 0.80), (2.44, 1.0, 0.055))
    for sx in (-1, 1):
        for sy in (-1, 1):
            B.box("WARE_Dispatch", "metal_dark", (tx + sx * 1.12, ty + sy * 0.44, zf + 0.40), (0.07, 0.07, 0.80))
    B.box("WARE_Dispatch", "wood_light", (tx, ty + 0.40, zf + 0.42), (2.2, 0.05, 0.62))
    # half-packed cartons on table
    B.box("WARE_Dispatch", "cardboard", (tx - 0.75, ty, zf + 1.02), (0.56, 0.42, 0.29), rot=(0, 0, 0.06))
    B.box("WARE_Dispatch", "cardboard", (tx - 0.15, ty - 0.12, zf + 1.00), (0.50, 0.40, 0.25), rot=(0, 0, -0.10))
    B.box("WARE_Dispatch", "cream", (tx - 0.15, ty - 0.12, zf + 1.135), (0.48, 0.05, 0.012), rot=(0, 0, -0.10))
    B.box("WARE_Dispatch", "cardboard", (-0.1 + tx + 0.65, ty + 0.06, zf + 1.05), (0.60, 0.44, 0.34), rot=(0, 0, 0.03))
    B.box("WARE_Dispatch", "white", (tx + 0.65, ty - 0.17, zf + 1.08), (0.25, 0.012, 0.16), rot=(0, 0, 0.03))
    # tape gun, scanner, weight scale, invoices, phone box stack
    B.box("WARE_Dispatch", "yellow", (tx + 0.15, ty + 0.25, zf + 0.92), (0.34, 0.18, 0.11), rot=(0, 0, 0.3))
    B.box("WARE_Dispatch", "black", (tx - 1.0, ty + 0.22, zf + 0.94), (0.30, 0.22, 0.12), rot=(0, 0, -0.2))
    B.box("WARE_Dispatch", "lightgrey", (tx + 1.0, ty - 0.15, zf + 0.91), (0.42, 0.36, 0.08))
    B.box("WARE_Dispatch", "emit_green", (tx + 0.86, ty - 0.34, zf + 0.93), (0.10, 0.02, 0.045))
    for i, col in enumerate(["white", "black", "navy"]):
        B.box("WARE_Dispatch", col, (tx - 0.35 + i * 0.02, ty + 0.22, zf + 0.885 + i * 0.018), (0.34, 0.25, 0.014), rot=(0, 0, 0.08))
    for i in range(3):
        for j in range(2):
            B.box("WARE_Dispatch", "white" if (i + j) % 2 else "skyblue",
                  (tx + 0.92 + j * 0.25, ty + 0.30 - j * 0.02, zf + 0.90 + i * 0.075), (0.22, 0.15, 0.065),
                  rot=(0, 0, 0.02 * i))
    # dispatch shelving behind table along east-front wall
    shelf_unit(B, "WARE_Dispatch", -102.72, -19.6, zf, yaw=-math.pi / 2, w=5.2, d=0.5, h=2.65, levels=5,
               mat="metal_steel", back_mat="metal_dark", accent="metal_dark", led=False)
    for lv in range(5):
        zz = zf + 0.12 + (lv + 1) * (2.65 - 0.18) / 6 + 0.05
        for i in range(7):
            dx = -2.2 + i * 0.72
            mat = rng.choice(["white", "cardboard", "blue", "teal", "cream", "black", "red"])
            B.box("WARE_Dispatch", mat, (-102.88, -19.6 + dx, zz + 0.11), (0.32, 0.44, 0.22), rot=(0, 0, rng.uniform(-0.06, 0.06)))
    add_marker("MARKER_WarehouseDispatchTable", (tx, ty - 0.9, zf + 0.95), size=0.5, display="ARROWS")
    add_marker("MARKER_WarehousePackingStaff", (tx, ty - 0.85, zf + 0.05), size=0.45)
    add_marker("MARKER_WarehousePackedBoxes", (tx, ty, zf + 0.95), size=0.45)

    # hand-trolley / pallet jack near shutter (right side)
    px, py = -111.4, -16.0
    for sx in (-1, 1):
        B.tube("WARE_Equipment", "metal_dark", (px + sx * 0.26, py - 0.55, zf + 0.12), (px + sx * 0.26, py + 0.45, zf + 0.15), 0.035, sides=8)
        B.tube("WARE_Equipment", "metal_steel", (px + sx * 0.26, py + 0.38, zf + 0.12), (px + sx * 0.26, py + 0.42, zf + 1.20), 0.035, sides=8)
    B.tube("WARE_Equipment", "metal_steel", (px - 0.30, py + 0.42, zf + 1.20), (px + 0.30, py + 0.42, zf + 1.20), 0.035, sides=8)
    B.tube("WARE_Equipment", "rubber", (px - 0.36, py + 0.42, zf + 1.20), (px + 0.36, py + 0.42, zf + 1.20), 0.045, sides=8)
    for sx in (-1, 1):
        B.cyl("WARE_Equipment", "rubber", (px + sx * 0.24, py - 0.40, zf + 0.14), 0.11, 0.10, sides=10)
    # small stack of empty blue plastic crates
    for i in range(3):
        crate(B, "WARE_Equipment", -104.2, -16.2 + i * 0.02, zf + i * 0.34, w=0.62, d=0.46, h=0.32, mat="blue" if i % 2 else "teal", yaw=0.04)

    # steel drums near south-west corner
    for i, (dx_, dy_) in enumerate([(-129.6, -40.9), (-128.75, -40.85), (-127.9, -40.9), (-129.2, -40.1), (-128.35, -40.1)]):
        col = ["blue", "red", "blue", "black", "teal"][i]
        B.cyl("WARE_Stock", col, (dx_, dy_, zf), 0.29, 0.88, sides=12)
        B.cyl("WARE_Stock", "metal_steel", (dx_, dy_, zf + 0.86), 0.30, 0.05, sides=12)
        for zz in (0.28, 0.58):
            B.tube("WARE_Stock", "metal_steel", (dx_, dy_, zf + zz), (dx_, dy_, zf + zz + 0.035), 0.305, sides=12, caps=False)

    # interior lights: 3 x 2 LED tube bays + preview lights + markers
    li = 0
    for gy in (-23.8, -36.2):
        for gx in (-126.0, -118.5, -111.0):
            li += 1
            tube_light(B, "WARE_Lights", gx - 1.85, gx + 1.85, gy, zt - 0.29, "emit_cool")
            add_marker(f"LIGHT_Warehouse_{li:02d}", (gx, gy, zt - 0.65), col_name="12_LightPositions", size=0.34, display="SPHERE")
    add_light("PL_Warehouse_1", (-123.5, -24.0, 5.65), energy=650, color=(0.88, 0.94, 1.0), radius=0.7)
    add_light("PL_Warehouse_2", (-114.0, -23.0, 5.65), energy=650, color=(0.88, 0.94, 1.0), radius=0.7)
    add_light("PL_Warehouse_3", (-123.5, -36.0, 5.65), energy=600, color=(0.86, 0.93, 1.0), radius=0.7)
    add_light("PL_Warehouse_4", (-113.5, -36.0, 5.65), energy=600, color=(0.86, 0.93, 1.0), radius=0.7)
    add_light("PL_Warehouse_Dock", (-115.5, -12.4, 4.3), energy=260, color=(1.0, 0.82, 0.60), radius=0.4)

    add_marker("MARKER_WarehouseInside", (-115.5, -17.2, zf + 0.05), size=0.6)
    add_marker("MARKER_WarehouseSpawn", (-115.5, -19.5, zf + 0.05), size=0.5)
    add_marker("MARKER_WarehouseStorage", (-118.5, -38.3, zf + 0.05), size=0.55)
    add_marker("MARKER_WarehouseTruckDock", (-115.5, -10.2, 0.30), size=0.7, display="ARROWS")
    add_marker("MARKER_WarehouseForkliftLane", (-115.5, -25.8, zf + 0.05), size=0.45)
