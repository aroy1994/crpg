"""
World Camp, Ruins & Study Pack (Wave 4, 65 pieces) - Blender 4.2.5 LTS build script. Personal CRPG kit for Anthony Roy (via Wesley). DRAFT.
Pack tag: world (generic world dressing). No Elder Age or Skarn faction motifs.
Run: /workspace/tools/blender --threads 4 --background --factory-startup --python build_world_camp_ruins_study.py -- [--render] [--export] [--quick]
1 BU = 1 m, Z up (exports Y up). Floor pieces: ground-centre pivot (bbox XY centre, min Z = 0). Wall props: back-centre pivot (back face at Y=0, mount
point Z=0, piece extends to -Y). Hanging cage: top-centre pivot at the top of the chain link (piece hangs below Z=0).
Common helpers (C1 clean_bmesh, mesh_checks, lights, bake, export) copied verbatim from the Wave 1 village script (itself from post-C1 Kit 7).
"""
# ============================================================== CLUTTER COMMON (copied from Kit 7 post-C1)
import bpy, bmesh, sys, os, json, math, random
from math import radians, pi, sin, cos
from mathutils import Vector, Matrix, Euler

ROOT = os.path.dirname(os.path.abspath(__file__))
EXP = os.path.join(ROOT, "exports"); TEX = os.path.join(EXP, "textures"); REN = os.path.join(ROOT, "renders")
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DO_RENDER = "--render" in argv
DO_EXPORT = "--export" in argv
QUICK = "--quick" in argv
ONLY = [a.split("=", 1)[1] for a in argv if a.startswith("--only=")]
THREADS = 4          # leave CPU for parallel jobs on the shared box
random.seed(11)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0
    sc.render.threads_mode = 'FIXED'; sc.render.threads = THREADS
    return sc

# ---------------------------------------------------------------- shader helpers
def MN(nt, op, a, b=None, clamp=False):
    n = nt.nodes.new("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
    for i, v in enumerate((a, b)):
        if v is None: continue
        if isinstance(v, (int, float)): n.inputs[i].default_value = v
        else: nt.links.new(v, n.inputs[i])
    return n.outputs[0]

def MR(nt, v, a, b, c, d, smooth=False):
    n = nt.nodes.new("ShaderNodeMapRange"); n.clamp = True
    if smooth: n.interpolation_type = 'SMOOTHSTEP'
    nt.links.new(v, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b
    n.inputs[3].default_value = c; n.inputs[4].default_value = d
    return n.outputs[0]

def MIXC(nt, fac, a, b, blend='MIX'):
    m = nt.nodes.new("ShaderNodeMix"); m.data_type = 'RGBA'; m.blend_type = blend
    fi = [s for s in m.inputs if s.identifier == "Factor_Float"][0]
    ai = [s for s in m.inputs if s.identifier == "A_Color"][0]
    bi = [s for s in m.inputs if s.identifier == "B_Color"][0]
    if isinstance(fac, float): fi.default_value = fac
    else: nt.links.new(fac, fi)
    for s, v in ((ai, a), (bi, b)):
        if isinstance(v, tuple): s.default_value = (v + (1.0,)) if len(v) == 3 else v
        else: nt.links.new(v, s)
    return [s for s in m.outputs if s.identifier == "Result_Color"][0]

def stone_material(name, axis='Z', radial=0, level=0.0, seam_w=0.006, base=(0.010, 0.019, 0.015)):
    """Seamless very dark green-black polished stone, faint pearly sheen (coat + thin film + sheen),
    procedural hairline seams in OBJECT space: radial seams around 'axis' (count) and level seams along it (spacing m).
    Seams darken colour and become a hairline groove (bump) -> baked into BaseColor + Normal maps."""
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sp = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(tc.outputs["Object"], sp.inputs[0])
    U, V, A = {'Z': ("X", "Y", "Z"), 'Y': ("X", "Z", "Y"), 'X': ("Y", "Z", "X")}[axis]
    u, v, a = sp.outputs[U], sp.outputs[V], sp.outputs[A]
    seam = None
    if radial > 0:
        ang = MN(nt, 'ARCTAN2', v, u)
        t = MN(nt, 'MULTIPLY', ang, radial / (2 * pi))
        d = MN(nt, 'ABSOLUTE', MN(nt, 'SUBTRACT', MN(nt, 'FRACT', MN(nt, 'ADD', t, 0.5)), 0.5))
        r = MN(nt, 'SQRT', MN(nt, 'ADD', MN(nt, 'MULTIPLY', u, u), MN(nt, 'MULTIPLY', v, v)))
        dist = MN(nt, 'MULTIPLY', MN(nt, 'MULTIPLY', d, r), 2 * pi / radial)
        seam = MR(nt, dist, 0.0, seam_w, 1.0, 0.0, True)
    if level > 0:
        d2 = MN(nt, 'ABSOLUTE', MN(nt, 'SUBTRACT', MN(nt, 'FRACT', MN(nt, 'ADD', MN(nt, 'DIVIDE', a, level), 0.5)), 0.5))
        dist2 = MN(nt, 'MULTIPLY', d2, level)
        s2 = MR(nt, dist2, 0.0, seam_w, 1.0, 0.0, True)
        seam = s2 if seam is None else MN(nt, 'MAXIMUM', seam, s2)
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 0.9
    nz.inputs["Detail"].default_value = 4.0; nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    nz2 = nt.nodes.new("ShaderNodeTexNoise"); nz2.inputs["Scale"].default_value = 2.6
    nz2.inputs["Detail"].default_value = 6.0; nt.links.new(tc.outputs["Object"], nz2.inputs["Vector"])
    mott = MR(nt, nz.outputs["Fac"], 0.3, 0.7, 0.8, 1.35)
    g = nt.nodes.new("ShaderNodeCombineColor")
    for i in range(3): nt.links.new(mott, g.inputs[i])
    col = MIXC(nt, 1.0, base, g.outputs[0], 'MULTIPLY')
    pearl = MR(nt, nz2.outputs["Fac"], 0.5, 0.75, 0.0, 0.35)          # faint pale pearly clouding
    col = MIXC(nt, pearl, col, (0.030, 0.040, 0.040))
    if seam is not None:
        col = MIXC(nt, MN(nt, 'MULTIPLY', seam, 0.85), col, (0.002, 0.003, 0.003))
        bump = nt.nodes.new("ShaderNodeBump"); bump.invert = True
        bump.inputs["Strength"].default_value = 0.6; bump.inputs["Distance"].default_value = 0.004
        nt.links.new(seam, bump.inputs["Height"]); nt.links.new(bump.outputs["Normal"], b.inputs["Normal"])
    nt.links.new(col, b.inputs["Base Color"])
    rough = MR(nt, nz2.outputs["Fac"], 0.3, 0.7, 0.16, 0.26)
    if seam is not None: rough = MN(nt, 'MAXIMUM', rough, MN(nt, 'MULTIPLY', seam, 0.6))
    nt.links.new(rough, b.inputs["Roughness"])
    b.inputs["Metallic"].default_value = 0.0
    b.inputs["Coat Weight"].default_value = 0.35; b.inputs["Coat Roughness"].default_value = 0.06
    b.inputs["Sheen Weight"].default_value = 0.18; b.inputs["Sheen Tint"].default_value = (0.78, 0.86, 0.84, 1)
    b.inputs["Thin Film Thickness"].default_value = 260.0; b.inputs["Thin Film IOR"].default_value = 1.45
    return m

def pale_stone_material(name):
    m = stone_material(name, base=(0.30, 0.32, 0.28))
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Coat Weight"].default_value = 0.1
    b.inputs["Thin Film Thickness"].default_value = 0.0
    return m

def emit_material(name, strength, color=(0.62, 0.82, 1.0)):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0.03, 0.045, 0.055, 1); b.inputs["Roughness"].default_value = 0.3
    b.inputs["Emission Color"].default_value = color + (1,); b.inputs["Emission Strength"].default_value = strength
    m["EMIT_STRENGTH"] = float(strength)
    return m

def simple_material(name, color, rough=0.8):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = color + (1,)
    b.inputs["Roughness"].default_value = rough
    return m

# ---------------------------------------------------------------- geometry helpers
def select_only(objs, active=None):
    for o in bpy.context.view_layer.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = active or objs[0]

def bm_to_obj(name, bm, mat, bevel=False):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    ob["bevel"] = bool(bevel)
    return ob

def lathe(name, prof, mat, segs=48, a0=0.0, a1=2 * pi, closed_loop=False, xform=None, bevel=False):
    """Revolve profile [(r, z)] about Z. closed_loop = profile is a closed band (ring);
    otherwise it runs axis->axis (points with r==0 become single pole verts). Partial arcs get end caps."""
    full = abs((a1 - a0) - 2 * pi) < 1e-6
    bm = bmesh.new(); n = segs if full else segs + 1
    poles = {}
    rows = []
    for i in range(n):
        a = a0 + (a1 - a0) * i / segs; ca, sa = cos(a), sin(a); row = []
        for j, (r, z) in enumerate(prof):
            if r < 1e-9:
                if j not in poles: poles[j] = bm.verts.new((0, 0, z))
                row.append(poles[j])
            else:
                row.append(bm.verts.new((r * ca, r * sa, z)))
        rows.append(row)
    P = len(prof); pairs = P if closed_loop else P - 1; cols = n if full else n - 1
    for i in range(cols):
        A = rows[i]; B = rows[(i + 1) % n]
        for j in range(pairs):
            j2 = (j + 1) % P; vs = []
            for vv in (A[j], B[j], B[j2], A[j2]):
                if vv not in vs: vs.append(vv)
            if len(vs) >= 3: bm.faces.new(vs)
    if not full:
        for row in (rows[0], rows[-1]):
            vs = []
            for vv in row:
                if vv not in vs: vs.append(vv)
            f = bm.faces.new(vs)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    if xform is not None: bmesh.ops.transform(bm, matrix=xform, verts=bm.verts[:])
    return bm_to_obj(name, bm, mat, bevel)

def sweep(name, path, prof, mat, closed_path=False, caps=True, vertical=False, normal=None, profs=None, bevel=False):
    """Sweep a 2D profile [(u, v)] along a 3D path. vertical: v = world Z, u horizontal (vertical cross-sections).
    normal: fixed u axis for planar closed paths (rings)."""
    bm = bmesh.new(); rows = []; N = len(path)
    for i, p in enumerate(path):
        p = Vector(p)
        if closed_path: t = (Vector(path[(i + 1) % N]) - Vector(path[i - 1])).normalized()
        else: t = (Vector(path[min(i + 1, N - 1)]) - Vector(path[max(i - 1, 0)])).normalized()
        if normal is not None:
            uu = Vector(normal).normalized(); vv = t.cross(uu).normalized()
        elif vertical:
            th = Vector((t.x, t.y, 0)).normalized(); uu = Vector((0, 0, 1)).cross(th).normalized(); vv = Vector((0, 0, 1))
        else:
            up = Vector((0, 0, 1)); uu = up.cross(t).normalized(); vv = t.cross(uu).normalized()
        pr = profs[i] if profs else prof
        rows.append([bm.verts.new(p + uu * a + vv * b) for (a, b) in pr])
    P = len(rows[0]); cols = N if closed_path else N - 1
    for i in range(cols):
        A = rows[i]; B = rows[(i + 1) % N]
        for j in range(P):
            j2 = (j + 1) % P; bm.faces.new([A[j], B[j], B[j2], A[j2]])
    if caps and not closed_path:
        bm.faces.new(rows[0][::-1]); bm.faces.new(rows[-1])
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    return bm_to_obj(name, bm, mat, bevel)

def oriented_box(name, c, U, V, W, hu, hv, hw, mat):
    bm = bmesh.new(); c, U, V, W = Vector(c), Vector(U), Vector(V), Vector(W)
    vs = [bm.verts.new(c + U * (su * hu) + V * (sv * hv) + W * (sw * hw)) for su in (-1, 1) for sv in (-1, 1) for sw in (-1, 1)]
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        bm.faces.new([vs[i] for i in f])
    return bm_to_obj(name, bm, mat)

def tri_areas(me):
    me.calc_loop_triangles()
    return [lt.area for lt in me.loop_triangles]

def clean_bmesh(bm, merge=1e-5, edge_min=2e-4, sliver=1e-6, passes=6):
    """QC C1 cleanup: merge coincident verts, collapse micro edges, dissolve degenerate faces,
    triangulate (beauty) and re-collapse until no triangle is under the sliver area (QC: degenerate < 1e-9 m2, sliver < 1e-6 m2)."""
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=merge)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=edge_min)
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')
    for _ in range(passes):
        bad = [f for f in bm.faces if f.calc_area() < sliver]
        if not bad: break
        # collapse the shortest edge of every sliver, then re-triangulate what changed
        edges = set()
        for f in bad:
            edges.add(min(f.edges, key=lambda e: e.calc_length()))
        bmesh.ops.collapse(bm, edges=[e for e in edges if e.is_valid])
        bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=edge_min)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3], quad_method='BEAUTY', ngon_method='BEAUTY')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')

def finalize(name, parts, bevel=0.0, smooth=35.0, uv_angle=55.0):
    """Bevel (angle-limited) flagged parts, join, recalc outward normals, single non-overlapping UVMap, smooth by angle."""
    for p in parts:
        if bevel > 0 and p.get("bevel"):
            m = p.modifiers.new("Bevel", 'BEVEL'); m.width = bevel; m.segments = 2
            m.limit_method = 'ANGLE'; m.angle_limit = radians(40)
    select_only(parts); bpy.ops.object.convert(target='MESH')
    if len(parts) > 1:
        select_only(parts); bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = name; ob.data.name = name
    bm = bmesh.new(); bm.from_mesh(ob.data)
    clean_bmesh(bm)   # QC C1: remove zero-area / sliver faces left by collinear-vertex ngons + angle-limited bevel
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.to_mesh(ob.data); bm.free()
    while ob.data.uv_layers: ob.data.uv_layers.remove(ob.data.uv_layers[0])
    ob.data.uv_layers.new(name="UVMap")
    select_only([ob]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=radians(uv_angle), island_margin=0.012, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(rotate=True, margin=0.006)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.shade_smooth_by_angle(angle=radians(smooth))
    if "bevel" in ob: del ob["bevel"]
    return ob

def move_to(ob, coll):
    for c in ob.users_collection: c.objects.unlink(ob)
    coll.objects.link(ob)

# ---------------------------------------------------------------- checks
def mesh_checks(ob, grid=256):
    me = ob.data
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    nonman = sum(1 for e in bm.edges if not e.is_manifold)
    seen = set(); shells = 0; inward = 0
    for f in bm.faces:
        if f.index in seen: continue
        shells += 1; vol = 0.0; stack = [f]; seen.add(f.index)
        while stack:
            g = stack.pop(); vs = [v.co for v in g.verts]
            for k in range(1, len(vs) - 1): vol += vs[0].dot(vs[k].cross(vs[k + 1])) / 6.0
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in seen: seen.add(h.index); stack.append(h)
        if vol < 0: inward += 1
    bm.free()
    uvl = me.uv_layers[0].data
    inb = all(0.0 <= d.uv.x <= 1.0 and 0.0 <= d.uv.y <= 1.0 for d in uvl)
    me.calc_loop_triangles()
    cnt = bytearray(grid * grid)
    for lt in me.loop_triangles:
        (ax, ay), (bx, by), (cx, cy) = [tuple(uvl[i].uv) for i in lt.loops]
        den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(den) < 1e-14: continue
        x0 = max(0, int(min(ax, bx, cx) * grid)); x1 = min(grid - 1, int(max(ax, bx, cx) * grid))
        y0 = max(0, int(min(ay, by, cy) * grid)); y1 = min(grid - 1, int(max(ay, by, cy) * grid))
        for gy in range(y0, y1 + 1):
            py = (gy + 0.5) / grid
            for gx in range(x0, x1 + 1):
                px = (gx + 0.5) / grid
                l1 = ((by - cy) * (px - cx) + (cx - bx) * (py - cy)) / den
                l2 = ((cy - ay) * (px - cx) + (ax - cx) * (py - cy)) / den
                if l1 > 1e-9 and l2 > 1e-9 and 1 - l1 - l2 > 1e-9:
                    k = gy * grid + gx
                    if cnt[k] < 255: cnt[k] += 1
    covered = sum(1 for c in cnt if c > 0); over = sum(1 for c in cnt if c > 1)
    bb = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    mn = [round(min(p[i] for p in bb), 3) for i in range(3)]; mx = [round(max(p[i] for p in bb), 3) for i in range(3)]
    ar = tri_areas(me)
    return {"verts": len(me.vertices), "polys": len(me.polygons), "tris": sum(len(p.vertices) - 2 for p in me.polygons),
            "degenerate_tris_lt_1e-9": sum(1 for a in ar if a < 1e-9), "sliver_tris_lt_1e-6": sum(1 for a in ar if 1e-9 <= a < 1e-6),
            "min_tri_area": min(ar) if ar else None,
            "nonmanifold_edges": nonman, "shells": shells, "inward_shells": inward,
            "uv_layers": [u.name for u in me.uv_layers], "uv_in_0_1": inb,
            "uv_coverage_pct": round(100.0 * covered / (grid * grid), 1), "uv_overlap_cells": over,
            "bbox_min": mn, "bbox_max": mx, "dims_m": [round(mx[i] - mn[i], 3) for i in range(3)],
            "materials": [s.material.name for s in ob.material_slots]}

# ---------------------------------------------------------------- scene, lights, cameras, renders
def scale_figure(M, name, loc, coll):
    """Plain 1.8 m mannequin silhouette (no face), same as the ravenhold kit."""
    def fr(nm, b, t, z0, z1):
        bm = bmesh.new()
        vs = [bm.verts.new((x, y, z0)) for (x, y) in ((b[0], b[2]), (b[1], b[2]), (b[1], b[3]), (b[0], b[3]))]
        vs += [bm.verts.new((x, y, z1)) for (x, y) in ((t[0], t[2]), (t[1], t[2]), (t[1], t[3]), (t[0], t[3]))]
        for f in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            bm.faces.new([vs[i] for i in f])
        return bm_to_obj(nm, bm, M["figure"])
    parts = [fr(name + "_legs", (-0.17, 0.17, -0.12, 0.12), (-0.2, 0.2, -0.13, 0.13), 0.0, 0.9),
             fr(name + "_torso", (-0.2, 0.2, -0.13, 0.13), (-0.25, 0.25, -0.14, 0.14), 0.9, 1.52),
             fr(name + "_neck", (-0.06, 0.06, -0.06, 0.06), (-0.06, 0.06, -0.06, 0.06), 1.50, 1.58)]
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.115)
    bmesh.ops.translate(bm, verts=bm.verts[:], vec=(0, 0, 1.685)); parts.append(bm_to_obj(name + "_head", bm, M["figure"]))
    select_only(parts); bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = name
    move_to(ob, coll); ob.location = loc
    return ob

