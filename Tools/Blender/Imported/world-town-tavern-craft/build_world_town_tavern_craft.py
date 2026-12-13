"""World Town, Tavern & Craft clutter pack (60 pieces) - personal CRPG world dressing for Anthony Roy (via Wesley, 2026-12-13). Not City work.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python build_world_town_tavern_craft.py -- [--render] [--export] [--quick] [--only=N]
Needs kitlib.py beside this script. 1 unit = 1 m, Z up in Blender (exports Y-up). Front faces -Y. Per-piece 512 px baked color + tangent normal."""
import os, sys, math, random, json
ROOT = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ROOT)
from kitlib import *
import kitlib
import qa_geom
from mathutils import noise, Matrix, Vector, Euler
from bpy_extras.object_utils import world_to_camera_view
KIT = "world-town-tavern-craft"
TEX_SIZE = 512

def nm(name, a, b, rough=0.85, scale=6.0, bump=0.6, wave=None, moss=0.0, fine=45.0, fine_str=0.45):
    m = noise_mat(name, a, b, rough, scale, bump=bump, wave=wave, moss=moss)
    nt = m.node_tree; bsdf = nt.nodes["Principled BSDF"]; b1 = [n for n in nt.nodes if n.type == 'BUMP']
    tc = nt.nodes.new("ShaderNodeTexCoord"); fn = nt.nodes.new("ShaderNodeTexNoise"); fn.inputs["Scale"].default_value = fine; fn.inputs["Detail"].default_value = 4
    nt.links.new(tc.outputs["Object"], fn.inputs["Vector"])
    b2 = nt.nodes.new("ShaderNodeBump"); b2.inputs["Strength"].default_value = fine_str; b2.inputs["Distance"].default_value = 0.01
    nt.links.new(fn.outputs["Fac"], b2.inputs["Height"])
    if b1: nt.links.new(b1[0].outputs["Normal"], b2.inputs["Normal"])
    nt.links.new(b2.outputs["Normal"], bsdf.inputs["Normal"])
    return m

def pack_materials(M):
    M["oakw"] = nm("M_Oak_Aged", (0.060, 0.040, 0.024), (0.115, 0.080, 0.050), 0.8, 3.5, 0.7, 'X')
    M["pine"] = nm("M_Pine_Weathered", (0.105, 0.080, 0.052), (0.170, 0.130, 0.088), 0.85, 3.0, 0.7, 'X')
    M["staves"] = nm("M_Barrel_Staves", (0.070, 0.046, 0.026), (0.125, 0.088, 0.055), 0.8, 14.0, 0.8, 'X')
    M["bark"] = nm("M_Stump_Bark", (0.045, 0.034, 0.024), (0.080, 0.062, 0.045), 0.9, 6.0, 0.9, 'Z')
    M["iron"] = nm("M_Forged_Iron", (0.032, 0.032, 0.034), (0.070, 0.066, 0.062), 0.6, 9.0, 0.6)
    M["pewter"] = nm("M_Pewter", (0.20, 0.20, 0.205), (0.32, 0.32, 0.325), 0.45, 7.0, 0.5)
    M["bronze"] = nm("M_Dark_Bronze", (0.10, 0.060, 0.030), (0.17, 0.10, 0.050), 0.55, 8.0, 0.6)
    M["clay"] = nm("M_Earthenware", (0.20, 0.10, 0.055), (0.29, 0.155, 0.085), 0.7, 6.0, 0.5)
    M["stoneware"] = nm("M_Stoneware", (0.28, 0.25, 0.19), (0.38, 0.34, 0.27), 0.7, 6.0, 0.5)
    M["bglass"] = nm("M_Bottle_Green_Glass", (0.018, 0.038, 0.020), (0.030, 0.055, 0.030), 0.3, 5.0, 0.4)
    M["amber"] = nm("M_Amber_Glass", (0.50, 0.26, 0.05), (0.66, 0.36, 0.08), 0.3, 5.0, 0.4)
    M["burlap"] = nm("M_Burlap", (0.22, 0.165, 0.095), (0.31, 0.24, 0.145), 0.98, 40.0, 0.8)
    M["canvas"] = nm("M_Canvas_Unbleached", (0.33, 0.30, 0.23), (0.42, 0.38, 0.30), 0.95, 25.0, 0.6)
    M["c_ochre"] = nm("M_Canvas_Ochre", (0.27, 0.18, 0.065), (0.34, 0.24, 0.10), 0.95, 25.0, 0.6)
    M["c_rust"] = nm("M_Canvas_Rust", (0.19, 0.065, 0.028), (0.26, 0.10, 0.045), 0.95, 25.0, 0.6)
    M["w_ochre"] = nm("M_Wool_Ochre", (0.21, 0.14, 0.05), (0.28, 0.19, 0.075), 0.98, 45.0, 0.8)
    M["w_rust"] = nm("M_Wool_Rust", (0.16, 0.055, 0.024), (0.22, 0.085, 0.035), 0.98, 45.0, 0.8)
    M["w_char"] = nm("M_Wool_Charcoal", (0.025, 0.025, 0.027), (0.048, 0.047, 0.047), 0.98, 45.0, 0.8)
    M["w_olive"] = nm("M_Wool_Olive", (0.070, 0.080, 0.032), (0.10, 0.11, 0.05), 0.98, 45.0, 0.8)
    M["straw"] = nm("M_Straw_Hay", (0.29, 0.22, 0.085), (0.42, 0.33, 0.14), 0.95, 30.0, 1.0, 'Z')
    M["grain"] = nm("M_Grain", (0.34, 0.25, 0.10), (0.46, 0.36, 0.16), 0.9, 60.0, 0.8)
    M["fstone"] = pattern_mat("M_Fieldstone_Mortared", (0.15, 0.14, 0.12), (0.22, 0.20, 0.17), (0.09, 0.085, 0.075), 0.40, 0.20, distort=0.12, bump=0.9, mortar_size=0.035, moss=0.3)
    M["rock"] = nm("M_Fieldstone_Rough", (0.12, 0.11, 0.095), (0.21, 0.195, 0.165), 0.92, 3.0, 0.9, moss=0.4)
    M["coal"] = nm("M_Coal_Bed", (0.012, 0.012, 0.012), (0.035, 0.030, 0.026), 0.9, 20.0, 1.0)
    M["ember"] = nm("M_Ember_Dull", (0.22, 0.06, 0.015), (0.34, 0.11, 0.025), 0.9, 12.0, 0.6)
    M["water"] = nm("M_Water_Dark", (0.020, 0.028, 0.022), (0.030, 0.040, 0.030), 0.15, 4.0, 0.3)
    M["leather"] = nm("M_Leather", (0.085, 0.048, 0.024), (0.13, 0.075, 0.040), 0.7, 9.0, 0.6)
    M["rope"] = nm("M_Rope", (0.16, 0.12, 0.07), (0.24, 0.19, 0.11), 0.95, 25.0, 0.9, 'Z')
    M["net"] = pattern_mat("M_Net", (0.20, 0.16, 0.10), (0.25, 0.20, 0.12), (0.04, 0.035, 0.028), 0.07, 0.05, distort=0.01, bump=0.9, mortar_size=0.012, moss=0.0)
    M["cork"] = nm("M_Cork_Float", (0.24, 0.16, 0.085), (0.32, 0.22, 0.12), 0.9, 15.0, 0.8)
    M["wax"] = nm("M_Tallow_Wax", (0.58, 0.51, 0.36), (0.66, 0.59, 0.43), 0.6, 8.0, 0.4)
    M["stew"] = nm("M_Stew", (0.06, 0.04, 0.02), (0.10, 0.065, 0.03), 0.5, 10.0, 0.6)
    M["apple"] = nm("M_Apple_Red", (0.26, 0.05, 0.025), (0.34, 0.09, 0.035), 0.6, 8.0, 0.4)
    M["turnip"] = nm("M_Turnip", (0.38, 0.34, 0.26), (0.46, 0.41, 0.31), 0.7, 8.0, 0.4)
    M["cabbage"] = nm("M_Cabbage", (0.10, 0.14, 0.045), (0.15, 0.19, 0.07), 0.8, 10.0, 0.7)
    M["display"] = flat_mat("M_Display_Grey", (0.11, 0.11, 0.115), 0.9)
    return M

# ---------------- helpers
def torus(name, R, r, mat, loc=(0, 0, 0), rot=(0, 0, 0), segs=12, rsegs=6, sx=1.0, sy=1.0):
    V, F = [], []
    for i in range(segs):
        u = 2 * pi * i / segs
        for j in range(rsegs):
            w = 2 * pi * j / rsegs
            V.append(((R + r * cos(w)) * cos(u) * sx, (R + r * cos(w)) * sin(u) * sy, r * sin(w)))
    for i in range(segs):
        for j in range(rsegs):
            a = i * rsegs + j; b = ((i + 1) % segs) * rsegs + j; c = ((i + 1) % segs) * rsegs + (j + 1) % rsegs; d = i * rsegs + (j + 1) % rsegs
            F.append((a, b, c, d))
    return mesh_obj(name, V, F, mat, loc=loc, rot=rot)

def disc(name, r, z0, z1, mat, segs=16, **k):
    return lathe(name, [(0.0, z0), (r, z0), (r, z1), (0.0, z1)], mat, segs=segs, **k)

def stripes(name, xs, mats, y0, y1, z0, z1):
    """One closed slab split along X at xs; segment i gets mats[i] (no coplanar internal faces)."""
    V = []
    for x in xs: V += [(x, y0, z0), (x, y1, z0), (x, y1, z1), (x, y0, z1)]
    F, MI = [], []
    for i in range(len(xs) - 1):
        a, b = 4 * i, 4 * (i + 1)
        for f in ((a, b, b + 1, a + 1), (a + 3, a + 2, b + 2, b + 3), (a, a + 3, b + 3, b), (a + 1, b + 1, b + 2, a + 2)):
            F.append(f); MI.append(i)
    F.append((0, 1, 2, 3)); MI.append(0); n = 4 * (len(xs) - 1); F.append((n, n + 3, n + 2, n + 1)); MI.append(len(xs) - 2)
    uniq = []
    for m in mats:
        if m not in uniq: uniq.append(m)
    ob = mesh_obj(name, V, F, uniq[0])
    for m in uniq[1:]: ob.data.materials.append(m)
    for p, mi in zip(ob.data.polygons, MI): p.material_index = uniq.index(mats[mi])
    return ob

def xf(parts, loc=(0, 0, 0), rot=(0, 0, 0)):
    bpy.context.view_layer.update()
    T = Matrix.Translation(Vector(loc)) @ Euler(rot).to_matrix().to_4x4()
    for o in parts: o.matrix_world = T @ o.matrix_world
    return parts

def jitter(ob, amt=0.012, sc=6.0, keep_floor=True):
    for v in ob.data.vertices:
        n = noise.noise_vector(v.co * sc + Vector((random.random(), 0, 0)) * 0) * amt
        if keep_floor and v.co.z < 0.005: n.z = 0
        v.co += n

def leg(name, p0, p1, r, mat, segs=8): return tube(name, [p0, p1], [r, r], mat, segs)

def finish(name, parts, smooth_angle=38.0):
    ob = finalize(name, parts, smooth_angle=smooth_angle)
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.to_mesh(ob.data); bm.free()
    vs = [v.co for v in ob.data.vertices]
    mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
    off = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    ob.data.transform(Matrix.Translation(-off)); ob.data.update()
    return ob

