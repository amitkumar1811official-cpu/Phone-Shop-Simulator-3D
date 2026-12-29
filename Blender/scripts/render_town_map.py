"""Render a top-down orthographic "town map" image from IndianTown.blend with Cycles CPU.

Camera looks straight down (-Z), north (+Y) is up and east (+X) is to the right, covering the
whole town bounds x[-220..220] m, y[-160..160] m (440 x 320 m, aspect 1.375).

Usage: blender -b IndianTown.blend --python render_town_map.py -- [out.png] [width] [height] [samples]
"""
import os
import sys
import time
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
BLEND_DIR = os.path.dirname(HERE)
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

OUT = argv[0] if len(argv) > 0 else os.path.join(BLEND_DIR, "previews", "_town_map.png")
WIDTH = int(argv[1]) if len(argv) > 1 else 1650
HEIGHT = int(argv[2]) if len(argv) > 2 else 1200
SAMPLES = int(argv[3]) if len(argv) > 3 else 24
os.makedirs(os.path.dirname(os.path.abspath(OUT)), exist_ok=True)

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.device = "CPU"
sc.cycles.samples = SAMPLES
sc.cycles.use_adaptive_sampling = True
sc.cycles.adaptive_threshold = 0.05
try:
    sc.cycles.use_denoising = True
    sc.cycles.denoiser = "OPENIMAGEDENOISE"
except Exception as e:
    print("WARN denoise:", e, flush=True)
    try:
        sc.cycles.use_denoising = False
    except Exception:
        pass

sc.render.resolution_x = WIDTH
sc.render.resolution_y = HEIGHT
sc.render.resolution_percentage = 100
sc.render.image_settings.file_format = "PNG"
sc.render.image_settings.color_mode = "RGB"
sc.render.film_transparent = False
try:
    sc.render.threads_mode = "AUTO"
except Exception:
    pass
try:
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.look = "AgX - Medium High Contrast"
    sc.view_settings.exposure = 0.35
except Exception as e:
    print("WARN view:", e, flush=True)

# preview lights (13_PreviewLights) make the daytime top view noisy -> switch them off
pl_objs = [o for o in bpy.data.objects if o.type == "LIGHT" and o.users_collection and o.users_collection[0].name == "13_PreviewLights"]
for o in pl_objs:
    o.data.energy = 0.0

cam_data = bpy.data.cameras.new("TownMapCam")
cam_data.type = "ORTHO"
cam_data.ortho_scale = 440.0      # width of the 1650 px image = 440 m  ->  0.2667 m / px
cam_data.clip_start = 1.0
cam_data.clip_end = 1000.0
cam = bpy.data.objects.new("TownMapCam", cam_data)
sc.collection.objects.link(cam)
cam.location = (0.0, 0.0, 400.0)
cam.rotation_euler = (0.0, 0.0, 0.0)   # looks along -Z, +Y up, +X right
sc.camera = cam

sc.render.filepath = OUT
t0 = time.time()
bpy.ops.render.render(write_still=True)
print("TOWN_MAP_RENDERED %s %dx%d samples=%d in %.1fs" % (OUT, WIDTH, HEIGHT, SAMPLES, time.time() - t0), flush=True)
