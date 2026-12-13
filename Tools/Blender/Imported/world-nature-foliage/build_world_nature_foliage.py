"""World Nature & Foliage clutter pack (10 pieces) for Anthony Roy's personal CRPG (approved via Wesley). Not City work.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python build_world_nature_foliage.py -- --render --export [--quick]
Needs kitlib.py (local copy, same folder). 1 unit = 1 m, Z up in Blender, exported Y-up. Pivot: footprint centre, Z=0.
Palette: moss greens, timber browns, bark greys, dark slate, muted ochre/russet. ZERO violet/purple, zero text."""
import os, sys, math, random, json
ROOT = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ROOT)
from kitlib import *
import bmesh
from mathutils import Vector, Euler, Matrix

def nature_mats(M):
    import kitlib as _k
    _k.add_ao_moss.__defaults__ = (0.6, (0.065, 0.105, 0.030), 0.55)  # greener, more readable moss on this pack only
    M["field"] = noise_mat("M_Fieldstone_Weathered", (0.075, 0.072, 0.064), (0.14, 0.135, 0.12), 0.9, 2.2, bump=0.6, moss=0.9)
    boost_bump(M["field"])  # QC F2 (2026-12-13): stronger stone/moss micro-relief so the baked normal map carries real detail
    M["slate"] = noise_mat("M_Slate_Layered", (0.036, 0.039, 0.043), (0.060, 0.063, 0.067), 0.85, 5.0, bump=0.7, moss=0.35, wave='Z')
    M["flag"] = noise_mat("M_Flagstone_Mossy", (0.085, 0.082, 0.075), (0.15, 0.145, 0.13), 0.9, 3.0, bump=0.5, moss=0.75)
    M["logbark"] = noise_mat("M_Log_Bark", (0.040, 0.032, 0.024), (0.085, 0.072, 0.058), 0.92, 9.0, bump=0.7, moss=0.9, wave='Y')
    M["endgrain"] = noise_mat("M_EndGrain", (0.13, 0.095, 0.06), (0.21, 0.16, 0.10), 0.85, 14.0, bump=0.3)
    M["deadwood"] = noise_mat("M_Deadwood_Grey", (0.06, 0.055, 0.048), (0.12, 0.11, 0.095), 0.9, 12.0, bump=0.5, wave='X')
    M["moss"] = noise_mat("M_Moss", (0.040, 0.062, 0.020), (0.085, 0.115, 0.035), 0.98, 18.0, bump=0.8)
    M["humus"] = noise_mat("M_Humus_Earth", (0.035, 0.026, 0.017), (0.06, 0.045, 0.028), 0.97, 6.0, bump=0.5)
    M["leaf_ochre"] = noise_mat("M_Leaf_Ochre", (0.20, 0.11, 0.03), (0.30, 0.18, 0.06), 0.85, 25.0, bump=0.3)
    M["leaf_russet"] = noise_mat("M_Leaf_Russet", (0.16, 0.06, 0.025), (0.24, 0.10, 0.04), 0.85, 25.0, bump=0.3)
    M["leaf_brown"] = noise_mat("M_Leaf_Brown", (0.07, 0.045, 0.025), (0.12, 0.08, 0.045), 0.9, 25.0, bump=0.3)
    M["heath_green"] = noise_mat("M_Heather_SageGreen", (0.065, 0.085, 0.050), (0.12, 0.14, 0.085), 0.95, 20.0, bump=0.7)
    M["heath_stem"] = noise_mat("M_Heather_Stem_BrownGrey", (0.055, 0.047, 0.038), (0.095, 0.085, 0.07), 0.9, 15.0, bump=0.3)
    M["heath_bud"] = noise_mat("M_Heather_DryBud_RustOchre", (0.22, 0.10, 0.04), (0.32, 0.19, 0.08), 0.9, 30.0, bump=0.5)
    M["fern"] = noise_mat("M_Fern_Frond", (0.045, 0.075, 0.022), (0.085, 0.12, 0.04), 0.8, 12.0, bump=0.4)
    M["crown"] = noise_mat("M_Fern_Crown", (0.025, 0.02, 0.014), (0.05, 0.04, 0.026), 0.95, 10.0, bump=0.6)
    M["bushleaf"] = noise_mat("M_Bush_Foliage", (0.032, 0.048, 0.020), (0.068, 0.088, 0.032), 0.92, 9.0, bump=0.7)
    M["mushcap"] = noise_mat("M_Mushroom_Cap_Ochre", (0.30, 0.17, 0.06), (0.42, 0.28, 0.12), 0.7, 8.0, bump=0.2)
    M["mushstem"] = noise_mat("M_Mushroom_Cream", (0.42, 0.37, 0.27), (0.55, 0.50, 0.38), 0.75, 10.0, bump=0.15)

