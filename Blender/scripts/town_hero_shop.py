"""Hero enterable building: the default 'Phone Shop Simulator' showroom."""
import math
from town_config import FLOOR_TOP, ROAD_TOP, SIDEWALK_TOP
from town_lib import add_marker, add_light
from town_parts import (wall_with_openings, window_x, window_y, bilingual_sign, hoarding,
                        ac_outdoor_unit, water_tank, parapet, potted_plant, dustbin, cardboard_box)
from town_furniture import (shelf_unit, glass_counter, display_table, cash_register, computer_desk_set,
                            office_chair, ceiling_light, tube_light, ceiling_fan, rug)
from town_vehicle import lbox

X0, X1, Y0, Y1 = 34.0, 56.0, 11.0, 30.0
SHOP_NAME_HI = "फ़ोन शॉप सिम्युलेटर"
DISPLAY_SLOTS = []


def _slot(loc):
    DISPLAY_SLOTS.append(loc)


def _door_leaf(hinge, angle_deg, width=1.56, height=2.82, floor=FLOOR_TOP):
    B = _door_leaf.B
    chunk = "SHOP_Doors"
    ang = math.radians(angle_deg)
    wx, wy = hinge
    cx = wx + math.cos(ang) * width / 2
    cy = wy + math.sin(ang) * width / 2
    zc = floor + height / 2
    B.box(chunk, "glass", (cx, cy, zc), (width - 0.12, 0.04, height - 0.10), rot=(0, 0, ang))
    # local frame parts
    for dy in (0.0,):
        lbox(B, chunk, "navy", wx, wy, ang, width / 2, 0, floor + height - 0.05, (width, 0.06, 0.10), zbase=0)
        lbox(B, chunk, "navy", wx, wy, ang, width / 2, 0, floor + 0.06, (width, 0.06, 0.12), zbase=0)
    for dx in (0.035, width - 0.035):
        lbox(B, chunk, "chrome", wx, wy, ang, dx, 0, floor + height / 2, (0.07, 0.06, height), zbase=0)
    # long vertical pull handles + small push plate
    lbox(B, chunk, "chrome", wx, wy, ang, width - 0.16, -0.07, floor + 1.25, (0.04, 0.05, 0.72), zbase=0)
    lbox(B, chunk, "chrome", wx, wy, ang, width - 0.16, 0.07, floor + 1.25, (0.04, 0.05, 0.72), zbase=0)
    # vinyl safety strip + shop decal panel
    lbox(B, chunk, "white", wx, wy, ang, width / 2, -0.028, floor + 0.62, (width - 0.24, 0.02, 0.10), zbase=0)
    lbox(B, chunk, "gold", wx, wy, ang, width / 2, -0.03, floor + 1.12, (width - 0.30, 0.015, 0.06), zbase=0)


def _storefront_window(B, xc, zc, w, h, y, glass="glass", frame="navy", mullions=2):
    chunk = "SHOP_FrontWindow"
    B.box(chunk, glass, (xc, y, zc), (w - 0.10, 0.045, h - 0.10))
    # outer frame
    B.box(chunk, frame, (xc, y, zc + h / 2 - 0.06), (w, 0.36, 0.12))
    B.box(chunk, frame, (xc, y, zc - h / 2 + 0.06), (w, 0.36, 0.12))
    for sx in (-1, 1):
        B.box(chunk, frame, (xc + sx * (w / 2 - 0.06), y, zc), (0.12, 0.36, h))
    for i in range(1, mullions + 1):
        xm = xc - w / 2 + i * w / (mullions + 1)
        B.box(chunk, frame, (xm, y, zc), (0.085, 0.32, h - 0.08))
    # gold pinstripe at head and a mid transom
    B.box(chunk, "gold", (xc, y - 0.19, zc + h / 2 - 0.16), (w - 0.12, 0.035, 0.035))
    B.box(chunk, frame, (xc, y, zc - h / 2 + 0.55), (w - 0.1, 0.26, 0.055))
    # outer stone sill
    B.box("SHOP_FrontFrame", "concrete", (xc, y - 0.05, zc - h / 2 - 0.07), (w + 0.36, 0.52, 0.13))
    # small kick panel under window, dark blue
    B.box("SHOP_FrontFrame", "navy", (xc, y - 0.18, 0.50), (w + 0.06, 0.10, 0.60))


