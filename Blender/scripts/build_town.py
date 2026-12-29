"""Assemble the full Indian town map in Blender, save .blend, export FBX with embedded
textures, and write marker / metadata JSON for the Unity importer."""
import os
import sys
import json
import math
import time
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
ROOT = os.path.dirname(os.path.dirname(HERE))  # project root
EXPORT_DIR = os.path.join(os.path.dirname(HERE), "exports")
os.makedirs(EXPORT_DIR, exist_ok=True)

from town_lib import Builder, ensure_collection  # noqa: E402
from town_ground import build_ground, build_roads, build_sidewalks, build_markings  # noqa: E402
from town_hero_shop import build_shop  # noqa: E402
from town_hero_house import build_house  # noqa: E402
from town_warehouse import build_warehouse  # noqa: E402
from town_shops import build_market_row, build_sw_row  # noqa: E402
from town_mall import build_mall  # noqa: E402
from town_hospital import build_hospital  # noqa: E402
from town_school import build_school  # noqa: E402
from town_busstand import build_busstand  # noqa: E402
from town_mandi import build_mandi  # noqa: E402
from town_apartments import build_apartments  # noqa: E402
from town_park import build_park, build_auto_stand  # noqa: E402
from town_props import build_props  # noqa: E402
from town_rowhouses import build_rowhouses  # noqa: E402
from town_user_assets import build_user_assets, clear_registries  # noqa: E402

PREFIX_COLLECTION = [
    ("GROUND_", "02_Ground"),
    ("ROAD_", "03_Roads"),
    ("WALK_", "04_Sidewalks"),
    ("SHOPS_", "08_ShopRows"),
    ("SHOP_", "05_HeroShop"),
    ("HOUSE_", "06_HeroHouse"),
    ("WARE_", "07_Warehouse"),
    ("MALLPARK_", "17_Props"),
    ("MALL_", "09_Mall"),
    ("HOSP_", "10_Hospital"),
    ("SCH_", "11_School"),
    ("BUSSTOP_", "12_BusStand"),
    ("MANDI_", "13_Mandi"),
    ("APT_", "14_Apartments"),
    ("PARK_", "15_Park"),
    ("AUTOSTAND_", "16_AutoStand"),
    ("PROPS_", "17_Props"),
    ("ROWH_", "18_RowHouses"),
]


def collection_for_chunk(chunk):
    for pref, col in PREFIX_COLLECTION:
        if chunk.startswith(pref):
            return ensure_collection(col)
    print("WARN unmapped chunk prefix:", chunk)
    return ensure_collection("99_Misc")


def setup_preview_rig(scene):
    rig = ensure_collection("00_PreviewRig")
    # world sky
    world = bpy.data.worlds.new("TownSky")
    world.use_nodes = True
    bg = next((n for n in world.node_tree.nodes if n.type == "BACKGROUND"), None)
    if bg:
        bg.inputs[0].default_value = (0.42, 0.58, 0.82, 1.0)
        bg.inputs[1].default_value = 0.85
    scene.world = world
    # sun
    sun_data = bpy.data.lights.new("Sun_Preview", type="SUN")
    sun_data.energy = 3.4
    sun_data.color = (1.0, 0.94, 0.84)
    sun_data.angle = 0.06
    sun = bpy.data.objects.new("Sun_Preview", sun_data)
    sun.rotation_euler = (math.radians(52), math.radians(8), math.radians(38))
    rig.objects.link(sun)
    # camera
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.lens = 28
    cam_data.clip_end = 800
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    cam.location = (110.0, -130.0, 75.0)
    cam.rotation_euler = (math.radians(64), 0.0, math.radians(32))
    rig.objects.link(cam)
    scene.camera = cam
    return cam


