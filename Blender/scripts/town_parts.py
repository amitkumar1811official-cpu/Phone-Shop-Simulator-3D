"""Reusable architectural + street furniture builders for the Indian town map."""
import math
import random
from town_lib import get_mat, add_marker, add_light, hindi_text, PLAIN

FACE_NORMALS = {
    "south": (0, -1, 0), "north": (0, 1, 0), "east": (1, 0, 0), "west": (-1, 0, 0),
    "up": (0, 0, 1), "down": (0, 0, -1),
}


# ---------------------------------------------------------------------------
# Walls & windows
# ---------------------------------------------------------------------------
def wall_with_openings(B, chunk, mat, axis, const, a0, a1, z0, z1, thick, openings=(), tile=None):
    """Wall running along X (axis='x', centered at y=const) or Y (axis='y', x=const).
    openings: [(oa0, oa1, oz0, oz1), ...] cut cleanly through the wall."""
    cur = a0
    for (oa0, oa1, oz0, oz1) in sorted(openings, key=lambda o: o[0]):
        oa0 = max(a0, min(a1, oa0))
        oa1 = max(a0, min(a1, oa1))
        if oa0 > cur + 1e-4:
            _wall_seg(B, chunk, mat, axis, const, cur, oa0, z0, z1, thick, tile)
        if oz0 > z0 + 1e-4:
            _wall_seg(B, chunk, mat, axis, const, oa0, oa1, z0, oz0, thick, tile)
        if oz1 < z1 - 1e-4:
            _wall_seg(B, chunk, mat, axis, const, oa0, oa1, oz1, z1, thick, tile)
        cur = max(cur, oa1)
    if cur < a1 - 1e-4:
        _wall_seg(B, chunk, mat, axis, const, cur, a1, z0, z1, thick, tile)


def _wall_seg(B, chunk, mat, axis, const, a0, a1, z0, z1, thick, tile=None):
    if a1 - a0 < 0.01 or z1 - z0 < 0.01:
        return
    if axis == "x":
        B.box(chunk, mat, ((a0 + a1) / 2, const, (z0 + z1) / 2), (a1 - a0, thick, z1 - z0), tile=tile)
    else:
        B.box(chunk, mat, (const, (a0 + a1) / 2, (z0 + z1) / 2), (thick, a1 - a0, z1 - z0), tile=tile)


def window_x(B, chunk, x, y, z, w, h, glass="glass", frame="white", bars=True, sill=True,
             transom=True, sill_mat="concrete"):
    """Window in a wall running along X (at y). z is centre height."""
    fw = 0.075
    d = 0.26
    # glass pane
    B.box(chunk, glass, (x, y, z), (w - 0.08, 0.035, h - 0.08), skip=("b", "t"))
    # outer frame
    B.box(chunk, frame, (x, y, z + h / 2 - fw / 2), (w, d, fw))
    B.box(chunk, frame, (x, y, z - h / 2 + fw / 2), (w, d, fw))
    B.box(chunk, frame, (x - w / 2 + fw / 2, y, z), (fw, d, h))
    B.box(chunk, frame, (x + w / 2 - fw / 2, y, z), (fw, d, h))
    # mullion + transom
    B.box(chunk, frame, (x, y, z), (fw * 0.8, d * 0.85, h - 2 * fw))
    if transom and h > 1.25:
        B.box(chunk, frame, (x, y, z + h * 0.22), (w - 2 * fw, d * 0.8, fw * 0.7))
    if bars:
        n = max(2, int(w / 0.18))
        for i in range(1, n):
            bx = x - w / 2 + i * w / n
            if abs(bx - x) < 0.06:
                continue
            B.box(chunk, frame if frame != "white" else "darkgrey", (bx, y - 0.09, z), (0.022, 0.022, h - 0.06))
    if sill:
        B.box(chunk, sill_mat, (x, y - (0.10 if True else 0), z - h / 2 - 0.06), (w + 0.22, d + 0.12, 0.09))


