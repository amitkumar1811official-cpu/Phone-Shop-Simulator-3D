"""Integration of the user-supplied asset packs into the town build.

  * Models/stylized-tree/source/oak 01.fbx  -> the ONLY tree used in the town.
        Every single tree placement is real 3D geometry built from the user's
        oak: its 29,826 individual leaf cards are thinned with area-preserving
        scaling and its trunk/branches are collapse-decimated into four LOD
        tiers (hero / mid / small / tiny). No billboard / PNG impostor trees.
  * Models/car-pack/source/fab.fbx -> all passenger cars (replaces the old
    procedural car()). Every parked car in the town is now an instance of one
    of the 10 user-supplied car models with its original textures.

tree()/car() only register placements; build_user_assets() creates the real
Blender objects after the procedural Builder has finalized.
"""
import os
import math
import json
import random
import glob
import time

import bpy
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
BLENDER_DIR = os.path.dirname(HERE)
ROOT = os.path.dirname(BLENDER_DIR)
MODELS_DIR = os.path.join(ROOT, "Models")
TEX_DIR = os.path.join(BLENDER_DIR, "textures")
TREE_FBX = os.path.join(MODELS_DIR, "stylized-tree", "source", "oak 01.fbx")
CAR_FBX = os.path.join(MODELS_DIR, "car-pack", "source", "fab.fbx")
CAR_TEX_DIRS = [
    os.path.join(MODELS_DIR, "car-pack", "textures"),
    os.path.join(MODELS_DIR, "car-pack", "source"),
]
# ---------------------------------------------------------------------------
# tuning
# ---------------------------------------------------------------------------
TREE_HERO_ZONES = [           # (zone label, (cx, cy), radius in metres)
    ("Park", (-53.0, -47.0), 24.0),
    ("Bazaar", (46.0, 16.0), 28.0),
    ("House", (-58.0, 48.0), 26.0),
]
# Four real-3D oak tiers: (key, leaf keep fraction, leaf card scale, trunk decimate ratio).
# A fresh random.Random(7) is used for every tier, so the kept leaf cards of a
# smaller tier are a strict subset of the larger tiers (consistent LOD chain).
TREE_TIERS = [
    ("hero",  0.075, 2.80, 0.0180),   # ~6.7k tris - hero zones (park / bazaar / house)
    ("mid",   0.045, 3.10, 0.0100),   # ~3.9k tris - main bazaar street corridor
    ("small", 0.030, 3.35, 0.0065),   # ~2.6k tris - apartments / peripheral streets
    ("tiny",  0.022, 3.60, 0.0045),   # ~1.9k tris - far east (mandi / bus stand)
]
TREE_TIER_SPEC = {k: {"leafKeep": f, "leafScale": s, "trunkRatio": r} for k, f, s, r in TREE_TIERS}
TREE_LEAF_RGB = (0.215, 0.47, 0.145)
TREE_TRUNK_RGB = (0.33, 0.205, 0.115)
TREE_GROUP_CELL = 48.0        # metres; non-hero tree names are grouped per grid cell

# model key (lower-case body object name minus " body") -> target length in metres
CAR_TARGET_LEN = {
    "compact": 3.75, "coupe": 4.40, "hatchback": 3.95, "minivan": 4.45,
    "offroad": 4.45, "pickup": 5.05, "sedan": 4.55, "sport": 4.35,
    "suv": 4.75, "wagon": 4.60,
}
# Manual front-direction overrides (True = front is +X). None = auto-detect from the
# lights.jpg atlas (red tail lights vs white head lights at each end of the car).
CAR_FRONT_OVERRIDE = {}

TREES = []
CARS = []
_USED_CAR_NAMES = set()
_CAR_SEQ = [0]


def clear_registries():
    TREES.clear()
    CARS.clear()
    _USED_CAR_NAMES.clear()
    _CAR_SEQ[0] = 0


# ---------------------------------------------------------------------------
# registration (called from town_parts.tree / town_vehicle.car)
# ---------------------------------------------------------------------------
def register_tree(chunk, x, y, kind="neem", scale=1.0, seed=0, base_z=0.0):
    TREES.append({
        "chunk": chunk, "x": float(x), "y": float(y), "kind": kind,
        "scale": float(scale), "seed": int(seed), "base_z": float(base_z),
    })


