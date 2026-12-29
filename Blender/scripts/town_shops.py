"""Row shops: ground-floor shopfronts with shallow detailed interiors + 1-2 storey upper floors."""
import math
import random
from town_config import FLOOR_TOP, SIDEWALK_TOP
from town_lib import add_marker, add_light
from town_parts import (wall_with_openings, window_x, ac_outdoor_unit, water_tank, parapet, potted_plant,
                        dustbin, awning, cardboard_box, crate)
from town_furniture import shelf_unit, office_chair
from town_facade import (face_box, facade_window, sign_box, band_rect, balcony_south, drain_pipe,
                         railing_straight, FACE_NORMALS)

PALETTES = {
    "chai": ["orange", "yellow", "red", "cream", "brown", "emit_warm"],
    "kirana": ["red", "yellow", "green", "orange", "blue", "teal", "cream", "maroon", "white"],
    "saree": ["maroon", "purple", "teal", "gold", "pink", "brightred", "blue", "orange", "cream"],
    "medical": ["white", "green", "teal", "lightblue", "white", "red"],
    "repair": ["navy", "black", "darkgrey", "orange", "blue", "white", "emit_screen"],
    "salon": ["pink", "purple", "white", "gold", "skyblue", "lightblue", "teal"],
    "sweets": ["orange", "saffron", "cream", "yellow", "brown", "pink", "white"],
    "sweets2": ["orange", "saffron", "cream", "yellow", "brown", "pink", "white"],
    "dhaba": ["red", "orange", "yellow", "green", "brown", "cream"],
    "autospares": ["darkgrey", "steel", "orange", "red", "blue", "black", "white"],
    "furniture": ["wood", "wood_light", "wood_dark", "fabric_teal", "fabric_maroon", "cream"],
    "cyber": ["black", "darkgrey", "emit_screen", "lightgrey", "white", "blue"],
    "general": ["green", "white", "red", "yellow", "orange", "teal", "cream", "blue"],
    "electronics": ["navy", "black", "lightgrey", "orange", "emit_screen", "white", "blue"],
    "boutique": ["pink", "purple", "gold", "teal", "maroon", "cream", "orange"],
    "tiffin": ["orange", "steel", "red", "yellow", "cream", "green"],
    "supermarket": ["red", "yellow", "green", "blue", "orange", "white", "teal", "maroon"],
}

SHELF_CFG = {
    "chai": ("wood_dark", "maroon", "wood_dark"),
    "kirana": ("wood_light", "green", "wood_dark"),
    "saree": ("wood_dark", "maroon", "gold"),
    "medical": ("white", "plaster_white", "green"),
    "repair": ("metal_steel", "navy", "orange"),
    "salon": ("white", "plaster_pink", "gold"),
    "sweets": ("wood_dark", "maroon", "gold"),
    "sweets2": ("wood_dark", "maroon", "gold"),
    "autospares": ("metal_steel", "darkgrey", "orange"),
    "general": ("wood_light", "teal", "wood_dark"),
    "electronics": ("metal_steel", "navy", "orange"),
    "boutique": ("wood_dark", "plaster_pink", "gold"),
    "tiffin": ("metal_steel", "green", "wood_dark"),
    "supermarket": ("metal_steel", "navy", "orange"),
}


def _y(front_y, dirv, v):
    return front_y + dirv * v


def _shelf_fill(B, chunk, kind, u0, u1, front_y, dirv, zf, shelf_h=2.28, levels=4, seed=0):
    rng = random.Random(seed)
    pal = PALETTES.get(kind, PALETTES["kirana"])
    y = _y(front_y, dirv, 2.01)
    usable0, usable1 = u0 + 0.82, u1 - 0.82
    L = usable1 - usable0
    if L < 1.0:
        return
    n = max(4, int(L / 0.36))
    for lv in range(1, levels + 1):
        zz = zf + 0.02 + 0.12 + lv * (shelf_h - 0.18) / (levels + 1) + 0.025
        for i in range(n):
            if rng.random() < 0.14:
                continue
            cx = usable0 + (i + 0.5) * L / n + rng.uniform(-0.03, 0.03)
            w = rng.uniform(0.21, 0.30)
            h = rng.choice([0.18, 0.22, 0.25, 0.27])
            if kind in ("saree", "boutique"):
                col1, col2 = rng.choice(pal), rng.choice(pal)
                B.box(chunk, col1, (cx, y, zz + 0.065), (w + 0.04, 0.20, 0.13))
                B.box(chunk, col2, (cx, y, zz + 0.19), (w, 0.17, 0.11))
            elif kind == "medical":
                B.box(chunk, rng.choice(pal), (cx, y, zz + 0.10), (w * 0.78, 0.11, 0.20))
                B.box(chunk, "white", (cx, y - dirv * 0.06, zz + 0.10), (w * 0.55, 0.012, 0.10))
            elif kind in ("chai", "sweets", "sweets2"):
                B.cyl(chunk, rng.choice(pal), (cx, y, zz), 0.085, h, sides=8)
                B.cyl(chunk, "metal_steel", (cx, y, zz + h), 0.093, 0.03, sides=8)
            elif kind == "repair":
                if rng.random() < 0.45:
                    B.box(chunk, rng.choice(["black", "navy", "white"]), (cx, y, zz + 0.08), (0.15, 0.04, 0.28))
                    B.box(chunk, "emit_screen", (cx, y - dirv * 0.025, zz + 0.085), (0.115, 0.012, 0.22))
                else:
                    B.box(chunk, rng.choice(pal), (cx, y, zz + h / 2), (w, 0.15, h))
            else:
                col = rng.choice(pal)
                B.box(chunk, col, (cx, y, zz + h / 2), (w, 0.15, h))
                B.box(chunk, rng.choice(["white", "cream", "yellow"]), (cx, y - dirv * 0.082, zz + h * 0.55),
                      (w * 0.62, 0.012, h * 0.30))


def _counter(B, cx, cy, zf, w, accent="wood_dark", top="concrete", body="wood_light", chunk="X"):
    B.box(chunk, body, (cx, cy, zf + 0.47), (w, 0.52, 0.94))
    B.box(chunk, top, (cx, cy, zf + 0.975), (w + 0.08, 0.60, 0.065))
    B.box(chunk, "black", (cx, cy, zf + 0.04), (w - 0.06, 0.46, 0.08))
    B.box(chunk, accent, (cx, cy - 0.265, zf + 0.52), (w - 0.14, 0.03, 0.62))


