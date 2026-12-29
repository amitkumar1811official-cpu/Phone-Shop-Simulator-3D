"""Phase 2 - builds Idle + Walk clips for Jake (CC rig, procedural keys) and exports
Models/player-jake/build/JakePlayer.fbx. Also renders check frames into Blender/exports/jake_anim/.
Run: blender -b --factory-startup --python jake_anim_build.py
"""
import os
import math
import bpy
from mathutils import Matrix, Vector, Quaternion

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FBX_IN = os.path.join(ROOT, "Models", "player-jake", "source", "Jake.fbx")
OUT_DIR = os.path.join(ROOT, "Models", "player-jake", "build")
FBX_OUT = os.path.join(OUT_DIR, "JakePlayer.fbx")
RENDER_DIR = os.path.join(ROOT, "Blender", "exports", "jake_anim")
os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(RENDER_DIR, exist_ok=True)

D = math.radians
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=FBX_IN)
scene = bpy.context.scene
scene.render.fps = 24

arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
A = arm.matrix_world.to_3x3().normalized()
Ainv = A.inverted()

# strip incoming animation
if arm.animation_data:
    arm.animation_data_clear()
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)

# drop facial shape keys (keeps FBX lean)
for o in bpy.data.objects:
    if o.type == "MESH" and o.data.shape_keys:
        o.shape_key_clear()

REST = {}
for b in arm.data.bones:
    REST[b.name] = b.matrix_local.to_3x3()

BONES = ["CC_Base_L_Upperarm", "CC_Base_R_Upperarm", "CC_Base_L_Forearm", "CC_Base_R_Forearm",
         "CC_Base_L_Thigh", "CC_Base_R_Thigh", "CC_Base_L_Calf", "CC_Base_R_Calf",
         "CC_Base_L_Foot", "CC_Base_R_Foot", "CC_Base_Spine01", "CC_Base_Spine02", "CC_Base_Head"]
for n in BONES:
    assert n in REST, "missing bone " + n
PBS = {n: arm.pose.bones[n] for n in BONES}


def rx(deg):
    return Matrix.Rotation(D(deg), 3, "X")


def ry(deg):
    return Matrix.Rotation(D(deg), 3, "Y")


def rz(deg):
    return Matrix.Rotation(D(deg), 3, "Z")


def idle_pose(t):
    w = 2 * math.pi * t
    s, s2 = math.sin(w), math.sin(2 * w)
    return {
        "CC_Base_L_Upperarm": rx(1.5 * s) @ ry(56 + 1.6 * s),
        "CC_Base_R_Upperarm": rx(1.5 * s) @ ry(-(56 + 1.6 * s)),
        "CC_Base_L_Forearm": rx(-(13 + 2.0 * s2)),
        "CC_Base_R_Forearm": rx(-(13 + 2.0 * s2)),
        "CC_Base_Spine01": rx(0.6 * s),
        "CC_Base_Spine02": rx(1.2 * s) @ rz(0.8 * s),
        "CC_Base_Head": rx(-1.0 * s) @ rz(-1.2 * s),
        "CC_Base_L_Thigh": rz(0),
        "CC_Base_R_Thigh": rz(0),
        "CC_Base_L_Calf": rz(0),
        "CC_Base_R_Calf": rz(0),
        "CC_Base_L_Foot": rz(0),
        "CC_Base_R_Foot": rz(0),
    }


def walk_pose(t):
    w = 2 * math.pi * t
    s, c = math.sin(w), math.cos(w)
    A_TH, K_KN = 27.0, 50.0
    thL, thR = -A_TH * s, A_TH * s
    knL = K_KN * max(0.0, c) ** 1.3 + 3.0
    knR = K_KN * max(0.0, -c) ** 1.3 + 3.0
    ftL = -(thL + knL) * 0.42
    ftR = -(thR + knR) * 0.42
    arm_amp, down, elbow = 22.0, 52.0, 20.0
    return {
        "CC_Base_L_Thigh": rx(thL),
        "CC_Base_R_Thigh": rx(thR),
        "CC_Base_L_Calf": rx(knL),
        "CC_Base_R_Calf": rx(knR),
        "CC_Base_L_Foot": rx(ftL),
        "CC_Base_R_Foot": rx(ftR),
        "CC_Base_L_Upperarm": rx(arm_amp * s) @ ry(down),
        "CC_Base_R_Upperarm": rx(-arm_amp * s) @ ry(-down),
        "CC_Base_L_Forearm": rx(-(elbow + 10.0 * max(0.0, -s))),
        "CC_Base_R_Forearm": rx(-(elbow + 10.0 * max(0.0, s))),
        "CC_Base_Spine01": rx(4.0) @ rz(4.0 * s),
        "CC_Base_Spine02": rx(2.0) @ rz(5.0 * s),
        "CC_Base_Head": rx(-2.5) @ rz(-4.0 * s),
    }


