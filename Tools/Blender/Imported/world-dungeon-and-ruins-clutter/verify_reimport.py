import bpy, bmesh, os, sys, json
import numpy as np
sys.argv = [sys.argv[0]]
SRC = "/workspace/crpg/models/world-dungeon-and-ruins-clutter/build_dungeon_ruins_clutter.py"
exec(open(SRC).read().split("# ============================================================== COMMON (from Kit 7 post-C1)")[1].split("# ============================================================== END COMMON")[0])
E = "/workspace/crpg/models/world-dungeon-and-ruins-clutter/exports/"
NAMES = ["broken-stone-pillar", "stone-rubble-pile", "iron-wall-chains", "wooden-weapon-rack", "iron-brazier", "iron-grate-panel",
         "stone-tomb-slab", "wooden-lectern", "clay-jars-cluster", "iron-candle-sconce", "world-dungeon-and-ruins-clutter-showcase"]
def img_stats(img):
    w, h = img.size; px = np.empty(w * h * 4, dtype=np.float32); img.pixels.foreach_get(px); px = px.reshape(-1, 4)[:, :3]
    mx = px.max(1); mn = px.min(1); d = mx - mn; s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0)
    r, g, b = px[:, 0], px[:, 1], px[:, 2]; dd = np.maximum(d, 1e-9)
    hue = np.where(mx == r, ((g - b) / dd) % 6, np.where(mx == g, (b - r) / dd + 2, (r - g) / dd + 4)) * 60
    vio = (hue >= 255) & (hue <= 320) & (s > 0.25) & (mx > 0.06) & (d > 1e-4)
    return {"size": [w, h], "std": round(float(px.std()), 4), "max": round(float(mx.max()), 3), "violet_pct": round(100.0 * float(vio.mean()), 4)}
out = {}; summ = []
for nm in NAMES:
    for ext in (".glb", ".fbx"):
        f = E + nm + ext
        bpy.ops.wm.read_factory_settings(use_empty=True)
        (bpy.ops.import_scene.gltf if ext == ".glb" else bpy.ops.import_scene.fbx)(filepath=f)
        rows = []
        for o in sorted([o for o in bpy.context.scene.objects if o.type == 'MESH'], key=lambda o: o.name):
            me = o.data.copy(); me.transform(o.matrix_world)
            ctr = sum((v.co for v in me.vertices), Vector()) / max(1, len(me.vertices))
            me.transform(Matrix.Translation(-ctr))   # re-centre before shell-volume test (float32 precision far from origin); areas/topology unchanged
            ar = tri_areas(me)
            bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6); bm.to_mesh(me); bm.free()
            tmp = bpy.data.objects.new("chk", me); bpy.context.scene.collection.objects.link(tmp)
            c = mesh_checks(tmp)
            imgs = {}
            for sl in o.material_slots:
                if sl.material and sl.material.use_nodes:
                    for n in sl.material.node_tree.nodes:
                        if n.type == 'TEX_IMAGE' and n.image:
                            k = "BaseColor" if "BaseColor" in n.image.name else "Normal" if "Normal" in n.image.name else "Emissive" if "Emissive" in n.image.name else n.image.name
                            imgs[k] = img_stats(n.image)
            rows.append({"name": o.name, "tris": len(ar), "deg_lt_1e-9": sum(a < 1e-9 for a in ar), "sliver_lt_1e-6": sum(1e-9 <= a < 1e-6 for a in ar),
                         "min_area": float(min(ar)), "nonmanifold_welded": c["nonmanifold_edges"], "inward_shells_welded": c["inward_shells"],
                         "uv_layers": [u.name for u in o.data.uv_layers], "uv_in_0_1": c["uv_in_0_1"], "uv_overlap_cells": c["uv_overlap_cells"],
                         "dims_m": c["dims_m"], "world_centre": [round(x, 3) for x in ctr], "images": imgs})
            bpy.data.objects.remove(tmp)
        out[nm + ext] = rows
        ok = all(r["deg_lt_1e-9"] == 0 and r["sliver_lt_1e-6"] == 0 and r["nonmanifold_welded"] == 0 and r["inward_shells_welded"] == 0
                 and len(r["uv_layers"]) == 1 and r["uv_in_0_1"] and r["uv_overlap_cells"] == 0
                 and all(v["size"] == [1024, 1024] and v["std"] > 0.002 for v in r["images"].values())
                 and "BaseColor" in r["images"] and "Normal" in r["images"]
                 and all(r["images"][k]["violet_pct"] == 0 for k in ("BaseColor", "Emissive") if k in r["images"]) for r in rows)
        summ.append({"file": nm + ext, "meshes": len(rows), "tris": sum(r["tris"] for r in rows), "pass": ok,
                     "maps": sorted(set(k for r in rows for k in r["images"])), "min_area": min(r["min_area"] for r in rows),
                     "violet_max": max(r["images"][k]["violet_pct"] for r in rows for k in r["images"] if k in ("BaseColor", "Emissive"))})
json.dump({"summary": summ, "detail": out}, open("/workspace/crpg/models/world-dungeon-and-ruins-clutter/reimport_verify.json", "w"), indent=1)
for s_ in summ: print("VER", json.dumps(s_))
print("VERIFY_DONE")
