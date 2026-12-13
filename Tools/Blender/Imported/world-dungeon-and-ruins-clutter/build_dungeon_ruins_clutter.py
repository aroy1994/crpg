"""
World Dungeon & Ruins Clutter Pack - Blender build script. Personal CRPG kit for Anthony Roy (via Wesley 2026-12-12). DRAFT.
Run: /workspace/tools/blender --threads 4 --background --factory-startup --python build_dungeon_ruins_clutter.py -- --export [--render] [--quick] [--only=name]
1 BU = 1 m, Z up in Blender (exported Y up for Unity).
Floor pieces: pivot = footprint centre on the ground (0,0,0).
Wall pieces (iron-wall-chains, iron-candle-sconce): pivot = back-centre of the wall plate (0,0,0); wall plane is y = 0, prop faces -Y.
The COMMON block is copied verbatim from Kit 7 (elder-stair-and-bridge, post-C1) so this script is self-contained.
"""
# ============================================================== COMMON (from Kit 7 post-C1)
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
from math import sqrt

KIT = "world-dungeon-and-ruins-clutter"
PIECES = ["broken-stone-pillar", "stone-rubble-pile", "iron-wall-chains", "wooden-weapon-rack", "iron-brazier",
          "iron-grate-panel", "stone-tomb-slab", "wooden-lectern", "clay-jars-cluster", "iron-candle-sconce"]
FINAL_PBR = {"broken-stone-pillar": (0.0, 0.88), "stone-rubble-pile": (0.0, 0.9), "iron-wall-chains": (0.4, 0.55),
             "wooden-weapon-rack": (0.1, 0.72), "iron-brazier": (0.35, 0.6), "iron-grate-panel": (0.4, 0.6),
             "stone-tomb-slab": (0.0, 0.86), "wooden-lectern": (0.0, 0.76), "clay-jars-cluster": (0.0, 0.72),
             "iron-candle-sconce": (0.25, 0.6)}
PRECLEAN = {}

def noise_tex(nt, vec, scale, detail, rough=0.55):
    n = nt.nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = scale
    n.inputs["Detail"].default_value = detail; n.inputs["Roughness"].default_value = rough
    nt.links.new(vec, n.inputs["Vector"]); return n.outputs["Fac"]

def proc_mat(name, base, dark, accent=None, accent_amt=0.0, scale=2.0, stretch=None, rough=(0.6, 0.9), bump=0.3, cracks=0.0, off=(0.0, 0.0, 0.0)):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Location"].default_value = off
    if stretch is not None: mp.inputs["Scale"].default_value = stretch
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"]); vec = mp.outputs["Vector"]
    n1 = noise_tex(nt, vec, scale, 4.0); n2 = noise_tex(nt, vec, scale * 5.0, 8.0, 0.6); n3 = noise_tex(nt, vec, scale * 0.6, 3.0)
    col = MIXC(nt, MR(nt, n1, 0.32, 0.70, 0.0, 1.0, True), dark, base)
    col = MIXC(nt, MR(nt, n2, 0.35, 0.75, 0.0, 0.30), col, dark)
    if accent is not None and accent_amt > 0:
        col = MIXC(nt, MR(nt, n3, 0.52, 0.68, 0.0, accent_amt, True), col, accent)
    height = n2
    if cracks > 0:
        vo = nt.nodes.new("ShaderNodeTexVoronoi"); vo.feature = 'DISTANCE_TO_EDGE'; vo.inputs["Scale"].default_value = scale * 1.6
        nt.links.new(vec, vo.inputs["Vector"])
        cr = MR(nt, vo.outputs["Distance"], 0.0, 0.025, cracks, 0.0, True)
        col = MIXC(nt, cr, col, tuple(x * 0.45 for x in dark))
        height = MN(nt, 'SUBTRACT', n2, MN(nt, 'MULTIPLY', cr, 0.8))
    nt.links.new(col, b.inputs["Base Color"])
    nt.links.new(MR(nt, n2, 0.2, 0.8, rough[0], rough[1]), b.inputs["Roughness"])
    bp = nt.nodes.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = bump; bp.inputs["Distance"].default_value = 0.003
    nt.links.new(height, bp.inputs["Height"]); nt.links.new(bp.outputs["Normal"], b.inputs["Normal"])
    b.inputs["Metallic"].default_value = 0.0
    return m