def _shop_interior(B, chunk, spec, u0, u1, front_y, dirv, zf, ground_h, seed):
    kind = spec.get("kind", "kirana")
    accent = spec.get("accent", "wood_dark")
    rng = random.Random(seed * 113 + 7)
    cx = (u0 + u1) / 2
    w = u1 - u0
    v1 = 2.66

    # floor, back wall, side walls, ceiling panel & LED strip
    B.box(chunk, "tile_shop_cream", (cx, _y(front_y, dirv, 1.45), zf + 0.012), (w - 0.26, 2.36, 0.024), tile=2.2)
    B.box(chunk, "plaster_cream", (cx, _y(front_y, dirv, v1 + 0.07), zf + ground_h / 2 - 0.02),
          (w - 0.16, 0.14, ground_h - 0.04))
    for sx in (-1, 1):
        B.box(chunk, "plaster_cream", (cx + sx * (w / 2 - 0.08), _y(front_y, dirv, 1.45), zf + ground_h / 2 - 0.02),
              (0.14, 2.34, ground_h - 0.04))
    B.box(chunk, "plaster_white", (cx, _y(front_y, dirv, 1.42), zf + ground_h - 0.045), (w - 0.34, 2.28, 0.03))
    B.box(chunk, "emit_warm" if kind in ("chai", "sweets", "sweets2", "dhaba", "tiffin", "saree", "boutique") else "emit_cool",
          (cx, _y(front_y, dirv, 1.25), zf + ground_h - 0.08), (min(3.4, w - 1.5), 0.14, 0.03))
    # accent back-wall dado strip
    B.box(chunk, accent, (cx, _y(front_y, dirv, v1 - 0.012), zf + 2.42), (w - 0.34, 0.03, 0.16))

    # -------- shelf unit on back wall (unless custom shop) --------
    shelf_h = 2.28
    if kind not in ("cyber", "dhaba", "furniture"):
        mat_s, back_s, acc_s = SHELF_CFG.get(kind, ("wood_light", "green", "wood_dark"))
        sw = max(1.6, w - 0.95)
        shelf_unit(B, chunk, cx, _y(front_y, dirv, 2.28), zf + 0.02, yaw=(0.0 if dirv > 0 else math.pi),
                   w=sw, d=0.40, h=shelf_h, levels=4, mat=mat_s, back_mat=back_s, accent=acc_s,
                   led=(kind not in ("medical", "autospares")))
        _shelf_fill(B, chunk, kind, u0, u1, front_y, dirv, zf, shelf_h, 4, seed)

    # -------- common shop counter --------
    has_counter = kind not in ("dhaba", "cyber", "furniture", "autospares", "salon")
    if has_counter:
        cw = min(w - 1.3, max(2.4, w - 2.8))
        ccy = _y(front_y, dirv, 1.48)
        _counter(B, cx, ccy, zf, cw, accent=accent, body="wood_dark" if kind not in ("medical", "salon") else "white",
                 top="glass" if kind in ("sweets", "sweets2", "saree", "medical", "boutique") else "concrete", chunk=chunk)

    # -------- per-kind dressing --------
    cy = lambda v: _y(front_y, dirv, v)
    if kind == "chai":
        # steel tea kettle + glasses + snack jars on the counter
        B.cyl(chunk, "metal_steel", (cx - 0.45, cy(1.48), zf + 1.01), 0.17, 0.32, sides=12)
        B.cyl(chunk, "metal_steel", (cx - 0.45, cy(1.48), zf + 1.33), 0.10, 0.08, sides=10)
        B.tube(chunk, "chrome", (cx - 0.27, cy(1.48), zf + 1.18), (cx - 0.17, cy(1.48), zf + 1.24), 0.028, sides=8)
        B.box(chunk, "black", (cx - 0.45, cy(1.48), zf + 1.02), (0.05, 0.16, 0.20))
        for i in range(4):
            B.cyl(chunk, "glass", (cx + 0.10 + i * 0.15, cy(1.48) + 0.06, zf + 1.01), 0.045, 0.10, sides=8)
        for i, col in enumerate(["cream", "yellow", "brown", "orange"]):
            B.cyl(chunk, col, (cx + 0.95, cy(1.48) - 0.10 + i * 0.065, zf + 1.01), 0.06, 0.24, sides=8)
            B.cyl(chunk, "metal_steel", (cx + 0.95, cy(1.48) - 0.10 + i * 0.065, zf + 1.25), 0.065, 0.03, sides=8)
        B.box(chunk, "orange", (cx - 1.15, cy(1.75), zf + 1.14), (0.55, 0.28, 0.26))
        B.box(chunk, "cream", (cx - 1.15, cy(1.75), zf + 1.28), (0.58, 0.30, 0.03))
        # snack tray + small menu board
        B.box(chunk, "metal_steel", (cx + 0.20, cy(1.66), zf + 1.02), (0.75, 0.34, 0.04))
        for i in range(3):
            B.box(chunk, ["orange", "yellow", "brown"][i], (cx - 0.03 + i * 0.24, cy(1.66), zf + 1.085), (0.20, 0.26, 0.09))
        B.box(chunk, "navy", (cx + 1.2, cy(1.27), zf + 2.10), (0.80, 0.05, 0.62))
        B.panel(chunk, "poster_emi", (cx + 1.2, cy(1.24) - dirv * 0.035, zf + 2.10), 0.56, 0.52, "south" if dirv > 0 else "north", offset=0.0)
        # stacked crates near front
        for i in range(2):
            crate(B, chunk, u0 + 1.0, cy(0.95), zf + i * 0.34, w=0.62, d=0.44, h=0.32, mat="red" if i == 0 else "yellow")

    elif kind in ("sweets", "sweets2"):
        # glass display trays of mithai on counter
        for i in range(5):
            tx = cx - 1.1 + i * 0.55
            B.box(chunk, "metal_steel", (tx, cy(1.48), zf + 1.02), (0.48, 0.42, 0.045))
            col = ["orange", "saffron", "cream", "brown", "yellow", "pink"][i % 6]
            if i % 2 == 0:
                for r in range(2):
                    for c in range(3):
                        B.cyl(chunk, col, (tx - 0.14 + c * 0.14, cy(1.48) - 0.09 + r * 0.18, zf + 1.045), 0.055, 0.05, sides=8)
            else:
                for r in range(2):
                    for c in range(3):
                        B.box(chunk, col, (tx - 0.14 + c * 0.14, cy(1.48) - 0.09 + r * 0.18, zf + 1.075), (0.11, 0.13, 0.065))
        # glass hood over sweets
        B.box(chunk, "glass", (cx, cy(1.48), zf + 1.46), (min(w - 2.3, 4.2), 0.46, 0.028))
        for sx in (-1, 1):
            B.box(chunk, "glass", (cx + sx * min(w - 2.3, 4.2) / 2, cy(1.48), zf + 1.24), (0.025, 0.44, 0.44))
        B.box(chunk, "glass", (cx, cy(1.48) - 0.22, zf + 1.24), (min(w - 2.3, 4.2), 0.022, 0.44))
        # steel milk can + tray stack on far side
        B.cyl(chunk, "metal_steel", (cx - w / 2 + 1.05, cy(1.42), zf + 0.02), 0.20, 0.46, sides=12)
        B.cyl(chunk, "metal_steel", (cx - w / 2 + 1.05, cy(1.42), zf + 0.48), 0.13, 0.24, sides=12)
        B.box(chunk, "gold", (cx + w / 2 - 1.0, cy(1.48), zf + 1.10), (0.44, 0.34, 0.28))
        B.panel(chunk, "poster_emi" if kind == "sweets" else "poster_exchange",
                (cx - 0.2, cy(v1 - 0.015) - dirv * 0.03, zf + 2.9), 0.55, 0.74,
                "south" if dirv > 0 else "north", offset=0.0)

    elif kind == "kirana" or kind == "general":
        # sacks & big cans in front of counter; weighing scale
        for i, col in enumerate(["cream", "brown", "cream"]):
            bx = cx - w / 2 + 1.15 + i * 0.62
            B.box(chunk, col, (bx, cy(0.92), zf + 0.20), (0.5, 0.42, 0.38))
            B.box(chunk, col, (bx, cy(0.92), zf + 0.40), (0.42, 0.34, 0.12))
            B.box(chunk, "red" if i == 0 else ("green" if i == 1 else "yellow"), (bx, cy(0.92) - dirv * 0.215, zf + 0.24), (0.24, 0.012, 0.14))
        B.box(chunk, "green", (cx + w / 2 - 1.15, cy(1.48), zf + 1.05), (0.38, 0.30, 0.12))
        B.box(chunk, "black", (cx + w / 2 - 1.15, cy(1.48) - dirv * 0.09, zf + 1.12), (0.24, 0.12, 0.16))
        if kind == "general":
            # green cross + medicine cabinet niche on side wall
            B.box(chunk, "green", (u0 + 0.55, cy(2.0), zf + 2.28), (0.34, 0.05, 0.11))
            B.box(chunk, "green", (u0 + 0.55, cy(2.0), zf + 2.28), (0.11, 0.05, 0.34))
            B.box(chunk, "white", (u0 + 1.55, cy(2.52), zf + 1.72), (1.55, 0.20, 1.20))
            B.box(chunk, "glass", (u0 + 1.55, cy(2.40), zf + 1.72), (1.45, 0.03, 1.10))
            for r in range(3):
                for c in range(5):
                    B.box(chunk, ["green", "white", "teal"][(r + c) % 3],
                          (u0 + 0.95 + c * 0.28, cy(2.37), zf + 1.28 + r * 0.34), (0.16, 0.06, 0.20))

    elif kind == "saree" or kind == "boutique":
        # hanging sarees / lehengas along side walls and near ceiling at front
        cols = PALETTES[kind]
        for side, ux in ((-1, u0 + 0.50), (1, u1 - 0.50)):
            for k in range(3):
                B.tube(chunk, "chrome", (ux, cy(0.85 + k * 0.45), zf + 2.60), (ux, cy(2.45), zf + 2.60), 0.022, sides=6)
                for j, col in enumerate([cols[(k * 2 + j + (0 if side < 0 else 3)) % len(cols)] for j in range(3)]):
                    yy = cy(1.05 + k * 0.45 + j * 0.18)
                    B.box(chunk, col, (ux, yy, zf + 1.86), (0.05, 0.16, 1.42))
                    B.box(chunk, "gold", (ux, yy, zf + 2.52), (0.055, 0.17, 0.06))
                    B.box(chunk, col, (ux, yy, zf + 1.12), (0.07, 0.20, 0.08))
        # mannequin draped in bright saree near the front corner
        mx, my = cx + w / 2 - 1.15, cy(0.92)
        B.cyl(chunk, "black", (mx, my, zf), 0.24, 0.035, sides=12)
        B.cyl(chunk, "chrome", (mx, my, zf + 0.03), 0.028, 0.98, sides=8)
        B.body(chunk, "fabric_maroon", (mx, my, zf + 1.44), (0.42, 0.30, 0.86)) if hasattr(B, "body") else None
        B.box(chunk, "fabric_maroon", (mx, my, zf + 1.36), (0.42, 0.30, 0.92))
        B.box(chunk, "gold", (mx, my, zf + 1.06), (0.46, 0.34, 0.10))
        B.box(chunk, "fabric_maroon", (mx, my, zf + 1.36), (0.36, 0.035, 0.90))
        B.box(chunk, "gold", (mx, my - 0.16, zf + 1.43), (0.24, 0.03, 0.46), rot=(0, 0.2, 0))
        B.box(chunk, "gold", (mx, my, zf + 1.86), (0.52, 0.38, 0.05))
        B.sphere(chunk, "skin", (mx, my, zf + 1.97), (0.115, 0.11, 0.14), segs=8, rings=5)
        B.box(chunk, "black", (mx, my, zf + 2.10), (0.25, 0.22, 0.055))
        # folded fabric stacks on counter
        for i in range(4):
            B.box(chunk, cols[(i * 2) % len(cols)], (cx - 0.85 + i * 0.52, cy(1.48), zf + 1.06), (0.42, 0.34, 0.09))
            B.box(chunk, cols[(i * 2 + 1) % len(cols)], (cx - 0.85 + i * 0.52, cy(1.48), zf + 1.155), (0.42, 0.34, 0.07))
        B.panel(chunk, "poster_exchange" if kind == "saree" else "poster_repair",
                (cx, cy(v1 - 0.012) - dirv * 0.03, zf + 2.95), 0.58, 0.78, "south" if dirv > 0 else "north", offset=0.0)

    elif kind == "medical":
        # white/green medical signage + first aid cross + billing tray
        B.box(chunk, "green", (cx, cy(v1 - 0.03), zf + 2.83), (0.42, 0.04, 0.15))
        B.box(chunk, "green", (cx, cy(v1 - 0.03), zf + 2.83), (0.15, 0.04, 0.42))
        B.box(chunk, "white", (cx - 0.7, cy(1.48), zf + 1.06), (0.36, 0.28, 0.12))
        B.box(chunk, "red", (cx - 0.7, cy(1.48) - dirv * 0.02, zf + 1.16), (0.20, 0.04, 0.06))
        B.box(chunk, "lightgrey", (cx + 0.65, cy(1.48), zf + 1.06), (0.42, 0.32, 0.14))
        B.box(chunk, "emit_green", (cx + 0.65, cy(1.48) - dirv * 0.165, zf + 1.08), (0.12, 0.02, 0.045))
        B.cyl(chunk, "white", (cx + w / 2 - 0.95, cy(1.20), zf + 1.0), 0.075, 0.18, sides=10)
        B.panel(chunk, "poster_5g", (cx, cy(v1 - 0.012) - dirv * 0.03, zf + 2.95), 0.58, 0.78, "south" if dirv > 0 else "north", offset=0.0)

    elif kind == "repair":
        # mobile repair workbench at side + tool board + phones
        ux = u0 + 1.20
        B.box(chunk, "metal_steel", (ux, cy(1.42), zf + 0.90), (1.65, 0.58, 0.06))
        B.box(chunk, "darkgrey", (ux, cy(1.42), zf + 0.855), (1.5, 0.5, 0.04))
        for sx in (-1, 1):
            for sy in (-1, 1):
                B.box(chunk, "metal_dark", (ux + sx * 0.72, cy(1.42) + sy * 0.22, zf + 0.44), (0.055, 0.055, 0.86))
        for i in range(3):
            B.box(chunk, ["black", "navy", "white"][i], (ux - 0.45 + i * 0.36, cy(1.38), zf + 0.95), (0.16, 0.26, 0.02), rot=(0, 0, 0.18 * (i - 1)))
            B.box(chunk, "emit_screen", (ux - 0.45 + i * 0.36, cy(1.38), zf + 0.962), (0.12, 0.20, 0.008), rot=(0, 0, 0.18 * (i - 1)))
        B.box(chunk, "orange", (ux + 0.55, cy(1.38), zf + 0.99), (0.30, 0.18, 0.12))
        B.box(chunk, "emit_cool", (ux, cy(1.72), zf + 1.24), (0.36, 0.12, 0.025))
        B.tube(chunk, "chrome", (ux, cy(1.72), zf + 1.20), (ux, cy(1.72), zf + 1.08), 0.018, sides=6)
        # mobile accessories spinner near counter
        sx_ = cx + w / 2 - 1.25
        B.cyl(chunk, "metal_dark", (sx_, cy(1.10), zf), 0.20, 0.04, sides=10)
        B.cyl(chunk, "chrome", (sx_, cy(1.10), zf + 0.04), 0.03, 1.30, sides=8)
        for k in range(4):
            B.box(chunk, ["blue", "red", "black", "white"][k], (sx_ - 0.14 + k * 0.095, cy(1.10), zf + 1.20), (0.075, 0.05, 0.30))
        # hanging phones strip
        for k in range(5):
            B.box(chunk, ["black", "navy", "red", "white", "teal"][k], (u1 - 0.38, cy(1.4) + (k - 2) * 0.18, zf + 2.1), (0.04, 0.12, 0.24))
        B.panel(chunk, "poster_repair", (cx + 1.25, cy(v1 - 0.012) - dirv * 0.03, zf + 2.95), 0.55, 0.74, "south" if dirv > 0 else "north", offset=0.0)

    elif kind == "salon":
        # two mirror stations on back wall, chairs, product shelf on side
        for k, mx in enumerate((cx - 1.25, cx + 0.15)):
            B.box(chunk, "wood_dark", (mx, cy(v1 - 0.035), zf + 1.74), (1.0, 0.05, 1.28))
            B.box(chunk, "glass", (mx, cy(v1 - 0.07), zf + 1.74), (0.90, 0.025, 1.18))
            B.box(chunk, "white", (mx, cy(v1 - 0.16), zf + 1.06), (0.92, 0.24, 0.05))
            # styling counter & products
            for j in range(3):
                B.cyl(chunk, ["pink", "purple", "teal"][j], (mx - 0.28 + j * 0.25, cy(v1 - 0.17), zf + 1.085), 0.05, 0.14, sides=8)
            B.box(chunk, "emit_warm", (mx, cy(v1 - 0.075), zf + 2.42), (0.34, 0.08, 0.035))
            # styling chair facing back wall? chair back to street, front toward mirror
            office_chair(B, chunk, mx + 0.25, cy(1.42), zf, yaw=(0.0 if dirv > 0 else math.pi), mat="black")
        # product display rack on right side
        sx_ = u1 - 0.68
        B.box(chunk, "white", (sx_, cy(1.60), zf + 1.25), (0.52, 0.30, 2.0))
        for r in range(4):
            B.box(chunk, "pink", (sx_, cy(1.44), zf + 0.62 + r * 0.40), (0.46, 0.025, 0.05))
            for c in range(3):
                B.cyl(chunk, PALETTES["salon"][(r + c) % len(PALETTES["salon"])],
                      (sx_ - 0.14 + c * 0.14, cy(1.44), zf + 0.67 + r * 0.40), 0.045, 0.16, sides=8)
        # wash basin in left corner + towel
        B.box(chunk, "white", (u0 + 0.58, cy(2.3), zf + 0.86), (0.5, 0.42, 0.16))
        B.box(chunk, "lightblue", (u0 + 0.58, cy(2.3), zf + 0.95), (0.34, 0.28, 0.02))
        B.tube(chunk, "chrome", (u0 + 0.58, cy(2.52), zf + 0.90), (u0 + 0.58, cy(2.52), zf + 1.14), 0.02, sides=6)
        B.box(chunk, "pink", (u0 + 0.52, cy(1.1), zf + 0.86), (0.42, 0.10, 1.0))
        # small cash counter near entrance
        _counter(B, cx + 1.65, cy(1.05), zf, 1.25, accent="purple", body="white", top="glass", chunk=chunk)
        B.panel(chunk, "poster_accessories", (cx + 0.15, cy(v1 - 0.012) - dirv * 0.03, zf + 2.98), 0.5, 0.68,
                "south" if dirv > 0 else "north", offset=0.0)

    elif kind == "dhaba":
        # dining tables & chairs in front, kitchen counter at back with steel pots, warm bulbs
        for k in (-1, 1):
            tx = cx + k * min(w * 0.23, 2.4)
            ty = cy(1.34)
            B.box(chunk, "wood", (tx, ty, zf + 0.74), (0.95, 0.85, 0.06))
            B.box(chunk, "metal_dark", (tx, ty, zf + 0.37), (0.09, 0.09, 0.72))
            B.box(chunk, "metal_dark", (tx, ty, zf + 0.04), (0.55, 0.55, 0.05))
            for sx in (-1, 1):
                # small stools left/right
                B.box(chunk, "wood_light", (tx + sx * 0.72, ty, zf + 0.46), (0.36, 0.36, 0.045))
                for ax in (-1, 1):
                    for ay in (-1, 1):
                        B.box(chunk, "metal_dark", (tx + sx * 0.72 + ax * 0.14, ty + ay * 0.14, zf + 0.23), (0.04, 0.04, 0.45))
            B.box(chunk, "steel", (tx, ty, zf + 0.78), (0.58, 0.42, 0.025))
            for i in range(2):
                B.cyl(chunk, "steel", (tx - 0.15 + i * 0.30, ty, zf + 0.79), 0.11, 0.035, sides=10)
            B.cyl(chunk, "steel", (tx, ty, zf + 0.82), 0.08, 0.07, sides=10)
        # kitchen counter along back wall
        B.box(chunk, "metal_steel", (cx, cy(2.30), zf + 0.84), (w - 1.3, 0.62, 0.07))
        B.box(chunk, "brick_red", (cx, cy(2.30), zf + 0.42), (w - 1.4, 0.56, 0.80))
        B.box(chunk, "darkgrey", (cx, cy(2.30), zf + 0.88), (w - 1.6, 0.52, 0.05))
        for k, ux in enumerate((cx - 1.2, cx - 0.45, cx + 0.35, cx + 1.3)):
            if ux < u1 - 1.0:
                B.cyl(chunk, "steel", (ux, cy(2.30), zf + 0.90), 0.20, 0.28, sides=12)
                B.cyl(chunk, "steel", (ux, cy(2.30), zf + 1.18), 0.21, 0.035, sides=12)
                B.cyl(chunk, "steel", (ux, cy(2.30), zf + 1.215), 0.06, 0.06, sides=8)
        B.cyl(chunk, "black", (cx + 2.2, cy(2.30), zf + 0.90), 0.20, 0.035, sides=12)
        B.box(chunk, "brown", (cx + 2.2, cy(2.30), zf + 0.935), (0.22, 0.06, 0.025))
        # chimney + warm hanging bulbs
        B.box(chunk, "metal_steel", (cx, cy(2.50), zf + 2.25), (0.85, 0.40, 0.42))
        B.box(chunk, "metal_dark", (cx, cy(2.52), zf + 2.85), (0.28, 0.28, 0.95))
        for k in (-1, 0, 1):
            B.tube(chunk, "black", (cx + k * 1.25, cy(1.25), zf + ground_h - 0.05), (cx + k * 1.25, cy(1.25), zf + 2.72), 0.012, sides=5)
            B.sphere(chunk, "emit_warm", (cx + k * 1.25, cy(1.25), zf + 2.68), 0.075, segs=8, rings=4)
        # water bottles crate near entrance
        for i in range(2):
            crate(B, chunk, u0 + 1.1, cy(0.82) + i * 0.02, zf + i * 0.32, w=0.5, d=0.36, h=0.30, mat="skyblue", yaw=0.05)

    elif kind == "autospares":
        # tyre stacks (cylinders), spare-part boxes, jerry cans, steel shelf, counter
        _counter(B, cx + 0.3, cy(1.48), zf, min(w - 3.2, 5.0), accent="orange", body="metal_steel", top="darkgrey", chunk=chunk)
        for side in (-1, 1):
            bx = cx + side * (w / 2 - 1.15)
            for k in range(3):
                B.tube(chunk, "rubber", (bx - 0.24, cy(1.05 + k * 0.55), zf + 0.14 + (0.02 if k else 0)),
                       (bx + 0.24, cy(1.05 + k * 0.55), zf + 0.14 + (0.02 if k else 0)), 0.32, sides=14)
                B.tube(chunk, "steel", (bx - 0.25, cy(1.05 + k * 0.55), zf + 0.14), (bx + 0.25, cy(1.05 + k * 0.55), zf + 0.14),
                       0.17, sides=12)
            for k in range(2):
                B.tube(chunk, "rubber", (bx - 0.24, cy(1.35 + k * 0.55), zf + 0.46), (bx + 0.24, cy(1.35 + k * 0.55), zf + 0.46),
                       0.32, sides=14)
                B.tube(chunk, "steel", (bx - 0.25, cy(1.35 + k * 0.55), zf + 0.46), (bx + 0.25, cy(1.35 + k * 0.55), zf + 0.46),
                       0.17, sides=12)
        # spare part cartons & bumpers
        for i in range(4):
            B.box(chunk, ["black", "navy", "red", "orange"][i], (cx - 1.4 + i * 0.7, cy(1.48), zf + 1.09),
                  (0.48, 0.34, 0.16 if i % 2 else 0.28))
            B.box(chunk, "white", (cx - 1.4 + i * 0.7, cy(1.48) - dirv * 0.18, zf + 1.12), (0.28, 0.012, 0.10))
        B.box(chunk, "metal_steel", (cx - 0.4, cy(2.2), zf + 1.75), (2.2, 0.07, 0.14))
        B.box(chunk, "black", (cx + 1.2, cy(2.4), zf + 1.85), (1.3, 0.09, 0.34))
        for k in range(3):
            B.cyl(chunk, ["red", "yellow", "skyblue"][k], (cx + 2.4, cy(1.5) + k * 0.0, zf + 1.01 + 0.002), 0.11, 0.30, sides=10)
            B.cyl(chunk, ["red", "yellow", "skyblue"][k], (cx + 2.4 + (k - 1) * 0.27, cy(1.5), zf + 1.01), 0.10, 0.30, sides=10)
            B.cyl(chunk, "metal_dark", (cx + 2.4 + (k - 1) * 0.27, cy(1.5), zf + 1.31), 0.035, 0.07, sides=8)
        B.panel(chunk, "poster_exchange", (cx - 0.8, cy(v1 - 0.012) - dirv * 0.03, zf + 2.94), 0.56, 0.76,
                "south" if dirv > 0 else "north", offset=0.0)

    elif kind == "furniture":
        # mini furniture display: sofa, coffee table, dining set, bed; NO back shelf
        _counter(B, cx + w / 2 - 1.25, cy(1.30), zf, 1.5, accent="wood", body="wood_dark", top="wood_light", chunk=chunk)
        # two-seater sofa on left
        ux = u0 + 2.15
        col = spec.get("fabric", "fabric_teal")
        B.box(chunk, "wood_dark", (ux, cy(1.55), zf + 0.20), (2.15, 0.82, 0.34))
        B.box(chunk, col, (ux, cy(1.55), zf + 0.42), (2.05, 0.82, 0.22))
        B.box(chunk, col, (ux, cy(1.93), zf + 0.83), (2.05, 0.22, 0.72))
        for sx in (-1, 1):
            B.box(chunk, col, (ux + sx * 1.02, cy(1.55), zf + 0.61), (0.20, 0.86, 0.56))
            B.box(chunk, "fabric_beige", (ux + sx * 0.47, cy(1.86), zf + 0.90), (0.78, 0.16, 0.44))
        # coffee table
        B.box(chunk, "glass", (ux, cy(0.92), zf + 0.42), (1.25, 0.50, 0.04))
        B.box(chunk, "wood_dark", (ux, cy(0.92), zf + 0.20), (1.05, 0.36, 0.05))
        for k in range(3):
            B.box(chunk, "wood_dark", (ux - 0.5 + k * 0.5, cy(0.92), zf + 0.22), (0.05, 0.05, 0.40))
        # dining table & chairs on right
        ux2 = cx + 1.35
        B.box(chunk, "wood_light", (ux2, cy(1.65), zf + 0.74), (1.5, 0.82, 0.06))
        for sx in (-1, 1):
            for sy in (-1, 1):
                B.box(chunk, "wood_dark", (ux2 + sx * 0.62, cy(1.65) + sy * 0.31, zf + 0.37), (0.06, 0.06, 0.72))
        for sx in (-1, 1):
            B.box(chunk, "wood", (ux2 + sx * 0.45, cy(1.10), zf + 0.44), (0.40, 0.40, 0.05))
            B.box(chunk, "wood", (ux2 + sx * 0.45, cy(0.92), zf + 0.72), (0.40, 0.05, 0.56))
            for ax in (-1, 1):
                for ay in (-1, 1):
                    B.box(chunk, "wood_dark", (ux2 + sx * 0.45 + ax * 0.16, cy(1.10) + ay * 0.16, zf + 0.22), (0.04, 0.04, 0.44))
        # single bed at back-left corner
        bx, by = u0 + 1.45, cy(2.18)
        B.box(chunk, "wood", (bx, by, zf + 0.26), (1.15, 0.8, 0.36))
        B.box(chunk, "fabric_beige", (bx, by, zf + 0.50), (1.08, 0.74, 0.16))
        B.box(chunk, "fabric_maroon", (bx + 0.12, by, zf + 0.60), (0.72, 0.72, 0.06))
        B.box(chunk, "white", (bx - 0.38, by, zf + 0.59), (0.30, 0.55, 0.10))
        B.box(chunk, "wood_dark", (bx, by + 0.40, zf + 0.66), (1.2, 0.07, 0.92))
        # price tags & hanging lamps
        for k, tx in enumerate((ux - 0.4, ux + 0.4, ux2 - 0.35, ux2 + 0.35)):
            B.box(chunk, "white", (tx, cy(1.8 if k < 2 else 1.65), zf + 1.35), (0.20, 0.025, 0.13))
            B.box(chunk, "red", (tx, cy(1.8 if k < 2 else 1.65) - 0.015, zf + 1.37), (0.13, 0.012, 0.06))
        for k in (-1, 1):
            B.tube(chunk, "black", (cx + k * 1.2, cy(1.6), zf + ground_h - 0.04), (cx + k * 1.2, cy(1.6), zf + 2.66), 0.012, sides=5)
            B.cyl(chunk, "emit_warm", (cx + k * 1.2, cy(1.6), zf + 2.55), 0.16, 0.12, sides=10)
        B.panel(chunk, "poster_exchange", (cx, cy(v1 - 0.012) - dirv * 0.03, zf + 2.92), 0.52, 0.72,
                "south" if dirv > 0 else "north", offset=0.0)

    elif kind == "cyber":
        # row of internet desks with glowing monitors, printer, UPS, posters
        nstation = 4
        step = min(1.15, (w - 1.4) / nstation)
        startx = cx - (nstation - 1) * step / 2
        B.box(chunk, "wood_dark", (cx, cy(2.22), zf + 0.76), (w - 0.7, 0.56, 0.06))
        for k in range(nstation):
            ux = startx + k * step
            B.box(chunk, "black", (ux, cy(2.16), zf + 1.06), (0.48, 0.05, 0.31))
            B.box(chunk, "emit_screen", (ux, cy(2.16) - dirv * 0.03, zf + 1.06), (0.42, 0.02, 0.26))
            B.box(chunk, "darkgrey", (ux, cy(2.16), zf + 0.84), (0.18, 0.14, 0.06))
            B.box(chunk, "darkgrey", (ux, cy(2.05), zf + 0.805), (0.42, 0.15, 0.025))
            B.box(chunk, "black", (ux + 0.34, cy(2.18), zf + 0.98), (0.20, 0.36, 0.36))
            B.box(chunk, "emit_green", (ux + 0.34, cy(2.0) - dirv * 0.0, zf + 1.02), (0.10, 0.02, 0.03))
            office_chair(B, chunk, ux, cy(1.55), zf, yaw=(math.pi if dirv > 0 else 0.0), mat="black")
        # printer + paper stack + router on side cabinet
        pcx = u0 + 0.9
        B.box(chunk, "lightgrey", (pcx, cy(2.0), zf + 0.55), (0.68, 0.55, 0.90))
        B.box(chunk, "white", (pcx, cy(2.0), zf + 1.08), (0.56, 0.46, 0.26))
        B.box(chunk, "black", (pcx, cy(2.0) - dirv * 0.24, zf + 1.10), (0.32, 0.025, 0.11))
        B.box(chunk, "emit_blue", (pcx + 0.2, cy(2.0) - dirv * 0.25, zf + 1.15), (0.06, 0.02, 0.025))
        B.box(chunk, "white", (pcx, cy(1.78), zf + 1.05), (0.34, 0.20, 0.025))
        # backlit sign strip + cable trunking
        B.box(chunk, "emit_cool", (cx, cy(v1 - 0.02), zf + 2.55), (min(w - 2.2, 4.0), 0.06, 0.045))
        # small cash counter by the door
        _counter(B, cx + w / 2 - 1.35, cy(1.0), zf, 1.5, accent="teal", body="wood_dark", top="wood_light", chunk=chunk)
        B.box(chunk, "white", (cx + w / 2 - 1.35, cy(1.0), zf + 1.05), (0.45, 0.36, 0.12))
        B.box(chunk, "emit_screen", (cx + w / 2 - 1.35, cy(1.0) - dirv * 0.05, zf + 1.19), (0.28, 0.02, 0.22))
        B.panel(chunk, "poster_5g", (u1 - 1.0, cy(2.22) - dirv * 0.0, zf + 2.94), 0.55, 0.76,
                "south" if dirv > 0 else "north", offset=0.0)

    elif kind == "electronics":
        # TV wall + fridge + shelves + counter
        _counter(B, cx, cy(1.48), zf, min(w - 2.2, 4.8), accent="orange", body="navy", top="glass", chunk=chunk)
        B.box(chunk, "black", (cx, cy(v1 - 0.05), zf + 2.10), (2.0, 0.07, 1.12))
        B.box(chunk, "emit_screen", (cx, cy(v1 - 0.095), zf + 2.10), (1.88, 0.02, 1.00))
        B.box(chunk, "black", (u0 + 1.3, cy(1.6), zf + 0.52), (0.72, 0.72, 1.04))
        B.box(chunk, "glass", (u0 + 1.3, cy(1.6) - dirv * 0.37, zf + 0.34), (0.50, 0.04, 0.40))
        B.box(chunk, "chrome", (u0 + 1.0, cy(1.6) - dirv * 0.39, zf + 0.74), (0.035, 0.05, 0.42))
        for i in range(3):
            B.box(chunk, "white", (cx - 1.2 + i * 0.6, cy(1.48), zf + 1.10 + i * 0.002), (0.42, 0.32, 0.16))
        B.box(chunk, "white", (cx + w / 2 - 1.2, cy(1.45), zf + 0.20), (0.92, 0.72, 0.40))

    elif kind == "tiffin":
        _counter(B, cx, cy(1.48), zf, min(w - 1.8, 4.8), accent="green", body="metal_steel", top="steel", chunk=chunk)
        for i in range(4):
            B.cyl(chunk, "steel", (cx - 1.25 + i * 0.6, cy(1.48), zf + 1.01), 0.22, 0.20, sides=12)
            B.cyl(chunk, "steel", (cx - 1.25 + i * 0.6, cy(1.48), zf + 1.21), 0.23, 0.035, sides=12)
        B.cyl(chunk, "orange", (cx - 0.2, cy(1.48), zf + 1.25), 0.15, 0.10, sides=10)
        for i in range(3):
            B.cyl(chunk, ["red", "yellow", "green"][i], (cx + 1.0 + i * 0.22, cy(1.48), zf + 1.01), 0.08, 0.24, sides=8)

    elif kind == "boutique":
        cols = PALETTES["boutique"]
        for side, ux in ((-1, u0 + 0.5), (1, u1 - 0.5)):
            for k in range(3):
                col = cols[(k * 2 + (0 if side < 0 else 3)) % len(cols)]
                B.tube(chunk, "gold", (ux, cy(0.95 + k * 0.42), zf + 2.55), (ux, cy(2.45), zf + 2.55), 0.02, sides=6)
                for j in range(2):
                    B.box(chunk, col, (ux, cy(1.15 + k * 0.42 + j * 0.22), zf + 1.88), (0.05, 0.20, 1.30))
                    B.box(chunk, "gold", (ux, cy(1.15 + k * 0.42 + j * 0.22), zf + 2.25), (0.055, 0.21, 0.05))
        for i in range(4):
            B.box(chunk, cols[i % len(cols)], (cx - 0.8 + i * 0.5, cy(1.48), zf + 1.07), (0.4, 0.32, 0.10))
            B.box(chunk, cols[(i + 2) % len(cols)], (cx - 0.8 + i * 0.5, cy(1.48), zf + 1.16), (0.4, 0.32, 0.06))

    # closed-shop threshold step / door mat strip inside opening for open shops
    B.box(chunk, "concrete", (cx, _y(front_y, dirv, 0.50), zf + 0.012), (w - 0.9, 0.48, 0.028))