def register_car(chunk, x, y, yaw=0.0, color="white", style="sedan", z=0.0, lights_on=False):
    base = str(chunk)
    name = base
    n = 2
    while name in _USED_CAR_NAMES:
        name = "%s_%d" % (base, n)
        n += 1
    _USED_CAR_NAMES.add(name)
    _CAR_SEQ[0] += 1
    CARS.append({
        "name": name, "x": float(x), "y": float(y), "yaw": float(yaw),
        "color": color, "style": style, "z": float(z), "lights_on": bool(lights_on),
        "seq": _CAR_SEQ[0],
    })


def hero_zone_for(t):
    for label, (cx, cy), rad in TREE_HERO_ZONES:
        if (t["x"] - cx) ** 2 + (t["y"] - cy) ** 2 <= rad * rad:
            return label
    return None


def tree_tier_for(t):
    """Choose the real-3D oak tier for a placement (closer = denser mesh)."""
    if hero_zone_for(t):
        return "hero"
    x, y = t["x"], t["y"]
    ch = str(t.get("chunk", ""))
    if ch.startswith("MANDI") or ch.startswith("BUSSTOP"):
        return "tiny"
    if ch.startswith("PROPS") and abs(y) <= 26.0 and -100.0 <= x <= 125.0:
        return "mid"
    return "small"


def _tree_zone_name(x, y):
    """Readable group label for tree object names (non-hero zones use a 48 m grid)."""
    gx = int(math.floor(x / TREE_GROUP_CELL))
    gy = int(math.floor(y / TREE_GROUP_CELL))
    ew = "E" if gx >= 0 else "W"
    ns = "N" if gy >= 0 else "S"
    return "%s%02d_%s%02d" % (ew, abs(gx), ns, abs(gy))


# ---------------------------------------------------------------------------
# small helpers
# ---------------------------------------------------------------------------
def _select_only(objs, active=None):
    try:
        bpy.ops.object.select_all(action="DESELECT")
    except Exception:
        pass
    for o in objs:
        try:
            o.select_set(True)
        except Exception:
            pass
    if objs:
        bpy.context.view_layer.objects.active = active or objs[0]


def _remove_objects(objs):
    for o in list(objs):
        try:
            bpy.data.objects.remove(o, do_unlink=True)
        except Exception:
            pass


def _mesh_bbox(me):
    xs = [v.co.x for v in me.vertices]
    ys = [v.co.y for v in me.vertices]
    zs = [v.co.z for v in me.vertices]
    return (min(xs), max(xs)), (min(ys), max(ys)), (min(zs), max(zs))


def _recenter_mesh(me, center_xy=True, drop_z=True):
    (x0, x1), (y0, y1), (z0, z1) = _mesh_bbox(me)
    tx = -(x0 + x1) / 2.0 if center_xy else 0.0
    ty = -(y0 + y1) / 2.0 if center_xy else 0.0
    tz = -z0 if drop_z else 0.0
    if abs(tx) > 1e-9 or abs(ty) > 1e-9 or abs(tz) > 1e-9:
        me.transform(Matrix.Translation((tx, ty, tz)))


# ---------------------------------------------------------------------------
# TREE: real 3D oak meshes (leaf-card thinning + trunk decimation, 4 LOD tiers)
# ---------------------------------------------------------------------------
_OAK_MATS = {}


def _cleanup_loose(me):
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    loose = [v for v in bm.verts if not v.link_faces]
    if loose:
        bmesh.ops.delete(bm, geom=loose, context="VERTS")
    bm.to_mesh(me)
    bm.free()
    me.update()


def _keep_material_faces(ob, mat_index, mat):
    """Delete faces not using mat_index. Materials are cleared only AFTER the
    deletion because clearing slots resets every polygon's material_index to 0."""
    import bmesh
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    kill = [f for f in bm.faces if f.material_index != mat_index]
    bmesh.ops.delete(bm, geom=kill, context="FACES")
    loose = [v for v in bm.verts if not v.link_faces]
    if loose:
        bmesh.ops.delete(bm, geom=loose, context="VERTS")
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    me.materials.append(mat)
    for p in me.polygons:
        p.material_index = 0
        p.use_smooth = False
    me.update()