def coal_mat():
    m = proc_mat("M_Coals", (0.05, 0.042, 0.036), (0.014, 0.012, 0.011), (0.24, 0.23, 0.21), 0.4, 6.0, None, (0.7, 0.95), 0.4)
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]; tc = nt.nodes.new("ShaderNodeTexCoord")
    g1 = noise_tex(nt, tc.outputs["Object"], 9.0, 6.0); g2 = noise_tex(nt, tc.outputs["Object"], 3.0, 2.0)
    mask = MR(nt, g1, 0.48, 0.60, 0.0, 1.0, True)
    hot = MIXC(nt, MR(nt, g2, 0.35, 0.65, 0.0, 1.0), (0.85, 0.10, 0.02), (1.0, 0.42, 0.06))
    em = MIXC(nt, mask, (0.0, 0.0, 0.0), hot)
    nt.links.new(em, b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 6.0
    m["EMIT_STRENGTH"] = 6.0
    return m

def build_materials():
    M = {}
    M["stone"] = proc_mat("M_RuinStone", (0.30, 0.29, 0.265), (0.13, 0.125, 0.115), (0.12, 0.14, 0.08), 0.55, 2.2, None, (0.75, 0.95), 0.5, 0.7)
    M["stone_dark"] = proc_mat("M_TombStone", (0.24, 0.235, 0.22), (0.11, 0.105, 0.10), (0.11, 0.13, 0.075), 0.45, 1.8, None, (0.7, 0.92), 0.4, 0.5, (3.1, 1.7, 0.4))
    M["iron"] = proc_mat("M_ForgedIron", (0.10, 0.095, 0.09), (0.035, 0.034, 0.033), (0.20, 0.095, 0.045), 0.5, 4.0, None, (0.45, 0.75), 0.35)
    M["wood_z"] = proc_mat("M_Timber_Z", (0.22, 0.15, 0.095), (0.085, 0.055, 0.035), (0.29, 0.27, 0.24), 0.5, 1.4, (10.0, 10.0, 0.8), (0.65, 0.9), 0.45)
    M["wood_x"] = proc_mat("M_Timber_X", (0.22, 0.15, 0.095), (0.085, 0.055, 0.035), (0.29, 0.27, 0.24), 0.5, 1.4, (0.8, 10.0, 10.0), (0.65, 0.9), 0.45)
    M["wood_y"] = proc_mat("M_Timber_Y", (0.22, 0.15, 0.095), (0.085, 0.055, 0.035), (0.29, 0.27, 0.24), 0.5, 1.4, (10.0, 0.8, 10.0), (0.65, 0.9), 0.45)
    M["terracotta"] = proc_mat("M_Terracotta", (0.42, 0.20, 0.105), (0.25, 0.115, 0.06), (0.47, 0.43, 0.36), 0.5, 2.5, None, (0.6, 0.85), 0.25)
    M["terracotta2"] = proc_mat("M_TerracottaDark", (0.33, 0.16, 0.09), (0.18, 0.09, 0.05), (0.10, 0.08, 0.06), 0.45, 2.8, None, (0.6, 0.85), 0.25, 0.0, (5.0, 2.0, 1.0))
    M["stoneware"] = proc_mat("M_Stoneware", (0.34, 0.31, 0.25), (0.18, 0.165, 0.135), (0.12, 0.10, 0.08), 0.4, 2.5, None, (0.45, 0.75), 0.2)
    M["wax"] = proc_mat("M_Wax", (0.82, 0.76, 0.62), (0.70, 0.63, 0.49), None, 0.0, 6.0, None, (0.4, 0.6), 0.1)
    M["leather"] = proc_mat("M_Leather", (0.18, 0.09, 0.05), (0.075, 0.04, 0.022), (0.27, 0.18, 0.11), 0.45, 4.0, None, (0.55, 0.8), 0.3)
    M["pages"] = proc_mat("M_Pages", (0.66, 0.60, 0.48), (0.50, 0.44, 0.33), None, 0.0, 8.0, None, (0.75, 0.9), 0.05)
    M["coals"] = coal_mat()
    M["flame"] = emit_material("M_CandleFlame", 5.0, (1.0, 0.62, 0.24))
    M["flame"].node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.85, 0.65, 0.35, 1)
    M["floor"] = simple_material("M_Floor", (0.18, 0.18, 0.185), 0.8)
    M["figure"] = simple_material("M_Figure", (0.035, 0.035, 0.038), 0.7)
    M["stand"] = simple_material("M_RenderStand", (0.15, 0.15, 0.15), 0.85)
    return M

def tag(ob, w): ob["bevel"] = float(w); return ob

def box(name, c, size, mat, bev=0.0, R=None):
    R = R if R is not None else Matrix.Identity(3)
    ob = oriented_box(name, c, R @ Vector((1, 0, 0)), R @ Vector((0, 1, 0)), R @ Vector((0, 0, 1)), size[0] / 2, size[1] / 2, size[2] / 2, mat)
    return tag(ob, bev)

def rock(name, c, r, mat, rnd, flat=1.0, npts=10, ground=None):
    pts = []
    for k in range(npts):
        d = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized()
        pts.append(Vector((d.x * r * rnd.uniform(0.7, 1.0), d.y * r * rnd.uniform(0.7, 1.0), d.z * r * flat * rnd.uniform(0.7, 1.0))))
    c = Vector(c)
    if ground is not None:
        mz = min(p.z for p in pts); pts = [p + Vector((0, 0, ground - mz)) for p in pts]; c = Vector((c.x, c.y, 0))
    bm = bmesh.new(); vs = [bm.verts.new(c + p) for p in pts]
    res = bmesh.ops.convex_hull(bm, input=vs)
    junk = list({g for g in res["geom_interior"] + res["geom_unused"] if isinstance(g, bmesh.types.BMVert)})
    if junk: bmesh.ops.delete(bm, geom=junk, context='VERTS')
    return bm_to_obj(name, bm, mat)

def torus(name, c, R, r, nrm, mat, n=24, pn=8):
    nrm = Vector(nrm).normalized(); e1 = nrm.orthogonal().normalized(); e2 = nrm.cross(e1)
    path = [Vector(c) + R * (cos(2 * pi * k / n) * e1 + sin(2 * pi * k / n) * e2) for k in range(n)]
    prof = [(r * cos(2 * pi * q / pn), r * sin(2 * pi * q / pn)) for q in range(pn)]
    return sweep(name, path, prof, mat, closed_path=True, normal=nrm)

LINK_A, LINK_S, LINK_RW, PITCH = 0.036, 0.055, 0.013, 0.10
def chain_link(name, c, t, side, mat, n=8, pn=6):
    c = Vector(c); t = Vector(t).normalized(); side = Vector(side).normalized()
    ct = c + t * (LINK_S / 2); cb = c - t * (LINK_S / 2); path = []
    for k in range(n): th = pi * k / (n - 1); path.append(ct + side * (LINK_A * cos(th)) + t * (LINK_A * sin(th)))
    for k in range(n): th = pi + pi * k / (n - 1); path.append(cb + side * (LINK_A * cos(th)) + t * (LINK_A * sin(th)))
    prof = [(LINK_RW * cos(2 * pi * q / pn), LINK_RW * sin(2 * pi * q / pn)) for q in range(pn)]
    return sweep(name, path, prof, mat, closed_path=True, normal=t.cross(side))