def _shop_unit(B, chunk, spec, row_x0, row_y_front, depth, facing, zf, ground_h, seed, first, last):
    dirv = 1.0 if facing == "south" else -1.0
    u0, u1 = spec["_u0"], spec["_u1"]
    w = u1 - u0
    cx = (u0 + u1) / 2
    accent = spec.get("accent", "navy")
    wall_g = spec.get("wall", "plaster_cream")
    upper_mat = spec.get("upper_mat", "plaster_peach")
    t = 0.24

    # ---------------- ground floor shopfront wall ----------------
    open_shop = spec.get("open", True)
    op = (u0 + 0.55, u1 - 0.55, zf, zf + 2.66)
    wall_with_openings(B, chunk, wall_g, "x", row_y_front + dirv * t / 2, u0, u1, zf, zf + ground_h, t, [op])
    # threshold step protruding onto the forecourt
    B.box(chunk, "concrete", (cx, row_y_front - dirv * 0.26, zf - 0.035), (w, 0.56, 0.07))
    B.box(chunk, "tile_shop_grey", (cx, row_y_front - dirv * 0.58, zf - 0.035), (w - 0.35, 0.12, 0.072), tile=1.5)

    if open_shop:
        _shop_interior(B, chunk, spec, u0, u1, row_y_front, dirv, zf, ground_h, seed)
        # rolled-up shutter housing above opening
        B.box(chunk, "shutter", (cx, row_y_front + dirv * 0.12, zf + 2.77), (w - 1.02, 0.28, 0.20))
        B.box(chunk, "metal_dark", (cx, row_y_front - dirv * 0.03, zf + 2.70), (w - 0.96, 0.16, 0.07))
    else:
        # closed roller shutter filling the opening
        B.box(chunk, "shutter", (cx, row_y_front + dirv * 0.12, zf + 1.33), (w - 1.02, 0.12, 2.66), tile=1.0)
        for k in range(11):
            B.box(chunk, "metal_dark", (cx, row_y_front + dirv * 0.045, zf + 0.14 + k * 0.25), (w - 1.06, 0.035, 0.035))
        B.box(chunk, "metal_steel", (cx, row_y_front + dirv * 0.02, zf + 2.70), (w - 0.96, 0.18, 0.10))
        B.box(chunk, "metal_dark", (cx, row_y_front - dirv * 0.02, zf + 0.18), (0.34, 0.10, 0.16))
        B.box(chunk, "yellow", (cx, row_y_front - dirv * 0.075, zf + 0.18), (0.18, 0.03, 0.08))
        # small "closed" style notice board / poster beside door
        B.panel(chunk, "poster_repair", (cx + 0.05, row_y_front - dirv * 0.012, zf + 1.52), 0.62, 0.86,
                "south" if facing == "south" else "north", offset=0.0)

    # decorative piers on both ends of shopfront
    for px, pw in ((u0 + 0.16, 0.30), (u1 - 0.16, 0.30)):
        face_box(B, chunk, accent, px, row_y_front, zf + ground_h / 2, pw, ground_h, facing, depth=0.10, out=0.045)
    # horizontal cornice between ground & upper floors
    face_box(B, chunk, "concrete", cx, row_y_front, zf + ground_h - 0.04, w, 0.14, facing, depth=0.34, out=0.10)

    # ---------------- awning & signboard ----------------
    if spec.get("awn"):
        awning(B, chunk, u0 + 0.35, u1 - 0.35, row_y_front - dirv * 0.06, zf + 2.86, depth=1.55, drop=0.50,
               facing=facing, mat=spec["awn"])
    sign_w = min(w - 0.72, 8.4)
    sign_h = sign_w / 10.3
    sign_z = zf + 3.12
    sign_box(B, chunk, spec["sign"], cx, row_y_front, sign_z, sign_w, sign_h, facing,
             backing=spec.get("sign_bg", accent), pad=0.17, depth=0.13, trim=spec.get("trim", "gold"),
             trim_t=0.045, offset=0.015, backing_depth=0.20)
    if spec.get("poster"):
        # small promo poster next to sign on pier
        pass

    # ---------------- upper floors ----------------
    upper = spec.get("upper", 1)
    floor_h = spec.get("floor_h", 3.0)
    z_ground = zf + ground_h
    z_top = z_ground + upper * floor_h
    ymn, ymx = row_y_front, row_y_front + dirv * depth
    y_mid = (ymn + ymx) / 2
    B.box(chunk, upper_mat, (cx, y_mid, (z_ground + z_top) / 2), (w, depth, z_top - z_ground))
    # base band + floor bands + colour accent strips
    face_box(B, chunk, "concrete", cx, row_y_front, z_ground + 0.10, w, 0.16, facing, depth=0.30, out=0.07)
    for f in range(1, upper):
        face_box(B, chunk, "plaster_white" if upper_mat != "plaster_white" else "concrete", cx, row_y_front,
                 z_ground + f * floor_h, w, 0.10, facing, depth=0.22, out=0.05)
    face_box(B, chunk, "plaster_white", cx, row_y_front, z_top - 0.10, w, 0.16, facing, depth=0.26, out=0.06)
    for px in (u0 + 0.22, u1 - 0.22):
        face_box(B, chunk, accent, px, row_y_front, (z_ground + z_top) / 2, 0.26, z_top - z_ground - 0.16,
                 facing, depth=0.10, out=0.055)

    frame_mat = spec.get("frame", "white")
    has_balcony = spec.get("balcony", True) and upper >= 1
    for f in range(upper):
        zf_floor = z_ground + f * floor_h
        if f == 0 and has_balcony:
            bal_w = min(w - 2.9, 7.4)
            if bal_w > 2.4:
                balcony_south(B, chunk, cx, row_y_front, zf_floor + 0.10, bal_w, depth=0.92, facing=facing,
                              mat="concrete", rail=spec.get("rail", "metal_dark"), rail_h=0.92)
                # glass doors / windows behind balcony
                if bal_w >= 5.0:
                    for sx in (-1, 1):
                        facade_window(B, chunk, cx + sx * bal_w * 0.235, row_y_front, zf_floor + 1.38,
                                      bal_w * 0.30, 2.05, facing, frame=frame_mat, glass="glass_dark",
                                      bars=False, transom=True, sill=False)
                else:
                    facade_window(B, chunk, cx, row_y_front, zf_floor + 1.38, bal_w * 0.48, 2.05, facing,
                                  frame=frame_mat, glass="glass_dark", bars=False, transom=True, sill=False)
                # potted plants on balcony
                if spec.get("plants", seed % 2 == 0):
                    potted_plant(B, chunk, cx - bal_w * 0.32, row_y_front - dirv * 0.58, zf_floor + 0.16,
                                 0.72, "flower" if seed % 3 else "green", seed + 40)
                # hanging clothes / towel on some balconies
                if seed % 3 == 0:
                    for k, col in enumerate(["fabric_teal", "fabric_maroon", "fabric_yellow"]):
                        B.box(chunk, col, (cx + 0.4 + k * 0.42, row_y_front - dirv * 0.78, zf_floor + 0.66),
                              (0.30, 0.035, 0.50))
                    B.tube(chunk, "metal_dark", (cx - 0.1, row_y_front - dirv * 0.78, zf_floor + 1.0),
                           (cx + 1.6, row_y_front - dirv * 0.78, zf_floor + 1.0), 0.016, sides=6)
            else:
                facade_window(B, chunk, cx, row_y_front, zf_floor + 1.42, w * 0.36, 1.55, facing,
                              frame=frame_mat, glass="glass_dark", bars=True, transom=True, sill=True)
        else:
            if w >= 10.5:
                for sx in (-1, 1):
                    facade_window(B, chunk, cx + sx * w * 0.235, row_y_front, zf_floor + 1.48, 2.05, 1.55, facing,
                                  frame=frame_mat, glass="glass_dark", bars=(f == 0), transom=True, sill=True)
            else:
                facade_window(B, chunk, cx, row_y_front, zf_floor + 1.48, min(2.25, w * 0.42), 1.55, facing,
                              frame=frame_mat, glass="glass_dark", bars=(f == 0), transom=True, sill=True)

    # wall-mounted AC(s) on upper facade (last floor corners)
    if upper >= 1 and spec.get("ac", True):
        ac_floor = upper - 1
        ac_z = z_ground + ac_floor * floor_h + 0.88
        ac_positions = [u0 + 0.82]
        if w > 13.5:
            ac_positions.append(u1 - 0.82)
        for ax in ac_positions:
            ac_outdoor_unit(B, chunk, ax, row_y_front - dirv * 0.20, ac_z, facing)
            # small drain pipe from AC
            B.tube(chunk, "lightgrey", (ax + 0.42, row_y_front - dirv * 0.19, ac_z - 0.30),
                   (ax + 0.42, row_y_front - dirv * 0.11, 0.20), 0.022, sides=6)

    # ---------------- roof slab, parapet & rooftop details ----------------
    B.box(chunk, "roof_concrete", (cx, y_mid, z_top + 0.075), (w + 0.08, depth + 0.08, 0.15), tile=4.0)
    parapet(B, chunk, u0 - 0.04, u1 + 0.04, ymn - 0.04, ymx + 0.04, z_top + 0.15, "plaster_cream", h=0.70, t=0.14)
    if spec.get("tank", seed % 3 == 0):
        water_tank(B, chunk, cx - w * 0.16, row_y_front + dirv * depth * 0.55, z_top + 0.15,
                   "black" if seed % 2 else "lightgrey", r=0.62, h=1.15)
    if spec.get("mumty", seed % 2 == 1):
        mx = u1 - 2.2
        my = row_y_front + dirv * (depth - 2.2)
        mw, md, mh = 2.6, 2.4, 2.15
        B.box(chunk, wall_g if wall_g != "plaster_cream" else "plaster_peach", (mx, my, z_top + 0.15 + mh / 2), (mw, md, mh))
        B.box(chunk, "roof_concrete", (mx, my, z_top + 0.15 + mh + 0.07), (mw + 0.3, md + 0.3, 0.14), tile=3.0)
        B.box(chunk, "darkbrown", (mx, my - dirv * (md / 2 + 0.02), z_top + 0.15 + 0.94), (0.85, 0.07, 1.78))
        B.box(chunk, "chrome", (mx + 0.28, my - dirv * (md / 2 + 0.07), z_top + 0.15 + 0.95), (0.05, 0.05, 0.16))
    if spec.get("roof_pipe", seed % 4 == 1):
        # solar water heater or dish antenna-like rooftop box
        sx_ = u0 + 2.0
        sy_ = row_y_front + dirv * depth * 0.4
        B.box(chunk, "metal_steel", (sx_, sy_, z_top + 0.15 + 0.62), (1.9, 0.08, 0.08))
        B.box(chunk, "black", (sx_, sy_ + 0.22, z_top + 0.15 + 0.87), (1.7, 0.85, 0.06), rot=(math.radians(26), 0, 0))
        for k in (-0.7, 0.7):
            B.box(chunk, "metal_dark", (sx_ + k, sy_ + 0.45, z_top + 0.15 + 0.35), (0.06, 0.06, 0.70))
    # drain pipe on boundary
    if seed % 2 == 0:
        drain_pipe(B, chunk, u1 - 0.06, row_y_front - dirv * 0.07, 0.08, z_top + 0.25, "lightgrey", 0.05)

    # markers
    if spec.get("id"):
        add_marker(f"MARKER_{spec['id']}_Entrance", (cx, row_y_front - dirv * 0.9, zf + 0.05), size=0.45, display="ARROWS")
        add_marker(f"MARKER_{spec['id']}_Sign", (cx, row_y_front - dirv * 0.4, sign_z), size=0.40)
    return