def _oak_leaf_mesh(leaf_me, frac, scale, seed=7):
    """Thin the oak's individual leaf cards (each is a standalone quad) with a
    deterministic RNG and enlarge the kept cards about their own centre so the
    canopy keeps its coverage while using far fewer triangles."""
    rng = random.Random(seed)
    verts, faces = [], []
    for p in leaf_me.polygons:
        if rng.random() > frac:
            continue
        vs = [leaf_me.vertices[vi].co for vi in p.vertices]
        c = sum(vs, Vector((0.0, 0.0, 0.0))) / len(vs)
        base = len(verts)
        for v in vs:
            d = (v - c) * scale
            verts.append((c.x + d.x, c.y + d.y, c.z + d.z))
        faces.append(tuple(range(base, base + len(vs))))
    m = bpy.data.meshes.new("OAK_Leaves_Tmp")
    m.from_pydata(verts, [], faces)
    m.materials.append(_OAK_MATS["leaf"])
    for p in m.polygons:
        p.use_smooth = False
    m.update()
    return m


def _oak_trunk_object(trunk_me, ratio, col):
    ob = bpy.data.objects.new("OAK_Trunk_Tmp", trunk_me.copy())
    col.objects.link(ob)
    bpy.context.view_layer.update()
    if ratio < 0.999:
        _select_only([ob])
        mod = ob.modifiers.new("Decimate", "DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = ratio
        mod.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=mod.name)
    _cleanup_loose(ob.data)
    ob.data.materials.clear()
    ob.data.materials.append(_OAK_MATS["trunk"])
    for p in ob.data.polygons:
        p.material_index = 0
        p.use_smooth = False
    ob.data.update()
    return ob


def _build_oak_templates(col):
    """Import the user's oak once, split its leaf cards from its trunk/branches
    and build one real-3D template mesh per tier. Returns {key: (mesh, tris)}."""
    global _OAK_MATS
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=TREE_FBX)
    new = [o for o in bpy.data.objects if o not in before]
    new_names = set(o.name for o in new)   # capture before join() invalidates refs
    meshes = [o for o in new if o.type == "MESH"]
    if not meshes:
        raise RuntimeError("no mesh found in %s" % TREE_FBX)
    _select_only(meshes, meshes[0])
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.join()
    oak = bpy.context.view_layer.objects.active
    # the asset imports at 0.01 scale; x10 gives a 5.64 m tall mature oak
    oak.scale = (10.0, 10.0, 10.0)
    _select_only([oak], oak)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    me = oak.data
    _recenter_mesh(me, center_xy=True, drop_z=True)
    mats = list(me.materials)
    leaf_idx = next((i for i, m in enumerate(mats) if m and "leaf" in m.name.lower()), 0)
    trunk_idx = next((i for i, m in enumerate(mats) if m and "trunk" in m.name.lower()), 1)

    _OAK_MATS = {
        "leaf": _make_plain_mat("USER_Oak_Leaves", TREE_LEAF_RGB, rough=0.82, metallic=0.0, specular=0.25),
        "trunk": _make_plain_mat("USER_Oak_Trunk", TREE_TRUNK_RGB, rough=0.82, metallic=0.0, specular=0.25),
    }

    leaf_src = bpy.data.objects.new("OAK_LeafSrc_Tmp", me.copy())
    col.objects.link(leaf_src)
    _keep_material_faces(leaf_src, leaf_idx, _OAK_MATS["leaf"])
    trunk_src = bpy.data.objects.new("OAK_TrunkSrc_Tmp", me.copy())
    col.objects.link(trunk_src)
    _keep_material_faces(trunk_src, trunk_idx, _OAK_MATS["trunk"])
    print("USER_TREE_SRC leaf_quads=%d trunk_polys=%d" % (len(leaf_src.data.polygons), len(trunk_src.data.polygons)))

    templates = {}
    for key, frac, scale, tratio in TREE_TIERS:
        lm = _oak_leaf_mesh(leaf_src.data, frac, scale)
        tob = _oak_trunk_object(trunk_src.data, tratio, col)
        lob = bpy.data.objects.new("OAK_LeafTmp", lm)
        col.objects.link(lob)
        bpy.context.view_layer.update()
        _select_only([lob, tob], active=lob)
        bpy.ops.object.join()
        tmpl = bpy.context.view_layer.objects.active
        tmpl.name = "OAK_Tmpl_" + key
        tmpl.data.name = "OAK_Tier_" + key
        tri = sum(len(p.vertices) - 2 for p in tmpl.data.polygons)
        templates[key] = (tmpl.data, tri)
        print("USER_TREE_TIER %-5s polys=%-5d tris=%-5d verts=%-5d leafKeep=%.3f leafScale=%.2f trunkRatio=%.4f" %
              (key, len(tmpl.data.polygons), tri, len(tmpl.data.vertices), frac, scale, tratio))
        bpy.data.objects.remove(tmpl, do_unlink=True)   # mesh datablock stays for copying

    # clean up imported + source objects and orphaned import materials/images
    for o in list(bpy.data.objects):
        if o.name in new_names or o.name in ("OAK_LeafSrc_Tmp", "OAK_TrunkSrc_Tmp"):
            bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.materials):
        if m.users == 0 and not m.name.startswith(("USER_", "CAR_")):
            try:
                bpy.data.materials.remove(m)
            except Exception:
                pass
    for img in list(bpy.data.images):
        if img.users == 0:
            try:
                bpy.data.images.remove(img)
            except Exception:
                pass
    return templates