def _stock_shelf(B, x, y, z, w, d, h, levels, seed, yaw=0.0, mat="metal_steel", back_mat="metal_steel",
                 accent="metal_dark", fill=0.82):
    import random
    rng = random.Random(seed)
    shelf_unit(B, "SHOP_Storage", x, y, z, yaw=yaw, w=w, d=d, h=h, levels=levels, mat=mat, back_mat=back_mat,
               accent=accent, led=False)
    step = (h - 0.18) / (levels + 1)
    for lv in range(1, levels + 1):
        zz = z + 0.12 + lv * step + 0.03
        n = max(2, int(w / 0.55))
        for i in range(n):
            if rng.random() > fill:
                continue
            dx = -w / 2 + (i + 0.5) * w / n + rng.uniform(-0.03, 0.03)
            bw = rng.uniform(0.34, 0.46)
            bd = rng.uniform(0.32, 0.44)
            bh = rng.uniform(0.24, 0.40)
            wx, wy = x + dx * math.cos(yaw) + (d / 2 - 0.10) * math.sin(yaw), y + dx * math.sin(yaw) - (d / 2 - 0.10) * math.cos(yaw)
            # NOTE: for yaw=0 the local -Y direction is toward the room; place cartons slightly forward
            B.box("SHOP_Storage", "cardboard", (wx, wy, zz + bh / 2), (bw, bd, bh), rot=(0, 0, yaw))
            # white shipping label on front face
            lx, ly = wx - math.sin(yaw) * 0 + (-math.sin(yaw) * 0), wy
            off = bd / 2 + 0.006
            px = wx + math.sin(yaw) * off
            py = wy - math.cos(yaw) * off
            B.panel("SHOP_Storage", "white", (px, py, zz + bh * 0.55), bw * 0.46, bh * 0.36,
                    "south" if abs(yaw) < 0.1 else ("north" if abs(yaw - math.pi) < 0.1 else "west"),
                    offset=0.0)


