"""verify_pack.py - re-import every exported GLB/FBX of this pack headless and audit counts, tangents, UVs, textures,
flipped faces, degenerate tris and pivots. Run: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_pack.py -- <pack_root>"""
import bpy, bmesh, os, sys, json, struct, glob
import numpy as np
from mathutils import Vector
root = sys.argv[sys.argv.index("--") + 1]
def flip_check(objs):
    neg = isl = bad = 0
    for o in objs:
        bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
        bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
        bm.faces.ensure_lookup_table(); seen = set()
        for f0 in bm.faces:
            if f0.index in seen: continue
            isl += 1; st = [f0]; seen.add(f0.index); vol = 0.0; c = Vector()
            fs = []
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
    return isl, neg, bad
def normal_metrics(img):
    """F2: genuine deviation from flat (128,128,255) over baked texels (bake background b<0.5 ignored)."""
    w, h = img.size; px = np.zeros(w * h * 4, dtype=np.float32); img.pixels.foreach_get(px)
    p = px.reshape(-1, 4)[:, :3]; p = p[p[:, 2] > 0.5]
    if not len(p): return {"valid_px": 0}
    d = np.abs(np.round(p * 255) - np.array([128, 128, 255])).max(axis=1)
    n = p * 2 - 1; n /= np.linalg.norm(n, axis=1, keepdims=True)
    tilt = np.degrees(np.arccos(np.clip(n[:, 2], -1, 1)))
    return {"valid_px": int(len(p)), "max_delta_255": int(d.max()), "pct_gt3": round(float((d > 3).mean() * 100), 1),
            "pct_gt10": round(float((d > 10).mean() * 100), 1), "mean_tilt_deg": round(float(tilt.mean()), 2),
            "p99_tilt_deg": round(float(np.percentile(tilt, 99)), 2),
            "pass": bool(d.max() > 15 and tilt.mean() > 1.0)}

def tri_area2(a, b, c): return ((b - a).cross(c - a)).length / 2

def clip_area(P, Q):
    """Area of intersection of two convex 2D polygons (Sutherland-Hodgman)."""
    def inside(p, a, b): return (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0]) >= -1e-12
    def inter(p, q, a, b):
        x1, y1 = p; x2, y2 = q; x3, y3 = a; x4, y4 = b
        den = (x1 - x2) * (y3 - y4) - (y1 - y2) * (x3 - x4)
        if abs(den) < 1e-18: return q
        t = ((x1 - x3) * (y3 - y4) - (y1 - y3) * (x3 - x4)) / den
        return (x1 + t * (x2 - x1), y1 + t * (y2 - y1))
    def ccw(T):
        s = sum(T[i][0] * T[(i + 1) % len(T)][1] - T[(i + 1) % len(T)][0] * T[i][1] for i in range(len(T)))
        return T if s > 0 else T[::-1]
    out = ccw(P); Q = ccw(Q)
    for i in range(len(Q)):
        a, b = Q[i], Q[(i + 1) % len(Q)]; inp = out; out = []
        if not inp: break
        for j in range(len(inp)):
            cur, prv = inp[j], inp[j - 1]
            if inside(cur, a, b):
                if not inside(prv, a, b): out.append(inter(prv, cur, a, b))
                out.append(cur)
            elif inside(prv, a, b): out.append(inter(prv, cur, a, b))
    if len(out) < 3: return 0.0
    return abs(sum(out[i][0] * out[(i + 1) % len(out)][1] - out[(i + 1) % len(out)][0] * out[i][1] for i in range(len(out)))) / 2

def dup_coplanar(objs):
    """F2/F3: weld by position (1e-5 m) then count exact duplicate triangles (same 3 welded verts), duplicate directed
    edges, and coplanar overlapping triangle pairs (same plane, overlap area > 1e-7 m2): same-facing (duplicate / z-fight)
    and opposite-facing (hidden back-to-back contact)."""
    T = []
    for o in objs:
        me = o.data; me.calc_loop_triangles(); mw = o.matrix_world
        for t in me.loop_triangles: T.append([mw @ me.vertices[i].co for i in t.vertices])
    key = {}; ids = []
    for tri in T:
        r = []
        for p in tri:
            k = (round(p.x / 1e-5), round(p.y / 1e-5), round(p.z / 1e-5)); r.append(key.setdefault(k, len(key)))
        ids.append(r)
    tri_set = {}; dup_t = 0
    for r in ids:
        k = tuple(sorted(r)); tri_set[k] = tri_set.get(k, 0) + 1
    dup_t = sum(c - 1 for c in tri_set.values() if c > 1)
    de = {}
    for r in ids:
        for i in range(3):
            k = (r[i], r[(i + 1) % 3]); de[k] = de.get(k, 0) + 1
    dup_e = sum(c - 1 for c in de.values() if c > 1)
    groups = {}
    for i, tri in enumerate(T):
        a, b, c = tri; n = (b - a).cross(c - a)
        if n.length < 1e-12: continue
        n.normalize(); sgn = 1
        for comp in (n.x, n.y, n.z):
            if abs(comp) > 1e-6: sgn = 1 if comp > 0 else -1; break
        cn = n * sgn; d = cn.dot(a)
        k = (round(cn.x, 3), round(cn.y, 3), round(cn.z, 3), round(d, 4)); groups.setdefault(k, []).append((i, sgn, cn))
    same = opp = 0
    for k, g in groups.items():
        if len(g) < 2: continue
        cn = g[0][2]; ax = Vector((1, 0, 0)) if abs(cn.x) < 0.9 else Vector((0, 1, 0)); u = cn.cross(ax).normalized(); w = cn.cross(u)
        P2 = [[(p.dot(u), p.dot(w)) for p in T[i]] for i, _, _ in g]
        bb = [(min(q[0] for q in P), max(q[0] for q in P), min(q[1] for q in P), max(q[1] for q in P)) for P in P2]
        for x in range(len(g)):
            for y in range(x + 1, len(g)):
                A, B = bb[x], bb[y]
                if A[1] <= B[0] or B[1] <= A[0] or A[3] <= B[2] or B[3] <= A[2]: continue
                if clip_area(P2[x], P2[y]) > 1e-7:
                    if g[x][1] == g[y][1]: same += 1
                    else: opp += 1
    return {"dup_tris": dup_t, "dup_directed_edges": dup_e, "coplanar_overlap_same_facing": same, "coplanar_overlap_opposite_facing": opp}

