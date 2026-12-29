"""Geometry + material toolkit for the Phase 1 Blender town generator.
Everything is batched into (chunk, material) meshes for a low draw-call export.
"""
import bpy
import math
import os
import random
from collections import defaultdict
from mathutils import Vector, Euler

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX_DIR = os.path.join(ROOT, "textures")

# ---------------------------------------------------------------------------
# Material library
# ---------------------------------------------------------------------------
TILE_SIZES = {
    "asphalt": 10.0, "sidewalk": 2.0, "grass": 6.0, "dirt": 5.0, "concrete": 3.0,
    "concrete_dark": 3.0, "roof_concrete": 4.0, "curb": 1.5, "tile_shop_cream": 2.4,
    "tile_shop_grey": 2.4, "tile_house_ivory": 2.4, "tile_house_maroon": 2.4,
    "tile_kitchen": 2.0, "tile_bath_blue": 2.0, "tile_terrace": 2.5, "brick_red": 2.0,
    "stone_cladding": 2.0, "wood": 1.2, "wood_dark": 1.2, "wood_light": 1.2,
    "corrugated_blue": 2.5, "corrugated_grey": 2.5, "corrugated_rust": 2.5,
    "corrugated_green": 2.5, "corrugated_red": 2.5, "roof_terracotta": 2.2,
    "fabric_teal": 0.8, "fabric_maroon": 0.8, "fabric_beige": 0.8, "fabric_grey": 0.8,
    "fabric_yellow": 0.8, "metal_steel": 2.0, "metal_dark": 2.0, "brass": 1.0,
    "cardboard": 0.8, "solar": 1.6, "ac_unit": 0.9, "awning_red": 1.0, "awning_green": 1.0,
    "awning_blue": 1.0, "awning_yellow": 1.0, "awning_pink": 1.0, "water": 3.0,
    "road_white": 1.0, "road_yellow": 1.0, "road_black": 1.0, "paint_green": 1.0,
    "paint_orange": 1.0, "paint_red": 1.0, "cardboard_plain": 0.8,
}