def flipped_report(ob):
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.faces.ensure_lookup_table()
    seen = set(); neg = 0; isl = 0
    for f0 in bm.faces:
        if f0.index in seen: continue
        isl += 1; stack = [f0]; seen.add(f0.index); vol = 0.0
        while stack:
            f = stack.pop(); vv = [l.vert.co for l in f.loops]
            for i in range(1, len(vv) - 1): vol += vv[0].dot(vv[i].cross(vv[i + 1])) / 6.0
            for e in f.edges:
                for g in e.link_faces:
                    if g.index not in seen: seen.add(g.index); stack.append(g)
        if vol <= 0: neg += 1
    bad = 0
    for e in bm.edges:
        if len(e.link_faces) == 2:
            a, b = e.link_faces
            va = [l.vert for l in a.loops if l.edge == e][0]; vb = [l.vert for l in b.loops if l.edge == e][0]
            if va == vb: bad += 1
    bm.free(); return {"islands": isl, "inverted_islands": neg, "inconsistent_edges": bad}

def overlap_report(P, T):
    """P: list of Vector, T: list of index triples (already welded). Counts exact duplicate tris, duplicate directed
    edges and coplanar overlaps (centroid of one tri strictly inside another coplanar tri)."""
    dup_t = len(T) - len(set(tuple(sorted(t)) for t in T))
    de = {}
    for t in T:
        for a, b in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])): de[(a, b)] = de.get((a, b), 0) + 1
    dup_e = sum(c - 1 for c in de.values() if c > 1)
    groups = {}
    info = []
    for i, t in enumerate(T):
        a, b, c = P[t[0]], P[t[1]], P[t[2]]; n = (b - a).cross(c - a)
        if n.length < 1e-12: info.append(None); continue
        n.normalize(); s = 1
        for comp in n:
            if abs(comp) > 1e-6: s = 1 if comp > 0 else -1; break
        k = (round(n.x * s, 3), round(n.y * s, 3), round(n.z * s, 3), round(n.dot(a) * s, 4))
        groups.setdefault(k, []).append(i); info.append((a, b, c, n))
    def inside(p, tri):
        a, b, c, n = tri; e = 1e-5
        for u, v in ((a, b), (b, c), (c, a)):
            if (v - u).cross(p - u).dot(n) <= e * (v - u).length: return False
        return True
    cop = 0; dbg = []
    for k, ids in groups.items():
        if len(ids) < 2 or len(ids) > 4000: continue
        for i in ids:
            ti = info[i]; cen = (ti[0] + ti[1] + ti[2]) / 3
            for j in ids:
                if j != i and inside(cen, info[j]):
                    cop += 1; dbg.append([round(v, 3) for v in cen]); break
    return {"duplicate_tris": dup_t, "duplicate_directed_edges": dup_e, "coplanar_overlaps": cop, "dbg": dbg[:3]}

def mesh_overlap(ob):
    P, T = qa_geom.weld_data([ob]); r = qa_geom.coplanar_same_facing(P, T); fl = qa_geom.floating_parts(P, T)
    r["floating_gt5mm"] = fl["floating_gt5mm"]; r["detached_small"] = fl["detached_small"]; r["float_detail"] = fl["detail"]; return r

def mesh_overlap_old(ob):
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.verts.index_update()
    P = [v.co.copy() for v in bm.verts]; T = [tuple(l.vert.index for l in f.loops) for f in bm.faces]; bm.free()
    return overlap_report(P, T)

# ---------- shared sub-builders (parts lists at local origin)
def rb(z, h, re, rm): return re + (rm - re) * sin(pi * min(max(z / h, 0), 1))

def barrel(M, h, re, rm, open_top=False, hoops=(0.08, 0.28, 0.72, 0.92), segs=16, t=0.025, water=False):
    n = 8; outer = [(rb(h * i / n, h, re, rm), h * i / n) for i in range(n + 1)]
    if open_top:
        prof = [(0.0, 0.0)] + outer + [(re - t, h)] + [(rb(h * i / n, h, re, rm) - t, max(h * i / n, 0.05)) for i in range(n - 1, 0, -1)] + [(0.0, 0.05)]
    else:
        prof = [(0.0, 0.012), (re * 0.93, 0.012), (re * 0.95, 0.0)] + outer[1:-1] + [(re * 0.95, h), (re * 0.93, h - 0.012), (0.0, h - 0.012)]
        prof = [(re * 0.95, 0.0) if p == (re * 0.95, 0.0) else p for p in prof]
        prof = prof[:2] + [(re * 0.95, 0.0), (re, 0.0)] + prof[3:] if False else prof
    P = [lathe("bar_body", prof, M["staves"], segs=segs)]
    for f in hoops:
        z = h * f; rr = rb(z, h, re, rm)
        P.append(torus("bar_hoop", rr + 0.004, 0.011, M["iron"], loc=(0, 0, z), segs=segs + 4, rsegs=6, sx=1.0, sy=1.0))
    if water: P.append(disc("bar_water", rb(h * 0.8, h, re, rm) - t - 0.003, 0.05, h * 0.8, M["water"], segs=segs))
    return P

def crate(M, w, d, h, kind="closed", bat=0.05):
    P = []; W = M["pine"]; O = M["oakw"]
    i = 0.012
    if kind == "closed":
        P.append(box("cr_core", -w / 2 + i, w / 2 - i, -d / 2 + i, d / 2 - i, 0.006, h - 0.006, W, 0.004))
    else:
        P.append(box("cr_floor", -w / 2 + i, w / 2 - i, -d / 2 + i, d / 2 - i, 0.008, 0.035, W))
        if kind == "open":
            for nm_, b in (("f", (-w / 2 + i, w / 2 - i, -d / 2 + i, -d / 2 + i + 0.02)), ("b", (-w / 2 + i, w / 2 - i, d / 2 - i - 0.02, d / 2 - i)),
                           ("l", (-w / 2 + i, -w / 2 + i + 0.02, -d / 2 + i + 0.021, d / 2 - i - 0.021)), ("r", (w / 2 - i - 0.02, w / 2 - i, -d / 2 + i + 0.021, d / 2 - i - 0.021))):
                P.append(box("cr_wall" + nm_, b[0], b[1], b[2], b[3], 0.036, h - 0.01, W))
        else:  # slats
            ns = 3; sh = (h - 0.06) / ns
            for k in range(ns):
                z0 = 0.04 + k * sh + 0.012; z1 = z0 + sh - 0.03
                P.append(box("cr_slf", -w / 2 + bat - 0.01, w / 2 - bat + 0.01, -d / 2 + 0.004, -d / 2 + 0.022, z0, z1, W))
                P.append(box("cr_slb", -w / 2 + bat - 0.01, w / 2 - bat + 0.01, d / 2 - 0.022, d / 2 - 0.004, z0, z1, W))
                P.append(box("cr_sll", -w / 2 + 0.004, -w / 2 + 0.022, -d / 2 + bat - 0.01, d / 2 - bat + 0.01, z0 + 0.003, z1 - 0.003, W))
                P.append(box("cr_slr", w / 2 - 0.022, w / 2 - 0.004, -d / 2 + bat - 0.01, d / 2 - bat + 0.01, z0 + 0.003, z1 - 0.003, W))
            for sx in (-1, 1):
                for sy in (-1, 1):
                    x = sx * (w / 2 - bat / 2); y = sy * (d / 2 - bat / 2)
                    P.append(box("cr_post", x - bat / 2, x + bat / 2, y - bat / 2, y + bat / 2, 0.0, h, O, 0.006))
            return P
    for sx in (-1, 1):
        for sy in (-1, 1):
            x = sx * (w / 2 - bat / 2); y = sy * (d / 2 - bat / 2)
            P.append(box("cr_post", x - bat / 2, x + bat / 2, y - bat / 2, y + bat / 2, 0.0, h, O, 0.006))
    for z0 in (0.003, h - bat + 0.003) if kind == "closed" else (0.003,):
        for sy in (-1, 1):
            y = sy * (d / 2 - bat / 2 + 0.003)
            P.append(box("cr_rx", -w / 2 + bat + 0.002, w / 2 - bat - 0.002, y - bat / 2, y + bat / 2, z0, z0 + bat - 0.006, O, 0.005))
        for sx in (-1, 1):
            x = sx * (w / 2 - bat / 2 + 0.003)
            P.append(box("cr_ry", x - bat / 2, x + bat / 2, -d / 2 + bat + 0.002, d / 2 - bat - 0.002, z0 + 0.002, z0 + bat - 0.008, O, 0.005))
    L = math.hypot(w - 2 * bat, h - 2 * bat); a = math.atan2(h - 2 * bat, w - 2 * bat)
    for sy in (-1, 1):
        P.append(cbox("cr_brace", L - 0.02, 0.018, 0.07, O, loc=(0, sy * (d / 2 + 0.002), h / 2), rot=(0, -a * sy, 0)))
    return P

def sack(M, r, h, name="sk", rot=(0, 0, 0), loc=(0, 0, 0), open_top=False, squash=1.0):
    if open_top:
        prof = [(0.0, 0.0), (r * 0.8, 0.0), (r, 0.12 * h), (r * 1.03, 0.5 * h), (r * 0.98, 0.85 * h), (r * 1.08, 0.95 * h), (r * 1.1, h), (r * 0.95, h), (r * 0.9, 0.9 * h), (0.0, 0.84 * h)]
    else:
        prof = [(0.0, 0.0), (r * 0.8, 0.0), (r, 0.12 * h), (r * 1.02, 0.5 * h), (r * 0.9, 0.76 * h), (r * 0.42, 0.87 * h), (r * 0.2, 0.9 * h), (r * 0.3, h), (0.0, h)]
    s = lathe(name + "_body", prof, M["burlap"], segs=14, sy=squash)
    jitter(s, r * 0.08, 5.0)
    P = [s]
    if not open_top: P.append(torus(name + "_tie", r * 0.24, 0.016, M["rope"], loc=(0, 0, 0.885 * h), segs=10, rsegs=6))
    else: P.append(lathe(name + "_grain", [(0.0, 0.82 * h), (r * 0.92, 0.84 * h), (r * 0.6, 0.92 * h), (0.0, 0.96 * h)], M["grain"], segs=14))
    return xf(P, loc, rot)

def lantern(M, s=0.18, h=0.34, ring=True):
    P = [box("ln_base", -s / 2 - 0.004, s / 2 + 0.004, -s / 2 - 0.004, s / 2 + 0.004, 0.0, 0.025, M["iron"], 0.004),
         box("ln_glass", -s / 2 + 0.012, s / 2 - 0.012, -s / 2 + 0.012, s / 2 - 0.012, 0.02, h * 0.66, M["amber"]),
         box("ln_top", -s / 2 - 0.006, s / 2 + 0.006, -s / 2 - 0.006, s / 2 + 0.006, h * 0.65, h * 0.68, M["iron"], 0.004),
         frustum("ln_cap", (-s / 2, s / 2, -s / 2, s / 2), (-0.022, 0.022, -0.022, 0.022), h * 0.675, h * 0.88, M["iron"])]
    for sx in (-1, 1):
        for sy in (-1, 1):
            x = sx * (s / 2 - 0.009); y = sy * (s / 2 - 0.009)
            P.append(box("ln_post", x - 0.009, x + 0.009, y - 0.009, y + 0.009, 0.015, h * 0.665, M["iron"]))
    P.append(box("ln_bar", -s / 2 + 0.01, s / 2 - 0.01, -0.006, 0.006, h * 0.33, h * 0.35, M["iron"]))
    P.append(box("ln_bar2", -0.006, 0.006, -s / 2 + 0.01, s / 2 - 0.01, h * 0.38, h * 0.40, M["iron"]))
    if ring: P.append(torus("ln_ring", 0.032, 0.007, M["iron"], loc=(0, 0, h * 0.88 + 0.03), rot=(pi / 2, 0, 0), segs=12, rsegs=6))
    return P

def chain(M, z0, n, R=0.022, r=0.0055, pitch=0.036, phase=0):
    return [torus("ch_link", R, r, M["iron"], loc=(0, 0, z0 + R + i * pitch), rot=(pi / 2, 0, (pi / 2) * ((i + phase) % 2)), segs=10, rsegs=6, sx=0.7) for i in range(n)]

