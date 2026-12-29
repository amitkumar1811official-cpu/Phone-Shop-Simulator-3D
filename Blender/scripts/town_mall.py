"""City Centre Mall — 3-storey neighbourhood mall with glass atrium, lit lobby and rooftop hoarding."""
import math
import random
from town_config import FLOOR_TOP
from town_lib import add_marker, add_light
from town_parts import (wall_with_openings, ac_outdoor_unit, water_tank, parapet, potted_plant, planter_box,
                        bollard, dustbin, hoarding, bilingual_sign, bench)
from town_furniture import sofa
from town_facade import face_box, facade_window, band_rect, drain_pipe

MALL_HI = "सिटी सेंटर मॉल"


def _lobby(B):
    ch = "MALL_Lobby"
    zf = FLOOR_TOP
    zg = 4.90
    # rear lobby wall
    B.box("MALL_LobbyWalls", "plaster_cream", (50.0, -26.5, (zf + zg) / 2), (31.2, 0.26, zg - zf), tile=3.0)
    B.box("MALL_LobbyWalls", "navy", (50.0, -26.36, zf + 0.09), (31.0, 0.05, 0.18))
    # ---- lift bank ----
    for i, lx in enumerate((43.2, 50.0, 56.8)):
        B.box(ch, "metal_steel", (lx, -26.34, zf + 1.14), (1.32, 0.07, 2.24))
        B.box(ch, "metal_dark", (lx, -26.325, zf + 1.14), (0.025, 0.045, 2.22))
        B.box(ch, "metal_dark", (lx, -26.31, zf + 2.34), (1.74, 0.14, 0.16))
        for sx in (-1, 1):
            B.box(ch, "metal_dark", (lx + sx * 0.82, -26.31, zf + 1.14), (0.14, 0.14, 2.3))
        # indicator + call panel
        B.box(ch, "black", (lx, -26.31, zf + 2.60), (0.62, 0.08, 0.20))
        B.box(ch, "emit_red" if i == 1 else "emit_green", (lx - 0.13, -26.26, zf + 2.60), (0.20, 0.02, 0.10))
        B.box(ch, "emit_orange", (lx + 0.13, -26.26, zf + 2.60), (0.10, 0.02, 0.10))
        B.box(ch, "chrome", (lx + 1.10, -26.32, zf + 1.18), (0.12, 0.05, 0.26))
    # directory board above lifts
    B.box(ch, "navy", (50.0, -26.32, 3.92), (7.6, 0.08, 1.28))
    B.panel(ch, "sign_mall", (50.0, -26.275, 4.32), 2.3, 2.3 / 9.0, "north", offset=0.0)
    for i, col in enumerate(("orange", "gold", "teal")):
        B.box(ch, col, (48.6 + i * 1.4, -26.27, 4.14), (1.15, 0.02, 0.06))
        B.box(ch, "white", (48.6 + i * 1.4, -26.27, 3.96), (1.15, 0.02, 0.04))
        B.box(ch, "white", (48.6 + i * 1.4, -26.27, 3.80), (0.8, 0.02, 0.04))
        B.box(ch, "white", (48.6 + i * 1.4, -26.27, 3.66), (0.95, 0.02, 0.04))

    # ---- info desk ----
    dx, dy = 50.0, -21.2
    B.box(ch, "wood_dark", (dx, dy, zf + 0.50), (4.4, 0.74, 1.0))
    B.box(ch, "navy", (dx, dy - 0.385, zf + 0.50), (4.2, 0.04, 0.84))
    B.box(ch, "white", (dx, dy, zf + 1.035), (4.75, 0.96, 0.075))
    B.box(ch, "gold", (dx, dy - 0.395, zf + 0.88), (4.22, 0.035, 0.05))
    B.box(ch, "gold", (dx, dy - 0.395, zf + 0.10), (4.22, 0.035, 0.07))
    # back cabinet + monitors
    B.box(ch, "wood_dark", (dx, dy + 0.62, zf + 0.44), (4.0, 0.42, 0.88))
    B.box(ch, "white", (dx, dy + 0.62, zf + 0.91), (4.1, 0.5, 0.05))
    for sx in (-1.0, 1.0):
        B.box(ch, "black", (dx + sx, dy + 0.52, zf + 1.24), (0.62, 0.05, 0.40))
        B.box(ch, "emit_screen", (dx + sx, dy + 0.49, zf + 1.24), (0.55, 0.015, 0.33))
        B.box(ch, "darkgrey", (dx + sx, dy + 0.54, zf + 1.00), (0.20, 0.16, 0.07))
        B.box(ch, "darkgrey", (dx + sx, dy + 0.42, zf + 0.95), (0.46, 0.16, 0.025))
    B.box(ch, "black", (dx - 0.35, dy - 0.12, zf + 1.10), (0.28, 0.20, 0.06))
    B.box(ch, "chrome", (dx - 0.35, dy - 0.12, zf + 1.15), (0.06, 0.06, 0.13))
    # brochure stand at desk end
    for i in range(3):
        B.box(ch, ["orange", "teal", "pink"][i], (dx + 1.95 + i * 0.02, dy - 0.30 + i * 0.18, zf + 1.14),
              (0.22, 0.15, 0.03), rot=(0.35, 0, 0.1))
    # small queue pole pair
    for sx in (-2.9, 2.9):
        B.cyl(ch, "chrome", (dx + sx, dy - 3.3, zf), 0.03, 0.92, sides=8)
        B.cyl(ch, "metal_dark", (dx + sx, dy - 3.3, zf), 0.15, 0.035, sides=10)

    # ---- seating ----
    for sx in (-1, 1):
        sxp = 50.0 + sx * 12.6
        sofa(B, ch, sxp, -22.6, zf, yaw=(math.pi / 2 if sx < 0 else -math.pi / 2), w=2.4, mat="fabric_teal")
        txp = 50.0 + sx * 10.5
        B.box(ch, "glass", (txp, -22.6, zf + 0.42), (0.55, 1.25, 0.035))
        for k in (-0.52, 0.52):
            for j in (-0.2, 0.2):
                B.cyl(ch, "chrome", (txp + j, -22.6 + k, zf), 0.02, 0.40, sides=6)
        # magazine + tissue box on coffee table
        B.box(ch, "white", (txp, -22.75, zf + 0.455), (0.26, 0.19, 0.02), rot=(0, 0, 0.2))
        B.box(ch, "red", (txp, -22.35, zf + 0.455), (0.22, 0.16, 0.02), rot=(0, 0, -0.3))

    # ---- planters & palms in corners ----
    for (px, py, sc, sd) in [(35.5, -25.3, 1.7, 1), (64.5, -25.3, 1.7, 2), (35.4, -17.4, 1.45, 3),
                              (64.6, -17.4, 1.45, 4), (46.25, -17.5, 1.2, 5), (53.75, -17.5, 1.2, 6)]:
        potted_plant(B, "MALL_Plants", px, py, zf, sc, "green", sd)

    # ---- hanging promo banners ----
    for (bx, mat, nm) in [(43.2, "poster_exchange", 1), (56.8, "poster_accessories", 2)]:
        B.box(ch, "navy", (bx, -19.4, zf + 2.72), (0.98, 0.03, 1.34))
        B.panel(ch, mat, (bx, -19.382, zf + 2.72), 0.92, 1.28, "north", offset=0.0)
        B.panel(ch, mat, (bx, -19.418, zf + 2.72), 0.92, 1.28, "south", offset=0.0)
        B.tube(ch, "chrome", (bx - 0.55, -19.4, zf + 3.44), (bx + 0.55, -19.4, zf + 3.44), 0.022, sides=6)
        for sx in (-0.45, 0.45):
            B.tube(ch, "metal_dark", (bx + sx, -19.4, zf + 3.44), (bx + sx, -19.4, zg), 0.012, sides=5)

    # ---- shop display niches behind the side windows ----
    _display_niche(B, 39.4, "fashion", seed=11)
    _display_niche(B, 60.6, "electronics", seed=23)


