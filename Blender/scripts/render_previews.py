"""Open the exported IndianTown.blend and render preview shots with Cycles CPU.
Usage: blender -b IndianTown.blend --python render_previews.py -- [shot names...]
"""
import os
import sys
import math
import time
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
BLEND_DIR = os.path.dirname(HERE)
OUT = os.path.join(BLEND_DIR, "previews")
os.makedirs(OUT, exist_ok=True)

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.device = "CPU"
sc.cycles.samples = 24
sc.cycles.use_adaptive_sampling = True
sc.cycles.adaptive_threshold = 0.04
try:
    sc.cycles.use_denoising = True
    sc.cycles.denoiser = "OPENIMAGEDENOISE"
except Exception as e:
    print("WARN denoise:", e)
    try:
        sc.cycles.use_denoising = False
    except Exception:
        pass
sc.render.resolution_x = 1120
sc.render.resolution_y = 700
sc.render.resolution_percentage = 100
sc.render.image_settings.file_format = "PNG"
try:
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.look = "AgX - Medium High Contrast"
except Exception as e:
    print("WARN view:", e)

# camera
cam_data = bpy.data.cameras.new("ShotCam")
cam_data.clip_start = 0.1
cam_data.clip_end = 1200
cam = bpy.data.objects.new("ShotCam", cam_data)
sc.collection.objects.link(cam)
sc.camera = cam


def look_at(c, target):
    d = Vector(target) - c.location
    c.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()


# shot: (file, cam_loc, target, lens, [optional exposure], [optional dim_preview_lights])
SHOTS = {
    "aerial": ("_town_aerial.png", (40.0, -235.0, 205.0), (-10.0, -4.0, 0.0), 28, 0.0, True),
    "aerial_n": ("_town_aerial_north.png", (30.0, 175.0, 120.0), (-10.0, 10.0, 0.0), 26, 0.0, True),
    "main_street": ("_town_main_street.png", (86.0, -3.6, 6.0), (28.0, 13.5, 5.0), 26, -0.2, False),
    "hero_shop": ("_town_hero_shop.png", (45.0, -6.5, 4.2), (45.5, 12.5, 5.2), 26, -0.2, False),
    "market_row": ("_town_market_row.png", (-64.0, -4.5, 5.0), (-42.0, 13.0, 4.6), 24, -0.2, False),
    "house": ("_town_house.png", (-33.5, 32.8, 12.5), (-58.0, 44.5, 3.4), 26, -0.2, False),
    "warehouse": ("_town_warehouse.png", (-116.5, 1.0, 5.5), (-116.5, -16.0, 5.2), 24, -0.2, False),
    "mall": ("_town_mall.png", (50.0, -3.0, 7.0), (50.0, -25.0, 6.0), 24, -0.2, False),
    "park": ("_town_park.png", (-20.0, -76.0, 36.0), (-43.0, -44.0, 1.5), 28, -0.1, True),
    "park_street": ("_town_park_street.png", (-36.0, -38.0, 3.2), (-54.0, -47.0, 2.8), 24, -0.2, False),
    "parking": ("_town_mall_parking.png", (64.0, -97.0, 38.0), (86.0, -42.0, 1.0), 28, -0.1, True),
    "east_side": ("_town_east_side.png", (76.0, -8.0, 24.0), (118.0, 12.0, 6.0), 24, -0.1, True),
    "north_apts": ("_town_north_apts.png", (-94.0, 92.0, 26.0), (-118.0, 50.0, 9.0), 26, -0.1, True),
    "south_apts": ("_town_south_apts.png", (-78.0, -96.0, 26.0), (-120.0, -54.0, 9.0), 26, -0.1, True),
}

# preview point lights (13_PreviewLights) can make daytime noisy; dim by default for wide shots
pl_objs = [o for o in bpy.data.objects if o.type == "LIGHT" and o.users_collection and o.users_collection[0].name == "13_PreviewLights"]
orig_energy = {o.name: o.data.energy for o in pl_objs}


def set_pl(scale):
    for o in pl_objs:
        o.data.energy = orig_energy[o.name] * scale


names = argv if argv else list(SHOTS.keys())
t_all = time.time()
for name in names:
    if name not in SHOTS:
        print("WARN unknown shot", name)
        continue
    fn, loc, tgt, lens, expo, dim = SHOTS[name]
    cam.location = loc
    look_at(cam, tgt)
    cam_data.lens = lens
    sc.view_settings.exposure = expo
    set_pl(0.0 if dim else 0.35)
    sc.render.filepath = os.path.join(OUT, fn)
    t0 = time.time()
    bpy.ops.render.render(write_still=True)
    print(f"SHOT {name} -> {fn} in {time.time() - t0:.1f}s", flush=True)
print(f"PREVIEWS_DONE {len(names)} shots in {time.time() - t_all:.1f}s")
