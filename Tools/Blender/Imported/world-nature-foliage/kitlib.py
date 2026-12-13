"""kitlib.py (local self-contained copy for world-nature-foliage; bake_piece takes stem= for <stem>_color/_normal names) - shared helpers for Ravenhold Section A Blender kits (Blender 4.2.5 LTS, headless).
Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-12). 1 unit = 1 m, Z up (exported Y-up)."""
import bpy, bmesh, os, sys, json, math, random
from math import radians, pi, cos, sin
from mathutils import Vector, Euler, Matrix

AREA_EPS = 1e-6
random.seed(11)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0
    sc.render.threads_mode = 'FIXED'; sc.render.threads = 4
    return sc

# ---------------- materials (procedural for renders; baked for export)
def sock(ss, ident):
    for s in ss:
        if s.identifier == ident: return s
    raise KeyError(ident)

def mix(nt, fac, a, b, blend='MIX'):
    m = nt.nodes.new("ShaderNodeMix"); m.data_type = 'RGBA'; m.blend_type = blend
    if isinstance(fac, (int, float)): sock(m.inputs, "Factor_Float").default_value = fac
    else: nt.links.new(fac, sock(m.inputs, "Factor_Float"))
    for s, v in (("A_Color", a), ("B_Color", b)):
        if isinstance(v, tuple): sock(m.inputs, s).default_value = (v + (1,)) if len(v) == 3 else v
        else: nt.links.new(v, sock(m.inputs, s))
    return sock(m.outputs, "Result_Color")

