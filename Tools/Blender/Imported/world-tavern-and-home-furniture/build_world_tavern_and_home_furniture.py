"""World Tavern & Home Furniture clutter pack (10 pieces) - personal CRPG work for Anthony Roy (approved via Wesley 2026-12-12/13). Not City work.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python build_world_tavern_and_home_furniture.py -- --render --export [--quick]
Self-contained: needs kitlib.py (local copy) beside this script. 1 unit = 1 m, Z up in Blender, exported Y-up. Front of every piece faces -Y."""
import os, sys, math, random, json
ROOT = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ROOT)
from kitlib import *
import kitlib
from mathutils import noise
KIT = "world-tavern-and-home-furniture"
random.seed(7)
noise.seed_set(7)  # mathutils noise is otherwise seeded per process; fixes sack jitter so rebuilds are byte-reproducible

def pack_materials(M):
    M["oakw"] = noise_mat("M_Oak_Aged", (0.060, 0.040, 0.024), (0.110, 0.078, 0.050), 0.8, 3.5, bump=0.3, wave='X')
    M["pine"] = noise_mat("M_Pine_Weathered", (0.105, 0.080, 0.052), (0.165, 0.128, 0.085), 0.85, 3.0, bump=0.3, wave='X')
    M["staves"] = noise_mat("M_Barrel_Staves", (0.070, 0.046, 0.026), (0.125, 0.088, 0.055), 0.8, 14.0, bump=0.4, wave='X')
    M["linen"] = noise_mat("M_Straw_Ticking", (0.30, 0.26, 0.18), (0.38, 0.33, 0.23), 0.95, 14.0, bump=0.3)
    M["blanket"] = noise_mat("M_Wool_GreyGreen", (0.085, 0.100, 0.075), (0.125, 0.140, 0.105), 0.98, 18.0, bump=0.4)
    M["burlap"] = noise_mat("M_Burlap", (0.22, 0.165, 0.095), (0.31, 0.24, 0.145), 0.98, 40.0, bump=0.5)
    M["clay"] = noise_mat("M_Earthenware", (0.20, 0.10, 0.055), (0.29, 0.155, 0.085), 0.7, 6.0, bump=0.1)
    M["bglass"] = flat_mat("M_Bottle_DarkGlass", (0.020, 0.040, 0.022), 0.25)
    M["b_brown"] = noise_mat("M_Book_Leather_Brown", (0.090, 0.050, 0.025), (0.130, 0.075, 0.040), 0.7, 9.0, bump=0.15)
    M["b_rust"] = noise_mat("M_Book_Leather_Rust", (0.150, 0.050, 0.022), (0.200, 0.075, 0.032), 0.7, 9.0, bump=0.15)
    M["b_green"] = noise_mat("M_Book_Cloth_GreyGreen", (0.070, 0.085, 0.060), (0.100, 0.115, 0.085), 0.85, 9.0, bump=0.15)
    M["b_ochre"] = noise_mat("M_Book_Cloth_Ochre", (0.200, 0.135, 0.050), (0.260, 0.180, 0.070), 0.85, 9.0, bump=0.15)
    M["ember"] = noise_mat("M_Torch_Charred_Ember", (0.030, 0.022, 0.018), (0.300, 0.085, 0.020), 0.9, 9.0, bump=0.4, wave='Z')
    M["amber"] = flat_mat("M_Amber_Glass", (0.60, 0.33, 0.07), 0.3)
    M["iron_forged"] = forged_iron_mat("M_Iron_Forged_Lantern")
    M["amber_ripple"] = ripple_glass_mat("M_Amber_Glass_Ripple", (0.60, 0.33, 0.07))
    M["display"] = flat_mat("M_Display_Grey", (0.11, 0.11, 0.115), 0.9)
    return M

# ---------- F2 (QC 2026-12-13): lantern materials with real bump relief so the baked normal map is not flat
def forged_iron_mat(name):
    """Same dark-iron colour chain as kitlib M_Iron_Dark, plus hammered-scale relief: Voronoi dents (~2.5 cm) + fine noise."""
    m = noise_mat(name, (0.035, 0.035, 0.038), (0.060, 0.058, 0.056), 0.6, 8.0, bump=0.0)
    nt = m.node_tree; bsdf = nt.nodes["Principled BSDF"]; tc = nt.nodes.new("ShaderNodeTexCoord")
    vo = nt.nodes.new("ShaderNodeTexVoronoi"); vo.feature = 'F1'; vo.inputs["Scale"].default_value = 40.0
    nt.links.new(tc.outputs["Object"], vo.inputs["Vector"])
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 90.0; nz.inputs["Detail"].default_value = 4
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    b1 = nt.nodes.new("ShaderNodeBump"); b1.inputs["Strength"].default_value = 0.9; b1.inputs["Distance"].default_value = 0.004
    nt.links.new(vo.outputs["Distance"], b1.inputs["Height"])
    b2 = nt.nodes.new("ShaderNodeBump"); b2.inputs["Strength"].default_value = 0.5; b2.inputs["Distance"].default_value = 0.002
    nt.links.new(nz.outputs["Fac"], b2.inputs["Height"]); nt.links.new(b1.outputs["Normal"], b2.inputs["Normal"])
    nt.links.new(b2.outputs["Normal"], bsdf.inputs["Normal"])
    return m

