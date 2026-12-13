"""W17 re-import verification: every exported .glb and .fbx in this kit's exports/ is re-imported headless and checked.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_w17_reimport.py"""
import bpy, bmesh, os, sys, json, colorsys
ROOT = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ROOT)
from w17_checks import mesh_checks, tri_areas
import numpy as np
EXP = os.path.join(ROOT, "exports")

def img_stats(img):
    w, h = img.size
    a = np.empty(w * h * 4, dtype=np.float32); img.pixels.foreach_get(a); a = a.reshape(-1, 4)[:, :3]
    return w, h, a

def violet_pct(rgb):
    mx = rgb.max(1); mn = rgb.min(1); d = mx - mn
    r, g, b = rgb[:, 0], rgb[:, 1], rgb[:, 2]
    hue = np.zeros(len(rgb)); m = d > 1e-6
    hr = (mx == r) & m; hg = (mx == g) & m & ~hr; hb = m & ~hr & ~hg
    hue[hr] = ((g[hr] - b[hr]) / d[hr]) % 6; hue[hg] = (b[hg] - r[hg]) / d[hg] + 2; hue[hb] = (r[hb] - g[hb]) / d[hb] + 4
    hue *= 60; sat = np.where(mx > 0, d / np.maximum(mx, 1e-6), 0)
    vio = (hue >= 255) & (hue <= 320) & (sat > 0.2) & (mx > 0.04)
    return 100.0 * vio.mean()

def blue_white_pct(rgb):
    # bright, low-saturation, blue-dominant pixels (cold blue-white light colour)
    mx = rgb.max(1); return 100.0 * ((mx > 0.6) & (rgb[:, 2] > rgb[:, 0] * 1.08) & (rgb[:, 2] > rgb[:, 1] * 1.02)).mean()

out = {"files": {}, "textures": {}}
# texture files on disk
for fn in sorted(os.listdir(os.path.join(EXP, "textures"))):
    img = bpy.data.images.load(os.path.join(EXP, "textures", fn)); img.colorspace_settings.name = 'Non-Color'
    w, h, a = img_stats(img); t = {"size": [w, h], "std": round(float(a.std()), 4)}
    if "_Normal" in fn:
        dev = np.abs(a[:, :2] - 0.5).max(1)
        t.update({"rg_std": round(float(a[:, :2].std()), 4), "pct_pixels_tilted_gt_0.02": round(100.0 * float((dev > 0.02).mean()), 2),
                  "mean_b": round(float(a[:, 2].mean()), 3), "genuine": bool(a[:, :2].std() > 0.005 and (dev > 0.02).mean() > 0.05)})
    else:
        t.update({"violet_pct": round(violet_pct(a), 4), "non_blank": bool(a.std() > 0.01)})
    out["textures"][fn] = t; bpy.data.images.remove(img)

for fn in sorted(os.listdir(EXP)):
    if not fn.endswith((".glb", ".fbx")): continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    (bpy.ops.import_scene.gltf if fn.endswith(".glb") else bpy.ops.import_scene.fbx)(filepath=os.path.join(EXP, fn))
    rows = []
    for o in sorted([o for o in bpy.context.scene.objects if o.type == 'MESH'], key=lambda o: o.name):
        me = o.data.copy(); me.transform(o.matrix_world)
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6); bm.to_mesh(me); bm.free()
        tmp = bpy.data.objects.new("chk", me); bpy.context.scene.collection.objects.link(tmp)
        c = mesh_checks(tmp); ar = tri_areas(o.data)
        imgs = []; emis = []
        for s in o.material_slots:
            m = s.material
            if not m or not m.node_tree: continue
            for n in m.node_tree.nodes:
                if n.type == 'TEX_IMAGE' and n.image: imgs.append((n.image.name, list(n.image.size)))
                if n.type == 'BSDF_PRINCIPLED':
                    st = n.inputs["Emission Strength"].default_value; col = list(n.inputs["Emission Color"].default_value)[:3]
                    linked = n.inputs["Emission Color"].is_linked
                    emis.append({"strength": round(st, 3), "color": [round(x, 3) for x in col], "tex": linked})
            nm = any(n.type == 'NORMAL_MAP' and n.outputs[0].is_linked for n in m.node_tree.nodes)
        bw_emis = sum(1 for e in emis if e["strength"] > 0 and (e["tex"] or (max(e["color"]) > 0.6 and e["color"][2] >= e["color"][0])))
        vio = 0.0
        for s in o.material_slots:
            for n in (s.material.node_tree.nodes if s.material and s.material.node_tree else []):
                if n.type == 'TEX_IMAGE' and n.image and "Normal" not in n.image.name and n.image.size[0] > 0:
                    vio = max(vio, violet_pct(img_stats(n.image)[2]))
        rows.append({"name": o.name, "tris": len(ar), "deg_lt_1e-9": sum(a < 1e-9 for a in ar), "sliver_lt_1e-6": sum(1e-9 <= a < 1e-6 for a in ar),
                     "min_area": round(min(ar), 8), "nonmanifold_welded": c["nonmanifold_edges"], "inward_shells_welded": c["inward_shells"],
                     "uv_layers": [u.name for u in o.data.uv_layers], "uv_in_0_1": c["uv_in_0_1"], "uv_overlap_cells": c["uv_overlap_cells"],
                     "bbox_min": c["bbox_min"], "bbox_max": c["bbox_max"], "dims_m": c["dims_m"], "images": sorted(set((n, tuple(sz)) for n, sz in imgs)),
                     "normal_map_wired": nm, "embedded_violet_pct": round(vio, 4), "blue_white_emissive_materials": bw_emis, "emission": emis})
        bpy.data.objects.remove(tmp)
    out["files"][fn] = rows
fails = []
for fn, rows in out["files"].items():
    for r in rows:
        bad = [k for k in ("deg_lt_1e-9", "sliver_lt_1e-6", "nonmanifold_welded", "inward_shells_welded", "uv_overlap_cells", "blue_white_emissive_materials") if r[k]]
        if not r["uv_in_0_1"] or len(r["uv_layers"]) != 1: bad.append("uv")
        if r["embedded_violet_pct"] > 0: bad.append("violet")
        if not r["normal_map_wired"]: bad.append("normal_wire")
        if not any(sz == (1024, 1024) for _, sz in r["images"]) : bad.append("img1024")
        if bad: fails.append((fn, r["name"], bad))
for fn, t in out["textures"].items():
    if t["size"] != [1024, 1024] or t.get("violet_pct", 0) > 0 or t.get("genuine") is False or t.get("non_blank") is False: fails.append((fn, "texture", t))
out["fails"] = fails
json.dump(out, open(os.path.join(ROOT, "w17_reimport_verify.json"), "w"), indent=1)
print("W17_VERIFY files=%d textures=%d fails=%d" % (len(out["files"]), len(out["textures"]), len(fails)))
