
"""
Elder Stair & Bridge (Section B, Sheet 7) - Blender build script. Personal CRPG kit for Anthony Roy (via Wesley 2026-12-12). DRAFT.
Run: /workspace/tools/blender --background --factory-startup --python build_elder_stair_and_bridge.py -- --render --export [--quick]
1 BU = 1 m, Z up (exported Y up). Pieces: elder_stair_curved (pivot = helix centre on ground), elder_bridge_narrow (pivot = start-end centre at deck level, span along +X).
"""

# ============================================================== ELDER AGE COMMON (shared by Sheets 7-9)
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
# ============================================================== END COMMON

KIT = "elder-stair-and-bridge"
R_IN, R_OUT, RISE, NSTEP = 0.5, 2.0, 0.25, 12
H = RISE * NSTEP
A0, A_END, A_LAND = radians(-90), radians(90), radians(30)
DA = (A_END - A_LAND - A0) / (NSTEP - 1)
BOUNDS = [A0 + DA * i for i in range(NSTEP)] + [A_END]
L = 8.0

def build_materials():
    return {"stair": stone_material("M_ElderStone_Stair", axis='Z', radial=16, level=0.75),
            "bridge": stone_material("M_ElderStone_Bridge", axis='X', level=1.6),
            "emit": emit_material("M_ElderLight", 6.0),
            "floor": simple_material("M_Floor", (0.18, 0.18, 0.185), 0.8),
            "figure": simple_material("M_Figure", (0.035, 0.035, 0.038), 0.7)}

def stair_mass(M):
    bm = bmesh.new(); V = {}
    def v(a, r, z):
        k = (round(a, 7), r, round(z, 5))
        if k not in V: V[k] = bm.verts.new((r * cos(a), r * sin(a), z))
        return V[k]
    for i in range(NSTEP):
        a0, a1 = BOUNDS[i], BOUNDS[i + 1]; k = 3 if i < NSTEP - 1 else 8
        z = (i + 1) * RISE; zp = i * RISE
        samp = [a0 + (a1 - a0) * j / k for j in range(k + 1)]
        for j in range(k):
            sa, sb = samp[j], samp[j + 1]
            bm.faces.new([v(sa, R_IN, z), v(sa, R_OUT, z), v(sb, R_OUT, z), v(sb, R_IN, z)])
            bm.faces.new([v(sa, R_IN, 0), v(sb, R_IN, 0), v(sb, R_OUT, 0), v(sa, R_OUT, 0)])
            for r in (R_OUT, R_IN):
                f = [v(sa, r, 0), v(sb, r, 0), v(sb, r, z), v(sa, r, z)]
                if j == 0 and i > 0: f.append(v(sa, r, zp))
                bm.faces.new(f if r == R_OUT else f[::-1])
        if i > 0:
            bm.faces.new([v(a0, R_IN, zp), v(a0, R_OUT, zp), v(a0, R_OUT, z), v(a0, R_IN, z)])
    bm.faces.new([v(A0, R_IN, 0), v(A0, R_OUT, 0), v(A0, R_OUT, RISE), v(A0, R_IN, RISE)])
    bm.faces.new([v(A_END, R_IN, 0), v(A_END, R_OUT, 0), v(A_END, R_OUT, H), v(A_END, R_IN, H)])
    return bm_to_obj("stair_mass", bm, M["stair"], bevel=True)

def rail_z(a): return min(RISE * (1 + (a - A0) / DA), H) + 0.95