def ripple_glass_mat(name, color):
    m = flat_mat(name, color, 0.3); nt = m.node_tree; bsdf = nt.nodes["Principled BSDF"]; tc = nt.nodes.new("ShaderNodeTexCoord")
    w = nt.nodes.new("ShaderNodeTexWave"); w.wave_type = 'BANDS'; w.bands_direction = 'Z'
    w.inputs["Scale"].default_value = 18.0; w.inputs["Distortion"].default_value = 3.0; w.inputs["Detail"].default_value = 2
    nt.links.new(tc.outputs["Object"], w.inputs["Vector"])
    b = nt.nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = 0.35; b.inputs["Distance"].default_value = 0.004
    nt.links.new(w.outputs["Fac"], b.inputs["Height"]); nt.links.new(b.outputs["Normal"], bsdf.inputs["Normal"])
    return m

# ---------- helpers
def torus(name, R, r, mat, loc, rot=(0, 0, 0), segs=12, rsegs=6, sx=1.0, sz=1.0):
    V, F = [], []
    for i in range(segs):
        u = 2 * pi * i / segs
        for j in range(rsegs):
            w = 2 * pi * j / rsegs
            V.append(((R + r * cos(w)) * cos(u) * sx, (R + r * cos(w)) * sin(u) * sz, r * sin(w)))
    for i in range(segs):
        for j in range(rsegs):
            a = i * rsegs + j; b = ((i + 1) % segs) * rsegs + j; c = ((i + 1) % segs) * rsegs + (j + 1) % rsegs; d = i * rsegs + (j + 1) % rsegs
            F.append((a, b, c, d))
    return mesh_obj(name, V, F, mat, loc=loc, rot=rot)

def sit(ob, z=0.0):
    bpy.context.view_layer.update()
    mz = min((ob.matrix_world @ v.co).z for v in ob.data.vertices); ob.location.z += z - mz

def jitter(ob, amt=0.012, sc=6.0, keep_floor=True):
    for v in ob.data.vertices:
        n = noise.noise_vector(v.co * sc) * amt
        if keep_floor and v.co.z < 0.005: n.z = 0
        v.co += n

def disc(name, r, z0, z1, mat, segs=16, **k):
    return lathe(name, [(0.0, z0), (r, z0), (r, z1), (0.0, z1)], mat, segs=segs, **k)

def finish(name, parts, wall_back=False, smooth_angle=38.0):
    ob = finalize(name, parts, smooth_angle=smooth_angle)
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.to_mesh(ob.data); bm.free()
    vs = [v.co for v in ob.data.vertices]
    mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
    off = Vector(((mn.x + mx.x) / 2, mx.y if wall_back else (mn.y + mx.y) / 2, mn.z))
    ob.data.transform(Matrix.Translation(-off)); ob.data.update()
    return ob

def flipped_report(ob):
    """Per connected island: signed volume (must be > 0 = outward) + count of edges with inconsistent winding."""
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
    bad_e = 0
    for e in bm.edges:
        if len(e.link_faces) == 2:
            a, b = e.link_faces
            def dirn(f):
                ls = list(f.loops)
                for l in ls:
                    if l.edge == e: return l.vert
            if dirn(a) == dirn(b): bad_e += 1
    bm.free(); return {"islands": isl, "inverted_islands": neg, "inconsistent_edges": bad_e}

# ---------- pieces
def build_bench(M):
    m = M["oakw"]; P = []
    P.append(box("bn_plankA", -0.8, 0.8, -0.19, -0.004, 0.40, 0.46, m, 0.008))
    P.append(box("bn_plankB", -0.8, 0.8, 0.004, 0.19, 0.40, 0.46, m, 0.008))
    for x in (-0.58, 0.58):
        for s in (-1, 1):
            b = (x - 0.04, x + 0.04, 0.13, 0.21) if s > 0 else (x - 0.04, x + 0.04, -0.21, -0.13)
            t = (x - 0.04, x + 0.04, 0.03, 0.10) if s > 0 else (x - 0.04, x + 0.04, -0.10, -0.03)
            P.append(frustum("bn_leg%d" % s, b, t, 0.0, 0.40, m))
        P.append(box("bn_bearer", x - 0.05, x + 0.05, -0.18, 0.18, 0.34, 0.40, m, 0.006))
        P.append(box("bn_rail", x - 0.035, x + 0.035, -0.17, 0.17, 0.14, 0.20, m, 0.005))
    P.append(box("bn_stretcher", -0.66, 0.66, -0.03, 0.03, 0.145, 0.195, m, 0.005))
    return finish("tavern_bench", P)