def candle(M, r, h, loc):
    P = [lathe("cd_wax", [(0.0, 0.0), (r, 0.0), (r * 1.02, h * 0.6), (r * 0.97, h), (r * 0.5, h + 0.004), (0.0, h - 0.002)], M["wax"], segs=10, loc=loc),
         leg("cd_wick", Vector(loc) + Vector((0, 0, h - 0.005)), Vector(loc) + Vector((0.002, 0, h + 0.015)), 0.004, M["coal"], 6)]
    P.append(blob("cd_drip", Vector(loc) + Vector((r * 0.95, 0, h * 0.7)), (0.009, 0.009, 0.02), M["wax"], 0.1, 1))
    return P

def table_rect(M, w, d, h=0.76, nplank=4, trestle=False):
    O = M["oakw"]; P = []; gap = 0.006; pw = (d - gap * (nplank - 1)) / nplank
    for k in range(nplank):
        y0 = -d / 2 + k * (pw + gap); P.append(box("tb_plank", -w / 2, w / 2, y0, y0 + pw, h - 0.045, h, O, 0.006))
    if trestle:
        for x in (-w / 2 + 0.3, w / 2 - 0.3):
            P.append(box("tb_bearer", x - 0.05, x + 0.05, -d / 2 + 0.06, d / 2 - 0.06, h - 0.10, h - 0.044, O, 0.006))
            for sy in (-1, 1):
                P.append(cbox("tb_tleg", 0.08 if sy < 0 else 0.07, 0.07, math.hypot(h - 0.1, 0.2), O, loc=(x, sy * 0.1, (h - 0.1) / 2), rot=(sy * math.atan2(0.2, h - 0.1), 0, 0), bevel=0.005))
            P.append(box("tb_foot", x - 0.05, x + 0.05, -d / 2 + 0.08, d / 2 - 0.08, 0.0, 0.07, O, 0.006))
        for sy in (-1, 1): P.append(box("tb_stretch", -w / 2 + 0.3, w / 2 - 0.3, sy * 0.135 - 0.025, sy * 0.135 + 0.025, 0.18, 0.25, O, 0.006))
    else:
        for sx in (-1, 1):
            for sy in (-1, 1):
                x = sx * (w / 2 - 0.08); y = sy * (d / 2 - 0.08)
                P.append(box("tb_leg", x - 0.035, x + 0.035, y - 0.035, y + 0.035, 0.0, h - 0.044, O, 0.006))
        P.append(box("tb_apron_x1", -w / 2 + 0.12, w / 2 - 0.12, -d / 2 + 0.06, -d / 2 + 0.085, h - 0.14, h - 0.04, O))
        P.append(box("tb_apron_x2", -w / 2 + 0.12, w / 2 - 0.12, d / 2 - 0.085, d / 2 - 0.06, h - 0.14, h - 0.04, O))
        P.append(box("tb_apron_y1", -w / 2 + 0.06, -w / 2 + 0.085, -d / 2 + 0.12, d / 2 - 0.12, h - 0.14, h - 0.04, O))
        P.append(box("tb_apron_y2", w / 2 - 0.085, w / 2 - 0.06, -d / 2 + 0.12, d / 2 - 0.12, h - 0.14, h - 0.04, O))
    return P

def seat(M, w, d, sh, legs_h=None, back=None, arms=False, round_seat=False, splay=0.03):
    O = M["oakw"]; P = []
    if round_seat: P.append(disc("se_seat", w / 2, sh - 0.04, sh, O, segs=16))
    else: P.append(box("se_seat", -w / 2, w / 2, -d / 2, d / 2, sh - 0.04, sh, O, 0.006))
    lx, ly = w / 2 - 0.05, d / 2 - 0.05
    for sx in (-1, 1):
        for sy in (-1, 1):
            top = sh - 0.02 if not (back and sy > 0) else back[0]
            if back and sy > 0:
                P.append(box("se_bpost", sx * lx - 0.022, sx * lx + 0.022, sy * ly - 0.022, sy * ly + 0.022, 0.0, top, O, 0.004))
            else:
                P.append(leg("se_leg", (sx * (lx + splay), sy * (ly + splay), 0.0), (sx * lx, sy * ly, sh - 0.02), 0.022, O))
            if arms and sy < 0:
                P.append(leg("se_apost", (sx * lx, sy * ly, sh - 0.01), (sx * lx, sy * ly, sh + 0.24), 0.02, O))
    def lp(sx, sy, z):
        f = 0.0 if (back and sy > 0) else max(0.0, 1.0 - z / (sh - 0.02))
        return (sx * (lx + splay * f), sy * (ly + splay * f), z)
    for sy in (-1, 1):
        z = sh * 0.35; P.append(leg("se_rung", lp(-1, sy, z), lp(1, sy, z), 0.013, O))
    for sx in (-1, 1):
        z = sh * 0.42; P.append(leg("se_rungy", lp(sx, -1, z), lp(sx, 1, z), 0.013, O))
    if back:
        bh, style = back
        if style == "slat":
            for z in (sh + 0.17, bh - 0.08):
                P.append(box("se_slat", -lx + 0.02, lx - 0.02, ly - 0.012, ly + 0.012, z, z + 0.075, O, 0.004))
        else:
            P.append(tube("se_toprail", [(-lx, ly + 0.01, bh - 0.04), (0, ly + 0.06, bh - 0.01), (lx, ly + 0.01, bh - 0.04)], [0.022, 0.024, 0.022], O, 8))
            for k in range(5):
                x = -lx + (k + 1) * 2 * lx / 6
                P.append(leg("se_spindle", (x, ly, sh - 0.01), (x, ly + 0.03, bh - 0.03), 0.011, O, 6))
    if arms:
        for sx in (-1, 1):
            P.append(box("se_arm", sx * lx - 0.03, sx * lx + 0.03, -ly - 0.05, ly, sh + 0.23, sh + 0.27, O, 0.006))
    return P

# ---------------- 60 pieces
def table_round(M):
    O = M["oakw"]; P = [disc("rt_top", 0.6, 0.715, 0.76, O, segs=28, bevel=0.006), disc("rt_apron", 0.36, 0.62, 0.72, O, segs=16)]
    for k in range(4):
        a = pi / 4 + k * pi / 2
        P.append(leg("rt_leg", (0.42 * cos(a), 0.42 * sin(a), 0.0), (0.33 * cos(a), 0.33 * sin(a), 0.70), 0.035, O, 8))
    P.append(leg("rt_str1", (-0.38 * 0.707, -0.38 * 0.707, 0.2), (0.38 * 0.707, 0.38 * 0.707, 0.2), 0.016, O))
    P.append(leg("rt_str2", (-0.38 * 0.707, 0.38 * 0.707, 0.23), (0.38 * 0.707, -0.38 * 0.707, 0.23), 0.016, O))
    return finish("table-round-tavern", P)

def table_square(M): return finish("table-square-tavern", table_rect(M, 0.95, 0.95, nplank=4))
def table_long(M): return finish("table-long-feast", table_rect(M, 2.2, 0.85, nplank=3, trestle=True))

def table_broken(M):
    O = M["oakw"]; P = []
    for x, y, h in ((-0.48, -0.30, 0.72), (0.48, -0.30, 0.40), (-0.48, 0.30, 0.72), (0.48, 0.30, 0.34)):
        P.append(box("bt_leg", x - 0.035, x + 0.035, y - 0.035, y + 0.035, 0.0, h, O, 0.006))
    P.append(cbox("bt_stub_split", 0.05, 0.05, 0.10, O, loc=(0.48, 0.30, 0.39), rot=(0.25, 0.2, 0)))
    top = [box("bt_plank1", -0.6, 0.6, -0.40, -0.13, 0.0, 0.045, O, 0.006), box("bt_plank2", -0.6, 0.6, -0.135, 0.14, 0.0, 0.045, O, 0.006)]
    xf(top, (0, 0, 0.0), (0, 0, 0)); xf(top, (0, 0.0, 0.72), (0.0, 0.0, 0)); xf(top, (0, 0, 0), (0, 0, 0))
    for o in top: o.rotation_euler = (0, 0.0, 0)
    xf(top, (0, 0, 0), (0, 0, 0))
    bpy.context.view_layer.update()
    T = Matrix.Translation((-0.52, 0, 0.72)) @ Matrix.Rotation(0.30, 4, 'Y') @ Matrix.Translation((0.52, 0, -0.72))
    for o in top: o.matrix_world = T @ o.matrix_world
    P += top
    P.append(cbox("bt_fallen_plank", 1.15, 0.25, 0.045, O, loc=(0.15, 0.55, 0.03), rot=(0.06, 0.0, 0.18), bevel=0.006))
    return finish("table-broken-tavern", P)

def tankard(M, mat, loc, wood=False, h=0.14, r=0.048):
    prof = [(0.0, 0.0), (r, 0.0), (r * 1.04, 0.012), (r * 0.96, h), (r * 1.04, h + 0.004), (r * 0.86, h + 0.004), (r * 0.84, 0.02), (0.0, 0.02)]
    P = [lathe("tk_body", prof, mat, segs=16),
         tube("tk_handle", [(r * 0.98, 0, h * 0.82), (r + 0.045, 0, h * 0.78), (r + 0.05, 0, h * 0.4), (r * 0.98, 0, h * 0.28)], [0.009] * 4, M["iron"] if wood else mat, 6)]
    if wood:
        for z in (0.025, h - 0.03): P.append(torus("tk_hoop", r * 1.0 + 0.004 - (z / h) * r * 0.08, 0.006, M["iron"], loc=(0, 0, z), segs=16, rsegs=6))
    return xf(P, loc, (0, 0, random.uniform(0, 6.28)))

def tankard_cluster(M):
    P = tankard(M, M["staves"], (0, 0, 0), wood=True) + tankard(M, M["pewter"], (0.14, 0.05, 0), h=0.12, r=0.045) + tankard(M, M["pewter"], (0.05, -0.13, 0), h=0.13, r=0.046)
    return finish("tankard-cluster", P)

def plates(M):
    P = []
    prof = [(0.0, 0.0), (0.085, 0.0), (0.13, 0.02), (0.124, 0.026), (0.08, 0.012), (0.0, 0.012)]
    for k in range(7):
        P.append(lathe("pl", [(r, z + k * 0.0115) for r, z in prof], M["oakw"], segs=20, loc=(random.uniform(-0.008, 0.008), random.uniform(-0.008, 0.008), 0)))
    P.append(lathe("pl_side", prof, M["oakw"], segs=20, loc=(0.29, 0.02, 0)))
    return finish("wooden-plates-stack", P)

def bowl(M, r, loc, mat, h=None):
    h = h or r * 0.6
    return lathe("bw", [(0.0, 0.0), (r * 0.5, 0.0), (r, h), (r * 0.92, h + 0.004), (r * 0.45, 0.012), (0.0, 0.012)], mat, segs=18, loc=loc)

def bowls(M):
    P = [bowl(M, 0.13, (0, 0, 0), M["clay"]), bowl(M, 0.10, (0, 0, 0.0105), M["clay"]), bowl(M, 0.075, (0, 0, 0.021), M["clay"]),
         bowl(M, 0.11, (0.27, 0.04, 0), M["clay"]), bowl(M, 0.11, (0.14, -0.20, 0), M["stoneware"])]
    return finish("earthenware-bowls-set", P)

def bottle(M, mat, loc, h=0.27, r=0.042):
    return [lathe("bt", [(0.0, 0.0), (r, 0.0), (r * 1.03, 0.02), (r * 1.03, h * 0.62), (r * 0.7, h * 0.78), (0.015, h * 0.86), (0.015, h), (0.0, h)], mat, segs=14, loc=loc),
            disc("bt_cork", 0.013, h - 0.01, h + 0.012, M["cork"], segs=8, loc=loc)]