def export_fbx(fbx_path, scene):
    # select mesh + marker empties only (skip camera, sun, preview point lights)
    for o in bpy.data.objects:
        o.select_set(False)
    sel = []
    for o in scene.objects:
        if o.type == "MESH":
            sel.append(o)
        elif o.type == "EMPTY" and not o.name.startswith("_"):
            sel.append(o)
    for o in sel:
        o.select_set(True)
    if sel:
        bpy.context.view_layer.objects.active = sel[0]
    try:
        bpy.ops.file.pack_all()
    except Exception as e:
        print("WARN pack_all:", e)
    kwargs = dict(
        filepath=fbx_path, use_selection=True, object_types={"MESH", "EMPTY"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", use_mesh_modifiers=False,
        mesh_smooth_type="FACE", use_custom_props=True,
        path_mode="COPY", embed_textures=True, bake_anim=False,
        use_triangles=False, add_leaf_bones=False, use_tspace=False,
    )
    try:
        bpy.ops.export_scene.fbx(**kwargs)
    except TypeError as e:
        print("WARN fbx kwargs fallback:", e)
        for k in ("use_tspace", "apply_scale_options", "use_triangles", "mesh_smooth_type", "embed_textures"):
            kwargs.pop(k, None)
        bpy.ops.export_scene.fbx(**kwargs)
    return len(sel)


def write_meta(scene, objs, extra=None):
    lo = [1e9] * 3
    hi = [-1e9] * 3
    polys = 0
    verts = 0
    mats = set()
    col_stats = {}
    for o in objs:
        n = len(o.data.polygons)
        polys += n
        verts += len(o.data.vertices)
        for ms in o.data.materials:
            if ms:
                mats.add(ms.name)
        col = o.users_collection[0].name if o.users_collection else "?"
        cs = col_stats.setdefault(col, {"objects": 0, "polys": 0})
        cs["objects"] += 1
        cs["polys"] += n
        mw = o.matrix_world
        for v in o.data.vertices:
            w = mw @ v.co
            for i in range(3):
                lo[i] = min(lo[i], w[i])
                hi[i] = max(hi[i], w[i])
    markers = []
    for col_name in ("11_Markers", "12_LightPositions"):
        col = bpy.data.collections.get(col_name)
        if not col:
            continue
        for o in sorted(col.objects, key=lambda x: x.name):
            markers.append({
                "name": o.name, "collection": col_name,
                "pos": [round(o.location.x, 3), round(o.location.y, 3), round(o.location.z, 3)],
                "display": o.empty_display_type,
            })
    meta = {
        "generated": time.strftime("%Y-%m-%d %H:%M:%S"),
        "blenderVersion": bpy.app.version_string,
        "defaultShopName": "Phone Shop Simulator",
        "coordinateSystem": "Blender: X east, Y north, Z up (metres). FBX exported Y-up for Unity.",
        "objects": len(objs),
        "totalPolys": polys,
        "totalVerts": verts,
        "materials": sorted(mats),
        "materialCount": len(mats),
        "boundsMin": [round(x, 2) for x in lo],
        "boundsMax": [round(x, 2) for x in hi],
        "collections": col_stats,
        "markerCount": len(markers),
        "plots": {
            "heroShop": [34, 56, 11, 30], "playerHouse": [-68, -48, 39, 57], "playerYard": [-70.4, -45.6, 37.7, 59.4],
            "warehouse": [-132, -102, -42, -14], "mall": [34, 66, -52, -16], "mallParking": [68, 90, -62, -14],
            "park": [-72, -34, -62, -32], "autoStand": [-28, -6, -45, -30],
            "marketRow": [-79, 9.6, 12.5, 29.5], "southRow": [-79, 9.6, -28, -12],
            "busStand": [105, 140, -25, -10], "mandi": [105.5, 143, -62.5, -27.5],
            "hospital": [106, 142, 42, 68], "school": [106, 142, 14, 38],
        },
        "roads": {
            "mainBazaar": [-150, 150, -7, 7], "northRing": [-150, 150, 71, 81], "southRing": [-150, 150, -79, -69],
            "stationRoad": [-94, -82, -86, 88], "marketRoad": [12, 24, -86, 88], "eastRoad": [93, 103, -86, 88],
        },
        "keyMarkers": [m for m in markers if m["name"].startswith("MARKER_")],
    }
    if extra:
        meta.update(extra)
    with open(os.path.join(EXPORT_DIR, "IndianTown_markers.json"), "w", encoding="utf-8") as f:
        json.dump(markers, f, indent=1)
    with open(os.path.join(EXPORT_DIR, "IndianTown_meta.json"), "w", encoding="utf-8") as f:
        json.dump(meta, f, indent=1)
    return meta


def main():
    t0 = time.time()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.name = "IndianTown"
    clear_registries()
    B = Builder()
    steps = [
        ("ground", build_ground), ("roads", build_roads), ("sidewalks", build_sidewalks), ("markings", build_markings),
        ("hero_shop", build_shop), ("hero_house", build_house), ("warehouse", build_warehouse),
        ("market_row", build_market_row), ("sw_row", build_sw_row), ("mall", build_mall),
        ("hospital", build_hospital), ("school", build_school), ("busstand", build_busstand), ("mandi", build_mandi),
        ("apartments", build_apartments), ("park", build_park), ("auto_stand", build_auto_stand),
        ("props", build_props), ("rowhouses", build_rowhouses),
    ]
    for name, fn in steps:
        ts = time.time()
        fn(B)
        print(f"BUILT {name} in {time.time() - ts:.1f}s (total {time.time() - t0:.1f}s)")
    objs = B.finalize(collection_for_chunk)
    polys = sum(len(o.data.polygons) for o in objs)
    print(f"FINAL mesh_objects={len(objs)} polys={polys} in {time.time() - t0:.1f}s")

    # user-provided tree + car assets replace procedural trees and cars
    user_objs, user_info = build_user_assets()
    objs = list(objs) + list(user_objs)
    user_polys = sum(len(o.data.polygons) for o in user_objs)
    print(f"USER_ASSETS_ADDED objects={len(user_objs)} polys={user_polys} total_objects={len(objs)}")

    setup_preview_rig(scene)
    # make sure all material images are packed
    for img in bpy.data.images:
        if img.source == "FILE" and not img.packed_file:
            try:
                img.pack()
            except Exception as e:
                print("WARN image pack", img.name, e)

    blend_out = os.path.join(EXPORT_DIR, "IndianTown.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_out)
    print("SAVED", blend_out, os.path.getsize(blend_out))

    meta = write_meta(scene, objs, extra={"userAssets": user_info})
    print("META objects", meta["objects"], "polys", meta["totalPolys"], "materials", meta["materialCount"],
          "markers", meta["markerCount"])

    fbx_out = os.path.join(EXPORT_DIR, "IndianTown.fbx")
    nsel = export_fbx(fbx_out, scene)
    print("EXPORTED", fbx_out, "bytes", os.path.getsize(fbx_out), "selected", nsel)
    print(f"BUILD_OK total_time={time.time() - t0:.1f}s")


if __name__ == "__main__":
    main()