def window_y(B, chunk, x, y, z, w, h, glass="glass", frame="white", bars=True, sill=True,
             transom=True, sill_mat="concrete"):
    """Window in a wall running along Y (at x). w measured along Y."""
    fw = 0.075
    d = 0.26
    B.box(chunk, glass, (x, y, z), (0.035, w - 0.08, h - 0.08), skip=("b", "t"))
    B.box(chunk, frame, (x, y, z + h / 2 - fw / 2), (d, w, fw))
    B.box(chunk, frame, (x, y, z - h / 2 + fw / 2), (d, w, fw))
    B.box(chunk, frame, (x, y - w / 2 + fw / 2, z), (d, fw, h))
    B.box(chunk, frame, (x, y + w / 2 - fw / 2, z), (d, fw, h))
    B.box(chunk, frame, (x, y, z), (d * 0.85, fw * 0.8, h - 2 * fw))
    if transom and h > 1.25:
        B.box(chunk, frame, (x, y, z + h * 0.22), (d * 0.8, w - 2 * fw, fw * 0.7))
    if bars:
        n = max(2, int(w / 0.18))
        for i in range(1, n):
            by = y - w / 2 + i * w / n
            if abs(by - y) < 0.06:
                continue
            B.box(chunk, "darkgrey", (x - 0.09, by, z), (0.022, 0.022, h - 0.06))
    if sill:
        B.box(chunk, sill_mat, (x, y, z - h / 2 - 0.06), (d + 0.12, w + 0.22, 0.09))


# ---------------------------------------------------------------------------
# Signs
# ---------------------------------------------------------------------------
def bilingual_sign(B, chunk, mat, center, w, h, facing="south", backing="navy", hindi=None,
                   hindi_band=0.0, hindi_size=None, hindi_mat="hindi_gold", trim=None, trim_t=0.06,
                   frame_mat=None, throw=0.12):
    """Signboard with backing, trim, optional upper Hindi band.
    center = centre of the whole sign at the wall surface (panel is slightly in front)."""
    cx, cy, cz = center
    nx, ny, nz = FACE_NORMALS[facing]
    total_h = h + hindi_band
    # backing box sits behind sign plane
    back_c = (cx - nx * 0.09, cy - ny * 0.09, cz)
    if facing in ("south", "north"):
        size = (w + 0.22, 0.18, total_h + 0.2)
    elif facing in ("east", "west"):
        size = (0.18, w + 0.22, total_h + 0.2)
    else:
        size = (w + 0.2, total_h + 0.2, 0.14)
    B.box(chunk, backing, back_c, size)
    # optional metal frame box around edge
    if trim:
        if facing in ("south", "north"):
            B.box(chunk, trim, (cx + nx * 0.02, cy + ny * 0.02, cz + total_h / 2 + 0.02), (w + 0.3, 0.22, trim_t))
            B.box(chunk, trim, (cx + nx * 0.02, cy + ny * 0.02, cz - total_h / 2 - 0.02), (w + 0.3, 0.22, trim_t))
            B.box(chunk, trim, (cx + nx * 0.02, cy + ny * 0.02, cz + total_h / 2), (0.06, 0.22, total_h))
            B.box(chunk, trim, (cx + nx * 0.02, cy + ny * 0.02, cz - total_h / 2), (0.06, 0.22, total_h))
        else:
            B.box(chunk, trim, (cx + nx * 0.02, cy + ny * 0.02, cz + total_h / 2 + 0.02), (0.22, w + 0.3, trim_t))
            B.box(chunk, trim, (cx + nx * 0.02, cy + ny * 0.02, cz - total_h / 2 - 0.02), (0.22, w + 0.3, trim_t))
    # main texture panel (lower part)
    main_c = (cx + nx * 0.025, cy + ny * 0.025, cz - hindi_band / 2.0)
    B.panel(chunk, mat, main_c, w, h, facing, offset=0.0)
    if hindi:
        hc = (cx + nx * 0.07, cy + ny * 0.07, cz + h / 2.0)
        hs = hindi_size if hindi_size else hindi_band * 0.62
        hindi_text(f"HINDI_{chunk}_{len([o for o in B.acc])}_{abs(hash((hindi, round(cx,1), round(cy,1)))) % 99999}",
                   hindi, hc, size=hs, facing=facing if facing in ("south", "north", "east", "west") else "south",
                   mat=hindi_mat)