# ---------------- helpers
def boost_bump(mat, strength=0.5, dist=0.03):
    """Replace the low-frequency bump height with layered pitted-stone relief (cells + fine grain + the original noise)."""
    nt = mat.node_tree; b = next(n for n in nt.nodes if n.type == 'BUMP')
    old = b.inputs["Height"].links[0].from_socket if b.inputs["Height"].is_linked else None
    tc = nt.nodes.new("ShaderNodeTexCoord")
    vo = nt.nodes.new("ShaderNodeTexVoronoi"); vo.feature = 'F1'; vo.inputs["Scale"].default_value = 9.0
    nt.links.new(tc.outputs["Object"], vo.inputs["Vector"])
    fine = nt.nodes.new("ShaderNodeTexNoise"); fine.inputs["Scale"].default_value = 28.0; fine.inputs["Detail"].default_value = 8.0
    nt.links.new(tc.outputs["Object"], fine.inputs["Vector"])
    a1 = nt.nodes.new("ShaderNodeMath"); a1.operation = 'MULTIPLY_ADD'
    nt.links.new(vo.outputs["Distance"], a1.inputs[0]); a1.inputs[1].default_value = 0.6; nt.links.new(fine.outputs["Fac"], a1.inputs[2])
    h = a1.outputs[0]
    if old is not None:
        a2 = nt.nodes.new("ShaderNodeMath"); a2.operation = 'MULTIPLY_ADD'
        nt.links.new(old, a2.inputs[0]); a2.inputs[1].default_value = 0.5; nt.links.new(h, a2.inputs[2]); h = a2.outputs[0]
    nt.links.new(h, b.inputs["Height"]); b.inputs["Strength"].default_value = strength; b.inputs["Distance"].default_value = dist

def use_existing_bake(ob, tex_dir, stem, metal=0.0, rough=0.85):
    """Reuse the already-baked <stem>_color/_normal PNGs (same final material as kitlib.bake_piece) for pieces not being re-baked."""
    col = bpy.data.images.load(os.path.join(tex_dir, stem + "_color.png")); col.colorspace_settings.name = 'sRGB'
    nrm = bpy.data.images.load(os.path.join(tex_dir, stem + "_normal.png")); nrm.colorspace_settings.name = 'Non-Color'
    em, nt, bsdf = new_mat("M_" + ob.name)
    tc = nt.nodes.new("ShaderNodeTexImage"); tc.image = col; nt.links.new(tc.outputs["Color"], bsdf.inputs["Base Color"])
    tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = nrm
    nm = nt.nodes.new("ShaderNodeNormalMap"); nm.space = 'TANGENT'; nm.uv_map = "UVMap"
    nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = rough; bsdf.inputs["Metallic"].default_value = metal
    ob.data.materials.clear(); ob.data.materials.append(em)
    for p in ob.data.polygons: p.material_index = 0
    if "BoxUV" in ob.data.uv_layers: ob.data.uv_layers.remove(ob.data.uv_layers["BoxUV"])
    return [os.path.join(tex_dir, stem + "_color.png"), os.path.join(tex_dir, stem + "_normal.png")]

def align_euler(d):
    return Vector(d).normalized().to_track_quat('Z', 'Y').to_euler()