# name: (rgb, roughness, metallic, emission_strength, alpha)
PLAIN = {
    "black": ((0.025, 0.028, 0.032), 0.6, 0.0, 0.0, 1.0),
    "white": ((0.88, 0.88, 0.85), 0.65, 0.0, 0.0, 1.0),
    "offwhite": ((0.78, 0.76, 0.70), 0.8, 0.0, 0.0, 1.0),
    "red": ((0.62, 0.07, 0.06), 0.55, 0.0, 0.0, 1.0),
    "brightred": ((0.82, 0.12, 0.09), 0.45, 0.0, 0.0, 1.0),
    "orange": ((0.90, 0.37, 0.07), 0.5, 0.0, 0.0, 1.0),
    "saffron": ((0.95, 0.48, 0.10), 0.55, 0.0, 0.0, 1.0),
    "yellow": ((0.93, 0.72, 0.12), 0.55, 0.0, 0.0, 1.0),
    "green": ((0.08, 0.42, 0.20), 0.6, 0.0, 0.0, 1.0),
    "lightgreen": ((0.42, 0.66, 0.34), 0.7, 0.0, 0.0, 1.0),
    "leaf": ((0.12, 0.36, 0.12), 0.85, 0.0, 0.0, 1.0),
    "leaf_light": ((0.25, 0.48, 0.16), 0.85, 0.0, 0.0, 1.0),
    "leaf_dark": ((0.07, 0.24, 0.10), 0.85, 0.0, 0.0, 1.0),
    "leaf_dry": ((0.44, 0.46, 0.16), 0.85, 0.0, 0.0, 1.0),
    "flower_orange": ((0.94, 0.30, 0.05), 0.8, 0.0, 0.0, 1.0),
    "flower_pink": ((0.88, 0.34, 0.56), 0.8, 0.0, 0.0, 1.0),
    "flower_yellow": ((0.96, 0.78, 0.12), 0.8, 0.0, 0.0, 1.0),
    "teal": ((0.06, 0.44, 0.46), 0.6, 0.0, 0.0, 1.0),
    "blue": ((0.08, 0.28, 0.62), 0.55, 0.0, 0.0, 1.0),
    "skyblue": ((0.28, 0.56, 0.78), 0.55, 0.0, 0.0, 1.0),
    "lightblue": ((0.55, 0.76, 0.88), 0.4, 0.0, 0.0, 1.0),
    "navy": ((0.04, 0.09, 0.28), 0.5, 0.0, 0.0, 1.0),
    "maroon": ((0.32, 0.06, 0.08), 0.6, 0.0, 0.0, 1.0),
    "purple": ((0.28, 0.10, 0.42), 0.55, 0.0, 0.0, 1.0),
    "pink": ((0.86, 0.42, 0.58), 0.6, 0.0, 0.0, 1.0),
    "grey": ((0.42, 0.44, 0.46), 0.7, 0.0, 0.0, 1.0),
    "lightgrey": ((0.68, 0.68, 0.66), 0.75, 0.0, 0.0, 1.0),
    "darkgrey": ((0.15, 0.16, 0.18), 0.65, 0.0, 0.0, 1.0),
    "brown": ((0.36, 0.22, 0.12), 0.7, 0.0, 0.0, 1.0),
    "darkbrown": ((0.16, 0.09, 0.05), 0.65, 0.0, 0.0, 1.0),
    "cream": ((0.86, 0.80, 0.68), 0.7, 0.0, 0.0, 1.0),
    "terracotta": ((0.66, 0.30, 0.18), 0.75, 0.0, 0.0, 1.0),
    "gold": ((0.86, 0.64, 0.18), 0.3, 0.85, 0.0, 1.0),
    "steel": ((0.52, 0.56, 0.60), 0.38, 0.8, 0.0, 1.0),
    "chrome": ((0.78, 0.80, 0.82), 0.18, 0.95, 0.0, 1.0),
    "brass": ((0.72, 0.52, 0.18), 0.3, 0.85, 0.0, 1.0),
    "rubber": ((0.025, 0.025, 0.028), 0.9, 0.0, 0.0, 1.0),
    "skin": ((0.52, 0.34, 0.22), 0.8, 0.0, 0.0, 1.0),
    "skin_dark": ((0.32, 0.20, 0.12), 0.8, 0.0, 0.0, 1.0),
    "soil": ((0.22, 0.13, 0.07), 0.95, 0.0, 0.0, 1.0),
    "water_plain": ((0.10, 0.38, 0.52), 0.12, 0.0, 0.0, 0.75),
    "glass": ((0.50, 0.72, 0.84), 0.06, 0.0, 0.0, 0.28),
    "glass_dark": ((0.05, 0.09, 0.13), 0.07, 0.0, 0.0, 0.55),
    "glass_blue": ((0.22, 0.48, 0.68), 0.07, 0.0, 0.0, 0.40),
    "shutter": ((0.32, 0.35, 0.38), 0.5, 0.6, 0.0, 1.0),
    "emit_warm": ((1.0, 0.80, 0.50), 0.4, 0.0, 7.0, 1.0),
    "emit_cool": ((0.82, 0.92, 1.0), 0.4, 0.0, 6.0, 1.0),
    "emit_white": ((1.0, 0.98, 0.92), 0.4, 0.0, 8.0, 1.0),
    "emit_red": ((1.0, 0.10, 0.06), 0.4, 0.0, 6.0, 1.0),
    "emit_green": ((0.15, 1.0, 0.25), 0.4, 0.0, 5.0, 1.0),
    "emit_blue": ((0.22, 0.55, 1.0), 0.4, 0.0, 4.0, 1.0),
    "emit_orange": ((1.0, 0.45, 0.05), 0.4, 0.0, 6.0, 1.0),
    "emit_screen": ((0.18, 0.50, 0.95), 0.3, 0.0, 3.0, 1.0),
    "emit_headlight": ((1.0, 0.95, 0.78), 0.3, 0.0, 9.0, 1.0),
    "emit_taillight": ((1.0, 0.05, 0.03), 0.3, 0.0, 5.0, 1.0),
    "emit_lamp": ((1.0, 0.78, 0.46), 0.4, 0.0, 8.0, 1.0),
    "hindi_white": ((0.98, 0.95, 0.82), 0.4, 0.0, 0.8, 1.0),
    "hindi_gold": ((1.0, 0.78, 0.25), 0.35, 0.3, 1.2, 1.0),
    "hindi_red": ((0.85, 0.13, 0.08), 0.4, 0.0, 0.4, 1.0),
}

