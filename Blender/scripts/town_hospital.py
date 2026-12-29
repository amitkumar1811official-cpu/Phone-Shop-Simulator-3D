"""Arogya Hospital — 3-storey civic hospital on East Road with lobby, lift bank and emergency wing."""
import math
from town_config import FLOOR_TOP
from town_lib import add_marker, add_light, hindi_text
from town_parts import (wall_with_openings, ac_outdoor_unit, water_tank, parapet, potted_plant, dustbin,
                        bilingual_sign)
from town_facade import face_box, facade_window, band_rect, drain_pipe
from town_vehicle import car

HOSP_HI = "आरोग्य अस्पताल"


def _cross(B, ch, mat, x_face, yc, zc, arm=1.0, th=0.34, depth=0.05):
    B.box(ch, mat, (x_face - depth / 2 + 0.004, yc, zc), (depth, th, arm * 2))
    B.box(ch, mat, (x_face - depth / 2 + 0.004, yc, zc), (depth, arm * 2, th))


def _bench_west(B, ch, x, yc, L, z, seat="fabric_teal", back="navy", frame="metal_dark"):
    B.box(ch, seat, (x, yc, z + 0.46), (0.56, L, 0.075))
    B.box(ch, back, (x + 0.285, yc, z + 0.77), (0.08, L, 0.52))
    for k in range(3):
        yy = yc - L / 2 + 0.24 + k * (L - 0.48) / 2
        B.box(ch, frame, (x, yy, z + 0.22), (0.50, 0.055, 0.44))
        B.box(ch, frame, (x + 0.27, yy, z + 0.50), (0.055, 0.055, 0.52))