def bottles(M):
    P = bottle(M, M["bglass"], (0, 0, 0)) + bottle(M, M["amber"], (0.10, 0.04, 0), 0.24, 0.038) + bottle(M, M["bglass"], (0.03, -0.11, 0), 0.30, 0.04) + bottle(M, M["amber"], (-0.12, -0.02, 0), 0.22, 0.036)
    j = [lathe("jug", [(0.0, 0.0), (0.06, 0.0), (0.085, 0.06), (0.08, 0.14), (0.04, 0.20), (0.035, 0.24), (0.042, 0.25), (0.0, 0.25)], M["stoneware"], segs=16),
         tube("jug_handle", [(0.03, 0, 0.225), (0.08, 0, 0.23), (0.10, 0, 0.17), (0.075, 0, 0.12)], [0.011] * 4, M["stoneware"], 6)]
    P += xf(j, (0.21, -0.10, 0), (0, 0, -0.5))
    return finish("tavern-bottles-cluster", P)

def cask_parts(M, L, re, rm, z):
    P = barrel(M, L, re, rm, hoops=(0.06, 0.22, 0.78, 0.94), segs=18)
    return xf(P, (-L / 2, 0, z), (0, pi / 2, 0))

def wine_cask(M):
    L, re, rm = 0.98, 0.36, 0.42; z = 0.12 + rm
    P = cask_parts(M, L, re, rm, z)
    for x in (-0.28, 0.28):
        P.append(prism("wc_saddle", [(-0.42, 0.0), (0.42, 0.0), (0.42, 0.20), (0.30, 0.25), (-0.30, 0.25), (-0.42, 0.20)], x - 0.05, x + 0.05, M["oakw"], axis='X'))
    P.append(box("wc_rail1", -0.45, 0.45, -0.38, -0.30, -0.004, 0.07, M["oakw"], 0.005)); P.append(box("wc_rail2", -0.45, 0.45, 0.30, 0.38, -0.004, 0.07, M["oakw"], 0.005))
    P.append(leg("wc_tap", (L / 2 - 0.02, 0, z - 0.2), (L / 2 + 0.08, 0, z - 0.2), 0.018, M["oakw"]))
    P.append(leg("wc_spout", (L / 2 + 0.07, 0, z - 0.2), (L / 2 + 0.07, 0, z - 0.27), 0.012, M["oakw"]))
    return finish("wine-cask-horizontal", P)

def ale_keg(M):
    L, re, rm = 0.40, 0.16, 0.19; z = 0.06 + rm
    P = cask_parts(M, L, re, rm, z)
    for x in (-0.12, 0.12):
        P.append(prism("kg_chock", [(-0.17, 0.0), (0.17, 0.0), (0.17, 0.09), (0.12, 0.11), (-0.12, 0.11), (-0.17, 0.09)], x - 0.03, x + 0.03, M["oakw"], axis='X'))
    P.append(leg("kg_tap", (L / 2 - 0.02, 0, z - 0.08), (L / 2 + 0.11, 0, z - 0.08), 0.016, M["pewter"]))
    P.append(leg("kg_spout", (L / 2 + 0.10, 0, z - 0.08), (L / 2 + 0.10, 0, z - 0.14), 0.011, M["pewter"]))
    P.append(disc("kg_bung", 0.025, z + rm - 0.01, z + rm + 0.012, M["oakw"], segs=8))
    return finish("ale-keg-small", P)

def cauldron(M):
    I = M["iron"]
    prof = [(0.0, 0.12), (0.18, 0.12), (0.27, 0.22), (0.30, 0.34), (0.28, 0.44), (0.26, 0.47), (0.285, 0.48), (0.285, 0.50), (0.24, 0.50), (0.24, 0.46), (0.26, 0.40), (0.27, 0.34), (0.24, 0.24), (0.16, 0.165), (0.0, 0.165)]
    P = [lathe("ca_body", prof, I, segs=22), disc("ca_stew", 0.262, 0.30, 0.39, M["stew"], segs=22)]
    for k in range(3):
        a = k * 2 * pi / 3 + pi / 2
        P.append(tube("ca_leg", [(0.17 * cos(a), 0.17 * sin(a), 0.18), (0.20 * cos(a), 0.20 * sin(a), 0.06), (0.21 * cos(a), 0.21 * sin(a), 0.0)], [0.028, 0.024, 0.022], I, 8))
    for sx in (-1, 1): P.append(torus("ca_ear", 0.025, 0.008, I, loc=(sx * 0.29, 0, 0.495), rot=(pi / 2, 0, 0), segs=10, rsegs=6))
    P.append(tube("ca_bail", [(0.29 * cos(t), 0, 0.50 + 0.12 * sin(t)) for t in [pi * i / 10 for i in range(11)]], [0.008] * 11, I, 6))
    return finish("iron-cauldron", P)

def pot(M):
    B = M["bronze"]
    P = [lathe("pt_body", [(0.0, 0.0), (0.15, 0.0), (0.18, 0.04), (0.185, 0.16), (0.17, 0.21), (0.178, 0.215), (0.178, 0.225), (0.16, 0.225), (0.16, 0.2), (0.17, 0.16), (0.165, 0.045), (0.14, 0.02), (0.0, 0.02)], B, segs=20),
         lathe("pt_lid", [(0.0, 0.215), (0.172, 0.215), (0.17, 0.228), (0.12, 0.25), (0.0, 0.26)], M["iron"], segs=20),
         lathe("pt_knob", [(0.0, 0.255), (0.02, 0.255), (0.025, 0.28), (0.0, 0.29)], M["iron"], segs=8)]
    for sx in (-1, 1): P.append(torus("pt_handle", 0.03, 0.008, M["iron"], loc=(sx * 0.2, 0, 0.18), rot=(0, 0, 0), segs=10, rsegs=6, sy=0.6))
    return finish("cooking-pot-copper", P)

def hearth_tools(M):
    I = M["iron"]
    P = [disc("ht_base", 0.15, 0.0, 0.025, I, segs=16), leg("ht_post", (0, 0, 0.02), (0, 0, 0.86), 0.013, I),
         leg("ht_bar", (-0.14, 0, 0.80), (0.14, 0, 0.80), 0.009, I), torus("ht_top", 0.03, 0.007, I, loc=(0, 0, 0.89), rot=(pi / 2, 0, 0), segs=10)]
    P.append(tube("ht_poker", [(-0.13, -0.012, 0.79), (-0.13, -0.012, 0.10), (-0.10, -0.012, 0.06)], [0.008] * 3, I, 6))
    P.append(torus("ht_poker_ring", 0.022, 0.006, I, loc=(-0.13, -0.012, 0.815), rot=(pi / 2, 0, 0), segs=10))
    P.append(leg("ht_tong1", (0.11, -0.012, 0.80), (0.09, -0.012, 0.09), 0.007, I, 6)); P.append(leg("ht_tong2", (0.12, -0.012, 0.80), (0.15, -0.012, 0.09), 0.007, I, 6))
    P.append(leg("ht_shovel", (0.0, -0.015, 0.78), (0.0, -0.015, 0.2), 0.008, I, 6)); P.append(box("ht_blade", -0.05, 0.05, -0.04, -0.016, 0.08, 0.21, I))
    return finish("hearth-tools-rack", P)

def rug(name, M, L, W, bands):
    xs = [-L / 2]; mats = []
    tot = sum(b[0] for b in bands)
    for wdt, m in bands: xs.append(xs[-1] + L * wdt / tot); mats.append(M[m])
    xs[-1] = L / 2
    P = [stripes(name + "_body", xs, mats, -W / 2, W / 2, 0.0, 0.012)]
    P.append(box(name + "_edgeA", -L / 2 + 0.01, L / 2 - 0.01, -W / 2 - 0.006, -W / 2 + 0.03, 0.002, 0.014, M["w_char"]))
    P.append(box(name + "_edgeB", -L / 2 + 0.01, L / 2 - 0.01, W / 2 - 0.03, W / 2 + 0.006, 0.002, 0.014, M["w_char"]))
    n = int(W / 0.06)
    for sx in (-1, 1):
        for k in range(n):
            y = -W / 2 + (k + 0.5) * W / n
            P.append(box(name + "_tassel", sx * L / 2 - (0.004 if sx > 0 else -0.004) - (0.0 if sx > 0 else 0.0) + (0.0), sx * L / 2 + sx * 0.06, y - 0.007, y + 0.007, 0.001, 0.007, M["w_ochre"]) if sx > 0 else
                     box(name + "_tassel", -L / 2 - 0.06, -L / 2 + 0.004, y - 0.007, y + 0.007, 0.001, 0.007, M["w_ochre"]))
    return finish(name, P)

def rug_rect(M):
    b = [(0.10, "w_char"), (0.18, "w_ochre"), (0.06, "w_rust"), (0.22, "w_olive"), (0.06, "w_rust"), (0.30, "w_ochre"), (0.06, "w_rust"), (0.22, "w_olive"), (0.06, "w_rust"), (0.18, "w_ochre"), (0.10, "w_char")]
    return rug("woven-rug-rectangular", M, 2.0, 1.3, b)

def rug_runner(M):
    b = [(0.08, "w_char")] + [(0.22, "w_rust"), (0.05, "w_ochre"), (0.12, "w_char"), (0.05, "w_ochre")] * 4 + [(0.22, "w_rust"), (0.08, "w_char")]
    return rug("woven-rug-runner", M, 2.4, 0.75, b)

def stall_frame(M, W=2.4, D=1.3, ph=(2.0, 2.0)):
    O = M["oakw"]; P = []
    for sx in (-1, 1):
        for i, sy in enumerate((-1, 1)):
            P.append(box("ms_post", sx * W / 2 - 0.05 + (0.05 if sx < 0 else -0.05), sx * W / 2 + 0.05 + (0.05 if sx < 0 else -0.05), sy * D / 2 - 0.05 + (0.05 if sy < 0 else -0.05), sy * D / 2 + 0.05 + (0.05 if sy < 0 else -0.05), 0.0, ph[i], O, 0.006))
    P.append(box("ms_counter", -W / 2 + 0.09, W / 2 - 0.09, -D / 2 + 0.04, -D / 2 + 0.52, 0.84, 0.89, M["pine"], 0.006))
    P.append(box("ms_front", -W / 2 + 0.085, W / 2 - 0.085, -D / 2 + 0.06, -D / 2 + 0.09, 0.08, 0.845, M["pine"], 0.004))
    P.append(box("ms_shelf", -W / 2 + 0.088, W / 2 - 0.088, -D / 2 + 0.07, -D / 2 + 0.50, 0.30, 0.33, M["pine"], 0.004))
    return P

def stall_01(M):
    W, D = 2.3, 1.2; P = stall_frame(M, W, D, (1.95, 1.95)); O = M["oakw"]
    for sx in (-1, 1):
        x = sx * (W / 2 - 0.05)
        P.append(box("ms_tie", x - 0.045, x + 0.045, -D / 2 + 0.012, D / 2 - 0.012, 1.90, 1.99, O, 0.005))
        P.append(box("ms_king", x - 0.04, x + 0.04, -0.04, 0.04, 1.985, 2.27, O, 0.004))
    P.append(box("ms_ridge", -W / 2 - 0.02, W / 2 + 0.02, -0.045, 0.045, 2.20, 2.28, O, 0.005))
    a = math.atan2(0.33, 0.70)
    for sy in (-1, 1):
        P.append(cbox("ms_awning", W + 0.16 - (0.02 if sy > 0 else 0.0), 0.80, 0.02, M["c_ochre"], loc=(0, sy * 0.35, 2.14), rot=(-sy * a, 0, 0)))
    for k in range(8):
        x = -W / 2 - 0.05 + (k + 0.5) * (W + 0.1) / 8
        P.append(box("ms_valance", x - 0.13, x + 0.13, -0.718, -0.700, 1.78 + 0.03 * (k % 2), 1.98, M["c_ochre"]))
    P += xf(crate(M, 0.36, 0.28, 0.2, "slats"), (-0.6, -0.33, 0.884), (0, 0, 0.1))
    P += [bowl(M, 0.16, (0.15, -0.36, 0.884), M["burlap"]), bowl(M, 0.14, (0.58, -0.36, 0.884), M["burlap"])]
    for k in range(5): P.append(blob("ms_apple", (0.15 + random.uniform(-0.07, 0.07), -0.36 + random.uniform(-0.07, 0.07), 0.925), (0.035, 0.035, 0.032), M["apple"], 0.06, 1))
    for k in range(4): P.append(blob("ms_cab", (0.58 + random.uniform(-0.05, 0.05), -0.36 + random.uniform(-0.05, 0.05), 0.94), (0.055, 0.055, 0.05), M["cabbage"], 0.1, 1))
    return finish("market-stall-awning-01", P)

