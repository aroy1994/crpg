"""Re-import verification for the World Camp, Ruins & Study pack (65 .glb + 65 .fbx + 4 showcase .glb + master .fbx).
Run: /workspace/tools/blender --background --factory-startup --python verify_world_camp_ruins_study_reimport.py"""
import bpy, bmesh, os, sys, json
import numpy as np
sys.argv = [sys.argv[0]]
ROOTD = "/workspace/crpg/models/world-camp-ruins-study/"
SRC = open(ROOTD + "build_world_camp_ruins_study.py").read()
exec(SRC.split("# ============================================================== END WAVE4 COMMON")[0].split('"""', 2)[2])
E = ROOTD + "exports/"
rep = json.load(open(ROOTD + "build_report.json"))
names = list(rep["pieces"].keys())
files = [n + ext for n in names for ext in (".glb", ".fbx")]
files += ["world-camp-ruins-study-showcase-%s.glb" % g for g in ("camp-road", "ruins-crypt-a", "ruins-crypt-b", "study-alchemy")]
files += ["world-camp-ruins-study-showcase.glb", "world-camp-ruins-study-showcase.fbx"]
def img_stats(img):
    w, h = img.size; a = np.empty(w * h * 4, np.float32); img.pixels.foreach_get(a); a = a.reshape(-1, 4)[:, :3]
    mx = a.max(1); mn = a.min(1); d = mx - mn + 1e-9; r, g, b = a[:, 0], a[:, 1], a[:, 2]
    hue = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    sat = d / (mx + 1e-9)
    vio = (hue >= 250) & (hue <= 320) & (sat > 0.2) & (mx > 0.03)
    lit = mx > 0.05
    bluewhite = lit & (b >= r)
    p8 = np.round(a * 255.0)
    dev = np.max(np.abs(p8 - np.array([128.0, 128.0, 255.0])), axis=1)
    nz = np.clip(a[:, 2] * 2.0 - 1.0, -1.0, 1.0)
    nrm = {"pct_gt10": round(100.0 * float((dev > 10).mean()), 2), "mean_tilt_deg": round(float(np.degrees(np.arccos(nz)).mean()), 2), "max_dev": int(dev.max())}
    return {"size": [w, h], "std": round(float(a.std()), 4), "normal": nrm, "violet_pct": round(100.0 * float(vio.mean()), 4),
            "lit_pct": round(100.0 * float(lit.mean()), 3), "bluewhite_pct": round(100.0 * float(bluewhite.mean()), 4)}
out = {}; S = {"files": 0, "meshes": 0, "tris": 0, "deg": 0, "sliver": 0, "nonmanifold": 0, "inward": 0, "uv_fail": 0, "tex_fail": 0,
               "violet_px_pct_max": 0.0, "bluewhite_emissive_px_pct_max": 0.0, "showcase_bounds_m": {}}
fails = []
FPIECES = ["ruin-broken-stone-arch", "crypt-iron-door-broken", "camp-lean-to-shelter", "road-barricade", "camp-tent-aframe", "study-scroll-rack",
           "alchemy-worktable", "road-fence-broken", "road-wooden-footbridge", "ruin-rubble-scatter-medium", "camp-bedroll-rolled", "alchemy-brass-scales"]
from mathutils.bvhtree import BVHTree
def islands_gaps(o):
    me = o.data.copy(); me.transform(o.matrix_world)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6); bm.faces.ensure_lookup_table()
    seen = set(); isl = []
    for f in bm.faces:
        if f.index in seen: continue
        st = [f]; seen.add(f.index); fs = []
        while st:
            g = st.pop(); fs.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in seen: seen.add(h.index); st.append(h)
        isl.append(fs)
    data = []
    for fs in isl:
        vm = {}; vs = []; polys = []
        for f in fs:
            ids = []
            for vv in f.verts:
                if vv.index not in vm: vm[vv.index] = len(vs); vs.append(vv.co.copy())
                ids.append(vm[vv.index])
            polys.append(ids)
        cents = [sum((vs[k] for k in p), Vector()) / len(p) for p in polys]
        data.append((BVHTree.FromPolygons(vs, polys), vs, cents))
    bm.free()
    gaps = []
    for i, (bi, vi, ci) in enumerate(data):
        mz = min(x.z for x in vi)
        if mz <= 0.001: gaps.append(0.0); continue
        best = mz
        for j, (bj, vj, cj) in enumerate(data):
            if j == i: continue
            if bi.overlap(bj): best = 0.0; break
            for c in vi + ci:
                h = bj.find_nearest(c)
                if h[0] is not None and h[3] < best: best = h[3]
            for c in vj:
                h = bi.find_nearest(c)
                if h[0] is not None and h[3] < best: best = h[3]
        gaps.append(best)
    return {"islands": len(gaps), "floating_gt_1mm": sum(1 for g in gaps if g > 0.001), "max_gap_mm": round(1000 * max(gaps), 2), "min_z_m": round(min(min(x.z for x in d[1]) for d in data), 4)}
