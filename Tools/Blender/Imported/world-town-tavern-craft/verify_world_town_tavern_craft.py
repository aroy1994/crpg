"""verify_world_town_tavern_craft.py - re-import every exported GLB (+FBX) and audit: tri counts, Blender vs GLB verts,
degenerate tris (<1e-6 m2), flipped faces, duplicate tris / directed edges / coplanar overlaps, UVs in 0-1, tangents,
embedded 512x512 color + normal maps (non-blank, normal tilt vs flat 128,128,255), violet pixels, ground pivot.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_world_town_tavern_craft.py"""
import bpy, bmesh, os, sys, json, struct, glob, colorsys
import numpy as np
from mathutils import Vector
root = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, root)
import qa_geom
build = json.load(open(os.path.join(root, "build_report.json")))["pieces"]

def flip_check(obs):
    neg = isl = bad = 0; P = []; T = []
    for o in obs:
        bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
        bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5); bmesh.ops.triangulate(bm, faces=bm.faces[:])
        bm.faces.ensure_lookup_table(); bm.verts.index_update(); seen = set(); base = len(P)
        P += [v.co.copy() for v in bm.verts]; T += [tuple(base + l.vert.index for l in f.loops) for f in bm.faces]
        for f0 in bm.faces:
            if f0.index in seen: continue
            isl += 1; st = [f0]; seen.add(f0.index); vol = 0.0; fs = []
            while st:
                f = st.pop(); fs.append(f)
                for e in f.edges:
                    for g in e.link_faces:
                        if g.index not in seen: seen.add(g.index); st.append(g)
            cen = sum((f.calc_center_median() for f in fs), Vector()) / len(fs)
            for f in fs:
                vv = [l.vert.co - cen for l in f.loops]
                for i in range(1, len(vv) - 1): vol += vv[0].dot(vv[i].cross(vv[i + 1])) / 6.0
            if vol <= 0: neg += 1
        for e in bm.edges:
            if len(e.link_faces) == 2:
                a, b = e.link_faces
                va = [l.vert for l in a.loops if l.edge == e][0]; vb = [l.vert for l in b.loops if l.edge == e][0]
                if va == vb: bad += 1
        bm.free()
    return isl, neg, bad, {**qa_geom.dup_counts(P, T), **qa_geom.coplanar_same_facing(P, T)}

def img_stats(im):
    w, h = im.size; px = np.zeros(w * h * 4, dtype=np.float32); im.pixels.foreach_get(px); px = px.reshape(-1, 4)[:, :3]
    return w, h, px