def stall_02(M):
    W, D = 2.4, 1.3; P = stall_frame(M, W, D, (2.06, 2.3)); O = M["oakw"]
    for sx in (-1, 1):
        x = sx * (W / 2 - 0.05)
        P.append(cbox("ms_rafter", 0.08, math.hypot(D + 0.3, 0.33), 0.08, O, loc=(x, -0.12, 2.155), rot=(math.atan2(0.33, D + 0.3), 0, 0)))
    n = 9; xs = [-W / 2 - 0.08 + k * (W + 0.16) / n for k in range(n + 1)]
    aw = stripes("ms_aw", xs, [M["c_rust"] if k % 2 == 0 else M["canvas"] for k in range(n)], -0.85, 0.85, -0.01, 0.01)
    aw.location = (0, -0.12, 2.19); aw.rotation_euler = (math.atan2(0.33, D + 0.3), 0, 0); P.append(aw)
    P.append(cbox("ms_display", W - 0.3, 0.36, 0.03, M["pine"], loc=(0, -0.42, 0.98), rot=(0.45, 0, 0)))
    for sx in (-1, 1): P.append(box("ms_dsup", sx * 0.95 - 0.02, sx * 0.95 + 0.02, -0.5, -0.35, 0.885, 1.06, M["pine"]))
    for k, x in enumerate((-0.7, -0.45, -0.2, 0.3, 0.55)):
        j = lathe("ms_jug", [(0.0, 0.0), (0.05, 0.0), (0.065, 0.06), (0.05, 0.13), (0.025, 0.16), (0.03, 0.17), (0.0, 0.17)], M["clay"] if k % 2 else M["stoneware"], segs=12)
        P += xf([j], (x, -0.40, 0.884))
    P += xf(crate(M, 0.4, 0.3, 0.26, "closed"), (0.85, 0.3, 0.0), (0, 0, 0.2))
    return finish("market-stall-awning-02", P)

def anvil(M):
    I = M["iron"]; P = [lathe("av_stump", [(0.0, 0.0), (0.27, 0.0), (0.25, 0.08), (0.24, 0.50), (0.0, 0.50)], M["bark"], segs=14)]
    for z in (0.12, 0.40): P.append(torus("av_band", 0.247, 0.008, I, loc=(0, 0, z), segs=18))
    P.append(frustum("av_foot", (-0.17, 0.17, -0.12, 0.12), (-0.09, 0.09, -0.06, 0.06), 0.495, 0.64, I, 0.004))
    P.append(box("av_waist", -0.09, 0.09, -0.06, 0.06, 0.635, 0.74, I))
    P.append(box("av_face", -0.20, 0.17, -0.065, 0.065, 0.735, 0.86, I, 0.008))
    P.append(lathe("av_horn", [(0.0, 0.0), (0.058, 0.0), (0.035, 0.12), (0.0, 0.25)], I, segs=10, loc=(0.165, 0, 0.80), rot=(0, pi / 2, 0)))
    P.append(frustum("av_heel", (-0.20, -0.19, -0.05, 0.05), (-0.29, -0.28, -0.04, 0.04), 0.80, 0.855, I))
    P.append(leg("av_hammer", (0.05, 0.16, 0.502), (0.30, 0.10, 0.52), 0.014, M["oakw"]))
    P.append(box("av_hhead", -0.02, 0.10, 0.14, 0.18, 0.502, 0.545, I, 0.005))
    return finish("blacksmith-anvil", P)

def forge(M):
    P = [box("fg_core", -0.65, 0.65, -0.48, 0.48, 0.0, 0.82, M["fstone"], 0.03), box("fg_back", -0.64, 0.64, 0.26, 0.50, 0.80, 1.10, M["fstone"], 0.03),
         box("fg_coal", -0.45, 0.42, -0.36, 0.25, 0.80, 0.86, M["coal"])]
    for k in range(7): P.append(blob("fg_ember", (random.uniform(-0.25, 0.2), random.uniform(-0.22, 0.12), 0.86), (0.05, 0.05, 0.025), M["ember"], 0.15, 1))
    for k in range(9): P.append(blob("fg_coal_lump", (random.uniform(-0.38, 0.35), random.uniform(-0.3, 0.2), 0.865), (0.04, 0.04, 0.025), M["coal"], 0.2, 1))
    for x in (-0.6, 0.6):
        for y in (-0.44, 0.44): P.append(blob("fg_corner", (x, y, 0.12), (0.12, 0.11, 0.12), M["rock"], 0.2, 1, zmin=0.0))
    P.append(leg("fg_tuyere", (-0.60, -0.05, 0.6), (-0.80, -0.05, 0.6), 0.03, M["iron"]))
    return finish("stone-forge-hearth", P)

def bellows(M):
    prof = [(0.30 * cos(t), 0.30 * sin(t)) for t in [radians(a) for a in range(40, 330, 25)]] + [(0.62, 0.0)]
    prof = [(p[0], p[1]) for p in prof]
    def board(z0, z1, mat, s=1.0):
        return prism("bl_board", [(x * s, y * s) for x, y in prof], z0, z1, mat, axis='Y')
    b1 = board(0.0, 0.03, M["oakw"]); b2 = board(0.0, 0.03, M["oakw"]); lea = board(0.0, 0.14, M["leather"], 0.9)
    xf([b1], (0, 0, 0.46), (pi / 2, 0, 0)); xf([b2], (0, 0, 0.62), (pi / 2, 0, 0)); xf([lea], (0.02, 0, 0.485), (pi / 2, 0, 0))
    P = [b1, b2, lea]
    P.append(leg("bl_nozzle", (0.49, 0, 0.555), (0.82, 0, 0.555), 0.03, M["iron"]))
    for z in (0.475, 0.655): P.append(box("bl_handle", -0.62, -0.20, -0.025, 0.025, z - 0.012, z + 0.012, M["oakw"], 0.004))
    for x in (-0.15, 0.45):
        for y in (-0.2, 0.2): P.append(box("bl_frleg", x - 0.03, x + 0.03, y - 0.03, y + 0.03, 0.0, 0.47, M["oakw"], 0.004))
        P.append(box("bl_frbar", x - 0.035, x + 0.035, -0.24, 0.24, 0.40, 0.465, M["oakw"], 0.004))
    return finish("forge-bellows", P)

def quench(M):
    O = M["oakw"]; I = M["iron"]
    P = [box("qt_skid", -0.5, -0.4, -0.27, 0.27, 0.0, 0.06, O), box("qt_skid2", 0.4, 0.5, -0.27, 0.27, 0.0, 0.06, O),
         box("qt_floor", -0.6, 0.6, -0.24, 0.24, 0.058, 0.10, O, 0.004),
         box("qt_wf", -0.6, 0.6, -0.24, -0.2, 0.099, 0.52, O, 0.004), box("qt_wb", -0.6, 0.6, 0.2, 0.24, 0.099, 0.52, O, 0.004),
         box("qt_wl", -0.6, -0.56, -0.199, 0.199, 0.099, 0.52, O, 0.004), box("qt_wr", 0.56, 0.6, -0.199, 0.199, 0.099, 0.52, O, 0.004),
         box("qt_water", -0.565, 0.565, -0.205, 0.205, 0.095, 0.44, M["water"])]
    for x in (-0.6, 0.6):
        for y in (-0.24, 0.24): P.append(box("qt_strap", x - 0.025, x + 0.025, y - 0.025, y + 0.025, 0.12, 0.50, I))
    return finish("quench-trough", P)

def workbench(M):
    O = M["oakw"]; P = [box("wb_top", -0.9, 0.9, -0.3, 0.375, 0.79, 0.85, O, 0.008), box("wb_topf", -0.9, 0.9, -0.375, -0.302, 0.77, 0.85, O, 0.008)]
    for x in (-0.75, 0.75):
        for y in (-0.28, 0.28): P.append(box("wb_leg", x - 0.045, x + 0.045, y - 0.045, y + 0.045, 0.012, 0.805, O, 0.006))
        P.append(box("wb_foot", x - 0.05, x + 0.05, -0.33, 0.33, 0.0, 0.06, O, 0.005))
    P.append(box("wb_shelf", -0.72, 0.72, -0.25, 0.25, 0.14, 0.17, M["pine"], 0.004))
    P.append(box("wb_chop", -0.84, -0.60, -0.43, -0.38, 0.52, 0.84, O, 0.006))
    P.append(leg("wb_screw", (-0.72, -0.52, 0.72), (-0.72, -0.30, 0.72), 0.022, O))
    P.append(leg("wb_handle", (-0.84, -0.50, 0.72), (-0.60, -0.50, 0.72), 0.012, O))
    P.append(box("wb_mallet", 0.30, 0.42, -0.05, 0.03, 0.846, 0.92, O, 0.006)); P.append(leg("wb_mhandle", (0.36, 0.03, 0.88), (0.38, 0.30, 0.875), 0.014, O))
    P.append(box("wb_plane", -0.25, 0.0, 0.10, 0.17, 0.846, 0.91, O, 0.006)); P.append(box("wb_iron", -0.16, -0.12, 0.115, 0.155, 0.9, 0.94, M["iron"]))
    return finish("carpenter-workbench", P)

def sawhorse(M):
    O = M["oakw"]; P = [box("sh_beam", -0.55, 0.55, -0.055, 0.055, 0.58, 0.68, O, 0.006)]
    for x in (-0.42, 0.42):
        for sy in (-1, 1): P.append(leg("sh_leg", (x * 1.1, sy * 0.27, 0.0), (x, sy * 0.03, 0.62), 0.028, O, 6))
        P.append(box("sh_brace", x * 1.05 - 0.015, x * 1.05 + 0.015, -0.19, 0.19, 0.22, 0.28, O))
    return finish("wooden-sawhorse", P)

def plank_stack(M):
    P = []; z = 0.0
    for L in range(4):
        for bx in (-0.85, 0, 0.85): P.append(box("ps_batten", bx - 0.035, bx + 0.035, -0.62, 0.62, z, z + 0.05, M["oakw"]))
        for k in range(6):
            y = -0.55 + k * 0.195 + random.uniform(-0.01, 0.01); dx = random.uniform(-0.04, 0.04)
            P.append(box("ps_plank", -1.05 + dx, 1.05 + dx, y, y + 0.18, z + 0.047, z + 0.087, M["pine"], 0.004))
        z += 0.084
    return finish("plank-stack-lumber", P)

def wheel(M, r, w, spokes=8, loc=(0, 0, 0)):
    P = [torus("wh_felloe", r - 0.03, 0.035, M["oakw"], rot=(pi / 2, 0, 0), segs=24, rsegs=6, sy=1.0),
         torus("wh_tire", r - 0.004, 0.012, M["iron"], rot=(pi / 2, 0, 0), segs=24, rsegs=6),
         disc("wh_hub", 0.06, -w / 2, w / 2, M["oakw"], segs=12, rot=(pi / 2, 0, 0))]
    for k in range(spokes):
        a = 2 * pi * k / spokes
        P.append(leg("wh_spoke", (0.05 * cos(a), 0, 0.05 * sin(a)), ((r - 0.05) * cos(a), 0, (r - 0.05) * sin(a)), 0.015, M["oakw"], 6))
    return xf(P, loc)