def build_hospital(B):
    x0, x1, y0, y1 = 106.0, 142.0, 42.0, 68.0
    zf, zg, z1, z2 = 0.20, 4.40, 7.90, 11.40
    cx, cy = 124.0, 55.0
    t = 0.30

    # ------------------------------------------------------------- site & ambulance bay
    B.box("HOSP_Base", "concrete", (cx + 0.1, cy, 0.09), (36.9, 26.5, 0.18), tile=3.0)
    B.box("HOSP_Forecourt", "tile_terrace", (105.56, cy, 0.085), (0.95, 26.3, 0.17), tile=2.0)
    bay_y = 40.0
    B.box("HOSP_AmbulanceBay", "concrete", (115.4, bay_y, 0.025), (17.6, 3.4, 0.05), tile=3.0)
    for yy in (38.5, 41.5):
        B.box("HOSP_AmbulanceBay", "road_yellow", (115.4, yy, 0.056), (17.4, 0.10, 0.012))
    for xx in (106.8, 115.2, 124.0):
        B.box("HOSP_AmbulanceBay", "road_yellow", (xx, bay_y, 0.056), (0.10, 3.0, 0.012))
    # parked ambulance: user-supplied minivan (red) + white side stripe, roof
    # medical cross panel and beacon fitted to the minivan's real roof height (1.54 m)
    ax, ay = 110.6, bay_y
    car(B, "HOSP_Ambulance", ax, ay, yaw=0.0, color="white", style="van")
    B.box("HOSP_Ambulance", "white", (ax, ay, 0.84), (3.15, 1.835, 0.13))
    B.box("HOSP_Ambulance", "white", (ax - 0.20, ay, 1.552), (1.15, 1.25, 0.035))
    B.box("HOSP_Ambulance", "red", (ax - 0.20, ay, 1.575), (0.62, 0.17, 0.022))
    B.box("HOSP_Ambulance", "red", (ax - 0.20, ay, 1.575), (0.17, 0.62, 0.022))
    B.box("HOSP_Ambulance", "emit_blue", (ax + 0.95, ay, 1.58), (0.24, 0.36, 0.08))
    B.box("HOSP_Ambulance", "emit_red", (ax - 2.20, ay, 1.02), (0.06, 0.62, 0.14))
    add_marker("MARKER_Hospital_Ambulance", (111.0, 36.6, 0.12), size=0.6)

    # ------------------------------------------------------------- ground floor shell
    gf = "HOSP_GF"
    B.box(gf, "plaster_white", (x1 - t / 2, cy, (zf + zg) / 2), (t, 26.0, zg - zf), tile=3.0)
    B.box(gf, "plaster_white", (cx, y0 + t / 2, (zf + zg) / 2), (36.0, t, zg - zf), tile=3.0)
    B.box(gf, "plaster_white", (cx, y1 - t / 2, (zf + zg) / 2), (36.0, t, zg - zf), tile=3.0)
    wall_with_openings(B, gf, "plaster_white", "y", x0 + t / 2, y0, y1, zf, zg, t,
                       [(52.4, 59.6, zf, zf + 3.25), (44.4, 48.4, zf, zf + 2.75)])
    # skirting band around outside
    B.box("HOSP_Trim", "plaster_sky", (x0 + 0.015, (y0 + y1) / 2, zf + 0.42), (0.05, 26.06, 0.84))
    B.box("HOSP_Trim", "plaster_sky", (x1 + 0.015, (y0 + y1) / 2, zf + 0.42), (0.05, 26.06, 0.84))
    B.box("HOSP_Trim", "plaster_sky", (cx, y0 - 0.015, zf + 0.42), (36.06, 0.05, 0.84))
    B.box("HOSP_Trim", "plaster_sky", (cx, y1 + 0.015, zf + 0.42), (36.06, 0.05, 0.84))
    # ceiling slab for the lobby storey (also acts as ceiling under the upper block)
    B.box("HOSP_Ceiling", "plaster_white", (cx, cy, zg + 0.09), (36.0, 26.0, 0.18), tile=3.0)

    # ------------------------------------------------------------- lobby interior
    lf, lc = "HOSP_LobbyFloor", "HOSP_Lobby"
    B.box(lf, "tile_shop_cream", (109.85, 56.0, 0.19), (7.15, 13.1, 0.02), tile=2.0)
    B.box(lf, "teal", (109.85, 56.0, 0.197), (1.25, 10.4, 0.008))
    B.box(lf, "darkgrey", (106.80, 56.0, 0.199), (0.95, 1.9, 0.008))
    B.box(lc, "plaster_white", (109.85, 49.5, (zf + 4.30) / 2), (7.15, 0.18, 4.30 - zf), tile=3.0)
    B.box(lc, "plaster_white", (109.85, 62.6, (zf + 4.30) / 2), (7.15, 0.18, 4.30 - zf), tile=3.0)
    B.box(lc, "plaster_white", (113.45, 56.0, (zf + 4.30) / 2), (0.20, 13.3, 4.30 - zf), tile=3.0)
    B.box(lc, "teal", (113.34, 56.0, zf + 0.09), (0.03, 13.1, 0.18))
    B.box(lc, "teal", (109.9, 49.60, zf + 0.09), (7.1, 0.03, 0.18))
    B.box(lc, "teal", (109.9, 62.50, zf + 0.09), (7.1, 0.03, 0.18))
    B.box("HOSP_Ceiling", "plaster_white", (109.85, 56.0, 4.31), (7.2, 13.2, 0.05), tile=2.5)
    for ly in (52.4, 56.0, 59.6):
        for lx in (108.1, 110.6):
            B.box("HOSP_LobbyLights", "emit_cool", (lx, ly, 4.272), (0.72, 0.72, 0.026))
    # lift bank on the back wall (inner face at x = 113.35)
    for i, ly in enumerate((53.1, 56.0, 58.9)):
        B.box(lc, "metal_steel", (113.30, ly, zf + 1.12), (0.07, 1.25, 2.22))
        B.box(lc, "metal_dark", (113.26, ly, zf + 1.12), (0.04, 0.025, 2.20))
        B.box(lc, "metal_dark", (113.28, ly, zf + 2.31), (0.13, 1.66, 0.15))
        for sy in (-1, 1):
            B.box(lc, "metal_dark", (113.28, ly + sy * 0.78, zf + 1.12), (0.13, 0.14, 2.3))
        B.box(lc, "black", (113.26, ly, zf + 2.55), (0.06, 0.56, 0.18))
        B.box(lc, "emit_green" if i != 1 else "emit_red", (113.22, ly - 0.10, zf + 2.55), (0.02, 0.20, 0.09))
        B.box(lc, "chrome", (113.28, ly + 1.05, zf + 1.15), (0.05, 0.11, 0.24))
    B.panel("HOSP_Signs", "sign_hospital", (113.338, 56.0, 3.62), 2.9, 2.9 / 9.47, "west", offset=0.0)
    # reception desk
    dx, dy = 111.25, 56.0
    B.box("HOSP_Reception", "wood_dark", (dx, dy, zf + 0.50), (0.72, 3.7, 1.0))
    B.box("HOSP_Reception", "teal", (dx - 0.38, dy, zf + 0.50), (0.05, 3.5, 0.82))
    B.box("HOSP_Reception", "white", (dx, dy, zf + 1.035), (0.96, 3.96, 0.075))
    B.box("HOSP_Reception", "white", (dx + 1.0, dy, zf + 1.04), (0.66, 1.6, 0.05))
    B.box("HOSP_Reception", "wood_dark", (dx + 1.0, dy, zf + 0.50), (0.58, 1.5, 1.0))
    for sy in (-0.55, 0.55):
        B.box("HOSP_Reception", "black", (dx + 0.12, dy + sy, zf + 1.25), (0.05, 0.60, 0.39))
        B.box("HOSP_Reception", "emit_screen", (dx + 0.092, dy + sy, zf + 1.25), (0.015, 0.52, 0.31))
        B.box("HOSP_Reception", "darkgrey", (dx + 0.05, dy + sy, zf + 1.07), (0.26, 0.17, 0.03))
    B.box("HOSP_Reception", "white", (dx - 0.10, dy + 1.55, zf + 1.085), (0.30, 0.22, 0.03), rot=(0, 0, 0.15))
    B.box("HOSP_Reception", "blue", (dx - 0.10, dy + 1.78, zf + 1.12), (0.26, 0.05, 0.22))
    B.box("HOSP_Reception", "chrome", (dx - 0.05, dy - 1.55, zf + 1.10), (0.09, 0.09, 0.09))
    # waiting benches (two rows facing the reception)
    _bench_west(B, "HOSP_Furniture", 107.95, 53.0, 2.8, zf, seat="fabric_teal", back="navy")
    _bench_west(B, "HOSP_Furniture", 107.95, 59.0, 2.8, zf, seat="fabric_teal", back="navy")
    potted_plant(B, "HOSP_Decor", 107.2, 50.4, zf, 1.55, "green", 3)
    potted_plant(B, "HOSP_Decor", 107.2, 61.7, zf, 1.55, "green", 4)
    B.box("HOSP_Decor", "white", (107.0, 56.0, zf + 0.62), (0.42, 0.42, 1.24))
    B.box("HOSP_Decor", "emit_blue", (107.22, 56.0, zf + 0.92), (0.02, 0.20, 0.10))
    B.tube("HOSP_Decor", "water_plain", (107.0, 56.0, zf + 1.24), (107.0, 56.0, zf + 1.62), 0.155, 0.09, sides=10)
    # hanging direction board
    B.box("HOSP_Signs", "navy", (110.0, 52.2, 3.95), (1.5, 0.06, 0.42))
    for i in range(3):
        B.box("HOSP_Signs", ["orange", "white", "teal"][i], (109.72 + i * 0.30, 52.16, 3.95), (0.20, 0.015, 0.16))
        B.tube("HOSP_Signs", "metal_dark", (109.6 + i * 0.45, 52.2, 4.16), (109.6 + i * 0.45, 52.2, 4.30), 0.012, sides=5)

    # ------------------------------------------------------------- main entrance glazing
    en = "HOSP_Entrance"
    B.box(en, "navy", (106.06, 56.0, 3.39), (0.22, 7.44, 0.16))
    for sy in (-1, 1):
        gy = 56.0 + sy * 2.26
        B.box(en, "glass_blue", (106.15, gy, 1.86), (0.035, 2.36, 2.96))
        B.box(en, "white", (106.06, gy, 1.86), (0.13, 0.075, 3.06))
        B.box(en, "white", (106.06, gy, 0.36), (0.13, 2.46, 0.09))
        B.box(en, "white", (106.06, gy, 1.95), (0.11, 2.46, 0.07))
        B.box(en, "metal_steel", (106.08, 56.0 + sy * 1.03, 1.78), (0.16, 0.11, 3.14))
        B.tube(en, "chrome", (106.24, 56.0 + sy * 0.90, 1.02), (106.24, 56.0 + sy * 0.90, 1.92), 0.028, sides=8)
    B.box(en, "darkgrey", (106.85, 56.0, 0.206), (0.95, 1.9, 0.012))

    # ------------------------------------------------------------- emergency entrance & canopy
    em = "HOSP_Emergency"
    for gy in (45.4, 47.4):
        B.box(em, "glass_blue", (106.15, gy, 1.57), (0.035, 1.92, 2.66))
    for gy in (45.4, 46.4, 47.4, 48.36):
        B.box(em, "white", (106.06, gy, 1.57), (0.13, 0.085, 2.74))
    B.box(em, "white", (106.06, 46.4, 2.94), (0.15, 4.16, 0.10))
    B.box(em, "red", (106.08, 46.4, 1.56), (0.035, 3.2, 0.24))
    B.box(em, "white", (106.05, 46.4, 1.56), (0.035, 0.62, 0.15))
    B.box(em, "white", (106.05, 46.4, 1.56), (0.035, 0.15, 0.62))
    # red header band + hindi + cross
    B.box(em, "red", (106.02, 46.4, 3.12), (0.24, 4.46, 0.38))
    _cross(B, em, "white", 105.895, 45.35, 3.12, arm=0.13, th=0.075)
    hindi_text("HINDI_HOSP_EMERGENCY", "आपातकालीन", (105.86, 47.35, 3.12), size=0.25, facing="west",
               mat="hindi_white", extrude=0.012)
    # canopy
    B.box(em, "white", (105.08, 46.4, 3.36), (1.86, 6.4, 0.14))
    B.box(em, "red", (104.14, 46.4, 3.36), (0.09, 6.42, 0.40))
    _cross(B, em, "white", 104.09, 46.4, 3.36, arm=0.14, th=0.085)
    for yy in (44.3, 48.5):
        B.box(em, "emit_cool", (105.2, yy, 3.275), (0.55, 0.55, 0.03))
    for yy in (43.5, 49.3):
        B.tube(em, "metal_dark", (106.0, yy, 4.15), (104.45, yy, 3.46), 0.035, sides=8)
    B.box(em, "road_yellow", (105.6, 46.4, 0.056), (0.95, 4.1, 0.012))

    # ------------------------------------------------------------- west facade ground windows
    ww = "HOSP_Windows"
    for (yw, w_) in ((50.4, 1.9), (62.3, 2.4), (65.6, 2.0)):
        facade_window(B, ww, x0, yw, 2.30, w_, 1.8, "west", frame="white", glass="glass_blue", bars=True,
                      transom=True, sill=True, sill_mat="concrete")

    # ------------------------------------------------------------- upper mass
    B.box("HOSP_Upper", "plaster_white", (cx, cy, (zg + z2) / 2), (36.0, 26.0, z2 - zg), tile=3.0)
    band_rect(B, "HOSP_Trim", "concrete", x0, x1, y0, y1, zg + 0.11, 0.22, out=0.10, tile=2.0)
    band_rect(B, "HOSP_Trim", "skyblue", x0, x1, y0, y1, 5.05, 0.26, out=0.06)
    band_rect(B, "HOSP_Trim", "concrete", x0, x1, y0, y1, z1, 0.24, out=0.10, tile=2.0)
    band_rect(B, "HOSP_Trim", "skyblue", x0, x1, y0, y1, 7.15, 0.16, out=0.06)
    band_rect(B, "HOSP_Trim", "red", x0, x1, y0, y1, z2 - 0.34, 0.14, out=0.05)
    band_rect(B, "HOSP_Trim", "concrete", x0, x1, y0, y1, z2 - 0.08, 0.24, out=0.14, tile=2.0)
    # central glazed stair tower
    st = "HOSP_StairGlass"
    B.box(st, "navy", (106.022, 56.0, 8.20), (0.03, 3.34, 5.66))
    for (gy, gz, gw, gh) in [(54.95, 6.2, 0.9, 0.68), (54.95, 8.15, 0.9, 0.68), (55.95, 7.2, 0.95, 0.7),
                             (56.05, 9.9, 0.95, 0.7), (57.05, 6.25, 0.9, 0.68), (57.05, 8.2, 0.9, 0.68),
                             (55.95, 10.85, 0.95, 0.6)]:
        B.box("HOSP_StairGlow", "emit_cool", (105.998, gy, gz), (0.012, gw, gh))
    B.box(st, "glass_blue", (105.965, 56.0, 8.20), (0.035, 3.30, 5.62))
    for gy in (54.33, 56.0, 57.67):
        B.box(st, "white", (105.905, gy, 8.20), (0.15, 0.12, 5.86))
    for gz in (5.45, 7.30, 9.15, 11.02):
        B.box(st, "white", (105.905, 56.0, gz), (0.15, 3.46, 0.12))
    # west facade windows
    for zc in (6.15, 9.65):
        for yw in (45.2, 49.0, 61.4, 65.2):
            facade_window(B, ww, x0, yw, zc, 2.4, 1.75, "west", frame="white", glass="glass_blue", bars=False,
                          transom=True, sill=True, sill_mat="concrete")
    # east, north & south facades
    for zc in (6.15, 9.65):
        for yw in (47.0, 55.0, 63.0):
            facade_window(B, ww, x1, yw, zc, 2.8, 1.75, "east", frame="white", glass="glass_blue", bars=False,
                          transom=True, sill=True, sill_mat="concrete")
        for xw in (112.0, 124.0, 136.0):
            facade_window(B, ww, xw, y1, zc, 2.8, 1.75, "north", frame="white", glass="glass_blue", bars=False,
                          transom=True, sill=True, sill_mat="concrete")
            facade_window(B, ww, xw, y0, zc, 2.8, 1.75, "south", frame="white", glass="glass_blue", bars=False,
                          transom=True, sill=True, sill_mat="concrete")
    # ground floor windows on other sides
    for xw in (112.0, 124.0, 136.0):
        facade_window(B, ww, xw, y1, 2.45, 2.8, 1.85, "north", frame="white", glass="glass_blue", bars=True,
                      transom=True, sill=True, sill_mat="concrete")
        facade_window(B, ww, xw, y0, 2.45, 2.8, 1.85, "south", frame="white", glass="glass_blue", bars=True,
                      transom=True, sill=True, sill_mat="concrete")
    for yw in (47.0, 55.0, 63.0):
        facade_window(B, ww, x1, yw, 2.45, 2.6, 1.85, "east", frame="white", glass="glass_blue", bars=True,
                      transom=True, sill=True, sill_mat="concrete")

    # ------------------------------------------------------------- roof
    zt = z2 + 0.18
    B.box("HOSP_Roof", "roof_concrete", (cx, cy, z2 + 0.09), (36.4, 26.4, 0.18), tile=4.0)
    parapet(B, "HOSP_Roof", x0 - 0.1, x1 + 0.1, y0 - 0.1, y1 + 0.1, zt, "plaster_white", h=0.80, t=0.18)
    # rooftop hospital name sign (west facing)
    sx = 105.86
    bilingual_sign(B, "HOSP_RoofSign", "sign_hospital", (sx, 56.0, 12.72), 17.0, 1.80, facing="west",
                   backing="white", hindi=HOSP_HI, hindi_band=0.44, hindi_size=0.30, hindi_mat="hindi_red",
                   trim="red", trim_t=0.055)
    for py in (48.8, 53.4, 58.6, 63.2):
        B.tube("HOSP_RoofSign", "metal_dark", (105.99, py, zt - 0.1), (105.99, py, 13.65), 0.085, sides=8)
    for pz in (12.1, 13.45):
        B.box("HOSP_RoofSign", "metal_dark", (105.99, 56.0, pz), (0.10, 15.2, 0.09))
    # giant rooftop red cross near the south-west corner
    cr = "HOSP_RoofCross"
    B.box(cr, "white", (106.16, 45.3, 13.25), (0.36, 3.0, 3.0))
    _cross(B, cr, "red", 105.98, 45.3, 13.25, arm=1.05, th=0.62, depth=0.07)
    for sy in (-1.15, 1.15):
        for sz in (12.0, 11.75):
            B.tube(cr, "metal_dark", (106.16, 45.3 + sy, 11.55), (106.16, 45.3 + sy, 13.0), 0.06, sides=6)
    # rooftop equipment
    rt = "HOSP_RoofTop"
    water_tank(B, rt, 137.6, 36.2, zt, "black", r=1.25, h=1.9)
    water_tank(B, rt, 133.9, 36.2, zt, "black", r=1.25, h=1.9)
    B.box(rt, "plaster_white", (128.0, 35.0, zt + 1.20), (4.4, 3.4, 2.4), tile=3.0)
    B.box(rt, "roof_concrete", (128.0, 35.0, zt + 2.48), (4.8, 3.8, 0.16), tile=3.0)
    B.box(rt, "metal_dark", (128.0, 33.26, zt + 0.95), (0.95, 0.08, 1.9))
    for r in range(2):
        for c in range(3):
            px, py = 133.6 + c * 2.1, 46.4 + r * 3.2
            for sy in (-1, 1):
                B.box(rt, "metal_dark", (px, py + sy * 0.82, zt + 0.42), (0.07, 0.07, 0.84))
            B.box(rt, "solar", (px, py, zt + 0.92), (1.88, 1.7, 0.06), rot=(0.42, 0, 0))
    for k in range(3):
        B.box(rt, "lightgrey", (117.0 + k * 2.6, 60.0, zt + 0.72), (2.2, 1.7, 1.44))
        B.cyl(rt, "metal_dark", (117.0 + k * 2.6, 60.0, zt + 1.44), 0.55, 0.14, sides=12)

    # ------------------------------------------------------------- exterior extras
    ex = "HOSP_Extras"
    for yy in (60.5, 64.0):
        for zz in (6.0, 9.5):
            ac_outdoor_unit(B, ex, x0 - 0.20, yy, zz, "west")
    for xx in (116.0, 132.0):
        ac_outdoor_unit(B, ex, xx, y1 + 0.20, 6.0, "north")
        ac_outdoor_unit(B, ex, xx, y0 - 0.20, 6.0, "south")
    for (dx_, dy_) in ((x0 + 0.05, y0 - 0.05), (x0 + 0.05, y1 + 0.05), (x1 - 0.05, y1 + 0.05), (x1 - 0.05, y0 - 0.05)):
        drain_pipe(B, ex, dx_, dy_, 0.1, z2 + 0.2, "lightgrey", 0.065)
    potted_plant(B, "HOSP_Plaza", 105.55, 51.7, 0.17, 1.5, "green", 11)
    potted_plant(B, "HOSP_Plaza", 105.55, 60.3, 0.17, 1.5, "green", 12)
    dustbin(B, "HOSP_Plaza", 105.52, 50.0, 0.18, "blue")
    dustbin(B, "HOSP_Plaza", 105.52, 61.9, 0.18, "green")

    # ------------------------------------------------------------- markers & preview lights
    add_marker("MARKER_Hospital_Entrance", (103.6, 56.0, 0.22), size=0.8, display="ARROWS")
    add_marker("MARKER_Hospital_Lobby", (108.4, 56.0, zf + 0.05), size=0.6)
    add_marker("MARKER_Hospital_Reception", (109.8, 56.0, zf + 0.05), size=0.5)
    add_marker("MARKER_Hospital_Lifts", (112.3, 56.0, zf + 0.05), size=0.5)
    add_marker("MARKER_Hospital_Emergency", (103.6, 46.4, 0.22), size=0.75, display="ARROWS")
    add_marker("MARKER_Hospital_ERDoor", (107.2, 46.4, zf + 0.05), size=0.5)
    add_marker("MARKER_Hospital_Sign", (105.7, 56.0, 12.7), size=0.6)
    add_marker("MARKER_Hospital_SignWest", (105.9, 66.6, 0.1), size=0.4)
    for i, (lx, ly) in enumerate([(108.0, 52.5), (108.0, 56.0), (108.0, 59.5), (110.4, 52.5), (110.4, 59.5),
                                   (111.9, 56.0)], start=1):
        add_marker(f"LIGHT_Hospital_{i:02d}", (lx, ly, 4.0), col_name="12_LightPositions", size=0.3, display="SPHERE")
    add_light("PL_Hospital_Lobby1", (108.6, 54.5, 4.15), energy=360, color=(0.94, 0.97, 1.0), radius=0.55)
    add_light("PL_Hospital_Lobby2", (110.4, 57.6, 4.15), energy=360, color=(0.94, 0.97, 1.0), radius=0.55)
    add_light("PL_Hospital_Emergency", (104.7, 46.4, 3.0), energy=300, color=(1.0, 0.9, 0.8), radius=0.4)
    add_light("PL_Hospital_Entrance", (103.4, 56.0, 4.2), energy=240, color=(1.0, 0.86, 0.7), radius=0.45)