def hoarding(B, chunk, base_center, w, h, facing, tex_mat, pole_h=6.0, poles=2, frame="metal_dark",
             clearance=0.8, support="poles", backing="metal_dark"):
    """Ground or rooftop billboard. base_center=(x,y,z_of_base)."""
    x, y, z = base_center
    nx, ny, _ = FACE_NORMALS[facing]
    top_z = z + clearance + pole_h + h / 2
    if support == "poles":
        for i in range(poles):
            t = (i + 0.5) / poles - 0.5
            if facing in ("south", "north"):
                px, py = x + t * w * 0.78, y - ny * 0.25
            else:
                px, py = x - nx * 0.25, y + t * w * 0.78
            B.tube(chunk, frame, (px, py, z), (px, py, z + clearance + pole_h + h * 0.3), 0.13, sides=8)
        # horizontal braces
        for zz in (z + clearance + pole_h * 0.55, z + clearance + pole_h):
            if facing in ("south", "north"):
                B.box(chunk, frame, (x, y - ny * 0.25, zz), (w * 0.8, 0.08, 0.08))
            else:
                B.box(chunk, frame, (x - nx * 0.25, y, zz), (0.08, w * 0.8, 0.08))
    else:
        for i in range(poles):
            t = (i + 0.5) / poles - 0.5
            if facing in ("south", "north"):
                px, py = x + t * w * 0.7, y
            else:
                px, py = x, y + t * w * 0.7
            B.box(chunk, frame, (px, py, z + clearance / 2), (0.14, 0.14, clearance + 0.2))
    c = (x - nx * 0.12, y - ny * 0.12, top_z)
    if facing in ("south", "north"):
        B.box(chunk, backing, c, (w + 0.25, 0.22, h + 0.25))
        B.box(chunk, "metal_steel", (x + nx * 0.02, y + ny * 0.02, z + clearance), (w + 0.35, 0.12, 0.12))
    else:
        B.box(chunk, backing, c, (0.22, w + 0.25, h + 0.25))
        B.box(chunk, "metal_steel", (x + nx * 0.02, y + ny * 0.02, z + clearance), (0.12, w + 0.35, 0.12))
    B.panel(chunk, tex_mat, (x, y, top_z), w, h, facing, offset=0.035)


def ac_outdoor_unit(B, chunk, x, y, z, facing="south"):
    """Split-AC outdoor unit mounted on wall or terrace. (x,y,z) is centre."""
    if facing in ("south", "north"):
        B.box(chunk, "lightgrey", (x, y, z), (0.95, 0.36, 0.68))
        B.panel(chunk, "ac_unit", (x, y, z), 0.9, 0.62, facing, offset=0.005)
        B.box(chunk, "metal_dark", (x, y, z - 0.38), (0.98, 0.42, 0.05))
    else:
        B.box(chunk, "lightgrey", (x, y, z), (0.36, 0.95, 0.68))
        B.panel(chunk, "ac_unit", (x, y, z), 0.9, 0.62, facing, offset=0.005)
        B.box(chunk, "metal_dark", (x, y, z - 0.38), (0.42, 0.98, 0.05))


def water_tank(B, chunk, x, y, z, color="black", r=0.85, h=1.35):
    """Sintex-style rooftop water tank on a small concrete stand."""
    B.box(chunk, "concrete", (x, y, z + 0.18), (r * 2.0, r * 2.0, 0.36))
    B.tube(chunk, color, (x, y, z + 0.36), (x, y, z + 0.36 + h * 0.86), r, sides=14, caps=True)
    B.tube(chunk, color, (x, y, z + 0.36 + h * 0.86), (x, y, z + 0.36 + h), r, r * 0.55, sides=14, caps=True)
    B.tube(chunk, color, (x, y, z + 0.36 + h), (x, y, z + 0.46 + h), r * 0.35, sides=10, caps=True)
    # ribs
    for t in (0.25, 0.55, 0.8):
        zz = z + 0.36 + h * 0.86 * t
        B.tube(chunk, color, (x, y, zz), (x, y, zz + 0.05), r + 0.025, sides=14, caps=False)


