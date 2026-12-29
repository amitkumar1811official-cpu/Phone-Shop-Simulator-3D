"""Residential towers around town: Gokul Heights, Shanti, Ganpati, Sai, Balaji and Krishna apartments.
Each tower is generated from one spec: plinth, banded body, balconies, porch, rooftop sign, tanks,
mumty, solar panels, compound wall with gate and a small parking court."""
import math
import random
from town_lib import add_marker, add_light
from town_parts import (parapet, water_tank, potted_plant, dustbin, gate_pillar, tree, ac_outdoor_unit)
from town_facade import (face_box, facade_window, band_rect, balcony_south, balcony_east,
                         drain_pipe, railing_straight)
from town_vehicle import car, motorbike

NORM = {"south": (0, -1), "north": (0, 1), "east": (1, 0), "west": (-1, 0)}
FLOOR_H = 3.0
Z0 = 0.20


def _fw(B, ch, front, a, plane, z, w, h, **kw):
    if front in ("south", "north"):
        facade_window(B, ch, a, plane, z, w, h, front, **kw)
    else:
        facade_window(B, ch, plane, a, z, w, h, front, **kw)


def _fbox(B, ch, mat, front, a, plane, z, w, h, depth=0.05, out=0.0, tile=None):
    if front in ("south", "north"):
        face_box(B, ch, mat, a, plane, z, w, h, front, depth=depth, out=out, tile=tile)
    else:
        face_box(B, ch, mat, plane, a, z, w, h, front, depth=depth, out=out, tile=tile)


def _gate_leaf(B, ch, hinge, end, h=1.80, mat="navy", r=0.030):
    (x0, y0), (x1, y1) = hinge, end
    for hz in (0.13, h * 0.55, h - 0.07):
        B.tube(ch, mat, (x0, y0, hz), (x1, y1, hz), r * 1.2, sides=6)
    n = 8
    for i in range(n + 1):
        t = i / n
        px, py = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        B.tube(ch, mat, (px, py, 0.11), (px, py, h - 0.05), r, sides=6)
    B.tube(ch, mat, (x0, y0, 0.02), (x0, y0, h + 0.06), r * 1.7, sides=6)
    for i in range(5):
        t = i / 4
        px, py = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        B.box(ch, "gold", (px, py, h + 0.07), (0.055, 0.055, 0.16), rot=(0, 0.785, 0))


