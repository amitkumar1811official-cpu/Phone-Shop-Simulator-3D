"""Phase 4 - rig the user's 20 low-poly NPC models (T-pose, unrigged FBX) with a simple humanoid
armature + skin weights and export one game-ready FBX per NPC.

Run:
  blender -b --factory-startup --python npc_rig_build.py -- <src fbx> <out dir> [only_name] [--preview]

Output: <out dir>/NPC_01.fbx ... NPC_20.fbx (armature root "Armature", facing Blender -Y = Unity +Z,
feet at origin, height ~1.7-1.85 m). Runtime procedural animation lives in Unity (NpcRigAnimator).
"""
import bpy, sys, os, math, time
from mathutils import Vector, Matrix, Quaternion

argv = sys.argv[sys.argv.index("--") + 1:]
SRC = argv[0]
OUT_DIR = argv[1]
ONLY = ""
PREVIEW = "--preview" in argv
RESUME = "--resume" in argv
for a in argv[2:]:
    if not a.startswith("--"):
        ONLY = a
os.makedirs(OUT_DIR, exist_ok=True)

D = math.radians

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
scene = bpy.context.scene
source_meshes = sorted([o for o in scene.objects if o.type == "MESH"], key=lambda o: o.name)
for _src in source_meshes:
    _src.hide_render = True
    _src.hide_set(True)
print("NPC_RIG source meshes:", len(source_meshes))

# ------------------------------------------------------------------ bone layout
BONES = [
    # name,         parent,        head_fn,                     tail_fn
    ("Hips",        None,          ("root", 0.50, 0.0),         ("root", 0.58, 0.0)),
    ("Spine",       "Hips",        ("root", 0.58, 0.0),         ("root", 0.68, 0.0)),
    ("Chest",       "Spine",       ("root", 0.68, 0.0),         ("root", 0.80, 0.0)),
    ("Neck",        "Chest",       ("root", 0.80, 0.0),         ("root", 0.865, 0.0)),
    ("Head",        "Neck",        ("root", 0.865, 0.0),        ("top", 1.0, 0.0)),
    ("Shoulder_L",  "Chest",       ("sh", 1, 0.0),              ("arm", 0.11, 0.0)),
    ("UpperArm_L",  "Shoulder_L",  ("arm", 0.11, 0.0),          ("arm", 0.26, 0.0)),
    ("Forearm_L",   "UpperArm_L",  ("arm", 0.26, 0.0),          ("arm", 0.40, 0.0)),
    ("Hand_L",      "Forearm_L",   ("arm", 0.40, 0.0),          ("arm", 0.50, 0.0)),
    ("Shoulder_R",  "Chest",       ("sh", -1, 0.0),             ("arm", -0.11, 0.0)),
    ("UpperArm_R",  "Shoulder_R",  ("arm", -0.11, 0.0),         ("arm", -0.26, 0.0)),
    ("Forearm_R",   "UpperArm_R",  ("arm", -0.26, 0.0),         ("arm", -0.40, 0.0)),
    ("Hand_R",      "Forearm_R",   ("arm", -0.40, 0.0),         ("arm", -0.50, 0.0)),
    ("Thigh_L",     "Hips",        ("leg", 1, 0.50),            ("leg", 1, 0.29)),
    ("Shin_L",      "Thigh_L",     ("leg", 1, 0.29),            ("leg", 1, 0.045)),
    ("Foot_L",      "Shin_L",      ("leg", 1, 0.045),           ("toe", 1, 0.0)),
    ("Thigh_R",     "Hips",        ("leg", -1, 0.50),           ("leg", -1, 0.29)),
    ("Shin_R",      "Thigh_R",     ("leg", -1, 0.29),           ("leg", -1, 0.045)),
    ("Foot_R",      "Shin_R",      ("leg", -1, 0.045),          ("toe", -1, 0.0)),
]


def build_armature(name, stats):
    H, W, arm_z = stats["H"], stats["W"], stats["arm_z"]
    halfW = W * 0.5
    leg_x = 0.055 * H
    s = H / 1.8

    def pos(kind, a, b):
        if kind == "root":
            return Vector((0.0, 0.0, a * H))
        if kind == "top":
            return Vector((0.0, 0.05 * s, a * H))
        if kind == "sh":
            return Vector((a * 0.045 * H, 0.0, arm_z))
        if kind == "arm":
            return Vector((a * W, 0.0, arm_z))
        if kind == "leg":
            return Vector((a * leg_x, 0.0, b * H))
        if kind == "toe":
            return Vector((a * leg_x, -0.17 * s, 0.025 * s))
        raise ValueError(kind)

    arm_data = bpy.data.armatures.new(name + "_Rig")
    arm_obj = bpy.data.objects.new("Armature", arm_data)
    scene.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    arm_obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    ebs = {}
    for bname, parent, hf, tf in BONES:
        eb = arm_data.edit_bones.new(bname)
        eb.head = pos(*hf)
        eb.tail = pos(*tf)
        eb.roll = 0.0
        if parent is not None:
            eb.parent = ebs[parent]
            eb.use_connect = False
        ebs[bname] = eb
    bpy.ops.object.mode_set(mode="OBJECT")
    arm_obj.select_set(False)
    return arm_obj