def parapet(B, chunk, x0, x1, y0, y1, z, mat, h=0.75, t=0.16):
    """Roof parapet walls around a rectangle."""
    B.box(chunk, mat, ((x0 + x1) / 2, y0 + t / 2, z + h / 2), (x1 - x0, t, h))
    B.box(chunk, mat, ((x0 + x1) / 2, y1 - t / 2, z + h / 2), (x1 - x0, t, h))
    B.box(chunk, mat, (x0 + t / 2, (y0 + y1) / 2, z + h / 2), (t, y1 - y0 - 2 * t, h))
    B.box(chunk, mat, (x1 - t / 2, (y0 + y1) / 2, z + h / 2), (t, y1 - y0 - 2 * t, h))
    # coping
    B.box(chunk, "concrete", ((x0 + x1) / 2, y0 + t / 2, z + h + 0.04), (x1 - x0 + 0.12, t + 0.1, 0.08))
    B.box(chunk, "concrete", ((x0 + x1) / 2, y1 - t / 2, z + h + 0.04), (x1 - x0 + 0.12, t + 0.1, 0.08))
    B.box(chunk, "concrete", (x0 + t / 2, (y0 + y1) / 2, z + h + 0.04), (t + 0.1, y1 - y0, 0.08))
    B.box(chunk, "concrete", (x1 - t / 2, (y0 + y1) / 2, z + h + 0.04), (t + 0.1, y1 - y0, 0.08))


# ---------------------------------------------------------------------------
# Trees & plants
# ---------------------------------------------------------------------------
def tree(B, chunk, x, y, kind="neem", scale=1.0, seed=0, base_z=0.0):
    """All town trees use the user-provided stylized oak asset.
    Placement is registered here and instantiated by town_user_assets."""
    from town_user_assets import register_tree
    register_tree(chunk, x, y, kind=kind, scale=scale, seed=seed, base_z=base_z)


def _procedural_tree(B, chunk, x, y, kind="neem", scale=1.0, seed=0, base_z=0.0):
    """Legacy procedural tree (kept only for reference; no longer called)."""
    rng = random.Random(seed * 7919 + int(x * 13) + int(y * 17))
    s = scale
    if kind == "palm":
        # slightly leaning trunk
        p = (x, y, base_z)
        for i in range(4):
            seg = (rr(rng, -0.08, 0.08) * s, rr(rng, -0.08, 0.08) * s, (1.35 if i < 2 else 1.1) * s)
            p2 = (p[0] + seg[0], p[1] + seg[1], p[2] + seg[2])
            r1 = (0.20 - i * 0.025) * s
            B.tube(chunk, "brown", p, p2, r1 + 0.03 * s, r1, sides=8, caps=False)
            p = p2
        top = p
        for k in range(9):
            ang = k * (2 * math.pi / 9) + rr(rng, -0.15, 0.15)
            dx, dy = math.cos(ang), math.sin(ang)
            length = rr(rng, 2.0, 2.7) * s
            droop = rr(rng, 0.35, 0.7)
            center = (top[0] + dx * length * 0.52, top[1] + dy * length * 0.52, top[2] + 0.05 - droop * 0.55)
            B.sphere(chunk, rng.choice(["leaf", "leaf_light", "leaf_dark"]), center, (length * 0.55, 0.34 * s, 0.09 * s),
                     segs=6, rings=3, rot=(0, droop, ang))
        B.sphere(chunk, "brown", (top[0], top[1], top[2] - 0.12 * s), (0.28 * s, 0.28 * s, 0.3 * s), segs=6, rings=4)
        return
    trunk_h = rr(rng, 2.4, 3.1) * s
    lean = (rr(rng, -0.25, 0.25) * s, rr(rng, -0.25, 0.25) * s)
    top = (x + lean[0], y + lean[1], base_z + trunk_h)
    B.tube(chunk, "brown", (x, y, base_z), top, 0.28 * s, 0.16 * s, sides=8)
    # main branches
    for k in range(3):
        ang = rng.random() * 6.28
        bx = top[0] + math.cos(ang) * rr(rng, 0.7, 1.2) * s
        by = top[1] + math.sin(ang) * rr(rng, 0.7, 1.2) * s
        bz = top[2] + rr(rng, 0.7, 1.3) * s
        B.tube(chunk, "brown", top, (bx, by, bz), 0.12 * s, 0.06 * s, sides=6, caps=False)
    # canopy blobs
    if kind == "gulmohar":
        mats = ["flower_orange", "flower_orange", "leaf_light", "leaf", "flower_orange"]
    elif kind == "ashoka":
        mats = ["leaf_dark", "leaf", "leaf_dark", "leaf_light"]
    else:
        mats = ["leaf", "leaf_light", "leaf_dark", "leaf", "leaf_dry"]
    n = 6 if kind != "ashoka" else 4
    for k in range(n):
        ang = k * 2.399 + rng.random() * 0.8
        rad = rr(rng, 0.4, 1.25) * s if k else 0
        bx = top[0] + math.cos(ang) * rad
        by = top[1] + math.sin(ang) * rad
        bz = top[2] + rr(rng, 0.7, 1.9) * s
        rr_ = rr(rng, 1.25, 1.85) * s
        B.sphere(chunk, mats[k % len(mats)], (bx, by, bz), (rr_, rr_ * rr(rng, 0.82, 1.05), rr_ * rr(rng, 0.72, 0.95)),
                 segs=8, rings=5, rot=(0, 0, rng.random() * 6.28))
    # a few lighter crown blobs
    for k in range(2):
        B.sphere(chunk, "leaf_light" if kind != "gulmohar" else "flower_orange",
                 (top[0] + rr(rng, -0.6, 0.6) * s, top[1] + rr(rng, -0.6, 0.6) * s, top[2] + rr(rng, 2.2, 2.8) * s),
                 rr(rng, 0.8, 1.1) * s, segs=7, rings=4)