def shop_row(B, chunk, x0, x1, front_y, depth, facing, shops, ground_h=3.55):
    """Build a continuous row of shops with varied upper floors. shops widths are scaled to fit x0..x1."""
    zf = FLOOR_TOP
    dirv = 1.0 if facing == "south" else -1.0
    raw_sum = sum(s["width"] for s in shops)
    scale = (x1 - x0) / raw_sum
    cursor = x0
    for i, s in enumerate(shops):
        s["_u0"] = cursor
        s["_u1"] = cursor + s["width"] * scale
        cursor = s["_u1"]
    # ground-floor shell: slab, back wall and row-end walls
    ymn, ymx = min(front_y, front_y + dirv * depth), max(front_y, front_y + dirv * depth)
    B.box(chunk, "concrete", ((x0 + x1) / 2, (ymn + ymx) / 2, 0.095), (x1 - x0, depth, 0.19), tile=3.0)
    B.box(chunk, "plaster_back" if False else "plaster_cream", ((x0 + x1) / 2, ymx - 0.12 if dirv > 0 else ymn + 0.12, zf + ground_h / 2),
          (x1 - x0, 0.24, ground_h))
    B.box(chunk, "plaster_cream", (x0 + 0.12, (ymn + ymx) / 2, zf + ground_h / 2), (0.24, depth, ground_h))
    B.box(chunk, "plaster_cream", (x1 - 0.12, (ymn + ymx) / 2, zf + ground_h / 2), (0.24, depth, ground_h))
    for i, s in enumerate(shops):
        _shop_unit(B, chunk, s, x0, front_y, depth, facing, zf, ground_h, seed=100 + i * 7 + (0 if facing == "south" else 31),
                   first=(i == 0), last=(i == len(shops) - 1))
    return