def rivet(parts, mat, nm, x, z, y0, r=0.016):
    X = Matrix.Translation((x, y0 + 0.002, z)) @ Matrix.Rotation(radians(90), 4, 'X')
    parts.append(lathe(nm, [(0, 0), (r, 0), (r * 0.85, r * 0.45), (r * 0.5, r * 0.75), (0, r * 0.8)], mat, 10, xform=X))

def finalize2(name, parts, smooth=35.0, uv_angle=55.0):
    """Per-part angle-limited bevel, join, C1 cleanup (merge by distance, dissolve degenerate, collapse slivers < 1e-6 m2),
    outward normals, single non-overlapping UVMap, smooth by angle."""
    for p in parts:
        w = float(p.get("bevel", 0.0) or 0.0)
        if w > 0:
            m = p.modifiers.new("Bevel", 'BEVEL'); m.width = w; m.segments = 2
            m.limit_method = 'ANGLE'; m.angle_limit = radians(40); m.use_clamp_overlap = True
    select_only(parts); bpy.ops.object.convert(target='MESH')
    if len(parts) > 1:
        select_only(parts); bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = name; ob.data.name = name
    ar = tri_areas(ob.data)
    PRECLEAN[name] = {"tris_before_cleanup": len(ar), "degenerate_before": sum(1 for a in ar if a < 1e-9), "slivers_before": sum(1 for a in ar if 1e-9 <= a < 1e-6)}
    bm = bmesh.new(); bm.from_mesh(ob.data)
    clean_bmesh(bm)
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

def ground_center(ob, width=None, height=None, recenter=True):
    co = [v.co.copy() for v in ob.data.vertices]
    mn = [min(p[i] for p in co) for i in range(3)]; mx = [max(p[i] for p in co) for i in range(3)]
    s = 1.0
    if width: s = width / max(mx[0] - mn[0], mx[1] - mn[1])
    if height: s = height / (mx[2] - mn[2])
    cx, cy = ((mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2) if recenter else (0.0, 0.0)
    ob.data.transform(Matrix.Scale(s, 4) @ Matrix.Translation((-cx, -cy, -mn[2]))); ob.data.update()
    return round(s, 5)

def build_pillar(M):
    S = M["stone"]; rnd = random.Random(101); parts = []; A = pi / 8
    parts.append(tag(lathe("p_plinth_low", [(0, 0), (0.66, 0), (0.66, 0.18), (0, 0.18)], S, 8, a0=A, a1=A + 2 * pi), 0.02))
    parts.append(tag(lathe("p_plinth_high", [(0, 0.17), (0.555, 0.17), (0.555, 0.34), (0, 0.34)], S, 8, a0=A, a1=A + 2 * pi), 0.02))
    parts.append(lathe("p_base_torus", [(0, 0.33), (0.47, 0.33), (0.50, 0.37), (0.485, 0.43), (0.43, 0.465), (0, 0.465)], S, 16, a0=A, a1=A + 2 * pi))
    N = 16; bm = bmesh.new()
    def ring(r, z, jit=0.0, zs=None):
        out = []
        for i in range(N):
            a = A + 2 * pi * i / N; rr = r * (1.0 if i % 2 == 0 else cos(pi / 8)) * (1.0 - jit * rnd.random())
            out.append(bm.verts.new((rr * cos(a), rr * sin(a), zs[i] if zs else z)))
        return out
    rimz = [1.86, 1.95, 2.12, 2.31, 2.40, 2.27, 2.05, 1.93, 1.84, 1.79, 1.88, 2.00, 1.90, 1.81, 1.77, 1.82]
    rings = [ring(0.395, 0.44), ring(0.388, 1.0), ring(0.38, 1.45), ring(0.376, 1.70, 0.02), ring(0.37, 0, 0.10, rimz)]
    for k in range(len(rings) - 1):
        P, Q = rings[k], rings[k + 1]
        for i in range(N): bm.faces.new([P[i], P[(i + 1) % N], Q[(i + 1) % N], Q[i]])
    inner = ring(0.19, 0, 0.15, [1.78 + 0.45 * (rimz[i] - 1.77) - 0.03 * rnd.random() for i in range(N)])
    rim = rings[-1]
    for i in range(N): bm.faces.new([rim[i], rim[(i + 1) % N], inner[(i + 1) % N], inner[i]])
    ctop = bm.verts.new((0.02, -0.01, 1.79))
    for i in range(N): bm.faces.new([inner[i], inner[(i + 1) % N], ctop])
    cbot = bm.verts.new((0, 0, 0.44))
    for i in range(N): bm.faces.new([rings[0][(i + 1) % N], rings[0][i], cbot])
    parts.append(bm_to_obj("p_shaft", bm, S))
    for k, a in enumerate((radians(-60), radians(-110), radians(35))):
        parts.append(rock("p_fragment%d" % k, (0.86 * cos(a), 0.86 * sin(a), 0), rnd.uniform(0.13, 0.19), S, rnd, 0.55, 11, 0.0))
    return finalize2("broken-stone-pillar", parts)

def build_rubble(M):
    S = M["stone"]; rnd = random.Random(202); parts = []
    def rot(tilt): return Euler((radians(rnd.uniform(-tilt, tilt)), radians(rnd.uniform(-tilt, tilt)), rnd.uniform(0, 2 * pi))).to_matrix()
    def blk(nm, x, y, zb, size, tilt):
        R = rot(tilt); h = Vector(size) / 2
        dz = min((R @ Vector((sx * h.x, sy * h.y, sz * h.z))).z for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1))
        parts.append(box(nm, (x, y, zb - dz), size, S, 0.018, R))
    for i in range(8):
        a = 2 * pi * i / 8 + rnd.uniform(-0.2, 0.2); rr = rnd.uniform(0.48, 0.62)
        blk("rb0_%d" % i, rr * cos(a), rr * sin(a), -0.01, (rnd.uniform(0.40, 0.56), rnd.uniform(0.26, 0.34), rnd.uniform(0.20, 0.28)), 14)
    for i in range(2): blk("rbc_%d" % i, rnd.uniform(-0.12, 0.12), rnd.uniform(-0.12, 0.12), -0.01, (0.5, 0.32, 0.26), 6)
    for i in range(5):
        a = 2 * pi * i / 5 + rnd.uniform(-0.3, 0.3); rr = rnd.uniform(0.18, 0.32)
        blk("rb1_%d" % i, rr * cos(a), rr * sin(a), 0.16, (rnd.uniform(0.38, 0.5), rnd.uniform(0.25, 0.32), rnd.uniform(0.2, 0.26)), 22)
    for i in range(2):
        blk("rb2_%d" % i, rnd.uniform(-0.12, 0.12), rnd.uniform(-0.12, 0.12), 0.38, (0.42, 0.28, 0.22), 28)
    for i in range(14):
        a = rnd.uniform(0, 2 * pi); rr = rnd.uniform(0.25, 0.85)
        zb = 0.0 if rr > 0.6 else rnd.uniform(0.1, 0.35)
        parts.append(rock("rs_%d" % i, (rr * cos(a), rr * sin(a), 0), rnd.uniform(0.06, 0.13), S, rnd, 0.55, 9, zb))
    return finalize2("stone-rubble-pile", parts)