def rr(rng, a, b):
    return a + (b - a) * rng.random()


def shrub(B, chunk, x, y, z=0.0, scale=1.0, kind="green", seed=0):
    rng = random.Random(seed * 131 + int(x * 7))
    mats = ["leaf", "leaf_light", "leaf_dark"] if kind == "green" else ["leaf_light", "flower_yellow", "leaf", "flower_pink"]
    for i in range(3):
        B.sphere(chunk, mats[(i + seed) % len(mats)],
                 (x + rr(rng, -0.25, 0.25) * scale, y + rr(rng, -0.25, 0.25) * scale, z + rr(rng, 0.28, 0.5) * scale),
                 (rr(rng, 0.35, 0.55) * scale, rr(rng, 0.35, 0.55) * scale, rr(rng, 0.3, 0.45) * scale), segs=6, rings=4)
    B.box(chunk, "soil", (x, y, z + 0.04), (0.9 * scale, 0.9 * scale, 0.08))


def potted_plant(B, chunk, x, y, z=0.0, scale=1.0, kind="green", seed=0):
    B.tube(chunk, "terracotta", (x, y, z), (x, y, z + 0.42 * scale), 0.17 * scale, 0.25 * scale, sides=10)
    B.tube(chunk, "soil", (x, y, z + 0.4 * scale), (x, y, z + 0.43 * scale), 0.22 * scale, sides=10)
    shrub(B, chunk, x, y, z + 0.35 * scale, 0.8 * scale, kind, seed)


def planter_box(B, chunk, x0, x1, y0, y1, z=0.0, h=0.55, mat="brick_red", seed=0):
    B.box(chunk, mat, ((x0 + x1) / 2, (y0 + y1) / 2, z + h / 2), (x1 - x0, y1 - y0, h))
    B.box(chunk, "soil", ((x0 + x1) / 2, (y0 + y1) / 2, z + h + 0.01), (x1 - x0 - 0.18, y1 - y0 - 0.18, 0.06))
    rng = random.Random(seed + int(x0 * 3))
    n = max(1, int((x1 - x0) / 1.1))
    for i in range(n):
        px = x0 + (i + 0.5) * (x1 - x0) / n
        shrub(B, chunk, px, (y0 + y1) / 2, z + h, rr(rng, 0.65, 0.95), "flower" if i % 3 == 1 else "green", seed + i)