METALLIC_TEX = {"metal_steel": 0.8, "metal_dark": 0.7, "brass": 0.8, "solar": 0.4}
ROUGH_TEX = {"asphalt": 0.95, "water": 0.15, "tile_shop_cream": 0.35, "tile_shop_grey": 0.3,
             "tile_house_ivory": 0.45, "tile_bath_blue": 0.3, "tile_terrace": 0.8,
             "glass": 0.1, "metal_steel": 0.35, "brass": 0.3, "gold": 0.3, "chrome": 0.2,
             "corrugated_blue": 0.55, "corrugated_grey": 0.5, "corrugated_green": 0.55,
             "corrugated_red": 0.6, "corrugated_rust": 0.8, "roof_concrete": 0.9}

_MATS = {}
_IMAGES = {}
FONT_CACHE = {}


def get_mat(key):
    """Return (creating if needed) a Blender material for material key."""
    if key in _MATS:
        return _MATS[key]
    mat = bpy.data.materials.new(name=key)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    if key in PLAIN:
        rgb, rough, metal, emit, alpha = PLAIN[key]
        bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
        bsdf.inputs["Roughness"].default_value = rough
        bsdf.inputs["Metallic"].default_value = metal
        if emit > 0:
            ec = bsdf.inputs.get("Emission Color") or bsdf.inputs.get("Emission")
            if ec:
                ec.default_value = (*rgb, 1.0)
            es = bsdf.inputs.get("Emission Strength")
            if es:
                es.default_value = emit
        if alpha < 1.0:
            bsdf.inputs["Alpha"].default_value = alpha
            try:
                mat.surface_render_method = "BLENDED"
            except Exception:
                pass
            try:
                mat.blend_method = "BLEND"
            except Exception:
                pass
        mat.diffuse_color = (*rgb, alpha)
        _MATS[key] = mat
        return mat
    # textured material
    fn = key + ".png"
    if key == "cardboard_plain":
        fn = "cardboard.png"
    path = os.path.join(TEX_DIR, fn)
    if not os.path.exists(path):
        print("WARN missing texture, falling back to grey:", key)
        bsdf.inputs["Base Color"].default_value = (0.5, 0.5, 0.5, 1)
        _MATS[key] = mat
        return mat
    img = _IMAGES.get(fn)
    if img is None:
        img = bpy.data.images.load(path, check_existing=True)
        _IMAGES[fn] = img
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.location = (-420, 300)
    tex.interpolation = "Linear"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = ROUGH_TEX.get(key, 0.82)
    bsdf.inputs["Metallic"].default_value = METALLIC_TEX.get(key, 0.0)
    # slightly darken signs so they look painted rather than emissive
    mat.diffuse_color = (0.6, 0.6, 0.6, 1.0)
    _MATS[key] = mat
    return mat


def tile_size(key, override=None):
    if override is not None:
        return float(override)
    if key in TILE_SIZES:
        return TILE_SIZES[key]
    return 1.0


def _xform(pts, center, rot):
    cx, cy, cz = center
    if rot is None or (abs(rot[0]) + abs(rot[1]) + abs(rot[2])) < 1e-9:
        return [(x + cx, y + cy, z + cz) for x, y, z in pts]
    m = Euler(rot, "XYZ").to_matrix()
    out = []
    for x, y, z in pts:
        v = m @ Vector((x, y, z))
        out.append((v.x + cx, v.y + cy, v.z + cz))
    return out


