"""Re-import verification for the World Village & Road Clutter pack (all 11 .glb + 11 .fbx).
Run: /workspace/tools/blender --background --factory-startup --python verify_village_road_clutter_reimport.py"""
import bpy, bmesh, os, sys, json
import numpy as np
sys.argv = [sys.argv[0]]
ROOTD = "/workspace/crpg/models/world-village-and-road-clutter/"
SRC = open(ROOTD + "build_village_road_clutter.py").read()
exec(SRC.split("# ============================================================== END CLUTTER COMMON")[0].split("# ============================================================== CLUTTER COMMON (copied from Kit 7 post-C1)")[1])
E = ROOTD + "exports/"
names = ["road-signpost", "wooden-cartwheel", "hitching-post", "stone-well", "campfire-ring", "firewood-stack", "wooden-bucket",
         "coiled-rope", "travel-chest", "road-milestone", "world-village-and-road-clutter-showcase"]
def img_stats(img):
    w, h = img.size; a = np.empty(w * h * 4, np.float32); img.pixels.foreach_get(a); a = a.reshape(-1, 4)[:, :3]
    mx = a.max(1); mn = a.min(1); d = mx - mn + 1e-9; r, g, b = a[:, 0], a[:, 1], a[:, 2]
    hue = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    sat = d / (mx + 1e-9)
    vio = (hue >= 250) & (hue <= 320) & (sat > 0.2) & (mx > 0.03)
    return {"size": [w, h], "std": round(float(a.std()), 4), "violet_pct": round(100.0 * float(vio.mean()), 4)}
out = {}; summary = {"files": 0, "meshes": 0, "deg": 0, "sliver": 0, "nonmanifold": 0, "inward": 0, "uv_fail": 0, "tex_fail": 0, "violet_px_pct_max": 0.0}
for base in names:
    for ext in (".glb", ".fbx"):
        f = base + ext
        bpy.ops.wm.read_factory_settings(use_empty=True)
        (bpy.ops.import_scene.gltf if ext == ".glb" else bpy.ops.import_scene.fbx)(filepath=E + f)
        rows = []
        for o in sorted([o for o in bpy.context.scene.objects if o.type == 'MESH'], key=lambda o: o.name):
            me = o.data.copy(); me.transform(o.matrix_world)
            bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6)   # weld attribute splits (position only)
            bm.to_mesh(me); bm.free()
            tmp = bpy.data.objects.new("chk", me); bpy.context.scene.collection.objects.link(tmp)
            c = mesh_checks(tmp); ar = tri_areas(me)
            imgs = {}
            for s in o.material_slots:
                if s.material and s.material.use_nodes:
                    for n in s.material.node_tree.nodes:
                        if n.type == 'TEX_IMAGE' and n.image: imgs[n.image.name] = img_stats(n.image)
            kinds = {k: any(k in nm for nm in imgs) for k in ("BaseColor", "Normal")}
            tex_ok = kinds["BaseColor"] and kinds["Normal"] and all(v["size"] == [1024, 1024] and v["std"] > 0.005 for v in imgs.values())
            uv_ok = len(o.data.uv_layers) == 1 and c["uv_in_0_1"] and c["uv_overlap_cells"] == 0
            vio = max([v["violet_pct"] for k, v in imgs.items() if "Normal" not in k] + [0.0])
            row = {"name": o.name, "tris": len(ar), "deg_lt_1e-9": sum(a < 1e-9 for a in ar), "sliver_lt_1e-6": sum(1e-9 <= a < 1e-6 for a in ar),
                   "min_area": float(min(ar)), "nonmanifold_welded": c["nonmanifold_edges"], "inward_shells_welded": c["inward_shells"],
                   "uv_layers": [u.name for u in o.data.uv_layers], "uv_in_0_1": c["uv_in_0_1"], "uv_overlap_cells": c["uv_overlap_cells"],
                   "bbox_min": c["bbox_min"], "bbox_max": c["bbox_max"], "dims_m": c["dims_m"], "images": imgs, "violet_pct_color_emit": vio,
                   "uv_ok": uv_ok, "tex_ok": tex_ok}
            rows.append(row)
            summary["meshes"] += 1; summary["deg"] += row["deg_lt_1e-9"]; summary["sliver"] += row["sliver_lt_1e-6"]
            summary["nonmanifold"] += c["nonmanifold_edges"]; summary["inward"] += c["inward_shells"]
            summary["uv_fail"] += (not uv_ok); summary["tex_fail"] += (not tex_ok); summary["violet_px_pct_max"] = max(summary["violet_px_pct_max"], vio)
        summary["files"] += 1; out[f] = rows
        print("FILE %-48s meshes=%d tris=%d" % (f, len(rows), sum(r["tris"] for r in rows)))
out["_summary"] = summary
json.dump(out, open(ROOTD + "reimport_verify.json", "w"), indent=1)
print("SUMMARY", json.dumps(summary)); print("VERIFY_DONE")