def build_stool(M):
    m = M["oakw"]; P = [lathe("st_seat", [(0.0, 0.44), (0.175, 0.44), (0.18, 0.455), (0.178, 0.475), (0.165, 0.48), (0.0, 0.48)], m, segs=18)]
    pos = lambda a, z: (0.13 + 0.035 * (1 - z / 0.44)) * Vector((cos(a), sin(a), 0)) + Vector((0, 0, z))
    for k in range(3):
        a = 2 * pi * k / 3 + pi / 2
        P.append(tube("st_leg%d" % k, [pos(a, 0.45), pos(a, 0.22), pos(a, 0.0)], [0.024, 0.023, 0.02], m, 8))
        a2 = 2 * pi * (k + 1) / 3 + pi / 2
        P.append(tube("st_rung%d" % k, [pos(a, 0.17), pos(a2, 0.17)], [0.012, 0.012], m, 8))
        P.append(disc("st_peg%d" % k, 0.016, 0.475, 0.488, M["oak"], segs=8, loc=tuple(pos(a, 0.44).xy) + (0,)))
    return finish("wooden_stool", P, smooth_angle=50)

def build_bed(M):
    w = M["oakw"]; P = []
    for x, h in ((-0.955, 0.85), (0.955, 0.58)):
        for y in (-0.455, 0.455):
            P.append(box("bd_post", x - 0.045, x + 0.045, y - 0.045, y + 0.045, 0.0, h, w, 0.01))
            P.append(frustum("bd_cap", (x - 0.045, x + 0.045, y - 0.045, y + 0.045), (x - 0.025, x + 0.025, y - 0.025, y + 0.025), h, h + 0.04, w))
    for y in (-0.455, 0.455):
        P.append(box("bd_side", -0.91, 0.91, y - 0.035, y + 0.035, 0.20, 0.34, w, 0.008))
    P.append(box("bd_head_rail", -0.975, -0.935, -0.41, 0.41, 0.72, 0.80, w, 0.008))
    P.append(box("bd_head_panel", -0.968, -0.942, -0.41, 0.41, 0.34, 0.72, M["pine"], 0.005))
    P.append(box("bd_head_low", -0.975, -0.935, -0.41, 0.41, 0.30, 0.36, w, 0.006))
    P.append(box("bd_foot_panel", 0.942, 0.968, -0.41, 0.41, 0.28, 0.46, M["pine"], 0.005))
    P.append(box("bd_foot_rail", 0.935, 0.975, -0.41, 0.41, 0.46, 0.53, w, 0.008))
    mt = box("bd_mattress", -0.905, 0.905, -0.43, 0.43, 0.30, 0.48, M["linen"], 0.06); mt.modifiers["Bevel"].segments = 3
    P.append(mt)
    pl = blob("bd_pillow", (-0.74, 0, 0.51), (0.13, 0.30, 0.055), M["linen"], 0.04, 2); P.append(pl)
    fb = box("bd_blanket", 0.40, 0.86, -0.44, 0.44, 0.47, 0.50, M["blanket"], 0.012); P.append(fb)
    P.append(lathe("bd_roll", [(0.0, -0.42), (0.07, -0.42), (0.085, -0.40), (0.085, 0.40), (0.07, 0.42), (0.0, 0.42)], M["blanket"], segs=14, loc=(0.74, 0, 0.585), rot=(pi / 2, 0, 0)))
    return finish("rustic_bed", P)