def build_shop(B):
    _door_leaf.B = B
    x0, x1, y0, y1 = X0, X1, Y0, Y1
    zf = FLOOR_TOP
    t = 0.26
    H = 4.80
    zt = zf + H  # 5.0
    yc_front = y0 + t / 2
    yc_back = y1 - t / 2
    xc_w = x0 + t / 2
    xc_e = x1 - t / 2
    yp = 24.49  # partition wall centre

    # ---------------- floor & apron ----------------
    B.box("SHOP_Floor", "tile_shop_cream", ((x0 + x1) / 2, (y0 + y1) / 2, 0.10), (x1 - x0, y1 - y0, 0.20), tile=2.4)
    B.box("SHOP_Floor", "tile_shop_grey", ((x0 + x1) / 2, (yp + 0.09 + y1 - t) / 2 + 0.02, 0.207),
          (x1 - x0 - 2 * t, (y1 - t) - (yp + 0.09), 0.022), tile=2.4)
    B.box("SHOP_Apron", "tile_shop_grey", ((x0 + x1) / 2, y0 - 0.55, 0.10), (x1 - x0, 1.10, 0.20), tile=2.4)
    B.box("SHOP_Apron", "concrete", ((x0 + x1) / 2, y0 - 1.08, 0.09), (x1 - x0 + 0.4, 0.16, 0.16))
    # entrance mat
    B.box("SHOP_FloorMat", "navy", (41.0, 12.45, zf + 0.012), (2.5, 1.35, 0.024))
    B.box("SHOP_FloorMat", "gold", (41.0, 12.45, zf + 0.020), (2.22, 1.07, 0.018))
    B.box("SHOP_FloorMat", "navy", (41.0, 12.45, zf + 0.026), (2.08, 0.93, 0.016))

    # ---------------- shell walls ----------------
    front_openings = [(34.9, 36.9, 1.65, 2.95), (39.4, 42.6, zf, 3.20), (44.4, 54.5, 1.00, 3.15)]
    wall_with_openings(B, "SHOP_Shell", "plaster_cream", "x", yc_front, x0, x1, zf, zt, t, front_openings)
    wall_with_openings(B, "SHOP_Shell", "plaster_cream", "x", yc_back, x0, x1, zf, zt, t)
    side_openings = [(14.8, 17.8, 1.80, 3.20), (20.2, 23.2, 1.80, 3.20)]
    wall_with_openings(B, "SHOP_Shell", "plaster_cream", "y", xc_w, y0, y1, zf, zt, t, side_openings)
    wall_with_openings(B, "SHOP_Shell", "plaster_cream", "y", xc_e, y0, y1, zf, zt, t, side_openings)
    # partition (showroom / stockroom)
    wall_with_openings(B, "SHOP_Partition", "plaster_white", "x", yp, x0 + t, x1 - t, zf, zt, 0.18,
                       [(44.2, 47.4, zf, 3.0)])
    # blue wainscot inside the showroom (thin cladding on side walls + partition)
    for sx, xx in ((1, xc_w + t / 2 + 0.015), (-1, xc_e - t / 2 - 0.015)):
        for (yy0, yy1) in [(11.5, 14.6), (18.0, 23.7)]:
            B.box("SHOP_Wainscot", "navy", (xx, (yy0 + yy1) / 2, zf + 0.55), (0.03, yy1 - yy0, 1.10))
            B.box("SHOP_Wainscot", "gold", (xx, (yy0 + yy1) / 2, zf + 1.13), (0.04, yy1 - yy0, 0.05))
    for (xx0, xx1) in [(34.4, 44.0), (47.6, 55.6)]:
        B.box("SHOP_Wainscot", "navy", ((xx0 + xx1) / 2, yp - 0.105, zf + 0.55), (xx1 - xx0, 0.03, 1.10))
        B.box("SHOP_Wainscot", "gold", ((xx0 + xx1) / 2, yp - 0.12, zf + 1.13), (xx1 - xx0, 0.04, 0.05))

    # ---------------- front facade: windows, portal, doors ----------------
    _storefront_window(B, 49.45, 2.075, 10.1, 2.15, yc_front, mullions=2)
    window_x(B, "SHOP_FrontWindow", 35.9, yc_front, 2.30, 2.0, 1.30, glass="glass", frame="navy",
             bars=False, sill=True, transom=False, sill_mat="concrete")
    # side showroom windows
    for xx in (xc_w, xc_e):
        for cy in (16.3, 21.7):
            window_y(B, "SHOP_SideWindows", xx, cy, 2.50, 3.0, 1.40, glass="glass", frame="navy",
                     bars=False, transom=True, sill_mat="concrete")
    # entrance portal
    for xx in (39.34, 42.66):
        B.box("SHOP_Portal", "navy", (xx, yc_front - 0.02, zf + 1.5), (0.16, 0.40, 3.0))
        B.box("SHOP_Portal", "gold", (xx, yc_front - 0.23, zf + 1.5), (0.05, 0.04, 2.86))
    B.box("SHOP_Portal", "navy", (41.0, yc_front - 0.02, 3.25), (3.56, 0.42, 0.18))
    B.box("SHOP_Portal", "gold", (41.0, yc_front - 0.24, 3.26), (3.36, 0.04, 0.045))
    # open glass doors
    _door_leaf((39.47, y0 - 0.05), -103.0, width=1.55, height=2.84)
    _door_leaf((42.53, y0 - 0.05), -77.0, width=1.55, height=2.84)
    # step strip / yellow tactile line on apron edge
    B.box("SHOP_Apron", "yellow", (41.0, y0 - 1.0, 0.203), (3.6, 0.18, 0.012))

    # ---------------- roof, ceiling, parapet ----------------
    B.box("SHOP_Roof", "roof_concrete", ((x0 + x1) / 2, (y0 + y1) / 2, zt + 0.14), (22.6, 19.6, 0.28), tile=4.0)
    parapet(B, "SHOP_Parapet", x0 - 0.2, x1 + 0.2, y0 - 0.2, y1 + 0.2, zt + 0.28, "plaster_cream", h=0.86, t=0.18)
    # false ceiling over the showroom
    B.box("SHOP_Ceiling", "white", (45.0, 17.78, 4.74), (21.3, 12.95, 0.10))
    B.box("SHOP_Ceiling", "navy", (45.0, 11.39, 4.69), (21.3, 0.22, 0.14))
    B.box("SHOP_Ceiling", "navy", (45.0, 24.22, 4.69), (21.3, 0.22, 0.14))
    B.box("SHOP_Ceiling", "navy", (34.42, 17.78, 4.69), (0.22, 12.95, 0.14))
    B.box("SHOP_Ceiling", "navy", (55.58, 17.78, 4.69), (0.22, 12.95, 0.14))
    B.box("SHOP_Ceiling", "gold", (45.0, 17.75, 4.63), (0.16, 12.4, 0.05))
    # recessed LED panels (3 x 3 grid) + preview point lights + marker for Unity
    li = 0
    for gx in (39.4, 45.0, 50.6):
        for gy in (14.8, 18.4, 22.0):
            li += 1
            ceiling_light(B, "SHOP_Lighting", gx, gy, 4.67, "emit_cool", 0.62, 0.62)
            add_marker(f"LIGHT_Shop_{li:02d}", (gx, gy, 4.35), col_name="12_LightPositions", size=0.3, display="SPHERE")
    add_light("PL_Shop_1", (38.5, 16.0, 4.25), energy=230, color=(0.88, 0.94, 1.0), radius=0.45)
    add_light("PL_Shop_2", (45.0, 16.5, 4.25), energy=230, color=(0.90, 0.95, 1.0), radius=0.45)
    add_light("PL_Shop_3", (51.5, 16.0, 4.25), energy=230, color=(0.88, 0.94, 1.0), radius=0.45)
    add_light("PL_Shop_4", (45.0, 21.8, 4.25), energy=230, color=(0.90, 0.95, 1.0), radius=0.45)
    add_light("PL_Shop_5", (52.5, 14.2, 3.8), energy=120, color=(1.0, 0.86, 0.68), radius=0.3)
    # ceiling fans
    ceiling_fan(B, "SHOP_Lighting", 40.5, 18.2, 4.58)
    ceiling_fan(B, "SHOP_Lighting", 49.5, 18.2, 4.58)

    # ---------------- signboard + fascia ----------------
    B.box("SHOP_Fascia", "navy", (45.0, y0 - 0.05, 4.30), (22.35, 0.52, 1.80))
    B.box("SHOP_Fascia", "gold", (45.0, y0 - 0.33, 3.44), (22.4, 0.06, 0.09))
    B.box("SHOP_Fascia", "gold", (45.0, y0 - 0.33, 5.17), (22.4, 0.06, 0.08))
    # warm LED strip under the fascia, washing the footpath
    B.box("SHOP_Fascia", "emit_warm", (45.0, y0 - 0.36, 3.37), (21.2, 0.06, 0.035))
    # side returns
    for sx in (-1, 1):
        B.box("SHOP_Fascia", "navy", (45.0 + sx * 11.2, y0 + 0.1, 4.30), (0.12, 0.80, 1.80))
    bilingual_sign(B, "SHOP_SignBoard", "sign_hero_shop", (45.0, y0 - 0.31, 4.30), 20.8, 1.14,
                   facing="south", backing="navy", hindi=SHOP_NAME_HI, hindi_band=0.42, hindi_size=0.34,
                   hindi_mat="hindi_gold", trim="gold", trim_t=0.07)
    add_marker("MARKER_ShopSignCenter", (45.0, y0 - 0.6, 4.3), size=0.7)
    add_marker("MARKER_ShopEntrance", (41.0, 9.7, 0.25), size=0.6, display="ARROWS")
    add_marker("MARKER_ShopInside", (43.6, 13.0, zf + 0.05), size=0.6)
    add_marker("MARKER_ShopCounterCustomer", (50.9, 14.6, zf + 0.05), size=0.5, display="ARROWS")
    add_marker("MARKER_ShopCounterStaff", (54.1, 14.5, zf + 0.05), size=0.5)
    add_marker("MARKER_ShopComputer", (52.55, 14.1, zf + 1.55), size=0.45, display="CUBE")
    add_marker("MARKER_StockroomDoor", (45.8, yp, zf + 0.05), size=0.5)
    add_marker("MARKER_Stockroom", (45.8, 26.8, zf + 0.05), size=0.5)
    add_marker("MARKER_ShopRoofSign", (45.0, 12.3, zt + 1.5), size=0.6)
    add_marker("MARKER_ShopDeliveryPoint", (41.0, 8.6, ROAD_TOP + 0.02), size=0.7, display="ARROWS")

    # ---------------- rooftop hoarding, tanks, AC units ----------------
    hoarding(B, "SHOP_RoofHoarding", (45.0, 12.6, zt + 0.28), 10.8, 5.4, "south", "sign_hero_roof",
             pole_h=1.15, poles=3, support="poles", clearance=0.55)
    # hoarding spotlights on arms
    for hx in (41.5, 45.0, 48.5):
        B.box("SHOP_RoofHoarding", "black", (hx, 11.2, zt + 7.1), (0.18, 0.42, 0.14))
        B.box("SHOP_RoofHoarding", "emit_warm", (hx, 11.02, zt + 7.03), (0.13, 0.06, 0.04))
    # mumty (stair head room) + tanks + AC units
    B.box("SHOP_RoofDetails", "plaster_cream", (36.6, 27.6, zt + 0.28 + 1.25), (3.6, 3.2, 2.5))
    B.box("SHOP_RoofDetails", "roof_concrete", (36.6, 27.6, zt + 0.28 + 2.56), (3.95, 3.55, 0.14))
    B.box("SHOP_RoofDetails", "wood", (36.6, 26.0 - 0.02, zt + 0.28 + 1.05), (1.05, 0.08, 2.05))
    B.box("SHOP_RoofDetails", "chrome", (36.82, 25.94, zt + 0.28 + 1.05), (0.04, 0.05, 0.16))
    water_tank(B, "SHOP_RoofDetails", 52.0, 27.8, zt + 0.28, "black", r=0.95, h=1.55)
    water_tank(B, "SHOP_RoofDetails", 49.4, 28.5, zt + 0.28, "lightgrey", r=0.7, h=1.15)
    ac_outdoor_unit(B, "SHOP_RoofDetails", 41.0, 28.9, zt + 0.75, "south")
    ac_outdoor_unit(B, "SHOP_RoofDetails", 42.2, 28.9, zt + 0.75, "south")
    # exterior wall ACs + drain pipes + meter box
    ac_outdoor_unit(B, "SHOP_Exterior", x1 + 0.20, 18.0, 4.15, "east")
    ac_outdoor_unit(B, "SHOP_Exterior", x0 - 0.20, 18.0, 4.15, "west")
    for (px, py) in [(x0 - 0.06, y0 - 0.06), (x1 + 0.06, y0 - 0.06), (x1 + 0.06, y1 + 0.06), (x0 - 0.06, y1 + 0.06)]:
        B.tube("SHOP_Exterior", "lightgrey", (px, py, 0.02), (px, py, zt + 5.15), 0.055, sides=8)
    B.box("SHOP_Exterior", "lightgrey", (x1 + 0.08, 11.9, 2.4), (0.14, 0.55, 0.72))
    B.box("SHOP_Exterior", "black", (x1 + 0.16, 11.9, 2.55), (0.02, 0.28, 0.22))
    B.tube("SHOP_Exterior", "metal_dark", (x1 + 0.08, 11.9, 2.78), (x1 + 0.08, 11.9, zt), 0.03, sides=6)
    # potted plants & bin near entrance
    potted_plant(B, "SHOP_Exterior", 38.4, 10.45, SIDEWALK_TOP, 1.15, "green", 1)
    potted_plant(B, "SHOP_Exterior", 43.55, 10.45, SIDEWALK_TOP, 1.15, "flower", 2)
    dustbin(B, "SHOP_Exterior", 37.0, 10.2, SIDEWALK_TOP, "blue")
    # rear service door + store signage
    B.box("SHOP_Exterior", "metal_steel", (52.8, y1 + 0.02, zf + 1.08), (1.25, 0.08, 2.15))
    B.box("SHOP_Exterior", "metal_dark", (52.8, y1 + 0.07, zf + 1.08), (1.12, 0.03, 2.02))
    B.box("SHOP_Exterior", "chrome", (52.35, y1 + 0.10, zf + 1.05), (0.05, 0.06, 0.22))
    bilingual_sign(B, "SHOP_Exterior", "sign_stockroom", (45.8, yp - 0.095, zf + 2.40), 2.1, 0.46,
                   facing="south", backing="navy", hindi=None, trim="gold", trim_t=0.04)

    # ---------------- showroom: west wall shelves + counters ----------------
    shelf_unit(B, "SHOP_WallShelves", 34.68, 16.0, zf, yaw=math.pi / 2, w=4.4, d=0.42, h=2.6, levels=5,
               mat="wood_light", back_mat="navy", accent="wood_dark")
    shelf_unit(B, "SHOP_WallShelves", 34.68, 21.0, zf, yaw=math.pi / 2, w=4.4, d=0.42, h=2.6, levels=5,
               mat="wood_light", back_mat="navy", accent="wood_dark")
    glass_counter(B, "SHOP_GlassCounters", 36.05, 15.8, zf, yaw=math.pi / 2, L=4.0, depth=0.72, base_h=0.62,
                  glass_h=0.52, body="wood_dark", front_panel="plaster_white", top="concrete")
    glass_counter(B, "SHOP_GlassCounters", 36.05, 21.0, zf, yaw=math.pi / 2, L=4.0, depth=0.72, base_h=0.62,
                  glass_h=0.52, body="wood_dark", front_panel="plaster_white", top="concrete")
    # ---------------- east wall shelves + counter ----------------
    shelf_unit(B, "SHOP_WallShelves", 55.32, 21.2, zf, yaw=-math.pi / 2, w=4.4, d=0.42, h=2.6, levels=5,
               mat="wood_light", back_mat="navy", accent="wood_dark")
    glass_counter(B, "SHOP_GlassCounters", 54.0, 21.2, zf, yaw=-math.pi / 2, L=4.2, depth=0.72, base_h=0.62,
                  glass_h=0.52, body="wood_dark", front_panel="plaster_white", top="concrete")
    # ---------------- partition wall shelves ----------------
    shelf_unit(B, "SHOP_WallShelves", 37.3, 24.10, zf, yaw=0.0, w=4.7, d=0.40, h=2.6, levels=5,
               mat="wood_light", back_mat="navy", accent="wood_dark")
    shelf_unit(B, "SHOP_WallShelves", 50.9, 24.10, zf, yaw=0.0, w=5.0, d=0.40, h=2.6, levels=5,
               mat="wood_light", back_mat="navy", accent="wood_dark")
    # headers above shelf bays
    B.panel("SHOP_Posters", "sign_display_header", (38.9, yp - 0.10, 3.50), 3.4, 0.85, "south", offset=0.004)
    B.panel("SHOP_Posters", "sign_accessories_header", (51.4, yp - 0.10, 3.50), 3.4, 0.85, "south", offset=0.004)
    # posters (portrait 512x720)
    for (px, py, pz, mat, facing, pw, ph) in [
        (42.6, yp - 0.10, 3.65, "poster_5g", "south", 0.95, 1.34),
        (44.2, yp - 0.10, 3.65, "poster_emi", "south", None, None),  # sits above the doorway: narrow strip skipped
    ]:
        if pw:
            B.panel("SHOP_Posters", mat, (px, py, pz), pw, ph, facing, offset=0.004)
    # posters on the small wall panel between door and left shelf / right side
    B.panel("SHOP_Posters", "poster_accessories", (43.25, yp - 0.10, 2.2), 0.72, 1.01, "south", offset=0.004)
    B.panel("SHOP_Posters", "poster_exchange", (54.45, yp - 0.10, 2.4), 0.92, 1.29, "south", offset=0.004)
    # west wall posters above counters (facing east)
    B.panel("SHOP_Posters", "poster_repair", (34.30, 12.6, 2.6), 0.9, 1.27, "east", offset=0.004)
    B.panel("SHOP_Posters", "poster_emi", (34.30, 19.1, 2.75), 0.80, 1.12, "east", offset=0.004)
    B.panel("SHOP_Posters", "poster_5g", (55.70, 17.0, 2.8), 0.82, 1.15, "west", offset=0.004)

    # partition doorway portal + stockroom sign
    for sx in (44.2, 47.4):
        B.box("SHOP_Partition", "navy", (sx, yp, zf + 1.45), (0.10, 0.28, 2.9))
    B.box("SHOP_Partition", "navy", (45.8, yp, 3.02), (3.30, 0.28, 0.12))
    # glass strip door, slid open to the right (does not block walking)
    B.box("SHOP_Partition", "glass", (48.25, yp - 0.02, zf + 1.35), (1.45, 0.035, 2.55))
    B.box("SHOP_Partition", "chrome", (48.25, yp - 0.05, zf + 0.10), (1.5, 0.05, 0.06))
    B.box("SHOP_Partition", "chrome", (48.25, yp - 0.05, zf + 2.62), (1.5, 0.05, 0.06))
    B.box("SHOP_Partition", "chrome", (48.92, yp - 0.08, zf + 1.35), (0.04, 0.05, 0.42))

    # ---------------- centre glass display vitrines ----------------
    glass_counter(B, "SHOP_Islands", 45.0, 17.3, zf, yaw=0.0, L=4.8, depth=1.15, base_h=0.78, glass_h=0.42,
                  body="wood_dark", front_panel="wood_light", top="concrete")
    glass_counter(B, "SHOP_Islands", 45.0, 21.6, zf, yaw=0.0, L=4.8, depth=1.15, base_h=0.78, glass_h=0.42,
                  body="wood_dark", front_panel="wood_light", top="concrete")
    # posters wrapped around the island bases: skip text stretch, add gold accent bars + navy kick
    # floor plants / small stand near back
    potted_plant(B, "SHOP_ShowroomDecor", 47.8, 23.65, zf, 1.1, "green", 3)
    # water dispenser near stock door (box + bottle)
    B.box("SHOP_ShowroomDecor", "white", (48.4, 23.65, zf + 0.55), (0.42, 0.42, 1.1))
    B.box("SHOP_ShowroomDecor", "emit_blue", (48.4, 23.42, zf + 0.78), (0.22, 0.03, 0.12))
    B.tube("SHOP_ShowroomDecor", "water_plain", (48.4, 23.65, zf + 1.12), (48.4, 23.65, zf + 1.50), 0.16, 0.09, sides=12)

    # ---------------- billing counter (east-front) ----------------
    B.box("SHOP_Counter", "wood_dark", (52.55, 14.5, zf + 0.50), (1.15, 4.6, 1.00))
    B.box("SHOP_Counter", "concrete", (52.5, 14.5, zf + 1.045), (1.38, 4.8, 0.09))
    B.box("SHOP_Counter", "black", (52.55, 14.5, zf + 0.05), (1.0, 4.4, 0.10))
    # front panel facing customers (west): navy with white panel + sign
    B.box("SHOP_Counter", "plaster_white", (51.955, 14.5, zf + 0.54), (0.035, 4.25, 0.78))
    B.box("SHOP_Counter", "navy", (51.93, 14.5, zf + 0.96), (0.03, 4.34, 0.10))
    B.box("SHOP_Counter", "gold", (51.93, 14.5, zf + 0.14), (0.03, 4.34, 0.07))
    B.panel("SHOP_Counter", "sign_billing", (51.935, 14.5, zf + 0.60), 2.5, 0.335, "west", offset=0.004)
    # glass protection screen with pass-through gap
    B.box("SHOP_Counter", "glass", (52.48, 15.85, zf + 1.48), (0.035, 2.1, 0.78))
    B.box("SHOP_Counter", "glass", (52.48, 12.95, zf + 1.48), (0.035, 1.2, 0.78))
    for yy in (15.85, 12.95):
        B.box("SHOP_Counter", "chrome", (52.48, yy, zf + 1.87), (0.05, 2.14 if yy > 14 else 1.24, 0.045))
    # cash register / billing computer + receipt printer (yaw=-90deg so the clerk sits behind the counter on the east)
    cash_register(B, "SHOP_Counter", 52.75, 15.65, zf + 1.09, yaw=-math.pi / 2)
    # second POS screen / order terminal facing customer slightly
    B.box("SHOP_Counter", "black", (52.55, 13.0, zf + 1.35), (0.08, 0.55, 0.34))
    B.box("SHOP_Counter", "emit_screen", (52.49, 13.0, zf + 1.35), (0.02, 0.49, 0.28))
    B.box("SHOP_Counter", "black", (52.55, 13.0, zf + 1.14), (0.12, 0.25, 0.08))
    # accessories on counter: small display rack, receipt rolls, pen stand, UPI QR stand
    B.box("SHOP_Counter", "white", (52.0, 12.45, zf + 1.29), (0.20, 0.26, 0.30))
    B.box("SHOP_Counter", "black", (51.895, 12.45, zf + 1.40), (0.012, 0.18, 0.14))
    B.box("SHOP_Counter", "white", (52.1, 13.65, zf + 1.15), (0.18, 0.12, 0.09), rot=(0, 0, 0.15))
    B.box("SHOP_Counter", "black", (52.1, 13.65, zf + 1.16), (0.13, 0.005, 0.055), rot=(0, 0, 0.15))
    for i, col in enumerate(["red", "blue", "green"]):
        B.tube("SHOP_Counter", col, (52.15 + i * 0.03, 16.65, zf + 1.09), (52.15 + i * 0.03, 16.65, zf + 1.26), 0.012, sides=6)
    B.cyl("SHOP_Counter", "darkgrey", (52.12, 16.65, zf + 1.09), 0.06, 0.08, sides=10)

    # ---------------- window display plinth (inside, behind glass) ----------------
    B.box("SHOP_WindowDisplay", "wood_light", (49.45, 11.92, zf + 0.36), (9.65, 1.06, 0.72))
    B.box("SHOP_WindowDisplay", "concrete", (49.45, 11.92, zf + 0.745), (9.75, 1.12, 0.035))
    B.box("SHOP_WindowDisplay", "wood_dark", (49.45, 11.40, zf + 0.36), (9.65, 0.04, 0.72))
    for i, px in enumerate([45.45, 47.35, 49.2, 51.05, 52.9, 54.2]):
        B.box("SHOP_WindowDisplay", "white", (px, 11.86, zf + 0.86), (0.26, 0.17, 0.17), rot=(0, 0, 0.0))
        B.box("SHOP_WindowDisplay", "glass", (px, 11.93, zf + 1.00), (0.13, 0.022, 0.16), rot=(-0.18, 0, 0))
        _slot((px, 11.80, zf + 1.04))
    # hanging "NEW ARRIVALS" poster inside window? already header signs inside
    # small price tags on window stands
    for i, px in enumerate([45.45, 47.35, 49.2, 51.05, 52.9, 54.2]):
        B.box("SHOP_WindowDisplay", "white", (px, 11.70, zf + 0.83), (0.22, 0.02, 0.05))
        B.box("SHOP_WindowDisplay", "black", (px, 11.688, zf + 0.83), (0.14, 0.008, 0.022))

    # ---------------- lighting fixtures in stockroom ----------------
    tube_light(B, "SHOP_Lighting", 36.2, 39.4, 27.4, 4.86, "emit_cool")
    tube_light(B, "SHOP_Lighting", 47.2, 50.6, 27.4, 4.86, "emit_cool")
    add_marker("LIGHT_Shop_10", (37.8, 27.4, 4.55), col_name="12_LightPositions", size=0.3, display="SPHERE")
    add_marker("LIGHT_Shop_11", (49.0, 27.4, 4.55), col_name="12_LightPositions", size=0.3, display="SPHERE")
    add_light("PL_Shop_6", (37.8, 27.3, 4.55), energy=150, color=(0.86, 0.94, 1.0), radius=0.4)
    add_light("PL_Shop_7", (49.0, 27.3, 4.55), energy=150, color=(0.86, 0.94, 1.0), radius=0.4)

    # ---------------- stockroom shelving + cartons ----------------
    _stock_shelf(B, 36.3, 29.46, zf, 3.6, 0.60, 3.0, 4, 11)
    _stock_shelf(B, 40.2, 29.46, zf, 3.6, 0.60, 3.0, 4, 12, fill=0.72)
    _stock_shelf(B, 49.2, 29.46, zf, 3.6, 0.60, 3.0, 4, 13)
    _stock_shelf(B, 53.2, 29.46, zf, 3.6, 0.60, 3.0, 4, 14, fill=0.70)
    # side shelf along west stock wall (facing east)
    _stock_shelf(B, 34.74, 27.1, zf, 3.4, 0.58, 2.8, 4, 15, yaw=math.pi / 2, fill=0.62)
    # packing table + box stacks
    B.box("SHOP_Packing", "metal_steel", (52.0, 25.75, zf + 0.80), (2.2, 0.95, 0.06))
    B.box("SHOP_Packing", "metal_dark", (52.0, 25.75, zf + 0.77), (2.05, 0.82, 0.04))
    for sx in (-1, 1):
        for sy in (-1, 1):
            B.box("SHOP_Packing", "metal_dark", (52.0 + sx * 0.98, 25.75 + sy * 0.38, zf + 0.40), (0.06, 0.06, 0.78))
    B.box("SHOP_Packing", "cardboard", (51.5, 25.75, zf + 0.92), (0.5, 0.38, 0.20), rot=(0, 0, 0.12))
    B.box("SHOP_Packing", "cardboard", (52.3, 25.72, zf + 0.97), (0.42, 0.34, 0.31), rot=(0, 0, -0.08))
    B.box("SHOP_Packing", "darkgrey", (52.8, 25.85, zf + 0.85), (0.42, 0.28, 0.07))
    # floor boxes stacked near back door
    import random as _r
    rng = _r.Random(101)
    for (bx, by, cnt) in [(45.8, 28.8, 4), (46.5, 28.7, 3), (54.6, 27.9, 3), (35.8, 26.0, 2), (43.2, 26.0, 2)]:
        for k in range(cnt):
            bw, bd, bh = 0.62, 0.46, 0.30
            dx = rng.uniform(-0.04, 0.04)
            cardboard_box(B, "SHOP_Packing", bx + dx, by + rng.uniform(-0.03, 0.03), zf + k * bh, bw, bd, bh,
                          yaw=rng.uniform(-0.12, 0.12), label=None)
    # pallets under boxes (thin wood planks)
    for (bx, by) in [(45.8, 28.8), (54.6, 27.9)]:
        B.box("SHOP_Packing", "wood_light", (bx, by, zf + 0.05), (1.15, 0.85, 0.10))
    # stockroom wall sign + a small desk
    bilingual_sign(B, "SHOP_Exterior", "sign_stockroom", (39.0, 29.72, zf + 3.55), 2.6, 0.52, facing="south",
                   backing="metal_dark", hindi=None, trim="orange", trim_t=0.045)

    # ---------------- markers on shelves & counters for phone placement ----------------
    # wall shelves slots (eye-level, one per 0.6m along width)
    for yc in (16.0, 21.0):
        for off in (-1.65, -0.99, -0.33, 0.33, 0.99, 1.65):
            _slot((34.82, yc + off, zf + 1.60))
    for off in (-1.65, -0.99, -0.33, 0.33, 0.99, 1.65):
        _slot((55.18, 21.2 + off, zf + 1.60))
    for off in (-1.76, -1.05, -0.35, 0.35, 1.05, 1.76):
        _slot((37.3 + off, 23.78, zf + 1.60))
    for off in (-1.86, -0.93, 0.0, 0.93, 1.86):
        _slot((50.9 + off, 23.78, zf + 1.60))
    # glass counter tops
    for yc in (15.8, 21.0):
        for off in (-1.6, -0.9, -0.2, 0.5, 1.2, 1.75):
            _slot((36.05, yc + off, 1.41))
    for off in (-1.7, -0.95, -0.2, 0.55, 1.3, 1.8):
        _slot((54.0, 21.2 + off, 1.41))
    # island vitrine tops
    for yc in (17.3, 21.6):
        for off in (-1.9, -1.15, -0.4, 0.35, 1.1, 1.85):
            _slot((45.0 + off, yc, 1.47))

    # finally register numbered display slot markers (collection exported for Unity)
    for i, loc in enumerate(DISPLAY_SLOTS, start=1):
        add_marker(f"MARKER_DisplaySlot_{i:02d}", loc, size=0.22, display="SINGLE_ARROW")