def build_chains(M):
    I = M["iron"]; parts = []
    parts.append(box("ch_plate", (0, -0.015, 0), (0.62, 0.03, 0.20), I, 0.006))
    for i, (x, z) in enumerate([(-0.27, 0.065), (0.27, 0.065), (-0.27, -0.065), (0.27, -0.065), (0, 0.06), (0, -0.06)]):
        rivet(parts, I, "ch_rv%d" % i, x, z, -0.03)
    for side, x, nl in ((0, -0.20, 9), (1, 0.20, 6)):
        X = Matrix.Translation((x, -0.005, 0)) @ Matrix.Rotation(radians(90), 4, 'X')
        parts.append(lathe("ch_peg%d" % side, [(0, 0), (0.022, 0), (0.022, 0.085), (0.034, 0.088), (0.034, 0.10), (0, 0.104)], I, 12, xform=X))
        ry = -0.065
        parts.append(torus("ch_ring%d" % side, (x, ry, -0.025), 0.06, 0.013, (0, 1, 0), I, 24, 8))
        zc = -0.085 + 2 * LINK_RW - (LINK_S / 2 + LINK_A)
        sd = (0, 1, 0)
        for i in range(nl):
            sd = (0, 1, 0) if i % 2 == 0 else (1, 0, 0)
            parts.append(chain_link("ch_l%d_%d" % (side, i), (x, ry, zc - i * PITCH), (0, 0, -1), sd, I))
        last = zc - (nl - 1) * PITCH
        top = last - (LINK_S / 2 + LINK_A) + 2 * LINK_RW
        parts.append(torus("ch_end%d" % side, (x, ry, top - 0.05), 0.05, 0.014, sd, I, 24, 8))
    return finalize2("iron-wall-chains", parts)

def sword(M, nm, L, w, X, parts):
    I = M["iron"]; seg = []
    zs = [0.0, 0.05, 0.12, 0.45, L]; ws = [0.003, 0.016, w * 0.92, w, w * 1.05]
    profs = []
    for ww in ws:
        t = 0.006 if ww > 0.01 else 0.0025
        profs.append([(ww, 0), (0, t), (-ww, 0), (0, -t)])
    seg.append(sweep(nm + "_blade", [(0, 0, z) for z in zs], None, I, normal=(1, 0, 0), profs=profs))
    seg.append(box(nm + "_guard", (0, 0, L + 0.012), (0.19, 0.032, 0.026), I, 0.005))
    seg.append(lathe(nm + "_grip", [(0, L + 0.02), (0.016, L + 0.02), (0.016, L + 0.185), (0, L + 0.185)], M["leather"], 10))
    seg.append(lathe(nm + "_pommel", [(0, L + 0.18), (0.02, L + 0.183), (0.03, L + 0.2), (0.022, L + 0.218), (0, L + 0.222)], I, 12))
    for o in seg: o.data.transform(X); parts.append(o)

def spear(M, nm, X, parts):
    I = M["iron"]; seg = []
    seg.append(lathe(nm + "_ferrule", [(0, 0), (0.015, 0), (0.02, 0.05), (0, 0.052)], I, 10))
    seg.append(lathe(nm + "_shaft", [(0, 0.04), (0.017, 0.04), (0.017, 0.99), (0, 0.99)], M["wood_z"], 10))
    seg.append(lathe(nm + "_socket", [(0, 0.95), (0.021, 0.95), (0.021, 0.99), (0.015, 1.01), (0, 1.012)], I, 10))
    zs = [1.0, 1.04, 1.09, 1.15, 1.18]; ws = [0.012, 0.03, 0.026, 0.012, 0.003]
    profs = [[(ww, 0), (0, 0.007 if ww > 0.01 else 0.0025), (-ww, 0), (0, -(0.007 if ww > 0.01 else 0.0025))] for ww in ws]
    seg.append(sweep(nm + "_head", [(0, 0, z) for z in zs], None, I, normal=(1, 0, 0), profs=profs))
    for o in seg: o.data.transform(X); parts.append(o)