# ---------------------------------------------------------------------------
# Street furniture
# ---------------------------------------------------------------------------
def streetlight(B, chunk, x, y, arm_dx=0.0, arm_dy=1.0, height=7.5, base_z=0.0, name=None, arms=1, double_side=False):
    """Pole with lamp arm. arm_dx/arm_dy is horizontal direction (length ~2.0 m)."""
    h = height
    B.cyl(chunk, "concrete", (x, y, base_z), 0.24, 0.35, sides=10)
    B.tube(chunk, "metal_dark", (x, y, base_z + 0.3), (x, y, base_z + h), 0.105, 0.07, sides=10, caps=True)
    B.tube(chunk, "metal_dark", (x, y, base_z + h - 0.9), (x, y, base_z + h - 0.65), 0.125, sides=10, caps=True)
    tips = []
    dirs = [(arm_dx, arm_dy)]
    if double_side:
        dirs.append((-arm_dx, -arm_dy))
    for (dx, dy) in dirs:
        L = math.hypot(dx, dy) or 1.0
        ux, uy = dx / L, dy / L
        tip = (x + ux * L, y + uy * L, base_z + h + 0.25)
        mid = (x + ux * L * 0.45, y + uy * L * 0.45, base_z + h + 0.1)
        B.tube(chunk, "metal_dark", (x, y, base_z + h - 0.15), mid, 0.06, 0.055, sides=8, caps=False)
        B.tube(chunk, "metal_dark", mid, tip, 0.055, 0.045, sides=8, caps=True)
        # lamp head aligned along arm direction: use rotated box
        yaw = math.atan2(uy, ux)
        hc = (x + ux * (L + 0.3), y + uy * (L + 0.3), base_z + h + 0.24)
        B.box(chunk, "metal_dark", hc, (0.8, 0.34, 0.15), rot=(0, 0, yaw))
        B.box(chunk, "emit_lamp", (hc[0], hc[1], hc[2] - 0.085), (0.58, 0.24, 0.035), rot=(0, 0, yaw))
        tips.append((hc[0], hc[1], hc[2] - 0.22))
    if name:
        for i, t in enumerate(tips):
            add_marker(f"LIGHT_{name}_{i}", t, col_name="12_LightPositions", size=0.35, display="SPHERE")


def traffic_light(B, chunk, x, y, arm_dx, arm_dy, arm_len=5.5, base_z=0.0, active="red"):
    """Pole + horizontal arm + 3-aspect signal head."""
    B.cyl(chunk, "concrete", (x, y, base_z), 0.22, 0.3, sides=10)
    B.tube(chunk, "metal_dark", (x, y, base_z + 0.25), (x, y, base_z + 5.8), 0.11, 0.09, sides=10)
    L = math.hypot(arm_dx, arm_dy) or 1.0
    ux, uy = arm_dx / L, arm_dy / L
    end = (x + ux * arm_len, y + uy * arm_len, base_z + 5.55)
    B.tube(chunk, "metal_dark", (x, y, base_z + 5.55), end, 0.07, 0.06, sides=8)
    hc = (x + ux * (arm_len - 0.5), y + uy * (arm_len - 0.5), base_z + 4.95)
    yaw = math.atan2(uy, ux) + math.pi / 2  # face along road direction (toward traffic)
    B.box(chunk, "black", hc, (0.36, 0.3, 1.05), rot=(0, 0, yaw))
    for i, colname in enumerate(("red", "yellow", "green")):
        c = (hc[0], hc[1], hc[2] + 0.33 - i * 0.33)
        mat = {"red": "emit_red", "yellow": "emit_lamp", "green": "emit_green"}[colname] if colname == active else {"red": "red", "yellow": "yellow", "green": "green"}[colname]
        # small emissive/lens boxes on both faces
        nx, ny = math.cos(yaw + math.pi / 2), math.sin(yaw + math.pi / 2)
        B.box(chunk, mat, (c[0] + nx * 0.16, c[1] + ny * 0.16, c[2]), (0.22, 0.05, 0.22), rot=(0, 0, yaw))
        B.box(chunk, mat, (c[0] - nx * 0.16, c[1] - ny * 0.16, c[2]), (0.22, 0.05, 0.22), rot=(0, 0, yaw))


def bench(B, chunk, x, y, yaw=0.0, length=1.8, z=0.0, mat="wood"):
    rot = (0, 0, yaw)
    B.box(chunk, mat, (x, y, z + 0.45), (length, 0.5, 0.08), rot=rot)
    B.box(chunk, mat, (x, y + 0.25, z + 0.72), (length, 0.08, 0.46), rot=rot)
    for sx in (-length / 2 + 0.18, length / 2 - 0.18):
        dx = math.cos(yaw) * sx
        dy = math.sin(yaw) * sx
        B.box(chunk, "metal_dark", (x + dx, y + dy, z + 0.22), (0.08, 0.5, 0.44), rot=rot)