def build_cupboard(M):
    w = M["oakw"]; ir = M["iron"]; P = []
    P.append(box("cb_plinth", -0.53, 0.53, -0.23, 0.25, 0.0, 0.10, w, 0.01))
    P.append(box("cb_body", -0.52, 0.52, -0.22, 0.25, 0.10, 1.72, M["pine"], 0.006))
    P.append(frustum("cb_cornice", (-0.52, 0.52, -0.22, 0.25), (-0.55, 0.55, -0.25, 0.25), 1.72, 1.79, w))
    P.append(box("cb_cap", -0.55, 0.55, -0.25, 0.25, 1.79, 1.85, w, 0.008))
    for s in (-1, 1):
        x0, x1 = (0.006, 0.50) if s > 0 else (-0.50, -0.006)
        P.append(box("cb_door", x0, x1, -0.25, -0.22, 0.13, 1.69, w, 0.006))
        for z0, z1 in ((0.22, 0.86), (0.96, 1.60)):
            P.append(box("cb_panel", x0 + 0.06, x1 - 0.06, -0.262, -0.249, z0, z1, M["pine"], 0.004))
        for z in (0.40, 1.42):
            xo = s * 0.50
            P.append(box("cb_hinge", min(xo, xo - s * 0.30), max(xo, xo - s * 0.30), -0.272, -0.249, z - 0.02, z + 0.02, ir))
            P.append(box("cb_hinge_side", min(xo, xo + s * 0.03), max(xo, xo + s * 0.03), -0.27, -0.10, z - 0.02, z + 0.02, ir))
        P.append(torus("cb_ring", 0.022, 0.005, ir, (s * 0.045, -0.277, 0.93), rot=(pi / 2, 0, 0), sx=1.0))
        P.append(box("cb_ringplate", s * 0.045 - 0.018, s * 0.045 + 0.018, -0.268, -0.249, 0.94, 0.985, ir))
    P.append(box("cb_latch", -0.07, 0.07, -0.268, -0.249, 1.02, 1.05, ir))
    return finish("wooden_cupboard", P)

def jug(name, M, loc, s=1.0):
    pr = [(0.0, 0.0), (0.05, 0.0), (0.075, 0.06), (0.08, 0.10), (0.062, 0.16), (0.032, 0.20), (0.028, 0.23), (0.037, 0.245), (0.03, 0.25), (0.0, 0.245)]
    o = lathe(name, [(r * s, z * s) for r, z in pr], M["clay"], segs=14, loc=loc)
    h = tube(name + "_h", [Vector(loc) + Vector(p) * s for p in ((0.028, 0, 0.22), (0.072, 0, 0.215), (0.088, 0, 0.17), (0.07, 0, 0.115))], [0.009 * s] * 4, M["clay"], 6)
    return [o, h]

def bottle(name, M, loc, s=1.0):
    pr = [(0.0, 0.0), (0.035, 0.0), (0.04, 0.012), (0.04, 0.15), (0.03, 0.18), (0.013, 0.21), (0.013, 0.255), (0.017, 0.262), (0.015, 0.272), (0.0, 0.272)]
    return lathe(name, [(r * s, z * s) for r, z in pr], M["bglass"], segs=12, loc=loc)

def build_shelf(M):
    w = M["oakw"]; P = []
    for s in (-1, 1):
        P.append(box("sh_side", min(s * 0.6, s * 0.56), max(s * 0.6, s * 0.56), -0.19, 0.19, 0.0, 1.65, w, 0.006))
    P.append(box("sh_back", -0.56, 0.56, 0.165, 0.185, 0.06, 1.61, M["pine"]))
    levels = [(0.06, 0.09), (0.48, 0.51), (0.90, 0.93), (1.32, 1.35), (1.61, 1.65)]
    for i, (a, b2) in enumerate(levels):
        x = 0.6 if i == 4 else 0.56
        P.append(box("sh_board%d" % i, -x, x, -0.19, 0.165, a, b2, w, 0.005))
    bm = [M["b_brown"], M["b_rust"], M["b_green"], M["b_ochre"]]
    # bottom shelf: two jugs + a crock
    P += jug("sh_jugA", M, (-0.36, -0.01, 0.09), 1.15); P += jug("sh_jugB", M, (-0.10, 0.0, 0.09), 0.95)
    P.append(lathe("sh_crock", [(0.0, 0.0), (0.09, 0.0), (0.10, 0.12), (0.085, 0.17), (0.09, 0.18), (0.0, 0.18)], M["clay"], segs=14, loc=(0.30, -0.01, 0.09)))
    # shelf 2: row of standing blank books + one leaning
    x = -0.52; z = 0.51
    for i, (th, h, d) in enumerate(((0.05, 0.25, 0.20), (0.04, 0.22, 0.18), (0.06, 0.27, 0.22), (0.045, 0.24, 0.19), (0.035, 0.21, 0.17), (0.055, 0.26, 0.21), (0.04, 0.23, 0.18))):
        P.append(box("sh_book%d" % i, x, x + th, -0.10, -0.10 + d, z, z + h, bm[i % 4], 0.004)); x += th + 0.004
    P.append(cbox("sh_bookLean", 0.045, 0.19, 0.24, bm[2], loc=(x + 0.07, -0.005, z + 0.115), rot=(0, radians(18), 0), bevel=0.004))
    P += jug("sh_jugC", M, (0.36, -0.02, 0.51), 1.0)
    # shelf 3: stacked books + bottles
    z = 0.93
    for i, (sx, sy, h) in enumerate(((0.30, 0.22, 0.05), (0.27, 0.20, 0.045), (0.24, 0.18, 0.04))):
        P.append(cbox("sh_stack%d" % i, sx, sy, h, bm[(i + 1) % 4], loc=(-0.33 + 0.01 * i, -0.01, z + h / 2 + sum(q[2] for q in ((0.30, 0.22, 0.05), (0.27, 0.20, 0.045))[:i])), rot=(0, 0, radians(4 * (i - 1))), bevel=0.004))
    for i, xx in enumerate((0.02, 0.13, 0.24)): P.append(bottle("sh_bottle%d" % i, M, (xx, -0.03 + 0.03 * (i % 2), z)))
    P += jug("sh_jugD", M, (0.42, -0.01, z), 0.8)
    # top shelf: bottles + standing books
    z = 1.35
    for i, xx in enumerate((-0.45, -0.35)): P.append(bottle("sh_bottleT%d" % i, M, (xx, -0.02, z), 0.85))
    x = 0.12
    for i, (th, h) in enumerate(((0.05, 0.22), (0.04, 0.20), (0.055, 0.23), (0.045, 0.21))):
        P.append(box("sh_bookT%d" % i, x, x + th, -0.09, 0.09, z, z + h, bm[(i + 3) % 4], 0.004)); x += th + 0.004
    P.append(cbox("sh_bookFlat", 0.22, 0.16, 0.045, bm[1], loc=(-0.12, -0.01, z + 0.0225), bevel=0.004))
    return finish("shelf_with_clutter", P, smooth_angle=45)