def world_points(objs):
    bpy.context.view_layer.update(); pts = []
    for o in objs:
        if o.type == 'MESH':
            for c in o.bound_box: pts.append(o.matrix_world @ Vector(c))
    return pts

def setup_camera(name, pts, elev, azim, margin=1.10, aspect=16 / 9, shift=(0, 0)):
    cam_d = bpy.data.cameras.new(name); cam_d.type = 'ORTHO'; cam_d.clip_end = 1000
    cam = bpy.data.objects.new(name, cam_d); bpy.context.scene.collection.objects.link(cam)
    rot = Euler((radians(90 - elev), 0, radians(azim)))
    m = rot.to_matrix(); right, up, back = m.col[0], m.col[1], m.col[2]
    us = [p.dot(right) for p in pts]; vs = [p.dot(up) for p in pts]; ws = [p.dot(back) for p in pts]
    uc, vc = (max(us) + min(us)) / 2, (max(vs) + min(vs)) / 2
    du, dv = max(us) - min(us), max(vs) - min(vs)
    cam.location = right * (uc + shift[0]) + up * (vc + shift[1]) + back * (max(ws) + 80)
    cam.rotation_euler = rot
    cam_d.ortho_scale = max(du, dv * aspect) * margin
    return cam

def setup_world_and_lights(sc, M, world_strength=0.55):
    w = bpy.data.worlds.new("World"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.20, 0.20, 0.21, 1); bg.inputs[1].default_value = world_strength
    fl = bpy.data.meshes.new("Backdrop"); bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=200); bm.to_mesh(fl); bm.free()
    flo = bpy.data.objects.new("Backdrop_MidGrey", fl); sc.collection.objects.link(flo); fl.materials.append(M["floor"])
    def light(name, energy, direction, color=(1, 1, 1), angle=None):
        d = bpy.data.lights.new(name, 'SUN'); d.energy = energy; d.color = color
        if angle is not None: d.angle = radians(angle)
        o = bpy.data.objects.new(name, d); sc.collection.objects.link(o)
        o.rotation_euler = Vector(direction).to_track_quat('Z', 'Y').to_euler()
        return o
    light("Key_Sun", 3.6, (-0.55, -1.0, 1.25), color=(1.0, 0.96, 0.90), angle=8.0)
    light("Fill_Sun", 1.1, (1.0, -0.35, 0.6), color=(0.82, 0.88, 1.0), angle=20.0)
    light("Rim_Sun", 1.6, (0.4, 1.0, 0.8), color=(0.85, 0.9, 1.0), angle=10.0)
    return flo

def setup_render(sc, exposure=0.0):
    r = sc.render; r.engine = 'CYCLES'; r.resolution_x = 1600; r.resolution_y = 900; r.resolution_percentage = 100
    r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'; r.film_transparent = False
    sc.cycles.device = 'CPU'; sc.cycles.samples = 16 if QUICK else 40
    sc.cycles.use_denoising = True
    try: sc.cycles.denoiser = 'OPENIMAGEDENOISE'
    except Exception: pass
    sc.cycles.max_bounces = 6
    sc.view_settings.view_transform = 'AgX'
    try: sc.view_settings.look = 'AgX - Medium High Contrast'
    except Exception: pass
    sc.view_settings.exposure = exposure

def render_to(sc, cam, fname, colls_on, all_colls):
    if ONLY and not any(o in fname for o in ONLY): return
    for c in all_colls: c.hide_render = c not in colls_on
    sc.camera = cam; sc.render.filepath = os.path.join(REN, fname)
    bpy.ops.render.render(write_still=True); print("RENDERED", fname)

# ---------------------------------------------------------------- bake + export + verify
def bake_piece(sc, ob, base, size=1024):
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 1; sc.cycles.use_denoising = False   # colour/normal/emit passes are noise-free at 1 sample
    strengths = [s.material.get("EMIT_STRENGTH", 0.0) for s in ob.material_slots]
    has_emit = max(strengths + [0.0]) > 0; emit_strength = max(strengths + [0.0])
    kinds = ["BaseColor", "Normal"] + (["Emissive"] if has_emit else [])
    mats = []
    for i, slot in enumerate(ob.material_slots):
        m = slot.material.copy(); m.name = slot.material.name + "__bake_" + ob.name
        ob.material_slots[i].material = m; mats.append(m)
        if m.get("EMIT_STRENGTH"): m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 1.0
    os.makedirs(TEX, exist_ok=True); paths = {}
    for k in kinds:
        img = bpy.data.images.new("T_%s_%s" % (base, k), size, size, alpha=False)
        if k == "Normal": img.colorspace_settings.name = 'Non-Color'
        for m in mats:
            n = m.node_tree.nodes.new("ShaderNodeTexImage"); n.image = img
            for nn in m.node_tree.nodes: nn.select = False
            n.select = True; m.node_tree.nodes.active = n
        select_only([ob])
        if k == "BaseColor": bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, margin=8, use_clear=True)
        elif k == "Normal": bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', margin=8, use_clear=True)
        else: bpy.ops.object.bake(type='EMIT', margin=8, use_clear=True)
        fp = os.path.join(TEX, img.name + ".png"); img.filepath_raw = fp; img.file_format = 'PNG'; img.save(); paths[k] = fp
    em = bpy.data.materials.new("M_" + base); em.use_nodes = True; nt = em.node_tree; b = nt.nodes["Principled BSDF"]
    def tex(k):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images["T_%s_%s" % (base, k)]; return t
    nt.links.new(tex("BaseColor").outputs["Color"], b.inputs["Base Color"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tex("Normal").outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    if has_emit:
        nt.links.new(tex("Emissive").outputs["Color"], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = emit_strength
    b.inputs["Roughness"].default_value = 0.28; b.inputs["Metallic"].default_value = 0.0
    ob.data.materials.clear(); ob.data.materials.append(em)
    for p in ob.data.polygons: p.material_index = 0
    return {"textures": paths, "emission_strength": emit_strength}

def export_sel(objs, base):
    select_only(objs)
    bpy.ops.export_scene.gltf(filepath=base + ".glb", export_format='GLB', use_selection=True,
                              export_apply=True, export_yup=True, export_materials='EXPORT')
    bpy.ops.export_scene.fbx(filepath=base + ".fbx", use_selection=True, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             object_types={'MESH', 'EMPTY'}, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                             path_mode='COPY', embed_textures=True, bake_space_transform=False, add_leaf_bones=False)
    return [base + ".glb", base + ".fbx"]

def verify_exports(files):
    """Re-import every export in an empty scene; report hierarchy, transforms, bounds, tris, UVs and textures."""
    out = {}
    for f in files:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        if f.endswith(".glb"): bpy.ops.import_scene.gltf(filepath=f)
        else: bpy.ops.import_scene.fbx(filepath=f)
        bpy.context.view_layer.update(); objs = []
        for o in sorted(bpy.context.scene.objects, key=lambda x: x.name):
            d = {"name": o.name, "type": o.type, "parent": o.parent.name if o.parent else None,
                 "world_loc": [round(x, 3) for x in o.matrix_world.translation]}
            if o.type == 'MESH':
                pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
                d["bbox_min"] = [round(min(p[i] for p in pts), 3) for i in range(3)]
                d["bbox_max"] = [round(max(p[i] for p in pts), 3) for i in range(3)]
                d["tris"] = sum(len(p.vertices) - 2 for p in o.data.polygons)
                o.data.transform(o.matrix_world); ar = tri_areas(o.data); o.data.transform(o.matrix_world.inverted())
                d["degenerate_tris_lt_1e-9"] = sum(1 for a in ar if a < 1e-9); d["sliver_tris_lt_1e-6"] = sum(1 for a in ar if 1e-9 <= a < 1e-6)
                d["min_tri_area"] = min(ar) if ar else None
                d["mesh_check"] = {k: v for k, v in mesh_checks(o).items() if k in ("nonmanifold_edges", "inward_shells", "uv_in_0_1", "uv_overlap_cells", "uv_layers")}
                d["uv_layers"] = [u.name for u in o.data.uv_layers]
                imgs = set()
                for s in o.material_slots:
                    if s.material and s.material.use_nodes:
                        for n in s.material.node_tree.nodes:
                            if n.type == 'TEX_IMAGE' and n.image:
                                imgs.add("%s %dx%d" % (n.image.name, n.image.size[0], n.image.size[1]))
                d["images"] = sorted(imgs)
            objs.append(d)
        out[os.path.basename(f)] = objs
    return out
# ============================================================== END CLUTTER COMMON


# ---- shared material + geometry helpers (copied from Wave 1 village script)
def _sep(nt):
    tc = nt.nodes.new("ShaderNodeTexCoord"); sp = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Object"], sp.inputs[0]); return tc, sp

def _noise(nt, tc, scale, detail=5.0):
    n = nt.nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = detail
    nt.links.new(tc.outputs["Object"], n.inputs["Vector"]); return n.outputs["Fac"]

def seams(nt, sp, axis, radial, level, stagger, w):
    U, V, A = {'Z': ("X", "Y", "Z"), 'Y': ("X", "Z", "Y"), 'X': ("Y", "Z", "X")}[axis]
    u, v, a = sp.outputs[U], sp.outputs[V], sp.outputs[A]
    seam = None
    if level > 0:
        d2 = MN(nt, 'ABSOLUTE', MN(nt, 'SUBTRACT', MN(nt, 'FRACT', MN(nt, 'ADD', MN(nt, 'DIVIDE', a, level), 0.5)), 0.5))
        seam = MR(nt, MN(nt, 'MULTIPLY', d2, level), 0.0, w, 1.0, 0.0, True)
    if radial > 0:
        t = MN(nt, 'MULTIPLY', MN(nt, 'ARCTAN2', v, u), radial / (2 * pi))
        if stagger and level > 0:
            row = MN(nt, 'FLOOR', MN(nt, 'DIVIDE', a, level))
            t = MN(nt, 'ADD', t, MN(nt, 'MULTIPLY', MN(nt, 'MODULO', row, 2.0), 0.5))
        d = MN(nt, 'ABSOLUTE', MN(nt, 'SUBTRACT', MN(nt, 'FRACT', MN(nt, 'ADD', t, 0.5)), 0.5))
        r = MN(nt, 'SQRT', MN(nt, 'ADD', MN(nt, 'MULTIPLY', u, u), MN(nt, 'MULTIPLY', v, v)))
        s = MR(nt, MN(nt, 'MULTIPLY', MN(nt, 'MULTIPLY', d, r), 2 * pi / radial), 0.0, w, 1.0, 0.0, True)
        seam = s if seam is None else MN(nt, 'MAXIMUM', seam, s)
    return seam

def proc_material(name, c1, c2, rough=(0.75, 0.92), nscale=3.0, wave=None, wscale=6.0, wdist=6.0, axis='Z', radial=0, level=0,
                  stagger=False, seam_w=0.004, moss=0.0, rust=0.0, bump=0.35, dark=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    tc, sp = _sep(nt)
    n1 = _noise(nt, tc, nscale, 6.0); n2 = _noise(nt, tc, nscale * 8.0, 4.0)
    col = MIXC(nt, MR(nt, n1, 0.3, 0.7, 0.0, 1.0), c1, c2)
    h = MN(nt, 'MULTIPLY', n2, 0.5)
    dk = dark or tuple(x * 0.55 for x in c1)
    if wave:
        wv = nt.nodes.new("ShaderNodeTexWave"); wv.wave_type = 'BANDS'; wv.bands_direction = wave
        wv.inputs["Scale"].default_value = wscale; wv.inputs["Distortion"].default_value = wdist; wv.inputs["Detail"].default_value = 3.0
        nt.links.new(tc.outputs["Object"], wv.inputs["Vector"])
        g = MR(nt, wv.outputs["Fac"], 0.55, 0.95, 0.0, 0.5)
        col = MIXC(nt, g, col, dk); h = MN(nt, 'ADD', h, MN(nt, 'MULTIPLY', g, -0.6))
    if rust > 0:
        n3 = _noise(nt, tc, 7.0, 6.0)
        col = MIXC(nt, MR(nt, n3, 0.58, 0.72, 0.0, rust), col, (0.15, 0.072, 0.034))
    if moss > 0:
        geo = nt.nodes.new("ShaderNodeNewGeometry"); gs = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(geo.outputs["Normal"], gs.inputs[0])
        n4 = _noise(nt, tc, 2.2, 5.0)
        mf = MN(nt, 'MULTIPLY', MR(nt, gs.outputs["Z"], 0.35, 0.9, 0.0, 1.0), MR(nt, n4, 0.45, 0.62, 0.0, moss))
        col = MIXC(nt, mf, col, (0.055, 0.075, 0.030))
    seam = seams(nt, sp, axis, radial, level, stagger, seam_w) if (radial or level) else None
    if seam is not None:
        col = MIXC(nt, MN(nt, 'MULTIPLY', seam, 0.8), col, tuple(x * 0.3 for x in c1)); h = MN(nt, 'SUBTRACT', h, seam)
    bn = nt.nodes.new("ShaderNodeBump"); bn.inputs["Strength"].default_value = bump; bn.inputs["Distance"].default_value = 0.004
    nt.links.new(h, bn.inputs["Height"]); nt.links.new(bn.outputs["Normal"], b.inputs["Normal"])
    nt.links.new(col, b.inputs["Base Color"])
    nt.links.new(MR(nt, n2, 0.3, 0.7, rough[0], rough[1]), b.inputs["Roughness"])
    b.inputs["Metallic"].default_value = 0.0      # metallic 0 so the Cycles diffuse-colour bake keeps the iron colour
    return m

def ember_material(name, strength):
    m = proc_material(name, (0.09, 0.030, 0.012), (0.03, 0.018, 0.012), rough=(0.7, 0.9), nscale=10.0)
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]; tc = [n for n in nt.nodes if n.type == 'TEX_COORD'][0]
    nz = _noise(nt, tc, 14.0, 3.0)
    nt.links.new(MIXC(nt, MR(nt, nz, 0.35, 0.7, 0.0, 1.0), (0.55, 0.07, 0.01), (1.0, 0.36, 0.05)), b.inputs["Emission Color"])
    b.inputs["Emission Strength"].default_value = strength; m["EMIT_STRENGTH"] = float(strength)
    return m

def basis(axis):
    a = Vector(axis).normalized(); h = Vector((1, 0, 0)) if abs(a.x) < 0.9 else Vector((0, 1, 0))
    u = a.cross(h).normalized(); v = a.cross(u)
    return u, v, a

def rod(name, p0, p1, r0, r1, mat, segs=10, ch=0.0):
    p0, p1 = Vector(p0), Vector(p1); d = p1 - p0; L = d.length
    prof = [(0, 0), (r0, 0), (r1, L), (0, L)] if ch <= 0 else [(0, 0), (r0 - ch, 0), (r0, ch), (r1, L - ch), (r1 - ch, L), (0, L)]
    u, v, a = basis(d); R = Matrix((u, v, a)).transposed().to_4x4()
    return lathe(name, prof, mat, segs, xform=Matrix.Translation(p0) @ R)

def _circle_path(center, axis, R, segs):
    u, v, a = basis(axis); c = Vector(center)
    return [c + u * (R * cos(2 * pi * i / segs)) + v * (R * sin(2 * pi * i / segs)) for i in range(segs)], a

def band(name, center, axis, R, w, h, mat, segs=48):
    path, a = _circle_path(center, axis, R, segs)
    return sweep(name, path, [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)], mat, closed_path=True, normal=a)

def ring(name, center, axis, R, r, mat, segs=32, ps=8):
    path, a = _circle_path(center, axis, R, segs)
    return sweep(name, path, [(r * cos(2 * pi * k / ps), r * sin(2 * pi * k / ps)) for k in range(ps)], mat, closed_path=True, normal=a)

def box(name, c, size, mat, rot=(0, 0, 0), bevel=True):
    R = Euler(tuple(radians(x) for x in rot)).to_matrix()
    ob = oriented_box(name, c, R.col[0], R.col[1], R.col[2], size[0] / 2, size[1] / 2, size[2] / 2, mat)
    ob["bevel"] = bool(bevel); return ob

def prism(name, pts, depth, mat, xf, bevel=False):
    bm = bmesh.new()
    bot = [bm.verts.new((x, y, -depth / 2)) for x, y in pts]; top = [bm.verts.new((x, y, depth / 2)) for x, y in pts]
    bm.faces.new(bot[::-1]); bm.faces.new(top); n = len(pts)
    for i in range(n):
        j = (i + 1) % n; bm.faces.new([bot[i], bot[j], top[j], top[i]])
    bmesh.ops.transform(bm, matrix=xf, verts=bm.verts[:])
    return bm_to_obj(name, bm, mat, bevel)

def rock(name, c, size, mat, subd=2, jit=0.12, rz=0.0, clamp=True):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=subd, radius=1.0)
    for v in bm.verts:
        k = 1.0 + random.uniform(-jit, jit)
        v.co = Vector((v.co.x * size[0] / 2 * k, v.co.y * size[1] / 2 * k, v.co.z * size[2] / 2 * k))
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c)) @ Matrix.Rotation(radians(rz), 4, 'Z'), verts=bm.verts[:])
    if clamp:
        for v in bm.verts:
            if v.co.z < 0.0: v.co.z = 0.0
    return bm_to_obj(name, bm, mat)