def dustbin(B, chunk, x, y, z=0.0, color="green"):
    B.cyl(chunk, color, (x, y, z), 0.26, 0.78, sides=12, r2=0.30)
    B.cyl(chunk, "darkgrey", (x, y, z + 0.78), 0.31, 0.06, sides=12)
    B.cyl(chunk, "black", (x, y, z + 0.84), 0.16, 0.03, sides=10)


def bollard(B, chunk, x, y, z=0.0, color="yellow"):
    B.cyl(chunk, color, (x, y, z), 0.09, 0.85, sides=8)
    B.cyl(chunk, "black", (x, y, z + 0.55), 0.095, 0.12, sides=8)
    B.sphere(chunk, color, (x, y, z + 0.87), 0.11, segs=8, rings=4)


def crate(B, chunk, x, y, z, w=0.6, d=0.45, h=0.35, mat="wood_light", yaw=0.0):
    B.box(chunk, mat, (x, y, z + h / 2), (w, d, h), rot=(0, 0, yaw))
    # slats
    for i in range(2):
        zz = z + h * (0.3 + 0.4 * i)
        B.box(chunk, "wood", (x, y, zz), (w + 0.02, d + 0.02, 0.035), rot=(0, 0, yaw))


def cardboard_box(B, chunk, x, y, z, w=0.55, d=0.42, h=0.32, yaw=0.0, tape=True, label=None):
    B.box(chunk, "cardboard", (x, y, z + h / 2), (w, d, h), rot=(0, 0, yaw))
    if tape:
        B.box(chunk, "cream", (x, y, z + h + 0.002), (w * 0.16, d, 0.008), rot=(0, 0, yaw))
        B.box(chunk, "cream", (x - math.sin(yaw) * 0, y, z + h / 2), (w * 0.16, d + 0.01, 0.008), rot=(0, 0, yaw))
    if label:
        yy = d / 2 + 0.006
        px = x - math.sin(yaw) * yy
        py = y + math.cos(yaw) * yy
        # label only for yaw ~ 0 (south facing)
        B.panel(chunk, label, (x, y - d / 2 - 0.004, z + h * 0.5), w * 0.72, h * 0.6, "south", offset=0.0)


def railing(B, chunk, p0, p1, z=0.0, h=1.0, spacing=1.0, mat="metal_dark", post_r=0.035, top=True):
    """Simple pipe railing between two x/y points."""
    x0, y0 = p0
    x1, y1 = p1
    L = math.hypot(x1 - x0, y1 - y0)
    if L < 0.05:
        return
    n = max(1, int(round(L / spacing)))
    for i in range(n + 1):
        t = i / n
        px, py = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        B.tube(chunk, mat, (px, py, z), (px, py, z + h), post_r * 1.3, post_r, sides=6, caps=True)
    for hz in (h * 0.52, h):
        B.tube(chunk, mat, (x0, y0, z + hz), (x1, y1, z + hz), post_r, sides=6, caps=True)


def compound_wall(B, chunk, x0, x1, y0, y1, h=1.35, mat="brick_red", thick=0.22, gap_front=None, cap="concrete", z=0.0):
    """Boundary wall around a rectangle. gap_front=(gx0,gx1) leaves a gate opening on the south side (y0)."""
    # south (with optional gate gap)
    if gap_front:
        gx0, gx1 = gap_front
        if gx0 > x0 + 0.05:
            B.box(chunk, mat, ((x0 + gx0) / 2, y0, z + h / 2), (gx0 - x0, thick, h))
            B.box(chunk, cap, ((x0 + gx0) / 2, y0, z + h + 0.04), (gx0 - x0, thick + 0.08, 0.08))
        if x1 > gx1 + 0.05:
            B.box(chunk, mat, ((gx1 + x1) / 2, y0, z + h / 2), (x1 - gx1, thick, h))
            B.box(chunk, cap, ((gx1 + x1) / 2, y0, z + h + 0.04), (x1 - gx1, thick + 0.08, 0.08))
    else:
        B.box(chunk, mat, ((x0 + x1) / 2, y0, z + h / 2), (x1 - x0, thick, h))
        B.box(chunk, cap, ((x0 + x1) / 2, y0, z + h + 0.04), (x1 - x0, thick + 0.08, 0.08))
    B.box(chunk, mat, ((x0 + x1) / 2, y1, z + h / 2), (x1 - x0, thick, h))
    B.box(chunk, cap, ((x0 + x1) / 2, y1, z + h + 0.04), (x1 - x0, thick + 0.08, 0.08))
    B.box(chunk, mat, (x0, (y0 + y1) / 2, z + h / 2), (thick, y1 - y0, h))
    B.box(chunk, cap, (x0, (y0 + y1) / 2, z + h + 0.04), (thick + 0.08, y1 - y0, 0.08))
    B.box(chunk, mat, (x1, (y0 + y1) / 2, z + h / 2), (thick, y1 - y0, h))
    B.box(chunk, cap, (x1, (y0 + y1) / 2, z + h + 0.04), (thick + 0.08, y1 - y0, 0.08))
    # pillars every 3.5m along the walls
    if gap_front:
        for (gx, side) in ((gap_front[0], -1), (gap_front[1], 1)):
            B.box(chunk, mat, (gx, y0, z + (h + 0.35) / 2), (0.42, 0.42, h + 0.35))
            B.box(chunk, cap, (gx, y0, z + h + 0.4), (0.52, 0.52, 0.1))