def _compound(B, ch, plot, front, gate, h=1.45, mat="brick_red", cap="concrete",
              pillar_mat="plaster_cream", gate_h=2.25, z=0.0):
    x0, x1, y0, y1 = plot
    t = 0.24
    gx0, gx1 = gate
    # wall runs: list of (x0,x1,y0,y1) strips
    segs = []
    if front == "south":
        if gx0 > x0 + 0.05:
            segs.append((x0, gx0, y0, y0))
        if x1 > gx1 + 0.05:
            segs.append((gx1, x1, y0, y0))
        segs += [(x0, x1, y1, y1), (x0, x0, y0, y1), (x1, x1, y0, y1)]
    elif front == "north":
        if gx0 > x0 + 0.05:
            segs.append((x0, gx0, y1, y1))
        if x1 > gx1 + 0.05:
            segs.append((gx1, x1, y1, y1))
        segs += [(x0, x1, y0, y0), (x0, x0, y0, y1), (x1, x1, y0, y1)]
    elif front == "east":
        if gx0 > y0 + 0.05:
            segs.append((x1, x1, y0, gx0))
        if y1 > gx1 + 0.05:
            segs.append((x1, x1, gx1, y1))
        segs += [(x0, x0, y0, y1), (x0, x1, y0, y0), (x0, x1, y1, y1)]
    else:
        if gx0 > y0 + 0.05:
            segs.append((x0, x0, y0, gx0))
        if y1 > gx1 + 0.05:
            segs.append((x0, x0, gx1, y1))
        segs += [(x1, x1, y0, y1), (x0, x1, y0, y0), (x0, x1, y1, y1)]
    for (sx0, sx1, sy0, sy1) in segs:
        if abs(sx1 - sx0) < 1e-6:
            cy = (sy0 + sy1) / 2
            L = sy1 - sy0
            B.box(ch, mat, (sx0, cy, z + h / 2), (t, L, h), tile=2.0)
            B.box(ch, cap, (sx0, cy, z + h + 0.045), (t + 0.09, L + 0.04, 0.09))
        else:
            cx = (sx0 + sx1) / 2
            L = sx1 - sx0
            B.box(ch, mat, (cx, sy0, z + h / 2), (L, t, h), tile=2.0)
            B.box(ch, cap, (cx, sy0, z + h + 0.045), (L + 0.04, t + 0.09, 0.09))
        # pillars along the run
        if abs(sx1 - sx0) < 1e-6:
            L = sy1 - sy0
            n = max(2, int(round(L / 4.8)) + 1)
            for i in range(n):
                py = sy0 + (sy1 - sy0) * i / (n - 1)
                B.box(ch, pillar_mat, (sx0, py, z + (h + 0.30) / 2), (0.42, 0.42, h + 0.30))
                B.box(ch, cap, (sx0, py, z + h + 0.33), (0.52, 0.52, 0.10))
        else:
            L = sx1 - sx0
            n = max(2, int(round(L / 4.8)) + 1)
            for i in range(n):
                px = sx0 + (sx1 - sx0) * i / (n - 1)
                B.box(ch, pillar_mat, (px, sy0, z + (h + 0.30) / 2), (0.42, 0.42, h + 0.30))
                B.box(ch, cap, (px, sy0, z + h + 0.33), (0.52, 0.52, 0.10))
    # gate pillars + open leaves
    if front in ("south", "north"):
        py = y0 if front == "south" else y1
        for gx in (gx0, gx1):
            gate_pillar(B, ch, gx, py, z, h=gate_h, mat=pillar_mat, lamp=True)
        sgn = 1.0 if front == "south" else -1.0
        _gate_leaf(B, ch, (gx0 + 0.26, py), (gx0 + 0.26, py + sgn * 1.75))
        _gate_leaf(B, ch, (gx1 - 0.26, py), (gx1 - 0.26, py + sgn * 1.75))
    else:
        px = x1 if front == "east" else x0
        for gy in (gx0, gx1):
            gate_pillar(B, ch, px, gy, z, h=gate_h, mat=pillar_mat, lamp=True)
        sgn = -1.0 if front == "east" else 1.0
        _gate_leaf(B, ch, (px, gx0 + 0.26), (px + sgn * 1.75, gx0 + 0.26))
        _gate_leaf(B, ch, (px, gx1 - 0.26), (px + sgn * 1.75, gx1 - 0.26))
    # small brass name plate on one gate pillar
    if front in ("south", "north"):
        px, py = gx0, (y0 if front == "south" else y1)
        _fbox(B, ch, "brass", front, px, py, 1.55, 0.26, 0.42, depth=0.03, out=0.27)
    else:
        py, px = gx0, (x1 if front == "east" else x0)
        _fbox(B, ch, "brass", front, py, px, 1.55, 0.26, 0.42, depth=0.03, out=0.27)


def _roof_sign(B, ch, tex, front, a_c, plane, zr, w, hindi, tag, band=0.62, posts=4):
    h = w / 2.0
    zc = zr + 0.60 + h / 2.0
    n = NORM[front]
    # place the panel 0.32 m outside the wall face
    if front in ("south", "north"):
        center = (a_c, plane + n[1] * 0.32, zc)
    else:
        center = (plane + n[0] * 0.32, a_c, zc)
    from town_parts import bilingual_sign
    bilingual_sign(B, ch, tex, center, w, h, facing=front, backing="navy", hindi=hindi,
                   hindi_band=band, hindi_size=band * 0.72, hindi_mat="hindi_white",
                   trim="gold", trim_t=0.065)
    # posts + rails + rear struts
    offs = [(-0.38, 0.0), (-0.13, 0.0), (0.13, 0.0), (0.38, 0.0)]
    if posts == 2:
        offs = [(-0.36, 0.0), (0.36, 0.0)]
    top = zc + h / 2.0 + band + 0.18
    for (fr, _) in offs:
        a = a_c + fr * w
        if front in ("south", "north"):
            px, py = a, plane + n[1] * 0.14
        else:
            px, py = plane + n[0] * 0.14, a
        B.tube(ch, "metal_dark", (px, py, zr - 0.05), (px, py, top), 0.085, sides=8)
        # rear brace to the roof
        if front in ("south", "north"):
            B.tube(ch, "metal_dark", (px, py, top - 0.35), (a, plane - n[1] * 1.45, zr + 0.15), 0.045, sides=6)
        else:
            B.tube(ch, "metal_dark", (px, py, top - 0.35), (plane - n[0] * 1.45, a, zr + 0.15), 0.045, sides=6)
    for rz in (zc - h * 0.34, zc + h * 0.34, zc + h * 0.5 + band * 0.5):
        if front in ("south", "north"):
            B.box(ch, "metal_dark", (a_c, plane + n[1] * 0.14, rz), (w * 0.82, 0.09, 0.08))
        else:
            B.box(ch, "metal_dark", (plane + n[0] * 0.14, a_c, rz), (0.09, w * 0.82, 0.08))
    # floodlights under the board
    for s in (-0.3, 0.3):
        a = a_c + s * w
        if front in ("south", "north"):
            p = (a, plane + n[1] * 0.55, zr + 0.55)
        else:
            p = (plane + n[0] * 0.55, a, zr + 0.55)
        B.box(ch, "metal_dark", p, (0.34, 0.34, 0.16))
        B.box(ch, "emit_warm", (p[0], p[1], p[2] - 0.085), (0.28, 0.28, 0.03))
    add_marker(f"LIGHT_{tag}_Sign", (center[0], center[1], zr + 0.5), col_name="12_LightPositions", size=0.3, display="SPHERE")