def ground_z(ob):
    """Pivot rule: footprint centre stays at the design origin; drop/raise so min Z = 0 (sits on the ground)."""
    mz = min(v.co.z for v in ob.data.vertices)
    if abs(mz) > 1e-7: ob.data.transform(Matrix.Translation((0, 0, -mz)))
    return round(-mz, 5)


# ============================================================== END WAVE4 COMMON

# ============================================================== WAVE 4: WORLD CAMP, RUINS & STUDY
KIT = "world-camp-ruins-study"
random.seed(41)
SAMPLES = 12 if QUICK else 22
TEXSIZE = 512

def flame_material(name, strength=5.0, col=(1.0, 0.48, 0.14)):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0.85, 0.55, 0.25, 1); b.inputs["Roughness"].default_value = 0.6
    b.inputs["Emission Color"].default_value = col + (1,); b.inputs["Emission Strength"].default_value = strength
    m["EMIT_STRENGTH"] = float(strength); return m

def build_materials():
    WD1, WD2 = (0.135, 0.090, 0.055), (0.20, 0.185, 0.165)
    return {
        "wood_v": proc_material("M_Timber_V", WD1, WD2, wave='X', wscale=5.0, moss=0.2),
        "wood_h": proc_material("M_Timber_H", WD1, WD2, wave='Z', wscale=5.0, moss=0.15),
        "oak": proc_material("M_DarkOak", (0.11, 0.07, 0.04), (0.16, 0.11, 0.07), wave='Z', wscale=6.0),
        "plank": proc_material("M_Planks", (0.15, 0.095, 0.055), (0.20, 0.16, 0.11), wave='Z', wscale=4.0, axis='X', level=0.19, seam_w=0.003),
        "bark": proc_material("M_Bark", (0.075, 0.055, 0.038), (0.12, 0.10, 0.075), wave='Z', wscale=14.0, wdist=12.0, bump=0.6, moss=0.3),
        "iron": proc_material("M_ForgedIron", (0.040, 0.040, 0.042), (0.060, 0.058, 0.055), rough=(0.5, 0.7), nscale=6.0, rust=0.55, bump=0.3),
        "brass": proc_material("M_MutedBrass", (0.30, 0.22, 0.09), (0.21, 0.16, 0.08), rough=(0.4, 0.6), nscale=6.0, rust=0.2, bump=0.15),
        "stone": proc_material("M_CutStone", (0.29, 0.28, 0.25), (0.19, 0.19, 0.17), nscale=4.0, moss=0.35, bump=0.5),
        "stone_moss": proc_material("M_MossyStone", (0.25, 0.24, 0.215), (0.16, 0.155, 0.14), nscale=3.0, moss=0.9, bump=0.6),
        "rubble": proc_material("M_RubbleStone", (0.24, 0.23, 0.21), (0.14, 0.135, 0.125), nscale=6.0, moss=0.3, bump=0.7),
        "canvas": proc_material("M_WornCanvas", (0.42, 0.39, 0.32), (0.33, 0.31, 0.26), wave='DIAGONAL', wscale=30.0, wdist=1.0, bump=0.2),
        "wool": proc_material("M_WoolMuted", (0.10, 0.14, 0.08), (0.16, 0.15, 0.11), nscale=8.0, bump=0.3),
        "leather": proc_material("M_Leather", (0.17, 0.09, 0.045), (0.12, 0.07, 0.04), nscale=9.0, bump=0.25),
        "leather_g": proc_material("M_LeatherGreen", (0.06, 0.09, 0.06), (0.05, 0.065, 0.045), nscale=9.0, bump=0.25),
        "leather_r": proc_material("M_LeatherOxblood", (0.16, 0.055, 0.04), (0.11, 0.045, 0.035), nscale=9.0, bump=0.25),
        "paper": proc_material("M_Parchment", (0.55, 0.50, 0.40), (0.47, 0.42, 0.32), nscale=5.0, bump=0.1),
        "wax": proc_material("M_CreamWax", (0.70, 0.64, 0.50), (0.62, 0.57, 0.45), nscale=4.0, bump=0.05),
        "cork": proc_material("M_Cork", (0.35, 0.25, 0.15), (0.28, 0.20, 0.12), nscale=20.0, bump=0.4),
        "rope": proc_material("M_Hemp", (0.36, 0.29, 0.17), (0.27, 0.21, 0.12), wave='DIAGONAL', wscale=38.0, wdist=1.0, bump=0.6),
        "stoneware": proc_material("M_Stoneware", (0.07, 0.065, 0.06), (0.10, 0.09, 0.08), rough=(0.4, 0.6), nscale=6.0, bump=0.1),
        "feather": proc_material("M_Feather", (0.60, 0.60, 0.57), (0.48, 0.47, 0.44), wave='X', wscale=40.0, bump=0.2),
        "glass_amber": proc_material("M_GlassAmber", (0.45, 0.24, 0.06), (0.38, 0.20, 0.05), rough=(0.05, 0.15), nscale=3.0, bump=0.02),
        "glass_green": proc_material("M_GlassGreen", (0.12, 0.22, 0.10), (0.10, 0.18, 0.08), rough=(0.05, 0.15), nscale=3.0, bump=0.02),
        "glass_clear": proc_material("M_GlassSmoky", (0.33, 0.33, 0.31), (0.27, 0.27, 0.26), rough=(0.05, 0.15), nscale=3.0, bump=0.02),
        "water": proc_material("M_Water", (0.015, 0.025, 0.022), (0.02, 0.03, 0.028), rough=(0.05, 0.12), bump=0.05),
        "char": proc_material("M_Charcoal", (0.022, 0.020, 0.018), (0.06, 0.055, 0.05), wave='Z', wscale=16.0, bump=0.6),
        "ember": ember_material("M_Embers", 2.5),
        "flame": flame_material("M_Flame", 5.0),
        "lantern": flame_material("M_LanternGlass", 2.5, (1.0, 0.55, 0.18)),
        "floor": simple_material("M_Floor", (0.18, 0.18, 0.185), 0.8),
        "display": simple_material("M_DisplayWall_RenderOnly", (0.11, 0.11, 0.115), 0.85),
        "figure": simple_material("M_Figure", (0.035, 0.035, 0.038), 0.7)}

def boost_bump(M):
    """F7: stronger procedural relief before the 512 px tangent-space Normal bake."""
    for k, m in M.items():
        if not m.use_nodes: continue
        for n in m.node_tree.nodes:
            if n.type == 'BUMP':
                glass = k.startswith("glass") or k in ("water",)
                n.inputs["Strength"].default_value = 1.0
                n.inputs["Distance"].default_value = BUMP_DIST * (2.5 if glass else (4.0 if k in ("stone", "stone_moss", "rubble") else 1.0))   # stone pitting needs more height
    return M
BUMP_DIST = 0.015

# ---------------------------------------------------------------- small helpers
def T(v): return Matrix.Translation(Vector(v))
def RX(d): return Matrix.Rotation(radians(d), 4, 'X')
def RY(d): return Matrix.Rotation(radians(d), 4, 'Y')
def RZ(d): return Matrix.Rotation(radians(d), 4, 'Z')
def cyl(n, c, r, h, mat, segs=16, r2=None):
    r2 = r if r2 is None else r2
    return lathe(n, [(0, 0), (r, 0), (r2, h), (0, h)], mat, segs, xform=T(c))
def lat(n, prof, mat, c=(0, 0, 0), segs=20, rz=0.0):
    return lathe(n, prof, mat, segs, xform=T(c) @ RZ(rz))
def ball(n, c, size, mat, subd=2): return rock(n, c, size, mat, subd=subd, jit=0.0, clamp=False)
def ellipsoid(n, c, d, size, mat, subd=2):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=subd, radius=1.0)
    bmesh.ops.scale(bm, vec=(size[0] / 2, size[1] / 2, size[2] / 2), verts=bm.verts[:])
    q = Vector((1, 0, 0)).rotation_difference(Vector(d).normalized())
    bmesh.ops.transform(bm, matrix=T(c) @ q.to_matrix().to_4x4(), verts=bm.verts[:])
    return bm_to_obj(n, bm, mat)
def prism_xz(n, pts, depth, mat, c=(0, 0, 0), ry=0.0, rz=0.0, bevel=False):
    return prism(n, pts, depth, mat, T(c) @ RZ(rz) @ RY(ry) @ RX(90), bevel)
def prism_xy(n, pts, depth, mat, c=(0, 0, 0), rx=0.0, ry=0.0, rz=0.0, bevel=True):
    return prism(n, pts, depth, mat, T(c) @ RZ(rz) @ RY(ry) @ RX(rx) @ T((0, 0, depth / 2)), bevel)
def sit(ob, z=0.0):
    mz = min(v.co.z for v in ob.data.vertices); ob.data.transform(T((0, 0, z - mz))); return ob
def center_xy(ob):
    xs = [v.co.x for v in ob.data.vertices]; ys = [v.co.y for v in ob.data.vertices]
    ob.data.transform(T((-(min(xs) + max(xs)) / 2, -(min(ys) + max(ys)) / 2, 0)))
SQ = lambda w, h: [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]
OCT = lambda r: [(r * cos(2 * pi * k / 8), r * sin(2 * pi * k / 8)) for k in range(8)]

def fluted(n, R, L, mat, flutes=16, segs=64, depth=0.035, a0=0.0, a1=2 * pi, xf=None):
    full = abs(a1 - a0 - 2 * pi) < 1e-6; bm = bmesh.new(); rows = []
    cnt = segs if full else segs + 1
    for z in (0.0, L):
        row = []
        for i in range(cnt):
            a = a0 + (a1 - a0) * i / segs; r = R * (1 - depth * abs(sin(flutes * a / 2)))
            row.append(bm.verts.new((r * cos(a), r * sin(a), z)))
        if not full: row.append(bm.verts.new((0, 0, z)))
        rows.append(row)
    N = len(rows[0])
    for i in range(N if full else N):
        j = (i + 1) % N
        bm.faces.new([rows[0][i], rows[0][j], rows[1][j], rows[1][i]])
    bm.faces.new(rows[0][::-1]); bm.faces.new(rows[1])
    if xf is not None: bmesh.ops.transform(bm, matrix=xf, verts=bm.verts[:])
    return bm_to_obj(n, bm, mat)