class Builder:
    """Accumulates faces into (chunk, material) buckets, then creates mesh objects."""

    def __init__(self):
        # chunk -> mat -> data dict
        self.acc = defaultdict(lambda: defaultdict(lambda: {"v": [], "f": [], "uv": [], "s": []}))

    def face(self, chunk, mat, pts, uvs, smooth=False):
        d = self.acc[chunk][mat]
        base = len(d["v"])
        d["v"].extend([tuple(p) for p in pts])
        d["f"].append(tuple(range(base, base + len(pts))))
        d["uv"].extend([tuple(u) for u in uvs])
        d["s"].append(bool(smooth))

    def quad(self, chunk, mat, pts, uvs=None, smooth=False):
        if uvs is None:
            uvs = [(0, 0), (1, 0), (1, 1), (0, 1)]
        self.face(chunk, mat, pts, uvs, smooth)

    def box(self, chunk, mat, center, size, rot=None, tile=None, skip=()):
        """Axis box with optional Euler rotation. skip: iterable of faces among b,t,s,n,w,e."""
        sx, sy, sz = size
        hx, hy, hz = sx / 2.0, sy / 2.0, sz / 2.0
        t = tile_size(mat, tile)
        local = [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
                 (-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]
        pts = _xform(local, center, rot)
        # faces: key, vertex indices, raw uv coords in metres
        faces = {
            "b": ([0, 3, 2, 1], [(-hx, -hy), (-hx, hy), (hx, hy), (hx, -hy)]),
            "t": ([4, 5, 6, 7], [(-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy)]),
            "s": ([0, 1, 5, 4], [(-hx, -hz), (hx, -hz), (hx, hz), (-hx, hz)]),
            "n": ([2, 3, 7, 6], [(hx, -hz), (-hx, -hz), (-hx, hz), (hx, hz)]),
            "w": ([3, 0, 4, 7], [(-hy, -hz), (hy, -hz), (hy, hz), (-hy, hz)]),
            "e": ([1, 2, 6, 5], [(hy, -hz), (-hy, -hz), (-hy, hz), (hy, hz)]),
        }
        for key, (idx, uvraw) in faces.items():
            if key in skip:
                continue
            self.quad(chunk, mat, [pts[i] for i in idx], [(u / t, v / t) for u, v in uvraw], False)

    def panel(self, chunk, mat, center, w, h, facing="south", tile=None, offset=0.015, rot_z=0.0):
        """Textured quad facing a direction. Full 0..1 UV so signs are not tiled/mirrored."""
        cx, cy, cz = center
        n = {"south": (0, -1, 0), "north": (0, 1, 0), "east": (1, 0, 0), "west": (-1, 0, 0),
             "up": (0, 0, 1), "down": (0, 0, -1)}[facing]
        cx += n[0] * offset
        cy += n[1] * offset
        cz += n[2] * offset
        hw, hh = w / 2.0, h / 2.0
        if facing == "south":
            local = [(-hw, 0, -hh), (hw, 0, -hh), (hw, 0, hh), (-hw, 0, hh)]
        elif facing == "north":
            local = [(hw, 0, -hh), (-hw, 0, -hh), (-hw, 0, hh), (hw, 0, hh)]
        elif facing == "east":
            local = [(0, -hw, -hh), (0, hw, -hh), (0, hw, hh), (0, -hw, hh)]
        elif facing == "west":
            local = [(0, hw, -hh), (0, -hw, -hh), (0, -hw, hh), (0, hw, hh)]
        elif facing == "up":
            local = [(-hw, -hh, 0), (hw, -hh, 0), (hw, hh, 0), (-hw, hh, 0)]
        else:
            local = [(-hw, hh, 0), (hw, hh, 0), (hw, -hh, 0), (-hw, -hh, 0)]
        pts = _xform(local, (cx, cy, cz), (0, 0, rot_z) if rot_z else None)
        if tile is None:
            uvs = [(0, 0), (1, 0), (1, 1), (0, 1)]
        else:
            t = tile
            uvs = [(0, 0), (w / t, 0), (w / t, h / t), (0, h / t)]
        self.quad(chunk, mat, pts, uvs, False)

    def tube(self, chunk, mat, p1, p2, r1, r2=None, sides=12, caps=True, tile=None, smooth=True):
        """Cylinder / cone between p1 and p2 (center-line endpoints)."""
        p1 = Vector(p1)
        p2 = Vector(p2)
        axis = p2 - p1
        length = axis.length
        if length < 1e-6:
            return
        axis.normalize()
        r2 = r1 if r2 is None else r2
        ref = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))
        b1 = axis.cross(ref).normalized()
        b2 = axis.cross(b1).normalized()
        t = tile_size(mat, tile)
        ring1, ring2, uvs_r = [], [], []
        for i in range(sides + 1):
            a = 2 * math.pi * i / sides
            off = b1 * math.cos(a) + b2 * math.sin(a)
            ring1.append(p1 + off * r1)
            ring2.append(p2 + off * r2)
        for i in range(sides):
            u0 = (2 * math.pi * (i / sides) * ((r1 + r2) * 0.5)) / t
            u1 = (2 * math.pi * ((i + 1) / sides) * ((r1 + r2) * 0.5)) / t
            pts = [ring1[i], ring1[i + 1], ring2[i + 1], ring2[i]]
            uv = [(u0, 0), (u1, 0), (u1, length / t), (u0, length / t)]
            self.face(chunk, mat, pts, uv, smooth)
        if caps:
            c1, c2 = tuple(p1), tuple(p2)
            for i in range(sides):
                self.face(chunk, mat, [c1, ring1[i + 1], ring1[i]],
                          [(0.5, 0.5), (0.5 + 0.5 * math.cos(2 * math.pi * (i + 1) / sides), 0.5 + 0.5 * math.sin(2 * math.pi * (i + 1) / sides)),
                           (0.5 + 0.5 * math.cos(2 * math.pi * i / sides), 0.5 + 0.5 * math.sin(2 * math.pi * i / sides))], False)
                self.face(chunk, mat, [c2, ring2[i], ring2[i + 1]],
                          [(0.5, 0.5), (0.5 + 0.5 * math.cos(2 * math.pi * i / sides), 0.5 + 0.5 * math.sin(2 * math.pi * i / sides)),
                           (0.5 + 0.5 * math.cos(2 * math.pi * (i + 1) / sides), 0.5 + 0.5 * math.sin(2 * math.pi * (i + 1) / sides))], False)

    def cyl(self, chunk, mat, base, radius, height, **kw):
        bx, by, bz = base
        self.tube(chunk, mat, (bx, by, bz), (bx, by, bz + height), radius, **kw)

    def sphere(self, chunk, mat, center, radii, segs=10, rings=6, tile=None, rot=None, smooth=True):
        """UV ellipsoid. radii can be a float or (rx,ry,rz)."""
        if isinstance(radii, (int, float)):
            rx = ry = rz = float(radii)
        else:
            rx, ry, rz = radii
        cx, cy, cz = center
        t = tile_size(mat, tile)
        local = []
        for r in range(rings + 1):
            phi = math.pi * r / rings  # 0 top .. pi bottom
            sp, cp = math.sin(phi), math.cos(phi)
            row = []
            for s in range(segs + 1):
                th = 2 * math.pi * s / segs
                row.append((rx * sp * math.cos(th), ry * sp * math.sin(th), rz * cp))
            local.append(row)
        # rotate + translate
        if rot:
            m = Euler(rot, "XYZ").to_matrix()
            local = [[tuple(m @ Vector(p)) for p in row] for row in local]
        pts = [[(p[0] + cx, p[1] + cy, p[2] + cz) for p in row] for row in local]
        for r in range(rings):
            for s in range(segs):
                if r == 0:
                    q = [pts[0][0], pts[1][s], pts[1][s + 1]]
                    uv = [((s + 0.5) / segs, 1), (s / segs, 1 - 1 / rings), ((s + 1) / segs, 1 - 1 / rings)]
                    # top fan winding
                    uv = [(u * 2 * math.pi * max(rx, ry) / t, v * math.pi * rz / t) for u, v in uv]
                    self.face(chunk, mat, q, uv, smooth)
                elif r == rings - 1:
                    q = [pts[r][s], pts[rings][0], pts[r][s + 1]]
                    uv = [(s / segs * 2 * math.pi * max(rx, ry) / t, (1 - r / rings) * math.pi * rz / t),
                          ((s + 0.5) / segs * 2 * math.pi * max(rx, ry) / t, 0),
                          ((s + 1) / segs * 2 * math.pi * max(rx, ry) / t, (1 - r / rings) * math.pi * rz / t)]
                    self.face(chunk, mat, q, uv, smooth)
                else:
                    q = [pts[r][s], pts[r + 1][s], pts[r + 1][s + 1], pts[r][s + 1]]
                    uv = [(s / segs * 2 * math.pi * max(rx, ry) / t, (1 - r / rings) * math.pi * rz / t),
                          (s / segs * 2 * math.pi * max(rx, ry) / t, (1 - (r + 1) / rings) * math.pi * rz / t),
                          ((s + 1) / segs * 2 * math.pi * max(rx, ry) / t, (1 - (r + 1) / rings) * math.pi * rz / t),
                          ((s + 1) / segs * 2 * math.pi * max(rx, ry) / t, (1 - r / rings) * math.pi * rz / t)]
                    self.face(chunk, mat, q, uv, smooth)

    def gable_roof(self, chunk, mat, x0, x1, y0, y1, z_eave, rise, ridge="y", tile=None, overhang=0.35):
        """Gabled corrugated/tiled roof. ridge='y': ridge runs along Y (slopes fall in X)."""
        t = tile_size(mat, tile)
        if ridge == "y":
            xa, xb = x0 - overhang, x1 + overhang
            ya, yb = y0 - overhang, y1 + overhang
            xm = (x0 + x1) / 2.0
            zr = z_eave + rise
            # west slope (normal has -x,+z)
            w0, w1 = (xa, ya, z_eave), (xa, yb, z_eave)
            r0, r1 = (xm, ya, zr), (xm, yb, zr)
            slope_len = math.hypot(xm - xa, rise)
            self.quad(chunk, mat, [w0, r0, r1, w1],
                      [(0, 0), (slope_len / t, 0), (slope_len / t, (yb - ya) / t), (0, (yb - ya) / t)])
            e0, e1 = (xb, ya, z_eave), (xb, yb, z_eave)
            self.quad(chunk, mat, [r0, e0, e1, r1],
                      [(0, 0), (slope_len / t, 0), (slope_len / t, (yb - ya) / t), (0, (yb - ya) / t)])
            # gable ends (triangles)
            for yy, flip in ((y0, False), (y1, True)):
                p0, p1, pr = (x0, yy, z_eave), (x1, yy, z_eave), (xm, yy, zr)
                if flip:
                    self.face(chunk, mat, [p1, p0, pr], [(0, 0), ((x1 - x0) / t, 0), ((x1 - x0) / (2 * t), rise / t)])
                else:
                    self.face(chunk, mat, [p0, p1, pr], [(0, 0), ((x1 - x0) / t, 0), ((x1 - x0) / (2 * t), rise / t)])
            # thin fascia along eaves
            self.box(chunk, "concrete_dark", (xa, (ya + yb) / 2, z_eave - 0.08), (0.12, yb - ya, 0.18))
            self.box(chunk, "concrete_dark", (xb, (ya + yb) / 2, z_eave - 0.08), (0.12, yb - ya, 0.18))
        else:
            xa, xb = x0 - overhang, x1 + overhang
            ya, yb = y0 - overhang, y1 + overhang
            ym = (y0 + y1) / 2.0
            zr = z_eave + rise
            # south slope
            s0, s1 = (xa, ya, z_eave), (xb, ya, z_eave)
            r0, r1 = (xa, ym, zr), (xb, ym, zr)
            slope_len = math.hypot(ym - ya, rise)
            self.quad(chunk, mat, [s0, s1, r1, r0],
                      [(0, 0), ((xb - xa) / t, 0), ((xb - xa) / t, slope_len / t), (0, slope_len / t)])
            n0, n1 = (xa, yb, z_eave), (xb, yb, z_eave)
            self.quad(chunk, mat, [r0, r1, n1, n0],
                      [(0, 0), ((xb - xa) / t, 0), ((xb - xa) / t, slope_len / t), (0, slope_len / t)])
            for xx, west in ((x0, True), (x1, False)):
                p0, p1, pr = (xx, y0, z_eave), (xx, y1, z_eave), (xx, ym, zr)
                if west:
                    # out-ward normal -X for the west gable
                    self.face(chunk, mat, [p1, p0, pr], [(0, 0), ((y1 - y0) / t, 0), ((y1 - y0) / (2 * t), rise / t)])
                else:
                    self.face(chunk, mat, [p0, p1, pr], [(0, 0), ((y1 - y0) / t, 0), ((y1 - y0) / (2 * t), rise / t)])
            self.box(chunk, "concrete_dark", ((xa + xb) / 2, ya, z_eave - 0.08), (xb - xa, 0.12, 0.18))
            self.box(chunk, "concrete_dark", ((xa + xb) / 2, yb, z_eave - 0.08), (xb - xa, 0.12, 0.18))

    def finalize(self, collection_for_chunk):
        """Build Blender mesh objects. Returns list of created objects."""
        objs = []
        for chunk, mats in sorted(self.acc.items(), key=lambda kv: kv[0]):
            col = collection_for_chunk(chunk)
            for mat_key, d in mats.items():
                if not d["v"]:
                    continue
                name = f"{chunk}__{mat_key}"
                mesh = bpy.data.meshes.new(name)
                mesh.from_pydata(d["v"], [], d["f"])
                mesh.update()
                uv = mesh.uv_layers.new(name="UVMap")
                k = 0
                for fi, poly in enumerate(mesh.polygons):
                    poly.use_smooth = d["s"][fi]
                    for li in poly.loop_indices:
                        u, v = d["uv"][k]
                        uv.data[li].uv = (u, v)
                        k += 1
                mat = get_mat(mat_key)
                mesh.materials.append(mat)
                # NOTE: single material per object keeps material slots trivial
                obj = bpy.data.objects.new(name, mesh)
                col.objects.link(obj)
                obj["chunk"] = chunk
                obj["material_key"] = mat_key
                objs.append(obj)
        return objs


