"""Phase 2 - generates simplified collision proxies for the town.
Output: Blender/exports/TownCollision.json (Blender coordinates, z up).
Enterables (SHOP_/HOUSE_/WARE_) are NOT here - Unity uses MeshColliders on their real meshes.
solid rules: one band-sliced AABB per object prefix (building envelope, ignores floating signs/awnings)
hollow rules: loose-part clustering (keeps walls / props as separate boxes, rejects hollow loop fills)
"""
import os
import re
import json
import bpy
import bmesh
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Blender", "exports", "TownCollision.json")
bpy.ops.wm.open_mainfile(filepath=os.path.join(ROOT, "Blender", "exports", "IndianTown.blend"))

BAND_Z0, BAND_Z1 = 0.22, 2.2
GAP = 0.25


def loose_aabbs(o):
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.verts.ensure_lookup_table()
    seen = [False] * len(bm.verts)
    mw = o.matrix_world
    out = []
    for v in bm.verts:
        if seen[v.index]:
            continue
        stack = [v]
        seen[v.index] = True
        mn = [1e9, 1e9, 1e9]
        mx = [-1e9, -1e9, -1e9]
        while stack:
            cur = stack.pop()
            p = mw @ cur.co
            for i in range(3):
                if p[i] < mn[i]:
                    mn[i] = p[i]
                if p[i] > mx[i]:
                    mx[i] = p[i]
            for e in cur.link_edges:
                ov = e.other_vert(cur)
                if not seen[ov.index]:
                    seen[ov.index] = True
                    stack.append(ov)
        out.append((mn, mx))
    bm.free()
    return out


_part_cache = {}


def band_parts(o, min_area, thin_ok=False):
    """loose-part AABBs clipped to the walk band.
    thin_ok=True (solid rules): zero-thickness walls/planes still count, only the
    overall envelope is used. thin_ok=False (hollow rules): real footprint boxes only."""
    key = (o.name, min_area, thin_ok)
    if key in _part_cache:
        return _part_cache[key]
    parts = []
    for mn, mx in loose_aabbs(o):
        if mn[2] > BAND_Z1 or mx[2] < BAND_Z0:
            continue
        w = mx[0] - mn[0]
        d = mx[1] - mn[1]
        if thin_ok:
            if max(w, d) < 0.06:
                continue
        else:
            if w * d < min_area or w < 0.06 or d < 0.06:
                continue
        parts.append([mn[0], mn[1], mx[0], mx[1], w * d, mx[2]])
    _part_cache[key] = parts
    return parts


def merge_pass(cl, solid, ratio):
    """cl: list of [x0,y0,x1,y1,sumArea,zmax,nparts] sorted by x0. One sweep pass."""
    cl.sort(key=lambda c: c[0])
    out = []
    i = 0
    n = len(cl)
    while i < n:
        a = list(cl[i])
        i += 1
        while i < n and cl[i][0] <= a[2] + GAP:
            b = cl[i]
            if not (a[1] - GAP > b[3] or b[1] - GAP > a[3]):
                nx0, ny0 = min(a[0], b[0]), min(a[1], b[1])
                nx1, ny1 = max(a[2], b[2]), max(a[3], b[3])
                narea = (nx1 - nx0) * (ny1 - ny0)
                if solid or narea <= ratio * (a[4] + b[4]):
                    a = [nx0, ny0, nx1, ny1, a[4] + b[4], max(a[5], b[5]), a[6] + b[6]]
                    i += 1
                    continue
            i += 1
        out.append(a)
    return out


def cluster(parts, solid):
    cl = [[p[0], p[1], p[2], p[3], p[4], p[5], 1] for p in parts]
    ratio = 1.45
    for _ in range(12):
        new = merge_pass(cl, solid, ratio)
        if len(new) == len(cl):
            break
        cl = new
    return cl


RULES = [
    # (tag, regex, mode, kind)
    ("ROWH", r"^ROWH_(?!Approach)\w+?__", "solid", "building"),
    ("SHOPS", r"^SHOPS_(?!.*Forecourt)\w+?__", "solid", "building"),
    ("MALL_GF", r"^MALL_GF__", "solid", "building"),
    ("MALL_Entrance", r"^MALL_Entrance__", "solid", "building"),
    ("APT_Body", r"^APT_\w+?_Body__", "solid", "building"),
    ("HOSP_GF", r"^HOSP_GF__", "solid", "building"),
    ("HOSP_Entrance", r"^HOSP_Entrance__", "solid", "building"),
    ("SCH_Ground", r"^SCH_Ground__", "solid", "building"),
    ("SCH_Entrance", r"^SCH_Entrance__", "solid", "building"),
    ("SCH_Portico", r"^SCH_Portico__", "solid", "building"),
    ("MANDI_Stall", r"^MANDI_Stall\w+?__", "solid", "building"),
    ("MANDI_Office", r"^MANDI_Office__", "solid", "building"),
    ("MANDI_Truck", r"^MANDI_Truck__", "solid", "building"),
    ("AUTOSTAND_Shelter", r"^AUTOSTAND_Shelter__", "solid", "building"),
    ("AUTOSTAND_TeaStall", r"^AUTOSTAND_TeaStall__", "solid", "building"),
    ("AUTOSTAND_Auto", r"^AUTOSTAND_Auto\d+?__", "solid", "building"),
    ("BUSSTOP_Bus", r"^BUSSTOP_Bus\d+?__", "solid", "building"),
    ("BUSSTOP_Kiosk", r"^BUSSTOP_Kiosk__", "solid", "building"),
    ("PROPS_Bike", r"^PROPS_Parked_Bike\d+?__", "solid", "prop"),
    # hollow rules
    ("APT_Porch", r"^APT_\w+?_Porch__", "hollow", "prop"),
    ("SCH_Gates", r"^SCH_Gates__", "hollow", "prop"),
    ("MANDI_Gate", r"^MANDI_Gate__", "hollow", "prop"),
    ("PARK", r"^PARK_(Gazebo|Office|Fountain|Playground|SouthGate|Gate|Walls|Planters|Benches)__", "hollow", "prop"),
    ("AUTOSTAND_Pole", r"^AUTOSTAND_(Sign|Lamps)__", "hollow", "prop"),
    ("BUSSTOP_Hollow", r"^BUSSTOP_(Benches|Walls|Railing|Green|Sign|Clock|Shelter)__", "hollow", "building"),
    ("PROPS_Hollow", r"^PROPS_(StreetFurniture|TrafficLights|DirectionBoards|Hoardings|BusQueue)__", "hollow", "prop"),
    ("MALLPARK_Hollow", r"^MALLPARK_(Hedges|Median|Sign|Lamps|Curbs)__", "hollow", "prop"),
]