LIE = Matrix(((0, 0, 1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # local Z->world X, local X->Y, local Y->Z

def block_wall(pre, L, T_, mat, top, bh=0.26, bl=0.46, gap=0.007, xf=None, core=True):
    parts = []; k = 0; z = 0.0
    while k < 30:
        x = -L / 2 - (bl * 0.5 if k % 2 else 0.0); anyb = False
        while x < L / 2 - 1e-4:
            ln = bl * random.uniform(0.8, 1.2); x1 = x + ln
            if L / 2 - x1 < 0.16: x1 = L / 2
            x0 = max(x, -L / 2)
            if x1 - x0 > 0.14:
                xc = (x0 + x1) / 2; t = top((xc + L / 2) / L)
                if z + bh <= t + 0.02:
                    ob = box("%s_%d_%d" % (pre, k, len(parts)), (xc, random.uniform(-0.008, 0.008), z + bh / 2),
                             (x1 - x0 - gap, T_ - random.uniform(0, 0.03), bh - gap), mat, rot=(0, 0, random.uniform(-0.6, 0.6)))
                    if xf is not None: ob.data.transform(xf)
                    parts.append(ob); anyb = True
            x = x1
        if not anyb: break
        k += 1; z += bh
    if core:
        mt = min(top(i / 20.0) for i in range(21)); hc = math.floor(mt / bh) * bh - 0.03
        if hc > 0.1:
            ob = box(pre + "_core", (0, 0, hc / 2), (L - 0.04, T_ - 0.07, hc), mat, bevel=False)
            if xf is not None: ob.data.transform(xf)
            parts.append(ob)
    return parts

def voussoir(n, a0, a1, Ri, Ro, Tk, cz, mat):
    bm = bmesh.new()
    vs = [bm.verts.new((r * cos(a), y, cz + r * sin(a))) for a in (a0, a1) for r in (Ri, Ro) for y in (-Tk / 2, Tk / 2)]
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)): bm.faces.new([vs[i] for i in f])
    ob = bm_to_obj(n, bm, mat); ob["bevel"] = True; return ob

def rocks_scatter(pre, n, R, smin, smax, mat, flat=0.6, subd=1, cx=0.0, cy=0.0):
    out = []
    for i in range(n):
        a = random.uniform(0, 2 * pi); r = R * math.sqrt(random.random()); s = random.uniform(smin, smax)
        out.append(rock("%s%d" % (pre, i), (cx + r * cos(a), cy + r * sin(a), s * flat * 0.3), (s, s * random.uniform(0.7, 1.0), s * flat), mat, subd=subd, jit=0.15, rz=random.uniform(0, 360)))
    return out


# ---- Wave 4 pre-join guard: parts that exactly touch (shared faces / coincident poles) would be welded by the C1 merge
# and become non-manifold, so every part is scaled by a tiny random factor (0.1-0.3 %) about its own bbox centre first.
_finalize_common = finalize
def finalize(name, parts, bevel=0.0, smooth=35.0, uv_angle=55.0):
    rj = random.Random(hash(name) & 0xffff)
    for p in parts:
        vs = [v.co for v in p.data.vertices]
        c = Vector([(min(v[i] for v in vs) + max(v[i] for v in vs)) / 2 for i in range(2)] + [min(v[2] for v in vs)])   # anchored at the part's base so ground contact is kept
        k = 1.0 + rj.uniform(0.001, 0.003)
        p.data.transform(T(c) @ Matrix.Scale(k, 4) @ T(-c))
    if name in SETTLE:
        g0 = min(min(v.co.z for v in p.data.vertices) for p in parts)
        GAPS[name] = {"before_settle": gap_summary(parts, g0)}
        for pn, dvec in SETTLE_PARTS.get(name, {}).items():
            for p in parts:
                if p.name == pn or p.name.startswith(pn + "."): step_until_contact(p, parts, dvec, g0)
        GAPS[name]["after_settle"] = gap_summary(parts, g0)
    return _finalize_common(name, parts, bevel, smooth, uv_angle)

from mathutils.bvhtree import BVHTree
SETTLE = {"ruin_broken_stone_arch", "crypt_iron_door_broken", "camp_lean_to_shelter", "road_barricade", "camp_tent_aframe", "study_scroll_rack",
          "alchemy_worktable", "road_fence_broken", "road_wooden_footbridge", "ruin_rubble_scatter_medium", "camp_bedroll_rolled", "alchemy_brass_scales"}
GAPS = {}
def _bvh_data(me, mw=None):
    vs = [(mw @ v.co) if mw else v.co.copy() for v in me.vertices]
    return BVHTree.FromPolygons(vs, [tuple(p.vertices) for p in me.polygons]), vs
def part_gaps(meshes, ground, tol=0.001):
    """F1-F6 check. Per part: 0 if it rests on the ground (min Z within 1 mm) or its triangles intersect another part
    (BVH overlap), else the smallest distance from its vertices/face centres to any other part (and to the ground)."""
    B = [_bvh_data(m) for m in meshes]; out = []
    for i, m in enumerate(meshes):
        vs = B[i][1]; mz = min(v.z for v in vs)
        if mz - ground <= tol: out.append(0.0); continue
        best = mz - ground
        samp = vs + [sum((vs[k] for k in p.vertices), Vector()) / len(p.vertices) for p in m.polygons]
        for j in range(len(meshes)):
            if j == i: continue
            if B[i][0].overlap(B[j][0]): best = 0.0; break
            for c in samp:
                h = B[j][0].find_nearest(c)
                if h[0] is not None and h[3] < best: best = h[3]
            for c in B[j][1]:
                h = B[i][0].find_nearest(c)
                if h[0] is not None and h[3] < best: best = h[3]
        out.append(best)
    return out
def gap_summary(parts, ground):
    g = part_gaps([p.data for p in parts], ground)
    return {"parts": len(g), "floating_gt_1mm": sum(1 for x in g if x > 0.001), "max_gap_mm": round(1000 * max(g), 2)}
SETTLE_PARTS = {"road_barricade": {"b1": (0, 0, -1), "b2": (0, 1, 0)}, "camp_lean_to_shelter": {"canvas": (0, 0, -1)},
                "ruin_broken_stone_arch": {"v9": (0, 0, -1)}}
def step_until_contact(p, parts, dvec, ground, step=0.001, maxn=1500):
    """Targeted seat: move one part in 1 mm steps along dvec until its triangles first touch another part (or the ground)."""
    others = [_bvh_data(q.data)[0] for q in parts if q is not p]; d = Vector(dvec) * step; n = 0
    while n < maxn:
        b, vs = _bvh_data(p.data)
        if any(b.overlap(o) for o in others) or min(v.z for v in vs) <= ground + 1e-6: break
        p.data.transform(T(d)); n += 1
    p.data.transform(T(d * 6)); n += 6   # 6 mm extra bearing so the later angle-limited bevel cannot round the contact away
    print("SEAT", p.name, "moved_mm=%d" % n)
def settle_unused(parts, ground, tol=0.001, embed=0.002):
    """Gravity seat: any part that neither touches another part nor the ground drops straight down until it meets
    the part below it (embedded 2 mm) or the ground (exactly Z = ground)."""
    for _ in range(4):
        g = part_gaps([p.data for p in parts], ground, tol); moved = False
        for i, p in enumerate(parts):
            if g[i] <= tol: continue
            bi, vi = _bvh_data(p.data); mz = min(v.z for v in vi); d = mz - ground; hit = False
            for j, q in enumerate(parts):
                if j == i: continue
                bj, vj = _bvh_data(q.data)
                for v in vi:
                    h = bj.ray_cast(v, Vector((0, 0, -1)))
                    if h[0] is not None and h[3] < d: d = h[3]; hit = True
                for v in vj:
                    h = bi.ray_cast(v, Vector((0, 0, 1)))
                    if h[0] is not None and h[3] < d: d = h[3]; hit = True
            dz = d + (embed if hit else 0.0)
            p.data.transform(T((0, 0, -dz))); moved = True
            print("SETTLE", p.name, "dropped_mm=%.1f" % (1000 * dz), "onto", "part" if hit else "ground")
        if not moved: break

# ================================================================ CAMP & ROAD
def p_tent(M):
    P = []; L = 2.2; hw = 0.8; H = 1.25; sl = math.hypot(hw, H) + 0.02; ang = math.degrees(math.atan2(H, hw))
    P.append(box("tl", (0, -hw / 2, H / 2 + 0.013), (L, sl, 0.02), M["canvas"], rot=(ang, 0, 0), bevel=False))
    P.append(box("tr", (0, hw / 2, H / 2 + 0.013), (L, sl, 0.02), M["canvas"], rot=(180 - ang, 0, 0), bevel=False))
    P.append(prism("back", [(-hw + 0.01, 0.0), (hw - 0.01, 0.0), (0, H + 0.01)], 0.02, M["canvas"], T((L / 2 - 0.03, 0, 0)) @ RZ(90) @ RX(90)))
    P.append(prism("flapL", [(-hw + 0.01, 0.0), (-0.12, 0.0), (0, H + 0.01)], 0.02, M["canvas"], T((-L / 2 + 0.03, 0, 0)) @ RZ(90) @ RX(90)))   # F5: half-closed front flap seated in the canvas
    P.append(rod("ridge", (-L / 2 - 0.14, 0, H + 0.01), (L / 2 + 0.14, 0, H + 0.01), 0.025, 0.025, M["wood_h"], 8))
    for x in (-(L / 2 + 0.1), L / 2 + 0.1):
        P.append(rod("pole%d" % (x > 0), (x, 0, 0), (x, 0, H + 0.06), 0.025, 0.022, M["wood_v"], 8))
        sx = 1 if x > 0 else -1
        P.append(rod("guy%d" % (x > 0), (x, 0, H + 0.03), (x + sx * 0.77, 0, 0.15), 0.006, 0.006, M["rope"], 6))
        P.append(rod("stk%d" % (x > 0), (x + sx * 0.77, 0, 0), (x + sx * 0.77, 0, 0.18), 0.016, 0.01, M["wood_v"], 6))   # F5: upright so its base sits flat on Z = 0
    for x in (-L / 2 + 0.1, L / 2 - 0.1):
        for y in (-hw - 0.08, hw + 0.08):
            P.append(rod("peg", (x, y, 0), (x, y, 0.12), 0.013, 0.009, M["wood_v"], 6))
    return finalize("camp_tent_aframe", P)

def p_leanto(M):
    P = []; W = 2.4; D = 1.7; H = 1.55
    for x in (-W / 2 + 0.1, W / 2 - 0.1):
        s = 1 if x > 0 else -1
        P.append(rod("post", (x, -D / 2, 0), (x, -D / 2, H + 0.08), 0.05, 0.04, M["bark"], 8))
        P.append(rod("fork", (x, -D / 2, H - 0.06), (x + 0.12 * s, -D / 2 - 0.04, H + 0.22), 0.025, 0.018, M["bark"], 6))
    P.append(rod("ridge", (-W / 2 - 0.12, -D / 2, H + 0.05), (W / 2 + 0.12, -D / 2, H + 0.05), 0.045, 0.045, M["bark"], 8))
    for i in range(7):
        x = -W / 2 + 0.15 + i * (W - 0.3) / 6
        P.append(rod("rp%d" % i, (x, -D / 2 - 0.08, H + 0.11), (x, D / 2, 0.02), 0.03, 0.026, M["bark"], 6))
    A = Vector((0, -D / 2 - 0.08, H + 0.11)); Bp = Vector((0, D / 2, 0.02)); tv = (Bp - A).normalized(); up = Vector((0, -tv.z, tv.y))
    mid = (A + Bp) / 2 + up * 0.12; ang = math.degrees(math.atan2(tv.z, tv.y))
    P.append(box("canvas", mid, (W * 0.9, (Bp - A).length * 0.88, 0.018), M["canvas"], rot=(ang, 0, 0), bevel=False))   # F3: lowered in the build onto the poles
    P += rocks_scatter("lr", 5, 0.25, 0.12, 0.2, M["rubble"], cx=0.0, cy=-D / 2 - 0.55)
    return finalize("camp_lean_to_shelter", P)

def p_bedroll_rolled(M):
    P = [rod("roll", (-0.38, 0, 0.13), (0.38, 0, 0.13), 0.13, 0.13, M["wool"], 20)]
    for x in (-0.22, 0.22):
        st = band("strap%d" % (x > 0), (x, 0, 0.13), (1, 0, 0), 0.131, 0.035, 0.012, M["leather"], 24)
        for v in st.data.vertices:
            if v.co.z < 0.003: v.co.z = 0.003          # F6: strap may not dip below the roll, so the roll itself rests on Z = 0
        P.append(st)
    return finalize("camp_bedroll_rolled", P)

def p_bedroll_unrolled(M):
    P = [box("mat", (0, 0, 0.02), (0.75, 1.9, 0.04), M["wool"])]
    P.append(rod("pillow", (-0.34, 0.8, 0.075), (0.34, 0.8, 0.075), 0.07, 0.07, M["wool"], 16))
    P.append(box("blanket", (0, -0.3, 0.05), (0.78, 0.95, 0.03), M["canvas"]))
    P.append(rod("fold", (-0.39, 0.17, 0.06), (0.39, 0.17, 0.06), 0.035, 0.035, M["canvas"], 10))
    return finalize("camp_bedroll_unrolled", P, bevel=0.006)

def p_stool(M):
    P = [cyl("seat", (0, 0, 0.40), 0.17, 0.045, M["wood_h"], 20)]
    for k in range(3):
        a = 2 * pi * k / 3; b = 2 * pi * (k + 1) / 3
        P.append(rod("leg%d" % k, (0.25 * cos(a), 0.25 * sin(a), 0), (0.09 * cos(a), 0.09 * sin(a), 0.41), 0.022, 0.02, M["wood_v"], 8))
        P.append(rod("st%d" % k, (0.19 * cos(a), 0.19 * sin(a), 0.15), (0.19 * cos(b), 0.19 * sin(b), 0.15 + 0.02 * k), 0.012, 0.012, M["wood_v"], 6))
    return finalize("camp_stool", P)

def p_pot_tripod(M):
    P = []; apex = Vector((0, 0, 1.35))
    for k in range(3):
        a = 2 * pi * k / 3 + 0.3
        P.append(rod("pole%d" % k, (0.6 * cos(a), 0.6 * sin(a), 0), apex + Vector((-0.05 * cos(a), -0.05 * sin(a), 0.12)), 0.03, 0.024, M["bark"], 8))
    P.append(cyl("lash", (0, 0, 1.28), 0.06, 0.12, M["rope"], 10))
    P.append(rod("chain", (0, 0, 1.29), (0, 0, 0.55), 0.008, 0.008, M["iron"], 6))
    P.append(lat("pot", [(0, 0.20), (0.10, 0.20), (0.17, 0.26), (0.19, 0.35), (0.18, 0.46), (0.19, 0.48), (0.168, 0.48), (0.165, 0.44), (0, 0.44)], M["iron"], segs=24))
    path = [(0.185 * cos(pi * i / 16), 0, 0.47 + 0.09 * sin(pi * i / 16)) for i in range(17)]
    P.append(sweep("bail", path, SQ(0.008, 0.008), M["iron"], normal=(0, 1, 0)))
    for k in range(4):
        a = pi * k / 4
        P.append(rod("log%d" % k, (0.32 * cos(a), 0.32 * sin(a), 0.035), (-0.32 * cos(a), -0.32 * sin(a), 0.035 + 0.02 * k), 0.035, 0.03, M["char"], 8))
    P += rocks_scatter("emb", 10, 0.16, 0.05, 0.08, M["ember"])
    return finalize("camp_cooking_pot_tripod", P)

def p_backpack(M):
    P = [box("body", (0, 0, 0.25), (0.36, 0.20, 0.48), M["leather"])]
    P.append(box("flap", (0, -0.005, 0.45), (0.37, 0.22, 0.09), M["leather_g"]))
    P.append(box("pocket", (0, -0.115, 0.17), (0.24, 0.05, 0.18), M["leather"]))
    for x in (-0.2, 0.2): P.append(box("side%d" % (x > 0), (x, 0, 0.18), (0.05, 0.12, 0.16), M["canvas"]))
    for x in (-0.09, 0.09):
        P.append(box("sf%d" % (x > 0), (x, -0.108, 0.37), (0.035, 0.01, 0.2), M["leather_g"], bevel=False))
        P.append(box("bk%d" % (x > 0), (x, -0.116, 0.31), (0.03, 0.008, 0.03), M["brass"], bevel=False))
        P.append(sweep("sh%d" % (x > 0), [(x, 0.09, 0.45), (x, 0.15, 0.40), (x, 0.16, 0.22), (x, 0.12, 0.07), (x, 0.09, 0.05)], SQ(0.044, 0.008), M["leather_g"], normal=(1, 0, 0)))
    P.append(rod("roll", (-0.2, 0, 0.55), (0.2, 0, 0.55), 0.06, 0.06, M["wool"], 14))
    return finalize("camp_backpack_satchel", P, bevel=0.006)

def p_canteen(M):
    P = [ball("body", (0, 0, 0.04), (0.22, 0.22, 0.08), M["leather"], subd=3)]
    P.append(rod("neck", (0.09, 0, 0.04), (0.16, 0, 0.045), 0.018, 0.015, M["brass"], 10))
    P.append(rod("cork", (0.16, 0, 0.045), (0.19, 0, 0.046), 0.014, 0.012, M["cork"], 8))
    path = [(0.08, 0.07, 0.03), (0.0, 0.16, 0.008), (-0.15, 0.19, 0.006), (-0.26, 0.1, 0.006), (-0.24, -0.06, 0.006), (-0.12, -0.11, 0.008), (0.06, -0.08, 0.03)]
    P.append(sweep("strap", path, SQ(0.024, 0.006), M["leather_g"]))
    return finalize("camp_canteen", P)

def p_lamp(M):
    P = [box("base", (0, 0, 0.15), (0.45, 0.45, 0.30), M["stone"]), box("post", (0, 0, 1.45), (0.16, 0.16, 2.4), M["wood_v"]),
         box("cap", (0, 0, 2.66), (0.22, 0.22, 0.06), M["wood_v"]), box("arm", (0.33, 0, 2.45), (0.58, 0.04, 0.04), M["iron"], bevel=False)]
    P.append(rod("brace", (0.08, 0, 2.05), (0.46, 0, 2.44), 0.014, 0.014, M["iron"], 6))
    P.append(rod("hook", (0.55, 0, 2.44), (0.55, 0, 2.33), 0.008, 0.008, M["iron"], 6))
    lz = 2.0; X = 0.55
    P.append(box("lb", (X, 0, lz), (0.2, 0.2, 0.03), M["iron"], bevel=False))
    P.append(box("lg", (X, 0, lz + 0.13), (0.15, 0.15, 0.23), M["lantern"], bevel=False))
    for sx in (-1, 1):
        for sy in (-1, 1): P.append(box("lp", (X + sx * 0.08, sy * 0.08, lz + 0.13), (0.022, 0.022, 0.26), M["iron"], bevel=False))
    P.append(lathe("lr", [(0, lz + 0.25), (0.13, lz + 0.25), (0, lz + 0.33)], M["iron"], 4, xform=T((X, 0, 0)) @ RZ(45)))
    P.append(ring("lh", (X, 0, lz + 0.36), (0, 1, 0), 0.03, 0.006, M["iron"], 12, 6))
    return finalize("road_lamp_post", P, bevel=0.006)

def p_notice(M):
    P = []
    for x in (-0.78, 0.78): P.append(box("post", (x, 0, 1.12), (0.12, 0.12, 2.24), M["wood_v"]))
    P.append(box("board", (0, 0, 1.45), (1.44, 0.05, 1.0), M["plank"]))
    for z in (1.97, 0.93): P.append(box("fr", (0, -0.012, z), (1.5, 0.08, 0.06), M["wood_h"]))
    P.append(box("rf", (0, -0.15, 2.25), (1.8, 0.36, 0.03), M["wood_h"], rot=(25, 0, 0)))
    P.append(box("rb", (0, 0.15, 2.25), (1.8, 0.36, 0.03), M["wood_h"], rot=(-25, 0, 0)))
    for i, (x, z, w, h, r) in enumerate([(-0.45, 1.55, 0.30, 0.40, 4), (-0.05, 1.62, 0.26, 0.34, -3), (0.38, 1.50, 0.32, 0.42, 2), (0.05, 1.18, 0.22, 0.20, -6)]):
        P.append(box("sheet%d" % i, (x, -0.029, z), (w, 0.004, h), M["paper"], rot=(0, r, 0), bevel=False))
    return finalize("road_noticeboard", P, bevel=0.006)

def p_barricade(M):
    P = []
    for x in (-0.95, 0.95):
        for s in (-1, 1): P.append(rod("x", (x, -0.45 * s, 0), (x, 0.45 * s, 1.05), 0.04, 0.035, M["wood_v"], 8))
    P.append(box("b1", (0, 0, 0.95), (2.4, 0.11, 0.16), M["wood_h"]))     # F4: lowered in the build until it rests in the V of both X-frames
    P.append(box("b2", (0, -0.5, 0.86), (2.3, 0.06, 0.16), M["wood_h"]))  # F4: pushed back until it meets the front legs
    return finalize("road_barricade", P, bevel=0.008)

def p_footbridge(M):
    P = []; span = 3.6; rise = 0.45; Wd = 1.1
    R = (span ** 2 / 4 + rise ** 2) / (2 * rise); zc = rise - R; a0 = math.asin((span / 2) / R)
    def arc(n, off, y, f=1.0): return [((R + off) * sin(t), y, zc + (R + off) * cos(t)) for t in [-a0 * f + 2 * a0 * f * i / n for i in range(n + 1)]]
    for y in (-Wd / 2 + 0.07, Wd / 2 - 0.07): P.append(sweep("str", arc(16, -0.099, y), SQ(0.10, 0.16), M["wood_h"]))   # F6: stringer top flush (1 mm) under planks
    for i in range(19):
        t = -a0 + 2 * a0 * (i + 0.5) / 19
        P.append(box("pl%d" % i, (R * sin(t), 0, zc + R * cos(t)), (0.17, Wd, 0.04), M["plank"], rot=(0, math.degrees(t), 0)))
    for y in (-Wd / 2 - 0.02, Wd / 2 + 0.02):
        for i in range(5):
            t = -a0 * 0.92 + 2 * a0 * 0.92 * i / 4; x = R * sin(t); z = zc + R * cos(t)
            P.append(box("ps", (x, y, z + 0.4), (0.08, 0.08, 0.9), M["wood_v"]))
        P.append(sweep("rail", [(x, yy, z + 0.86 - R) for (x, yy, z) in [(R * sin(t), y, zc + R * cos(t) + R) for t in [-a0 * 0.95 + 2 * a0 * 0.95 * i / 16 for i in range(17)]]], OCT(0.03), M["wood_h"]))
    return finalize("road_wooden_footbridge", P, bevel=0.006)

def p_parapet(M):
    P = block_wall("pp", 2.4, 0.45, M["stone"], lambda u: 0.78, bh=0.26, bl=0.5)
    for i in range(4):
        if i == 2: continue
        P.append(box("cp%d" % i, (-0.9 + i * 0.6, random.uniform(-0.01, 0.01), 0.84), (0.585, 0.55, 0.12), M["stone"], rot=(0, 0, random.uniform(-1.5, 1.5))))
    cb = box("fallen", (0.3, -0.6, 0.06), (0.58, 0.5, 0.12), M["stone"], rot=(4, 0, 25)); sit(cb); P.append(cb)
    return finalize("road_stone_bridge_parapet", P, bevel=0.012)

def p_trough(M):
    L, W = 1.8, 0.6; t = 0.06
    P = [box("bot", (0, 0, 0.23), (L, W, t), M["plank"])]
    for s in (-1, 1):
        P.append(box("side", (0, s * (W / 2 - t / 2), 0.42), (L, t, 0.40), M["plank"]))
        P.append(box("end", (s * (L / 2 - t / 2), 0, 0.42), (t, W - 2 * t, 0.40), M["plank"]))
        P.append(box("leg", (s * 0.6, 0, 0.11), (0.14, W + 0.1, 0.22), M["stone"]))
        P.append(box("bt", (s * 0.75, 0, 0.625), (0.05, W + 0.012, 0.012), M["iron"], bevel=False))
        for s2 in (-1, 1): P.append(box("bs", (s * 0.75, s2 * (W / 2 + 0.004), 0.42), (0.05, 0.008, 0.42), M["iron"], bevel=False))
    P.append(box("water", (0, 0, 0.39), (L - 2 * t - 0.01, W - 2 * t - 0.01, 0.26), M["water"], bevel=False))
    return finalize("road_horse_trough", P, bevel=0.006)

def p_wagon(M):
    P = [box("bed", (0, 0, 0.85), (2.8, 1.3, 0.08), M["plank"])]
    for s in (-1, 1):
        P.append(box("side", (0, s * 0.65, 1.1), (2.8, 0.05, 0.45), M["plank"]))
        P.append(box("end", (s * 1.4, 0, 1.06 if s > 0 else 1.1), (0.05, 1.25, 0.37 if s > 0 else 0.45), M["plank"]))
        P.append(box("frame", (0, s * 0.4, 0.75), (2.9, 0.12, 0.12), M["wood_h"]))
        for i in range(4): P.append(box("stake", (-1.2 + i * 0.8, s * 0.69, 1.05), (0.07, 0.04, 0.55), M["wood_v"]))
    for x in (-0.95, 0.95):
        P.append(rod("axle", (x, -0.85, 0.5), (x, 0.85, 0.5), 0.05, 0.05, M["iron"], 10))
        P.append(box("bolster", (x, 0, 0.62), (0.14, 1.0, 0.16), M["wood_h"]))
        for y in (-0.78, 0.78):
            P.append(band("felloe", (x, y, 0.5), (0, 1, 0), 0.45, 0.07, 0.08, M["wood_h"], 32))
            P.append(band("tire", (x, y, 0.5), (0, 1, 0), 0.496, 0.075, 0.014, M["iron"], 32))
            P.append(rod("hub", (x, y - 0.1, 0.5), (x, y + 0.1, 0.5), 0.08, 0.08, M["wood_h"], 12))
            for k in range(10):
                a = 2 * pi * k / 10; d = Vector((cos(a), 0, sin(a)))
                P.append(rod("sp", Vector((x, y, 0.5)) + d * 0.07, Vector((x, y, 0.5)) + d * 0.42, 0.018, 0.014, M["wood_v"], 6))
    P.append(rod("tongue", (1.4, 0, 0.72), (2.7, 0, 0.5), 0.05, 0.045, M["wood_h"], 8))
    P.append(rod("whip", (2.5, -0.4, 0.53), (2.5, 0.4, 0.53), 0.035, 0.035, M["wood_h"], 8))
    return finalize("road_wagon_body", P, bevel=0.008)

def p_fence_rail(M):
    P = []
    for x in (-1.2, 0.0, 1.2):
        P.append(box("post", (x, 0, 0.55), (0.12, 0.12, 1.1), M["wood_v"]))
        P.append(lathe("tip", [(0, 1.1), (0.085, 1.1), (0, 1.2)], M["wood_v"], 4, xform=T((x, 0, 0)) @ RZ(45)))
    for x in (-0.6, 0.6):
        for z in (0.45, 0.9): P.append(box("rail", (x, -0.085, z), (1.3, 0.06, 0.11), M["wood_h"], rot=(0, random.uniform(-1.5, 1.5), 0)))
    return finalize("road_fence_post_rail", P, bevel=0.008)

def p_fence_picket(M):
    P = []
    for x in (-1.2, 1.2): P.append(rod("post", (x, 0, 0), (x, 0, 1.2), 0.06, 0.05, M["bark"], 8))
    for z in (0.35, 0.85): P.append(box("rail", (0, 0.0, z), (2.5, 0.06, 0.08), M["wood_h"]))
    n = 15
    for i in range(n):
        x = -1.1 + i * 2.2 / (n - 1); w = random.uniform(0.10, 0.13); h = random.uniform(1.1, 1.32)
        pts = [(-w / 2, 0.0), (w / 2, 0.0), (w / 2, h - 0.1), (random.uniform(-0.02, 0.02), h), (-w / 2, h - random.uniform(0.06, 0.1))]
        P.append(prism_xz("pk%d" % i, pts, 0.035, M["wood_v"], c=(x, -0.05, 0), ry=random.uniform(-3, 3), bevel=True))
    return finalize("road_fence_picket_rough", P, bevel=0.005)

def p_fence_broken(M):
    P = [box("p0", (-1.2, 0, 0.55), (0.12, 0.12, 1.1), M["wood_v"])]
    p1 = box("p1", (0.0, 0, 0.55), (0.12, 0.12, 1.1), M["wood_v"]); p1.data.transform(RY(-16)); sit(p1); P.append(p1)
    P.append(box("p2", (1.15, 0.35, 0.06), (1.1, 0.12, 0.12), M["wood_v"], rot=(0, 0, 25)))
    P.append(box("r1", (-0.6, -0.085, 0.9), (1.32, 0.06, 0.11), M["wood_h"], rot=(0, 8, 0)))
    P.append(box("r2", (-0.6, -0.085, 0.45), (1.3, 0.06, 0.11), M["wood_h"], rot=(0, 2, 0)))
    r3 = box("r3", (0.45, -0.1, 0.35), (0.9, 0.06, 0.11), M["wood_h"], rot=(0, 28, 0)); sit(r3); P.append(r3)
    P.append(box("r4", (0.7, -0.45, 0.03), (0.8, 0.11, 0.06), M["wood_h"], rot=(0, 0, -12)))
    P.append(prism_xz("splinter", [(0, 0), (0.06, 0), (0.03, 0.18)], 0.04, M["wood_h"], c=(-1.23, -0.02, 1.098)))   # F6: on the post top
    return finalize("road_fence_broken", P, bevel=0.006)

def p_cairn(M):
    P = []; z = 0.0
    for i, s in enumerate((0.62, 0.5, 0.42, 0.34, 0.27, 0.2, 0.14)):
        h = s * 0.45; c = (random.uniform(-0.03, 0.03), random.uniform(-0.03, 0.03), z + h / 2)
        P.append(rock("c%d" % i, c, (s, s * 0.85, h), M["stone_moss"], subd=2, jit=0.1, rz=random.uniform(0, 360), clamp=(i == 0)))
        z += h * 0.82
    P += rocks_scatter("cb", 4, 0.45, 0.14, 0.22, M["stone_moss"])
    return finalize("road_cairn_stacked", P)

def p_milestone_tall(M):
    pts = [(-0.18, 0.12), (0.18, 0.12), (0.15, 1.36)] + [(0.15 * cos(pi * k / 12), 1.36 + 0.15 * sin(pi * k / 12)) for k in range(1, 12)] + [(-0.15, 1.36)]
    body = prism("mb", pts, 0.24, M["stone_moss"], RX(90))
    bv = body.modifiers.new("Bevel", 'BEVEL'); bv.width = 0.012; bv.segments = 2; bv.limit_method = 'ANGLE'; bv.angle_limit = radians(40)
    cut = bpy.data.objects.new("notch_cutter", bpy.data.meshes.new("notch_cutter")); bpy.context.scene.collection.objects.link(cut)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(0.05, 0.06, 0.22), verts=bm.verts[:]); bmesh.ops.translate(bm, vec=(0, -0.12, 1.05), verts=bm.verts[:])
    bm.to_mesh(cut.data); bm.free(); cut.hide_render = True; cut.hide_viewport = True
    cut.data.materials.append(M["stone_moss"])   # CRPG W-1b: Blender 5.3 carries an empty cutter material slot across the Exact boolean (as in W-1's village kit)
    bo = body.modifiers.new("Notch", 'BOOLEAN'); bo.operation = 'DIFFERENCE'; bo.solver = 'EXACT'; bo.object = cut
    P = [body, box("plinth", (0, 0, 0.065), (0.5, 0.38, 0.13), M["stone_moss"])]
    ob = finalize("road_milestone_tall", P, bevel=0.01); bpy.data.objects.remove(cut, do_unlink=True); return ob