# ---------------------------------------------------------------------------
# Collections, markers, lights, text
# ---------------------------------------------------------------------------
def ensure_collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def add_marker(name, loc, col_name="11_Markers", size=0.4, display="PLAIN_AXES"):
    col = ensure_collection(col_name)
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = display
    e.empty_display_size = size
    e.location = loc
    col.objects.link(e)
    return e


def add_light(name, loc, energy=300, color=(1.0, 0.85, 0.7), radius=0.5, kind="POINT", rot=None,
              col_name="13_PreviewLights", spot_size=1.2, size=1.0):
    col = ensure_collection(col_name)
    data = bpy.data.lights.new(name, type=kind)
    data.energy = energy
    data.color = color
    if kind == "POINT":
        data.shadow_soft_size = radius
    elif kind == "SPOT":
        data.spot_size = spot_size
        data.spot_blend = 0.5
        data.shadow_soft_size = radius
    elif kind == "AREA":
        data.size = size
    elif kind == "SUN":
        data.angle = radius
    obj = bpy.data.objects.new(name, data)
    obj.location = loc
    if rot is not None:
        obj.rotation_euler = rot
    col.objects.link(obj)
    return obj


def load_font(font_path=r"C:\Windows\Fonts\Nirmala.ttc"):
    if font_path in FONT_CACHE:
        return FONT_CACHE[font_path]
    try:
        f = bpy.data.fonts.load(font_path)
    except Exception as e:
        print("Font load failed", font_path, e)
        return None
    FONT_CACHE[font_path] = f
    return f