out = {}
files = sorted(glob.glob(os.path.join(root, "exports", "*.glb")))
for f in files:
    stem = os.path.basename(f)[:-4]
    data = open(f, "rb").read(); jl = struct.unpack("<I", data[12:16])[0]; J = json.loads(data[20:20 + jl]); bin0 = 20 + jl + 8
    gv = gt = 0; uv_ok = tan_ok = True
    for me in J["meshes"]:
        for pr in me["primitives"]:
            A = pr["attributes"]; gv += J["accessors"][A["POSITION"]]["count"]; gt += J["accessors"][pr["indices"]]["count"] // 3
            uv_ok &= "TEXCOORD_0" in A; tan_ok &= "TANGENT" in A
    mats = J.get("materials", [])
    col = all("baseColorTexture" in m.get("pbrMetallicRoughness", {}) for m in mats); ntx = all("normalTexture" in m for m in mats)
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f)
    obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    deg = 0; uvr = [1e9, -1e9]; bt = 0; bv = 0
    for o in obs:
        me = o.data; me.calc_loop_triangles(); bt += len(me.loop_triangles); bv += len(me.vertices); mw = o.matrix_world
        for t in me.loop_triangles:
            a, b, c = [mw @ me.vertices[i].co for i in t.vertices]
            if ((b - a).cross(c - a)).length / 2 < 1e-6: deg += 1
        if me.uv_layers:
            uv = np.zeros(len(me.uv_layers[0].data) * 2); me.uv_layers[0].data.foreach_get("uv", uv)
            uvr[0] = min(uvr[0], float(uv.min())); uvr[1] = max(uvr[1], float(uv.max()))
    isl, neg, bad, ov = flip_check(obs)
    if stem == "world-town-tavern-craft-showcase": fl = {"islands": None, "floating_gt5mm": 0, "detached_small": 0, "worst_gap_mm": 0.0, "detail": [], "note": "per piece only (display heights differ in the showcase)"}
    else:
        P2, T2 = qa_geom.weld_data(obs); fl = qa_geom.floating_parts(P2, T2)
    imgs = {}
    for im in bpy.data.images:
        if im.size[0] == 0: continue
        w, h, px = img_stats(im)
        if "normal" in im.name.lower():
            n = px * 2 - 1; cov = px[:, 2] > 0.5; nn = n[cov]
            tilt = np.degrees(np.arccos(np.clip(nn[:, 2] / np.maximum(np.linalg.norm(nn, axis=1), 1e-6), -1, 1)))
            d = np.abs(px[cov] * 255 - np.array([128, 128, 255])).max(axis=1)
            imgs[im.name] = {"size": [w, h], "coverage": round(float(cov.mean()), 3), "mean_tilt_deg": round(float(tilt.mean()), 2),
                             "mean_channel_delta_255": round(float(d.mean()), 2), "p95_channel_delta_255": round(float(np.percentile(d, 95)), 1),
                             "max_channel_delta_255": round(float(d.max()), 1), "pct_texels_delta_gt15": round(float((d > 15).mean() * 100), 1)}
        else:
            hsv = np.array([colorsys.rgb_to_hsv(*p) for p in px[::7]])
            vio = ((hsv[:, 0] > 0.70) & (hsv[:, 0] < 0.90) & (hsv[:, 1] > 0.2) & (hsv[:, 2] > 0.03)).mean()
            imgs[im.name] = {"size": [w, h], "std": round(float(px.std()), 4), "violet_pct": round(float(vio * 100), 3)}
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    mn = [round(min(p[i] for p in pts), 3) for i in range(3)]; mx = [round(max(p[i] for p in pts), 3) for i in range(3)]
    rec = {"objects": len(obs), "blender_verts": build.get(stem, {}).get("blender_verts"), "blender_tris": build.get(stem, {}).get("tris"),
           "glb_verts": gv, "glb_tris": gt, "reimport_verts": bv, "reimport_tris": bt, "degenerate_tris": deg, "islands": isl, "inverted_islands": neg,
           "inconsistent_winding_edges": bad, **ov, "floating": fl, "tangents": tan_ok, "uv0": uv_ok, "uv_range": [round(uvr[0], 4), round(uvr[1], 4)],
           "basecolor_tex": col, "normal_tex": ntx, "images": imgs, "bbox_min": mn, "bbox_max": mx,
           "origin": [round(x, 4) for x in obs[0].location] if len(obs) == 1 else "multi"}
    fbx = f[:-4] + ".fbx"
    if os.path.exists(fbx):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        try:
            bpy.ops.import_scene.fbx(filepath=fbx)
            fo = [o for o in bpy.context.scene.objects if o.type == 'MESH']; ft = fd = 0
            for o in fo:
                o.data.calc_loop_triangles(); ft += len(o.data.loop_triangles); s2 = o.matrix_world.median_scale ** 2
                fd += sum(1 for t in o.data.loop_triangles if t.area * s2 < 1e-6)
            rec["fbx_tris"] = ft; rec["fbx_degenerate"] = fd
            P3, T3 = qa_geom.weld_data(fo); c3 = qa_geom.coplanar_same_facing(P3, T3); d3 = qa_geom.dup_counts(P3, T3)
            rec["fbx_coplanar_same_facing"] = c3["coplanar_same_facing"]; rec["fbx_duplicate_tris"] = d3["duplicate_tris"]; rec["fbx_duplicate_directed_edges"] = d3["duplicate_directed_edges"]
            if stem != "world-town-tavern-craft-showcase":
                f3 = qa_geom.floating_parts(P3, T3); rec["fbx_floating_gt5mm"] = f3["floating_gt5mm"]; rec["fbx_detached_small"] = f3["detached_small"]
            rec["fbx_images"] = sorted(set(tuple(i.size) for i in bpy.data.images if i.size[0] > 0))
            rec["fbx_image_count"] = sum(1 for i in bpy.data.images if i.size[0] > 0)
            rec["fbx_normalmap_mats"] = sum(1 for m in bpy.data.materials if m.use_nodes and any(n.type == 'NORMAL_MAP' for n in m.node_tree.nodes))
            fp = [o.matrix_world @ Vector(c) for o in fo for c in o.bound_box]
            rec["fbx_min_z"] = round(min(p.z for p in fp), 4)
        except Exception as e: rec["fbx_error"] = str(e)
    out[stem] = rec
    print("VERIFIED", stem, flush=True)
json.dump(out, open(os.path.join(root, "verify_report.json"), "w"), indent=1)
print("VERIFY_DONE", len(out))