# ================================================================ RUINS & CRYPT
def p_arch(M):
    P = []; Ri, Ro, Tk, sp = 1.15, 1.6, 0.6, 1.6
    for s in (-1, 1):
        for k in range(5):
            P.append(box("pier", (s * 1.375 + random.uniform(-0.01, 0.01), 0, k * 0.32 + 0.16), (0.44, Tk - random.uniform(0, 0.03), 0.3215), M["stone"], rot=(0, 0, random.uniform(-0.8, 0.8))))
    n = 11; g = -0.0015   # F1: voussoirs bear on each other (1.5 mm overlap) instead of 4 mm open joints
    for k in range(n):
        if 7 <= k <= 8: continue
        a0 = pi * k / n + g / Ri; a1 = pi * (k + 1) / n - g / Ri
        if k == 9: a1 = a0 + (a1 - a0) * 0.6
        P.append(voussoir("v%d" % k, a0, a1, Ri, Ro + (0.04 if k % 2 else 0.0), Tk, sp, M["stone"]))
    fb = box("fallen", (-0.4, -0.75, 0.15), (0.5, 0.42, 0.3), M["stone"], rot=(8, 5, 30)); sit(fb); P.append(fb)
    P += rocks_scatter("ar", 7, 0.5, 0.1, 0.2, M["rubble"], cx=-0.3, cy=-0.7)
    return finalize("ruin_broken_stone_arch", P, bevel=0.012)

def jag(hi, lo, seed):
    rs = random.Random(seed); pts = [hi - (hi - lo) * i / 6 + rs.uniform(-0.15, 0.15) for i in range(7)]
    return lambda u: pts[min(6, int(u * 6.999))]

def p_wall_corner(M):
    P = block_wall("wa", 2.6, 0.5, M["stone"], jag(2.2, 0.6, 3), xf=T((1.3 - 0.25, 0, 0)))
    P += block_wall("wb", 2.0, 0.5, M["stone"], jag(2.0, 0.5, 5), xf=T((0, 1.0 + 0.25, 0)) @ RZ(90))
    P += rocks_scatter("wr", 8, 0.6, 0.1, 0.22, M["rubble"], cx=1.2, cy=-0.7)
    return finalize("ruin_wall_corner", P, bevel=0.01)

def p_wall_stub(M):
    P = block_wall("ws", 1.8, 0.5, M["stone_moss"], jag(1.3, 0.7, 9))
    for i in range(3):
        b = box("fb%d" % i, (-0.5 + i * 0.5, -0.55 - 0.1 * i, 0.13), (0.42, 0.45, 0.24), M["stone_moss"], rot=(random.uniform(-8, 8), random.uniform(-8, 8), random.uniform(0, 60))); sit(b); P.append(b)
    return finalize("ruin_wall_stub", P, bevel=0.01)

def p_drum_tall(M):
    P = [fluted("drum", 0.36, 0.95, M["stone"], xf=T((-0.475, 0, 0.36)) @ LIE)]
    P += rocks_scatter("dr", 4, 0.3, 0.06, 0.12, M["rubble"], cx=0.3, cy=-0.5)
    return finalize("ruin_column_drum_tall", P)

def p_drum_short(M):
    d = lathe("drum", [(0, 0), (0.42, 0), (0.42, 0.5), (0, 0.5)], M["stone"], 8, xform=RX(5) @ RZ(22.5)); d["bevel"] = True; sit(d)
    return finalize("ruin_column_drum_short", [d], bevel=0.015)

def p_drum_split(M):
    P = [fluted("half", 0.38, 0.6, M["stone"], segs=32, a0=0.0, a1=pi, xf=T((-0.3, 0, 0)) @ LIE)]
    q = fluted("chunk", 0.38, 0.45, M["stone"], segs=16, a0=0.0, a1=pi / 2, xf=T((0, -0.55, 0)) @ RZ(70) @ T((-0.225, 0, 0)) @ LIE); sit(q); P.append(q)
    P += rocks_scatter("sr", 5, 0.25, 0.05, 0.1, M["rubble"], cx=0.4, cy=-0.3)
    return finalize("ruin_column_drum_split", P)

