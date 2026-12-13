"""verify_glb.py - re-import every exported GLB/FBX headless and audit counts, UVs, textures, pivots.
Run: blender --background --factory-startup --python verify_glb.py -- <kit_root>"""
import bpy, os, sys, json, struct, glob
from mathutils import Vector
root = sys.argv[sys.argv.index("--") + 1]
out = {}
for f in sorted(glob.glob(os.path.join(root, "exports", "*.glb"))):
    data = open(f, "rb").read(); jl = struct.unpack("<I", data[12:16])[0]; J = json.loads(data[20:20 + jl])
    gv = gt = 0; uv_ok = True; prim_mats = set()
    for me in J["meshes"]:
        for pr in me["primitives"]:
            gv += J["accessors"][pr["attributes"]["POSITION"]]["count"]
            gt += J["accessors"][pr["indices"]]["count"] // 3
            uv_ok &= "TEXCOORD_0" in pr["attributes"]
            prim_mats.add(pr.get("material"))
    mats = J.get("materials", [])
    col = all("baseColorTexture" in m.get("pbrMetallicRoughness", {}) for m in mats)
    nrm = all("normalTexture" in m for m in mats)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=f)
    obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    deg = 0; uvr = [1e9, -1e9]; bt = 0
    for o in obs:
        me = o.data; me.calc_loop_triangles(); bt += len(me.loop_triangles)
        deg += sum(1 for t in me.loop_triangles if t.area < 1e-6)
        if me.uv_layers:
            for d in me.uv_layers[0].data:
                uvr[0] = min(uvr[0], d.uv.x, d.uv.y); uvr[1] = max(uvr[1], d.uv.x, d.uv.y)
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    mn = [round(min(p[i] for p in pts), 3) for i in range(3)]; mx = [round(max(p[i] for p in pts), 3) for i in range(3)]
    imgs = [i.name for i in bpy.data.images]
    rec = {"objects": len(obs), "glb_verts": gv, "glb_tris": gt, "reimport_tris": bt, "degenerate_tris": deg,
           "uv0_present": uv_ok, "uv_range": [round(uvr[0], 3), round(uvr[1], 3)], "materials": len(mats),
           "basecolor_tex": col, "normal_tex": nrm, "images": len(J.get("images", [])),
           "bbox_min": mn, "bbox_max": mx, "origin_locs": sorted(set(tuple(round(x, 3) for x in o.location) for o in obs))[:3] if len(obs) == 1 else "multi"}
    fbx = f[:-4] + ".fbx"
    if os.path.exists(fbx):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        try:
            bpy.ops.import_scene.fbx(filepath=fbx)
            fo = [o for o in bpy.context.scene.objects if o.type == 'MESH']
            ft = 0
            for o in fo: o.data.calc_loop_triangles(); ft += len(o.data.loop_triangles)
            rec["fbx_tris"] = ft; rec["fbx_images"] = len([i for i in bpy.data.images if i.size[0] > 0])
            nm = 0
            for m in bpy.data.materials:
                if m.use_nodes and any(n.type == 'NORMAL_MAP' for n in m.node_tree.nodes): nm += 1
            rec["fbx_normalmap_mats"] = nm
        except Exception as e: rec["fbx_error"] = str(e)
    out[os.path.basename(f)] = rec
json.dump(out, open(os.path.join(root, "verify_report.json"), "w"), indent=1)
print("VERIFY_JSON", json.dumps(out))
