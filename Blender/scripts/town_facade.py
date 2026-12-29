"""Reusable facade helpers (windows, sign boxes, bands) shared by town buildings."""
import math
from town_lib import add_marker, get_mat

FACE_NORMALS = {
    "south": (0, -1, 0), "north": (0, 1, 0), "east": (1, 0, 0), "west": (-1, 0, 0),
    "up": (0, 0, 1), "down": (0, 0, -1),
}


def face_box(B, chunk, mat, x, y, z, w, h, facing, depth=0.05, out=0.0, tile=None):
    """Box of visible width w (along the facade) and height h, thin in facade normal direction.
    (x, y, z) lies on the wall face; out pushes the box outward along the facing normal."""
    nx, ny, _ = FACE_NORMALS[facing]
    px, py = x + nx * out, y + ny * out
    if facing in ("south", "north"):
        B.box(chunk, mat, (px, py, z), (w, depth, h), tile=tile)
    elif facing in ("east", "west"):
        B.box(chunk, mat, (px, py, z), (depth, w, h), tile=tile)
    else:
        B.box(chunk, mat, (px, py, z), (w, depth, h), tile=tile)


def facade_window(B, chunk, x, y, z, w, h, facing, frame="white", glass="glass_dark", bars=False,
                  transom=True, sill=True, sill_mat="concrete", depth_t=0.06, bar_mat="darkgrey",
                  frame_w=0.075):
    """Window applied to a facade plane at (x,y,z). Width runs along facade tangent (X for N/S, Y for E/W)."""
    # glass pane recessed very slightly in front of wall face to prevent z-fighting
    face_box(B, chunk, glass, x, y, z, w - 0.04, h - 0.04, facing, depth=0.035, out=0.012)
    # outer frame
    face_box(B, chunk, frame, x, y, z + h / 2 - frame_w / 2, w, frame_w, facing, depth=0.13, out=depth_t)
    face_box(B, chunk, frame, x, y, z - h / 2 + frame_w / 2, w, frame_w, facing, depth=0.13, out=depth_t)
    face_box(B, chunk, frame, x, y, z, frame_w, h, facing, depth=0.13, out=depth_t)  # centre mullion
    # side jambs: compute tangent positions
    if facing in ("south", "north"):
        for sx in (-1, 1):
            face_box(B, chunk, frame, x + sx * (w / 2 - frame_w / 2), y, z, frame_w, h, facing,
                     depth=0.13, out=depth_t)
    else:
        for sy in (-1, 1):
            face_box(B, chunk, frame, x, y + sy * (w / 2 - frame_w / 2), z, frame_w, h, facing,
                     depth=0.13, out=depth_t)
    if transom and h > 1.15:
        zt = z + h * 0.24
        # horizontal transom bar
        face_box(B, chunk, frame, x, y, zt, w - frame_w, frame_w * 0.65, facing, depth=0.11, out=depth_t * 0.9)
    if bars:
        n = max(2, int(w / 0.24))
        for i in range(1, n):
            off = -w / 2 + i * w / n
            if abs(off) < 0.07:
                continue
            if facing in ("south", "north"):
                face_box(B, chunk, bar_mat, x + off, y, z, 0.022, h - 0.08, facing, depth=0.022, out=depth_t + 0.055)
            else:
                face_box(B, chunk, bar_mat, x, y + off, z, 0.022, h - 0.08, facing, depth=0.022, out=depth_t + 0.055)
        # two horizontal security bars
        if h > 1.3:
            for zz in (z - h * 0.16, z + h * 0.16):
                face_box(B, chunk, bar_mat, x, y, zz, w - 0.08, 0.028, facing, depth=0.026, out=depth_t + 0.055)
    if sill:
        face_box(B, chunk, sill_mat, x, y, z - h / 2 - 0.055, w + 0.26, 0.085, facing, depth=0.34, out=0.11)


def sign_box(B, chunk, mat, x, y, z, w, h, facing, backing="navy", pad=0.20, depth=0.14, trim=None,
             trim_t=0.055, offset=0.03, backing_depth=0.18):
    """Sign board with backing box and textured panel. (x,y,z) is the centre on the facade plane."""
    nx, ny, _ = FACE_NORMALS[facing]
    # backing centred around wall face
    face_box(B, chunk, backing, x, y, z, w + pad, h + pad, facing, depth=backing_depth, out=offset)
    # printed panel just in front of backing
    panel_out = offset + backing_depth / 2 + 0.006
    face_box(B, chunk, mat, x, y, z, w, h, facing, depth=0.004, out=panel_out)
    if trim:
        face_box(B, chunk, trim, x, y, z + (h + pad) / 2 + trim_t / 2 - 0.01, w + pad + 0.10, trim_t, facing,
                 depth=backing_depth + 0.05, out=offset)
        face_box(B, chunk, trim, x, y, z - (h + pad) / 2 - trim_t / 2 + 0.01, w + pad + 0.10, trim_t, facing,
                 depth=backing_depth + 0.05, out=offset)
    return (x + nx * panel_out, y + ny * panel_out, z)