# ---------------------------------------------------------------------------
# Concrete rows
# ---------------------------------------------------------------------------
MARKET_ROW = [
    dict(id="Market_Chai", sign="sign_shop_chai", width=10.5, wall="plaster_lemon", upper_mat="plaster_peach",
         accent="maroon", sign_bg="maroon", awn="awning_yellow", kind="chai", upper=1, frame="darkbrown",
         upper_col="plaster_peach", tank=False, mumty=True),
    dict(id="Market_Kirana", sign="sign_shop_kirana", width=14.0, wall="plaster_cream", upper_mat="plaster_mint",
         accent="green", sign_bg="green", awn="awning_green", kind="kirana", upper=2, frame="white", tank=True),
    dict(id="Market_Saree", sign="sign_shop_saree", width=12.5, wall="plaster_pink", upper_mat="plaster_lavender",
         accent="maroon", sign_bg="maroon", awn="awning_pink", kind="saree", upper=1, frame="gold", tank=False,
         mumty=True),
    dict(id="Market_Medical", sign="sign_shop_medical", width=11.0, wall="plaster_white", upper_mat="plaster_sky",
         accent="green", sign_bg="navy", awn="awning_blue", kind="medical", upper=2, frame="white", tank=False),
    dict(id="Market_Repair", sign="sign_shop_repair", width=13.5, wall="plaster_blue", upper_mat="plaster_cream",
         accent="blue", sign_bg="navy", awn=None, kind="repair", upper=1, frame="white", tank=True, mumty=True),
    dict(id="Market_Salon", sign="sign_shop_salon", width=11.1, wall="plaster_lavender", upper_mat="plaster_pink",
         accent="purple", sign_bg="purple", awn="awning_pink", kind="salon", upper=1, frame="white", open=False,
         tank=False),
    dict(id="Market_Sweets", sign="sign_shop_sweets", width=16.0, wall="plaster_peach", upper_mat="plaster_yellow",
         accent="brightred", sign_bg="maroon", awn="awning_red", kind="sweets", upper=2, frame="darkbrown",
         tank=True, mumty=True),
]