def p_cobble(M):
    P = []; i = 0
    for gx in range(-4, 5):
        for gy in range(-4, 5):
            x = gx * 0.19 + random.uniform(-0.03, 0.03); y = gy * 0.19 + (0.095 if gx % 2 else 0) + random.uniform(-0.03, 0.03)
            th = math.atan2(y, x); lim = 0.78 * (1 + 0.18 * sin(3 * th))
            if math.hypot(x, y) > lim: continue
            s = random.uniform(0.15, 0.19)
            P.append(rock("cb%d" % i, (x, y, 0.02), (s, s * 0.9, 0.09), M["rubble"], subd=1, jit=0.1, rz=random.uniform(0, 360))); i += 1
    return finalize("ruin_cobblestone_cluster", P)

def shrink(poly, d):
    cx = sum(p[0] for p in poly) / len(poly); cy = sum(p[1] for p in poly) / len(poly)
    return [(cx + (x - cx) * (1 - d), cy + (y - cy) * (1 - d)) for x, y in poly]

def flag(name, polys, mat):
    P = []
    for i, pg in enumerate(polys):
        P.append(prism_xy("f%d" % i, shrink(pg, 0.02), 0.08 + random.uniform(-0.008, 0.008), mat, rx=random.uniform(-1, 1), ry=random.uniform(-1, 1)))
    for p in P: sit(p)
    return finalize(name, P, bevel=0.008)

def p_flag_a(M):
    return flag("ruin_flagstone_cracked_a", [[(-0.5, -0.5), (0.1, -0.5), (-0.05, 0.05), (-0.5, 0.2)],
        [(0.1, -0.5), (0.5, -0.5), (0.5, 0.35), (0.2, 0.15), (-0.05, 0.05)],
        [(-0.5, 0.2), (-0.05, 0.05), (0.2, 0.15), (0.5, 0.35), (0.5, 0.5), (-0.5, 0.5)]], M["stone"])

def p_flag_b(M):
    return flag("ruin_flagstone_cracked_b", [[(-0.4, -0.6), (0.05, -0.6), (0.0, -0.1), (-0.4, 0.0)],
        [(0.05, -0.6), (0.4, -0.6), (0.4, 0.1), (0.0, -0.1)], [(-0.4, 0.0), (0.0, -0.1), (0.15, 0.3), (-0.4, 0.45)],
        [(0.0, -0.1), (0.4, 0.1), (0.4, 0.6), (-0.4, 0.6), (-0.4, 0.45), (0.15, 0.3)]], M["stone"])

def p_flag_mossy(M):
    pg = [(-0.45, -0.45), (0.3, -0.45), (0.45, -0.3), (0.45, 0.45), (-0.2, 0.45), (-0.45, 0.28)]
    s = prism_xy("slab", pg, 0.09, M["stone_moss"], rx=1.5); sit(s)
    return finalize("ruin_flagstone_mossy", [s], bevel=0.01)

def p_altar(M):
    P = [box("base", (0, 0, 0.075), (1.8, 1.0, 0.15), M["stone"]), box("body", (0, 0, 0.525), (1.5, 0.7, 0.75), M["stone"]),
         box("top", (0, 0, 0.97), (1.7, 0.9, 0.14), M["stone"])]
    return finalize("crypt_stone_altar", P, bevel=0.015)

def p_portcullis(M):
    P = []
    for i in range(9):
        x = -1.12 + i * 0.28
        P.append(box("bar%d" % i, (x, 0, 1.625), (0.06, 0.06, 2.75), M["iron"], bevel=False))
        P.append(lathe("spike%d" % i, [(0, 0), (0.042, 0.25), (0, 0.25)], M["iron"], 4, xform=T((x, 0, 0)) @ RZ(45)))
    for z in (0.6, 1.3, 2.0, 2.7):
        P.append(box("strap", (0, -0.07, z), (2.4, 0.08, 0.1), M["iron"], bevel=False))
        for i in range(9): P.append(box("rv", (-1.12 + i * 0.28, -0.115, z), (0.035, 0.012, 0.035), M["iron"], bevel=False))
    return finalize("crypt_iron_portcullis", P)

def p_cage(M):
    P = []; zb = 0.0; H = 1.4; R = 0.45
    P.append(lathe("floor", [(0, 0), (R + 0.02, 0), (R + 0.02, 0.04), (0, 0.04)], M["iron"], 8))
    P.append(lathe("cap", [(0, H), (R + 0.03, H), (0.06, H + 0.25), (0, H + 0.25)], M["iron"], 8))
    for k in range(16):
        a = 2 * pi * k / 16; r = R if k % 2 == 0 else R * cos(pi / 8)
        P.append(rod("bar%d" % k, (r * cos(a), r * sin(a), 0.03), (r * cos(a), r * sin(a), H + 0.01), 0.012, 0.012, M["iron"], 6))
    for z in (0.5, 1.0): P.append(band("hoop", (0, 0, z), (0, 0, 1), R, 0.04, 0.02, M["iron"], 8))
    z = H + 0.25
    for i in range(3):
        ax = (1, 0, 0) if i % 2 else (0, 1, 0)
        P.append(ring("link%d" % i, (0, 0, z + 0.04 + i * 0.065), ax, 0.04, 0.009, M["iron"], 16, 6))
    ob = finalize("crypt_hanging_iron_cage", P)
    mz = max(v.co.z for v in ob.data.vertices); ob.data.transform(T((0, 0, -mz)))
    return ob

def p_floor_grate(M):
    P = []; S = 0.8
    for s in (-1, 1):
        P.append(box("fx", (0, s * (S / 2 - 0.03), 0.025), (S, 0.06, 0.05), M["iron"]))
        P.append(box("fy", (s * (S / 2 - 0.03), 0, 0.025), (0.06, S - 0.12, 0.05), M["iron"]))
    for i in range(6):
        c = -0.25 + i * 0.1
        P.append(box("bx", (c, 0, 0.022), (0.025, S - 0.1, 0.035), M["iron"], bevel=False))
        P.append(box("by", (0, c, 0.026), (S - 0.1, 0.025, 0.03), M["iron"], bevel=False))
    return finalize("crypt_floor_grate", P, bevel=0.004)

def p_torch(M):
    P = [box("plate", (0, -0.008, 0), (0.12, 0.016, 0.24), M["iron"], bevel=False)]
    P.append(rod("arm", (0, -0.014, -0.06), (0, -0.17, 0.03), 0.012, 0.012, M["iron"], 6))
    P.append(cyl("cup", (0, -0.18, 0.02), 0.032, 0.07, M["iron"], 10, r2=0.045))
    P.append(rod("stick", (0, -0.175, -0.03), (0, -0.215, 0.33), 0.02, 0.022, M["wood_v"], 8))
    P.append(cyl("wrap", (0, -0.213, 0.27), 0.033, 0.09, M["char"], 10, r2=0.03))
    P.append(lat("flame", [(0, 0.34), (0.03, 0.37), (0.035, 0.41), (0.02, 0.47), (0, 0.53)], M["flame"], c=(0, -0.215, 0), segs=10))
    return finalize("crypt_wall_torch_sconce", P)

def p_brazier_tall(M):
    P = [lat("bowl", [(0, 1.0), (0.08, 1.0), (0.25, 1.1), (0.33, 1.22), (0.35, 1.26), (0.31, 1.26), (0.29, 1.21), (0, 1.17)], M["iron"], segs=24)]
    for k in range(3):
        a = 2 * pi * k / 3; b = 2 * pi * (k + 1) / 3
        P.append(rod("leg%d" % k, (0.14 * cos(a), 0.14 * sin(a), 1.06), (0.38 * cos(a), 0.38 * sin(a), 0.0), 0.02, 0.02, M["iron"], 6))
        P.append(rod("st%d" % k, (0.28 * cos(a), 0.28 * sin(a), 0.4), (0.28 * cos(b), 0.28 * sin(b), 0.4), 0.01, 0.01, M["iron"], 6))
        P.append(box("foot%d" % k, (0.38 * cos(a), 0.38 * sin(a), 0.01), (0.07, 0.07, 0.02), M["iron"], rot=(0, 0, math.degrees(a)), bevel=False))
    for i in range(16):
        a = random.uniform(0, 2 * pi); r = 0.24 * math.sqrt(random.random()); s = random.uniform(0.06, 0.09)
        P.append(rock("coal%d" % i, (r * cos(a), r * sin(a), 1.18 + 0.03 * (1 - r / 0.24)), (s, s, s * 0.7), M["ember"], subd=1, jit=0.15, clamp=False))
    return finalize("crypt_standing_brazier_tall", P)

def p_wall_brazier(M):
    P = [box("plate", (0, -0.008, 0), (0.3, 0.016, 0.35), M["iron"], bevel=False)]
    C = Vector((0, -0.28, -0.04))
    P.append(lat("bowl", [(0, -0.08), (0.06, -0.08), (0.18, 0.0), (0.22, 0.06), (0.19, 0.06), (0.17, 0.02), (0, -0.02)], M["iron"], c=C, segs=20))
    for x in (-0.09, 0.09):
        P.append(rod("br", (x, -0.016, -0.15), (x * 0.6, -0.24, -0.11), 0.012, 0.012, M["iron"], 6))
        P.append(rod("bt", (x, -0.016, 0.1), (x * 1.6, -0.3, 0.06), 0.01, 0.01, M["iron"], 6))
    for i in range(10):
        a = random.uniform(0, 2 * pi); r = 0.15 * math.sqrt(random.random()); s = random.uniform(0.05, 0.075)
        P.append(rock("coal%d" % i, (C.x + r * cos(a), C.y + r * sin(a), C.z + 0.0 + 0.02 * (1 - r / 0.15)), (s, s, s * 0.7), M["ember"], subd=1, jit=0.15, clamp=False))
    return finalize("crypt_wall_brazier", P)

def p_rubble_small(M): return finalize("ruin_rubble_scatter_small", rocks_scatter("rs", 14, 0.5, 0.06, 0.2, M["rubble"]))

def p_rubble_med(M):
    P = []
    for i in range(5):
        b = box("blk%d" % i, (random.uniform(-0.7, 0.7), random.uniform(-0.6, 0.6), 0.15), (random.uniform(0.35, 0.5), 0.3, 0.24), M["stone"],
                rot=(random.uniform(-15, 15), random.uniform(-15, 15), random.uniform(0, 180)), bevel=False); sit(b, 0.0); P.append(b)   # F6: sharp-cornered so the resting corner stays on Z = 0
    P += rocks_scatter("rm", 14, 0.9, 0.08, 0.22, M["rubble"])
    return finalize("ruin_rubble_scatter_medium", P, bevel=0.01)

def p_rubble_beams(M):
    P = rocks_scatter("rb", 10, 0.45, 0.15, 0.3, M["rubble"], flat=0.8, cx=0.6)
    P.append(box("beam1", (-0.3, -0.45, 0.09), (2.2, 0.18, 0.18), M["wood_h"], rot=(0, 0, 12)))
    b2 = box("beam2", (0.0, 0.25, 0.3), (2.0, 0.17, 0.17), M["wood_h"], rot=(0, -14, -8)); sit(b2, -0.01); P.append(b2)
    for i in range(2):
        b = box("blk%d" % i, (-0.9 + i * 0.5, 0.5, 0.12), (0.42, 0.3, 0.24), M["stone"], rot=(0, 6, 20 + 30 * i)); sit(b); P.append(b)
    return finalize("ruin_rubble_scatter_beams", P, bevel=0.01)

def p_steps(M):
    P = []
    for i, w in enumerate((1.4, 1.4, 1.05, 0.6)):
        top = (i + 1) * 0.18; x = (1.4 - w) / 2 * (-1 if i == 3 else 1)
        P.append(box("st%d" % i, (x * 0.0 - (1.4 - w) / 2, -0.48 + i * 0.32, top / 2), (w, 0.34, top), M["stone"], rot=(0, 0, random.uniform(-1, 1))))
    b = box("fallen", (0.6, -0.95, 0.1), (0.4, 0.3, 0.18), M["stone"], rot=(5, 3, 35)); sit(b); P.append(b)
    P += rocks_scatter("ss", 5, 0.3, 0.06, 0.12, M["rubble"], cx=0.45, cy=0.4)
    return finalize("ruin_stone_steps_stub", P, bevel=0.012)

def door(M, broken):
    P = []; n = 6; pw = 0.2; hts = {}
    rs = random.Random(7)
    for i in range(n):
        x = -0.5 + i * pw
        if broken and i == 4: continue
        hts[i] = 2.3
        if broken:
            h1 = rs.uniform(1.0, 2.3); h2 = h1 - rs.uniform(0.1, 0.3); hts[i] = min(h1, h2) - 0.12
            P.append(prism_xz("pl%d" % i, [(-pw / 2 + 0.003, 0), (pw / 2 - 0.003, 0), (pw / 2 - 0.003, h2), (0.02, h1), (-pw / 2 + 0.003, h1 - 0.12)], 0.08, M["oak"], c=(x, 0, 0), bevel=True))
        else:
            P.append(box("pl%d" % i, (x, 0, 1.15), (pw - 0.006, 0.08, 2.3), M["oak"]))
    for z in ((0.35, 1.15) if broken else (0.35, 1.15, 1.95)):
        if broken and z == 1.15:
            P.append(box("strapA", (-0.25, -0.046, z), (0.7, 0.012, 0.08), M["iron"], rot=(0, -10, 0), bevel=False))
        else:
            for k, (x0, x1) in enumerate([(-0.6, 0.6)] if not broken else [(-0.6, 0.18), (0.42, 0.6)]):
                P.append(box("strap", ((x0 + x1) / 2, -0.046, z), (x1 - x0, 0.012, 0.08), M["iron"], bevel=False))
        for i in range(5):
            x = -0.5 + i * 0.25
            if broken and 0.2 < x < 0.42: continue
            kk = int(round((x + 0.5) / pw))
            if broken and (kk not in hts or hts[kk] < z + 0.03): continue      # F2: no rivet where there is no plank behind it
            P.append(box("rv", (x, -0.055, z if not (broken and z == 1.15) else z + 0.0), (0.03, 0.012, 0.03), M["iron"], bevel=False))
    for z in ((0.4, 0.9) if broken else (0.4, 1.9)): P.append(box("batten", (0, 0.05, z), (1.1, 0.025, 0.12), M["oak"]))
    if not broken:
        P.append(box("hp", (0.35, -0.046, 1.1), (0.1, 0.012, 0.12), M["iron"], bevel=False))
        P.append(ring("pull", (0.35, -0.065, 1.03), (0, 1, 0), 0.06, 0.009, M["iron"], 20, 6))
    else:
        for i in range(3):
            f = box("frag%d" % i, (0.2 + i * 0.25, -0.5 - 0.1 * i, 0.04), (0.18, random.uniform(0.5, 0.9), 0.06), M["oak"], rot=(0, 0, random.uniform(-40, 40))); sit(f); P.append(f)
    return P

def p_door_intact(M): return finalize("crypt_iron_door_intact", door(M, False), bevel=0.006)
def p_door_broken(M): return finalize("crypt_iron_door_broken", door(M, True), bevel=0.006)

def p_bench(M):
    P = [box("l1", (-0.55, 0, 0.19), (0.3, 0.42, 0.38), M["stone"]), box("l2", (0.55, 0, 0.19), (0.3, 0.42, 0.38), M["stone"]),
         box("seat", (0, 0, 0.425), (1.6, 0.46, 0.09), M["stone"])]
    return finalize("crypt_stone_bench", P, bevel=0.012)

def p_urn(M):
    prof = [(0, 0.1), (0.16, 0.1), (0.16, 0.15), (0.12, 0.18), (0.20, 0.35), (0.24, 0.52), (0.20, 0.68), (0.13, 0.76), (0.15, 0.80), (0.15, 0.82), (0.12, 0.88), (0.05, 0.90), (0.035, 0.94), (0.05, 0.98), (0, 1.0)]
    P = [lat("urn", prof, M["stone"], segs=24), box("plinth", (0, 0, 0.05), (0.42, 0.42, 0.1), M["stone"])]
    return finalize("crypt_urn_stone", P, bevel=0.008)