# ---------------------------------------------------------------------------
# CAR: object/texture normalisation
# ---------------------------------------------------------------------------
def _find_car_tex(basename):
    low = basename.lower()
    for d in CAR_TEX_DIRS:
        p = os.path.join(d, basename)
        if os.path.exists(p):
            return p
    for d in CAR_TEX_DIRS:
        for cand in glob.glob(os.path.join(d, "*")):
            if os.path.basename(cand).lower() == low:
                return cand
    return None


def _fix_car_images():
    for img in bpy.data.images:
        if img.source != "FILE":
            continue
        base = os.path.basename(img.filepath.replace("\\", "/"))
        if not base:
            continue
        p = _find_car_tex(base)
        if p:
            img.filepath = p
            try:
                img.reload()
            except Exception:
                pass


def _make_plain_mat(name, rgb, rough=0.4, metallic=0.0, emission=0.0, specular=None):
    mat = bpy.data.materials.get(name)
    if mat:
        bpy.data.materials.remove(mat)
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    if specular is not None:
        for key in ("Specular IOR Level", "Specular"):
            if key in bsdf.inputs:
                bsdf.inputs[key].default_value = specular
    if emission > 0:
        ec = bsdf.inputs.get("Emission Color") or bsdf.inputs.get("Emission")
        if ec:
            ec.default_value = (*rgb, 1.0)
        es = bsdf.inputs.get("Emission Strength")
        if es:
            es.default_value = emission
    mat.diffuse_color = (*rgb, 1.0)
    return mat