def build_market_row(B):
    x0, x1, front_y, depth = -79.0, 9.6, 12.5, 17.0
    # paved forecourt between road sidewalk and shop plinths
    B.box("SHOPS_MarketRow_Forecourt", "tile_shop_grey", ((x0 + x1) / 2, 11.25, 0.092), (x1 - x0 + 0.4, 2.5, 0.185),
          tile=2.4)
    B.box("SHOPS_MarketRow_Forecourt", "concrete", ((x0 + x1) / 2, 10.06, 0.09), (x1 - x0 + 0.4, 0.14, 0.20))
    shop_row(B, "SHOPS_MarketRow", x0, x1, front_y, depth, "south", [dict(s) for s in MARKET_ROW], ground_h=3.55)
    add_marker("MARKER_MarketRow", (-34.0, 10.8, 0.25), size=0.7)


SW_ROW = [
    dict(id="SW_AutoSpares", sign="sign_shop_autospares", width=16.5, wall="plaster_grey", upper_mat="plaster_cream",
         accent="orange", sign_bg="darkgrey", awn="awning_blue", kind="autospares", upper=1, frame="white",
         tank=True, mumty=True),
    dict(id="SW_Dhaba", sign="sign_shop_dhaba", width=14.5, wall="plaster_cream", upper_mat="plaster_peach",
         accent="green", sign_bg="green", awn="awning_green", kind="dhaba", upper=1, frame="darkbrown",
         tank=False),
    dict(id="SW_Furniture", sign="sign_shop_furniture", width=14.5, wall="plaster_sand", upper_mat="plaster_terracotta",
         accent="brown", sign_bg="brown", awn="awning_red", kind="furniture", upper=2, frame="wood",
         tank=True, mumty=True, rail="wood_dark"),
    dict(id="SW_Sweets", sign="sign_shop_sweets2", width=13.0, wall="plaster_yellow", upper_mat="plaster_cream",
         accent="orange", sign_bg="maroon", awn="awning_yellow", kind="sweets2", upper=1, frame="darkbrown",
         tank=False, mumty=True),
    dict(id="SW_Cyber", sign="sign_shop_cyber", width=12.6, wall="plaster_sky", upper_mat="plaster_blue",
         accent="teal", sign_bg="teal", awn="awning_blue", kind="cyber", upper=2, frame="white", tank=True),
    dict(id="SW_General", sign="sign_shop_general", width=17.5, wall="plaster_mint", upper_mat="plaster_cream",
         accent="teal", sign_bg="darkgreen" if False else "green", awn="awning_green", kind="general", upper=1,
         frame="white", tank=True, mumty=True),
]


def build_sw_row(B):
    x0, x1, front_y, depth = -79.0, 9.6, -12.0, 16.0
    # forecourt on the north side (towards main road sidewalk at y=-10)
    B.box("SHOPS_SouthRow_Forecourt", "tile_shop_grey", ((x0 + x1) / 2, -11.0, 0.092), (x1 - x0 + 0.4, 2.0, 0.185),
          tile=2.4)
    B.box("SHOPS_SouthRow_Forecourt", "concrete", ((x0 + x1) / 2, -10.06, 0.09), (x1 - x0 + 0.4, 0.14, 0.20))
    shop_row(B, "SHOPS_SouthRow", x0, x1, front_y, depth, "north", [dict(s) for s in SW_ROW], ground_h=3.55)
    add_marker("MARKER_SouthRow", (-34.0, -10.8, 0.25), size=0.7)