def build_stair(M):
    parts = [stair_mass(M)]
    parts.append(lathe("base_disc", [(0, 0), (2.35, 0), (2.39, 0.045), (2.35, 0.095), (2.28, 0.11), (0, 0.11)], M["stair"], 64))
    parts.append(lathe("base_light", [(2.16, 0.10), (2.21, 0.10), (2.21, 0.118), (2.16, 0.118)], M["emit"], 64, closed_loop=True))
    parts.append(lathe("core_column", [(0, 0), (0.6, 0), (0.6, 0.06), (0.51, 0.15), (0.51, H + 0.85), (0.56, H + 0.92),
                                       (0.585, H + 1.0), (0.54, H + 1.08), (0.35, H + 1.13), (0, H + 1.15)], M["stair"], 32))
    parts.append(lathe("column_light", [(0.575, H + 0.975), (0.592, H + 0.975), (0.592, H + 1.005), (0.575, H + 1.005)], M["emit"], 32, closed_loop=True))
    for i in range(NSTEP):  # light channel under each nosing
        a = BOUNDS[i]; zt = (i + 1) * RISE
        U = (cos(a), sin(a), 0); W = (sin(a), -cos(a), 0); rm = (R_IN + R_OUT) / 2
        c = Vector((rm * cos(a), rm * sin(a), zt - 0.05)) + Vector(W) * 0.003
        parts.append(oriented_box("nose_light_%d" % i, c, U, (0, 0, 1), W, (R_OUT - R_IN) / 2 - 0.12, 0.012, 0.006, M["emit"]))
    rr = R_OUT - 0.1
    path = []
    for s in range(49):
        a = A0 + 0.04 + (A_END - 0.03 - A0 - 0.04) * s / 48
        path.append((rr * cos(a), rr * sin(a), rail_z(a)))
    prof = [(-0.05, -0.06), (0.05, -0.06), (0.065, -0.03), (0.065, 0.03), (0.05, 0.06), (-0.05, 0.06), (-0.065, 0.03), (-0.065, -0.03)]
    parts.append(sweep("ring_rail", path, prof, M["stair"]))
    for n, a in enumerate([(BOUNDS[i] + BOUNDS[i + 1]) / 2 for i in (0, 3, 6, 9)] + [BOUNDS[-2] + A_LAND / 2]):
        idx = min(int((a - A0) / DA), NSTEP - 1); zt = (idx + 1) * RISE
        zr = rail_z(a) - 0.05; c = Vector((rr * cos(a), rr * sin(a), (zt + zr) / 2))
        t = Vector((-sin(a), cos(a), 0)); bh = (zr - zt) / 2 + 0.03
        ring = [c + t * (0.30 * cos(2 * pi * q / 28)) + Vector((0, 0, bh * sin(2 * pi * q / 28))) for q in range(28)]
        circ = [(0.042 * cos(2 * pi * q / 8), 0.042 * sin(2 * pi * q / 8)) for q in range(8)]
        parts.append(sweep("ring_baluster_%d" % n, ring, circ, M["stair"], closed_path=True, normal=(cos(a), sin(a), 0)))
    return finalize("elder_stair_curved", parts, bevel=0.015)

def build_bridge(M):
    N = 32; path = []; profs = []
    for i in range(N + 1):
        x = L * i / N; s = sin(pi * x / L); zt = 0.30 * s; d = 0.35 + 0.95 * (1 - s) ** 1.4
        path.append((x, 0, zt))
        profs.append([(-0.62, -d), (0.62, -d), (0.72, -d + 0.08), (0.75, 0.04), (0.73, 0.11), (0.66, 0.13), (0.58, 0.11),
                      (0.55, 0.04), (0.53, 0.0), (-0.53, 0.0), (-0.55, 0.04), (-0.58, 0.11), (-0.66, 0.13), (-0.73, 0.11),
                      (-0.75, 0.04), (-0.72, -d + 0.08)])
    parts = [sweep("bridge_deck", path, None, M["bridge"], vertical=True, profs=profs)]
    sp = [p for p in path if 0.15 <= p[0] <= L - 0.15]
    for sgn in (1, -1):
        y0, y1 = sorted((sgn * 0.485, sgn * 0.515))
        parts.append(sweep("deck_light_%d" % sgn, sp, [(y0, -0.004), (y1, -0.004), (y1, 0.006), (y0, 0.006)], M["emit"], vertical=True))
        y0, y1 = sorted((sgn * 0.728, sgn * 0.757))
        parts.append(sweep("side_light_%d" % sgn, sp, [(y0, -0.15), (y1, -0.15), (y1, -0.12), (y0, -0.12)], M["emit"], vertical=True))
    return finalize("elder_bridge_narrow", parts, bevel=0.0)