# ================================================================ STUDY & ALCHEMY
def shelf(M, stocked, name):
    P = []; W, D, H, t = 1.0, 0.36, 2.0, 0.035
    for s in (-1, 1): P.append(box("side", (s * (W / 2 - t / 2), 0, H / 2), (t, D, H), M["oak"]))
    P.append(box("top", (0, 0, H - t / 2), (W + 0.04, D + 0.02, t), M["oak"]))
    P.append(box("bot", (0, 0, 0.1), (W - 2 * t, D, 0.03), M["oak"]))
    P.append(box("kick", (0, -D / 2 + 0.02, 0.045), (W - 2 * t, 0.03, 0.09), M["oak"]))
    P.append(box("back", (0, D / 2 - 0.008, H / 2), (W - 2 * t, 0.016, H - 0.06), M["plank"], bevel=False))
    zs = [0.115, 0.5, 0.88, 1.26, 1.62]
    for z in zs[1:]: P.append(box("sh", (0, -0.005, z), (W - 2 * t, D - 0.02, 0.03), M["oak"]))
    if stocked:
        rs = random.Random(5); mats = [M["leather"], M["leather_g"], M["leather_r"]]
        for si, z in enumerate(zs[:4]):
            zb = z + 0.015; x = -W / 2 + t + 0.01; end = W / 2 - t - 0.01
            while x < end - 0.04:
                w = rs.uniform(0.03, 0.06); h = rs.uniform(0.22, 0.32); d = rs.uniform(0.18, 0.24)
                if x + w > end: break
                if rs.random() < 0.08: x += 0.07; continue
                P.append(box("bk", (x + w / 2, -D / 2 + d / 2 + 0.03, zb + h / 2 + 0.001), (w - 0.003, d, h), rs.choice(mats), bevel=False)); x += w
    return finalize(name, P, bevel=0.005)

def p_shelf_empty(M): return shelf(M, False, "study_bookshelf_empty")
def p_shelf_stocked(M): return shelf(M, True, "study_bookshelf_stocked")

def p_desk(M):
    P = [box("top", (0, 0, 0.76), (1.3, 0.65, 0.04), M["oak"])]
    for x in (-0.6, 0.6):
        for y in (-0.28, 0.28): P.append(box("leg", (x, y, 0.37), (0.06, 0.06, 0.74), M["oak"]))
    P.append(box("ped", (0.38, 0, 0.42), (0.4, 0.58, 0.64), M["oak"]))
    for k, z in enumerate((0.64, 0.45, 0.24)):
        P.append(box("dr", (0.38, -0.295, z), (0.36, 0.015, 0.16), M["plank"]))
        P.append(ball("kn", (0.38, -0.31, z), (0.025, 0.025, 0.025), M["brass"], subd=1))
    P.append(box("gal", (0, 0.27, 0.9), (1.3, 0.12, 0.24), M["oak"]))
    P.append(box("drw", (-0.25, -0.31, 0.71), (0.5, 0.015, 0.06), M["plank"]))
    return finalize("study_writing_desk", P, bevel=0.005)

def p_scroll_rack(M):
    P = []; W, D, H = 0.9, 0.35, 0.9; t = 0.025; z0 = 0.12
    for s in (-1, 1): P.append(box("side", (s * (W / 2 - t / 2), 0, z0 + H / 2), (t, D, H), M["oak"]))
    for z in (z0, z0 + H - t): P.append(box("hz", (0, 0, z + t / 2), (W, D, t), M["oak"]))
    for k in (1, 2):
        P.append(box("dv", (-W / 2 + k * W / 3, 0, z0 + H / 2), (t * 0.8, D, H - 0.02), M["oak"]))
        P.append(box("dh", (0, 0, z0 + k * H / 3), (W - 0.02, D, t * 0.8), M["oak"]))
    for s in (-1, 1):
        for y in (-1, 1): P.append(box("leg", (s * (W / 2 - 0.03), y * (D / 2 - 0.03), z0 / 2), (0.05, 0.05, z0), M["oak"]))
    rs = random.Random(3)
    for cx in range(3):
        for cz in range(3):
            bx0 = -W / 2 + cx * W / 3 + 0.06; bz0 = z0 + cz * H / 3 + 0.03
            for j in range(rs.randint(2, 4)):
                r = rs.uniform(0.025, 0.035); x = bx0 + 0.035 + j * 0.065; z = ((z0 + t) if cz == 0 else (z0 + cz * H / 3 + t * 0.4)) + r - 0.001   # F6: resting on the cubby floor
                if x + r > -W / 2 + (cx + 1) * W / 3 - 0.02: break
                P.append(rod("sc", (x, -D / 2 - rs.uniform(0.02, 0.08), z), (x, D / 2 - 0.03, z), r, r, M["paper"], 10))
    return finalize("study_scroll_rack", P, bevel=0.004)

def p_apothecary(M):
    P = [box("plinth", (0, 0, 0.05), (1.24, 0.47, 0.1), M["oak"]), box("body", (0, 0, 0.85), (1.2, 0.45, 1.5), M["oak"]),
         box("cornice", (0, 0, 1.63), (1.3, 0.52, 0.06), M["oak"])]
    for r in range(6):
        for c in range(6):
            x = -0.5 + c * 0.2; z = 0.73 + r * 0.14
            P.append(box("dr", (x, -0.232, z), (0.18, 0.016, 0.12), M["plank"], bevel=False))
            P.append(ball("kn", (x, -0.244, z), (0.022, 0.022, 0.022), M["brass"], subd=1))
    for s in (-1, 1):
        P.append(box("door", (s * 0.29, -0.232, 0.38), (0.56, 0.016, 0.5), M["plank"], bevel=False))
        P.append(ball("dk", (s * 0.05, -0.244, 0.4), (0.03, 0.03, 0.03), M["brass"], subd=1))
    return finalize("alchemy_apothecary_cabinet", P, bevel=0.006)

def p_worktable(M):
    P = [box("top", (0, 0, 0.865), (1.8, 0.85, 0.09), M["oak"]), box("shelf", (0, 0, 0.22), (1.478, 0.70, 0.04), M["plank"])]
    for x in (-0.8, 0.8):
        for y in (-0.35, 0.35): P.append(box("leg", (x, y, 0.41), (0.12, 0.12, 0.82), M["oak"]))
        P.append(box("aprx", (x, 0, 0.76), (0.06, 0.62, 0.12), M["oak"]))
    for y in (-0.35, 0.35): P.append(box("apry", (0, y, 0.76), (1.5, 0.06, 0.12), M["oak"]))
    return finalize("alchemy_worktable", P, bevel=0.008)

V_FLASK = [(0, 0), (0.045, 0), (0.07, 0.04), (0.075, 0.08), (0.06, 0.12), (0.02, 0.15), (0.018, 0.21), (0, 0.21)]
V_TALL = [(0, 0), (0.04, 0), (0.042, 0.16), (0.035, 0.2), (0.014, 0.23), (0.014, 0.27), (0, 0.27)]
V_VIAL = [(0, 0), (0.013, 0), (0.014, 0.11), (0, 0.11)]
V_JAR = [(0, 0), (0.05, 0), (0.056, 0.07), (0.042, 0.09), (0, 0.09)]
V_CONE = [(0, 0), (0.062, 0), (0.02, 0.11), (0.017, 0.16), (0, 0.16)]
def vessel(n, prof, mat, M, c, k=1.0, cork=True):
    pr = [(r * k, z * k) for r, z in prof]; P = [lat(n, pr, mat, c=c, segs=16)]
    top = pr[-1][1]; rt = pr[-2][0]
    if cork: P.append(cyl(n + "_ck", (c[0], c[1], top - 0.01 * k), rt * 0.9, 0.03 * k, M["cork"], 10, r2=rt * 1.05))
    return P

def bottles(M, g, name, seed):
    rs = random.Random(seed); P = []
    lay = [(V_FLASK, (-0.12, 0.03)), (V_TALL, (0.03, 0.06)), (V_VIAL, (0.12, -0.02)), (V_JAR, (0.0, -0.09)), (V_CONE, (0.15, 0.10)), (V_VIAL, (-0.03, -0.17))]
    for i, (pr, (x, y)) in enumerate(lay):
        P += vessel("v%d" % i, pr, M[g], M, (x + rs.uniform(-0.01, 0.01), y + rs.uniform(-0.01, 0.01), 0), rs.uniform(0.85, 1.15), cork=(pr is not V_JAR))
    return finalize(name, P)

def p_b_amber(M): return bottles(M, "glass_amber", "alchemy_bottles_amber", 1)
def p_b_green(M): return bottles(M, "glass_green", "alchemy_bottles_green", 2)
def p_b_clear(M): return bottles(M, "glass_clear", "alchemy_bottles_clear", 3)

def p_flask_rack(M):
    P = [box("base", (0, 0, 0.01), (0.38, 0.11, 0.02), M["oak"])]
    for s in (-1, 1): P.append(box("post", (s * 0.18, 0, 0.08), (0.02, 0.1, 0.14), M["oak"]))
    for y in (-0.035, 0.035): P.append(box("rail", (0, y, 0.11), (0.38, 0.02, 0.015), M["oak"]))
    gs = ["glass_amber", "glass_green", "glass_clear"]
    for i in range(6):
        x = -0.135 + i * 0.054
        P += vessel("vi%d" % i, V_VIAL, M[gs[i % 3]], M, (x, 0, 0.02), 1.15)
    return finalize("alchemy_flasks_rack", P, bevel=0.003)

def p_mortar(M):
    P = [lat("mortar", [(0, 0), (0.09, 0), (0.11, 0.03), (0.12, 0.09), (0.115, 0.14), (0.085, 0.14), (0.07, 0.06), (0, 0.045)], M["stone"], segs=24)]
    P.append(rod("pestle", (0.0, 0.0, 0.05), (0.11, 0.06, 0.25), 0.018, 0.027, M["stone"], 10, ch=0.006))
    return finalize("alchemy_mortar_pestle", P)

def p_scales(M):
    P = [lat("base", [(0, 0), (0.12, 0), (0.12, 0.02), (0.06, 0.04), (0, 0.05)], M["brass"], segs=16)]
    P.append(rod("col", (0, 0, 0.04), (0, 0, 0.43), 0.012, 0.01, M["brass"], 8))
    P.append(box("beam", (0, 0, 0.439), (0.52, 0.015, 0.02), M["iron"], bevel=False))    # F6: beam rests on the column top
    P.append(ball("fin", (0, 0, 0.462), (0.03, 0.03, 0.03), M["brass"], subd=1))
    for s in (-1, 1):
        cx = s * 0.24
        P.append(lat("pan", [(0, 0), (0.04, 0), (0.085, 0.025), (0.078, 0.028), (0.035, 0.008), (0, 0.008)], M["brass"], c=(cx, 0, 0.15), segs=16))
        for k in range(3):
            a = 2 * pi * k / 3
            P.append(rod("str", (cx + 0.075 * cos(a), 0.075 * sin(a), 0.172), (cx, 0, 0.439), 0.003, 0.003, M["iron"], 5))
    return finalize("alchemy_brass_scales", P)

def p_candelabra(M):
    P = [lat("base", [(0, 0), (0.10, 0), (0.10, 0.02), (0.04, 0.05), (0.02, 0.08), (0.015, 0.40), (0.03, 0.42), (0, 0.43)], M["iron"], segs=16)]
    tops = [(0, 0, 0.43)]
    for k in range(4):
        a = 2 * pi * k / 4 + pi / 4; d = Vector((cos(a), sin(a), 0))
        pts = [Vector((0, 0, 0.30)) + d * (0.16 * sin(pi / 2 * i / 8)) + Vector((0, 0, 0.12 * (1 - cos(pi / 2 * i / 8)))) for i in range(9)]
        P.append(sweep("arm%d" % k, [tuple(p) for p in pts], SQ(0.012, 0.012), M["iron"])); tops.append(tuple(pts[-1]))
    rs = random.Random(8)
    for i, (x, y, z) in enumerate(tops):
        P.append(cyl("cup%d" % i, (x, y, z - 0.005), 0.018, 0.03, M["brass"], 10, r2=0.026))
        h = rs.uniform(0.09, 0.14)
        P.append(cyl("cd%d" % i, (x, y, z + 0.02), 0.014, h, M["wax"], 10))
        P.append(lat("fl%d" % i, [(0, 0), (0.006, 0.006), (0.008, 0.014), (0.005, 0.026), (0, 0.04)], M["flame"], c=(x, y, z + 0.02 + h + 0.004), segs=8))
    return finalize("study_candelabra", P)

def p_books_stack(M):
    P = []; z = 0.0; rs = random.Random(4); mats = [M["leather"], M["leather_g"], M["leather_r"]]
    for i in range(5):
        w = rs.uniform(0.22, 0.32); d = rs.uniform(0.16, 0.24); t = rs.uniform(0.04, 0.07); rz = rs.uniform(-12, 12); m = rs.choice(mats)
        xf = T((rs.uniform(-0.02, 0.02), rs.uniform(-0.02, 0.02), z)) @ RZ(rz)
        parts = [box("cb", (0, 0, 0.003), (w, d, 0.006), m, bevel=False), box("ct", (0, 0, t - 0.003), (w, d, 0.006), m, bevel=False),
                 box("sp", (-w / 2 + 0.004, 0, t / 2), (0.008, d, t), m, bevel=False), box("pg", (0.002, 0, t / 2), (w - 0.012, d - 0.012, t - 0.0125), M["paper"], bevel=False)]
        for p in parts: p.data.transform(xf)
        P += parts; z += t + 0.001
    return finalize("study_books_stack", P)

def chest_bands(M, W, D, H, xs, P):
    for x in xs:
        P.append(box("bf", (x, -D / 2 - 0.004, H / 2), (0.05, 0.008, H), M["iron"], bevel=False))
        P.append(box("bb", (x, D / 2 + 0.004, H / 2), (0.05, 0.008, H), M["iron"], bevel=False))
        P.append(box("bt", (x, 0, H + 0.004), (0.05, D + 0.016, 0.008), M["iron"], bevel=False))

def p_chest_ironbound(M):
    W, D = 0.8, 0.48
    P = [box("body", (0, 0, 0.21), (W, D, 0.42), M["plank"]), box("lid", (0, 0, 0.47), (W + 0.02, D + 0.02, 0.1), M["plank"])]
    chest_bands(M, W + 0.02, D + 0.02, 0.52, (-0.25, 0.25), P)
    P.append(box("lock", (0, -D / 2 - 0.016, 0.4), (0.1, 0.012, 0.12), M["iron"], bevel=False))
    for s in (-1, 1): P.append(rod("hdl", (s * (W / 2 + 0.01), -0.06, 0.32), (s * (W / 2 + 0.01), 0.06, 0.32), 0.012, 0.012, M["iron"], 6))
    return finalize("study_chest_ironbound", P, bevel=0.006)

def p_strongbox(M):
    W, D, H = 0.42, 0.3, 0.26
    P = [box("body", (0, 0, H / 2), (W, D, H), M["oak"])]
    for sx in (-1, 1):
        for sy in (-1, 1):
            for z in (0.025, H - 0.025): P.append(box("cap", (sx * (W / 2 - 0.02), sy * (D / 2 - 0.02), z), (0.05, 0.05, 0.05), M["iron"], bevel=False))
    chest_bands(M, W, D, H, (-0.1, 0.1), P)
    P.append(box("lock", (0, -D / 2 - 0.01, H * 0.65), (0.08, 0.012, 0.09), M["iron"], bevel=False))
    path = [(0.08 * cos(pi * i / 12), 0, H + 0.008 + 0.05 * sin(pi * i / 12)) for i in range(13)]
    P.append(sweep("handle", path, OCT(0.007), M["iron"], normal=(0, 1, 0)))
    return finalize("study_strongbox_small", P, bevel=0.004)

def p_chest_open(M):
    W, D, H = 0.9, 0.5, 0.45; t = 0.03
    P = [box("bot", (0, 0, 0.05), (W - 0.004, D - 0.004, 0.03), M["plank"])]   # C1: inset 2 mm so it is never coplanar with the walls
    for s in (-1, 1):
        P.append(box("fb", (0, s * (D / 2 - t / 2), 0.035 + H / 2), (W, t, H - 0.03), M["plank"]))
        P.append(box("sd", (s * (W / 2 - t / 2), 0, 0.035 + H / 2), (t, D - 2 * t, H - 0.03), M["plank"]))
        for y in (-1, 1): P.append(box("ft", (s * (W / 2 - 0.052), y * (D / 2 - 0.052), 0.02), (0.08, 0.08, 0.04), M["oak"]))   # C1: feet inset 2 mm from the outer wall faces
    hz = H + 0.035
    xf = T((0, D / 2, hz)) @ RX(-105)
    lid = [box("lid", (0, -0.26, 0.02), (W + 0.02, 0.52, 0.04), M["plank"])]
    for x in (-0.3, 0.3): lid.append(box("ls", (x, -0.26, 0.044), (0.05, 0.52, 0.008), M["iron"], bevel=False))
    for p in lid: p.data.transform(xf)
    P += lid
    for x in (-0.3, 0.3): P.append(rod("hinge", (x - 0.04, D / 2 + 0.01, hz), (x + 0.04, D / 2 + 0.01, hz), 0.012, 0.012, M["iron"], 8))
    return finalize("study_chest_open_empty", P, bevel=0.005)