def build_rack(M):
    WZ, WX, WY = M["wood_z"], M["wood_x"], M["wood_y"]; parts = []
    for sx in (-1, 1):
        x = sx * 0.62
        parts.append(box("rk_foot%d" % sx, (x, 0, 0.045), (0.12, 0.56, 0.09), WY, 0.012))
        parts.append(box("rk_post%d" % sx, (x, 0.03, 0.70), (0.09, 0.09, 1.30), WZ, 0.01))
        parts.append(tag(lathe("rk_cap%d" % sx, [(0, 1.335), (0.07, 1.335), (0.07, 1.36), (0, 1.40)], WZ, 4, a0=pi / 4, a1=pi / 4 + 2 * pi,
                               xform=Matrix.Translation((x, 0.03, 0))), 0.004))
        for sy, y0 in ((-1, -0.24), (1, 0.25)):
            p0 = Vector((x, y0, 0.07)); p1 = Vector((x, 0.03, 0.40)); d = (p1 - p0)
            W = d.normalized(); U = Vector((1, 0, 0)); V = W.cross(U)
            parts.append(tag(oriented_box("rk_brace%d%d" % (sx, sy), (p0 + p1) / 2, U, V, W, 0.028, 0.022, d.length / 2, WZ), 0.006))
    parts.append(box("rk_shelf", (0, 0, 0.175), (1.30, 0.24, 0.05), WX, 0.008))
    parts.append(box("rk_toprail", (0, 0.06, 1.10), (1.30, 0.06, 0.07), WX, 0.008))
    parts.append(box("rk_backrail", (0, 0.08, 0.62), (1.30, 0.05, 0.06), WX, 0.008))
    th = radians(5.3)
    sword(M, "rk_sword_long", 0.80, 0.026, Matrix.Translation((-0.35, -0.07, 0.20)) @ Matrix.Rotation(-th, 4, 'X'), parts)
    spear(M, "rk_spear", Matrix.Translation((0.0, -0.07, 0.20)) @ Matrix.Rotation(-th, 4, 'X'), parts)
    sword(M, "rk_sword_short", 0.70, 0.024, Matrix.Translation((0.35, -0.065, 0.20)) @ Matrix.Rotation(-th * 0.95, 4, 'X'), parts)
    return finalize2("wooden-weapon-rack", parts)

def build_brazier(M):
    I = M["iron"]; C = M["coals"]; parts = []; rnd = random.Random(505)
    parts.append(lathe("bz_bowl", [(0, 0.93), (0.10, 0.935), (0.22, 0.97), (0.31, 1.05), (0.355, 1.12), (0.372, 1.142), (0.366, 1.156),
                                   (0.345, 1.15), (0.33, 1.12), (0.29, 1.065), (0.21, 1.0), (0.09, 0.968), (0, 0.962)], I, 32))
    parts.append(torus("bz_rim", (0, 0, 1.152), 0.368, 0.014, (0, 0, 1), I, 48, 8))
    parts.append(lathe("bz_bed", [(0, 1.03), (0.30, 1.055), (0.318, 1.09), (0.22, 1.115), (0, 1.125)], C, 24))
    def rz(z):
        t = min(max(z, 0.0), 1.0); s = t * t * (3 - 2 * t); return 0.44 - 0.20 * s
    for k in range(3):
        a = radians(90 + 120 * k); cu = Vector((cos(a), sin(a), 0))
        path = [tuple(cu * rz(z) + Vector((0, 0, z))) for z in [0.03 + 0.97 * i / 16 for i in range(17)]]
        parts.append(sweep("bz_leg%d" % k, path, [(0.017, 0), (0, 0.017), (-0.017, 0), (0, -0.017)], I, normal=(-sin(a), cos(a), 0)))
        parts.append(lathe("bz_foot%d" % k, [(0, 0), (0.05, 0), (0.046, 0.022), (0.03, 0.032), (0, 0.036)], I, 12, xform=Matrix.Translation(cu * rz(0.03))))
        tz = (cu * (-0.108) + Vector((0, 0, 1))).normalized()
        parts.append(torus("bz_collar%d" % k, cu * rz(0.88) + Vector((0, 0, 0.88)), 0.024, 0.008, tz, I, 12, 6))
    parts.append(torus("bz_brace", (0, 0, 0.45), rz(0.45), 0.012, (0, 0, 1), I, 48, 6))
    for i in range(18):
        a = rnd.uniform(0, 2 * pi); rr = 0.27 * sqrt(rnd.random())
        zb = 1.125 - 0.06 * (rr / 0.3) ** 2 - 0.015
        parts.append(rock("bz_coal%d" % i, (rr * cos(a), rr * sin(a), 0), rnd.uniform(0.035, 0.055), C, rnd, 0.7, 9, zb))
    return finalize2("iron-brazier", parts)

def build_grate(M):
    I = M["iron"]; parts = []
    for sx in (-1, 1): parts.append(box("gr_stile%d" % sx, (sx * 0.95, 0, 1.1), (0.10, 0.08, 2.2), I, 0.008))
    for j, z in enumerate((0.05, 2.15)): parts.append(box("gr_rail%d" % j, (0, 0, z), (1.99, 0.076, 0.10), I, 0.008))
    xs = [-0.8 + 0.2 * i for i in range(9)]
    for i, x in enumerate(xs):
        parts.append(lathe("gr_bar%d" % i, [(0, 0.07), (0.02, 0.07), (0.02, 2.13), (0, 2.13)], I, 8, xform=Matrix.Translation((x, 0, 0))))
    zs = [0.62, 1.22, 1.78]
    for j, z in enumerate(zs): parts.append(box("gr_strap%d" % j, (0, -0.03, z), (1.84, 0.024, 0.065), I, 0.004))
    k = 0
    for z in zs:
        for x in xs: rivet(parts, I, "gr_rv%d" % k, x, z, -0.042, 0.014); k += 1
    for sx in (-1, 1):
        for z in (0.16, 1.1, 2.04): rivet(parts, I, "gr_crv%d" % k, sx * 0.95, z, -0.04, 0.018); k += 1
    parts.append(box("gr_lock", (0.93, -0.05, 1.0), (0.13, 0.03, 0.2), I, 0.006))
    for j, z in enumerate((0.42, 1.80)): parts.append(box("gr_hinge%d" % j, (-0.90, -0.05, z), (0.18, 0.03, 0.08), I, 0.006))
    return finalize2("iron-grate-panel", parts)