def auto_skin(mesh_obj, arm_obj):
    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    ok = False
    try:
        bpy.ops.object.parent_set(type="ARMATURE_AUTO")
        ok = True
    except Exception as e:
        print("NPC_RIG auto-weight FAILED", mesh_obj.name, e)
    # count weighted vertices
    weighted = 0
    for v in mesh_obj.data.vertices:
        for g in v.groups:
            if g.weight > 0.0001:
                weighted += 1
                break
    return ok and weighted > len(mesh_obj.data.vertices) * 0.8, weighted


def analytic_skin(mesh_obj, arm_obj, stats):
    # clean any partial auto groups / modifiers
    for m in list(mesh_obj.modifiers):
        if m.type == "ARMATURE":
            mesh_obj.modifiers.remove(m)
    mesh_obj.vertex_groups.clear()
    mod = mesh_obj.modifiers.new("Armature", "ARMATURE")
    mod.object = arm_obj
    mesh_obj.parent = arm_obj
    mesh_obj.matrix_parent_inverse = Matrix.Identity(4)

    segs = []
    for b in arm_obj.data.bones:
        if b.name.startswith("Shoulder") or b.name == "Hips":
            # Hips still deforms pelvis; shoulders are helpers only
            if b.name != "Hips":
                continue
        segs.append((b.name, b.head_local.copy(), b.tail_local.copy()))
    groups = {n: mesh_obj.vertex_groups.new(name=n) for n, _, _ in segs}

    def seg_dist(p, a, b):
        ab = b - a
        t = max(0.0, min(1.0, (p - a).dot(ab) / max(1e-9, ab.length_squared)))
        return (p - (a + ab * t)).length

    for v in mesh_obj.data.vertices:
        p = v.co
        ds = []
        for n, a, b in segs:
            d = seg_dist(p, a, b)
            ds.append((d, n))
        ds.sort(key=lambda t: t[0])
        top = ds[:3]
        ws = [(1.0 / ((d + 0.025) ** 4), n) for d, n in top]
        tot = sum(w for w, _ in ws)
        for w, n in ws:
            if w / tot > 0.01:
                groups[n].add([v.index], w / tot, "REPLACE")


def export_fbx(mesh_obj, arm_obj, path):
    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        use_armature_deform_only=False,
        bake_anim=False,
        path_mode="COPY",
        embed_textures=True,
    )