meshes = [o for o in bpy.data.objects if o.type == "MESH"]
boxes = []
tree_list = []
summary = []


def add_box(tag, src, kind, x0, y0, x1, y1, zmax):
    w, d = x1 - x0, y1 - y0
    if w < 0.12 or d < 0.12:
        return False
    h = min(6.0, max(0.55, zmax))
    boxes.append({"n": "%s/%s" % (tag, src), "k": kind,
                  "min": [round(x0, 3), round(y0, 3), 0.0], "max": [round(x1, 3), round(y1, 3), round(h, 3)]})
    return True


for tag, regex, mode, kind in RULES:
    rx = re.compile(regex)
    by_prefix = {}
    for o in meshes:
        m = rx.match(o.name)
        if not m:
            continue
        prefix = o.name.split("__")[0]
        by_prefix.setdefault(prefix, []).append(o)
    if not by_prefix:
        print("COLLGEN WARN no objects for", tag, regex, flush=True)
        continue
    nparts = 0
    nbox = 0
    if mode == "solid":
        for prefix in sorted(by_prefix):
            parts = []
            for o in by_prefix[prefix]:
                parts += band_parts(o, 0.0, thin_ok=True)
            nparts += len(parts)
            if not parts:
                continue
            x0 = min(p[0] for p in parts)
            y0 = min(p[1] for p in parts)
            x1 = max(p[2] for p in parts)
            y1 = max(p[3] for p in parts)
            zmax = max(p[5] for p in parts)
            if add_box(tag, prefix, kind, x0, y0, x1, y1, zmax):
                nbox += 1
    else:
        for prefix in sorted(by_prefix):
            parts = []
            for o in by_prefix[prefix]:
                parts += band_parts(o, 0.03)
            nparts += len(parts)
            if not parts:
                continue
            for c in cluster(parts, solid=False):
                if add_box(tag, prefix, kind, c[0], c[1], c[2], c[3], c[5]):
                    nbox += 1
    summary.append("%-18s prefixes=%-3d parts=%-5d boxes=%d" % (tag, len(by_prefix), nparts, nbox))
    print("COLLGEN", summary[-1], flush=True)

for o in meshes:
    if o.name.startswith("CAR_"):
        mn, mx = [1e9] * 3, [-1e9] * 3
        for c in o.bound_box:
            p = o.matrix_world @ Vector(c)
            for i in range(3):
                mn[i] = min(mn[i], p[i])
                mx[i] = max(mx[i], p[i])
        boxes.append({"n": o.name, "k": "car", "min": [round(v, 3) for v in mn], "max": [round(v, 3) for v in mx]})
    elif o.name.startswith("TREE3D_"):
        tree_list.append({"n": o.name, "x": round(o.location.x, 3), "y": round(o.location.y, 3)})

data = {"boxes": boxes, "trees": tree_list}
with open(OUT, "w", encoding="utf-8") as f:
    json.dump(data, f, separators=(",", ":"))
print("COLLGEN TOTAL boxes=%d cars=%d trees=%d bytes=%d" % (
    len([b for b in boxes if b["k"] != "car"]), len([b for b in boxes if b["k"] == "car"]), len(tree_list),
    os.path.getsize(OUT)), flush=True)


def block_at(x, y):
    return [b["n"] for b in boxes if b["k"] not in ("car", "tree") and b["min"][0] - 0.3 < x < b["max"][0] + 0.3
            and b["min"][1] - 0.3 < y < b["max"][1] + 0.3]


for label, x, y in [("shop door", 41.0, 11.0), ("house door", -58.2, 39.7), ("home gate", -57.9, 37.7),
                    ("warehouse shutter", -115.5, -14.0), ("shop street", 41.0, 4.0), ("house outside", -57.9, 36.2),
                    ("warehouse apron", -115.5, -11.5), ("house yard", -58.2, 42.0)]:
    print("COLLGEN CHECK %-18s (%6.1f,%6.1f) blockers=%s" % (label, x, y, block_at(x, y)), flush=True)