S["f1_f6_islands"] = {}
for f in files:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    (bpy.ops.import_scene.gltf if f.endswith(".glb") else bpy.ops.import_scene.fbx)(filepath=E + f)
    rows = []; cache = {}
    meshes = sorted([o for o in bpy.context.scene.objects if o.type == 'MESH'], key=lambda o: o.name)
    allpts = []
    for o in meshes:
        allpts += [o.matrix_world @ Vector(c) for c in o.bound_box]
        key = o.data.name
        if key not in cache:
            me = o.data.copy()
            bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6); bm.to_mesh(me); bm.free()
            tmp = bpy.data.objects.new("chk", me); bpy.context.scene.collection.objects.link(tmp)
            c = mesh_checks(tmp); ar = tri_areas(o.data.copy()) if False else None
            o2 = o.data.copy(); o2.transform(o.matrix_world); ar = tri_areas(o2)
            imgs = {}
            for s in o.material_slots:
                if s.material and s.material.use_nodes:
                    for n in s.material.node_tree.nodes:
                        if n.type == 'TEX_IMAGE' and n.image: imgs[n.image.name] = img_stats(n.image)
            kinds = {k: any(k in nm for nm in imgs) for k in ("BaseColor", "Normal")}
            tex_ok = kinds["BaseColor"] and kinds["Normal"] and all(v["size"][0] >= 512 and v["std"] > 0.005 for v in imgs.values())
            ouv = o.data.uv_layers
            uv_ok = len(ouv) == 1 and c["uv_in_0_1"] and c["uv_overlap_cells"] == 0
            vio = max([v["violet_pct"] for k, v in imgs.items() if "Normal" not in k] + [0.0])
            bw = max([v["bluewhite_pct"] for k, v in imgs.items() if "Emissive" in k] + [0.0])
            cache[key] = {"tris": len(ar), "deg": sum(a < 1e-9 for a in ar), "sliver": sum(1e-9 <= a < 1e-6 for a in ar), "min_area": float(min(ar)),
                          "nonmanifold": c["nonmanifold_edges"], "inward": c["inward_shells"], "uv_layers": len(ouv), "uv_overlap_cells": c["uv_overlap_cells"],
                          "uv_ok": uv_ok, "tex_ok": tex_ok, "images": imgs, "violet": vio, "bluewhite_emit": bw, "dims_m": c["dims_m"]}
        row = dict(cache[key]); row["name"] = o.name; rows.append(row)
        S["meshes"] += 1; S["tris"] += row["tris"]; S["deg"] += row["deg"]; S["sliver"] += row["sliver"]; S["nonmanifold"] += row["nonmanifold"]
        S["inward"] += row["inward"]; S["uv_fail"] += (not row["uv_ok"]); S["tex_fail"] += (not row["tex_ok"])
        S["violet_px_pct_max"] = max(S["violet_px_pct_max"], row["violet"]); S["bluewhite_emissive_px_pct_max"] = max(S["bluewhite_emissive_px_pct_max"], row["bluewhite_emit"])
        if row["deg"] or row["sliver"] or row["nonmanifold"] or row["inward"] or not row["uv_ok"] or not row["tex_ok"]: fails.append((f, o.name))
    if f.endswith(".glb") and f[:-4] in FPIECES:
        S["f1_f6_islands"][f[:-4]] = islands_gaps(meshes[0])
        if S["f1_f6_islands"][f[:-4]]["floating_gt_1mm"]: fails.append((f, "floating island"))
    if "showcase" in f and allpts:
        mn = [min(p[i] for p in allpts) for i in range(3)]; mx = [max(p[i] for p in allpts) for i in range(3)]
        S["showcase_bounds_m"][f] = {"dims_xyz_blender": [round(mx[i] - mn[i], 2) for i in range(3)]}
    S["files"] += 1; out[f] = rows
    print("FILE %-56s meshes=%d tris=%d" % (f, len(rows), sum(r["tris"] for r in rows)))
NM = {}
for f, rows in out.items():
    if f.endswith(".glb") and "showcase" not in f:
        for k, st in rows[0]["images"].items():
            if "Normal" in k: NM[f[:-4]] = st["normal"]
def mmm(key):
    xs = sorted(x[key] for x in NM.values()); return {"min": xs[0], "median": xs[len(xs) // 2], "max": xs[-1]}
S["normal_maps"] = {"count": len(NM), "pct_gt10": mmm("pct_gt10"), "mean_tilt_deg": mmm("mean_tilt_deg"), "max_dev": mmm("max_dev"),
                    "fail_lt_5pct_or_lt_3deg": sorted(n for n, x in NM.items() if x["pct_gt10"] < 5 or x["mean_tilt_deg"] < 3), "per_piece": NM}
S["fails"] = fails[:50]
out["_summary"] = S
json.dump(out, open(ROOTD + "reimport_verify.json", "w"), indent=1)
print("SUMMARY", json.dumps(S)); print("VERIFY_DONE")