def render_preview(mesh_obj, arm_obj, out_png, pose="walk"):
    """Pose the rig (using armature-space axis rotations like the runtime animator) and render a quick check."""
    # setup render
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 8
    scene.cycles.use_denoising = False
    scene.render.resolution_x = 320
    scene.render.resolution_y = 420
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "Standard"
    if scene.world is None:
        scene.world = bpy.data.worlds.new("W")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.50, 0.55, 0.62, 1.0)
        bg.inputs[1].default_value = 0.9
    for o in list(scene.objects):
        if o.type in ("CAMERA", "LIGHT"):
            bpy.data.objects.remove(o, do_unlink=True)
    cam_data = bpy.data.cameras.new("PrevCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 2.2
    cam = bpy.data.objects.new("PrevCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.location = (1.6, -6.0, 1.05)
    direction = Vector((0.0, 0.0, 0.95)) - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

    def sun(name, rot, energy):
        ld = bpy.data.lights.new(name, "SUN")
        ld.energy = energy
        lo = bpy.data.objects.new(name, ld)
        scene.collection.objects.link(lo)
        lo.rotation_euler = rot
        return lo

    sun("Key", (D(55), 0.0, D(-35)), 3.2)
    sun("Fill", (D(60), 0.0, D(120)), 1.2)

    # apply test pose: arms down, one leg forward
    rest = {b.name: arm_obj.data.bones[b.name].matrix_local.to_quaternion() for b in arm_obj.pose.bones}

    def set_rot(bone, q_arm):
        pb = arm_obj.pose.bones[bone]
        pb.rotation_mode = "QUATERNION"
        r = rest[bone]
        pb.rotation_quaternion = r.inverted() @ q_arm @ r

    def rot(axis, deg):
        return Quaternion(axis, D(deg))

    def pose_character(mode):
        for pb in arm_obj.pose.bones:
            pb.rotation_mode = "QUATERNION"
            pb.rotation_quaternion = (1, 0, 0, 0)
        if mode == "walk":
            set_rot("UpperArm_L", rot((0, 1, 0), 72) @ rot((1, 0, 0), 22))
            set_rot("UpperArm_R", rot((0, 1, 0), -72) @ rot((1, 0, 0), -22))
            set_rot("Forearm_L", rot((0, 0, 1), -18))
            set_rot("Forearm_R", rot((0, 0, 1), 18))
            set_rot("Thigh_L", rot((1, 0, 0), -28))
            set_rot("Thigh_R", rot((1, 0, 0), 24))
            set_rot("Shin_L", rot((1, 0, 0), 10))
            set_rot("Shin_R", rot((1, 0, 0), 38))
            set_rot("Chest", rot((0, 0, 1), 5))
        else:
            set_rot("UpperArm_L", rot((0, 1, 0), 74))
            set_rot("UpperArm_R", rot((0, 1, 0), -74))
            set_rot("Forearm_L", rot((0, 0, 1), -14))
            set_rot("Forearm_R", rot((0, 0, 1), 14))

    pose_character(pose)
    bpy.context.view_layer.update()
    scene.render.filepath = out_png
    bpy.ops.render.render(write_still=True)
    pose_character("rest")
    bpy.context.view_layer.update()
    if scene.camera == cam:
        scene.camera = None
    bpy.data.objects.remove(cam, do_unlink=True)


t0 = time.time()
done = 0
for src in source_meshes:
    short = src.name.replace("NPC ", "NPC_").replace(" ", "_")
    if ONLY and ONLY not in src.name:
        continue
    # skip if output exists unless ONLY given (allows resume)
    out_path = os.path.join(OUT_DIR, short + ".fbx")
    if RESUME and os.path.exists(out_path):
        print("NPC_RIG skip existing", short)
        continue

    # duplicate mesh into a clean spot at the origin
    bpy.ops.object.select_all(action="DESELECT")
    me = src.data.copy()
    obj = bpy.data.objects.new(short, me)
    scene.collection.objects.link(obj)
    obj.matrix_world = src.matrix_world.copy()
    bpy.context.view_layer.update()
    ws = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    mnx = min(v.x for v in ws); mxx = max(v.x for v in ws)
    mny = min(v.y for v in ws); mxy = max(v.y for v in ws)
    mnz = min(v.z for v in ws); mxz = max(v.z for v in ws)
    cx = (mnx + mxx) * 0.5
    cy = (mny + mxy) * 0.5
    obj.matrix_world = Matrix.Translation(Vector((-cx, -cy, -mnz))) @ obj.matrix_world
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # geometry stats in centered local space
    H = mxz - mnz
    W = mxx - mnx
    # arm height: average Z of vertices clearly out on the arms
    half = W * 0.5
    arm_zs = [v.co.z for v in obj.data.vertices if abs(v.co.x) > half * 0.62]
    arm_z = sum(arm_zs) / max(1, len(arm_zs)) if arm_zs else H * 0.80
    stats = {"H": H, "W": W, "arm_z": arm_z}

    arm_obj = build_armature(short, stats)

    ok, weighted = auto_skin(obj, arm_obj)
    mode = "AUTO"
    if not ok:
        print("NPC_RIG %s auto weights unusable (ok=%s weighted=%d/%d) -> analytic" % (short, ok, weighted, len(obj.data.vertices)))
        analytic_skin(obj, arm_obj, stats)
        mode = "ANALYTIC"
    else:
        # limit influences for mobile GPUs + normalize
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        try:
            bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
            bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
        except Exception as e:
            print("NPC_RIG weight cleanup warn", short, e)

    if PREVIEW and (ONLY or short == "NPC_01"):
        render_preview(obj, arm_obj, os.path.join(OUT_DIR, "_pose_" + short + ".png"), "walk")

    export_fbx(obj, arm_obj, out_path)
    # cleanup temp copy
    bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.objects.remove(arm_obj, do_unlink=True)
    done += 1
    print("NPC_RIG EXPORTED %s mode=%s H=%.2f W=%.2f arm_z=%.2f verts=%d groups=%d bytes=%d t=%.1fs" % (
        short, mode, H, W, arm_z, len(me.vertices), 0, os.path.getsize(out_path), time.time() - t0))

print("NPC_RIG_DONE exported=%d in %.1fs" % (done, time.time() - t0))