def wheelbarrow(M):
    O = M["oakw"]; P = []
    P.append(box("wbw_floor", -0.30, 0.30, -0.25, 0.25, 0.40, 0.43, M["pine"]))
    for sy in (-1, 1): P.append(cbox("wbw_side", 0.66, 0.025, 0.24, M["pine"], loc=(0, sy * 0.29, 0.54), rot=(sy * 0.3, 0, 0)))
    P.append(cbox("wbw_front", 0.025, 0.62, 0.26, M["pine"], loc=(0.36, 0, 0.54), rot=(0, 0.45, 0)))
    P.append(cbox("wbw_back", 0.025, 0.55, 0.2, M["pine"], loc=(-0.32, 0, 0.52), rot=(0, -0.2, 0)))
    for sy in (-1, 1):
        P.append(tube("wbw_handle", [(-0.82, sy * 0.27, 0.48), (-0.3, sy * 0.21, 0.405), (0.45, sy * 0.06, 0.22)], [0.022, 0.026, 0.024], O, 6))
        P.append(box("wbw_leg", -0.29, -0.25, sy * 0.22 - 0.02, sy * 0.22 + 0.02, -0.008, 0.42, O))
    P += wheel(M, 0.21, 0.07, 8, (0.50, 0, 0.21))
    P.append(leg("wbw_axle", (0.5, -0.07, 0.21), (0.5, 0.07, 0.21), 0.012, M["iron"]))
    return finish("wooden-wheelbarrow", P)

def handcart(M):
    O = M["oakw"]; P = [box("hc_bed", -0.62, 0.55, -0.40, 0.40, 0.50, 0.545, M["pine"], 0.004)]
    for sy in (-1, 1):
        P.append(box("hc_rail", -0.62, 0.55, sy * 0.40 - 0.03 * (sy > 0), sy * 0.40 + 0.03 * (sy < 0) if sy < 0 else sy * 0.40 + 0.0001, 0.544, 0.72, O, 0.004) if False else
                 box("hc_rail", -0.62, 0.55, (0.37 if sy > 0 else -0.43), (0.43 if sy > 0 else -0.37), 0.54, 0.74, O, 0.004))
        P.append(box("hc_shaft", 0.50, 1.13, sy * 0.33 - 0.03, sy * 0.33 + 0.03, 0.47, 0.53, O, 0.004))
        P += wheel(M, 0.42, 0.08, 10, (-0.05, sy * 0.50, 0.42))
    P.append(leg("hc_grip", (1.10, -0.372, 0.50), (1.10, 0.372, 0.50), 0.02, O))
    P.append(leg("hc_axle", (-0.05, -0.56, 0.42), (-0.05, 0.56, 0.42), 0.02, M["iron"]))
    P.append(box("hc_back", -0.65, -0.61, -0.385, 0.385, 0.535, 0.735, O, 0.004))
    for sy in (-1, 1): P.append(box("hc_prop", -0.58, -0.54, sy * 0.3 - 0.02, sy * 0.3 + 0.02, -0.008, 0.52, O))
    return finish("two-wheel-handcart", P)

def hay_round(M):
    h = lathe("hr_bale", [(0.0, -0.45), (0.40, -0.45), (0.45, -0.40), (0.45, 0.40), (0.40, 0.45), (0.0, 0.45)], M["straw"], segs=18)
    jitter(h, 0.02, 5.0, keep_floor=False)
    P = [h] + [torus("hr_twine", 0.452, 0.008, M["rope"], loc=(0, 0, z), segs=24) for z in (-0.2, 0.2)]
    xf(P, (0, 0, 0.45), (pi / 2, 0, 0))
    return finish("hay-bale-round", P)

def hay_stack(M):
    P = []
    for i, (loc, rz) in enumerate((((0, 0, 0), 0.0), ((0.05, 0.03, 0.375), 0.25))):
        b = box("hb", -0.45, 0.45, -0.23, 0.23, 0.0, 0.38, M["straw"], 0.03); bpy.context.view_layer.update()
        bpy.ops.object.select_all(action='DESELECT'); b.select_set(True); bpy.context.view_layer.objects.active = b; bpy.ops.object.convert(target='MESH')
        jitter(b, 0.012, 7.0)
        Q = [b] + [box("hb_twine", x - 0.012, x + 0.012, -0.236, 0.236, -0.003 if i else 0.004, 0.386, M["rope"]) for x in (-0.22, 0.22)]
        P += xf(Q, loc, (0, 0, rz))
    return finish("hay-bale-stacked", P)

def fence(M):
    O = M["timber"] if "timber" in M else M["oakw"]; P = []
    for x in (-0.94, 0.94):
        P.append(box("fn_post", x - 0.06, x + 0.06, -0.06, 0.06, 0.0, 0.98, O, 0.006))
        P.append(frustum("fn_cap", (x - 0.06, x + 0.06, -0.06, 0.06), (x - 0.02, x + 0.02, -0.02, 0.02), 0.979, 1.05, O))
    for z, dz in ((0.32, 0.02), (0.60, -0.015), (0.86, 0.01)):
        P.append(cbox("fn_rail", 2.0, 0.07, 0.09, M["pine"], loc=(0, -0.085, z), rot=(0, dz, 0), bevel=0.006))
    return finish("wood-fence-section", P)

def gate(M):
    O = M["oakw"]; P = [box("gt_post", -0.65, -0.53, -0.06, 0.06, 0.0, 1.05, O, 0.006)]
    for x in (-0.48, 0.60): P.append(box("gt_stile", x - 0.04, x + 0.04, -0.03, 0.03, 0.05, 1.0, M["pine"], 0.004))
    for z in (0.12, 0.52, 0.92): P.append(box("gt_rail", -0.46, 0.58, -0.025, 0.025, z - 0.04, z + 0.04, M["pine"], 0.004))
    L = math.hypot(1.0, 0.76); P.append(cbox("gt_brace", L - 0.02, 0.04, 0.07, M["pine"], loc=(0.06, -0.04, 0.52), rot=(0, -math.atan2(0.76, 1.0), 0)))
    for z in (0.12, 0.92):
        P.append(box("gt_hinge", -0.60, -0.15, -0.040, -0.022, z - 0.025, z + 0.025, M["iron"]))
    P.append(box("gt_latch", 0.52, 0.70, -0.040, -0.022, 0.64, 0.68, M["iron"]))
    return finish("wood-fence-gate", P)

def stone_wall(M):
    P = []; z = 0.0; random.seed(31)
    for c in range(5):
        hc = random.uniform(0.19, 0.22); x = -1.1; th = 0.56 - c * 0.04
        while x < 1.08:
            L = min(random.uniform(0.28, 0.5), 1.1 - x)
            if L < 0.12: break
            P.append(cbox("sw_stone", L - 0.02, th + random.uniform(-0.03, 0.03), hc + 0.005, M["rock"], loc=(x + L / 2, random.uniform(-0.02, 0.02), z + hc / 2 + 0.002 * c), rot=(random.uniform(-0.04, 0.04), random.uniform(-0.05, 0.05), random.uniform(-0.05, 0.05)), bevel=0.03))
            x += L
        z += hc - 0.012
    x = -1.1
    while x < 1.0:
        L = random.uniform(0.25, 0.4); L = min(L, 1.1 - x)
        P.append(cbox("sw_cap", L - 0.03, 0.34, 0.10, M["rock"], loc=(x + L / 2, 0, z + 0.04), rot=(random.uniform(-0.15, 0.15), 0.3 * random.uniform(-1, 1), 0), bevel=0.02))
        x += L
    return finish("stone-wall-low-segment", P)

def pier_post(M):
    P = [lathe("pp_pile", [(0.0, 0.0), (0.16, 0.0), (0.155, 0.6), (0.145, 1.12), (0.10, 1.19), (0.0, 1.2)], M["bark"], segs=14),
         torus("pp_band", 0.15, 0.012, M["iron"], loc=(0, 0, 1.02), segs=16)]
    for k in range(3): P.append(torus("pp_coil", 0.172, 0.024, M["rope"], loc=(0, 0, 0.56 + k * 0.045), segs=18))
    P.append(tube("pp_tail", [(0.172, 0, 0.56), (0.30, -0.05, 0.35), (0.34, -0.1, 0.05), (0.50, -0.2, 0.025)], [0.024] * 4, M["rope"], 8))
    return finish("pier-dock-post", P)

def fishing_net(M):
    r = lathe("fn_roll", [(0.0, -0.5), (0.17, -0.5), (0.20, -0.45), (0.21, 0.0), (0.20, 0.45), (0.17, 0.5), (0.0, 0.5)], M["net"], segs=14)
    jitter(r, 0.012, 6.0, keep_floor=False)
    P = [r] + [torus("fn_tie", 0.21, 0.012, M["rope"], loc=(0, 0, z), segs=16) for z in (-0.3, 0.3)]
    for k in range(6):
        P.append(disc("fn_float", 0.04, 0.0, 0.07, M["cork"], segs=10, loc=(-0.2 + (k % 2) * 0.03 - 0.02, 0.0, -0.45 + k * 0.18), rot=(0, 0, 0)))
    xf(P, (0, 0, 0.215), (0, pi / 2, 0))
    P.append(blob("fn_fold", (0.56, 0.05, 0.04), (0.14, 0.2, 0.05), M["net"], 0.2, 1, zmin=0.0))
    return finish("rolled-fishing-net", P)

def crate_large(M): return finish("crate-large-closed", crate(M, 0.9, 0.9, 0.8))
def crate_open(M):
    P = crate(M, 0.7, 0.6, 0.5, "open") + [blob("co_straw", (0, 0, 0.11), (0.30, 0.24, 0.09), M["straw"], 0.12, 2, zmin=0.02)]
    lid = [box("co_lid", -0.33, 0.33, -0.02, 0.0, 0.0, 0.6, M["pine"], 0.004), box("co_lidb", -0.33, 0.33, -0.045, -0.019, 0.25, 0.32, M["oakw"])]
    P += xf(lid, (0.0, -0.36, 0.0), (-0.22, 0, 0))
    return finish("crate-medium-open", P)
def crate_long(M): return finish("crate-narrow-long", crate(M, 1.4, 0.45, 0.4))
def crate_produce(M):
    P = crate(M, 0.6, 0.45, 0.35, "slats")
    pos = [(x, y, 0.078) for x in (-0.1425, -0.0475, 0.0475, 0.1425) for y in (-0.095, 0.0, 0.095)] + [(x, y, 0.14) for x in (-0.095, 0.0, 0.095) for y in (-0.0475, 0.0475)]
    for k, (x, y, z) in enumerate(pos):
        m = M["apple"] if k % 2 else M["turnip"]
        P.append(blob("cp_prod", (x, y, z), (0.05, 0.05, 0.047), m, 0.025, 2))
    return finish("crate-slatted-produce", P)
def crate_stack(M):
    return finish("crate-stack-pair", crate(M, 0.75, 0.75, 0.7) + xf(crate(M, 0.6, 0.6, 0.55), (0.03, -0.02, 0.695), (0, 0, 0.26)))

def barrel_tall(M): return finish("barrel-tall-closed", barrel(M, 1.0, 0.31, 0.37) + [disc("bt_bung", 0.03, 0.98, 1.0, M["oakw"], segs=8, loc=(0.12, 0, 0))])
def barrel_open(M): return finish("barrel-open-empty", barrel(M, 0.85, 0.27, 0.32, open_top=True))
def barrel_tub(M): return finish("barrel-half-tub", barrel(M, 0.42, 0.36, 0.39, open_top=True, hoops=(0.15, 0.85), segs=18, water=True))
def barrel_three(M):
    P = barrel(M, 0.85, 0.27, 0.32) + xf(barrel(M, 0.85, 0.27, 0.32), (0.63, 0.05, 0.0015)) + xf(barrel(M, 0.6, 0.22, 0.26), (0.29, -0.467, 0.003))
    return finish("barrel-cluster-three", P)
