"""
World Village & Road Clutter Pack (10 pieces + showcase) - Blender 4.2.5 LTS build script.
Personal CRPG kit for Anthony Roy (via Wesley, 2026-12-13). DRAFT.
Run: /workspace/tools/blender --background --factory-startup --python build_village_road_clutter.py -- [--render] [--export] [--quick] [--only=name]
1 BU = 1 m, Z up in Blender (exported Y up). Every piece pivots on the ground (min Z = 0) at the centre of its base/post/footprint.
Common helpers (shaders, lathe/sweep, QC C1 clean_bmesh, mesh_checks, lights, bake, export, verify) are copied
verbatim from the post-C1 Kit 7 script (elder-stair-and-bridge) between the CLUTTER COMMON markers.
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

# ============================================================== VILLAGE & ROAD CLUTTER
KIT = "world-village-and-road-clutter"
random.seed(23)
SAMPLES = 16 if QUICK else 28

# ---------------------------------------------------------------- weathered procedural materials (baked to BaseColor + Normal)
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

def build_materials():
    WD1, WD2 = (0.135, 0.090, 0.055), (0.20, 0.185, 0.165)      # weathered timber: brown -> silvered grey
    return {
        "wood_v": proc_material("M_Timber_V", WD1, WD2, wave='X', wscale=5.0, moss=0.25),
        "wood_h": proc_material("M_Timber_H", WD1, WD2, wave='Z', wscale=5.0, moss=0.2),
        "shingle": proc_material("M_Shingle", (0.11, 0.085, 0.060), (0.16, 0.16, 0.15), wave='Y', wscale=7.0, moss=0.55),
        "chest": proc_material("M_ChestPlanks", (0.15, 0.090, 0.050), (0.20, 0.15, 0.10), wave='Z', wscale=4.0, axis='Z', level=0.11, seam_w=0.003),
        "staves": proc_material("M_BucketStaves", (0.16, 0.105, 0.060), (0.21, 0.17, 0.12), wave='Z', wscale=4.0, axis='Z', radial=18, seam_w=0.0025),
        "bark": proc_material("M_Bark", (0.075, 0.055, 0.038), (0.12, 0.10, 0.075), wave='Z', wscale=14.0, wdist=12.0, bump=0.6, moss=0.35),
        "split": proc_material("M_SplitWood", (0.46, 0.36, 0.23), (0.36, 0.27, 0.17), wave='X', wscale=9.0, bump=0.25),
        "iron": proc_material("M_ForgedIron", (0.040, 0.040, 0.042), (0.060, 0.058, 0.055), rough=(0.5, 0.7), nscale=6.0, rust=0.55, bump=0.3),
        "stone": proc_material("M_FieldStone", (0.20, 0.20, 0.19), (0.13, 0.13, 0.125), nscale=4.0, moss=0.6, bump=0.5),
        "well_stone": proc_material("M_WellMasonry", (0.21, 0.205, 0.19), (0.14, 0.14, 0.13), nscale=4.0, axis='Z', radial=22, level=0.172, stagger=True, seam_w=0.008, moss=0.5, bump=0.5),
        "coping": proc_material("M_WellCoping", (0.23, 0.225, 0.21), (0.16, 0.16, 0.15), nscale=4.0, axis='Z', radial=14, seam_w=0.006, moss=0.7, bump=0.5),
        "mile_stone": proc_material("M_MilestoneStone", (0.25, 0.24, 0.215), (0.16, 0.155, 0.14), nscale=3.0, moss=0.8, bump=0.6),
        "rope": proc_material("M_Hemp", (0.36, 0.29, 0.17), (0.27, 0.21, 0.12), wave='DIAGONAL', wscale=38.0, wdist=1.0, bump=0.6),
        "char": proc_material("M_Charcoal", (0.022, 0.020, 0.018), (0.06, 0.055, 0.05), wave='Z', wscale=16.0, bump=0.6),
        "ash": proc_material("M_Ash", (0.10, 0.095, 0.09), (0.05, 0.047, 0.045), nscale=8.0, bump=0.3),
        "water": proc_material("M_WellWater", (0.015, 0.025, 0.022), (0.02, 0.03, 0.028), rough=(0.05, 0.12), bump=0.05),
        "ember": ember_material("M_Embers", 2.5),
        "floor": simple_material("M_Floor", (0.18, 0.18, 0.185), 0.8),
        "figure": simple_material("M_Figure", (0.035, 0.035, 0.038), 0.7)}

# ---------------------------------------------------------------- geometry helpers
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

# ---------------------------------------------------------------- pieces
def build_signpost(M):
    parts = [lathe("post", [(0, 0), (0.075, 0), (0.074, 1.2), (0.071, 2.2), (0.06, 2.27), (0.035, 2.3), (0, 2.3)], M["wood_v"], 10)]
    for k, (z, az, tilt, ln) in enumerate([(2.04, 20, 4, 0.72), (1.80, 155, -5, 0.64), (1.57, -65, 3, 0.58)]):
        pts = [(0.03, -0.085), (ln - 0.10, -0.085), (ln, 0.0), (ln - 0.10, 0.085), (0.03, 0.085)]
        xf = Matrix.Translation((0, 0, z)) @ Matrix.Rotation(radians(az), 4, 'Z') @ Matrix.Rotation(radians(tilt), 4, 'Y') @ Matrix.Rotation(radians(90), 4, 'X')
        parts.append(prism("board_%d" % k, pts, 0.03, M["wood_h"], xf, bevel=True))
        pc = Matrix.Translation((0, 0, z)) @ Matrix.Rotation(radians(az), 4, 'Z') @ Vector((0.11, 0, 0))   # iron nail head through each board
        d = Matrix.Rotation(radians(az), 4, 'Z').to_3x3() @ Vector((0, 1, 0))
        parts.append(rod("nail_%d" % k, pc - d * 0.03, pc + d * 0.024, 0.011, 0.011, M["iron"], 8))
    for i in range(6):
        a = 2 * pi * i / 6 + random.uniform(-0.3, 0.3); r = 0.14 + random.uniform(-0.02, 0.03)
        s = random.uniform(0.09, 0.14)
        parts.append(rock("base_stone_%d" % i, (r * cos(a), r * sin(a), s * 0.25), (s * 1.2, s, s * 0.8), M["stone"], rz=random.uniform(0, 180)))
    return finalize("road_signpost", parts, bevel=0.006)

def build_cartwheel(M):
    C = 0.55; A = (0, 1, 0); parts = []
    parts.append(band("iron_tire", (0, 0, C), A, 0.539, 0.075, 0.022, M["iron"], 48))
    parts.append(band("felloe", (0, 0, C), A, 0.494, 0.064, 0.074, M["wood_h"], 48))
    xf = Matrix.Translation((0, 0, C)) @ Matrix.Rotation(radians(-90), 4, 'X')
    parts.append(lathe("hub", [(0, -0.13), (0.055, -0.13), (0.085, -0.095), (0.096, -0.035), (0.096, 0.035), (0.085, 0.095), (0.055, 0.13), (0, 0.13)], M["wood_h"], 16, xform=xf))
    parts.append(lathe("axle_box", [(0, -0.142), (0.034, -0.142), (0.038, -0.138), (0.038, 0.138), (0.034, 0.142), (0, 0.142)], M["iron"], 12, xform=xf))
    for y in (-0.06, 0.06):
        parts.append(band("hub_band_%d" % (y > 0), (0, y, C), A, 0.097, 0.026, 0.012, M["iron"], 24))
    for k in range(12):
        t = 2 * pi * k / 12 + pi / 12; d = Vector((cos(t), 0, sin(t)))
        parts.append(rod("spoke_%d" % k, Vector((0, 0, C)) + d * 0.075, Vector((0, 0, C)) + d * 0.478, 0.022, 0.016, M["wood_v"], 8))
    return finalize("wooden_cartwheel", parts, bevel=0.0)

def build_hitching(M):
    parts = []
    for i, x in enumerate((-0.85, 0.85)):
        parts.append(lathe("post_%d" % i, [(0, 0), (0.078, 0), (0.072, 0.55), (0.075, 1.0), (0.062, 1.08), (0.04, 1.1), (0, 1.1)], M["wood_v"], 10,
                           xform=Matrix.Translation((x, 0, 0))))
    parts.append(rod("rail", (-1.0, 0, 0.965), (1.0, 0, 0.965), 0.058, 0.054, M["wood_h"], 10, ch=0.012))
    for i, x in enumerate((-0.42, 0.42)):
        parts.append(ring("tie_ring_%d" % i, (x, 0, 0.965 - 0.058 - 0.030), (0, 1, 0), 0.04, 0.008, M["iron"], 24, 8))
        parts.append(band("tie_staple_%d" % i, (x, 0, 0.965), (1, 0, 0), 0.06, 0.02, 0.008, M["iron"], 20))
    return finalize("hitching_post", parts, bevel=0.0)

def bucket_parts(M, s=1.0, tilt=75.0, pre="b"):
    H = 0.38 * s; rb = 0.135 * s; rt = 0.165 * s; t = 0.014 * s; fb = 0.035 * s
    rin_b = rb + (rt - rb) * fb / H - t
    parts = [lathe(pre + "_body", [(0, 0), (rb, 0), (rt, H), (rt - t, H), (rin_b, fb), (0, fb)], M["staves"], 32)]
    for k, z in enumerate((0.065 * s, 0.30 * s)):
        r = rb + (rt - rb) * z / H; hw = 0.016 * s
        parts.append(lathe(pre + "_band_%d" % k, [(r - 0.004 * s, z - hw), (r + 0.005 * s, z - hw), (r + 0.005 * s, z + hw), (r - 0.004 * s, z + hw)], M["iron"], 32, closed_loop=True))
    zp = H - 0.05 * s; Rh = rt + 0.012 * s; tr = max(0.006 * s, 0.0045)
    for sx in (-1, 1):
        parts.append(box(pre + "_ear_%d" % (sx > 0), (sx * (rt + 0.002 * s), 0, zp), (0.016 * s, 0.032 * s, 0.06 * s), M["iron"], bevel=False))
    path = []
    for i in range(25):
        a = pi * i / 24; x = Rh * cos(a); zr = Rh * 0.9 * sin(a)
        path.append((x, -zr * sin(radians(tilt)), zp + zr * cos(radians(tilt))))
    parts.append(sweep(pre + "_bail", path, [(tr * cos(2 * pi * k / 6), tr * sin(2 * pi * k / 6)) for k in range(6)], M["iron"], normal=None))
    return parts, H, zp + Rh * 0.9 * cos(radians(tilt))

def build_bucket(M):
    parts, H, top = bucket_parts(M, 1.0, 72.0, "bucket")
    return finalize("wooden_bucket", parts, bevel=0.0)

def build_well(M):
    parts = []
    parts.append(lathe("well_wall", [(0.58, 0.0), (0.72, 0.0), (0.72, 0.86), (0.58, 0.86)], M["well_stone"], 48, closed_loop=True))
    parts.append(lathe("well_coping", [(0.545, 0.84), (0.735, 0.84), (0.75, 0.875), (0.75, 0.93), (0.735, 0.96), (0.545, 0.96)], M["coping"], 48, closed_loop=True))
    parts.append(lathe("well_water", [(0, 0.30), (0.60, 0.30), (0.60, 0.33), (0, 0.33)], M["water"], 32))
    ZA = 1.55
    for i, x in enumerate((-0.655, 0.655)):
        parts.append(box("well_post_%d" % i, (x, 0, (0.30 + 2.17) / 2), (0.10, 0.11, 2.17 - 0.30), M["wood_v"]))
    parts.append(box("ridge_beam", (0, 0, 2.15), (1.72, 0.09, 0.09), M["wood_h"]))
    ang = radians(36)
    for s in (-1, 1):
        d = Vector((0, s * cos(ang), -sin(ang))); n = Vector((0, s * sin(ang), cos(ang)))
        top = Vector((0, 0, 2.17))
        for k in range(4):
            c = top + d * (0.13 + 0.185 * k) + n * (0.035 + 0.012 * ((k + 1) % 2))
            parts.append(box("shingle_%d_%d" % (s > 0, k), c, (1.92, 0.24, 0.026), M["shingle"], rot=(-s * 36, 0, 0)))
        for j, x in enumerate((-0.80, 0.80)):
            c = top + d * 0.40 + n * 0.0
            parts.append(box("rafter_%d_%d" % (s > 0, j), (x, c.y, c.z), (0.06, 0.82, 0.07), M["wood_h"], rot=(-s * 36, 0, 0)))
    parts.append(rod("windlass", (-0.78, 0, ZA), (0.80, 0, ZA), 0.055, 0.055, M["wood_h"], 12, ch=0.008))
    parts.append(box("crank_arm", (0.83, 0, ZA - 0.09), (0.035, 0.055, 0.25), M["iron"], bevel=False))
    parts.append(rod("crank_grip", (0.80, 0, ZA - 0.18), (1.0, 0, ZA - 0.18), 0.02, 0.02, M["wood_h"], 8))
    for k in range(6):
        parts.append(ring("rope_wrap_%d" % k, (-0.16 + 0.026 * k, 0, ZA), (1, 0, 0), 0.055 + 0.011, 0.0115, M["rope"], 24, 8))
    bp, BH, btop = bucket_parts(M, 0.62, 0.0, "wb")
    bz = 0.985; T = Matrix.Translation((0.0, -0.066, bz))
    for p in bp: p.data.transform(T)
    parts += bp
    parts.append(rod("hang_rope", (0.0, -0.066, bz + btop - 0.012), (0.0, -0.066, ZA + 0.01), 0.01, 0.01, M["rope"], 8))
    return finalize("stone_well", parts, bevel=0.006)

def build_campfire(M):
    parts = []
    for k in range(12):
        a = 2 * pi * k / 12 + random.uniform(-0.08, 0.08); r = 0.575 + random.uniform(-0.015, 0.015)
        sx, sy, sz = random.uniform(0.17, 0.21), random.uniform(0.13, 0.17), random.uniform(0.10, 0.14)
        parts.append(rock("ring_stone_%d" % k, (r * cos(a), r * sin(a), sz * 0.36), (sx, sy, sz), M["stone"], rz=degrees_(a) + 90 + random.uniform(-15, 15)))
    parts.append(lathe("ash_bed", [(0, 0), (0.46, 0), (0.44, 0.012), (0.2, 0.024), (0, 0.026)], M["ash"], 32))
    for k in range(5):
        a = 2 * pi * k / 5 + 0.2; r = 0.30
        parts.append(rod("teepee_log_%d" % k, (r * cos(a), r * sin(a), 0.045), (0.03 * cos(a + 2.5), 0.03 * sin(a + 2.5), 0.34), 0.042, 0.028, M["char"], 10, ch=0.01))
    for k in range(3):
        a = 2 * pi * k / 3 + 0.9
        parts.append(rod("fallen_log_%d" % k, (0.42 * cos(a), 0.42 * sin(a), 0.046), (0.12 * cos(a + 0.3), 0.12 * sin(a + 0.3), 0.05), 0.044, 0.036, M["char"], 10, ch=0.01))
    for k in range(18):
        a = random.uniform(0, 2 * pi); r = random.uniform(0.0, 0.22) ** 0.9; s = random.uniform(0.05, 0.09)
        parts.append(rock("ember_%d" % k, (r * cos(a), r * sin(a), s * 0.25), (s, s * 0.8, s * 0.6), M["ember"], subd=1, jit=0.2, rz=random.uniform(0, 180)))
    apex = Vector((0, 0, 1.05))
    for k, deg in enumerate((15, 135, 255)):
        a = radians(deg); g = Vector((0.6 * cos(a), 0.6 * sin(a), 0.014))
        parts.append(rod("tripod_leg_%d" % k, g, g + (apex - g) * 1.09, 0.024, 0.018, M["wood_v"], 8))
    parts.append(ring("tripod_lashing", (0, 0, 1.03), (0, 0, 1), 0.03, 0.011, M["rope"], 16, 8))
    parts.append(lathe("cook_pot", [(0, 0.40), (0.06, 0.40), (0.11, 0.44), (0.125, 0.52), (0.115, 0.60), (0.122, 0.615), (0.108, 0.62),
                                    (0.10, 0.60), (0.11, 0.52), (0.096, 0.45), (0.055, 0.414), (0, 0.414)], M["iron"], 24))
    path = [(0.118 * cos(pi * i / 16), 0, 0.59 + 0.11 * sin(pi * i / 16)) for i in range(17)]
    parts.append(sweep("pot_bail", path, [(0.005 * cos(2 * pi * k / 6), 0.005 * sin(2 * pi * k / 6)) for k in range(6)], M["iron"], normal=(0, 1, 0)))
    parts.append(rod("pot_chain", (0, 0, 0.69), (0, 0, 1.035), 0.006, 0.006, M["iron"], 6))
    return finalize("campfire_ring", parts, bevel=0.0)

def degrees_(rad): return rad * 180.0 / pi

def split_log(name, x0, z0, L, r, rot, cut, M, y0=0.0, n=14):
    poly = [(r * cos(2 * pi * k / n), r * sin(2 * pi * k / n)) for k in range(n)]
    chord = None
    if cut is not None:
        phi, c = cut; nx, ny = cos(phi), sin(phi); out = []
        for i in range(n):
            p = poly[i]; q = poly[(i + 1) % n]
            dp = p[0] * nx + p[1] * ny - c; dq = q[0] * nx + q[1] * ny - c
            if dp <= 0: out.append(p)
            if (dp < 0) != (dq < 0) and abs(dp - dq) > 1e-12:
                t = dp / (dp - dq); out.append((p[0] + t * (q[0] - p[0]), p[1] + t * (q[1] - p[1])))
        poly2 = []
        for p in out:
            if not poly2 or abs(p[0] - poly2[-1][0]) + abs(p[1] - poly2[-1][1]) > 3e-3: poly2.append(p)
        if len(poly2) > 2 and abs(poly2[0][0] - poly2[-1][0]) + abs(poly2[0][1] - poly2[-1][1]) < 3e-3: poly2.pop()
        poly = poly2; chord = (nx, ny, c)
    cr, sr = cos(rot), sin(rot)
    bm = bmesh.new(); F, B = [], []
    for (px, py) in poly:
        qx, qz = px * cr - py * sr, px * sr + py * cr
        F.append(bm.verts.new((x0 + qx, y0 - L / 2, z0 + qz))); B.append(bm.verts.new((x0 + qx, y0 + L / 2, z0 + qz)))
    f = bm.faces.new(F[::-1]); f.material_index = 1
    f = bm.faces.new(B); f.material_index = 1
    m = len(poly)
    for i in range(m):
        j = (i + 1) % m; f = bm.faces.new([F[i], F[j], B[j], B[i]])
        if chord:
            on = lambda p: abs(p[0] * chord[0] + p[1] * chord[1] - chord[2]) < 1e-4
            f.material_index = 1 if (on(poly[i]) and on(poly[j])) else 0
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    me.materials.append(M["bark"]); me.materials.append(M["split"])
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob); ob["bevel"] = False
    return ob

def build_firewood(M):
    parts = []; rows = [7, 6, 5, 4]; dx = 0.205; dz = 0.152
    for i, n in enumerate(rows):
        for j in range(n):
            r = 0.09 * random.uniform(0.9, 1.06)
            x = (j - (n - 1) / 2) * dx + random.uniform(-0.01, 0.01)
            z = 0.09 + i * dz
            L = random.uniform(0.50, 0.58); y = random.uniform(-0.03, 0.03)
            cut = None if random.random() < 0.3 else (random.uniform(0, 2 * pi), r * random.uniform(-0.05, 0.4))
            if i == 0 and cut is not None: cut = (pi / 2 + random.uniform(-0.6, 0.6), cut[1])   # bottom row: split face up, bark rests on ground
            parts.append(split_log("log_%d_%d" % (i, j), x, z, L, r, 0.0 if i == 0 else random.uniform(0, 2 * pi), cut, M, y))
    return finalize("firewood_stack", parts, bevel=0.0, uv_angle=50.0)

def build_rope(M):
    rt = 0.018; path = []
    T1 = 4.5; N1 = int(64 * T1)
    for i in range(N1 + 1):
        t = i / N1; a = 2 * pi * T1 * t; r = 0.08 + (0.255 - 0.08) * t
        path.append((r * cos(a), r * sin(a), rt))
    a0 = 2 * pi * T1; T2 = 1.6; N2 = int(64 * T2)
    for i in range(1, N2 + 1):
        t = i / N2; a = a0 + 2 * pi * T2 * t; r = 0.255 - (0.255 - 0.19) * t
        ramp = min(1.0, t / 0.22); z = rt + 0.0335 * (0.5 - 0.5 * cos(pi * ramp))
        path.append((r * cos(a), r * sin(a), z))
    P = 8; prof = [(rt * cos(2 * pi * k / P), rt * sin(2 * pi * k / P)) for k in range(P)]
    ob = sweep("rope_coil", path, prof, M["rope"])
    # explicit strip UVs (smart_project overlapped stacked coils): u = arc length, v = around the rope, cut into chunks
    me = ob.data; uvl = me.uv_layers.new(name="UVMap").data
    s = [0.0]
    for i in range(1, len(path)): s.append(s[-1] + (Vector(path[i]) - Vector(path[i - 1])).length)
    NR = len(path); C = 40; circ = 2 * pi * rt
    for poly in me.polygons:
        idx = [me.loops[li].vertex_index for li in poly.loop_indices]
        if any(k >= NR * P for k in idx) or len(set(k // P for k in idx)) != 2:
            for li in poly.loop_indices:   # caps: planar projection, placed apart (pack separates islands)
                co = me.vertices[me.loops[li].vertex_index].co; uvl[li].uv = (5.0 + co.x * 2, 5.0 + co.y * 2)
            continue
        rows = sorted(set(k // P for k in idx)); ch = rows[0] // C; cols = set(k % P for k in idx)
        wrap = (0 in cols and (P - 1) in cols)
        for li in poly.loop_indices:
            k = me.loops[li].vertex_index; i, j = k // P, k % P
            if wrap and j == 0: j = P
            uvl[li].uv = (s[i] - s[ch * C] + ch * 0.0, j / P * circ + ch * (circ + 0.05))
    return finalize_keep_uv("coiled_rope", ob)

def finalize_keep_uv(name, ob, smooth=35.0):
    ob.name = name; ob.data.name = name
    bm = bmesh.new(); bm.from_mesh(ob.data); clean_bmesh(bm)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.to_mesh(ob.data); bm.free()
    select_only([ob]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True, margin=0.006)
    bpy.ops.object.mode_set(mode='OBJECT')
    uv = ob.data.uv_layers[0].data
    us = [d.uv.x for d in uv]; vs = [d.uv.y for d in uv]; lo = min(min(us), min(vs)); span = max(max(us) - min(us), max(vs) - min(vs))
    mu, mv = min(us), min(vs); k = 0.996 / span
    print("ROPE_UV_RANGE", min(us), max(us), min(vs), max(vs))
    for d in uv: d.uv = (0.002 + (d.uv.x - mu) * k, 0.002 + (d.uv.y - mv) * k)   # uniform affine fit into 0..1 (keeps 0 overlap)
    bpy.ops.object.shade_smooth_by_angle(angle=radians(smooth))
    if "bevel" in ob: del ob["bevel"]
    return ob

def build_chest(M):
    W, D, Hb = 0.95, 0.55, 0.44; parts = []
    parts.append(box("chest_body", (0, 0, Hb / 2), (W, D, Hb), M["chest"]))
    R = 0.35; zc = Hb + 0.04 + 0.14 - R; th0 = math.acos(0.28 / R)
    arc = [(R * cos(th0 + (pi - 2 * th0) * k / 14), zc + R * sin(th0 + (pi - 2 * th0) * k / 14)) for k in range(15)]
    prof = [(0.28, Hb - 0.012)] + arc + [(-0.28, Hb - 0.012)]
    parts.append(sweep("chest_lid", [(-W / 2 - 0.006, 0, 0), (W / 2 + 0.006, 0, 0)], prof, M["chest"]))
    for i, x in enumerate((-0.30, 0.30)):
        pth = [(x, 0.2775, 0.03), (x, 0.2775, Hb - 0.03), (x, 0.2825, Hb - 0.006), (x, 0.2825, Hb + 0.035)]
        Rs = R + 0.0025
        pth += [(x, Rs * cos(th0 + (pi - 2 * th0) * k / 14), zc + Rs * sin(th0 + (pi - 2 * th0) * k / 14)) for k in range(15)]
        pth += [(x, -0.2825, Hb + 0.035), (x, -0.2825, Hb - 0.006), (x, -0.2775, Hb - 0.03), (x, -0.2775, 0.03)]
        pth = [(p[0], p[1], p[2]) for p in pth]
        parts.append(sweep("strap_%d" % i, pth, [(-0.024, -0.003), (0.024, -0.003), (0.024, 0.004), (-0.024, 0.004)], M["iron"], normal=(1, 0, 0)))
    for sx in (-1, 1):
        for sy in (-1, 1):
            for zc2 in (0.055, Hb - 0.055):
                parts.append(box("bracket_fb_%d_%d_%d" % (sx > 0, sy > 0, zc2 > 0.2), (sx * (W / 2 - 0.035), sy * (D / 2 + 0.002), zc2), (0.075, 0.008, 0.10), M["iron"], bevel=False))
                parts.append(box("bracket_sd_%d_%d_%d" % (sx > 0, sy > 0, zc2 > 0.2), (sx * (W / 2 + 0.002), sy * (D / 2 - 0.035), zc2), (0.008, 0.075, 0.10), M["iron"], bevel=False))
    parts.append(box("lock_plate", (0, -(D / 2 + 0.003), Hb - 0.065), (0.10, 0.010, 0.12), M["iron"], bevel=False))
    parts.append(box("hasp", (0, -(0.28 + 0.004), Hb + 0.005), (0.036, 0.010, 0.075), M["iron"], bevel=False))
    for sx in (-1, 1):
        parts.append(ring("side_handle_%d" % (sx > 0), (sx * (W / 2 + 0.004), 0, 0.30), (1, 0, 0), 0.055, 0.009, M["iron"], 24, 8))
    return finalize("travel_chest", parts, bevel=0.005)

def build_milestone(M):
    parts = []
    pts = [(-0.20, 0.10), (0.20, 0.10), (0.20, 0.75)] + [(0.20 * cos(pi * k / 12), 0.75 + 0.20 * sin(pi * k / 12)) for k in range(1, 12)] + [(-0.20, 0.75)]
    body = prism("mile_body", pts, 0.22, M["mile_stone"], Matrix.Rotation(radians(90), 4, 'X'), bevel=False)
    bv = body.modifiers.new("Bevel", 'BEVEL'); bv.width = 0.012; bv.segments = 2; bv.limit_method = 'ANGLE'; bv.angle_limit = radians(40)
    cut = bpy.data.objects.new("notch_cutter", bpy.data.meshes.new("notch_cutter")); bpy.context.scene.collection.objects.link(cut)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(0.26, 0.06, 0.036), verts=bm.verts[:]); bmesh.ops.translate(bm, vec=(0, -0.11, 0.63), verts=bm.verts[:])
    bm.to_mesh(cut.data); bm.free(); cut.hide_render = True; cut.hide_viewport = True
    # Blender 5.x: the Exact boolean carries the cutter's material slot across; give it the stone so no slot is empty
    cut.data.materials.append(M["mile_stone"])
    bo = body.modifiers.new("Notch", 'BOOLEAN'); bo.operation = 'DIFFERENCE'; bo.solver = 'EXACT'; bo.object = cut
    parts.append(body)
    parts.append(box("mile_plinth", (0, 0, 0.06), (0.50, 0.32, 0.12), M["mile_stone"]))
    ob = finalize("road_milestone", parts, bevel=0.01)
    bpy.data.objects.remove(cut, do_unlink=True)
    return ob

PIECES = [("road_signpost", build_signpost, 0.82), ("wooden_cartwheel", build_cartwheel, 0.75), ("hitching_post", build_hitching, 0.85),
          ("stone_well", build_well, 0.85), ("campfire_ring", build_campfire, 0.85), ("firewood_stack", build_firewood, 0.88),
          ("wooden_bucket", build_bucket, 0.72), ("coiled_rope", build_rope, 0.92), ("travel_chest", build_chest, 0.72),
          ("road_milestone", build_milestone, 0.9)]
GRID = {"road_signpost": (-6.4, 1.8), "stone_well": (-3.2, 1.8), "hitching_post": (0.0, 1.8), "wooden_cartwheel": (3.2, 1.8), "firewood_stack": (6.4, 1.8),
        "campfire_ring": (-6.4, -1.8), "travel_chest": (-3.2, -1.8), "wooden_bucket": (0.0, -1.8), "coiled_rope": (3.2, -1.8), "road_milestone": (6.4, -1.8)}

def inst(src, coll, loc, rz=0.0, name=None):
    o = bpy.data.objects.new(name or src.name + "_inst", src.data); coll.objects.link(o)
    o.location = loc; o.rotation_euler = (0, 0, radians(rz)); return o

def main():
    sc = reset(); M = build_materials()
    kit = bpy.data.collections.new("Kit_Pieces_AtOrigin"); sc.collection.children.link(kit)
    P = {}; shifts = {}
    for nm, fn, _ in PIECES:
        ob = fn(M); shifts[nm] = ground_z(ob); move_to(ob, kit); P[nm] = ob
    report = {"kit": KIT, "blender": bpy.app.version_string, "ground_shift_m": shifts, "pieces": {n: mesh_checks(o) for n, o in P.items()}}
    bad = {n: {k: c[k] for k in ("degenerate_tris_lt_1e-9", "sliver_tris_lt_1e-6", "nonmanifold_edges", "inward_shells", "uv_overlap_cells") if c[k]} for n, c in report["pieces"].items()}
    bad = {n: v for n, v in bad.items() if v or not report["pieces"][n]["uv_in_0_1"]}
    report["build_qc_failures"] = bad
    for n, c in report["pieces"].items():
        print("PIECE %-18s tris=%5d dims=%s deg=%d sliv=%d nonman=%d inward=%d uv01=%s ovl=%d cov=%.1f" % (n, c["tris"], c["dims_m"], c["degenerate_tris_lt_1e-9"], c["sliver_tris_lt_1e-6"], c["nonmanifold_edges"], c["inward_shells"], c["uv_in_0_1"], c["uv_overlap_cells"], c["uv_coverage_pct"]))
    grid = bpy.data.collections.new("Layout_Showcase_Grid"); sc.collection.children.link(grid)
    G = {n: inst(P[n], grid, (x, y, 0), 0, "showcase_" + n) for n, (x, y) in GRID.items()}
    scl = bpy.data.collections.new("Layout_Scale"); sc.collection.children.link(scl)
    for n, (x, y) in GRID.items(): inst(P[n], scl, (x, y, 0), 0, "S_" + n)
    scale_figure(M, "Fig_Scale", (-8.6, 0.0, 0), scl)
    c1 = bpy.data.collections.new("Layout_Close_Hero"); sc.collection.children.link(c1)
    inst(P["stone_well"], c1, (0, 0.3, 0), 0, "C1_well"); inst(P["campfire_ring"], c1, (1.95, -0.75, 0), 0, "C1_fire")
    inst(P["travel_chest"], c1, (-1.55, -0.85, 0), 20, "C1_chest")
    c2 = bpy.data.collections.new("Layout_Close_Props"); sc.collection.children.link(c2)
    inst(P["firewood_stack"], c2, (0.0, 0.95, 0), 0, "C2_wood"); inst(P["wooden_bucket"], c2, (-0.55, -0.15, 0), 0, "C2_bucket")
    inst(P["coiled_rope"], c2, (0.15, -0.35, 0), 0, "C2_rope"); inst(P["road_milestone"], c2, (1.35, -0.45, 0), -20, "C2_mile")
    setup_world_and_lights(sc, M); setup_render(sc, 0.0); sc.cycles.samples = SAMPLES
    kit.hide_render = True
    os.makedirs(REN, exist_ok=True); os.makedirs(EXP, exist_ok=True)
    cam_g = setup_camera("Cam_Grid", world_points(list(grid.objects)), 34, 16, 1.06)
    cam_s = setup_camera("Cam_Scale", world_points(list(scl.objects)), 16, 22, 1.05)
    cam_c1 = setup_camera("Cam_Close_Hero", world_points(list(c1.objects)), 27, 32, 1.06)
    cam_c2 = setup_camera("Cam_Close_Props", world_points(list(c2.objects)), 30, 28, 1.08)
    allc = [kit, grid, scl, c1, c2]
    for c in allc: c.hide_render = c is not grid
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + ".blend"))
    if DO_RENDER:
        sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
        render_to(sc, cam_g, "preview-showcase-grid.png", [grid], allc)
        render_to(sc, cam_s, "preview-scale-figure.png", [scl], allc)
        sc.render.resolution_x, sc.render.resolution_y = 1600, 900
        render_to(sc, cam_c1, "preview-closeup-well-campfire-chest.png", [c1], allc)
        render_to(sc, cam_c2, "preview-closeup-small-props.png", [c2], allc)
    files = []
    if DO_EXPORT:
        kit.hide_render = False; report["bake"] = {}
        for nm, _, rough in PIECES:
            report["bake"][nm] = bake_piece(sc, P[nm], nm)
            mat = P[nm].data.materials[0]; mat.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = rough
            report["bake"][nm]["roughness"] = rough
        for nm, _, _ in PIECES: files += export_sel([P[nm]], os.path.join(EXP, nm.replace("_", "-")))
        files += export_sel(list(G.values()), os.path.join(EXP, KIT + "-showcase"))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + "-baked-export.blend"), copy=True)
    report["files"] = files
    with open(os.path.join(ROOT, "build_report.json"), "w") as f: json.dump(report, f, indent=2)
    print("DONE_REPORT")

main()