def inst(src, coll, loc, rz=0.0, name=None):
    o = bpy.data.objects.new(name or src.name + "_inst", src.data); coll.objects.link(o)
    o.location = loc; o.rotation_euler = (0, 0, radians(rz)); return o

def main():
    sc = reset(); M = build_materials()
    stair = build_stair(M); bridge = build_bridge(M)
    kit = bpy.data.collections.new("Kit_Pieces_AtOrigin"); sc.collection.children.link(kit)
    for p in (stair, bridge): move_to(p, kit)
    report = {"kit": KIT, "blender": bpy.app.version_string, "pieces": {p.name: mesh_checks(p) for p in (stair, bridge)},
              "snap": {"stair_top_exit_face": "local plane x=0, y 0.5..2.0 (centre y=1.25), deck z=%.2f, faces -X" % H,
                       "bridge": "start end at local (0,0,0), far end (8,0,0); deck width 1.5 m"}}
    asm = bpy.data.collections.new("Layout_Assembly"); sc.collection.children.link(asm)
    a1 = inst(stair, asm, (0, 0, 0), 0, "A_stair_1"); b1 = inst(bridge, asm, (0, 1.25, H), 180, "A_bridge")
    a2 = inst(stair, asm, (-L, 2.5, 0), 180, "A_stair_2")
    scale_figure(M, "Fig_Bridge", (-4.0, 1.25, H + 0.30), asm); scale_figure(M, "Fig_Floor", (-1.3, -2.2, 0), asm)
    solo = bpy.data.collections.new("Layout_Stair"); sc.collection.children.link(solo)
    inst(stair, solo, (0, 0, 0), 0, "S_stair"); scale_figure(M, "Fig_Solo", (-0.9, -2.5, 0), solo)
    setup_world_and_lights(sc, M); setup_render(sc, 0.25)
    kit.hide_render = True
    os.makedirs(REN, exist_ok=True); os.makedirs(EXP, exist_ok=True)
    cam_h = setup_camera("Cam_Hero", world_points(list(asm.objects)), 30, 25, 1.06)
    cam_s = setup_camera("Cam_Stair_Scale", world_points(list(solo.objects)), 28, 40, 1.12)
    cpts = [Vector(p) for p in ((0.2, -2.2, 0), (2.2, -0.2, 0), (0.2, -2.2, 1.6), (2.2, 0.4, 1.9), (1.0, -1.2, 2.3))]
    cam_c = setup_camera("Cam_Closeup", cpts, 26, 38, 1.04)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + ".blend"))
    if DO_RENDER:
        allc = [kit, asm, solo]
        render_to(sc, cam_h, "preview-hero-assembly.png", [asm], allc)
        render_to(sc, cam_s, "preview-stair-scale.png", [solo], allc)
        render_to(sc, cam_c, "preview-closeup-light-channels.png", [solo], allc)
    files = []
    if DO_EXPORT:
        kit.hide_render = False
        report["bake"] = {"elder_stair_curved": bake_piece(sc, stair, "elder_stair_curved"),
                          "elder_bridge_narrow": bake_piece(sc, bridge, "elder_bridge_narrow")}
        files += export_sel([stair], os.path.join(EXP, "elder-stair-curved"))
        files += export_sel([bridge], os.path.join(EXP, "elder-bridge-narrow"))
        files += export_sel([a1, b1, a2], os.path.join(EXP, "elder-stair-and-bridge-assembly-demo"))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + "-baked-export.blend"), copy=True)
    with open(os.path.join(ROOT, "build_report.json"), "w") as f: json.dump(report, f, indent=2)
    if files:
        report["verify"] = verify_exports(files)
        with open(os.path.join(ROOT, "build_report.json"), "w") as f: json.dump(report, f, indent=2)
    print("DONE_REPORT")

main()
