"""Open the exported IndianTown.blend and write a JSON manifest describing every
material (colour, roughness, metallic, emission, alpha, texture) so the Unity
editor script can build matching URP/Lit materials."""
import os
import json
import bpy

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
BLEND = os.path.join(ROOT, "Blender", "exports", "IndianTown.blend")
OUT = os.path.join(ROOT, "Blender", "exports", "IndianTown_materials.json")
SEARCH_DIRS = [
    os.path.join(ROOT, "Blender", "textures"),
    os.path.join(ROOT, "Models", "car-pack", "source"),
    os.path.join(ROOT, "Models", "car-pack", "textures"),
    os.path.join(ROOT, "Models", "stylized-tree", "textures"),
]

bpy.ops.wm.open_mainfile(filepath=BLEND)

used = set()
for o in bpy.data.objects:
    if o.type == "MESH":
        for m in o.data.materials:
            if m:
                used.add(m.name)

out = []
missing_img = []
for name in sorted(used):
    m = bpy.data.materials[name]
    entry = {"name": name, "baseColor": list(m.diffuse_color), "roughness": 0.6, "metallic": 0.0,
             "emissionColor": [0, 0, 0], "emissionStrength": 0.0, "alpha": 1.0,
             "image": None, "sourcePath": None, "imageBasename": None, "usesImageAlpha": False,
             "billboard": False}
    if m.use_nodes:
        bsdf = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf:
            bc = bsdf.inputs.get("Base Color")
            if bc is not None:
                v = bc.default_value
                entry["baseColor"] = [round(float(v[0]), 5), round(float(v[1]), 5), round(float(v[2]), 5), round(float(v[3]), 5)]
            entry["roughness"] = round(float(bsdf.inputs["Roughness"].default_value), 4)
            entry["metallic"] = round(float(bsdf.inputs["Metallic"].default_value), 4)
            al = bsdf.inputs.get("Alpha")
            if al is not None and not al.is_linked:
                entry["alpha"] = round(float(al.default_value), 4)
                if entry["alpha"] < 1.0:
                    entry["baseColor"][3] = entry["alpha"]
            if al is not None and al.is_linked:
                entry["usesImageAlpha"] = True
                entry["alpha"] = 1.0
            ec = bsdf.inputs.get("Emission Color") or bsdf.inputs.get("Emission")
            es = bsdf.inputs.get("Emission Strength")
            if ec is not None:
                ev = ec.default_value
                entry["emissionColor"] = [round(float(ev[0]), 5), round(float(ev[1]), 5), round(float(ev[2]), 5)]
            if es is not None:
                entry["emissionStrength"] = round(float(es.default_value), 4)
        # base colour texture
        img = None
        if bsdf:
            bc = bsdf.inputs.get("Base Color")
            if bc is not None and bc.is_linked:
                node = bc.links[0].from_node
                # ascend through simple mix / normal map nodes if needed
                depth = 0
                while node is not None and node.type != "TEX_IMAGE" and depth < 6:
                    nxt = None
                    for inp in node.inputs:
                        if inp.is_linked:
                            nxt = inp.links[0].from_node
                            break
                    node = nxt
                    depth += 1
                if node is not None and node.type == "TEX_IMAGE":
                    img = node.image
        if img is None:
            for n in m.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image is not None:
                    img = n.image
                    break
        if img is not None:
            base = os.path.basename(img.filepath.replace("\\", "/"))
            src = None
            cand = [img.filepath, img.filepath_raw]
            for c in cand:
                if not c:
                    continue
                p = bpy.path.abspath(c)
                if os.path.exists(p):
                    src = p
                    break
            if src is None:
                for d in SEARCH_DIRS:
                    p = os.path.join(d, base)
                    if os.path.exists(p):
                        src = p
                        break
            if src is None:
                missing_img.append((name, base))
            entry["image"] = img.name
            entry["imageBasename"] = base
            entry["sourcePath"] = src.replace("\\", "/") if src else None
    entry["billboard"] = ("billboard" in name.lower())
    out.append(entry)

with open(OUT, "w", encoding="utf-8") as f:
    json.dump({"materials": out, "missingImages": missing_img}, f, indent=1)
print("MANIFEST materials=%d withImage=%d missingImages=%s" %
      (len(out), sum(1 for e in out if e["image"]), missing_img))
print("MANIFEST_WRITTEN", OUT)