def build_tomb(M):
    S = M["stone_dark"]; parts = []
    parts.append(box("tb_plinth", (0, 0, 0.06), (2.2, 1.0, 0.12), S, 0.015))
    parts.append(box("tb_band_low", (0, 0, 0.15), (2.10, 0.92, 0.07), S, 0.012))
    parts.append(box("tb_body", (0, 0, 0.41), (2.02, 0.84, 0.58), S, 0.01))
    parts.append(box("tb_band_top", (0, 0, 0.655), (2.10, 0.92, 0.06), S, 0.012))
    for sy in (-1, 1):
        for sx in (-1, 0, 1): parts.append(box("tb_panel%d%d" % (sy, sx), (sx * 0.64, sy * 0.425, 0.40), (0.52, 0.03, 0.30), S, 0.006))
    for sx in (-1, 1): parts.append(box("tb_endpanel%d" % sx, (sx * 1.015, 0, 0.40), (0.03, 0.52, 0.30), S, 0.006))
    parts.append(box("tb_lid", (0, 0, 0.73), (2.16, 0.98, 0.08), S, 0.02))
    bm = bmesh.new()
    vb = [bm.verts.new((sx * 1.07, sy * 0.47, 0.765)) for (sx, sy) in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    vt = [bm.verts.new((sx * 0.93, sy * 0.33, 0.85)) for (sx, sy) in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    bm.faces.new(vb[::-1]); bm.faces.new(vt)
    for i in range(4): bm.faces.new([vb[i], vb[(i + 1) % 4], vt[(i + 1) % 4], vt[i]])
    parts.append(tag(bm_to_obj("tb_lid_hip", bm, S), 0.012))
    return finalize2("stone-tomb-slab", parts)

def build_lectern(M):
    WX, WY, WZ = M["wood_x"], M["wood_y"], M["wood_z"]; L = M["leather"]; parts = []
    parts.append(box("lc_footx", (0, 0, 0.04), (0.62, 0.10, 0.08), WX, 0.01))
    parts.append(box("lc_footy", (0, 0, 0.0425), (0.10, 0.62, 0.085), WY, 0.01))
    parts.append(tag(lathe("lc_post", [(0, 0.06), (0.075, 0.06), (0.075, 0.12), (0.055, 0.15), (0.055, 0.85), (0.07, 0.88), (0.07, 0.93), (0, 0.95)],
                           WZ, 8, a0=pi / 8, a1=pi / 8 + 2 * pi), 0.005))
    parts.append(box("lc_head", (0, 0, 0.99), (0.48, 0.16, 0.10), WX, 0.008))
    R = Matrix.Rotation(radians(28), 3, 'X'); cb = Vector((0, 0, 1.08))
    def fb(nm, lc, half, mat, bev):
        parts.append(box(nm, cb + R @ Vector(lc), [h * 2 for h in half], mat, bev, R))
    fb("lc_board", (0, 0, 0), (0.32, 0.23, 0.015), WX, 0.006)
    fb("lc_lip", (0, -0.218, 0.035), (0.32, 0.012, 0.02), WX, 0.004)
    for sx in (-1, 1): fb("lc_bracket%d" % sx, (sx * 0.2, 0, -0.05), (0.02, 0.18, 0.04), WY, 0.005)
    t0 = 0.015
    fb("lc_cover_back", (0, 0.02, t0 + 0.003), (0.155, 0.20, 0.004), L, 0.002)
    fb("lc_pages", (0.005, 0.02, t0 + 0.028), (0.145, 0.188, 0.022), M["pages"], 0.002)
    fb("lc_cover_top", (0, 0.02, t0 + 0.053), (0.155, 0.20, 0.004), L, 0.002)
    fb("lc_spine", (-0.152, 0.02, t0 + 0.028), (0.009, 0.20, 0.029), L, 0.004)
    fb("lc_clasp", (0.155, 0.02, t0 + 0.028), (0.008, 0.025, 0.03), M["iron"], 0.002)
    return finalize2("wooden-lectern", parts)

def handle(nm, base, ang, pts, r, mat):
    cu = Vector((cos(ang), sin(ang), 0)); b = Vector(base)
    path = [b + cu * u + Vector((0, 0, z)) for (u, z) in pts]
    prof = [(r * cos(2 * pi * q / 6), r * sin(2 * pi * q / 6)) for q in range(6)]
    return sweep(nm, path, prof, mat, normal=(-sin(ang), cos(ang), 0))

def build_jars(M):
    parts = []; A = (-0.12, 0.12, 0); B = (0.30, -0.05, 0); Cc = (-0.05, -0.27, 0)
    parts.append(lathe("jr_amphora", [(0, 0), (0.06, 0), (0.066, 0.03), (0.05, 0.06), (0.12, 0.20), (0.19, 0.38), (0.20, 0.46), (0.17, 0.56),
                                       (0.075, 0.64), (0.06, 0.70), (0.07, 0.76), (0.075, 0.79), (0.065, 0.80), (0.05, 0.795), (0.048, 0.74), (0, 0.72)],
                       M["terracotta"], 24, xform=Matrix.Translation(A)))
    for k, ang in enumerate((radians(20), radians(200))):
        parts.append(handle("jr_ah%d" % k, A, ang, [(0.05, 0.725), (0.11, 0.748), (0.15, 0.71), (0.165, 0.64), (0.158, 0.565)], 0.015, M["terracotta"]))
    parts.append(lathe("jr_storage", [(0, 0), (0.12, 0), (0.135, 0.02), (0.20, 0.12), (0.235, 0.26), (0.22, 0.38), (0.16, 0.46), (0.13, 0.48),
                                       (0.14, 0.50), (0.135, 0.515), (0.115, 0.51), (0.11, 0.47), (0, 0.45)], M["stoneware"], 24, xform=Matrix.Translation(B)))
    parts.append(lathe("jr_jug", [(0, 0), (0.07, 0), (0.08, 0.02), (0.11, 0.10), (0.115, 0.17), (0.09, 0.24), (0.05, 0.28), (0.055, 0.31),
                                   (0.05, 0.32), (0.04, 0.315), (0.038, 0.29), (0, 0.27)], M["terracotta2"], 20, xform=Matrix.Translation(Cc)))
    parts.append(handle("jr_jh", Cc, radians(-150), [(0.035, 0.285), (0.10, 0.295), (0.135, 0.24), (0.125, 0.17), (0.10, 0.125)], 0.012, M["terracotta2"]))
    return finalize2("clay-jars-cluster", parts)

def build_sconce(M):
    I = M["iron"]; W = M["wax"]; F = M["flame"]; parts = []; rnd = random.Random(1010)
    X = Matrix.Rotation(radians(90), 4, 'X') @ Matrix.Diagonal((0.075, 0.17, 1.0, 1.0))
    parts.append(lathe("sc_plate", [(0, 0), (1.0, 0), (1.0, 0.008), (0.88, 0.013), (0, 0.013)], I, 32, xform=X))
    for j, z in enumerate((0.13, -0.13, 0.05)): rivet(parts, I, "sc_rv%d" % j, 0, z, -0.013, 0.012)
    sq = [(0.011, 0), (0, 0.011), (-0.011, 0), (0, -0.011)]
    parts.append(sweep("sc_arm", [(0, -0.008, -0.07), (0, -0.05, -0.085), (0, -0.10, -0.088), (0, -0.15, -0.078), (0, -0.185, -0.058), (0, -0.196, -0.042)],
                       sq, I, normal=(1, 0, 0)))
    sq2 = [(0.007, 0), (0, 0.007), (-0.007, 0), (0, -0.007)]
    parts.append(sweep("sc_brace", [(0, -0.008, -0.14), (0, -0.04, -0.14), (0, -0.075, -0.125), (0, -0.095, -0.10), (0, -0.10, -0.082)], sq2, I, normal=(1, 0, 0)))
    parts.append(box("sc_bar", (0, -0.195, -0.045), (0.30, 0.022, 0.016), I, 0.004))
    Z0 = -0.039
    for k, (x, h) in enumerate(((-0.115, 0.075), (0.0, 0.105), (0.115, 0.06))):
        T = Matrix.Translation((x, -0.195, Z0))
        parts.append(lathe("sc_cup%d" % k, [(0, 0), (0.036, 0), (0.042, 0.012), (0.038, 0.014), (0.033, 0.005), (0, 0.005)], I, 20, xform=T))
        parts.append(lathe("sc_socket%d" % k, [(0, 0.003), (0.03, 0.003), (0.03, 0.028), (0.026, 0.028), (0.026, 0.012), (0, 0.012)], I, 16, xform=T))
        parts.append(lathe("sc_candle%d" % k, [(0, 0.013), (0.024, 0.013), (0.024, h), (0.0215, h + 0.006), (0.012, h + 0.003), (0, h + 0.004)], W, 16, xform=T))
        parts.append(rock("sc_drip%d" % k, (x + 0.021, -0.195 - 0.008, Z0 + h * 0.7), 0.008, W, rnd, 1.8, 8))
        parts.append(lathe("sc_wick%d" % k, [(0, h), (0.0025, h), (0.0025, h + 0.016), (0, h + 0.017)], I, 6, xform=T))
        parts.append(lathe("sc_flame%d" % k, [(0, h + 0.008), (0.006, h + 0.011), (0.0095, h + 0.019), (0.008, h + 0.029), (0.004, h + 0.040), (0, h + 0.048)], F, 12, xform=T))
    return finalize2("iron-candle-sconce", parts)

BUILDERS = {"broken-stone-pillar": build_pillar, "stone-rubble-pile": build_rubble, "iron-wall-chains": build_chains,
            "wooden-weapon-rack": build_rack, "iron-brazier": build_brazier, "iron-grate-panel": build_grate,
            "stone-tomb-slab": build_tomb, "wooden-lectern": build_lectern, "clay-jars-cluster": build_jars, "iron-candle-sconce": build_sconce}
NORMALIZE = {"stone-rubble-pile": dict(width=1.8), "iron-brazier": dict(height=1.2, recenter=False), "wooden-lectern": dict(height=1.25, recenter=False)}
WALL = {"iron-wall-chains": 1.45, "iron-candle-sconce": 1.25}
GRID = {"iron-grate-panel": (-6, 2), "broken-stone-pillar": (-3, 2), "wooden-weapon-rack": (0, 2), "iron-wall-chains": (3, 2), "iron-candle-sconce": (6, 2),
        "stone-tomb-slab": (-6, -2), "stone-rubble-pile": (-3, -2), "iron-brazier": (0, -2), "wooden-lectern": (3, -2), "clay-jars-cluster": (6, -2)}

def inst(src, coll, loc, rz=0.0, name=None):
    o = bpy.data.objects.new(name or src.name + "_inst", src.data); coll.objects.link(o)
    o.location = loc; o.rotation_euler = (0, 0, radians(rz)); return o

def place_set(P, M, coll, pre, layout, stands_coll):
    objs = []
    for nm, (x, y, rz) in layout.items():
        z = WALL.get(nm, 0.0)
        objs.append(inst(P[nm], coll, (x, y, z), rz, pre + nm))
        if nm in WALL:
            h = z + 0.20; R = Matrix.Rotation(radians(rz), 3, 'Z'); back = R @ Vector((0, 0.127, 0))
            st = box(pre + "stand_" + nm, (x + back.x, y + back.y, h / 2), (0.9 if nm == "iron-wall-chains" else 0.55, 0.25, h), M["stand"], 0.0, R)
            move_to(st, stands_coll)
    return objs

def main():
    sc = reset(); M = build_materials()
    kit = bpy.data.collections.new("Kit_Pieces_AtOrigin"); sc.collection.children.link(kit)
    P = {}; scales = {}
    for nm in PIECES:
        ob = BUILDERS[nm](M)
        scales[nm] = ground_center(ob, **NORMALIZE[nm]) if nm in NORMALIZE else 1.0
        move_to(ob, kit); P[nm] = ob
    report = {"kit": KIT, "blender": bpy.app.version_string, "preclean": PRECLEAN, "normalize_scale": scales,
              "pieces": {nm: mesh_checks(P[nm]) for nm in PIECES},
              "pivots": {"floor": "footprint centre on ground (0,0,0)", "wall": "back-centre of wall plate (0,0,0), wall plane y=0, prop faces -Y"}}
    for nm in PIECES: print("CHECK", nm, json.dumps({k: report["pieces"][nm][k] for k in ("tris", "degenerate_tris_lt_1e-9", "sliver_tris_lt_1e-6", "nonmanifold_edges", "inward_shells", "uv_in_0_1", "uv_overlap_cells", "dims_m", "bbox_min")}))
    grid = bpy.data.collections.new("Layout_Grid"); sc.collection.children.link(grid)
    stands = bpy.data.collections.new("RenderOnly_Stands"); sc.collection.children.link(stands)
    g_objs = place_set(P, M, grid, "SC_", {k: (v[0], v[1], 0) for k, v in GRID.items()}, stands)
    scl = bpy.data.collections.new("Layout_Scale"); sc.collection.children.link(scl)
    stands2 = bpy.data.collections.new("RenderOnly_Stands_Scale"); sc.collection.children.link(stands2)
    place_set(P, M, scl, "SF_", {k: (v[0], v[1], 0) for k, v in GRID.items()}, stands2)
    scale_figure(M, "Fig_Front", (1.5, -2.0, 0), scl); scale_figure(M, "Fig_Back", (1.55, 2.25, 0), scl)
    ca = bpy.data.collections.new("Layout_CloseA"); sc.collection.children.link(ca)
    sa = bpy.data.collections.new("RenderOnly_Stands_A"); sc.collection.children.link(sa)
    place_set(P, M, ca, "CA_", {"wooden-weapon-rack": (-1.45, 0.35, 0), "iron-brazier": (0, -0.1, 0), "iron-wall-chains": (1.25, 0.45, 0)}, sa)
    cb_ = bpy.data.collections.new("Layout_CloseB"); sc.collection.children.link(cb_)
    sb = bpy.data.collections.new("RenderOnly_Stands_B"); sc.collection.children.link(sb)
    place_set(P, M, cb_, "CB_", {"iron-candle-sconce": (-0.95, 0.35, 0), "wooden-lectern": (0, 0, 0), "clay-jars-cluster": (0.95, -0.05, 0)}, sb)
    setup_world_and_lights(sc, M); setup_render(sc, 0.3); sc.cycles.samples = 16 if QUICK else 28
    kit.hide_render = True
    os.makedirs(REN, exist_ok=True); os.makedirs(EXP, exist_ok=True)
    cam_g = setup_camera("Cam_Grid", world_points(list(grid.objects) + list(stands.objects)), 30, 12, 1.05)
    cam_s = setup_camera("Cam_Scale", world_points(list(scl.objects) + list(stands2.objects)), 24, 12, 1.05)
    cam_a = setup_camera("Cam_CloseA", world_points(list(ca.objects) + list(sa.objects)), 18, 18, 1.08)
    cam_b = setup_camera("Cam_CloseB", world_points(list(cb_.objects) + list(sb.objects)), 22, 16, 1.10)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + ".blend"))
    allc = [kit, grid, stands, scl, stands2, ca, sa, cb_, sb]
    if DO_RENDER:
        render_to(sc, cam_g, "preview-showcase-grid.png", [grid, stands], allc)
        render_to(sc, cam_s, "preview-scale-figure.png", [scl, stands2], allc)
        render_to(sc, cam_a, "preview-closeup-brazier-rack-chains.png", [ca, sa], allc)
        render_to(sc, cam_b, "preview-closeup-lectern-jars-sconce.png", [cb_, sb], allc)
    if DO_EXPORT:
        kit.hide_render = False; report["bake"] = {}; files = []
        for nm in PIECES:
            report["bake"][nm] = bake_piece(sc, P[nm], nm)
            met, rough = FINAL_PBR[nm]; b = bpy.data.materials["M_" + nm].node_tree.nodes["Principled BSDF"]
            b.inputs["Metallic"].default_value = met; b.inputs["Roughness"].default_value = rough
            report["bake"][nm]["metallic_roughness"] = [met, rough]
        for nm in PIECES: files += export_sel([P[nm]], os.path.join(EXP, nm))
        files += export_sel(g_objs, os.path.join(EXP, KIT + "-showcase"))
        report["exports"] = [os.path.relpath(f, ROOT) for f in files]
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + "-baked-export.blend"), copy=True)
    with open(os.path.join(ROOT, "build_report.json"), "w") as f: json.dump(report, f, indent=2)
    print("DONE_REPORT")

main()