def p_chair(M):
    P = [box("seat", (0, 0, 0.45), (0.45, 0.42, 0.04), M["oak"])]
    for x in (-0.2, 0.2):
        P.append(box("fl", (x, -0.18, 0.215), (0.045, 0.045, 0.43), M["oak"]))
        P.append(box("bl", (x, 0.18, 0.525), (0.045, 0.045, 1.05), M["oak"]))
    for z in (0.65, 0.8, 0.97): P.append(box("sl", (0, 0.18, z), (0.38, 0.025, 0.06), M["oak"]))
    for y in (-0.18, 0.18): P.append(box("sx", (0, y, 0.15), (0.38, 0.025, 0.03), M["oak"]))
    for x in (-0.2, 0.2): P.append(box("sy", (x, 0, 0.12), (0.025, 0.34, 0.03), M["oak"]))
    return finalize("study_wooden_chair", P, bevel=0.005)

def p_alembic(M):
    P = [box("plate", (-0.05, 0, 0.01), (0.36, 0.16, 0.02), M["iron"], bevel=False)]
    P.append(rod("rod", (0.09, 0.0, 0.02), (0.09, 0.0, 0.42), 0.008, 0.008, M["iron"], 8))
    P.append(ring("clamp", (0, 0, 0.075), (0, 0, 1), 0.056, 0.006, M["iron"], 20, 6))
    P.append(rod("carm", (0.05, 0, 0.075), (0.09, 0, 0.075), 0.005, 0.005, M["iron"], 6))
    P.append(lat("burner", [(0, 0.02), (0.025, 0.02), (0.025, 0.035), (0.008, 0.045), (0, 0.045)], M["brass"], segs=12))
    P.append(lat("flask", [(0, 0.04), (0.03, 0.045), (0.065, 0.09), (0.07, 0.12), (0.055, 0.16), (0.02, 0.18), (0.017, 0.24), (0, 0.24)], M["glass_green"], segs=16))
    P.append(lat("head", [(0, 0.23), (0.03, 0.23), (0.036, 0.265), (0.02, 0.3), (0, 0.31)], M["glass_clear"], segs=16))
    P.append(rod("spout", (-0.02, 0, 0.27), (-0.2, 0, 0.17), 0.006, 0.005, M["glass_clear"], 8))
    P += vessel("rcv", V_VIAL, M["glass_amber"], M, (-0.2, 0, 0.02), 1.3, cork=False)
    return finalize("alchemy_alembic_stand", P)

def p_inkwell(M):
    P = [box("tray", (0, 0, 0.0075), (0.30, 0.18, 0.015), M["oak"])]
    for s in (-1, 1):
        P.append(box("rx", (0, s * 0.085, 0.022), (0.30, 0.01, 0.02), M["oak"], bevel=False))
        P.append(box("ry", (s * 0.145, 0, 0.022), (0.01, 0.16, 0.02), M["oak"], bevel=False))
    P.append(lat("ink", [(0, 0.015), (0.03, 0.015), (0.032, 0.04), (0.02, 0.055), (0.012, 0.058), (0.012, 0.066), (0, 0.064)], M["stoneware"], c=(0.07, 0.0, 0), segs=16))
    P.append(box("sheet", (-0.06, -0.01, 0.017), (0.14, 0.11, 0.004), M["paper"], rot=(0, 0, 8), bevel=False))
    a = Vector((0.07, 0.0, 0.06)); b = Vector((-0.06, 0.06, 0.24)); d = b - a
    P.append(rod("shaft", a, b, 0.0028, 0.0028, M["feather"], 6))
    P.append(ellipsoid("vane", a + d * 0.68, d, (d.length * 0.62, 0.024, 0.004), M["feather"]))
    return finalize("study_inkwell_tray", P)

GROUPS = {
 "camp-road": [("camp-tent-aframe", p_tent), ("camp-lean-to-shelter", p_leanto), ("camp-bedroll-rolled", p_bedroll_rolled), ("camp-bedroll-unrolled", p_bedroll_unrolled),
   ("camp-stool", p_stool), ("camp-cooking-pot-tripod", p_pot_tripod), ("camp-backpack-satchel", p_backpack), ("camp-canteen", p_canteen),
   ("road-lamp-post", p_lamp), ("road-noticeboard", p_notice), ("road-barricade", p_barricade), ("road-wooden-footbridge", p_footbridge),
   ("road-stone-bridge-parapet", p_parapet), ("road-horse-trough", p_trough), ("road-wagon-body", p_wagon), ("road-fence-post-rail", p_fence_rail),
   ("road-fence-picket-rough", p_fence_picket), ("road-fence-broken", p_fence_broken), ("road-cairn-stacked", p_cairn), ("road-milestone-tall", p_milestone_tall)],
 "ruins-crypt-a": [("ruin-broken-stone-arch", p_arch), ("ruin-wall-corner", p_wall_corner), ("ruin-wall-stub", p_wall_stub), ("ruin-column-drum-tall", p_drum_tall),
   ("ruin-column-drum-short", p_drum_short), ("ruin-column-drum-split", p_drum_split), ("ruin-cobblestone-cluster", p_cobble), ("ruin-flagstone-cracked-a", p_flag_a),
   ("ruin-flagstone-cracked-b", p_flag_b), ("ruin-flagstone-mossy", p_flag_mossy), ("ruin-rubble-scatter-small", p_rubble_small), ("ruin-rubble-scatter-medium", p_rubble_med),
   ("ruin-rubble-scatter-beams", p_rubble_beams)],
 "ruins-crypt-b": [("ruin-stone-steps-stub", p_steps), ("crypt-stone-altar", p_altar), ("crypt-iron-portcullis", p_portcullis), ("crypt-hanging-iron-cage", p_cage),
   ("crypt-floor-grate", p_floor_grate), ("crypt-wall-torch-sconce", p_torch), ("crypt-standing-brazier-tall", p_brazier_tall), ("crypt-wall-brazier", p_wall_brazier),
   ("crypt-iron-door-intact", p_door_intact), ("crypt-iron-door-broken", p_door_broken), ("crypt-stone-bench", p_bench), ("crypt-urn-stone", p_urn)],
 "study-alchemy": [("study-bookshelf-empty", p_shelf_empty), ("study-bookshelf-stocked", p_shelf_stocked), ("study-writing-desk", p_desk), ("study-scroll-rack", p_scroll_rack),
   ("alchemy-apothecary-cabinet", p_apothecary), ("alchemy-worktable", p_worktable), ("alchemy-bottles-amber", p_b_amber), ("alchemy-bottles-green", p_b_green),
   ("alchemy-bottles-clear", p_b_clear), ("alchemy-flasks-rack", p_flask_rack), ("alchemy-mortar-pestle", p_mortar), ("alchemy-brass-scales", p_scales),
   ("study-candelabra", p_candelabra), ("study-books-stack", p_books_stack), ("study-chest-ironbound", p_chest_ironbound), ("study-strongbox-small", p_strongbox),
   ("study-chest-open-empty", p_chest_open), ("study-wooden-chair", p_chair), ("alchemy-alembic-stand", p_alembic), ("study-inkwell-tray", p_inkwell)]}
SHEETS = [("contact-sheet-01-camp-road.png", "camp-road"), ("contact-sheet-02-ruins-crypt-a.png", "ruins-crypt-a"),
          ("contact-sheet-03-ruins-crypt-b.png", "ruins-crypt-b"), ("contact-sheet-04-study-alchemy.png", "study-alchemy")]
KIND = {"crypt-wall-torch-sconce": "wall", "crypt-wall-brazier": "wall", "crypt-hanging-iron-cage": "hang"}
ROUGH = {"alchemy-bottles-amber": 0.15, "alchemy-bottles-green": 0.15, "alchemy-bottles-clear": 0.15, "alchemy-flasks-rack": 0.3, "alchemy-alembic-stand": 0.3,
         "crypt-iron-portcullis": 0.6, "crypt-hanging-iron-cage": 0.6, "crypt-floor-grate": 0.6, "alchemy-brass-scales": 0.5, "study-candelabra": 0.55}

def bbox_local(ob):
    vs = [v.co for v in ob.data.vertices]
    return Vector([min(v[i] for v in vs) for i in range(3)]), Vector([max(v[i] for v in vs) for i in range(3)])

def layout(names, P, coll, M, elev, azim, tag):
    items = []
    for n in names:
        mn, mx = bbox_local(P[n]); k = KIND.get(n, "floor"); w, d, h = mx.x - mn.x, mx.y - mn.y, mx.z - mn.z
        if k == "wall": h = 2.0; d = d + 0.25; w = max(w, 0.7)
        if k == "hang": h = 2.6; w = w + 0.5
        items.append({"n": n, "w": w, "d": d, "h": h, "mn": mn, "mx": mx, "k": k})
    items.append({"n": "FIG", "w": 0.5, "d": 0.3, "h": 1.8, "k": "fig"})
    items.sort(key=lambda it: -it["h"])
    m = Euler((radians(90 - elev), 0, radians(azim))).to_matrix(); right, up = m.col[0], m.col[1]
    cot = 1.0 / math.tan(radians(elev)); gapx = 0.5
    best = None
    for R in range(1, 7):
        tot = sum(it["w"] for it in items) + gapx * (len(items) - 1); target = tot / R; rows = [[]]
        for it in items:
            cw = sum(i["w"] for i in rows[-1]) + gapx * len(rows[-1])
            if rows[-1] and cw + it["w"] > target * 1.05 and len(rows) < R: rows.append([])
            rows[-1].append(it)
        rows = rows[::-1]  # front row first (shortest)
        pos = {}; y = 0.0; prev = None
        for row in rows:
            dmax = max(i["d"] for i in row); hmax = max(i["h"] for i in row)
            if prev is not None: y += prev[0] / 2 + max(0.45, prev[1] * cot * 0.95 + 0.15) + dmax / 2
            W = sum(i["w"] for i in row) + gapx * (len(row) - 1); x = -W / 2
            for it in row: pos[id(it)] = (x + it["w"] / 2, y); x += it["w"] + gapx
            prev = (dmax, hmax)
        pts = []
        for it in items:
            cx, cy = pos[id(it)]
            for sx in (-1, 1):
                for sy in (-1, 1):
                    for z in (0, it["h"]): pts.append(Vector((cx + sx * it["w"] / 2, cy + sy * it["d"] / 2, z)))
        us = [p.dot(right) for p in pts]; vs = [p.dot(up) for p in pts]
        sc = max(max(us) - min(us), (max(vs) - min(vs)) * 16 / 9)
        if best is None or sc < best[0]: best = (sc, dict(pos), R)
    pos = best[1]; inst_objs = {}
    for it in items:
        cx, cy = pos[id(it)]
        if it["k"] == "fig": scale_figure(M, "Fig_" + tag, (cx, cy, 0), coll); continue
        mn, mx = it["mn"], it["mx"]; n = it["n"]
        if it["k"] == "floor":
            loc = (cx - (mn.x + mx.x) / 2, cy - (mn.y + mx.y) / 2, 0)
        elif it["k"] == "wall":
            loc = (cx, cy + it["d"] / 2 - 0.25, 1.45)
            wl = box("DisplayWall_" + n, (cx, cy + it["d"] / 2 - 0.125, 1.0), (it["w"], 0.25, 2.0), M["display"], bevel=False); move_to(wl, coll)
        else:
            loc = (cx - 0.25, cy, 2.45)
            for nm, c, s in (("DisplayPost_", (cx + it["w"] / 2 - 0.1, cy, 1.3), (0.12, 0.12, 2.6)), ("DisplayBeam_", (cx, cy, 2.55), (it["w"], 0.1, 0.1))):
                o = box(nm + n, c, s, M["display"], bevel=False); move_to(o, coll)
        inst_objs[n] = inst(P[n], coll, loc, 0, "SC_" + n)
    return inst_objs, best[2]

def inst(src, coll, loc, rz=0.0, name=None):
    o = bpy.data.objects.new(name or src.name + "_inst", src.data); coll.objects.link(o)
    o.location = loc; o.rotation_euler = (0, 0, radians(rz)); return o

def main():
    sc = reset(); M = boost_bump(build_materials())
    kit = bpy.data.collections.new("Kit_Pieces_AtOrigin"); sc.collection.children.link(kit)
    P = {}; shifts = {}; errors = {}
    for g, lst in GROUPS.items():
        for n, fn in lst:
            try:
                ob = fn(M)
                if KIND.get(n, "floor") == "floor": center_xy(ob); shifts[n] = ground_z(ob)
                move_to(ob, kit); P[n] = ob
            except Exception as e:
                import traceback; errors[n] = traceback.format_exc(); print("BUILD_ERROR", n, e)
    report = {"kit": KIT, "blender": bpy.app.version_string, "texsize": TEXSIZE, "errors": errors, "ground_shift_m": shifts,
              "pieces": {n: mesh_checks(o) for n, o in P.items()}}
    bad = {}
    for n, c in report["pieces"].items():
        f = {k: c[k] for k in ("degenerate_tris_lt_1e-9", "sliver_tris_lt_1e-6", "nonmanifold_edges", "inward_shells", "uv_overlap_cells") if c[k]}
        if not c["uv_in_0_1"]: f["uv_out"] = 1
        if f: bad[n] = f
        print("PIECE %-30s tris=%6d dims=%s deg=%d sliv=%d nonman=%d inward=%d ovl=%d" % (n, c["tris"], c["dims_m"], c["degenerate_tris_lt_1e-9"], c["sliver_tris_lt_1e-6"], c["nonmanifold_edges"], c["inward_shells"], c["uv_overlap_cells"]))
    report["build_qc_failures"] = bad; report["f1_f6_gaps"] = GAPS; print("GAPS", json.dumps(GAPS)); print("BUILD_QC_FAILURES", json.dumps(bad)); print("BUILD_ERRORS", list(errors))
    setup_world_and_lights(sc, M); setup_render(sc, 0.0); sc.cycles.samples = SAMPLES
    kit.hide_render = True; os.makedirs(REN, exist_ok=True); os.makedirs(EXP, exist_ok=True)
    colls = {}; insts = {}; cams = {}
    for fname, g in SHEETS:
        c = bpy.data.collections.new("Sheet_" + g); sc.collection.children.link(c); colls[g] = c
        names = [n for n, _ in GROUPS[g] if n in P]
        insts[g], R = layout(names, P, c, M, 30, 14, g)
        cams[g] = setup_camera("Cam_" + g, world_points(list(c.objects)), 30, 14, 1.04)
        report.setdefault("sheet_rows", {})[g] = R
    allc = [kit] + list(colls.values())
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + ".blend"))
    if DO_RENDER:
        for fname, g in SHEETS: render_to(sc, cams[g], fname, [colls[g]], allc)
    files = []
    if DO_EXPORT:
        kit.hide_render = False; report["bake"] = {}
        for n in P:
            report["bake"][n] = bake_piece(sc, P[n], n.replace("-", "_"), size=TEXSIZE)
            r = ROUGH.get(n, 0.8); P[n].data.materials[0].node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = r
            report["bake"][n]["roughness"] = r
        for n in P: files += export_sel([P[n]], os.path.join(EXP, n))
        master = []
        for i, (fname, g) in enumerate(SHEETS):
            objs = list(insts[g].values()); files.append(export_sel(objs, os.path.join(EXP, KIT + "-showcase-" + g))[0])
            off = Vector((0, i * 14.0, 0))
            for o in objs:
                mo = bpy.data.objects.new("M_" + o.name, o.data); kit.objects.link(mo); mo.location = o.location + off; master.append(mo)
        files += export_sel(master, os.path.join(EXP, KIT + "-showcase"))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + "-baked-export.blend"), copy=True)
    report["files"] = files
    with open(os.path.join(ROOT, "build_report.json"), "w") as f: json.dump(report, f, indent=2)
    print("DONE_REPORT")

main()