def apply_pose(spec):
    for n in BONES:
        E = spec.get(n, Matrix.Identity(3))
        E_a = Ainv @ E @ A
        R = REST[n]
        basis = R.inverted() @ E_a @ R
        pb = PBS[n]
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = basis.to_quaternion()


def bake_action(name, pose_fn, nframes):
    """frames 1..nframes+1 where last frame == first (seamless loop), t = (f-1)/nframes."""
    act = bpy.data.actions.new(name)
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = act
    prev = {}
    for i in range(nframes + 1):
        f = i + 1
        apply_pose(pose_fn(i / float(nframes)))
        for n in BONES:
            pb = PBS[n]
            q = pb.rotation_quaternion.copy()
            if n in prev and prev[n].dot(q) < 0.0:
                q.negate()
            prev[n] = q
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=f)
    # linear interpolation between dense keys (every frame) keeps the cycle exact
    try:
        for layer in act.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for fc in bag.fcurves:
                        for kp in fc.keyframe_points:
                            kp.interpolation = "LINEAR"
    except Exception as e:
        print("JAKE_ANIM interp warn:", e)
    arm.animation_data.action = None
    return act


idle = bake_action("Idle", idle_pose, 48)
walk = bake_action("Walk", walk_pose, 24)

# push to NLA so FBX exports one take per strip
for name, act, last in (("Idle", idle, 49), ("Walk", walk, 25)):
    tr = arm.animation_data.nla_tracks.new()
    tr.name = name
    st = tr.strips.new(name, 1, act)
    st.name = name
    try:
        if len(act.slots) > 0 and st.action_slot is None:
            st.action_slot = act.slots[0]
    except Exception as e:
        print("JAKE_ANIM slot warn:", e)
    tr.mute = False
    st.frame_start = 1
    st.frame_end = last
    print("JAKE_ANIM track=%s strip_frames=%.1f..%.1f action=%s slot=%s" % (
        name, st.frame_start, st.frame_end, st.action.name if st.action else None,
        getattr(st, "action_slot", None)))

# reset pose to rest for clean export base
for pb in arm.pose.bones:
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = (1, 0, 0, 0)

# ---------------- check renders (pose applied directly, no actions needed)
def setup_render():
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 20
    scene.cycles.use_denoising = False
    scene.render.resolution_x = 360
    scene.render.resolution_y = 480
    if scene.world is None:
        scene.world = bpy.data.worlds.new("W")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.40, 0.47, 0.58, 1)
        bg.inputs[1].default_value = 1.0
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy = 3.2
    so = bpy.data.objects.new("Sun", sun)
    scene.collection.objects.link(so)
    so.rotation_euler = (D(52), 0, D(-35))
    cam = bpy.data.cameras.new("Cam")
    cam.lens = 48
    co = bpy.data.objects.new("Cam", cam)
    scene.collection.objects.link(co)
    co.location = (1.6, -4.0, 1.15)
    d = Vector((0.0, 0.0, 0.9)) - Vector(co.location)
    co.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    scene.camera = co
    return co


def render_pose(tag, pose_fn, t, cam_obj):
    apply_pose(pose_fn(t))
    bpy.context.view_layer.update()
    scene.render.filepath = os.path.join(RENDER_DIR, tag + ".png")
    bpy.ops.render.render(write_still=True)


if "--render" in __import__("sys").argv:
    cam = setup_render()
    render_pose("idle_000", idle_pose, 0.0, cam)
    for i, t in enumerate((0.0, 0.125, 0.25, 0.375, 0.5, 0.625, 0.75, 0.875)):
        render_pose("walk_%03d" % i, walk_pose, t, cam)
    print("JAKE_ANIM renders done")

# ---------------- export FBX
for pb in arm.pose.bones:
    pb.rotation_quaternion = (1, 0, 0, 0)
bpy.context.view_layer.update()

bpy.ops.object.select_all(action="DESELECT")
for o in bpy.data.objects:
    if o.type in ("ARMATURE", "MESH"):
        o.select_set(True)
bpy.context.view_layer.objects.active = arm

bpy.ops.export_scene.fbx(
    filepath=FBX_OUT,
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
    bake_anim=True,
    bake_anim_use_all_bones=True,
    bake_anim_use_nla_strips=True,
    bake_anim_use_all_actions=False,
    bake_anim_force_startend_keying=True,
    bake_anim_step=1.0,
    bake_anim_simplify_factor=0.0,
    path_mode="AUTO",
    embed_textures=False,
)
print("JAKE_ANIM EXPORTED %s bytes=%d" % (FBX_OUT, os.path.getsize(FBX_OUT)))