def barrel_broken(M):
    P = [disc("bb_floor", 0.29, 0.0, 0.04, M["staves"], segs=16)]; n = 16; r = 0.30
    for k in range(n):
        a = 2 * pi * k / n; h = random.uniform(0.2, 0.75) if k % 3 else random.uniform(0.6, 0.8)
        if k in (3, 4): continue
        P.append(cbox("bb_stave", 0.028, 2 * pi * r / n * 0.94, h, M["staves"], loc=(r * cos(a), r * sin(a), h / 2 + 0.002 + 0.002 * (k % 4)), rot=(0, 0, a)))
    P.append(torus("bb_hoop", 0.32, 0.011, M["iron"], loc=(0, 0, 0.12), segs=20))
    P.append(torus("bb_hoop_fallen", 0.33, 0.011, M["iron"], loc=(0.75, 0.1, 0.012), rot=(0, 0.0, 0), segs=20))
    for k in range(3): P.append(cbox("bb_loose", 0.6, 0.11, 0.028, M["staves"], loc=(0.35 + k * 0.12, -0.45 + k * 0.08, 0.014 + 0.02 * k), rot=(0, 0.0 + k * 0.03, 0.4 + k * 0.5)))
    return finish("barrel-broken-staves", P)

def sack_single(M): return finish("sack-single-upright", sack(M, 0.23, 0.72))
def sack_pair(M): return finish("sack-leaning-pair", sack(M, 0.22, 0.70) + sack(M, 0.21, 0.66, "sk2", rot=(0.0, -0.35, 0), loc=(0.40, 0.04, 0.03)))
def sack_flat(M):
    P = []
    for k in range(3):
        s = sack(M, 0.25, 0.8, "sf%d" % k, rot=(0, pi / 2, 0.2 * k - 0.2))
        for o in s: o.scale = (1, 1, 1)
        bpy.context.view_layer.update()
        for o in s:
            o.matrix_world = Matrix.Translation((0, k * 0.0, 0.12 + k * 0.17)) @ Matrix.Diagonal((1, 1, 0.45, 1)) @ o.matrix_world
        P += s
    return finish("sack-flat-pile", P)
def sack_open(M):
    P = sack(M, 0.24, 0.62, open_top=True)
    for k in range(5): P.append(blob("so_spill", (0.28 + random.uniform(-0.04, 0.1), -0.14 + random.uniform(-0.08, 0.08), 0.0), (0.07, 0.06, 0.025), M["grain"], 0.15, 1, zmin=0.0013 * k))
    return finish("sack-open-grain", P)

def stool_low(M):
    P = [disc("sl_seat", 0.16, 0.27, 0.30, M["oakw"], segs=14)]
    for k in range(3):
        a = 2 * pi * k / 3 + pi / 2
        P.append(leg("sl_leg", (0.15 * cos(a), 0.15 * sin(a), 0.0), (0.10 * cos(a), 0.10 * sin(a), 0.28), 0.02, M["oakw"]))
    return finish("stool-three-leg-low", P)
def stool_sq(M): return finish("stool-four-leg-square", seat(M, 0.36, 0.36, 0.46))
def stool_bar(M):
    P = seat(M, 0.36, 0.36, 0.76, round_seat=True, splay=0.06) + [torus("sb_ring", 0.17, 0.012, M["iron"], loc=(0, 0, 0.27), segs=16)]
    return finish("stool-bar-tall", P)
def chair_simple(M): return finish("chair-tavern-simple", seat(M, 0.44, 0.42, 0.46, back=(0.95, "slat")))
def chair_spindle(M): return finish("chair-tavern-spindle", seat(M, 0.46, 0.43, 0.46, back=(1.0, "spindle")))
def chair_arm(M): return finish("chair-armchair-rustic", seat(M, 0.60, 0.52, 0.44, back=(1.0, "slat"), arms=True))
def bench_hearth(M):
    O = M["oakw"]; P = [box("bh_seat", -0.45, 0.45, -0.16, 0.16, 0.36, 0.41, O, 0.006)]
    for x in (-0.36, 0.36): P.append(prism("bh_end", [(-0.15, 0.0), (0.15, 0.0), (0.12, 0.361), (-0.12, 0.361)], x - 0.025, x + 0.025, O, axis='X'))
    P.append(box("bh_str", -0.34, 0.34, -0.025, 0.025, 0.12, 0.18, O))
    return finish("bench-short-hearth", P)

def lantern_post(M):
    O = M["oakw"]; P = [box("lp_post", -0.06, 0.06, -0.06, 0.06, 0.012, 2.02, O, 0.006), frustum("lp_cap", (-0.07, 0.07, -0.07, 0.07), (-0.01, 0.01, -0.01, 0.01), 2.019, 2.1, M["iron"])]
    for rz in (0, pi / 2): P.append(cbox("lp_foot", 0.75, 0.10, 0.08, O, loc=(0, 0, 0.04), rot=(0, 0, rz + 0.0)) if rz == 0 else cbox("lp_foot2", 0.10, 0.75, 0.07, O, loc=(0, 0, 0.037)))
    for k in range(4):
        a = k * pi / 2 + pi / 4
        P.append(leg("lp_strut", (0.25 * cos(a), 0.25 * sin(a), 0.05), (0.06 * cos(a), 0.06 * sin(a), 0.38), 0.022, O, 6))
    P.append(tube("lp_arm", [(0.05, 0, 1.92), (0.45, 0, 1.92), (0.47, 0, 1.85)], [0.014] * 3, M["iron"], 6))
    P.append(leg("lp_brace", (0.05, 0, 1.65), (0.32, 0, 1.915), 0.01, M["iron"], 6))
    P += xf(lantern(M, 0.2, 0.36), (0.47, 0, 1.47))
    return finish("lantern-post-standing", P)
def lantern_table(M):
    return finish("lantern-table-iron", lantern(M, 0.16, 0.30, ring=True))
def lantern_hang(M):
    h = 0.38; n = 5; z0 = h * 0.88 + 0.054; ztop = z0 + 0.022 + (n - 1) * 0.036 + 0.022
    P = lantern(M, 0.2, h) + chain(M, z0, n, phase=1) + [torus("lh_hook", 0.035, 0.008, M["iron"], loc=(0, 0, ztop - 0.008 + 0.035), rot=(pi / 2, 0, 0), segs=12)]
    return finish("lantern-hanging-chain", P)
def lantern_wall(M):
    I = M["iron"]; P = [box("lw_plate", -0.06, 0.06, 0.22, 0.24, 0.30, 0.62, I, 0.004)]
    P.append(tube("lw_arm", [(0, 0.232, 0.55), (0, -0.02, 0.55), (0, -0.04, 0.52)], [0.012] * 3, I, 6))
    P.append(leg("lw_brace", (0, 0.232, 0.36), (0, 0.06, 0.545), 0.009, I, 6))
    P += xf(lantern(M, 0.16, 0.30), (0, -0.04, 0.188))
    return finish("lantern-wall-bracket", P)
def candelabra(M):
    I = M["iron"]; P = [leg("cb_stem", (0, 0, 0.1), (0, 0, 1.415), 0.016, I)]
    for k in range(3):
        a = 2 * pi * k / 3; P.append(tube("cb_foot", [(0.008 * cos(a), 0.008 * sin(a), 0.16 + 0.011 * k), (0.16 * cos(a), 0.16 * sin(a), 0.04), (0.22 * cos(a), 0.22 * sin(a), 0.0)], [0.012, 0.012, 0.014], I, 6))
    for x in (-0.2, 0.0, 0.2):
        if x: P.append(tube("cb_arm", [(x * 0.04, 0, 1.25), (x * 0.8, 0, 1.27), (x, 0, 1.36)], [0.01] * 3, I, 6))
        zc = 1.36 if x else 1.40
        P.append(lathe("cb_cup", [(0.0, zc), (0.035, zc), (0.04, zc + 0.03), (0.03, zc + 0.032), (0.0, zc + 0.01)], I, segs=12, loc=(x, 0, 0)))
        P += candle(M, 0.02, 0.14, (x, 0, zc + 0.012))
    return finish("candelabra-iron-standing", P)
def candles(M):
    P = [lathe("tc_dish", [(0.0, 0.0), (0.12, 0.0), (0.15, 0.025), (0.143, 0.028), (0.11, 0.01), (0.0, 0.01)], M["pewter"], segs=18)]
    for (x, y, r, h) in ((0, 0, 0.032, 0.18), (0.06, 0.04, 0.027, 0.12), (-0.06, 0.03, 0.028, 0.09), (0.03, -0.06, 0.025, 0.14), (-0.04, -0.05, 0.024, 0.07)):
        P += candle(M, r, h, (x, y, 0.009))
    return finish("tallow-candle-cluster", P)

CATS = {
 "Tavern & Kitchen": [("table-round-tavern", table_round), ("table-square-tavern", table_square), ("table-long-feast", table_long), ("table-broken-tavern", table_broken),
   ("tankard-cluster", tankard_cluster), ("wooden-plates-stack", plates), ("earthenware-bowls-set", bowls), ("tavern-bottles-cluster", bottles),
   ("wine-cask-horizontal", wine_cask), ("ale-keg-small", ale_keg), ("iron-cauldron", cauldron), ("cooking-pot-copper", pot),
   ("hearth-tools-rack", hearth_tools), ("woven-rug-rectangular", rug_rect), ("woven-rug-runner", rug_runner)],
 "Market & Craft": [("market-stall-awning-01", stall_01), ("market-stall-awning-02", stall_02), ("blacksmith-anvil", anvil), ("stone-forge-hearth", forge),
   ("forge-bellows", bellows), ("quench-trough", quench), ("carpenter-workbench", workbench), ("wooden-sawhorse", sawhorse), ("plank-stack-lumber", plank_stack),
   ("wooden-wheelbarrow", wheelbarrow), ("two-wheel-handcart", handcart), ("hay-bale-round", hay_round), ("hay-bale-stacked", hay_stack),
   ("wood-fence-section", fence), ("wood-fence-gate", gate), ("stone-wall-low-segment", stone_wall), ("pier-dock-post", pier_post), ("rolled-fishing-net", fishing_net)],
 "Storage, Seating & Lighting": [("crate-large-closed", crate_large), ("crate-medium-open", crate_open), ("crate-narrow-long", crate_long), ("crate-slatted-produce", crate_produce),
   ("crate-stack-pair", crate_stack), ("barrel-tall-closed", barrel_tall), ("barrel-open-empty", barrel_open), ("barrel-half-tub", barrel_tub),
   ("barrel-cluster-three", barrel_three), ("barrel-broken-staves", barrel_broken), ("sack-single-upright", sack_single), ("sack-leaning-pair", sack_pair),
   ("sack-flat-pile", sack_flat), ("sack-open-grain", sack_open), ("stool-three-leg-low", stool_low), ("stool-four-leg-square", stool_sq), ("stool-bar-tall", stool_bar),
   ("chair-tavern-simple", chair_simple), ("chair-tavern-spindle", chair_spindle), ("chair-armchair-rustic", chair_arm), ("bench-short-hearth", bench_hearth),
   ("lantern-post-standing", lantern_post), ("lantern-table-iron", lantern_table), ("lantern-hanging-chain", lantern_hang), ("lantern-wall-bracket", lantern_wall),
   ("candelabra-iron-standing", candelabra), ("tallow-candle-cluster", candles)]}

