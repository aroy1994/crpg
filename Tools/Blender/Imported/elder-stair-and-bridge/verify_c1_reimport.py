
import bpy, bmesh, os, sys, json
sys.argv = [sys.argv[0]]
exec(open("/workspace/crpg/models/elder-stair-and-bridge/build_elder_stair_and_bridge.py").read().split("# ============================================================== END COMMON")[0].split("# ============================================================== ELDER AGE COMMON (shared by Sheets 7-9)")[1])
E = "/workspace/crpg/models/elder-stair-and-bridge/exports/"
out = {}
for f in ["elder-stair-curved.glb", "elder-stair-curved.fbx", "elder-stair-and-bridge-assembly-demo.glb", "elder-stair-and-bridge-assembly-demo.fbx"]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    (bpy.ops.import_scene.gltf if f.endswith(".glb") else bpy.ops.import_scene.fbx)(filepath=E + f)
    rows = []
    for o in sorted([o for o in bpy.context.scene.objects if o.type == 'MESH'], key=lambda o: o.name):
        me = o.data.copy(); me.transform(o.matrix_world)
        bm = bmesh.new(); bm.from_mesh(me)
        nv = len(bm.verts); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6)   # weld glTF/FBX attribute splits (position only) for topology checks
        bm.to_mesh(me); bm.free()
        tmp = bpy.data.objects.new("chk", me); bpy.context.scene.collection.objects.link(tmp)
        c = mesh_checks(tmp)
        ar = tri_areas(me)
        rows.append({"name": o.name, "tris": len(ar), "deg_lt_1e-9": sum(a < 1e-9 for a in ar), "sliver_lt_1e-6": sum(1e-9 <= a < 1e-6 for a in ar),
                     "min_area": round(min(ar), 7), "nonmanifold_welded": c["nonmanifold_edges"], "inward_shells_welded": c["inward_shells"],
                     "uv_layers": [u.name for u in o.data.uv_layers], "uv_in_0_1": c["uv_in_0_1"], "uv_overlap_cells": c["uv_overlap_cells"],
                     "bbox_min": c["bbox_min"], "bbox_max": c["bbox_max"],
                     "images": sorted({n.image.name + " %dx%d" % tuple(n.image.size) for s in o.material_slots for n in s.material.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image})})
    out[f] = rows
json.dump(out, open("/workspace/crpg/models/elder-stair-and-bridge/c1_reimport_verify.json", "w"), indent=1)
print("VERIFY_DONE")