def _make_tex_mat(name, img, rough=0.38, metallic=0.0, emission=0.0):
    mat = bpy.data.materials.get(name)
    if mat:
        bpy.data.materials.remove(mat)
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (320, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (0, 0)
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.location = (-340, 0)
    tex.image = img
    tex.interpolation = "Linear"
    nt.links.new(bsdf.outputs[0], out.inputs["Surface"])
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    if emission > 0:
        ec = bsdf.inputs.get("Emission Color") or bsdf.inputs.get("Emission")
        if ec:
            nt.links.new(tex.outputs["Color"], ec)
        es = bsdf.inputs.get("Emission Strength")
        if es:
            es.default_value = emission
    mat.diffuse_color = (0.7, 0.7, 0.7, 1.0)
    return mat


def _car_source_image(mat):
    if mat is None or not mat.use_nodes:
        return None
    for n in mat.node_tree.nodes:
        if n.type == "TEX_IMAGE" and n.image is not None:
            if n.image.size[0] > 0:
                return n.image
    return None


_LIGHTS_PIX = [None]


def _lights_pixels():
    """Pixel array (bottom-up RGBA, linear floats) of lights.jpg for front/rear detection."""
    if _LIGHTS_PIX[0] is None:
        import numpy as np
        p = _find_car_tex("lights.jpg")
        if not p:
            raise RuntimeError("lights.jpg not found")
        img = bpy.data.images.load(p)
        W, H = img.size
        arr = np.empty(W * H * 4, dtype=np.float32)
        img.pixels.foreach_get(arr)
        _LIGHTS_PIX[0] = (arr.reshape(H, W, 4), W, H)
    return _LIGHTS_PIX[0]


def _detect_front_plus_x(me):
    """True if the white head-light cluster is on the +X end, False if the red
    tail-light cluster is on +X, None when inconclusive."""
    if not me.uv_layers:
        return None
    try:
        pix, W, H = _lights_pixels()
    except Exception as e:
        print("WARN lights pixels:", e)
        return None
    uvdata = me.uv_layers.active.data
    slots = [(m.name.lower() if m else "") for m in me.materials]
    (x0, x1), (y0, y1), (z0, z1) = _mesh_bbox(me)
    thr = 0.15 * (x1 - x0)
    acc = {1: [0.0, 0], -1: [0.0, 0]}
    for poly in me.polygons:
        mi = poly.material_index
        if mi >= len(slots) or ("optic" not in slots[mi] and "light" not in slots[mi]):
            continue
        cx = poly.center.x
        if abs(cx) < thr:
            continue
        side = 1 if cx > 0 else -1
        for li in poly.loop_indices:
            uv = uvdata[li].uv
            px = min(W - 1, max(0, int((uv.x % 1.0) * W)))
            py = min(H - 1, max(0, int((uv.y % 1.0) * H)))
            r, g, b, a = pix[py, px]
            acc[side][0] += float(r - 0.5 * (g + b))
            acc[side][1] += 1
    if acc[1][1] == 0 or acc[-1][1] == 0:
        return None
    rp = acc[1][0] / acc[1][1]
    rm = acc[-1][0] / acc[-1][1]
    print("  optics redness +X=%.3f (n=%d)  -X=%.3f (n=%d)" % (rp, acc[1][1], rm, acc[-1][1]))
    if rp > rm + 0.02:
        return False
    if rm > rp + 0.02:
        return True
    return None


def _normalize_car_mesh(me, key):
    """The car meshes in the pack are stored diagonally inside their local space,
    so align the long (principal) axis of the footprint to +X, scale to the target
    length, centre XY, put the wheel contact plane on z=0 and make the nose face +X."""
    import numpy as np
    n = len(me.vertices)
    co = np.empty(n * 3, dtype=np.float32)
    me.vertices.foreach_get("co", co)
    xy = co.reshape(n, 3)[:, :2].astype(np.float64)
    xy -= xy.mean(axis=0)
    cov = (xy.T @ xy) / max(n, 1)
    evals, evecs = np.linalg.eigh(cov)
    major = evecs[:, int(np.argmax(evals))]
    ang = math.atan2(float(major[1]), float(major[0]))
    me.transform(Matrix.Rotation(-ang, 4, "Z"))
    _recenter_mesh(me, center_xy=True, drop_z=True)
    (x0, x1), (y0, y1), (z0, z1) = _mesh_bbox(me)
    L = x1 - x0
    target = CAR_TARGET_LEN.get(key, 4.4)
    me.transform(Matrix.Scale(target / L, 4))
    # nose direction: lights atlas auto-detection, then optional manual override
    front_plus = _detect_front_plus_x(me)
    override = CAR_FRONT_OVERRIDE.get(key)
    if override is not None:
        front_plus = override
    if front_plus is False:
        me.transform(Matrix.Rotation(math.radians(180.0), 4, "Z"))
    _recenter_mesh(me, center_xy=True, drop_z=True)
    (x0, x1), (y0, y1), (z0, z1) = _mesh_bbox(me)
    print("USER_CAR_MESH %-10s L=%.2f W=%.2f H=%.2f front=%s polys=%d" %
          (key, x1 - x0, y1 - y0, z1 - z0, "+X" if front_plus is not False else "-X flipped", len(me.polygons)))


def _car_mat_sig(ob):
    return tuple(sorted(m.name for m in ob.data.materials if m is not None))


def _extract_car_meshes():
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=CAR_FBX)
    new = [o for o in bpy.data.objects if o not in before]
    new_names = set(o.name for o in new)   # capture before join() removes objects
    _fix_car_images()
    meshes = [o for o in new if o.type == "MESH"]

    # The pack stores every car's 4 wheels as separate "Wheel_*" objects placed
    # around the body (same transform + identical material set). Merge each
    # wheel set into its body BEFORE normalising so wheels inherit the PCA
    # alignment, scale, front flip and ground contact of their car.
    bodies = [o for o in meshes if "body" in o.name.lower() and not o.name.lower().startswith("cylinder")]
    wheel_sigs = {o.name: _car_mat_sig(o) for o in meshes if o.name.lower().startswith("wheel")}
    wheel_counts = {}
    for b in bodies:
        sig = _car_mat_sig(b)
        match_names = [n for n, s in wheel_sigs.items() if s == sig]
        if not match_names:
            bm = set(m.name for m in b.data.materials if m)
            match_names = [n for n, s in wheel_sigs.items() if bm & set(s)]
        match = [bpy.data.objects[n] for n in match_names if bpy.data.objects.get(n)]
        if not match:
            continue
        _select_only([b] + match, active=b)
        bpy.ops.object.join()
        wheel_counts[b.name] = len(match)
        for n in match_names:
            wheel_sigs.pop(n, None)
    print("USER_CAR_WHEELS", wheel_counts, "unmatched=", sorted(wheel_sigs.keys()))

    shared_glass = _make_plain_mat("CAR_Glass", (0.035, 0.055, 0.075), rough=0.12, metallic=0.25)
    shared_optics = None
    optics_fallback = None
    tex_mats = {}
    result = {}
    for o in bodies:
        nm = o.name.lower()
        key = nm.replace(" body", "").strip()
        me = o.data
        # bake the imported object rotation/scale into the mesh, then align footprint
        me.transform(o.matrix_basis.to_3x3().to_4x4())
        _normalize_car_mesh(me, key)
        for i, m in enumerate(list(me.materials)):
            ml = (m.name if m else "").lower()
            if "glass" in ml:
                me.materials[i] = shared_glass
            elif "optic" in ml or "light" in ml:
                if shared_optics is None:
                    limg = _car_source_image(m)
                    if limg is not None:
                        shared_optics = _make_tex_mat("CAR_Optics", limg, rough=0.22, metallic=0.0, emission=0.1)
                    else:
                        optics_fallback = _make_plain_mat("CAR_Optics", (0.95, 0.92, 0.82),
                                                          rough=0.25, metallic=0.0, emission=0.25)
                        shared_optics = optics_fallback
                me.materials[i] = shared_optics
            else:
                img = _car_source_image(m)
                if img is None:
                    me.materials[i] = shared_glass if "wheel" in ml or "wheek" in ml else shared_optics
                    continue
                stem = os.path.splitext(os.path.basename(img.filepath.replace("\\", "/")))[0]
                if "wheel" in ml or "wheek" in ml:
                    mat_name = "CAR_Wheel_%s" % stem
                    rough = 0.55
                else:
                    mat_name = "CAR_Body_%s" % key
                    rough = 0.38
                if mat_name not in tex_mats:
                    tex_mats[mat_name] = _make_tex_mat(mat_name, img, rough=rough)
                me.materials[i] = tex_mats[mat_name]
        me.name = "USER_Car_%s" % key
        result[key] = me

    # remove every imported object (mesh datablocks kept for result)
    _remove_objects([o for o in bpy.data.objects if o.name in new_names])
    # remove unlinked leftover import materials / images (cosmetic)
    for m in list(bpy.data.materials):
        if m.users == 0 and m.name not in ("CAR_Glass", "CAR_Optics") and not m.name.startswith("CAR_") and not m.name.startswith("USER_"):
            try:
                bpy.data.materials.remove(m)
            except Exception:
                pass
    for img in list(bpy.data.images):
        if img.users == 0 and img.name.startswith("Map #"):
            try:
                bpy.data.images.remove(img)
            except Exception:
                pass
    print("USER_CAR_MODELS", sorted(result.keys()))
    return result