SHEETS = [
 ("sheet-1-tavern-and-kitchen.png", [["tankard-cluster", "wooden-plates-stack", "earthenware-bowls-set", "tavern-bottles-cluster", "cooking-pot-copper", "ale-keg-small"],
   ["woven-rug-rectangular", "iron-cauldron", "hearth-tools-rack", "woven-rug-runner"], ["wine-cask-horizontal", "table-broken-tavern", "table-round-tavern", "table-square-tavern", "table-long-feast"]]),
 ("sheet-2-market-and-craft.png", [["rolled-fishing-net", "plank-stack-lumber", "quench-trough", "wooden-wheelbarrow", "forge-bellows", "wooden-sawhorse"],
   ["blacksmith-anvil", "hay-bale-round", "hay-bale-stacked", "two-wheel-handcart", "carpenter-workbench", "pier-dock-post"],
   ["wood-fence-section", "wood-fence-gate", "stone-wall-low-segment", "stone-forge-hearth"], ["market-stall-awning-01", "market-stall-awning-02"]]),
 ("sheet-3-storage-seating-and-lights.png", [["tallow-candle-cluster", "lantern-table-iron", "sack-flat-pile", "crate-slatted-produce", "barrel-half-tub", "stool-three-leg-low", "sack-open-grain", "crate-narrow-long"],
   ["sack-single-upright", "sack-leaning-pair", "crate-medium-open", "barrel-broken-staves", "stool-four-leg-square", "bench-short-hearth", "barrel-open-empty", "crate-large-closed"],
   ["barrel-tall-closed", "barrel-cluster-three", "crate-stack-pair", "stool-bar-tall", "chair-tavern-simple", "chair-tavern-spindle", "chair-armchair-rustic"],
   ["lantern-hanging-chain", "lantern-wall-bracket", "candelabra-iron-standing", "lantern-post-standing"]]),
 ("sheet-4-closeup-detail.png", [["tankard-cluster", "tavern-bottles-cluster", "wooden-plates-stack", "earthenware-bowls-set", "tallow-candle-cluster", "lantern-table-iron"],
   ["crate-large-closed", "barrel-tall-closed", "crate-slatted-produce"], ["blacksmith-anvil", "stone-forge-hearth", "market-stall-awning-01"]])]
ELEV = [28, 30, 30, 24]; AZIM = [10, 10, 10, 8]; LENS = [32, 40, 36, 28]

def layout_sheet(P, rows, coll, disp, M, y_off, elev, tag):
    out = []; y = y_off; prev_h = 0; prev_d = 0
    for ri, row in enumerate(rows):
        ds = [bounds(P[n])[1][1] - bounds(P[n])[0][1] for n in row]; hs = [bounds(P[n])[1][2] for n in row]
        d = max(ds); h = max(hs)
        if ri: y += prev_d / 2 + d / 2 + max(0.55, prev_h / math.tan(radians(elev)) * 0.75)
        ws = [bounds(P[n])[1][0] - bounds(P[n])[0][0] for n in row]
        gap = 0.45 if max(hs) < 0.5 else 0.6
        total = sum(ws) + gap * (len(row) - 1); x = -total / 2
        for n, w in zip(row, ws):
            z = 0.0; yy = y
            if n == "lantern-hanging-chain":
                ph = 2.3; z = ph - 0.06 - bounds(P[n])[1][2]
                box("Disp_gpost" + tag, x + w / 2 - 0.05, x + w / 2 + 0.05, y + 0.25, y + 0.35, 0.0, ph, M["display"], coll=disp)
                box("Disp_garm" + tag, x + w / 2 - 0.035, x + w / 2 + 0.035, y - 0.04, y + 0.35, ph - 0.07, ph, M["display"], coll=disp)
                box("Disp_gfoot" + tag, x + w / 2 - 0.2, x + w / 2 + 0.2, y + 0.1, y + 0.5, 0.0, 0.04, M["display"], coll=disp)
            elif n == "lantern-wall-bracket":
                z = 1.0; bmx = bounds(P[n])[1][1]
                box("Disp_wall" + tag, x + w / 2 - 0.3, x + w / 2 + 0.3, y + bmx, y + bmx + 0.12, 0.0, 1.85, M["display"], coll=disp)
            inst = instance(P[n], coll, (x + w / 2, yy, z), name=n + "__" + tag); out.append(inst)
            x += w + gap
        prev_h, prev_d = h, d
    bpy.context.view_layer.update()
    pts = world_points(out); mnx = min(p.x for p in pts)
    fig = scale_figure(M, "ScaleFigure_1p8m_" + tag, (mnx - 0.7, y, 0), disp)
    return out, fig

def fit_cam(name, objs, elev, azim, lens, margin=0.035):
    sc = bpy.context.scene; cd = bpy.data.cameras.new(name); cd.lens = lens; cd.clip_end = 3000; cd.sensor_fit = 'HORIZONTAL'
    cam = link(bpy.data.objects.new(name, cd)); sc.camera = cam
    pts = world_points(objs)
    c = Vector(((max(p.x for p in pts) + min(p.x for p in pts)) / 2, (max(p.y for p in pts) + min(p.y for p in pts)) / 2, (max(p.z for p in pts)) * 0.35))
    rot = Euler((radians(90 - elev), 0, radians(azim))); back = rot.to_matrix().col[2]; cam.rotation_euler = rot
    def proj(d):
        cam.location = c + back * d; bpy.context.view_layer.update()
        q = [world_to_camera_view(sc, cam, p) for p in pts]
        return min(v.x for v in q), max(v.x for v in q), min(v.y for v in q), max(v.y for v in q)
    for it in range(3):
        lo, hi = 0.5, 400.0
        for _ in range(40):
            mid = (lo + hi) / 2; a = proj(mid)
            if a[0] >= margin and a[1] <= 1 - margin and a[2] >= margin and a[3] <= 1 - margin: hi = mid
            else: lo = mid
        a = proj(hi)
        cd.shift_x += ((a[0] + a[1]) / 2 - 0.5); cd.shift_y += ((a[2] + a[3]) / 2 - 0.5) * 9 / 16
    proj(hi); return cam

def lights(sc, M):
    w = bpy.data.worlds.new("World"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.20, 0.195, 0.19, 1); bg.inputs[1].default_value = 0.55
    fl = bpy.data.meshes.new("Backdrop"); bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=400)
    bmesh.ops.translate(bm, verts=bm.verts[:], vec=(0, -60, -0.002)); bm.to_mesh(fl); bm.free()
    link(bpy.data.objects.new("Backdrop_MidGrey", fl)); fl.materials.append(M["floor"])
    for name, e, d, col, ang in (("Key_Sun", 4.0, (-0.5, -1.0, 1.3), (1.0, 0.95, 0.88), 3.0), ("Fill_Sun", 1.1, (1.0, -0.4, 0.6), (1.0, 0.97, 0.92), 12.0), ("Rim_Sun", 1.0, (0.4, 1.0, 0.8), (1.0, 0.96, 0.90), 6.0)):
        ld = bpy.data.lights.new(name, 'SUN'); ld.energy = e; ld.color = col; ld.angle = radians(ang)
        o = link(bpy.data.objects.new(name, ld)); o.rotation_euler = Vector(d).to_track_quat('Z', 'Y').to_euler()

def bake_named(ob, stem, tex_dir):
    paths = kitlib.bake_piece(ob, tex_dir, size=TEX_SIZE, metal=0.0, rough=0.8)
    out = []
    for p, suf in zip(paths, ("_color.png", "_normal.png")):
        np_ = os.path.join(tex_dir, stem + suf)
        if os.path.exists(np_): os.remove(np_)
        os.rename(p, np_)
        img = [i for i in bpy.data.images if i.filepath_raw == p][0]; img.filepath_raw = np_; img.filepath = np_; img.name = stem + suf[:-4]
        out.append(np_)
    return out

def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    DO_RENDER, DO_EXPORT, QUICK = "--render" in argv, "--export" in argv, "--quick" in argv
    ONLY = [int(a.split("=")[1]) for a in argv if a.startswith("--only=")]
    EXP, REN, TEX = os.path.join(ROOT, "exports"), os.path.join(ROOT, "renders"), os.path.join(ROOT, "exports", "textures")
    sc = reset(); M = pack_materials(build_materials())
    kc = bpy.data.collections.new("Kit_Pieces_AtOrigin"); sc.collection.children.link(kc)
    P = {}; cat_of = {}
    for ci, (cat, items) in enumerate(CATS.items()):
        for k, (stem, fn) in enumerate(items):
            random.seed(1000 * ci + k)
            p = fn(M); assert p.name == stem, (p.name, stem); P[stem] = p; cat_of[stem] = cat
            for c in p.users_collection: c.objects.unlink(p)
            kc.objects.link(p)
    rep = {"kit": KIT, "blender": bpy.app.version_string, "pieces": {}}
    for n, p in P.items():
        mn, mx = bounds(p)
        rep["pieces"][n] = {"category": cat_of[n], "blender_verts": len(p.data.vertices), "tris": tris(p), "degenerate_tris": degenerate_count(p),
                            "flip": flipped_report(p), "overlap": mesh_overlap(p), "bbox_min": [round(x, 3) for x in mn], "bbox_max": [round(x, 3) for x in mx],
                            "size_m": [round(mx[i] - mn[i], 3) for i in range(3)]}
    for n_, v_ in rep["pieces"].items():
        o_ = v_["overlap"]
        if o_["coplanar_same_facing"] or o_["floating_gt5mm"] or o_["detached_small"]: print("QA_ISSUE", n_, json.dumps(o_))
    print("STATS_JSON", json.dumps({n: (v["blender_verts"], v["tris"], v["degenerate_tris"], v["flip"]["inverted_islands"], v["flip"]["inconsistent_edges"], v["overlap"], v["size_m"]) for n, v in rep["pieces"].items()}))
    lights(sc, M)
    sheets = []
    for si, (fn, rows) in enumerate(SHEETS):
        coll = bpy.data.collections.new("Sheet%d" % (si + 1)); sc.collection.children.link(coll)
        disp = bpy.data.collections.new("Sheet%d_Display" % (si + 1)); sc.collection.children.link(disp)
        inst, fig = layout_sheet(P, rows, coll, disp, M, -40.0 * si, ELEV[si], "s%d" % (si + 1))
        sheets.append((fn, coll, disp, inst))
    allc = [kc] + [s[1] for s in sheets] + [s[2] for s in sheets]
    render_setup(sc, 16 if QUICK else 48)
    if QUICK: sc.render.resolution_percentage = 50
    if DO_EXPORT:
        for c in allc: c.hide_render = c is not kc
        rep["textures"] = {}
        for n, p in P.items(): rep["textures"][n] = bake_named(p, n, TEX)
        rep["exports"] = {}
        for n, p in P.items(): rep["exports"][n] = export_sel([p], os.path.join(EXP, n))
        show = [o for s in sheets[:3] for o in s[3]]
        rep["exports"]["showcase"] = export_sel(show, os.path.join(EXP, KIT + "-showcase"))
    render_setup(sc, 16 if QUICK else 48)
    if QUICK: sc.render.resolution_percentage = 50
    cams = []
    for si, (fn, coll, disp, inst) in enumerate(sheets):
        cams.append(fit_cam("Cam_" + fn[:-4], list(coll.objects) + list(disp.objects), ELEV[si], AZIM[si], LENS[si]))
    if DO_RENDER:
        for si, (fn, coll, disp, inst) in enumerate(sheets):
            if ONLY and (si + 1) not in ONLY: continue
            for c in allc: c.hide_render = c not in (coll, disp)
            sc.camera = cams[si]; sc.render.filepath = os.path.join(REN, fn); bpy.ops.render.render(write_still=True); print("RENDERED", fn)
    for c in allc: c.hide_render = c is kc
    sc.camera = cams[0]
    try: bpy.ops.file.pack_all()
    except Exception as e: print("PACK_WARN", e)
    if DO_EXPORT or "--save" in argv: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + ".blend"))
    json.dump(rep, open(os.path.join(ROOT, "build_report.json"), "w"), indent=1)
    print("BUILD_DONE")

main()