def gate_pillar(B, chunk, x, y, z=0.0, h=2.15, mat="plaster_cream", lamp=True):
    B.box(chunk, mat, (x, y, z + h / 2), (0.5, 0.5, h))
    B.box(chunk, "concrete", (x, y, z + h + 0.06), (0.62, 0.62, 0.12))
    B.sphere(chunk, "concrete", (x, y, z + h + 0.25), 0.2, segs=8, rings=5)
    if lamp:
        B.box(chunk, "emit_warm", (x, y, z + h + 0.38), (0.15, 0.15, 0.2))
        B.box(chunk, "black", (x, y, z + h + 0.51), (0.24, 0.24, 0.06))


def awning(B, chunk, x0, x1, y_fixed, z, depth=1.8, drop=0.55, facing="south", mat="awning_red"):
    """Sloped fabric awning projecting from facade."""
    n = 4
    if facing == "south":
        y0, y1 = y_fixed, y_fixed - depth
        for i in range(n):
            t0, t1 = i / n, (i + 1) / n
            d0, d1 = depth * t0, depth * t1
            yy0, yy1 = y0 + (y1 - y0) * t0, y0 + (y1 - y0) * t1
            z0, z1 = z - drop * t0, z - drop * t1
            # reversed X order gives an up / south facing normal
            p = [(x1, yy0, z0), (x0, yy0, z0), (x0, yy1, z1), (x1, yy1, z1)]
            B.quad(chunk, mat, p, [(x1 / 1.2, d0 / 1.2), (x0 / 1.2, d0 / 1.2),
                                   (x0 / 1.2, d1 / 1.2), (x1 / 1.2, d1 / 1.2)])
        y_out = y1
        B.box(chunk, mat, ((x0 + x1) / 2, y_out, z - drop - 0.14), (x1 - x0, 0.035, 0.3), tile=1.0)
        for xx in (x0 + 0.08, x1 - 0.08):
            B.tube(chunk, "metal_dark", (xx, y_fixed, z - 0.25), (xx, y_out, z - drop), 0.025, sides=6)
    else:
        y0, y1 = y_fixed, y_fixed + depth
        for i in range(n):
            t0, t1 = i / n, (i + 1) / n
            d0, d1 = depth * t0, depth * t1
            yy0, yy1 = y0 + (y1 - y0) * t0, y0 + (y1 - y0) * t1
            z0, z1 = z - drop * t0, z - drop * t1
            p = [(x0, yy0, z0), (x1, yy0, z0), (x1, yy1, z1), (x0, yy1, z1)]
            B.quad(chunk, mat, p, [(x0 / 1.2, d0 / 1.2), (x1 / 1.2, d0 / 1.2),
                                   (x1 / 1.2, d1 / 1.2), (x0 / 1.2, d1 / 1.2)])
        y_out = y1
        B.box(chunk, mat, ((x0 + x1) / 2, y_out, z - drop - 0.14), (x1 - x0, 0.035, 0.3), tile=1.0)
        for xx in (x0 + 0.08, x1 - 0.08):
            B.tube(chunk, "metal_dark", (xx, y_fixed, z - 0.25), (xx, y_out, z - drop), 0.025, sides=6)