def _pick_car(style, color, seq):
    c = (color or "").lower()
    yellow = {"yellow", "saffron"}
    blue = {"blue", "skyblue", "teal", "navy"}
    red = {"red", "maroon", "brightred", "orange", "pink"}
    light = {"white", "silver", "cream", "offwhite", "lightgrey"}
    dark = {"black", "darkgrey", "grey"}
    style = (style or "sedan").lower()
    if style == "van":
        return "minivan"
    if style == "suv":
        if c in ("green", "lightgreen", "teal"):
            return "offroad"
        return "suv"
    if style == "hatch":
        if c in yellow:
            return "hatchback"
        if c in blue or c in light:
            return "compact"
        return "hatchback" if seq % 2 == 0 else "compact"
    # sedans / taxis
    if c in yellow:
        return "sedan"
    if c in red:
        return "sport"
    if c in blue:
        return ("wagon", "coupe", "compact", "sport")[seq % 4]
    if c in light:
        return ("coupe", "wagon", "compact", "sport")[seq % 4]
    if c in dark:
        return ("suv", "sedan", "coupe", "wagon")[seq % 4]
    return ("sedan", "wagon", "coupe", "sport")[seq % 4]


# ---------------------------------------------------------------------------
# public builder
# ---------------------------------------------------------------------------
def build_user_assets(verbose=True):
    """Create all user-asset objects in the current scene. Returns (objects, info)."""
    t0 = time.time()
    from town_lib import ensure_collection
    col_trees = ensure_collection("19_UserTrees")
    col_cars = ensure_collection("20_UserCars")
    created = []
    info = {
        "treeTotal": len(TREES),
        "treeTiers": {k: 0 for k, _, _, _ in TREE_TIERS},
        "treeTierSpec": TREE_TIER_SPEC,
        "trees3D": [],
        "carCount": len(CARS), "cars": [],
    }

    # ------------------------------------------------------------------ trees
    # Every tree placement is a real 3D oak mesh (four tiers, no billboards).
    if TREES:
        templates = _build_oak_templates(col_trees)
        tier_tris = {k: v[1] for k, v in templates.items()}
        groups = {}
        for t in TREES:
            tier = tree_tier_for(t)
            hz = hero_zone_for(t)
            label = hz if hz else _tree_zone_name(t["x"], t["y"])
            groups.setdefault(label, []).append((t, tier))
        for label in sorted(groups.keys()):
            for i, (t, tier) in enumerate(groups[label], start=1):
                rng = random.Random(t["seed"] * 131 + int(abs(t["x"]) * 17) + 7)
                # own mesh datablock per object: the FBX exporter mis-assigns
                # material slots on linked duplicates
                mesh_i = templates[tier][0].copy()
                mesh_i.name = "USER_Oak_%s_%s_%02d" % (tier, label, i)
                obj = bpy.data.objects.new("TREE3D_%s_%02d" % (label, i), mesh_i)
                col_trees.objects.link(obj)
                obj.location = (t["x"], t["y"], t["base_z"])
                obj.rotation_euler = (0.0, 0.0, rng.random() * math.tau)
                s = t["scale"]
                obj.scale = (s, s, s)
                created.append(obj)
                info["treeTiers"][tier] += 1
                info["trees3D"].append({
                    "name": obj.name, "tier": tier, "zone": label, "kind": t["kind"],
                    "pos": [round(t["x"], 2), round(t["y"], 2), round(t["base_z"], 2)],
                    "scale": round(s, 2), "tris": int(round(tier_tris[tier] * s * s)),
                })
        for key, (tm, _) in templates.items():
            if tm.users == 0:
                bpy.data.meshes.remove(tm)

    # ------------------------------------------------------------------ cars
    car_meshes = {}
    if CARS:
        car_meshes = _extract_car_meshes()
        built = []
        for c in CARS:
            key = _pick_car(c["style"], c["color"], c["seq"])
            if key not in car_meshes:
                key = "sedan" if "sedan" in car_meshes else sorted(car_meshes.keys())[0]
            mesh_i = car_meshes[key].copy()
            mesh_i.name = "USE_Car_" + c["name"]
            obj = bpy.data.objects.new("CAR_" + c["name"], mesh_i)
            col_cars.objects.link(obj)
            obj.location = (c["x"], c["y"], c["z"])
            obj.rotation_euler = (0.0, 0.0, c["yaw"])
            created.append(obj)
            built.append({"name": obj.name, "model": key, "style": c["style"], "color": c["color"],
                          "pos": [round(c["x"], 2), round(c["y"], 2), round(c["z"], 3)],
                          "yaw": round(c["yaw"], 3)})
            info["cars"].append(built[-1])
        info["carModelsUsed"] = sorted(set(b["model"] for b in built))

    if verbose:
        tier_txt = " ".join("%s=%d" % (k, info["treeTiers"][k]) for k, _, _, _ in TREE_TIERS)
        tri_total = sum(t["tris"] for t in info["trees3D"])
        print("USER_ASSETS trees=%d (ALL real 3D oak meshes: %s; tree_tris~%d; billboards=0) cars=%d in %.1fs" %
              (len(TREES), tier_txt, tri_total, len(info["cars"]), time.time() - t0))
    return created, info