def hindi_text(name, text, loc, size=0.5, facing="south", mat="hindi_white", extrude=0.012, bold_offset=0.0):
    """Create a real 3D Devanagari sign line (HarfBuzz-shaped by Blender), converted to mesh."""
    col = ensure_collection("10_Hindi_Signs")
    font = load_font(r"C:\Windows\Fonts\Nirmala.ttc")
    cu = bpy.data.curves.new(name, "FONT")
    cu.body = text
    if font:
        cu.font = font
    cu.size = size
    cu.align_x = "CENTER"
    cu.align_y = "CENTER"
    cu.extrude = extrude
    cu.bevel_depth = 0.0
    cu.offset = bold_offset
    cu.resolution_u = 3
    obj = bpy.data.objects.new(name, cu)
    col.objects.link(obj)
    obj.location = loc
    rots = {"south": (math.radians(90), 0, 0), "north": (math.radians(90), 0, math.radians(180)),
            "east": (math.radians(90), 0, math.radians(90)), "west": (math.radians(90), 0, math.radians(-90))}
    obj.rotation_euler = rots[facing]
    obj.data.materials.append(get_mat(mat))
    # convert to mesh so it is exported in FBX
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    try:
        bpy.ops.object.convert(target="MESH")
    except Exception as e:
        print("Hindi text convert failed", name, e)
    obj.select_set(False)
    obj["chunk"] = "HINDI_Signs"
    return obj