def _display_niche(B, xc, theme, seed=1):
    ch = "MALL_Displays"
    zf = FLOOR_TOP
    rng = random.Random(seed)
    y_back = -17.18
    # back panel & lit header
    B.box(ch, "plaster_white", (xc, y_back, zf + 1.90), (6.38, 0.08, 2.86))
    B.box(ch, "emit_warm", (xc, y_back + 0.10, zf + 3.00), (6.1, 0.28, 0.035))
    B.box(ch, "navy", (xc, y_back + 0.05, zf + 2.82), (6.38, 0.06, 0.10))
    # raised display plinth
    B.box(ch, "wood", (xc, -16.78, zf + 0.27), (6.36, 0.84, 0.54))
    B.box(ch, "white", (xc, -16.78, zf + 0.55), (6.38, 0.86, 0.035))
    top = zf + 0.567
    if theme == "fashion":
        # three mannequins in bright ethnic / western wear + stacked fabric
        palettes = [("fabric_maroon", "gold"), ("fabric_teal", "fabric_yellow"), ("fabric_teal", "orange")]
        for i, px in enumerate((xc - 1.95, xc + 0.0, xc + 1.9)):
            col, acc = palettes[i]
            B.cyl(ch, "chrome", (px, -16.78, top), 0.028, 0.86, sides=8)
            B.cyl(ch, "metal_dark", (px, -16.78, top), 0.20, 0.035, sides=12)
            # skirt / dhoti-style draped column
            B.tube(ch, col, (px, -16.78, top + 0.62), (px, -16.78, top + 1.40), 0.24, 0.17, sides=10)
            B.box(ch, col, (px, -16.78, top + 1.42), (0.42, 0.26, 0.46), rot=(0, 0, 0.08))
            B.box(ch, acc, (px, -16.92, top + 1.34), (0.30, 0.035, 0.62), rot=(0, 0.10, 0)) if i != 1 else None
            if i == 1:
                B.box(ch, "fabric_yellow", (px, -16.93, top + 1.36), (0.28, 0.035, 0.56))
            for sx in (-1, 1):
                B.box(ch, col, (px + sx * 0.27, -16.78, top + 1.40), (0.11, 0.16, 0.46))
            B.cyl(ch, "skin", (px, -16.78, top + 1.75), 0.05, 0.10, sides=8)
            B.sphere(ch, "skin", (px, -16.78, top + 1.87), (0.115, 0.105, 0.135), segs=8, rings=5)
            B.sphere(ch, "black", (px, -16.80, top + 1.93), (0.125, 0.115, 0.09), segs=8, rings=4)
        # folded stacks + shoe boxes
        for i in range(3):
            B.box(ch, ["fabric_maroon", "fabric_teal", "pink"][i], (xc - 0.9 + i * 0.85, -16.55, top + 0.06),
                  (0.62, 0.34, 0.10))
            B.box(ch, ["gold", "fabric_yellow", "cream"][i], (xc - 0.9 + i * 0.85, -16.55, top + 0.15),
                  (0.58, 0.32, 0.07))
    else:
        # electronics display: TVs, fridge, washing machine, phone boxes
        for i, px in enumerate((xc - 1.9, xc - 0.35, xc + 1.75)):
            w = 1.25 if i < 2 else 1.05
            zb = top + (0.62 if i == 0 else 0.58)
            B.box(ch, "black", (px, -16.78, zb + 0.42), (w, 0.06, w * 0.60))
            B.box(ch, "emit_screen", (px, -16.74, zb + 0.42), (w - 0.10, 0.015, w * 0.52))
            B.box(ch, "darkgrey", (px, -16.78, zb + 0.03), (0.42, 0.26, 0.06))
            B.box(ch, "darkgrey", (px, -16.78, zb - 0.14), (0.16, 0.12, 0.30))
        # fridge at far left of right niche
        B.box(ch, "lightgrey", (xc + 0.6, -16.95, top + 0.78), (0.58, 0.52, 1.46))
        B.box(ch, "chrome", (xc + 0.82, -16.67, top + 1.0), (0.04, 0.05, 0.42))
        # speaker + stacked phone boxes
        B.box(ch, "black", (xc - 2.82, -16.80, top + 0.52), (0.30, 0.30, 0.94))
        for i in range(3):
            B.box(ch, ["orange", "blue", "teal"][i], (xc - 1.0 + i * 0.28, -16.60, top + 0.28 + i * 0.03),
                  (0.24, 0.18, 0.30))
    # side dividers
    for sx in (-1, 1):
        B.box(ch, "navy", (xc + sx * 3.16, -16.66, zf + 1.90), (0.10, 1.0, 2.8))