def band_rect(B, chunk, mat, x0, x1, y0, y1, z, h, out=0.035, tile=None):
    """Horizontal projecting band wrapping all four sides of a rectangular building."""
    o = out
    B.box(chunk, mat, ((x0 + x1) / 2, y0 - o / 2, z), (x1 - x0 + 2 * o, o, h), tile=tile)
    B.box(chunk, mat, ((x0 + x1) / 2, y1 + o / 2, z), (x1 - x0 + 2 * o, o, h), tile=tile)
    B.box(chunk, mat, (x0 - o / 2, (y0 + y1) / 2, z), (o, y1 - y0, h), tile=tile)
    B.box(chunk, mat, (x1 + o / 2, (y0 + y1) / 2, z), (o, y1 - y0, h), tile=tile)


def railing_straight(B, chunk, mat, p0, p1, z, h=0.95, spacing=0.75, r=0.028, top=True):
    """Pipe railing along world X or Y between p0=(x,y) and p1=(x,y) at base height z."""
    x0, y0 = p0
    x1, y1 = p1
    L = math.hypot(x1 - x0, y1 - y0)
    if L < 0.05:
        return
    n = max(1, int(round(L / spacing)))
    for i in range(n + 1):
        t = i / n
        px, py = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        B.tube(chunk, mat, (px, py, z), (px, py, z + h), r, sides=6)
    for hz in ((h, h * 0.52) if h > 0.55 else (h,)):
        B.tube(chunk, mat, (x0, y0, z + hz), (x1, y1, z + hz), r * 1.15, sides=6, caps=False)
    if top:
        B.tube(chunk, mat, (x0, y0, z + h + 0.03), (x1, y1, z + h + 0.03), r * 1.35, sides=6)


def balcony_south(B, chunk, xc, y_face, z, width, depth=0.95, facing="south", mat="concrete",
                  rail="metal_dark", rail_h=0.95):
    """Balcony slab projecting from a south/north facade. y_face is the facade plane."""
    sgn = -1.0 if facing == "south" else 1.0
    cy = y_face + sgn * depth / 2
    B.box(chunk, mat, (xc, cy, z), (width, depth, 0.11))
    B.box(chunk, mat, (xc, cy, z - 0.10), (width - 0.20, depth - 0.18, 0.10))
    y_out = y_face + sgn * (depth - 0.05)
    # front rail
    railing_straight(B, chunk, rail, (xc - width / 2 + 0.05, y_out), (xc + width / 2 - 0.05, y_out), z + 0.055, rail_h)
    # side rails
    for sx in (-1, 1):
        railing_straight(B, chunk, rail, (xc + sx * (width / 2 - 0.05), y_face + sgn * 0.10),
                         (xc + sx * (width / 2 - 0.05), y_out), z + 0.055, rail_h, spacing=0.9)


def balcony_east(B, chunk, x_face, yc, z, width, depth=0.95, facing="east", mat="concrete",
                 rail="metal_dark", rail_h=0.95):
    """Balcony slab projecting from an east/west facade. x_face is the facade plane."""
    sgn = 1.0 if facing == "east" else -1.0
    cx = x_face + sgn * depth / 2
    B.box(chunk, mat, (cx, yc, z), (depth, width, 0.11))
    B.box(chunk, mat, (cx, yc, z - 0.10), (depth - 0.18, width - 0.20, 0.10))
    x_out = x_face + sgn * (depth - 0.05)
    railing_straight(B, chunk, rail, (x_out, yc - width / 2 + 0.05), (x_out, yc + width / 2 - 0.05), z + 0.055, rail_h)
    for sy in (-1, 1):
        railing_straight(B, chunk, rail, (x_face + sgn * 0.10, yc + sy * (width / 2 - 0.05)),
                         (x_out, yc + sy * (width / 2 - 0.05)), z + 0.055, rail_h, spacing=0.9)


def drain_pipe(B, chunk, x, y, z0, z1, mat="lightgrey", r=0.055):
    B.tube(chunk, mat, (x, y, z0), (x, y, z1), r, sides=8)
    for k in range(1, 4):
        zz = z0 + (z1 - z0) * k / 4
        B.box(chunk, "metal_dark", (x, y, zz), (r * 3.0, r * 3.0, 0.06))
