"""Render quick front previews of each NPC mesh from the user's 20-NPC pack (Cycles CPU, low samples)."""
import bpy, sys, os, time
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
src, out_dir = argv[0], argv[1]
only = argv[2] if len(argv) > 2 else ""
os.makedirs(out_dir, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)

scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 6
scene.cycles.use_denoising = False
scene.render.resolution_x = 220
scene.render.resolution_y = 340
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.film_transparent = False
scene.view_settings.view_transform = "Standard"

world = bpy.data.worlds.new("W")
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes.get("Background")
if bg:
    bg.inputs[0].default_value = (0.55, 0.58, 0.62, 1.0)
    bg.inputs[1].default_value = 0.9

# camera
cam_data = bpy.data.cameras.new("Cam")
cam_data.type = "ORTHO"
cam_data.ortho_scale = 2.05
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
cam.location = (0.0, -6.0, 0.92)
cam.rotation_euler = (1.5708, 0.0, 0.0)   # look +Y

# key + fill lights
def add_sun(name, rot, energy):
    ld = bpy.data.lights.new(name, "SUN")
    ld.energy = energy
    lo = bpy.data.objects.new(name, ld)
    scene.collection.objects.link(lo)
    lo.rotation_euler = rot
    return lo

add_sun("Key", (1.05, 0.0, -0.5), 3.0)     # from front-left-top
add_sun("Fill", (1.2, 0.0, 2.6), 1.2)      # from front-right

meshes = [o for o in scene.objects if o.type == "MESH"]
meshes.sort(key=lambda o: o.name)
t0 = time.time()
done = 0
for m in meshes:
    if only and only not in m.name:
        continue
    for o in meshes:
        o.hide_render = (o != m)
        if o == m:
            ws = [o.matrix_world @ Vector(c) for c in o.bound_box]
            cx = (min(v.x for v in ws) + max(v.x for v in ws)) * 0.5
            cy = (min(v.y for v in ws) + max(v.y for v in ws)) * 0.5
            o.location.x -= cx
            o.location.y -= cy
    scene.render.filepath = os.path.join(out_dir, m.name.replace(" ", "_") + ".png")
    bpy.ops.render.render(write_still=True)
    done += 1
    print("RENDERED", m.name, "t=%.1fs" % (time.time() - t0))
print("PREVIEW_DONE", done, "in %.1fs" % (time.time() - t0))