def _apartment(B, tag, spec):
    tex = spec["tex"]
    hindi = spec["hindi"]
    front = spec["front"]
    nfl = spec["floors"]
    wall, band, accent = spec["wall"], spec["band"], spec["accent"]
    rail = spec.get("rail", "metal_dark")
    glass = spec.get("glass", "glass_blue")
    px0, px1, py0, py1 = spec["plot"]
    bx0, bx1, by0, by1 = spec["bld"]
    dx, dy = bx1 - bx0, by1 - by0
    cx, cy = (bx0 + bx1) / 2, (by0 + by1) / 2
    zb = Z0 + nfl * FLOOR_H
    zr = zb + 0.18
    n = NORM[front]
    if front == "south":
        plane, a0, a1 = by0, bx0, bx1
    elif front == "north":
        plane, a0, a1 = by1, bx0, bx1
    elif front == "east":
        plane, a0, a1 = bx1, by0, by1
    else:
        plane, a0, a1 = bx0, by0, by1
    a_c = (a0 + a1) / 2
    ent_a = spec["ent"]
    gate = spec["gate"]
    body = f"APT_{tag}_Body"
    trim = f"APT_{tag}_Trim"

    # -------------------------------------------------------------- plot, plinth, body
    B.box(f"APT_{tag}_Plot", "concrete", ((px0 + px1) / 2, (py0 + py1) / 2, 0.05), (px1 - px0, py1 - py0, 0.10), tile=3.0)
    B.box(f"APT_{tag}_Plot", "grass", ((px0 + px1) / 2, (py0 + py1) / 2, 0.108), (px1 - px0 - 1.6, py1 - py0 - 1.6, 0.02), tile=6.0)
    B.box(f"APT_{tag}_Plot", "concrete", (cx, cy, 0.10), (dx + 2.4, dy + 2.4, 0.20), tile=3.0)
    B.box(body, wall, (cx, cy, (Z0 + zb) / 2), (dx, dy, zb - Z0), tile=3.0)
    # corner pilasters + floor bands
    for (px, py) in ((bx0, by0), (bx1, by0), (bx0, by1), (bx1, by1)):
        B.box(body, band, (px, py, (Z0 + zb) / 2), (0.56, 0.56, zb - Z0), tile=2.0)
        B.box(body, accent, (px, py, zb - 0.22), (0.62, 0.62, 0.22))
    for f in range(nfl + 1):
        z = Z0 + f * FLOOR_H
        hh = 0.32 if f == 0 else 0.24
        band_rect(B, trim, band, bx0, bx1, by0, by1, z, hh, out=0.075, tile=2.0)
        if f > 0:
            band_rect(B, trim, accent, bx0, bx1, by0, by1, z + 0.17, 0.075, out=0.105)
    band_rect(B, trim, "concrete", bx0, bx1, by0, by1, zb - 0.05, 0.20, out=0.14, tile=2.0)

    # -------------------------------------------------------------- porch + door
    por = f"APT_{tag}_Porch"
    _fbox(B, por, band, front, ent_a, plane, Z0 + 2.64, 4.10, 1.50, depth=1.50, out=0.75, tile=2.0)
    _fbox(B, por, accent, front, ent_a, plane, Z0 + 2.585, 4.14, 0.05, depth=1.52, out=0.76)
    for s in (-1, 1):
        _fbox(B, por, band, front, ent_a + s * 1.62, plane, Z0 + 1.30, 0.28, 2.56, depth=0.28, out=1.32, tile=2.0)
        _fbox(B, por, "concrete", front, ent_a + s * 1.62, plane, 0.10, 0.44, 0.20, depth=0.44, out=1.32)
    for s in (-1, 1):
        _fbox(B, por, "emit_warm", front, ent_a + s * 0.75, plane, Z0 + 2.52, 0.55, 0.06, depth=0.55, out=0.65)
    _fbox(B, por, "darkbrown", front, ent_a, plane, Z0 + 1.17, 2.35, 2.34, depth=0.10, out=0.05)
    for s in (-1, 1):
        _fbox(B, por, glass, front, ent_a + s * 0.56, plane, Z0 + 1.55, 0.95, 1.10, depth=0.02, out=0.115)
        _fbox(B, por, "darkbrown", front, ent_a + s * 0.56, plane, Z0 + 1.55, 0.06, 1.16, depth=0.03, out=0.125)
        _fbox(B, por, "chrome", front, ent_a + s * 0.10, plane, Z0 + 1.15, 0.035, 0.30, depth=0.05, out=0.14)
    _fbox(B, por, "gold", front, ent_a, plane, Z0 + 2.37, 2.42, 0.045, depth=0.12, out=0.07)
    # steps
    for k, (o, zz, hh, ww) in enumerate(((0.28, 0.055, 0.11, 4.30), (0.78, 0.028, 0.055, 4.30))):
        _fbox(B, por, "concrete", front, ent_a, plane, zz, ww, hh, depth=0.52, out=o, tile=2.0)
    # entrance name board above the porch
    bw = min(4.0, spec.get("ent_board", 3.6))
    _fbox(B, f"APT_{tag}_EntrySign", "navy", front, ent_a, plane, Z0 + 3.28, bw + 0.22, bw / 2 + 0.22, depth=0.16, out=0.06)
    _fbox(B, f"APT_{tag}_EntrySign", tex, front, ent_a, plane, Z0 + 3.28, bw, bw / 2, depth=0.004, out=0.145)
    _fbox(B, f"APT_{tag}_EntrySign", "gold", front, ent_a, plane, Z0 + 3.28 + bw / 4 + 0.13, bw + 0.30, 0.05, depth=0.18, out=0.06)
    _fbox(B, f"APT_{tag}_EntrySign", "gold", front, ent_a, plane, Z0 + 3.28 - bw / 4 - 0.13, bw + 0.30, 0.05, depth=0.18, out=0.06)

    # -------------------------------------------------------------- windows (front)
    bal_cols = spec["bal"]
    bal_w = spec["bal_w"]
    bal_floors = spec.get("bal_floors", tuple(range(1, nfl)))
    occupied = [(c - bal_w / 2 - 0.85, c + bal_w / 2 + 0.85) for c in bal_cols]
    for f in range(1, nfl):
        zc = Z0 + f * FLOOR_H + 1.64
        for c in bal_cols:
            # balcony door behind each balcony
            _fbox(B, f"APT_{tag}_Doors", "darkbrown", front, c, plane, zc, 1.55, 2.14, depth=0.10, out=0.04)
            _fbox(B, f"APT_{tag}_Doors", glass, front, c, plane, zc + 0.02, 1.33, 1.88, depth=0.02, out=0.10)
            _fbox(B, f"APT_{tag}_Doors", "darkbrown", front, c, plane, zc + 0.02, 0.06, 1.92, depth=0.03, out=0.112)
            _fbox(B, f"APT_{tag}_Doors", "chrome", front, c + 0.55, plane, zc - 0.05, 0.03, 0.22, depth=0.04, out=0.125)
        cands = [a0 + 2.05, a1 - 2.05] + [(bal_cols[i] + bal_cols[i + 1]) / 2 for i in range(len(bal_cols) - 1)]
        for a in cands:
            if all(not (lo < a < hi) for lo, hi in occupied):
                _fw(B, f"APT_{tag}_Windows", front, a, plane, zc, 1.50, 1.55, frame="white", glass=glass,
                    bars=False, transom=True, sill=True, sill_mat="concrete")
    # ground floor front windows (outside the porch)
    for s in (-1, 1):
        a = ent_a + s * 3.7
        if a0 + 1.0 < a < a1 - 1.0:
            _fw(B, f"APT_{tag}_Windows", front, a, plane, Z0 + 1.52, 1.55, 1.55, frame="white", glass=glass,
                bars=True, transom=True, sill=True, sill_mat="concrete", bar_mat=accent)

    # -------------------------------------------------------------- balconies
    for c in bal_cols:
        for f in bal_floors:
            z = Z0 + f * FLOOR_H
            if front in ("south", "north"):
                balcony_south(B, f"APT_{tag}_Balconies", c, plane, z, bal_w, depth=1.02,
                              facing=front, mat="concrete", rail=rail, rail_h=0.96)
                by = plane + n[1] * 0.93
                B.box(f"APT_{tag}_Balconies", band, (c, by, z + 0.29), (bal_w - 0.16, 0.06, 0.50))
                B.box(f"APT_{tag}_Balconies", accent, (c, by, z - 0.005), (bal_w - 0.08, 0.10, 0.10))
            else:
                balcony_east(B, f"APT_{tag}_Balconies", plane, c, z, bal_w, depth=1.02,
                             facing=front, mat="concrete", rail=rail, rail_h=0.96)
                bx2 = plane + n[0] * 0.93
                B.box(f"APT_{tag}_Balconies", band, (bx2, c, z + 0.29), (0.06, bal_w - 0.16, 0.50))
                B.box(f"APT_{tag}_Balconies", accent, (bx2, c, z - 0.005), (0.10, bal_w - 0.08, 0.10))
            if (f + int(c)) % 2 == 0:
                pa = c + bal_w / 2 - 0.55
                if front in ("south", "north"):
                    pp = (pa, plane + n[1] * 0.62, z + 0.06)
                else:
                    pp = (plane + n[0] * 0.62, pa, z + 0.06)
                potted_plant(B, f"APT_{tag}_BalconyPlants", pp[0], pp[1], pp[2], 0.85, "green", int(abs(c) * 7 + f))
            # drying clothes on some balconies
            if f == 2 and c == bal_cols[len(bal_cols) // 2]:
                for i, col in enumerate(("fabric_teal", "white", "fabric_maroon", "fabric_yellow")):
                    aa = c - bal_w / 2 + 0.6 + i * (bal_w - 1.2) / 3
                    if front in ("south", "north"):
                        B.box(f"APT_{tag}_Clothes", col, (aa, plane + n[1] * 0.55, z + 1.42), (0.42, 0.02, 0.72))
                    else:
                        B.box(f"APT_{tag}_Clothes", col, (plane + n[0] * 0.55, aa, z + 1.42), (0.02, 0.42, 0.72))
                if front in ("south", "north"):
                    B.tube(f"APT_{tag}_Clothes", "metal_dark", (c - bal_w / 2 + 0.4, plane + n[1] * 0.55, z + 1.82),
                           (c + bal_w / 2 - 0.4, plane + n[1] * 0.55, z + 1.82), 0.015, sides=5)
                else:
                    B.tube(f"APT_{tag}_Clothes", "metal_dark", (plane + n[0] * 0.55, c - bal_w / 2 + 0.4, z + 1.82),
                           (plane + n[0] * 0.55, c + bal_w / 2 - 0.4, z + 1.82), 0.015, sides=5)

    # -------------------------------------------------------------- side / rear windows
    others = []
    if front in ("south", "north"):
        others = [("west", bx0, by0, by1), ("east", bx1, by0, by1), ("south" if front == "north" else "north", by0 if front == "north" else by1, bx0, bx1)]
    else:
        others = [("north", by1, bx0, bx1), ("south", by0, bx0, bx1), ("west" if front == "east" else "east", bx0 if front == "east" else bx1, by0, by1)]
    for (face, pcoord, lo, hi) in others:
        L = hi - lo
        cnt = max(2, int((L - 2.6) / 3.6) + 1)
        for f in range(nfl):
            zc = Z0 + f * FLOOR_H + 1.60
            for i in range(cnt):
                a = lo + 1.5 + (L - 3.0) * (i / (cnt - 1) if cnt > 1 else 0.5)
                _fw(B, f"APT_{tag}_SideWin", face, a, pcoord, zc, 1.28, 1.42, frame="white",
                    glass="glass_dark" if face in ("north", "south") else glass, bars=(f == 0),
                    transom=False, sill=True, sill_mat="concrete", bar_mat=accent)

    # -------------------------------------------------------------- roof
    ro = f"APT_{tag}_Roof"
    B.box(ro, "roof_concrete", (cx, cy, zb + 0.09), (dx + 0.55, dy + 0.55, 0.18), tile=4.0)
    parapet(B, ro, bx0 - 0.2, bx1 + 0.2, by0 - 0.2, by1 + 0.2, zr, band, h=0.88, t=0.16)
    B.box(ro, "concrete", (cx, cy, zr + 0.88), (dx + 0.75, dy + 0.75, 0.07)) if False else None
    # mumty + lift machine room at the rear corner
    if front == "south":
        mx, my = bx1 - 3.3, by1 - 3.0
    elif front == "north":
        mx, my = bx1 - 3.3, by0 + 3.0
    elif front == "east":
        mx, my = bx0 + 3.0, by1 - 3.3
    else:
        mx, my = bx1 - 3.0, by1 - 3.3
    B.box(f"APT_{tag}_Mumty", wall, (mx, my, zr + 1.20), (3.2, 2.8, 2.40), tile=3.0)
    B.box(f"APT_{tag}_Mumty", "roof_concrete", (mx, my, zr + 2.48), (3.6, 3.2, 0.16), tile=3.0)
    if front in ("south", "north"):
        B.box(f"APT_{tag}_Mumty", "darkbrown", (mx, my - 1.42, zr + 0.98), (1.0, 0.07, 1.95))
        B.box(f"APT_{tag}_Mumty", "chrome", (mx + 0.30, my - 1.46, zr + 0.98), (0.04, 0.04, 0.14))
    else:
        B.box(f"APT_{tag}_Mumty", "darkbrown", (mx - 1.62, my, zr + 0.98), (0.07, 1.0, 1.95))
    B.box(f"APT_{tag}_Mumty", "lightgrey", (mx + 2.0, my + 0.9, zr + 0.78), (2.0, 1.7, 1.45))
    B.cyl(f"APT_{tag}_Mumty", "metal_dark", (mx + 2.0, my + 0.9, zr + 1.52), 0.52, 0.13, sides=12)
    # water tanks, solar, antennas
    t1 = (bx0 + 2.6, by1 - 2.6) if front == "south" else (bx0 + 2.6, by0 + 2.6)
    t2 = (t1[0] + 3.0, t1[1])
    water_tank(B, f"APT_{tag}_RoofTop", t1[0], t1[1], zr, "black", r=1.05, h=1.55)
    water_tank(B, f"APT_{tag}_RoofTop", t2[0], t2[1], zr, "black", r=1.05, h=1.55)
    for k in range(2):
        sx = cx - 2.0 + k * 2.3
        sy = cy + 1.0
        for dy2 in (-0.85, 0.85):
            B.box(f"APT_{tag}_RoofTop", "metal_dark", (sx, sy + dy2, zr + 0.34), (0.06, 0.06, 0.66))
        B.box(f"APT_{tag}_RoofTop", "solar", (sx, sy, zr + 0.72), (1.85, 1.75, 0.055), rot=(0.40, 0, 0))
    # antenna
    ax, ay = cx + 1.4, by0 + 3.4 if front == "south" else by1 - 3.4
    B.tube(f"APT_{tag}_RoofTop", "metal_steel", (ax, ay, zr), (ax, ay, zr + 3.3), 0.035, sides=6)
    for k in range(4):
        B.tube(f"APT_{tag}_RoofTop", "metal_steel", (ax - 0.55, ay, zr + 2.4 + k * 0.22),
               (ax + 0.55, ay, zr + 2.4 + k * 0.22), 0.012, sides=4)
    # rooftop name board
    _roof_sign(B, f"APT_{tag}_Sign", tex, front, a_c, plane, zr, spec["sign_w"], hindi, tag, band=0.60)
    add_marker(f"MARKER_{tag}_Sign", (a_c if front in ("south", "north") else plane + n[0] * 0.5,
                                      plane + n[1] * 0.5 if front in ("south", "north") else a_c, zr + 3.6), size=0.6)

    # -------------------------------------------------------------- ACs, drain pipes, garden
    ac = f"APT_{tag}_Extras"
    for (face, pcoord, a) in (("west", bx0, by0 + 3.2), ("east", bx1, by0 + 3.2),
                              ("west", bx0, by1 - 3.2), ("east", bx1, by1 - 3.2)):
        for zz in (2.35, 5.35):
            ac_outdoor_unit(B, ac, pcoord - 0.20 if face == "west" else pcoord + 0.20, a, zz, face)
    for (px, py) in ((bx0 - 0.06, by0 - 0.06), (bx1 + 0.06, by0 - 0.06)):
        drain_pipe(B, ac, px, py, Z0, zr - 0.1, "lightgrey", 0.055)
    for s in (-1, 1):
        a = ent_a + s * 2.55
        if front in ("south", "north"):
            potted_plant(B, ac, a, plane + n[1] * 1.75, 0.14, 1.35, "green", int(abs(a)) + s)
        else:
            potted_plant(B, ac, plane + n[0] * 1.75, a, 0.14, 1.35, "green", int(abs(a)) + s)
    # front garden trees near the plot corners
    for (tx, ty) in ((px0 + 1.7, py0 + 1.7), (px1 - 1.7, py0 + 1.7)):
        tree(B, f"APT_{tag}_Garden", tx, ty, kind=spec.get("tree", "neem"), scale=0.95, seed=int(abs(tx)) + 5, base_z=0.10)

    # -------------------------------------------------------------- compound, gate, parking
    _compound(B, f"APT_{tag}_Walls", spec["plot"], front, gate, h=spec.get("wall_h", 1.45),
              mat=spec.get("wall_mat", "brick_red"), pillar_mat=band)
    gate_c = (gate[0] + gate[1]) / 2
    pk = f"APT_{tag}_Parking"
    if front in ("south", "north"):
        gs = 1.0 if front == "south" else -1.0
        B.box(pk, "concrete_dark", ((gate[0] + gate[1]) / 2, plane + gs * (spec["setback"] / 2), 0.145),
              (gate[1] - gate[0] - 0.5, spec["setback"] - 0.2, 0.03), tile=3.0)
        B.box(pk, "concrete", (ent_a, plane + gs * (spec["setback"] / 2 + 0.8), 0.147), (2.4, spec["setback"] + 1.6, 0.032), tile=2.0)
        for s in (-1, 1):
            pa = ent_a + s * 3.15
            if px0 + 1.4 < pa < px1 - 1.4:
                car(B, pk, pa, plane + gs * 3.0, yaw=(math.pi / 2 if front == "south" else -math.pi / 2),
                    color=spec["cars"][0 if s < 0 else 1], style="sedan", z=0.16)
                for k in (-1, 1):
                    B.box(pk, "road_white", (pa + k * 1.16, plane + gs * 2.4, 0.162), (0.09, 4.6, 0.012))
        for s in (-1, 1):
            bx = (px0 + 1.2) if s < 0 else (px1 - 1.2)
            motorbike(B, pk, bx, plane + gs * 1.35, yaw=math.pi / 2, color=spec["cars"][2], z=0.16)
    else:
        gs = 1.0 if front == "east" else -1.0
        B.box(pk, "concrete_dark", (plane + gs * (spec["setback"] / 2), (gate[0] + gate[1]) / 2, 0.145),
              (spec["setback"] - 0.2, gate[1] - gate[0] - 0.5, 0.03), tile=3.0)
        B.box(pk, "concrete", (plane + gs * (spec["setback"] / 2 + 0.8), ent_a, 0.147), (spec["setback"] + 1.6, 2.4, 0.032), tile=2.0)
        for s in (-1, 1):
            pa = ent_a + s * 3.15
            if py0 + 1.4 < pa < py1 - 1.4:
                car(B, pk, plane + gs * 3.0, pa, yaw=(math.pi if front == "east" else 0.0),
                    color=spec["cars"][0 if s < 0 else 1], style="sedan", z=0.16)
                for k in (-1, 1):
                    B.box(pk, "road_white", (plane + gs * 2.4, pa + k * 1.16, 0.162), (4.6, 0.09, 0.012))
        for s in (-1, 1):
            by = (py0 + 1.2) if s < 0 else (py1 - 1.2)
            motorbike(B, pk, plane + gs * 1.35, by, yaw=0.0, color=spec["cars"][2], z=0.16)
    dustbin(B, f"APT_{tag}_Parking", gate[0] + 0.55, (py0 + 1.0) if front == "south" else (py1 - 1.0), 0.14, "green")

    # -------------------------------------------------------------- markers & preview lights
    if front in ("south", "north"):
        ep = (ent_a, plane + n[1] * 2.0, 0.22)
        gp = (gate_c, (py0 if front == "south" else py1), 0.22)
    else:
        ep = (plane + n[0] * 2.0, ent_a, 0.22)
        gp = ((px0 if front == "west" else px1), gate_c, 0.22)
    add_marker(f"MARKER_{tag}_Entrance", ep, size=0.75, display="ARROWS")
    add_marker(f"MARKER_{tag}_Gate", gp, size=0.65)
    add_marker(f"MARKER_{tag}_Parking", (cx, cy, 0.12), size=0.5)
    add_marker(f"MARKER_{tag}_Roof", (cx, cy, zr + 0.3), size=0.5)
    add_marker(f"MARKER_{tag}_Name", (a_c, plane, Z0 + 3.3) if front in ("south", "north") else (plane, a_c, Z0 + 3.3), size=0.45)
    add_light(f"PL_{tag}_Entrance", (ep[0], ep[1], 2.6), energy=280, color=(1.0, 0.87, 0.70), radius=0.45)
    add_light(f"PL_{tag}_Gate", (gp[0], gp[1], 2.7), energy=180, color=(1.0, 0.84, 0.64), radius=0.4)


SPECS = [
    dict(tag="Gokul", tex="sign_gokul", hindi="गोकुल हाइट्स", front="south",
         plot=(-142.0, -98.0, 40.0, 68.0), bld=(-140.0, -100.0, 45.5, 66.5), floors=5,
         wall="plaster_sand", band="plaster_cream", accent="blue", rail="navy", glass="glass_blue",
         ent=-115.0, gate=(-117.6, -112.4), bal=(-130.0, -120.0, -110.0), bal_w=5.8, sign_w=8.8,
         setback=5.5, cars=["white", "skyblue", "red"], tree="neem", wall_mat="brick_red", ent_board=3.6),
    dict(tag="Shanti", tex="sign_shanti", hindi="शांति रेज़ीडेंसी", front="south",
         plot=(-140.0, -98.0, 13.0, 31.5), bld=(-138.0, -100.0, 19.2, 30.8), floors=4,
         wall="plaster_mint", band="plaster_cream", accent="green", rail="metal_dark", glass="glass_blue",
         ent=-114.25, gate=(-116.6, -111.9), bal=(-128.5, -119.0, -109.5), bal_w=5.6, sign_w=8.0,
         setback=6.2, cars=["white", "red", "navy"], tree="gulmohar", wall_mat="plaster_mint", ent_board=3.4),
    dict(tag="Ganpati", tex="sign_ganpati", hindi="गणपति रेज़ीडेंसी", front="east",
         plot=(-142.0, -98.0, -64.0, -44.0), bld=(-140.0, -104.0, -61.5, -46.5), floors=5,
         wall="plaster_peach", band="plaster_cream", accent="orange", rail="metal_dark", glass="glass_blue",
         ent=-54.0, gate=(-56.6, -51.4), bal=(-58.5, -49.5), bal_w=4.2, sign_w=8.2,
         setback=6.0, cars=["white", "lightgrey", "red"], tree="ashoka", wall_mat="brick_red", ent_board=3.2),
    dict(tag="Sai", tex="sign_sai", hindi="साईं रेज़ीडेंसी", front="south",
         plot=(59.5, 88.0, 12.5, 30.5), bld=(62.0, 86.5, 18.4, 29.8), floors=4,
         wall="plaster_lavender", band="plaster_white", accent="purple", rail="metal_dark", glass="glass_blue",
         ent=74.25, gate=(70.9, 77.4), bal=(68.6, 79.9), bal_w=7.0, sign_w=7.6,
         setback=5.9, cars=["skyblue", "white", "yellow"], tree="neem", wall_mat="plaster_pink", ent_board=3.4),
    dict(tag="Balaji", tex="sign_balaji", hindi="बालाजी होम्स", front="south",
         plot=(27.0, 50.0, 38.5, 62.0), bld=(28.5, 48.2, 44.3, 60.5), floors=4,
         wall="plaster_ochre", band="plaster_cream", accent="terracotta", rail="metal_dark", glass="glass_blue",
         ent=38.35, gate=(35.9, 40.8), bal=(33.4, 43.3), bal_w=6.6, sign_w=7.8,
         setback=5.8, cars=["white", "orange", "red"], tree="gulmohar", wall_mat="brick_red", ent_board=3.2),
    dict(tag="Krishna", tex="sign_krishna", hindi="कृष्णा अपार्टमेंट्स", front="south",
         plot=(55.0, 88.0, 38.5, 68.0), bld=(58.0, 85.5, 46.5, 66.5), floors=5,
         wall="plaster_sky", band="plaster_white", accent="navy", rail="navy", glass="glass_blue",
         ent=67.4, gate=(64.9, 70.0), bal=(63.0, 71.75, 80.5), bal_w=5.0, sign_w=8.6,
         setback=8.0, cars=["navy", "white", "skyblue"], tree="neem", wall_mat="plaster_sand", ent_board=3.4),
]


def build_apartments(B):
    for spec in SPECS:
        _apartment(B, spec["tag"], spec)