def build_mall(B):
    x0, x1, y0, y1 = 34.0, 66.0, -52.0, -16.0
    zf = FLOOR_TOP
    zg = 4.90
    z_s = 12.70
    cx, yc = 50.0, -34.0
    t = 0.30
    rng = random.Random(404)

    # ------------------------------------------------------------------ base, plaza
    B.box("MALL_Base", "concrete", (cx, yc, 0.09), (33.2, 37.0, 0.18), tile=3.0)
    B.box("MALL_Plaza", "tile_terrace", (cx, -12.90, 0.085), (24.4, 5.8, 0.17), tile=2.0)
    B.box("MALL_Plaza", "concrete", (cx, -12.90, 0.078), (25.0, 6.2, 0.156), tile=3.0)
    for sx in (-1, 1):
        B.box("MALL_Plaza", "concrete", (cx + sx * 12.5, -12.90, 0.12), (0.30, 6.0, 0.24))
    # plinth skirting along facade outside openings
    for (px, pw) in ((35.1, 2.2), (43.9, 2.6), (56.1, 2.6), (64.9, 2.2)):
        face_box(B, "MALL_GF_Trim", "concrete_dark", px, y1, zf + 0.17, pw, 0.34, "north", depth=0.16, out=0.09)

    # ------------------------------------------------------------------ ground floor shell
    gf = "MALL_GF"
    B.box(gf, "plaster_cream", (x0 + t / 2, yc, (zf + zg) / 2), (t, 36.0, zg - zf), tile=3.0)
    B.box(gf, "plaster_cream", (x1 - t / 2, yc, (zf + zg) / 2), (t, 36.0, zg - zf), tile=3.0)
    B.box(gf, "plaster_cream", (cx, y0 + t / 2, (zf + zg) / 2), (32.0, t, zg - zf), tile=3.0)
    front_openings = [(36.2, 42.6, zf + 0.50, zf + 3.30),
                      (45.2, 54.8, zf, zf + 3.50),
                      (57.4, 63.8, zf + 0.50, zf + 3.30)]
    wall_with_openings(B, gf, "plaster_cream", "x", y1 - t / 2, x0, x1, zf, zg, t, front_openings)
    # floor + ceiling slab
    B.box("MALL_Floor", "tile_shop_grey", (cx, -21.3, 0.19), (31.2, 10.2, 0.02), tile=2.4)
    B.box("MALL_Floor", "tile_shop_cream", (cx, -21.6, 0.197), (6.6, 8.2, 0.008), tile=2.0)
    B.box("MALL_Floor", "darkgrey", (cx, -16.85, 0.198), (4.4, 0.95, 0.008))
    B.box("MALL_Ceiling", "plaster_white", (cx, yc, zg + 0.09), (32.0, 36.0, 0.18), tile=3.0)
    # ceiling light panels (12)
    for ly in (-18.8, -21.6, -24.4):
        for lx in (39.4, 45.4, 54.6, 60.6):
            B.box("MALL_LobbyLights", "emit_cool", (lx, ly, zg - 0.012), (1.55, 0.6, 0.024))
        B.box("MALL_LobbyLights", "metal_dark", (50.0, -21.6, zg - 0.006), (0.5, 5.2, 0.02))
    for k in range(4):
        B.box("MALL_LobbyLights", "emit_cool", (50.0, -19.4 - k * 1.45, zg - 0.012), (0.42, 0.42, 0.024))

    # ------------------------------------------------------------------ stone cladding, fascia, entrance
    for (px, pw, pmat) in ((35.1, 2.2, "stone_cladding"), (43.9, 2.6, "stone_cladding"),
                            (56.1, 2.6, "stone_cladding"), (64.9, 2.2, "stone_cladding")):
        face_box(B, "MALL_GF_Trim", pmat, px, y1, 2.27, pw, 4.14, "north", depth=0.14, out=0.07, tile=2.0)
    for sx in (-1, 1):
        face_box(B, "MALL_GF_Trim", "teal", 50.0 + sx * 6.1, y1, 2.27, 0.52, 4.14, "north", depth=0.20, out=0.10)
        face_box(B, "MALL_GF_Trim", "gold", 50.0 + sx * 6.1, y1, 4.16, 0.62, 0.07, "north", depth=0.24, out=0.12)
    # fascia band across the front
    face_box(B, "MALL_Fascia", "navy", cx, y1, 4.62, 32.36, 0.56, "north", depth=0.42, out=0.10)
    B.box("MALL_Fascia", "gold", (cx, -15.682, 4.905), (32.4, 0.03, 0.045))
    B.box("MALL_Fascia", "gold", (cx, -15.682, 4.335), (32.4, 0.03, 0.045))
    for k in range(13):
        B.box("MALL_Fascia", "emit_warm", (36.4 + k * 2.26, -15.70, 4.38), (0.16, 0.045, 0.035))
    # main entrance sign on the fascia
    bilingual_sign(B, "MALL_Signs", "sign_mall", (cx, -15.665, 4.63), 9.0, 1.0, facing="north",
                   backing="navy", hindi=MALL_HI, hindi_band=0.30, hindi_size=0.235,
                   hindi_mat="hindi_gold", trim="gold", trim_t=0.045)

    # entrance glass & open doorway
    for sx in (-1, 1):
        gx = 50.0 + sx * 3.25
        B.box("MALL_Entrance", "glass_blue", (gx, -16.15, 1.85), (2.78, 0.035, 3.02))
        B.box("MALL_Entrance", "white", (gx, -16.06, 1.85), (0.075, 0.13, 3.12))
        B.box("MALL_Entrance", "white", (gx, -16.06, 0.36), (2.9, 0.13, 0.09))
        B.box("MALL_Entrance", "white", (gx, -16.06, 1.92), (2.9, 0.11, 0.07))
        B.box("MALL_Entrance", "metal_steel", (50.0 + sx * 1.86, -16.08, 1.80), (0.11, 0.16, 3.18))
        B.tube("MALL_Entrance", "chrome", (50.0 + sx * 1.68, -16.22, 1.02), (50.0 + sx * 1.68, -16.22, 1.92), 0.028, sides=8)
    B.box("MALL_Entrance", "navy", (50.0, -16.08, 3.44), (9.72, 0.22, 0.16))
    B.box("MALL_Entrance", "emit_warm", (50.0, -16.09, 3.33), (3.6, 0.08, 0.025))
    # side-window glass & frames
    for xcen in (39.4, 60.6):
        B.box("MALL_ShopGlass", "glass", (xcen, -16.15, 2.1), (6.32, 0.035, 2.72))
        for sx in (-1, 1):
            B.box("MALL_ShopGlass", "navy", (xcen + sx * 3.2, -16.05, 2.1), (0.12, 0.16, 2.86))
        for sx in (-1, 0, 1):
            B.box("MALL_ShopGlass", "navy", (xcen + sx * 1.6, -16.05, 2.1), (0.085, 0.15, 2.74))
        for zz in (0.70, 3.50):
            B.box("MALL_ShopGlass", "navy", (xcen, -16.05, zz), (6.56, 0.17, 0.12))
        B.box("MALL_ShopGlass", "navy", (xcen, -16.05, 2.30), (6.36, 0.12, 0.06))
        # gold lettering strip on glass transom
        B.box("MALL_Signs", "gold", (xcen, -16.00, 3.23), (2.6, 0.025, 0.12))

    # ------------------------------------------------------------------ upper mass & facade
    B.box("MALL_Upper", "plaster_sand", (cx, yc, (5.08 + z_s) / 2), (32.0, 36.0, z_s - 5.08), tile=3.0)
    band_rect(B, "MALL_Trim", "concrete", x0, x1, y0, y1, 4.99, 0.22, out=0.14, tile=2.0)
    band_rect(B, "MALL_Trim", "white", x0, x1, y0, y1, 8.87, 0.16, out=0.06)
    band_rect(B, "MALL_Trim", "concrete", x0, x1, y0, y1, 12.62, 0.20, out=0.18, tile=2.0)
    # corner pilasters
    for sx in (-1, 1):
        face_box(B, "MALL_Facade", "white", cx + sx * 15.72, y1, 8.86, 0.56, 7.6, "north", depth=0.20, out=0.10)
    # orange feature fins flanking the atrium
    for sx in (-1, 1):
        face_box(B, "MALL_Facade", "orange", 50.0 + sx * 6.28, y1, 8.90, 0.40, 7.5, "north", depth=0.42, out=0.20)
        face_box(B, "MALL_Facade", "gold", 50.0 + sx * 6.28, y1, 12.60, 0.52, 0.16, "north", depth=0.46, out=0.22)
    # wing windows
    for zc in (7.06, 10.86):
        for xw in (39.0, 61.0):
            facade_window(B, "MALL_Windows", xw, y1, zc, 5.4, 1.92, "north", frame="white", glass="glass_blue",
                          bars=False, transom=True, sill=True, sill_mat="concrete")
    # east & west facades
    for zc in (7.06, 10.86):
        for yw in (-23.5, -34.0, -44.5):
            facade_window(B, "MALL_Windows", x0, yw, zc, 5.4, 1.92, "west", frame="white", glass="glass_blue",
                          bars=False, transom=True, sill=True, sill_mat="concrete")
            facade_window(B, "MALL_Windows", x1, yw, zc, 5.4, 1.92, "east", frame="white", glass="glass_blue",
                          bars=False, transom=True, sill=True, sill_mat="concrete")
    # rear service side
    for zc in (7.06, 10.86):
        for xw in (42.0, 58.0):
            facade_window(B, "MALL_Windows", xw, y0, zc, 4.0, 1.6, "south", frame="white", glass="glass_dark",
                          bars=True, transom=True, sill=True, sill_mat="concrete")
    B.box("MALL_Rear", "metal_dark", (50.0, y0 - 0.02, zf + 1.35), (2.4, 0.10, 2.7))
    B.box("MALL_Rear", "shutter", (50.0, y0 - 0.07, zf + 1.35), (2.1, 0.06, 2.6), tile=1.0)
    B.box("MALL_Rear", "yellow", (50.0, y0 - 0.11, zf + 0.18), (2.5, 0.08, 0.36))
    for sx in (-1, 1):
        B.box("MALL_Rear", "black", (50.0 + sx * 0.55, y0 - 0.115, zf + 0.18), (0.28, 0.03, 0.36), rot=(0, 0.5, 0))

    # ------------------------------------------------------------------ glass atrium
    at = "MALL_Atrium"
    B.box(at, "navy", (cx, -15.982, 8.88), (10.62, 0.035, 7.52))
    lit_cols, lit_rows = (45.55, 47.35, 49.15, 50.85, 52.65, 54.45), (5.85, 7.25, 8.65, 10.05, 11.45)
    for ri, lz in enumerate(lit_rows):
        for ci, lx in enumerate(lit_cols):
            if (ri * 3 + ci * 5 + 1) % 4 == 0 or (ri + ci) % 5 == 1:
                mat = "emit_warm" if (ri + ci) % 3 else "emit_cool"
                B.box("MALL_AtriumGlow", mat, (lx, -15.958, lz - 0.10), (1.05, 0.012, 0.78))
    B.box(at, "glass_blue", (cx, -15.925, 8.88), (10.3, 0.035, 7.22))
    for i in range(7):
        gx = 44.5 + i * 11.0 / 6
        B.box(at, "white", (gx, -15.895, 8.88), (0.14, 0.15, 7.5))
    for i in range(5):
        gz = 5.22 + i * 7.32 / 4
        B.box(at, "white", (cx, -15.895, gz), (11.1, 0.15, 0.12))
    for sx in (-1, 1):
        B.box(at, "white", (50.0 + sx * 5.72, -15.90, 8.95), (0.56, 0.46, 7.7))
        B.box("MALL_AtriumGlow", "emit_warm", (50.0 + sx * 5.72, -15.655, 5.42), (0.34, 0.04, 0.16))
    # atrium base ledge over the entrance
    face_box(B, "MALL_Atrium", "white", cx, y1, 5.22, 11.9, 0.26, "north", depth=0.62, out=0.26)
    B.box("MALL_Atrium", "gold", (cx, -15.70, 5.11), (11.9, 0.05, 0.05))

    # ------------------------------------------------------------------ roof
    B.box("MALL_Roof", "roof_concrete", (cx, yc, z_s + 0.08), (32.5, 36.5, 0.16), tile=4.0)
    parapet(B, "MALL_Roof", x0 - 0.1, x1 + 0.1, y0 - 0.1, y1 + 0.1, z_s + 0.16, "plaster_sand", h=0.72, t=0.18)
    zr = z_s + 0.16
    # rooftop hoarding
    hoarding(B, "MALL_Hoarding", (cx, -20.2, zr), 10.0, 5.0, "north", "sign_mall_hoarding", pole_h=0.0, poles=3,
             frame="metal_dark", clearance=1.25, support="roof", backing="navy")
    add_marker("MARKER_MallHoarding", (cx, -20.2, zr + 4.45), size=0.6)
    # water tanks, chillers, machine room, solar
    water_tank(B, "MALL_RoofTop", 37.8, -46.6, zr, "black", r=1.15, h=1.8)
    water_tank(B, "MALL_RoofTop", 41.0, -46.6, zr, "black", r=1.15, h=1.8)
    for bx in (59.2, 62.4):
        B.box("MALL_RoofTop", "lightgrey", (bx, -45.6, zr + 0.85), (2.7, 2.2, 1.7))
        for k in range(5):
            B.box("MALL_RoofTop", "darkgrey", (bx - 1.0 + k * 0.5, -44.48, zr + 0.9), (0.30, 0.06, 1.15))
        B.cyl("MALL_RoofTop", "metal_dark", (bx, -45.6, zr + 1.70), 0.62, 0.16, sides=12)
    B.box("MALL_RoofTop", "plaster_cream", (50.0, -41.5, zr + 1.35), (4.6, 3.6, 2.7), tile=3.0)
    B.box("MALL_RoofTop", "roof_concrete", (50.0, -41.5, zr + 2.78), (5.0, 4.0, 0.16), tile=3.0)
    B.box("MALL_RoofTop", "metal_dark", (50.0, -39.68, zr + 1.05), (0.95, 0.08, 2.1))
    B.box("MALL_RoofTop", "chrome", (50.28, -39.62, zr + 1.05), (0.05, 0.05, 0.18))
    for r in range(2):
        for c in range(4):
            px, py = 56.4 + c * 2.15, -35.2 + r * 3.4
            for sy in (-1, 1):
                B.box("MALL_RoofTop", "metal_dark", (px, py + sy * 0.85, zr + 0.42), (0.08, 0.08, 0.84))
            B.box("MALL_RoofTop", "solar", (px, py, zr + 0.92), (1.9, 1.75, 0.06), rot=(0.42, 0, 0))
            B.box("MALL_RoofTop", "metal_steel", (px, py - 0.86, zr + 0.70), (1.95, 0.06, 0.07))
    # roof parapet railing accents / vents
    for k in range(3):
        B.cyl("MALL_RoofTop", "metal_steel", (45.0 + k * 2.6, -49.0, zr), 0.22, 0.95, sides=10)
        B.cyl("MALL_RoofTop", "metal_dark", (45.0 + k * 2.6, -49.0, zr + 0.98), 0.32, 0.09, sides=10)

    # ------------------------------------------------------------------ exterior dressing
    for (ay, az) in [(-21.0, 7.3), (-30.0, 7.3), (-40.0, 7.3), (-47.0, 10.9), (-27.0, 10.9)]:
        ac_outdoor_unit(B, "MALL_Extras", x0 - 0.20, ay, az, "west")
        ac_outdoor_unit(B, "MALL_Extras", x1 + 0.20, ay, az, "east")
    for sx in (-1, 1):
        for ay in (-18.6, -51.4):
            drain_pipe(B, "MALL_Extras", x0 + sx * 0.05, ay, 0.1, z_s + 0.2, "lightgrey", 0.065)
    # plaza flag poles
    for i, fx in enumerate((40.2, 41.6, 43.0)):
        fy = -11.1
        z0 = 0.17
        B.tube("MALL_Flags", "chrome", (fx, fy, z0), (fx, fy, z0 + 7.6), 0.055, sides=8)
        B.cyl("MALL_Flags", "concrete", (fx, fy, z0), 0.18, 0.22, sides=10)
        for j, (col, zz) in enumerate((("orange", 7.05), ("white", 6.62), ("green", 6.19))):
            B.box("MALL_Flags", col, (fx + 0.86, fy, z0 + zz), (1.62, 0.035, 0.42), rot=(0, -0.04, 0))
        B.cyl("MALL_Flags", "navy", (fx + 0.86, fy - 0.025, z0 + 6.62), 0.105, 0.012, sides=12, axis="y") if False else None
        B.box("MALL_Flags", "navy", (fx + 0.86, fy - 0.024, z0 + 6.62), (0.16, 0.012, 0.16))
    # planters, bollards, bins, small trees along plaza
    planter_box(B, "MALL_PlazaGreen", 38.8, 43.0, -15.42, -14.62, z=0.17, h=0.52, mat="concrete", seed=5)
    planter_box(B, "MALL_PlazaGreen", 57.0, 61.2, -15.42, -14.62, z=0.17, h=0.52, mat="concrete", seed=9)
    for k in range(6):
        bollard(B, "MALL_Plaza", 40.4 + k * 3.84, -10.35, 0.17, "black")
    dustbin(B, "MALL_Plaza", 44.7, -10.7, 0.17, "green")
    dustbin(B, "MALL_Plaza", 55.3, -10.7, 0.17, "blue")
    bench(B, "MALL_Plaza", 41.0, -13.1, yaw=math.pi, length=2.1, z=0.17, mat="wood")
    bench(B, "MALL_Plaza", 59.0, -13.1, yaw=math.pi, length=2.1, z=0.17, mat="wood")

    # ------------------------------------------------------------------ lobby interior
    _lobby(B)

    # ------------------------------------------------------------------ markers & preview lights
    add_marker("MARKER_Mall_Entrance", (50.0, -13.6, 0.22), size=0.85, display="ARROWS")
    add_marker("MARKER_MallLobby", (50.0, -19.2, zf + 0.05), size=0.65)
    add_marker("MARKER_MallInfoDesk", (50.0, -22.4, zf + 0.05), size=0.5)
    add_marker("MARKER_MallLifts", (50.0, -24.9, zf + 0.05), size=0.55)
    add_marker("MARKER_MallFoodCourt", (40.0, -23.5, zf + 0.05), size=0.5)
    add_marker("MARKER_MallShopLeft", (39.4, -17.6, zf + 0.05), size=0.45)
    add_marker("MARKER_MallShopRight", (60.6, -17.6, zf + 0.05), size=0.45)
    add_marker("MARKER_MallSign", (50.0, -15.6, 4.63), size=0.5)
    add_marker("MARKER_MallLift1", (43.2, -25.8, zf + 0.05), size=0.4)
    add_marker("MARKER_MallLift2", (50.0, -25.8, zf + 0.05), size=0.4)
    add_marker("MARKER_MallLift3", (56.8, -25.8, zf + 0.05), size=0.4)
    for i, (lx, ly) in enumerate([(43.0, -19.6), (57.0, -19.6), (43.0, -23.8), (57.0, -23.8),
                                   (50.0, -18.0), (50.0, -24.5)], start=1):
        add_marker(f"LIGHT_Mall_{i:02d}", (lx, ly, zg - 0.25), col_name="12_LightPositions", size=0.32, display="SPHERE")
    add_light("PL_Mall_Lobby1", (43.0, -20.5, 4.35), energy=420, color=(0.95, 0.97, 1.0), radius=0.6)
    add_light("PL_Mall_Lobby2", (57.0, -20.5, 4.35), energy=420, color=(0.95, 0.97, 1.0), radius=0.6)
    add_light("PL_Mall_LobbyCent", (50.0, -21.5, 4.35), energy=360, color=(1.0, 0.94, 0.86), radius=0.6)
    add_light("PL_Mall_Entrance", (50.0, -13.2, 4.9), energy=260, color=(1.0, 0.86, 0.68), radius=0.45)