def slab(name, pts, z0, z1, mat, bevel=0.0):
    n = len(pts); v = [(x, y, z0) for x, y in pts] + [(x, y, z1) for x, y in pts]
    f = [tuple(reversed(range(n))), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    return mesh_obj(name, v, f, mat, bevel)

def ribbon(name, center, lat, nrm, widths, thick, mat, ground=False):
    """Closed solidified strip (left edge, mid rib, right edge; top + bottom skins, side walls, end caps)."""
    V = []; m = len(center)
    for i in range(m):
        for s in (1, -1):
            off = nrm[i] * (thick / 2 * s)
            V += [center[i] - lat[i] * widths[i] + off, center[i] + off, center[i] + lat[i] * widths[i] + off]
    if ground:
        mz = min(v.z for v in V)
        if mz < 0: V = [v - Vector((0, 0, mz)) for v in V]
    V = [tuple(v) for v in V]; F = []
    for i in range(m - 1):
        a = i * 6; b = (i + 1) * 6
        for k in range(2):
            F.append((a + k, a + k + 1, b + k + 1, b + k))
            F.append((a + 3 + k + 1, a + 3 + k, b + 3 + k, b + 3 + k + 1))
        F.append((a + 0, b + 0, b + 3, a + 3)); F.append((a + 2, a + 5, b + 5, b + 2))
    F.append((0, 3, 4, 1)); F.append((1, 4, 5, 2))
    e = (m - 1) * 6; F.append((e, e + 1, e + 4, e + 3)); F.append((e + 1, e + 2, e + 5, e + 4))
    return mesh_obj(name, V, F, mat)

def add_mat_by_normal(ob, mat, test):
    ob.data.materials.append(mat); idx = len(ob.data.materials) - 1
    for p in ob.data.polygons:
        if test(p.normal): p.material_index = idx

def flag_pts(rx, ry, n, rot, seed):
    random.seed(seed); out = []
    for k in range(n):
        a = 2 * math.pi * k / n + random.uniform(-0.12, 0.12)
        x, y = rx * math.cos(a) * random.uniform(0.86, 1.07), ry * math.sin(a) * random.uniform(0.86, 1.07)
        out.append((x * math.cos(rot) - y * math.sin(rot), x * math.sin(rot) + y * math.cos(rot)))
    return out

def gnarl_pts(p0, ang, L, n, r0, r1, arch, wig):
    pts, rad = [], []
    d = Vector((math.cos(ang), math.sin(ang), 0)); side = Vector((-d.y, d.x, 0))
    for i in range(n):
        t = i / (n - 1); r = r0 + (r1 - r0) * t
        p = Vector(p0) + d * (L * t) + side * (wig * math.sin(t * 7.0 + ang * 3) * (0.3 + t))
        p.z = r + arch * math.sin(math.pi * t)
        pts.append(tuple(p)); rad.append(r)
    return pts, rad

def fix_normals(ob):
    """Recalculate outward normals on the finished mesh, then flip any closed shell with negative signed volume."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    comps = shells(bm); flipped_fixed = 0
    for comp in comps:
        if signed_vol(comp) < 0:
            bmesh.ops.reverse_faces(bm, faces=comp); flipped_fixed += 1
    bm.to_mesh(ob.data); bm.free(); return flipped_fixed

def shells(bm):
    bm.faces.ensure_lookup_table(); seen = set(); out = []
    for f in bm.faces:
        if f.index in seen: continue
        stack = [f]; comp = []; seen.add(f.index)
        while stack:
            g = stack.pop(); comp.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in seen: seen.add(h.index); stack.append(h)
        out.append(comp)
    return out

def signed_vol(comp):
    vs_all = [v.co for g in comp for v in g.verts]; c = sum(vs_all, Vector()) / len(vs_all); vol = 0.0
    for g in comp:
        vs = [v.co - c for v in g.verts]
        for i in range(1, len(vs) - 1): vol += vs[0].dot(vs[i].cross(vs[i + 1])) / 6.0
    return vol

def normal_audit(ob):
    bm = bmesh.new(); bm.from_mesh(ob.data)
    comps = shells(bm); flipped = sum(1 for c in comps if signed_vol(c) < 0)
    open_edges = sum(1 for e in bm.edges if not e.is_manifold); bm.free()
    return len(comps), flipped, open_edges

# ---------------- pieces
def build_boulder(M):
    random.seed(101)
    P = [blob("bd_main", (0, 0, 0.36), (0.55, 0.46, 0.47), M["field"], 0.09, 3, rot=(0.1, 0.05, 0.4), zmin=0.0),
         blob("bd_side", (0.45, -0.36, 0.08), (0.17, 0.14, 0.13), M["field"], 0.15, 1, zmin=0.0),
         blob("bd_pebble", (-0.46, 0.33, 0.05), (0.11, 0.09, 0.08), M["field"], 0.15, 1, zmin=0.0)]
    return finalize("mossy_fieldstone_boulder", P, smooth_angle=28)

def slate_fin(name, w, h, lean, t, mat, loc, rz, seed):
    random.seed(seed)
    prof = [(-w / 2, 0), (w / 2, 0), (w / 2 * 0.9, h * 0.35), (w * 0.25 + lean, h * 0.8), (w * 0.05 + lean, h),
            (-w * 0.15 + lean * 0.6, h * 0.78), (-w * 0.42, h * 0.5)]
    prof = [((x + random.uniform(-0.02, 0.02)) if z > 0 else x, z) for x, z in prof]
    ob = prism(name, prof, -t / 2, t / 2, mat, 'Y', bevel=0.012); ob.location = loc; ob.rotation_euler = (0, 0, rz); return ob

def build_slate(M):
    random.seed(111); P = []
    def cluster(cx, cy, rz, spec, seed):
        nrm = Vector((-math.sin(rz), math.cos(rz), 0)); off = 0.0
        tot = sum(s[3] for s in spec)
        for i, (w, h, lean, t) in enumerate(spec):
            c = Vector((cx, cy, 0)) + nrm * (off + t / 2 - tot / 2)
            P.append(slate_fin("sl_fin%d_%d" % (seed, i), w, h, lean, t, M["slate"], (c.x + random.uniform(-0.04, 0.04), c.y, 0), rz + random.uniform(-0.06, 0.06), seed + i))
            off += t
    cluster(-0.22, 0.05, 0.35, [(0.6, 0.55, 0.08, 0.15), (0.75, 0.93, 0.14, 0.2), (0.68, 0.76, 0.12, 0.18), (0.52, 0.44, 0.07, 0.14)], 10)
    cluster(0.42, -0.22, 0.25, [(0.45, 0.38, 0.06, 0.13), (0.5, 0.55, 0.09, 0.17), (0.4, 0.3, 0.05, 0.12)], 20)
    for i, (x, y, a) in enumerate(((0.45, 0.32, 0.4), (-0.62, -0.28, -0.3), (0.05, -0.45, 0.9))):
        P.append(cbox("sl_flat%d" % i, 0.32, 0.22, 0.07, M["slate"], loc=(x, y, 0.035), rot=(0, 0, a), bevel=0.01))
    P.append(blob("sl_earth", (0.02, -0.02, 0.0), (0.82, 0.58, 0.07), M["humus"], 0.08, 2, zmin=0.0))
    P.append(blob("sl_moss1", (-0.55, 0.22, 0.0), (0.22, 0.16, 0.06), M["moss"], 0.12, 1, zmin=0.0))
    P.append(blob("sl_moss2", (0.22, 0.30, 0.0), (0.18, 0.14, 0.05), M["moss"], 0.12, 1, zmin=0.0))
    return finalize("slate_rock_cluster", P, smooth_angle=25)

def build_stepping(M):
    P = []
    for i, (cx, cy, rx, ry, rot, th) in enumerate(((-0.5, -0.36, 0.26, 0.2, 0.3, 0.10), (-0.08, -0.04, 0.24, 0.19, -0.4, 0.12),
                                                   (0.32, 0.24, 0.23, 0.18, 0.8, 0.09), (0.56, -0.14, 0.17, 0.14, 0.1, 0.08))):
        pts = [(x + cx, y + cy) for x, y in flag_pts(rx, ry, 9, rot, 200 + i)]
        P.append(slab("ss_stone%d" % i, pts, 0.0, th, M["flag"], bevel=0.02))
    random.seed(210)
    for i, (x, y) in enumerate(((-0.28, -0.24), (0.12, 0.13), (0.45, 0.05), (-0.7, -0.15), (0.05, -0.3))):
        P.append(blob("ss_moss%d" % i, (x, y, 0), (0.09, 0.07, 0.035), M["moss"], 0.15, 1, zmin=0.0))
    return finalize("stepping_stones", P, smooth_angle=30)

def build_log(M):
    random.seed(131); segs = 12; n = 13; V = []; F = []
    for i in range(n):
        t = i / (n - 1); x = -1.2 + 2.4 * t
        r = 0.21 * (1 - 0.08 * t)
        if i >= n - 2: r *= (0.75 if i == n - 2 else 0.45)
        cz = 0.205 - 0.01 * math.sin(math.pi * t)
        for k in range(segs):
            a = 2 * math.pi * k / segs
            rr = r * (1 + (0.06 if k % 2 else -0.03) + random.uniform(-0.02, 0.02))
            V.append((x + (random.uniform(-0.03, 0.03) if i == n - 1 else 0), rr * math.cos(a), max(0.0, cz + rr * math.sin(a))))
    for i in range(n - 1):
        for k in range(segs):
            j = (k + 1) % segs; F.append((i * segs + k, i * segs + j, (i + 1) * segs + j, (i + 1) * segs + k))
    F.append(tuple(reversed(range(segs)))); F.append(tuple(range((n - 1) * segs, n * segs)))
    body = mesh_obj("lg_body", V, F, M["logbark"])
    add_mat_by_normal(body, M["endgrain"], lambda nn: nn.x < -0.9)
    P = [body]
    P.append(tube("lg_stub", [(0.25, 0.05, 0.3), (0.3, -0.03, 0.42), (0.36, -0.1, 0.52)], [0.06, 0.052, 0.045], M["logbark"], 8))
    for i, (dy, dz, ang) in enumerate(((0.03, 0.22, 0.0), (-0.05, 0.17, 0.25), (0.06, 0.15, -0.3), (-0.02, 0.26, 0.15))):
        P.append(lathe("lg_splinter%d" % i, [(0.035, 0.0), (0.0, 0.16 + 0.03 * i)], M["deadwood"], segs=5,
                       loc=(1.15, dy, dz), rot=(ang, math.pi / 2 - 0.1 * i, 0)))
    P.append(blob("lg_moss1", (-0.45, 0.0, 0.40), (0.30, 0.12, 0.04), M["moss"], 0.22, 2))
    P.append(blob("lg_moss2", (0.4, 0.02, 0.385), (0.18, 0.10, 0.035), M["moss"], 0.22, 2))
    return finalize("fallen_mossy_log", P, smooth_angle=40)

def build_branches(M):
    random.seed(141); P = []
    limbs = [((-0.6, -0.25), 0.35, 1.25, 0.05, 0.016, 0.0), ((-0.5, 0.35), -0.4, 1.15, 0.045, 0.014, 0.12),
             ((-0.2, -0.5), 1.1, 0.95, 0.04, 0.013, 0.18), ((0.55, -0.35), 2.2, 1.05, 0.042, 0.014, 0.22),
             ((-0.65, 0.05), 0.05, 1.2, 0.035, 0.012, 0.08), ((0.1, 0.45), -1.6, 0.85, 0.035, 0.012, 0.15)]
    for li, (p0, ang, L, r0, r1, arch) in enumerate(limbs):
        pts, rad = gnarl_pts((p0[0], p0[1], 0), ang, L, 9, r0, r1, arch, 0.05)
        P.append(tube("br_limb%d" % li, pts, rad, M["deadwood"], 7))
        for k in (3, 6):
            base = Vector(pts[k]); a2 = ang + random.choice((-1, 1)) * random.uniform(0.6, 1.0)
            d = Vector((math.cos(a2), math.sin(a2), 0)); Lt = random.uniform(0.22, 0.34)
            tp = [base, base + d * (Lt * 0.5) + Vector((0, 0, 0.04)), base + d * Lt + Vector((0, 0, 0.02))]
            tp = [Vector((p.x, p.y, max(p.z, 0.012))) for p in tp]
            P.append(tube("br_twig%d_%d" % (li, k), tp, [rad[k] * 0.55, 0.012, 0.009], M["deadwood"], 6))
    return finalize("dead_branches_pile", P, smooth_angle=50)

def leaf(name, L, W, mat, loc, yaw, tilt, curl):
    R = Euler((tilt[0], tilt[1], yaw)).to_matrix(); n = 5
    C, LT, NR, WD = [], [], [], []
    for i in range(n):
        t = i / (n - 1); x = (t - 0.5) * L; z = curl * (1 - (2 * t - 1) ** 2)
        C.append(R @ Vector((x, 0, z)) + Vector(loc)); LT.append(R @ Vector((0, 1, 0))); NR.append(R @ Vector((0, 0, 1)))
        WD.append(max(0.004, W * math.sin(math.pi * t) ** 0.8))
    return ribbon(name, C, LT, NR, WD, 0.006, mat, ground=True)

def build_leaves(M):
    random.seed(151); P = []
    a, b, h = 0.70, 0.50, 0.025
    P.append(blob("ll_humus", (0, 0, 0), (a, b, h), M["humus"], 0.0, 2, zmin=0.0))
    mats = [M["leaf_ochre"], M["leaf_russet"], M["leaf_brown"], M["leaf_ochre"]]
    for i in range(95):
        layer = 0 if i < 40 else (1 if i < 72 else 2)
        rr = math.sqrt(random.random()) * (0.98 if layer == 0 else (0.75 if layer == 1 else 0.5)); th = random.uniform(0, 2 * math.pi)
        x, y = rr * 0.80 * math.cos(th), rr * 0.6 * math.sin(th)
        q = 1 - (x / a) ** 2 - (y / b) ** 2; base = h * math.sqrt(q) if q > 0 else 0.0
        z = base + layer * 0.009 + 0.003
        L = random.uniform(0.07, 0.12)
        P.append(leaf("ll_leaf%d" % i, L, L * random.uniform(0.28, 0.4), random.choice(mats), (x, y, z), random.uniform(0, 6.28),
                      (random.uniform(-0.12, 0.12), random.uniform(-0.12, 0.12)), random.uniform(0.003, 0.01)))
    return finalize("leaf_litter_patch", P, smooth_angle=60)

def build_heather(M):
    random.seed(161); P = [blob("ht_mound", (0, 0, 0), (0.3, 0.26, 0.07), M["humus"], 0.1, 2, zmin=0.0)]
    for i in range(24):
        a = 2 * math.pi * i / 24 + random.uniform(-0.15, 0.15); r0 = random.uniform(0.02, 0.14); r1 = random.uniform(0.22, 0.38)
        top = random.uniform(0.26, 0.40); d = Vector((math.cos(a), math.sin(a), 0))
        p0 = d * r0 + Vector((0, 0, 0.03)); p1 = d * (r0 + (r1 - r0) * 0.35) + Vector((0, 0, top * 0.55)); p2 = d * r1 + Vector((0, 0, top))
        P.append(tube("ht_stem%d" % i, [p0, p1, p2], [0.012, 0.009, 0.006], M["heath_stem"], 5))
        for k, f in enumerate((0.45, 0.72)):
            c = p1.lerp(p2, f - 0.2) if k == 0 else p1.lerp(p2, f)
            P.append(blob("ht_fol%d_%d" % (i, k), tuple(c), (0.04, 0.04, 0.085), M["heath_green"], 0.12, 1, rot=align_euler(p2 - p1)))
        if i % 3 != 0:
            P.append(blob("ht_bud%d" % i, tuple(p2 + (p2 - p1).normalized() * 0.025), (0.026, 0.026, 0.055), M["heath_bud"], 0.12, 1, rot=align_euler(p2 - p1)))
    for i in range(12):
        a = random.uniform(0, 6.28); d = Vector((math.cos(a), math.sin(a), 0)); Ln = random.uniform(0.25, 0.38)
        C = [d * (0.05 + Ln * t * 0.8) + Vector((0, 0, 0.04 + Ln * (1.1 * t - 0.55 * t * t))) for t in (0, 0.25, 0.5, 0.75, 1.0)]
        T = [(C[min(j + 1, 4)] - C[max(j - 1, 0)]).normalized() for j in range(5)]
        LT = [Vector((0, 0, 1)).cross(t).normalized() for t in T]; NR = [LT[j].cross(T[j]).normalized() for j in range(5)]
        P.append(ribbon("ht_blade%d" % i, C, LT, NR, [0.008, 0.008, 0.007, 0.005, 0.003], 0.005, M["heath_green"]))
    return finalize("moor_heather_tuft", P, smooth_angle=60)

def build_fern(M):
    random.seed(171); P = [blob("fn_crown", (0, 0, 0.05), (0.1, 0.1, 0.08), M["crown"], 0.15, 1, zmin=0.0)]
    nf = 11
    for fi in range(nf):
        a = 2 * math.pi * fi / nf + random.uniform(-0.12, 0.12); R = random.uniform(0.38, 0.45); hs = random.uniform(0.85, 1.0)
        d = Vector((math.cos(a), math.sin(a), 0)); ns = 22; C = []; W = []
        for i in range(ns):
            s = i / (ns - 1)
            C.append(d * (0.04 + R * s) + Vector((0, 0, (0.08 + 1.6 * s - 1.45 * s * s) * hs)))
            if s < 0.12: w = 0.006
            else: w = 0.085 * math.sin(math.pi * (0.12 + 0.88 * (s - 0.12) / 0.88)) ** 0.9
            if i % 2 == 1: w *= 0.4
            W.append(max(0.006, w))
        T = [(C[min(j + 1, ns - 1)] - C[max(j - 1, 0)]).normalized() for j in range(ns)]
        LT = [Vector((0, 0, 1)).cross(t).normalized() for t in T]; NR = [LT[j].cross(T[j]).normalized() for j in range(ns)]
        P.append(ribbon("fn_frond%d" % fi, C, LT, NR, W, 0.008, M["fern"]))
    return finalize("forest_fern_cluster", P, smooth_angle=55)

def build_bush(M):
    random.seed(181); P = [blob("bu_root", (0, 0, 0.0), (0.14, 0.13, 0.08), M["bark"], 0.15, 1, zmin=0.0)]
    tops = []
    for i in range(6):
        a = 2 * math.pi * i / 6 + random.uniform(-0.3, 0.3); d = Vector((math.cos(a), math.sin(a), 0)); side = Vector((-d.y, d.x, 0))
        H = random.uniform(0.55, 0.72); R = random.uniform(0.18, 0.28)
        pts = [d * 0.03 + Vector((0, 0, 0.02))]
        for k, t in enumerate((0.3, 0.55, 0.8, 1.0)):
            pts.append(d * (R * t) + side * (0.05 * math.sin(k * 2.1 + i)) + Vector((0, 0, H * t)))
        P.append(tube("bu_stem%d" % i, pts, [0.035, 0.03, 0.024, 0.018, 0.013], M["bark"], 6)); tops.append(pts[-1])
        b0 = pts[2]; bd = (d + side * random.choice((-0.8, 0.8))).normalized()
        P.append(tube("bu_branch%d" % i, [b0, b0 + bd * 0.12 + Vector((0, 0, 0.1)), b0 + bd * 0.2 + Vector((0, 0, 0.17))], [0.016, 0.012, 0.009], M["bark"], 5))
    clumps = [(0.27, a, 0.48, 0.19) for a in (0.3, 1.5, 2.6, 3.7, 4.9)] + [(0.2, a, 0.68, 0.2) for a in (0.9, 2.2, 3.4, 4.5, 5.7)] + [(0.07, 0.0, 0.8, 0.19), (0.12, 3.0, 0.78, 0.17)]
    for i, (r, a, z, s) in enumerate(clumps):
        P.append(blob("bu_leaf%d" % i, (r * math.cos(a), r * math.sin(a), z), (s * 1.1, s, s * 0.78), M["bushleaf"], 0.15, 2, rot=(0, 0, a)))
    return finalize("scrub_bush", P, smooth_angle=50)

def build_stump(M):
    random.seed(191)
    st = lathe("sp_trunk", [(0.30, 0.0), (0.27, 0.06), (0.245, 0.15), (0.235, 0.4), (0.225, 0.55), (0.0, 0.5)], M["logbark"], segs=14)
    for v in st.data.vertices:
        if v.co.z > 0.54: v.co.z = random.uniform(0.5, 0.66)
    add_mat_by_normal(st, M["endgrain"], lambda nn: nn.z > 0.35)
    P = [st]
    for i in range(5):
        a = 2 * math.pi * i / 5 + random.uniform(-0.2, 0.2); d = Vector((math.cos(a), math.sin(a), 0))
        pts = [d * 0.17 + Vector((0, 0, 0.16)), d * 0.29 + Vector((0, 0, 0.07)), d * 0.39 + Vector((0, 0, 0.026))]
        P.append(tube("sp_root%d" % i, pts, [0.08, 0.05, 0.026], M["logbark"], 7))
    for i, (a, z, s) in enumerate(((0.6, 0.32, 1.0), (0.85, 0.24, 0.8), (3.6, 0.40, 0.9))):
        P.append(blob("sp_shelf%d" % i, (0.24 * math.cos(a), 0.24 * math.sin(a), z), (0.09 * s, 0.12 * s, 0.022), M["mushcap"], 0.08, 1, rot=(0, 0, a)))
    for i, (a, r, h, rc) in enumerate(((2.0, 0.33, 0.08, 0.035), (2.3, 0.36, 0.055, 0.027), (1.75, 0.37, 0.065, 0.03),
                                       (4.4, 0.32, 0.09, 0.04), (4.7, 0.36, 0.06, 0.028), (5.6, 0.31, 0.05, 0.025))):
        x, y = r * math.cos(a), r * math.sin(a)
        P.append(lathe("sp_mstem%d" % i, [(0.011, 0.0), (0.009, h), (0.0, h)], M["mushstem"], segs=8, loc=(x, y, 0)))
        P.append(lathe("sp_mcap%d" % i, [(0.0, h - 0.012), (rc, h - 0.008), (rc * 0.85, h + 0.01), (rc * 0.4, h + 0.022), (0.0, h + 0.025)], M["mushcap"], segs=10, loc=(x, y, 0)))
    return finalize("tree_stump_with_mushrooms", P, smooth_angle=45)

# grid order: back row = taller pieces, front row (nearest the camera) = low ground pieces
BUILDERS = [("mossy-fieldstone-boulder", build_boulder), ("slate-rock-cluster", build_slate), ("fallen-mossy-log", build_log),
            ("scrub-bush", build_bush), ("tree-stump-with-mushrooms", build_stump),
            ("stepping-stones", build_stepping), ("dead-branches-pile", build_branches), ("leaf-litter-patch", build_leaves),
            ("moor-heather-tuft", build_heather), ("forest-fern-cluster", build_fern)]

def layout(pieces, coll, M, cols=5, gap=0.9, rowgap=1.3):
    rows = [pieces[:cols], pieces[cols:]]; out = []
    colw = [max(bounds(r[c])[1][0] - bounds(r[c])[0][0] for r in rows if c < len(r)) for c in range(cols)]
    xs = []; x = 0.0
    for w in colw: xs.append(x + w / 2); x += w + gap
    depth = [max(bounds(p)[1][1] - bounds(p)[0][1] for p in r) for r in rows]
    ys = [0.0, -(depth[0] / 2 + rowgap + depth[1] / 2)]
    for ri, r in enumerate(rows):
        for c, p in enumerate(r):
            mn, mx = bounds(p)
            out.append(instance(p, coll, (xs[c] - (mn[0] + mx[0]) / 2, ys[ri] - (mn[1] + mx[1]) / 2, 0)))
    cx = (xs[0] - colw[0] / 2 + xs[-1] + colw[-1] / 2) / 2; cy = ys[1] / 2
    for o in out: o.location.x -= cx; o.location.y -= cy
    fig = scale_figure(M, "ScaleFigure_Grid", (xs[0] - colw[0] / 2 - 0.9 - cx, ys[1] - cy, 0), coll)
    return out, fig

def closeup_layout(P, coll, M):
    spots = [("mossy_fieldstone_boulder", (-1.75, 0.0)), ("forest_fern_cluster", (-0.55, -0.15)), ("leaf_litter_patch", (0.75, -0.35)),
             ("tree_stump_with_mushrooms", (2.05, -0.1)), ("fallen_mossy_log", (0.3, 1.05))]
    for n, (x, y) in spots: instance(P[n], coll, (x, y, 0), name=n + "_close")
    scale_figure(M, "ScaleFigure_Close", (-3.0, -0.3, 0), coll)

def run_pack(kit="world-nature-foliage"):
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    DO_RENDER, DO_EXPORT, QUICK = "--render" in argv, "--export" in argv, "--quick" in argv
    # --only=<stem>[,<stem>]: re-bake/re-export just those pieces + showcase (others reuse their existing baked maps),
    # and with --render re-render only preview-baked-export-check.png
    ONLY = next((a.split("=", 1)[1].split(",") for a in argv if a.startswith("--only=")), None)
    EXP, REN, TEX = os.path.join(ROOT, "exports"), os.path.join(ROOT, "renders"), os.path.join(ROOT, "exports", "textures")
    sc = reset(); M = build_materials(); nature_mats(M)
    pieces, files = [], {}
    for stem, fn in BUILDERS:
        p = fn(M); p["normals_fixed"] = fix_normals(p); pieces.append(p); files[p.name] = stem
    kc = bpy.data.collections.new("Kit_Pieces_AtOrigin"); sc.collection.children.link(kc)
    for p in pieces:
        for c in p.users_collection: c.objects.unlink(p)
        kc.objects.link(p)
    P = {p.name: p for p in pieces}
    rep = {"kit": kit, "blender": bpy.app.version_string, "pieces": {}}
    for p in pieces:
        mn, mx = bounds(p); nc, fl, oe = normal_audit(p)
        rep["pieces"][p.name] = {"file": files[p.name], "blender_verts": len(p.data.vertices), "tris": tris(p),
                                 "degenerate_tris": degenerate_count(p), "shells": nc, "flipped_shells": fl, "open_edges": oe,
                                 "shells_reversed_in_build": int(p["normals_fixed"]),
                                 "bbox_min": [round(x, 3) for x in mn], "bbox_max": [round(x, 3) for x in mx],
                                 "size_m": [round(mx[i] - mn[i], 3) for i in range(3)], "materials": [s.material.name for s in p.material_slots]}
    sep = bpy.data.collections.new("Layout_Grid_2x5"); sc.collection.children.link(sep)
    layout(pieces, sep, M)
    clo = bpy.data.collections.new("Layout_Closeup"); sc.collection.children.link(clo)
    closeup_layout(P, clo, M)
    colls = [kc, sep, clo]
    setup_world(sc, M); kc.hide_render = True
    os.makedirs(REN, exist_ok=True); os.makedirs(EXP, exist_ok=True)
    cam_iso = setup_camera("Cam_Overview", world_points(list(sep.objects)), 40, 12, 1.04)
    cam_alt = setup_camera("Cam_Alt", world_points(list(sep.objects)), 14, 18, 1.04)
    cam_cl = setup_camera("Cam_Closeup", world_points(list(clo.objects)), 30, 30, 1.05)
    render_setup(sc, 24 if QUICK else 96)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, kit + ".blend"))
    if DO_RENDER and (not ONLY or "--all-renders" in argv):
        render_to(sc, cam_iso, os.path.join(REN, "preview-iso-overview.png"), [sep], colls)
        render_to(sc, cam_alt, os.path.join(REN, "preview-alt-view.png"), [sep], colls)
        render_to(sc, cam_cl, os.path.join(REN, "preview-closeup-detail.png"), [clo], colls)
    if DO_EXPORT:
        kc.hide_render = False
        for c in colls[1:]: c.hide_render = True
        rep["textures"] = {}
        for p in pieces:
            if ONLY and files[p.name] not in ONLY: rep["textures"][p.name] = use_existing_bake(p, TEX, files[p.name])
            else: rep["textures"][p.name] = bake_piece(p, TEX, stem=files[p.name])
        render_setup(sc, 24 if QUICK else 64)
        if DO_RENDER: render_to(sc, cam_iso, os.path.join(REN, "preview-baked-export-check.png"), [sep], colls)
        rep["exports"] = {}
        for p in pieces:
            if ONLY and files[p.name] not in ONLY: continue
            rep["exports"][p.name] = export_sel([p], os.path.join(EXP, files[p.name]))
        sm = [o for o in sep.objects if not o.name.startswith("ScaleFigure")]
        rep["exports"]["showcase"] = export_sel(sm, os.path.join(EXP, kit + "-showcase"))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, kit + "-baked-export.blend"), copy=True)
    if ONLY and os.path.exists(os.path.join(ROOT, "build_report.json")):
        prev = json.load(open(os.path.join(ROOT, "build_report.json")))
        prev.get("exports", {}).update(rep.get("exports", {})); rep["exports"] = prev.get("exports", {})
        rep["partial_rebuild"] = {"only": ONLY, "note": "other pieces' exports and maps untouched; their existing baked maps were reused for the showcase"}
    with open(os.path.join(ROOT, "build_report.json"), "w") as f: json.dump(rep, f, indent=2)
    print("REPORT_JSON", json.dumps(rep))

if __name__ == "__main__":
    run_pack()