BAR = [(0.0, 0.035), (0.245, 0.035), (0.255, 0.0), (0.27, 0.0), (0.29, 0.2), (0.31, 0.425), (0.29, 0.65), (0.27, 0.85), (0.255, 0.85), (0.245, 0.815), (0.0, 0.815)]
def bar_r(z):
    pts = BAR[3:8]
    for (r0, z0), (r1, z1) in zip(pts, pts[1:]):
        if z0 <= z <= z1: return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return 0.27

def build_barrel(M):
    P = [lathe("br_body", BAR, M["staves"], segs=24)]
    for z in (0.07, 0.24, 0.575, 0.745):
        r = max(bar_r(z), bar_r(z + 0.035)) + 0.008
        P.append(disc("br_hoop", r, z, z + 0.035, M["iron"], segs=24))
    P.append(disc("br_bung", 0.026, 0.0, 0.025, M["oak"], segs=10, loc=(0, -0.298, 0.44), rot=(pi / 2, 0, 0)))
    P.append(disc("br_tap_plug", 0.03, 0.80, 0.83, M["oak"], segs=10, loc=(0.12, 0, 0)))
    return finish("wooden_barrel", P, smooth_angle=50)

def build_crate(M):
    """F3 (QC 2026-12-13): rebuilt so no two parts share a coplanar face or edge. Every abutting part is offset 2-5 mm
    (side battens sit 3 mm inside the corner-post faces, planks/lid planks/braces penetrate their neighbours instead of
    touching them), removing the old duplicate triangles / directed edges and coplanar overlaps at the lid rim."""
    p = M["pine"]; o = M["oakw"]; P = [box("cr_core", -0.355, 0.355, -0.355, 0.355, 0.02, 0.73, p)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            P.append(box("cr_corner", min(sx * 0.375, sx * 0.315), max(sx * 0.375, sx * 0.315), min(sy * 0.375, sy * 0.315), max(sy * 0.375, sy * 0.315), 0.0, 0.75, o, 0.006))
    for ang in (0, 90, 180, 270):
        R = Matrix.Rotation(radians(ang), 4, 'Z'); parts = []
        for z0, z1 in ((0.003, 0.065), (0.685, 0.747)): parts.append(box("cr_batten", -0.319, 0.319, -0.372, -0.348, z0, z1, o, 0.005))  # ends buried 4 mm inside corner posts, never coplanar with plank ends (+/-0.312)
        for i in range(4):
            x0 = -0.315 + i * 0.1575
            parts.append(box("cr_plank", x0 + 0.003, x0 + 0.1575 - 0.003, -0.36, -0.353, 0.058, 0.692, p))
        parts.append(cbox("cr_brace", 0.84, 0.022, 0.065, o, loc=(0, -0.3695, 0.375), rot=(0, radians(-45), 0), bevel=0.004))
        bpy.context.view_layer.update()
        for q in parts:
            q.matrix_world = R @ q.matrix_world; P.append(q)
    for i in range(4):
        y0 = -0.312 + i * 0.156
        P.append(box("cr_lid", -0.318, 0.318, y0 + 0.004, y0 + 0.156 - 0.004, 0.726, 0.738, p))
    for y0, y1 in ((-0.369, -0.322), (0.322, 0.369)):
        P.append(box("cr_lidbatten", -0.311, 0.311, y0, y1, 0.702, 0.753, o, 0.005))
    return finish("wooden_crate", P)

SACK = [(0.0, 0.0), (0.17, 0.0), (0.22, 0.06), (0.24, 0.25), (0.23, 0.45), (0.18, 0.58), (0.07, 0.66), (0.045, 0.68), (0.05, 0.71), (0.08, 0.755), (0.06, 0.78), (0.0, 0.775)]
SLUMP = [(0.0, 0.0), (0.20, 0.0), (0.26, 0.06), (0.28, 0.16), (0.25, 0.26), (0.16, 0.33), (0.06, 0.37), (0.045, 0.39), (0.05, 0.41), (0.075, 0.45), (0.05, 0.47), (0.0, 0.465)]
def sack(name, M, prof, s, loc, rot, neck_z, neck_r, sx=1.0, sy=0.88, seed=0.0):
    pr = [(r * s, z * s) for r, z in prof]
    a = lathe(name, pr, M["burlap"], segs=16, sx=sx, sy=sy); 
    for v in a.data.vertices:
        n = noise.noise_vector(v.co * 5.0 + Vector((seed, seed, seed))) * 0.018 * s
        if v.co.z < 0.004: n.z = 0
        v.co += n
    t = disc(name + "_twine", neck_r * s, neck_z * s, (neck_z + 0.028) * s, M["rope"], segs=12)
    t.scale = (sx, sy, 1)
    for o in (a, t): o.location = loc; o.rotation_euler = rot
    bpy.context.view_layer.update(); mz = min((a.matrix_world @ v.co).z for v in a.data.vertices)
    for o in (a, t): o.location.z -= mz - (-0.005)
    return [a, t]

def build_sacks(M):
    P = []
    P += sack("sk_up", M, SACK, 1.0, (-0.22, 0.08, 0), (0, 0, 0.3), 0.655, 0.058, seed=0.0)
    P += sack("sk_lean", M, SACK, 0.9, (0.25, 0.12, 0), (0, radians(-22), 0.6), 0.655, 0.058, seed=3.1)
    P += sack("sk_slump", M, SLUMP, 1.0, (0.05, -0.24, 0), (radians(80), 0, radians(-15)), 0.385, 0.058, sx=1.08, sy=0.62, seed=6.3)
    ob = finish("grain_sack_cluster", P, smooth_angle=60)
    return ob

def build_sconce(M):
    ir = M["iron"]; P = [box("sc_plate", -0.055, 0.055, -0.018, 0.0, 0.02, 0.32, ir, 0.004)]
    for z in (0.06, 0.28): P.append(disc("sc_rivet", 0.011, 0.0, 0.008, ir, segs=8, loc=(0, -0.018, z), rot=(pi / 2, 0, 0)))
    for s in (-1, 1):
        P.append(tube("sc_scroll", [(s * 0.05, -0.012, 0.30), (s * 0.09, -0.012, 0.31), (s * 0.115, -0.012, 0.28), (s * 0.10, -0.012, 0.25), (s * 0.075, -0.012, 0.26)], [0.008] * 5, ir, 6))
        P.append(tube("sc_scrollB", [(s * 0.05, -0.012, 0.04), (s * 0.09, -0.012, 0.03), (s * 0.115, -0.012, 0.06), (s * 0.10, -0.012, 0.09), (s * 0.075, -0.012, 0.08)], [0.008] * 5, ir, 6))
    a = Vector((0, -0.17, 0.0)); top = Vector((0, -0.29, 0.72)); d = (top - a).normalized()
    collar = a + d * 0.26; low = a + d * 0.07
    P.append(tube("sc_arm", [(0, -0.015, 0.22), (0, -0.08, 0.235), collar + Vector((0, 0.035, 0))], [0.011] * 3, ir, 8))
    P.append(tube("sc_brace", [(0, -0.015, 0.06), (0, -0.09, 0.07), low + Vector((0, 0.022, 0))], [0.009] * 3, ir, 8))
    P.append(tube("sc_collar", [collar - d * 0.025, collar + d * 0.025], [0.038, 0.038], ir, 12))
    P.append(tube("sc_cup", [low - d * 0.02, low + d * 0.02], [0.03, 0.03], ir, 10))
    hs = a + d * 0.53
    P.append(tube("sc_handle", [a, a + d * 0.25, hs], [0.017, 0.021, 0.024], M["oak"], 10))
    P.append(tube("sc_head", [hs - d * 0.01, hs + d * 0.04, hs + d * 0.10, hs + d * 0.15, hs + d * 0.19, top - d * 0.0], [0.03, 0.045, 0.05, 0.047, 0.036, 0.012], M["ember"], 12))
    return finish("wall_torch_sconce", P, wall_back=True, smooth_angle=50)

def build_lantern(M):
    ir = M["iron_forged"]; P = [box("ln_base", -0.13, 0.13, -0.13, 0.13, 0.0, 0.035, ir, 0.006),
                          box("ln_glass", -0.098, 0.098, -0.098, 0.098, 0.035, 0.34, M["amber_ripple"])]
    for sx in (-1, 1):
        for sy in (-1, 1):
            P.append(box("ln_post", sx * 0.11 - 0.014, sx * 0.11 + 0.014, sy * 0.11 - 0.014, sy * 0.11 + 0.014, 0.035, 0.36, ir))
    for z0, z1 in ((0.035, 0.06), (0.33, 0.36)):
        for ang in range(4):
            R = Matrix.Rotation(radians(90 * ang), 4, 'Z')
            q = box("ln_band", -0.11, 0.11, -0.112, -0.096, z0, z1, ir); q.matrix_world = R @ q.matrix_world; P.append(q)
    for ang in range(4):
        R = Matrix.Rotation(radians(90 * ang), 4, 'Z')
        q = box("ln_bar", -0.006, 0.006, -0.108, -0.096, 0.06, 0.33, ir); q.matrix_world = R @ q.matrix_world; P.append(q)
    P.append(frustum("ln_cap", (-0.125, 0.125, -0.125, 0.125), (-0.045, 0.045, -0.045, 0.045), 0.36, 0.46, ir))
    P.append(lathe("ln_vent", [(0.0, 0.455), (0.035, 0.455), (0.035, 0.49), (0.055, 0.49), (0.055, 0.505), (0.0, 0.52)], ir, segs=12))
    P.append(torus("ln_ring", 0.026, 0.0065, ir, (0, 0, 0.545), rot=(pi / 2, 0, 0)))
    P.append(torus("ln_link1", 0.016, 0.005, ir, (0, 0, 0.592), rot=(pi / 2, 0, pi / 2), sx=1.0, sz=1.5))
    P.append(torus("ln_link2", 0.016, 0.005, ir, (0, 0, 0.632), rot=(pi / 2, 0, 0), sx=1.0, sz=1.5))
    P.append(tube("ln_hook", [(0, 0, 0.645), (0, 0, 0.668), (0, -0.008, 0.684), (0, -0.022, 0.69), (0, -0.034, 0.683), (0, -0.038, 0.668), (0, -0.033, 0.658)], [0.0055] * 7, ir, 6))
    return finish("hanging_iron_lantern", P, smooth_angle=50)

BUILDERS = [("tavern-bench", build_bench), ("wooden-stool", build_stool), ("rustic-bed", build_bed), ("wooden-cupboard", build_cupboard),
            ("shelf-with-clutter", build_shelf), ("wooden-barrel", build_barrel), ("wooden-crate", build_crate), ("grain-sack-cluster", build_sacks),
            ("wall-torch-sconce", build_sconce), ("hanging-iron-lantern", build_lantern)]

def bake_named(ob, stem, tex_dir):
    paths = kitlib.bake_piece(ob, tex_dir, metal=0.0, rough=0.8)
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
    EXP, REN, TEX = os.path.join(ROOT, "exports"), os.path.join(ROOT, "renders"), os.path.join(ROOT, "exports", "textures")
    sc = reset(); M = pack_materials(build_materials())
    kc = bpy.data.collections.new("Kit_Pieces_AtOrigin"); sc.collection.children.link(kc)
    pieces, files = [], {}
    for stem, fn in BUILDERS:
        p = fn(M); pieces.append(p); files[p.name] = stem
        for c in p.users_collection: c.objects.unlink(p)
        kc.objects.link(p)
    rep = {"kit": KIT, "blender": bpy.app.version_string, "pieces": {}}
    for p in pieces:
        mn, mx = bounds(p)
        rep["pieces"][p.name] = {"file": files[p.name], "blender_verts": len(p.data.vertices), "tris": tris(p), "degenerate_tris": degenerate_count(p),
                                 "flip": flipped_report(p), "bbox_min": [round(x, 3) for x in mn], "bbox_max": [round(x, 3) for x in mx],
                                 "size_m": [round(mx[i] - mn[i], 3) for i in range(3)], "materials": [s.material.name for s in p.material_slots]}
    # ---- showcase: 2 rows x 5 columns; back row = tall items (+ render-only display posts), front row = low items
    P = {files[p.name]: p for p in pieces}
    back = ["rustic-bed", "wooden-cupboard", "shelf-with-clutter", "wall-torch-sconce", "hanging-iron-lantern"]
    front = ["tavern-bench", "wooden-stool", "wooden-crate", "wooden-barrel", "grain-sack-cluster"]
    sep = bpy.data.collections.new("Layout_Showcase"); sc.collection.children.link(sep)
    disp = bpy.data.collections.new("Display_RenderOnly"); sc.collection.children.link(disp)
    gap = 0.9; widths = [max(bounds(P[b])[1][0] - bounds(P[b])[0][0], bounds(P[f])[1][0] - bounds(P[f])[0][0], 0.7) for b, f in zip(back, front)]
    xs = []; x = 0.0
    for wd in widths: xs.append(x + wd / 2); x += wd + gap
    cx = (x - gap) / 2; xs = [v - cx for v in xs]
    YB, YF = 1.45, -1.25; showcase = []
    for i, (b, f) in enumerate(zip(back, front)):
        if b == "wall-torch-sconce":
            post = box("Display_SconcePost", xs[i] - 0.08, xs[i] + 0.08, YB - 0.08, YB + 0.08, 0.0, 1.95, M["display"], coll=disp)
            box("Display_SconceFoot", xs[i] - 0.22, xs[i] + 0.22, YB - 0.22, YB + 0.22, 0.0, 0.04, M["display"], coll=disp)
            showcase.append(instance(P[b], sep, (xs[i], YB - 0.08, 1.05), name=b))
        elif b == "hanging-iron-lantern":
            box("Display_GallowsPost", xs[i] - 0.06, xs[i] + 0.06, YB + 0.24, YB + 0.36, 0.0, 2.35, M["display"], coll=disp)
            box("Display_GallowsArm", xs[i] - 0.04, xs[i] + 0.04, YB - 0.12, YB + 0.36, 2.25, 2.33, M["display"], coll=disp)
            box("Display_GallowsFoot", xs[i] - 0.22, xs[i] + 0.22, YB + 0.08, YB + 0.52, 0.0, 0.04, M["display"], coll=disp)
            showcase.append(instance(P[b], sep, (xs[i], YB - 0.06 + 0.034, 2.25 - 0.69), name=b))
        else:
            showcase.append(instance(P[b], sep, (xs[i], YB, 0), name=b))
        showcase.append(instance(P[f], sep, (xs[i], YF, 0), name=f))
    fig = scale_figure(M, "ScaleFigure_1p8m", (xs[0] - widths[0] / 2 - 0.8, 0.1, 0), disp)
    setup_world(sc, M); kc.hide_render = True
    os.makedirs(REN, exist_ok=True); os.makedirs(EXP, exist_ok=True)
    allp = list(sep.objects) + list(disp.objects)
    cams = [("preview-iso-overview.png", setup_camera("Cam_Overview", world_points(allp), 36, 24, 1.07)),
            ("preview-alt-view.png", setup_camera("Cam_Alt", world_points(allp), 20, -16, 1.06))]
    close = [o for o in showcase if o.name in ("shelf-with-clutter", "wall-torch-sconce", "hanging-iron-lantern", "wooden-barrel", "grain-sack-cluster")]
    cams.append(("preview-closeup-detail.png", setup_camera("Cam_Closeup", world_points(close), 24, 14, 1.06)))
    colls = [kc, sep, disp]; on = [sep, disp]
    render_setup(sc, 20 if QUICK else 64)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + ".blend"))
    def rend(cam, path):
        for c in colls: c.hide_render = c not in on
        sc.camera = cam; sc.render.filepath = path; bpy.ops.render.render(write_still=True); print("RENDERED", path)
    if DO_RENDER:
        for fn, cam in cams: rend(cam, os.path.join(REN, fn))
    if DO_EXPORT:
        kc.hide_render = False; sep.hide_render = True; disp.hide_render = True
        rep["textures"] = {}
        for p in pieces: rep["textures"][p.name] = bake_named(p, files[p.name], TEX)
        render_setup(sc, 20 if QUICK else 48)
        if DO_RENDER: rend(cams[0][1], os.path.join(REN, "preview-baked-export-check.png"))
        rep["exports"] = {}
        for p in pieces: rep["exports"][p.name] = export_sel([p], os.path.join(EXP, files[p.name]))
        rep["exports"]["showcase"] = export_sel(showcase, os.path.join(EXP, KIT + "-showcase"))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + "-baked-export.blend"), copy=True)
    json.dump(rep, open(os.path.join(ROOT, "build_report.json"), "w"), indent=2)
    print("REPORT_JSON", json.dumps({k: (v["blender_verts"], v["tris"], v["degenerate_tris"], v["flip"], v["size_m"]) for k, v in rep["pieces"].items()}))

main()