out = {}
for f in sorted(glob.glob(os.path.join(root, "exports", "*.glb"))):
    data = open(f, "rb").read(); jl = struct.unpack("<I", data[12:16])[0]; J = json.loads(data[20:20 + jl])
    bin0 = 20 + jl + 8
    gv = gt = 0; uv_ok = tan_ok = nrm_ok = True
    for me in J["meshes"]:
        for pr in me["primitives"]:
            A = pr["attributes"]; gv += J["accessors"][A["POSITION"]]["count"]; gt += J["accessors"][pr["indices"]]["count"] // 3
            uv_ok &= "TEXCOORD_0" in A; tan_ok &= "TANGENT" in A; nrm_ok &= "NORMAL" in A
    mats = J.get("materials", [])
    col = all("baseColorTexture" in m.get("pbrMetallicRoughness", {}) for m in mats); nt = all("normalTexture" in m for m in mats)
    sizes = []
    for im in J.get("images", []):
        bv = J["bufferViews"][im["bufferView"]]; o = bin0 + bv.get("byteOffset", 0)
        w, h = struct.unpack(">II", data[o + 16:o + 24]); sizes.append([w, h])
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f)
    obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    deg = 0; uvr = [1e9, -1e9]; bt = 0
    for o in obs:
        me = o.data; me.calc_loop_triangles(); bt += len(me.loop_triangles)
        mw = o.matrix_world
        for t in me.loop_triangles:
            a, b, c = [mw @ me.vertices[i].co for i in t.vertices]
            if ((b - a).cross(c - a)).length / 2 < 1e-6: deg += 1
        if me.uv_layers:
            uv = np.zeros(len(me.uv_layers[0].data) * 2); me.uv_layers[0].data.foreach_get("uv", uv)
            uvr[0] = min(uvr[0], float(uv.min())); uvr[1] = max(uvr[1], float(uv.max()))
    isl, neg, bad = flip_check(obs)
    nmaps = {}; cstd = {}
    for im in bpy.data.images:
        if im.size[0] <= 0: continue
        if "normal" in im.name.lower(): nmaps[im.name] = normal_metrics(im)
        else:
            px = np.zeros(im.size[0] * im.size[1] * 4, dtype=np.float32); im.pixels.foreach_get(px)
            cstd[im.name] = [round(float(x), 4) for x in px.reshape(-1, 4)[:, :3].std(axis=0)]
    dc = dup_coplanar(obs)
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    mn = [round(min(p[i] for p in pts), 3) for i in range(3)]; mx = [round(max(p[i] for p in pts), 3) for i in range(3)]
    rec = {"objects": len(obs), "glb_verts": gv, "glb_tris": gt, "reimport_tris": bt, "degenerate_tris": deg, "islands": isl,
           "inverted_islands": neg, "inconsistent_winding_edges": bad, "normals": nrm_ok, "tangents": tan_ok, "uv0": uv_ok,
           "uv_range": [round(uvr[0], 4), round(uvr[1], 4)], "materials": len(mats), "basecolor_tex": col, "normal_tex": nt,
           "embedded_image_sizes": sizes, "color_per_channel_std": cstd, "normal_maps": nmaps, **dc, "bbox_min": mn, "bbox_max": mx,
           "object_origin": [round(x, 4) for x in obs[0].location] if len(obs) == 1 else "multi"}
    fbx = f[:-4] + ".fbx"
    if os.path.exists(fbx):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        try:
            bpy.ops.import_scene.fbx(filepath=fbx)
            fo = [o for o in bpy.context.scene.objects if o.type == 'MESH']; ft = fd = 0
            for o in fo:
                o.data.calc_loop_triangles(); ft += len(o.data.loop_triangles)
                fd += sum(1 for t in o.data.loop_triangles if t.area * (o.matrix_world.median_scale ** 2) < 1e-6)
            rec["fbx_tris"] = ft; rec["fbx_degenerate"] = fd
            rec["fbx_images"] = [list(i.size) for i in bpy.data.images if i.size[0] > 0]
            rec["fbx_normalmap_mats"] = sum(1 for m in bpy.data.materials if m.use_nodes and any(n.type == 'NORMAL_MAP' for n in m.node_tree.nodes))
            fp = [o.matrix_world @ Vector(c) for o in fo for c in o.bound_box]
            rec["fbx_bbox"] = [[round(min(p[i] for p in fp), 3) for i in range(3)], [round(max(p[i] for p in fp), 3) for i in range(3)]]
        except Exception as e: rec["fbx_error"] = str(e)
    out[os.path.basename(f)] = rec
json.dump(out, open(os.path.join(root, "verify_report.json"), "w"), indent=1)
print("VERIFY_DONE", len(out))
