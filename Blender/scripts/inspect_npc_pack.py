"""Inspect the user's 20-NPC pack FBX (objects, armatures, skinned meshes, bounds, materials)."""
import bpy, sys, os
from mathutils import Vector

src = sys.argv[sys.argv.index("--") + 1]
out_txt = sys.argv[sys.argv.index("--") + 2]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)

lines = []
def P(s):
    lines.append(s)

objs = list(bpy.context.scene.objects)
P("TOTAL_OBJECTS %d" % len(objs))
by_type = {}
for o in objs:
    by_type[o.type] = by_type.get(o.type, 0) + 1
P("BY_TYPE %s" % sorted(by_type.items()))

def children(o):
    return list(o.children)

roots = [o for o in objs if o.parent is None]
P("ROOTS %d" % len(roots))
for r in roots[:80]:
    P("ROOT %s [%s] loc=%s scale=%s children=%d" % (r.name, r.type, tuple(round(v, 3) for v in r.location), tuple(round(v, 3) for v in r.scale), len(r.children)))

# depth-1/2 sample
for r in roots[:8]:
    for c in r.children[:6]:
        P("  CHILD %s [%s] children=%d loc=%s" % (c.name, c.type, len(c.children), tuple(round(v, 3) for v in c.location)))
        for g in c.children[:5]:
            P("    GRAND %s [%s] children=%d" % (g.name, g.type, len(g.children)))

armatures = [o for o in objs if o.type == "ARMATURE"]
P("ARMATURES %d" % len(armatures))
for a in armatures[:60]:
    bones = list(a.data.bones)
    roots_b = [b.name for b in bones if b.parent is None]
    P("ARM %s parent=%s bones=%d roots=%s loc=%s scale=%s" % (a.name, a.parent.name if a.parent else "-", len(bones), roots_b[:6], tuple(round(v, 3) for v in a.location), tuple(round(v, 3) for v in a.scale)))

meshes = [o for o in objs if o.type == "MESH"]
P("MESHES %d" % len(meshes))
total_v = 0
total_t = 0
for m in meshes[:80]:
    me = m.data
    total_v += len(me.vertices)
    total_t += len(me.polygons)
    arm_mod = [md.object.name if md.object else "?" for md in m.modifiers if md.type == "ARMATURE"]
    vg = len(m.vertex_groups)
    mats = [s.material.name if s.material else "-" for s in m.material_slots]
    # world bounds
    ws = [m.matrix_world @ Vector(c) for c in m.bound_box]
    mn = Vector((min(v.x for v in ws), min(v.y for v in ws), min(v.z for v in ws)))
    mx = Vector((max(v.x for v in ws), max(v.y for v in ws), max(v.z for v in ws)))
    P("MESH %s parent=%s verts=%d polys=%d arm=%s vgroups=%d mats=%s min=(%.2f,%.2f,%.2f) max=(%.2f,%.2f,%.2f) size=(%.2f,%.2f,%.2f)" % (
        m.name, m.parent.name if m.parent else "-", len(me.vertices), len(me.polygons), arm_mod, vg, mats[:3],
        mn.x, mn.y, mn.z, mx.x, mx.y, mx.z, mx.x - mn.x, mx.y - mn.y, mx.z - mn.z))

P("TOTAL_VERTS %d TOTAL_POLYS %d" % (total_v, total_t))
acts = list(bpy.data.actions)
P("ACTIONS %d %s" % (len(acts), [a.name for a in acts[:20]]))
imgs = list(bpy.data.images)
P("IMAGES %d %s" % (len(imgs), [(i.name, i.size[0], i.size[1]) for i in imgs[:25]]))
mats = list(bpy.data.materials)
P("MATERIALS %d" % len(mats))
for mat in mats[:40]:
    tex = []
    if mat.use_nodes and mat.node_tree:
        for n in mat.node_tree.nodes:
            if n.type == "TEX_IMAGE" and n.image:
                tex.append(n.image.name)
    P("MAT %s textures=%s" % (mat.name, tex[:2]))

with open(out_txt, "w", encoding="utf-8") as f:
    f.write("\n".join(lines) + "\n")
print("INSPECT_WROTE", out_txt, "lines", len(lines))