def maprange(nt, val, a, b, c=0.0, d=1.0):
    n = nt.nodes.new("ShaderNodeMapRange"); n.clamp = True
    nt.links.new(val, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b
    n.inputs[3].default_value = c; n.inputs[4].default_value = d
    return n.outputs[0]

def new_mat(name):
    m = bpy.data.materials.new(name); m.use_nodes = True
    return m, m.node_tree, m.node_tree.nodes["Principled BSDF"]

def gray3(nt, val):
    g = nt.nodes.new("ShaderNodeCombineColor")
    for i in range(3): nt.links.new(val, g.inputs[i])
    return g.outputs[0]

def add_ao_moss(nt, col, moss=0.6, moss_col=(0.05, 0.07, 0.03), ao_min=0.55):
    tc = nt.nodes.new("ShaderNodeTexCoord"); geo = nt.nodes.new("ShaderNodeNewGeometry")
    edge = maprange(nt, geo.outputs["Pointiness"], 0.52, 0.62, 0.0, 0.3)
    col = mix(nt, edge, col, (0.24, 0.24, 0.25))
    if moss > 0:
        sepn = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(geo.outputs["Normal"], sepn.inputs[0])
        up = maprange(nt, sepn.outputs["Z"], 0.55, 1.0, 0.0, 1.0)
        nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 2.4; nz.inputs["Detail"].default_value = 6
        nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
        patch = maprange(nt, nz.outputs["Fac"], 0.45, 0.62, 0.0, moss)
        mm = nt.nodes.new("ShaderNodeMath"); mm.operation = 'MULTIPLY'
        nt.links.new(up, mm.inputs[0]); nt.links.new(patch, mm.inputs[1])
        col = mix(nt, mm.outputs[0], col, moss_col)
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion"); ao.only_local = True; ao.samples = 8
    ao.inputs["Distance"].default_value = 0.4
    col = mix(nt, 1.0, col, gray3(nt, maprange(nt, ao.outputs["AO"], 0, 1, ao_min, 1.0)), 'MULTIPLY')
    return col

def pattern_mat(name, c1, c2, mortar, bw, rh, rough=0.9, distort=0.06, moss=0.6, bump=0.5,
                mortar_size=0.03, noise_scale=1.6, moss_col=(0.05, 0.07, 0.03)):
    """Irregular block/slate pattern on the 'BoxUV' layer (world-scaled), noise-distorted for a hand-laid look."""
    m, nt, bsdf = new_mat(name)
    uv = nt.nodes.new("ShaderNodeUVMap"); uv.uv_map = "BoxUV"
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 3.0; nz.inputs["Detail"].default_value = 3
    nt.links.new(uv.outputs[0], nz.inputs["Vector"])
    off = nt.nodes.new("ShaderNodeVectorMath"); off.operation = 'MULTIPLY_ADD'
    nt.links.new(nz.outputs["Color"], off.inputs[0]); off.inputs[1].default_value = (distort, distort, distort)
    nt.links.new(uv.outputs[0], off.inputs[2])
    br = nt.nodes.new("ShaderNodeTexBrick"); nt.links.new(off.outputs[0], br.inputs["Vector"])
    br.inputs["Color1"].default_value = c1 + (1,); br.inputs["Color2"].default_value = c2 + (1,)
    br.inputs["Mortar"].default_value = mortar + (1,); br.inputs["Scale"].default_value = 1.0
    br.inputs["Mortar Size"].default_value = mortar_size; br.inputs["Mortar Smooth"].default_value = 0.4
    br.inputs["Brick Width"].default_value = bw; br.inputs["Row Height"].default_value = rh
    tc = nt.nodes.new("ShaderNodeTexCoord")
    n2 = nt.nodes.new("ShaderNodeTexNoise"); n2.inputs["Scale"].default_value = noise_scale; n2.inputs["Detail"].default_value = 6
    nt.links.new(tc.outputs["Object"], n2.inputs["Vector"])
    col = mix(nt, 1.0, br.outputs["Color"], gray3(nt, maprange(nt, n2.outputs["Fac"], 0.3, 0.7, 0.75, 1.2)), 'MULTIPLY')
    col = add_ao_moss(nt, col, moss, moss_col)
    nt.links.new(col, bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rough
    b = nt.nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = bump; b.inputs["Distance"].default_value = 0.03
    nt.links.new(maprange(nt, br.outputs["Fac"], 0, 1, 1, 0), b.inputs["Height"])
    nt.links.new(b.outputs["Normal"], bsdf.inputs["Normal"])
    return m

def noise_mat(name, ca, cb, rough=0.9, scale=2.0, metal=0.0, bump=0.3, moss=0.0, wave=None, ao_min=0.6):
    m, nt, bsdf = new_mat(name)
    tc = nt.nodes.new("ShaderNodeTexCoord")
    if wave:
        w = nt.nodes.new("ShaderNodeTexWave"); w.wave_type = 'BANDS'; w.bands_direction = wave
        w.inputs["Scale"].default_value = scale; w.inputs["Distortion"].default_value = 5.0; w.inputs["Detail"].default_value = 3
        nt.links.new(tc.outputs["Object"], w.inputs["Vector"]); fac = w.outputs["Fac"]
    else:
        n = nt.nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = 7
        nt.links.new(tc.outputs["Object"], n.inputs["Vector"]); fac = n.outputs["Fac"]
    col = mix(nt, maprange(nt, fac, 0.3, 0.7), ca, cb)
    col = add_ao_moss(nt, col, moss, ao_min=ao_min)
    nt.links.new(col, bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rough; bsdf.inputs["Metallic"].default_value = metal
    if bump:
        b = nt.nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = bump; b.inputs["Distance"].default_value = 0.02
        nt.links.new(fac, b.inputs["Height"]); nt.links.new(b.outputs["Normal"], bsdf.inputs["Normal"])
    return m

def flat_mat(name, color, rough=0.8, metal=0.0):
    m, nt, bsdf = new_mat(name)
    bsdf.inputs["Base Color"].default_value = color + (1,)
    bsdf.inputs["Roughness"].default_value = rough; bsdf.inputs["Metallic"].default_value = metal
    return m

ROOF_MATS = {"M_Roof_Slate"}

def build_materials():
    M = {}
    M["stone"] = pattern_mat("M_Stone_DarkSlate", (0.050, 0.054, 0.058), (0.085, 0.088, 0.092), (0.020, 0.021, 0.020), 0.62, 0.32, distort=0.07, bump=0.6)
    M["cope"] = pattern_mat("M_Stone_Dressed", (0.080, 0.085, 0.092), (0.115, 0.120, 0.128), (0.030, 0.031, 0.032), 0.9, 0.45, rough=0.85, distort=0.03, moss=0.4)
    M["rubble"] = pattern_mat("M_Stone_Rubble", (0.075, 0.072, 0.066), (0.120, 0.114, 0.104), (0.030, 0.028, 0.025), 0.42, 0.22, distort=0.09, bump=0.7, mortar_size=0.04)
    M["roof"] = pattern_mat("M_Roof_Slate", (0.030, 0.034, 0.040), (0.050, 0.055, 0.062), (0.012, 0.013, 0.015), 0.34, 0.24, rough=0.8, distort=0.02, moss=0.25, bump=0.7, mortar_size=0.04)
    M["rock"] = noise_mat("M_Rock_Slate", (0.032, 0.034, 0.037), (0.080, 0.082, 0.084), 0.92, 1.8, bump=0.5, moss=0.85)
    M["earth"] = noise_mat("M_Moor_Ground", (0.040, 0.034, 0.020), (0.055, 0.070, 0.025), 0.95, 1.2, bump=0.4)
    M["path"] = noise_mat("M_Earth_Path", (0.045, 0.036, 0.026), (0.075, 0.064, 0.050), 0.95, 2.5, bump=0.3)
    M["timber"] = noise_mat("M_Timber_Weathered", (0.050, 0.036, 0.024), (0.095, 0.072, 0.050), 0.82, 3.0, bump=0.3, wave='X')
    M["oak"] = noise_mat("M_Oak_Dark", (0.040, 0.026, 0.016), (0.075, 0.050, 0.032), 0.7, 4.0, bump=0.25, wave='X')
    M["bark"] = noise_mat("M_Thorn_Bark", (0.035, 0.026, 0.018), (0.065, 0.052, 0.040), 0.9, 6.0, bump=0.5, wave='Z')
    M["leaf"] = noise_mat("M_Thorn_Foliage", (0.040, 0.055, 0.018), (0.090, 0.105, 0.035), 0.9, 6.0, bump=0.6)
    M["iron"] = noise_mat("M_Iron_Dark", (0.035, 0.035, 0.038), (0.060, 0.058, 0.056), 0.6, 8.0, bump=0.15)
    M["void"] = flat_mat("M_Void", (0.010, 0.010, 0.011), 0.95)
    M["cloth"] = noise_mat("M_Banner_Black", (0.008, 0.008, 0.009), (0.016, 0.016, 0.018), 0.92, 30.0, bump=0.1)
    M["silver"] = flat_mat("M_Silver_Device", (0.55, 0.56, 0.58), 0.45)
    M["raven"] = noise_mat("M_Raven_Feather", (0.012, 0.013, 0.016), (0.030, 0.034, 0.042), 0.55, 18.0, bump=0.2, wave='X')
    M["beak"] = flat_mat("M_Raven_Beak", (0.030, 0.030, 0.030), 0.5)
    M["wool"] = noise_mat("M_Wool", (0.36, 0.33, 0.27), (0.50, 0.47, 0.40), 0.98, 12.0, bump=0.6)
    M["peat"] = pattern_mat("M_Peat", (0.045, 0.026, 0.014), (0.070, 0.042, 0.022), (0.020, 0.012, 0.007), 0.32, 0.14, rough=0.98, distort=0.04, moss=0.2, bump=0.7)
    M["rust"] = noise_mat("M_Accent_RustOchre", (0.20, 0.075, 0.025), (0.32, 0.16, 0.05), 0.75, 10.0, bump=0.2)
    M["rope"] = noise_mat("M_Rope", (0.16, 0.12, 0.07), (0.24, 0.19, 0.11), 0.95, 25.0, bump=0.4, wave='Z')
    M["pewter"] = noise_mat("M_Pewter", (0.20, 0.20, 0.21), (0.32, 0.32, 0.33), 0.45, 6.0, bump=0.05)
    M["wax"] = flat_mat("M_Candle_Wax", (0.62, 0.55, 0.40), 0.6)
    M["figure"] = flat_mat("M_ScaleFigure", (0.030, 0.030, 0.033), 0.7)
    M["floor"] = flat_mat("M_Backdrop_MidGrey", (0.20, 0.20, 0.20), 1.0)
    return M

# ---------------- geometry
def link(ob, coll=None):
    (coll or bpy.context.scene.collection).objects.link(ob); return ob

def mesh_obj(name, verts, faces, mat, bevel=0.0, coll=None, loc=None, rot=None):
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.to_mesh(me); bm.free()
    ob = link(bpy.data.objects.new(name, me), coll); ob.data.materials.append(mat)
    if bevel:
        b = ob.modifiers.new("Bevel", 'BEVEL'); b.width = bevel; b.segments = 1
        b.limit_method = 'ANGLE'; b.angle_limit = radians(35)
    if loc: ob.location = loc
    if rot: ob.rotation_euler = rot
    return ob

def frustum(name, b, t, z0, z1, mat, bevel=0.0, **k):
    v = [(b[0], b[2], z0), (b[1], b[2], z0), (b[1], b[3], z0), (b[0], b[3], z0),
         (t[0], t[2], z1), (t[1], t[2], z1), (t[1], t[3], z1), (t[0], t[3], z1)]
    f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    return mesh_obj(name, v, f, mat, bevel, **k)

def box(name, x0, x1, y0, y1, z0, z1, mat, bevel=0.0, **k):
    r = (x0, x1, y0, y1); return frustum(name, r, r, z0, z1, mat, bevel, **k)

def cbox(name, sx, sy, sz, mat, loc=(0, 0, 0), rot=None, bevel=0.0, coll=None):
    """Box of size sx,sy,sz centred at loc (rotation about its centre)."""
    ob = box(name, -sx / 2, sx / 2, -sy / 2, sy / 2, -sz / 2, sz / 2, mat, bevel, coll=coll)
    ob.location = loc
    if rot: ob.rotation_euler = rot
    return ob

def prism(name, profile, a0, a1, mat, axis='Y', bevel=0.0, **k):
    n = len(profile)
    if axis == 'Y': v = [(p[0], a0, p[1]) for p in profile] + [(p[0], a1, p[1]) for p in profile]
    else: v = [(a0, p[0], p[1]) for p in profile] + [(a1, p[0], p[1]) for p in profile]
    f = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    return mesh_obj(name, v, f, mat, bevel, **k)

def lathe(name, prof, mat, segs=16, loc=(0, 0, 0), rot=None, bevel=0.0, phase=0.0, sx=1.0, sy=1.0, coll=None):
    verts, faces, rings = [], [], []
    for (r, z) in prof:
        if r < 1e-6: rings.append([len(verts)]); verts.append((0, 0, z))
        else:
            ring = []
            for k in range(segs):
                a = 2 * pi * k / segs + phase; ring.append(len(verts)); verts.append((r * cos(a) * sx, r * sin(a) * sy, z))
            rings.append(ring)
    for i in range(len(rings) - 1):
        A, B = rings[i], rings[i + 1]
        if len(A) == 1 and len(B) == 1: continue
        for k in range(segs):
            j = (k + 1) % segs
            if len(A) == 1: faces.append((A[0], B[j], B[k]))
            elif len(B) == 1: faces.append((A[k], A[j], B[0]))
            else: faces.append((A[k], A[j], B[j], B[k]))
    if len(rings[0]) > 1: faces.append(tuple(reversed(rings[0])))
    if len(rings[-1]) > 1: faces.append(tuple(rings[-1]))
    ob = mesh_obj(name, verts, faces, mat, bevel, coll=coll)
    ob.location = loc
    if rot: ob.rotation_euler = rot
    return ob

def tube(name, pts, radii, mat, segs=8, coll=None):
    """Tube along a 3D polyline with per-point radii (closed ends)."""
    pts = [Vector(p) for p in pts]; verts = []; faces = []
    prev_n = None
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        n = prev_n if prev_n is not None else (Vector((0, 0, 1)).cross(t) if abs(t.z) < 0.95 else Vector((1, 0, 0)).cross(t))
        n = (n - t * n.dot(t)).normalized(); b = t.cross(n); prev_n = n
        for k in range(segs):
            a = 2 * pi * k / segs; verts.append(tuple(p + (n * cos(a) + b * sin(a)) * radii[i]))
    m = len(pts)
    for i in range(m - 1):
        for k in range(segs):
            j = (k + 1) % segs; faces.append((i * segs + k, i * segs + j, (i + 1) * segs + j, (i + 1) * segs + k))
    faces.append(tuple(reversed(range(segs)))); faces.append(tuple(range((m - 1) * segs, m * segs)))
    return mesh_obj(name, verts, faces, mat, 0, coll=coll)

def blob(name, c, s, mat, jitter=0.15, subdiv=1, rot=(0, 0, 0), zmin=None, coll=None):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    R = Euler(rot).to_matrix()
    for v in bm.verts:
        p = v.co * (1.0 + random.uniform(-jitter, jitter)); p = Vector((p.x * s[0], p.y * s[1], p.z * s[2]))
        p = R @ p + Vector(c)
        if zmin is not None: p.z = max(zmin, p.z)
        v.co = p
    bm.to_mesh(me); bm.free()
    ob = link(bpy.data.objects.new(name, me), coll); ob.data.materials.append(mat)
    return ob

BIRD_R = [(0.00, 0.95), (0.07, 0.90), (0.08, 0.80), (0.15, 0.72), (0.35, 0.92), (0.56, 1.00), (0.50, 0.85),
          (0.58, 0.81), (0.47, 0.70), (0.55, 0.63), (0.42, 0.56), (0.47, 0.48), (0.30, 0.46), (0.14, 0.40),
          (0.12, 0.22), (0.22, 0.04), (0.07, 0.10), (0.00, 0.02)]

def bird_outline():
    left = [(-x, y) for (x, y) in reversed(BIRD_R[1:-1])]
    pts = BIRD_R + left
    # small beak on the left side of the head
    i = pts.index((-0.07, 0.90)); pts.insert(i + 1, (-0.13, 0.86)); pts.insert(i + 2, (-0.08, 0.84))
    return pts

def bird_plate(name, cx, cz, h, y0, t, mat, coll=None):
    """Plain heraldic bird silhouette (no letters), facing -Y when t<0: plate from y0 to y0+t."""
    pts = [(cx + x * h, cz + (y - 0.5) * h) for (x, y) in bird_outline()]
    pts = list(reversed(pts))  # CCW in XZ
    return prism(name, pts, y0, y0 + t, mat, 'Y', 0, coll=coll)

# ---------------- finalize
def select_only(objs, active=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = active or objs[0]

def surface_uv(me):
    """BoxUV (shader-only, world scaled): walls -> (horizontal tangent, z); roofs -> (eave tangent, slant); flats -> (x,y)."""
    bm = bmesh.new(); bm.from_mesh(me)
    lay = bm.loops.layers.uv.get("BoxUV") or bm.loops.layers.uv.new("BoxUV")
    mats = [m.name.split("_bake")[0] if m else "" for m in me.materials]
    for f in bm.faces:
        n = f.normal; roof = mats[f.material_index] in ROOF_MATS if f.material_index < len(mats) else False
        if abs(n.z) > 0.985 or (not roof and abs(n.z) > 0.72):
            for l in f.loops: l[lay].uv = (l.vert.co.x, l.vert.co.y)
            continue
        t = Vector((0, 0, 1)).cross(n).normalized()
        st = max(0.2, math.sqrt(max(0.0, 1 - n.z * n.z)))
        for l in f.loops:
            p = l.vert.co
            l[lay].uv = (p.dot(t), p.z / st if roof else p.z)
    bm.to_mesh(me); bm.free()

def finalize(name, parts, cutters=(), transfer=True, smooth_angle=38.0):
    if cutters:
        cc = bpy.data.collections.new(name + "_cut"); bpy.context.scene.collection.children.link(cc)
        for c in cutters:
            for col in c.users_collection: col.objects.unlink(c)
            cc.objects.link(c)
        for tgt in [p for p in parts if p.get("cut")]:
            b = tgt.modifiers.new("Cut", 'BOOLEAN'); b.operation = 'DIFFERENCE'
            b.operand_type = 'COLLECTION'; b.collection = cc; b.solver = 'EXACT'
            try: b.material_mode = 'TRANSFER' if transfer else 'INDEX'
            except Exception: pass
    select_only(parts); bpy.ops.object.convert(target='MESH')
    select_only(parts); bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = name; ob.data.name = name
    select_only([ob]); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for c in cutters: bpy.data.objects.remove(c, do_unlink=True)
    if cutters: bpy.data.collections.remove(cc)
    # cleanup: collapse degenerate geometry, triangulate, drop any remaining near-zero-area tris
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.dissolve_degenerate(bm, dist=1e-4, edges=bm.edges[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')
    bad = [f for f in bm.faces if f.calc_area() < AREA_EPS]
    if bad: bmesh.ops.delete(bm, geom=bad, context='FACES_ONLY')
    loose = [v for v in bm.verts if not v.link_faces]
    if loose: bmesh.ops.delete(bm, geom=loose, context='VERTS')
    for f in bm.faces: f.smooth = True
    for e in bm.edges:
        if len(e.link_faces) != 2: e.smooth = False
        else:
            e.smooth = e.calc_face_angle(pi) < radians(smooth_angle)
    bm.to_mesh(ob.data); bm.free()
    ob.data.uv_layers.new(name="UVMap")
    select_only([ob]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=radians(60), island_margin=0.012, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    surface_uv(ob.data)
    ob.data.uv_layers["UVMap"].active = True; ob.data.uv_layers["UVMap"].active_render = True
    return ob

def tris(ob): return sum(len(p.vertices) - 2 for p in ob.data.polygons)

def degenerate_count(ob):
    me = ob.data; me.calc_loop_triangles()
    return sum(1 for t in me.loop_triangles if t.area < AREA_EPS)

# ---------------- scene: scale figure, layout, lights, cameras
def scale_figure(M, name, loc, coll):
    P = [frustum(name + "_legs", (-0.17, 0.17, -0.12, 0.12), (-0.2, 0.2, -0.13, 0.13), 0.0, 0.9, M["figure"]),
         frustum(name + "_torso", (-0.2, 0.2, -0.13, 0.13), (-0.25, 0.25, -0.14, 0.14), 0.9, 1.52, M["figure"]),
         frustum(name + "_neck", (-0.06, 0.06, -0.06, 0.06), (-0.06, 0.06, -0.06, 0.06), 1.50, 1.58, M["figure"])]
    me = bpy.data.meshes.new(name + "_head"); bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.115)
    bmesh.ops.translate(bm, verts=bm.verts[:], vec=(0, 0, 1.685)); bm.to_mesh(me); bm.free()
    h = link(bpy.data.objects.new(name + "_head", me)); h.data.materials.append(M["figure"]); P.append(h)
    select_only(P); bpy.ops.object.join(); ob = bpy.context.view_layer.objects.active; ob.name = name
    for c in ob.users_collection: c.objects.unlink(ob)
    coll.objects.link(ob); ob.location = loc; return ob

def instance(src, coll, loc, rot_z=0.0, name=None):
    ob = bpy.data.objects.new(name or (src.name + "_inst"), src.data)
    coll.objects.link(ob); ob.location = loc; ob.rotation_euler = (0, 0, radians(rot_z)); return ob

def bounds(ob):
    bb = [Vector(c) for c in ob.bound_box]
    return [min(v[i] for v in bb) for i in range(3)], [max(v[i] for v in bb) for i in range(3)]

def grid_layout(pieces, coll, gap=1.2, cols=None, figure=None, M=None):
    """Spread pieces on rows (X), returns list of instances; figure placed at the end of the first row."""
    n = len(pieces); cols = cols or n
    rows = [pieces[i:i + cols] for i in range(0, n, cols)]
    y = 0.0; out = []; fig_x = None
    for ri, row in enumerate(rows):
        depth = max(bounds(p)[1][1] - bounds(p)[0][1] for p in row)
        x = 0.0
        for p in row:
            mn, mx = bounds(p)
            out.append(instance(p, coll, (x - mn[0], y - (mn[1] + mx[1]) / 2, 0)))
            x += (mx[0] - mn[0]) + gap
        if ri == 0: fig_x = x
        y -= depth + gap
    # centre around origin
    bpy.context.view_layer.update()
    pts = world_points(out); cx = (max(p.x for p in pts) + min(p.x for p in pts)) / 2; cy = (max(p.y for p in pts) + min(p.y for p in pts)) / 2
    for o in out: o.location.x -= cx; o.location.y -= cy
    if figure and M: out.append(scale_figure(M, "ScaleFigure_Sep", (fig_x - cx + 0.1, -cy, 0), coll))
    return out

def world_points(objs):
    bpy.context.view_layer.update(); pts = []
    for o in objs:
        for c in o.bound_box: pts.append(o.matrix_world @ Vector(c))
    return pts

def setup_camera(name, pts, elev, azim, margin=1.10, aspect=16 / 9):
    cd = bpy.data.cameras.new(name); cd.type = 'ORTHO'; cd.clip_end = 2000
    cam = link(bpy.data.objects.new(name, cd))
    rot = Euler((radians(90 - elev), 0, radians(azim))); m = rot.to_matrix()
    right, up, back = m.col[0], m.col[1], m.col[2]
    us = [p.dot(right) for p in pts]; vs = [p.dot(up) for p in pts]; ws = [p.dot(back) for p in pts]
    cam.location = right * ((max(us) + min(us)) / 2) + up * ((max(vs) + min(vs)) / 2) + back * (max(ws) + 100)
    cam.rotation_euler = rot; cd.ortho_scale = max(max(us) - min(us), (max(vs) - min(vs)) * aspect) * margin
    return cam

def setup_world(sc, M):
    w = bpy.data.worlds.new("World"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.19, 0.19, 0.20, 1); bg.inputs[1].default_value = 0.5
    fl = bpy.data.meshes.new("Backdrop"); bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=300)
    bmesh.ops.translate(bm, verts=bm.verts[:], vec=(0, 0, -0.002)); bm.to_mesh(fl); bm.free()
    flo = link(bpy.data.objects.new("Backdrop_MidGrey", fl)); fl.materials.append(M["floor"])
    def light(name, energy, d, color, angle):
        ld = bpy.data.lights.new(name, 'SUN'); ld.energy = energy; ld.color = color; ld.angle = radians(angle)
        o = link(bpy.data.objects.new(name, ld)); o.rotation_euler = Vector(d).to_track_quat('Z', 'Y').to_euler()
    light("Key_Sun", 4.2, (-0.55, -1.0, 1.25), (1.0, 0.95, 0.88), 3.0)
    light("Fill_Sun", 1.0, (1.0, -0.35, 0.6), (0.80, 0.87, 1.0), 12.0)
    light("Rim_Sun", 1.2, (0.4, 1.0, 0.8), (0.85, 0.9, 1.0), 6.0)
    return flo

def render_setup(sc, samples):
    r = sc.render; r.engine = 'CYCLES'; r.resolution_x = 1600; r.resolution_y = 900; r.resolution_percentage = 100
    r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'; r.film_transparent = False
    sc.cycles.device = 'CPU'; sc.cycles.samples = samples; sc.cycles.use_denoising = True
    try: sc.cycles.denoiser = 'OPENIMAGEDENOISE'
    except Exception: pass
    sc.cycles.max_bounces = 6
    sc.view_settings.view_transform = 'AgX'
    try: sc.view_settings.look = 'AgX - Medium High Contrast'
    except Exception: pass
    sc.view_settings.exposure = -0.7

def render_to(sc, cam, path, on, allc):
    for c in allc: c.hide_render = c not in on
    sc.camera = cam; sc.render.filepath = path; bpy.ops.render.render(write_still=True); print("RENDERED", path)

# ---------------- bake + export
def bake_piece(ob, tex_dir, size=1024, metal=0.0, rough=0.85, stem=None):
    """Bake base colour (emission pass of the Base Color chain, lighting-free) and tangent-space normal
    (procedural bump) to 1024 maps, then swap in one glTF/FBX-friendly Principled material."""
    sc = bpy.context.scene
    col = bpy.data.images.new((stem + "_color") if stem else ("T_" + ob.name + "_BaseColor"), size, size, alpha=False); col.colorspace_settings.name = 'sRGB'
    nrm = bpy.data.images.new((stem + "_normal") if stem else ("T_" + ob.name + "_Normal"), size, size, alpha=False); nrm.colorspace_settings.name = 'Non-Color'
    emit_mats, norm_mats = [], []
    for slot in ob.material_slots:
        src = slot.material
        for kind, img, store in (("emit", col, emit_mats), ("nrm", nrm, norm_mats)):
            m = src.copy(); m.name = src.name + "_" + ob.name + "_bake" + kind; nt = m.node_tree
            if kind == "emit":
                bsdf = nt.nodes["Principled BSDF"]; out = nt.nodes["Material Output"]
                em = nt.nodes.new("ShaderNodeEmission"); em.inputs["Strength"].default_value = 1.0
                bc = bsdf.inputs["Base Color"]
                if bc.is_linked: nt.links.new(bc.links[0].from_socket, em.inputs["Color"])
                else: em.inputs["Color"].default_value = bc.default_value
                nt.links.new(em.outputs[0], out.inputs["Surface"])
            n = nt.nodes.new("ShaderNodeTexImage"); n.image = img; nt.nodes.active = n; n.select = True
            store.append(m)
    select_only([ob]); sc.render.bake.margin = 8
    for i, m in enumerate(emit_mats): ob.material_slots[i].material = m
    sc.cycles.samples = 8
    bpy.ops.object.bake(type='EMIT', margin=8, use_clear=True)
    for i, m in enumerate(norm_mats): ob.material_slots[i].material = m
    sc.cycles.samples = 4
    bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', margin=8, use_clear=True)
    os.makedirs(tex_dir, exist_ok=True); paths = []
    for img in (col, nrm):
        fp = os.path.join(tex_dir, img.name + ".png"); img.filepath_raw = fp; img.file_format = 'PNG'; img.save(); paths.append(fp)
    em, nt, bsdf = new_mat("M_" + ob.name)
    tc = nt.nodes.new("ShaderNodeTexImage"); tc.image = col; nt.links.new(tc.outputs["Color"], bsdf.inputs["Base Color"])
    tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = nrm; tn.image.colorspace_settings.name = 'Non-Color'
    nm = nt.nodes.new("ShaderNodeNormalMap"); nm.space = 'TANGENT'; nm.uv_map = "UVMap"
    nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = rough; bsdf.inputs["Metallic"].default_value = metal
    ob.data.materials.clear(); ob.data.materials.append(em)
    for p in ob.data.polygons: p.material_index = 0
    if "BoxUV" in ob.data.uv_layers: ob.data.uv_layers.remove(ob.data.uv_layers["BoxUV"])
    return paths

def export_sel(objs, base):
    select_only(objs); out = {}
    bpy.ops.export_scene.gltf(filepath=base + ".glb", export_format='GLB', use_selection=True, export_apply=True,
                              export_yup=True, export_materials='EXPORT', export_tangents=True)
    out["glb"] = base + ".glb"
    try:
        bpy.ops.export_scene.fbx(filepath=base + ".fbx", use_selection=True, apply_unit_scale=True,
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', object_types={'MESH'},
                                 use_mesh_modifiers=True, mesh_smooth_type='OFF', path_mode='COPY', embed_textures=True,
                                 use_tspace=True)
        out["fbx"] = base + ".fbx"
    except Exception as e: out["fbx_error"] = str(e)
    return out

# ---------------- kit runner
def run_kit(root, kit, builders, assembly=None, cols=None, gap=1.2, cam_cfg=None, metal=None):
    """builders: list of (export_file_stem, fn(M)->finalized object). assembly(P, coll, M) optional."""
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    DO_RENDER, DO_EXPORT, QUICK = "--render" in argv, "--export" in argv, "--quick" in argv
    EXP, REN, TEX = os.path.join(root, "exports"), os.path.join(root, "renders"), os.path.join(root, "exports", "textures")
    sc = reset(); M = build_materials()
    pieces, files = [], {}
    for stem, fn in builders:
        p = fn(M); pieces.append(p); files[p.name] = stem
    kc = bpy.data.collections.new("Kit_Pieces_AtOrigin"); sc.collection.children.link(kc)
    for p in pieces:
        for c in p.users_collection: c.objects.unlink(p)
        kc.objects.link(p)
    P = {p.name: p for p in pieces}
    rep = {"kit": kit, "blender": bpy.app.version_string, "pieces": {}}
    for p in pieces:
        mn, mx = bounds(p)
        rep["pieces"][p.name] = {"file": files[p.name], "blender_verts": len(p.data.vertices), "tris": tris(p),
                                 "degenerate_tris": degenerate_count(p), "bbox_min": [round(x, 3) for x in mn],
                                 "bbox_max": [round(x, 3) for x in mx], "size_m": [round(mx[i] - mn[i], 3) for i in range(3)],
                                 "materials": [s.material.name for s in p.material_slots]}
    sep = bpy.data.collections.new("Layout_Separated"); sc.collection.children.link(sep)
    grid_layout(pieces, sep, gap=gap, cols=cols, figure=True, M=M)
    colls = [kc, sep]; asm = None
    if assembly:
        asm = bpy.data.collections.new("Layout_Assembled"); sc.collection.children.link(asm); colls.append(asm)
        assembly(P, asm, M)
    setup_world(sc, M); kc.hide_render = True
    os.makedirs(REN, exist_ok=True); os.makedirs(EXP, exist_ok=True)
    cfg = cam_cfg or {}
    main_coll = asm or sep
    cams = [("preview-iso-overview.png", setup_camera("Cam_Overview", world_points(list(main_coll.objects)), 35, 45, 1.08), main_coll)]
    alt_coll = asm if (asm and cfg.get("alt_coll_asm")) else sep
    ae, aa = cfg.get("alt", (28, -38))
    cams.append(("preview-alt-view.png", setup_camera("Cam_Alt", world_points(list(alt_coll.objects)), ae, aa, 1.08), alt_coll))
    if cfg.get("closeup"):
        pn, ce, ca, cm, cf = cfg["closeup"]
        tgt = [o for o in sep.objects if o.data is not None and o.data.name == pn]
        cams.append((cf, setup_camera("Cam_Closeup", world_points(tgt), ce, ca, cm), sep))
    render_setup(sc, 20 if QUICK else 64)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root, kit + ".blend"))
    if DO_RENDER:
        for fn, cam, coll in cams: render_to(sc, cam, os.path.join(REN, fn), [coll], colls)
    if DO_EXPORT:
        kc.hide_render = False
        for c in colls[1:]: c.hide_render = True
        rep["textures"] = {}
        for p in pieces:
            mt = (metal or {}).get(p.name, 0.0)
            rep["textures"][p.name] = bake_piece(p, TEX, metal=mt, rough=0.6 if mt else 0.85)
        render_setup(sc, 20 if QUICK else 48)
        if DO_RENDER:
            render_to(sc, cams[0][1], os.path.join(REN, "preview-baked-export-check.png"), [main_coll], colls)
        rep["exports"] = {}
        for p in pieces: rep["exports"][p.name] = export_sel([p], os.path.join(EXP, files[p.name]))
        sm = [o for o in sep.objects if not o.name.startswith("ScaleFigure")]
        rep["exports"]["showcase"] = export_sel(sm, os.path.join(EXP, kit + "-showcase"))
        if asm:
            am = [o for o in asm.objects if not o.name.startswith("ScaleFigure")]
            rep["exports"]["assembled"] = export_sel(am, os.path.join(EXP, kit + "-assembled"))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root, kit + "-baked-export.blend"), copy=True)
    with open(os.path.join(root, "build_report.json"), "w") as f: json.dump(rep, f, indent=2)
    print("REPORT_JSON", json.dumps(rep))
