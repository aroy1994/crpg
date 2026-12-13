
"""
Regalia: the Crown of Rings - Blender build (Section B, Sheet 10, regalia-crown-of-rings-01.png)
Personal CRPG concept work for Anthony Roy (approved via Wesley 2026-12-12). DRAFT.
Run: blender --background --factory-startup --python build_crown_of_rings.py -- [--render] [--export] [--quick]
Conventions (match ravenhold-wall-kit): 1 BU = 1 m, Z up in Blender, glTF/FBX exported Y-up; pivots at ground centre.
  * regalia_crown_plinth: pivot = centre of footprint on the ground. Top resting surface at Z 0.232.
  * regalia_crown_of_rings: pivot = centre of the crown's lowest contact plane (sits on plinth top).
  * regalia_crown_of_rings_set (empty): ground centre; children = plinth (0,0,0) + crown (0,0,PLINTH_TOP).
"""

import bpy, bmesh, sys, os, json, math, random
from math import radians, sin, cos, pi, sqrt
from mathutils import Vector, Euler, Matrix

ROOT = os.path.dirname(os.path.abspath(__file__))
EXP = os.path.join(ROOT, "exports"); REN = os.path.join(ROOT, "renders"); TEX = os.path.join(EXP, "textures")
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DO_RENDER = "--render" in argv; DO_EXPORT = "--export" in argv; QUICK = "--quick" in argv
ONLY = [k for a in argv if a.startswith("--only=") for k in a.split("=", 1)[1].split(",")]
random.seed(11)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0
    return sc

# ------------------------------------------------ node helpers
def sock(sockets, ident):
    for s in sockets:
        if s.identifier == ident: return s
    raise KeyError(ident)

def _in(nt, v, s):
    if isinstance(v, (int, float)): s.default_value = v
    elif isinstance(v, tuple): s.default_value = v + (1,) if len(v) == 3 else v
    else: nt.links.new(v, s)

def MA(nt, op, a, b=None, c=None, clamp=False):
    n = nt.nodes.new("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
    for i, v in enumerate((a, b, c)):
        if v is not None: _in(nt, v, n.inputs[i])
    return n.outputs[0]

def mix(nt, fac, a, b, blend='MIX'):
    m = nt.nodes.new("ShaderNodeMix"); m.data_type = 'RGBA'; m.blend_type = blend; m.clamp_result = True
    _in(nt, fac, sock(m.inputs, "Factor_Float")); _in(nt, a, sock(m.inputs, "A_Color")); _in(nt, b, sock(m.inputs, "B_Color"))
    return sock(m.outputs, "Result_Color")

def maprange(nt, val, a, b, c=0.0, d=1.0, smooth=True):
    n = nt.nodes.new("ShaderNodeMapRange"); n.clamp = True
    if smooth: n.interpolation_type = 'SMOOTHSTEP'
    _in(nt, val, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b
    n.inputs[3].default_value = c; n.inputs[4].default_value = d
    return n.outputs[0]

def line(nt, d, w):
    """1 at distance 0 -> 0 at distance >= w (hairline groove mask)."""
    return maprange(nt, d, 0.0, w, 1.0, 0.0)

def obj_xyz(nt):
    tc = nt.nodes.new("ShaderNodeTexCoord"); sp = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Object"], sp.inputs[0])
    return tc.outputs["Object"], sp.outputs[0], sp.outputs[1], sp.outputs[2]

def noise(nt, vec, scale, detail=4.0, rough=0.55):
    n = nt.nodes.new("ShaderNodeTexNoise"); nt.links.new(vec, n.inputs["Vector"])
    n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = detail; n.inputs["Roughness"].default_value = rough
    return n.outputs["Fac"]

def bump(nt, bsdf, height, strength=1.0, dist=0.001):
    b = nt.nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = strength
    b.inputs["Distance"].default_value = dist; nt.links.new(height, b.inputs["Height"])
    nt.links.new(b.outputs["Normal"], bsdf.inputs["Normal"])
    return b

def new_mat(name):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]; b.name = "BSDF"
    return m, nt, b

def setp(b, **kw):
    names = {"base": "Base Color", "metal": "Metallic", "rough": "Roughness", "coat": "Coat Weight", "coat_rough": "Coat Roughness",
             "sheen": "Sheen Weight", "sheen_tint": "Sheen Tint", "spec": "Specular IOR Level", "film": "Thin Film Thickness",
             "film_ior": "Thin Film IOR", "emis": "Emission Color", "emis_s": "Emission Strength"}
    for k, v in kw.items():
        s = b.inputs[names[k]]
        s.default_value = (v + (1,) if isinstance(v, tuple) and len(v) == 3 else v)

def radial_xy(nt, x, y):
    return MA(nt, 'SQRT', MA(nt, 'ADD', MA(nt, 'MULTIPLY', x, x), MA(nt, 'MULTIPLY', y, y)))

def seam_radial(nt, x, y, n, w, offset=0.0):
    """hairline vertical/radial seams every 360/n degrees (arc-length width w metres)."""
    ang = MA(nt, 'ADD', MA(nt, 'ARCTAN2', y, x), offset)
    per = 2 * pi / n
    f = MA(nt, 'FRACT', MA(nt, 'DIVIDE', ang, per))
    d = MA(nt, 'MULTIPLY', MA(nt, 'MINIMUM', f, MA(nt, 'SUBTRACT', 1.0, f)), per)
    return line(nt, MA(nt, 'MULTIPLY', d, radial_xy(nt, x, y)), w)

def seam_at(nt, v, v0, w):
    return line(nt, MA(nt, 'ABSOLUTE', MA(nt, 'SUBTRACT', v, v0)), w)

def maxall(nt, socks):
    out = socks[0]
    for s in socks[1:]: out = MA(nt, 'MAXIMUM', out, s)
    return out

# ------------------------------------------------ shared materials
def mat_elder_stone(name, seams_fn=None):
    """Seamless very dark green-black polished stone, faint pearly sheen, hairline seams (bump -> baked normal)."""
    m, nt, b = new_mat(name)
    vec, x, y, z = obj_xyz(nt)
    nz = noise(nt, vec, 7.0, 5.0, 0.5)
    col = mix(nt, maprange(nt, nz, 0.35, 0.68), (0.010, 0.020, 0.017), (0.030, 0.050, 0.043))
    nt.links.new(col, b.inputs["Base Color"])
    setp(b, rough=0.2, coat=0.45, coat_rough=0.07, sheen=0.35, sheen_tint=(0.80, 0.86, 0.92), spec=0.55, film=320.0, film_ior=1.38)
    h = MA(nt, 'MULTIPLY', noise(nt, vec, 40.0, 2.0), 0.08)
    if seams_fn:
        h = MA(nt, 'SUBTRACT', h, seams_fn(nt, x, y, z))
    bump(nt, b, h, 1.0, 0.0012)
    return m

def mat_pale_metal(name, base=(0.74, 0.72, 0.66), rough=0.36, hammer=0.25):
    m, nt, b = new_mat(name)
    vec, x, y, z = obj_xyz(nt)
    nz = noise(nt, vec, 60.0, 3.0)
    nt.links.new(mix(nt, MA(nt, 'MULTIPLY', nz, 0.35), base, tuple(c * 0.82 for c in base)), b.inputs["Base Color"])
    setp(b, metal=1.0, rough=rough)
    bump(nt, b, nz, hammer, 0.0006)
    return m

def mat_light_channel(name, color=(0.62, 0.82, 1.0), strength=7.0):
    m, nt, b = new_mat(name)
    setp(b, base=(0.60, 0.74, 0.90), rough=0.25, emis=color, emis_s=strength)
    return m

def mat_simple(name, base, rough, metal=0.0):
    m, nt, b = new_mat(name); setp(b, base=base, rough=rough, metal=metal); return m

# ------------------------------------------------ geometry helpers
def bm_to_obj(name, bm, mat, coll=None):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); (coll or bpy.context.scene.collection).objects.link(ob)
    if mat: me.materials.append(mat)
    return ob

def lathe_bm(prof, segs=64, mat=Matrix.Identity(4)):
    """profile [(r,z)...] revolved around Z; r==0 points become single poles."""
    bm = bmesh.new(); rings = []
    for (r, z) in prof:
        if r < 1e-7: rings.append([bm.verts.new((0, 0, z))])
        else: rings.append([bm.verts.new((r * cos(2 * pi * i / segs), r * sin(2 * pi * i / segs), z)) for i in range(segs)])
    for a, c in zip(rings, rings[1:]):
        for i in range(segs):
            j = (i + 1) % segs
            if len(a) == 1 and len(c) == 1: continue
            if len(a) == 1: bm.faces.new((a[0], c[j], c[i]))
            elif len(c) == 1: bm.faces.new((a[i], a[j], c[0]))
            else: bm.faces.new((a[i], a[j], c[j], c[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.transform(bm, matrix=mat, verts=bm.verts[:])
    return bm

def lathe(name, prof, mat, segs=64, xf=Matrix.Identity(4), bevel=0.0, coll=None):
    ob = bm_to_obj(name, lathe_bm(prof, segs, xf), mat, coll)
    if bevel:
        bv = ob.modifiers.new("Bevel", 'BEVEL'); bv.width = bevel; bv.segments = 2
        bv.limit_method = 'ANGLE'; bv.angle_limit = radians(40); bv.harden_normals = False
    return ob

def torus_bm(R, a, b, segU=96, segV=10, xf=Matrix.Identity(4)):
    """torus around Z, elliptical cross-section: a = radial half-thickness, b = axial half-height."""
    bm = bmesh.new(); V = []
    for i in range(segU):
        ph = 2 * pi * i / segU; row = []
        for j in range(segV):
            th = 2 * pi * j / segV; rr = R + a * cos(th)
            row.append(bm.verts.new((rr * cos(ph), rr * sin(ph), b * sin(th))))
        V.append(row)
    for i in range(segU):
        for j in range(segV):
            i2, j2 = (i + 1) % segU, (j + 1) % segV
            bm.faces.new((V[i][j], V[i2][j], V[i2][j2], V[i][j2]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.transform(bm, matrix=xf, verts=bm.verts[:])
    return bm

def torus(name, R, a, b, mat, segU=96, segV=10, xf=Matrix.Identity(4), coll=None):
    return bm_to_obj(name, torus_bm(R, a, b, segU, segV, xf), mat, coll)

def tube(name, pts, radii, mat, segV=10, coll=None, tip_sphere=False, flat=1.0):
    """sweep a circle (optionally flattened: flat = second-axis scale) along a polyline; capped ends."""
    pts = [Vector(p) for p in pts]
    if not isinstance(radii, (list, tuple)): radii = [radii] * len(pts)
    bm = bmesh.new(); rings = []
    tang = []
    for i in range(len(pts)):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); tang.append(t)
    up = Vector((0, 0, 1)) if abs(tang[0].z) < 0.9 else Vector((1, 0, 0))
    n = tang[0].cross(up).normalized()
    for i, p in enumerate(pts):
        t = tang[i]
        n = (n - t * n.dot(t)).normalized(); bvec = t.cross(n).normalized()
        rings.append([bm.verts.new(p + (n * cos(2 * pi * j / segV) + bvec * flat * sin(2 * pi * j / segV)) * radii[i]) for j in range(segV)])
    for a, c in zip(rings, rings[1:]):
        for j in range(segV):
            j2 = (j + 1) % segV; bm.faces.new((a[j], a[j2], c[j2], c[j]))
    for ring, p in ((rings[0], pts[0]), (rings[-1], pts[-1])):
        cv = bm.verts.new(p)
        for j in range(segV): bm.faces.new((ring[j], ring[(j + 1) % segV], cv))
    if tip_sphere:
        s = bmesh.ops.create_uvsphere(bm, u_segments=segV, v_segments=6, radius=radii[-1])
        bmesh.ops.translate(bm, verts=s["verts"], vec=pts[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm_to_obj(name, bm, mat, coll)

def sphere(name, r, mat, center=(0, 0, 0), scale=(1, 1, 1), u=24, v=12, coll=None, power=1.0):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=1.0)
    for vt in bm.verts:
        c = vt.co
        if power != 1.0: c = Vector([math.copysign(abs(k) ** power, k) for k in c])
        vt.co = Vector((center[0] + c.x * r * scale[0], center[1] + c.y * r * scale[1], center[2] + c.z * r * scale[2]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm_to_obj(name, bm, mat, coll)

def select_only(objs, active=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = active or objs[0]

def finalize(name, parts, smooth_angle=50, uv_angle=60):
    """apply modifiers, join, merge material slots, outward normals, smooth-by-angle, single 0-1 UVMap."""
    select_only(parts); bpy.ops.object.convert(target='MESH')
    select_only(parts); bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = name; ob.data.name = name
    # merge duplicated material slots
    uniq = []
    for s in ob.material_slots:
        if s.material not in uniq: uniq.append(s.material)
    remap = [uniq.index(s.material) for s in ob.material_slots]
    idx = [remap[p.material_index] for p in ob.data.polygons]
    ob.data.materials.clear()
    for m in uniq: ob.data.materials.append(m)
    for p, i in zip(ob.data.polygons, idx): p.material_index = i
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(ob.data); bm.free()
    select_only([ob])
    try: bpy.ops.object.shade_smooth_by_angle(angle=radians(smooth_angle))
    except Exception: bpy.ops.object.shade_smooth()
    for l in list(ob.data.uv_layers): ob.data.uv_layers.remove(l)
    ob.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=radians(uv_angle), island_margin=0.012, scale_to_bounds=False)
    bpy.ops.uv.select_all(action='SELECT')
    try: bpy.ops.uv.pack_islands(udim_source='CLOSEST_UDIM', rotate=True, margin=0.006)
    except Exception: bpy.ops.uv.pack_islands(rotate=True, margin=0.006)
    bpy.ops.object.mode_set(mode='OBJECT')
    return ob

def tris(ob): return sum(len(p.vertices) - 2 for p in ob.data.polygons)

def uv_check(ob, res=256):
    """all UVs inside 0-1 and approx overlap fraction via rasterised triangle centres."""
    uv = ob.data.uv_layers["UVMap"].data
    inside = all(0.0 <= l.uv.x <= 1.0 and 0.0 <= l.uv.y <= 1.0 for l in uv)
    grid = bytearray(res * res); over = 0; cov = 0
    ob.data.calc_loop_triangles()
    for t in ob.data.loop_triangles:
        a, b, c = (uv[i].uv for i in t.loops)
        xs = [a.x, b.x, c.x]; ys = [a.y, b.y, c.y]
        x0, x1 = max(0, int(min(xs) * res)), min(res - 1, int(max(xs) * res)); y0, y1 = max(0, int(min(ys) * res)), min(res - 1, int(max(ys) * res))
        den = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y)
        if abs(den) < 1e-12: continue
        for gx in range(x0, x1 + 1):
            for gy in range(y0, y1 + 1):
                px, py = (gx + 0.5) / res, (gy + 0.5) / res
                w1 = ((b.y - c.y) * (px - c.x) + (c.x - b.x) * (py - c.y)) / den
                w2 = ((c.y - a.y) * (px - c.x) + (a.x - c.x) * (py - c.y)) / den
                if w1 >= 0 and w2 >= 0 and w1 + w2 <= 1:
                    k = gy * res + gx
                    if grid[k]: over += 1
                    else: grid[k] = 1; cov += 1
    return {"uv_layers": [l.name for l in ob.data.uv_layers], "inside_0_1": inside,
            "coverage_pct": round(100 * cov / (res * res), 1), "overlap_px_pct_of_covered": round(100 * over / max(cov, 1), 2)}

def normals_outward(ob):
    """signed volume test: positive => normals point outward overall."""
    vol = 0.0
    me = ob.data; me.calc_loop_triangles()
    for t in me.loop_triangles:
        a, b, c = (me.vertices[i].co for i in t.vertices)
        vol += a.dot(b.cross(c)) / 6.0
    return round(vol * 1e6, 3)  # cm^3

def bbox(ob):
    bb = [Vector(c) for c in ob.bound_box]
    mn = [round(min(v[i] for v in bb), 4) for i in range(3)]; mx = [round(max(v[i] for v in bb), 4) for i in range(3)]
    return {"min": mn, "max": mx, "size_m": [round(mx[i] - mn[i], 4) for i in range(3)]}

def piece_report(ob):
    return {"verts": len(ob.data.vertices), "polys": len(ob.data.polygons), "tris": tris(ob), "bbox": bbox(ob),
            "signed_volume_cm3": normals_outward(ob), "uv": uv_check(ob), "materials": [s.material.name for s in ob.material_slots],
            "parent": ob.parent.name if ob.parent else None, "local_location": [round(v, 4) for v in ob.location]}

# ------------------------------------------------ scene: render helpers
def scale_figure(name, loc, coll, mat):
    prof = [(0, 0), (0.17, 0), (0.19, 0.85), (0.22, 1.30), (0.24, 1.45), (0.07, 1.55), (0.06, 1.60), (0, 1.60)]
    body = lathe(name + "_body", prof, mat, 24, Matrix.Diagonal((1, 0.62, 1, 1)), coll=coll)
    head = sphere(name + "_head", 0.115, mat, (0, 0, 1.685), u=16, v=8, coll=coll)
    select_only([body, head]); bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = name; ob.location = loc
    return ob

def pedestal(name, h, r, loc, coll, mat):
    prof = [(0, 0), (r, 0), (r, h), (0, h)]
    ob = lathe(name, prof, mat, 48, bevel=0.01, coll=coll); ob.location = loc
    return ob

def instance(src, coll, xf, name=None):
    ob = bpy.data.objects.new(name or (src.name + "_inst"), src.data); coll.objects.link(ob)
    ob.matrix_world = xf @ src.matrix_world
    return ob

def world_points(objs):
    bpy.context.view_layer.update(); pts = []
    for o in objs:
        for c in o.bound_box: pts.append(o.matrix_world @ Vector(c))
    return pts

def setup_camera(name, pts, elev, azim, margin=1.12, aspect=16 / 9, shift=(0, 0)):
    cam_d = bpy.data.cameras.new(name); cam_d.type = 'ORTHO'; cam_d.clip_start = 0.01; cam_d.clip_end = 1000
    cam = bpy.data.objects.new(name, cam_d); bpy.context.scene.collection.objects.link(cam)
    rot = Euler((radians(90 - elev), 0, radians(azim)))
    m = rot.to_matrix(); right, up, back = m.col[0], m.col[1], m.col[2]
    us = [p.dot(right) for p in pts]; vs = [p.dot(up) for p in pts]; ws = [p.dot(back) for p in pts]
    uc, vc = (max(us) + min(us)) / 2, (max(vs) + min(vs)) / 2
    du, dv = max(us) - min(us), max(vs) - min(vs)
    cam.location = right * (uc + shift[0]) + up * (vc + shift[1]) + back * (max(ws) + 20)
    cam.rotation_euler = rot; cam_d.ortho_scale = max(du, dv * aspect) * margin
    return cam

def setup_world_and_lights(sc, floor_mat, key=4.0, fill=1.4, rim=2.0):
    w = bpy.data.worlds.new("World"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.19, 0.19, 0.20, 1); bg.inputs[1].default_value = 0.55
    fl = bpy.data.meshes.new("Backdrop"); bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=100); bm.to_mesh(fl); bm.free()
    flo = bpy.data.objects.new("Backdrop_MidGrey", fl); sc.collection.objects.link(flo); fl.materials.append(floor_mat)
    def light(name, energy, direction, color, angle):
        d = bpy.data.lights.new(name, 'SUN'); d.energy = energy; d.color = color; d.angle = radians(angle)
        o = bpy.data.objects.new(name, d); sc.collection.objects.link(o)
        o.rotation_euler = Vector(direction).to_track_quat('Z', 'Y').to_euler(); return o
    light("Key_Sun", key, (-0.55, -1.0, 1.25), (1.0, 0.95, 0.88), 3.0)
    light("Fill_Sun", fill, (1.0, -0.35, 0.6), (0.80, 0.87, 1.0), 12.0)
    light("Rim_Sun", rim, (0.4, 1.0, 0.8), (0.85, 0.9, 1.0), 6.0)
    return flo

def render_setup(sc, exposure=-0.35):
    r = sc.render; r.engine = 'CYCLES'; r.resolution_x = 1280; r.resolution_y = 720; r.resolution_percentage = 100
    r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'; r.film_transparent = False
    r.threads_mode = 'FIXED'; r.threads = 4
    sc.cycles.device = 'CPU'; sc.cycles.samples = 24 if QUICK else 64
    sc.cycles.use_denoising = True
    try: sc.cycles.denoiser = 'OPENIMAGEDENOISE'
    except Exception: pass
    sc.cycles.max_bounces = 6
    sc.view_settings.view_transform = 'AgX'
    try: sc.view_settings.look = 'AgX - Medium High Contrast'
    except Exception: pass
    sc.view_settings.exposure = exposure

def render_to(sc, cam, path, colls_on, all_colls):
    for c in all_colls: c.hide_render = c not in colls_on
    sc.camera = cam; sc.render.filepath = path
    bpy.ops.render.render(write_still=True); print("RENDERED", path)

# ------------------------------------------------ bake + export
def _emis_strength(m):
    return m.node_tree.nodes["BSDF"].inputs["Emission Strength"].default_value

def bake_object(sc, ob, key, size=1024):
    """bake BaseColor (via emission pass-through, metal-safe), tangent Normal (incl. procedural hairline bump)
    and Emission (only if any slot emits) to 1024 px maps; then swap in glTF/Unity-clean Principled materials."""
    for s in ob.material_slots: s.material = s.material.copy()
    mats = [s.material for s in ob.material_slots]
    emissive = any(_emis_strength(m) > 0 for m in mats)
    kinds = ["BaseColor", "Normal"] + (["Emission"] if emissive else [])
    imgs = {}
    os.makedirs(TEX, exist_ok=True)
    for kind in kinds:
        img = bpy.data.images.new("T_%s_%s" % (key, kind), size, size, alpha=False)
        img.colorspace_settings.name = 'Non-Color' if kind == "Normal" else 'sRGB'
        tmp = []
        for m in mats:
            nt = m.node_tree; b = nt.nodes["BSDF"]
            out = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'][0]
            tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = img; nt.nodes.active = tn; tn.select = True; tmp.append(tn)
            if kind != "Normal":
                em = nt.nodes.new("ShaderNodeEmission"); em.inputs["Strength"].default_value = 1.0; tmp.append(em)
                src = b.inputs["Base Color" if kind == "BaseColor" else "Emission Color"]
                if kind == "Emission" and _emis_strength(m) <= 0: em.inputs["Color"].default_value = (0, 0, 0, 1)
                elif src.is_linked: nt.links.new(src.links[0].from_socket, em.inputs["Color"])
                else: em.inputs["Color"].default_value = src.default_value
                nt.links.new(em.outputs[0], out.inputs["Surface"])
        select_only([ob])
        if kind == "Normal": bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', margin=8, use_clear=True)
        else: bpy.ops.object.bake(type='EMIT', margin=8, use_clear=True)
        fp = os.path.join(TEX, img.name + ".png"); img.filepath_raw = fp; img.file_format = 'PNG'; img.save()
        for m in mats:
            nt = m.node_tree; out = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'][0]
            nt.links.new(nt.nodes["BSDF"].outputs[0], out.inputs["Surface"])
        for m in mats:
            for n in [n for n in m.node_tree.nodes if n.type in ('TEX_IMAGE', 'EMISSION') and (n.type == 'EMISSION' or n.image == img)]:
                m.node_tree.nodes.remove(n)
        img.reload() if False else None
        imgs[kind] = img
    # export materials: one per original slot (shared maps, per-slot metal/rough constants)
    new = []
    for m in mats:
        b0 = m.node_tree.nodes["BSDF"]
        e = bpy.data.materials.new("M_%s_%s" % (key, m.name.split(".")[0].replace("M_", "")))
        e.use_nodes = True; nt = e.node_tree; b = nt.nodes["Principled BSDF"]; b.name = "BSDF"
        uvn = nt.nodes.new("ShaderNodeUVMap"); uvn.uv_map = "UVMap"
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = imgs["BaseColor"]; nt.links.new(uvn.outputs[0], t.inputs[0])
        nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
        tnm = nt.nodes.new("ShaderNodeTexImage"); tnm.image = imgs["Normal"]; nt.links.new(uvn.outputs[0], tnm.inputs[0])
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.uv_map = "UVMap"
        nt.links.new(tnm.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
        b.inputs["Metallic"].default_value = b0.inputs["Metallic"].default_value
        b.inputs["Roughness"].default_value = b0.inputs["Roughness"].default_value
        if "Emission" in imgs and _emis_strength(m) > 0:
            te = nt.nodes.new("ShaderNodeTexImage"); te.image = imgs["Emission"]; nt.links.new(uvn.outputs[0], te.inputs[0])
            nt.links.new(te.outputs["Color"], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = _emis_strength(m)
        new.append(e)
    for i, e in enumerate(new): ob.material_slots[i].material = e
    return {k: os.path.relpath(bpy.path.abspath(v.filepath_raw), ROOT) for k, v in imgs.items()}

def export_objs(objs, base):
    select_only(objs); out = {}
    bpy.ops.export_scene.gltf(filepath=base + ".glb", export_format='GLB', use_selection=True,
                              export_apply=True, export_yup=True, export_materials='EXPORT')
    out["glb"] = os.path.relpath(base + ".glb", ROOT)
    try:
        bpy.ops.export_scene.fbx(filepath=base + ".fbx", use_selection=True, apply_unit_scale=True,
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                                 object_types={'MESH', 'EMPTY'}, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                                 path_mode='COPY', embed_textures=True, bake_space_transform=False, add_leaf_bones=False)
        out["fbx"] = os.path.relpath(base + ".fbx", ROOT)
    except Exception as ex:
        out["fbx_error"] = str(ex)
    return out

def export_single(ob, base):
    """export one mesh at its own pivot (temporarily detached from any set hierarchy)."""
    par, loc, rot = ob.parent, ob.location.copy(), ob.rotation_euler.copy()
    ob.parent = None; ob.location = (0, 0, 0); ob.rotation_euler = (0, 0, 0); bpy.context.view_layer.update()
    out = export_objs([ob], base)
    ob.parent = par; ob.location = loc; ob.rotation_euler = rot; bpy.context.view_layer.update()
    return out

def make_root(name, coll):
    e = bpy.data.objects.new(name, None); e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 0.1
    coll.objects.link(e); return e

def parent_to(ch, par, loc=(0, 0, 0)):
    ch.parent = par; ch.matrix_parent_inverse = Matrix.Identity(4); ch.location = loc

KIT = "regalia-crown-of-rings"
PLINTH_TOP = 0.232

def seams_plinth(nt, x, y, z):
    r = radial_xy(nt, x, y)
    return maxall(nt, [seam_radial(nt, x, y, 8, 0.0016, pi / 8), seam_at(nt, z, 0.122, 0.0016), seam_at(nt, r, 0.140, 0.0016)])

def build_materials():
    return {"metal": mat_pale_metal("M_Crown_PaleMetal", (0.70, 0.67, 0.60), 0.38, 0.3),
            "stone": mat_elder_stone("M_Elder_Stone", seams_plinth),
            "light": mat_light_channel("M_Light_ColdBlue", (0.60, 0.80, 1.0), 7.0),
            "figure": mat_simple("M_ScaleFigure", (0.035, 0.035, 0.038), 0.7),
            "floor": mat_simple("M_Backdrop_MidGrey", (0.20, 0.20, 0.20), 1.0),
            "ped": mat_simple("M_RenderOnly_Pedestal", (0.30, 0.30, 0.30), 0.8)}

def build_crown(M):
    parts = []
    # three thin flat bands, each tilted 22 deg about a horizontal axis 60 deg apart -> woven, interlocked crown
    a, b, tilt = 0.0065, 0.0030, 22.0
    specs = [(0.126, 0.0), (0.129, 60.0), (0.132, 120.0)]
    zc = max(R for R, _ in specs) * sin(radians(tilt)) + 0.006
    for i, (R, az) in enumerate(specs):
        axis = Vector((cos(radians(az)), sin(radians(az)), 0))
        xf = Matrix.Translation((0, 0, zc)) @ Matrix.Rotation(radians(tilt), 4, axis)
        parts.append(torus("ring%d" % i, R, a, b, M["metal"], 128, 8, xf))
    ob = finalize("regalia_crown_of_rings", parts, smooth_angle=80)
    # drop so the lowest ring touches Z=0 (pivot = contact plane centre)
    mnz = min(v.co.z for v in ob.data.vertices)
    for v in ob.data.vertices: v.co.z -= mnz - 0.0005
    return ob

def build_plinth(M):
    prof = [(0, 0), (0.300, 0.0), (0.306, 0.018), (0.298, 0.034), (0.272, 0.044), (0.256, 0.052), (0.250, 0.064),
            (0.253, 0.130), (0.249, 0.183), (0.262, 0.193), (0.268, 0.212), (0.260, 0.228), (0.242, PLINTH_TOP),
            (0.112, PLINTH_TOP), (0.100, 0.226), (0.092, 0.214), (0.0, 0.211)]
    S = 0.78
    prof = [(r * S if r > 0.15 else r, z) for r, z in prof]
    parts = [lathe("plinth_body", prof, M["stone"], 72, bevel=0.003)]
    parts.append(torus("light_top", 0.172, 0.0035, 0.0035, M["light"], 96, 8, Matrix.Translation((0, 0, PLINTH_TOP - 0.0012))))
    parts.append(torus("light_collar", 0.249 * S + 0.001, 0.0030, 0.0030, M["light"], 96, 8, Matrix.Translation((0, 0, 0.186))))
    rr, ar, z0 = 0.250 * S + 0.0008, 0.046, 0.064
    for k in range(4):
        phi0 = radians(45 + 90 * k); pts = []
        for i in range(25):
            t = pi * i / 24; u = ar * cos(t); z = z0 + ar * 0.95 * sin(t)
            phi = phi0 + u / rr; rad = rr + 0.0004 * 0 + (0.253 - 0.250) * (z - 0.064) / 0.066 * 0
            pts.append((rr * cos(phi), rr * sin(phi), z))
        parts.append(tube("arch%d" % k, pts, 0.0034, M["light"], 8))
    return finalize("regalia_crown_plinth", parts, smooth_angle=45)

def main():
    sc = reset(); M = build_materials()
    kit = bpy.data.collections.new("Kit_AtOrigin"); sc.collection.children.link(kit)
    crown = build_crown(M); plinth = build_plinth(M)
    for o in (crown, plinth):
        for c in o.users_collection: c.objects.unlink(o)
        kit.objects.link(o)
    root = make_root("regalia_crown_of_rings_set", kit)
    parent_to(plinth, root, (0, 0, 0)); parent_to(crown, root, (0, 0, PLINTH_TOP))
    bpy.context.view_layer.update()
    report = {"blender": bpy.app.version_string, "kit": KIT, "pieces": {o.name: piece_report(o) for o in (crown, plinth)},
              "hierarchy": {root.name: [c.name for c in root.children]},
              "crown_inner_diameter_m": round(2 * (0.126 - 0.0065), 4), "note_head": "adult head width ~0.15-0.16 m, circumference ~0.57 m (diam ~0.18-0.19 m)"}
    # layouts
    hero = bpy.data.collections.new("Layout_Hero"); sc.collection.children.link(hero)
    hc = [instance(o, hero, Matrix.Identity(4)) for o in (plinth, crown)]
    scl = bpy.data.collections.new("Layout_Scale"); sc.collection.children.link(scl)
    PH = 0.85
    pedestal("RenderOnly_Pedestal", PH, 0.28, (0, 0, 0), scl, M["ped"])
    for o in (plinth, crown): instance(o, scl, Matrix.Translation((0, 0, PH)))
    fig = scale_figure("ScaleFigure", (-0.75, 0.15, 0), scl, M["figure"])
    flo = setup_world_and_lights(sc, M["floor"])
    kit.hide_render = True
    os.makedirs(REN, exist_ok=True); os.makedirs(EXP, exist_ok=True)
    cam_hero = setup_camera("Cam_Hero", world_points(hc), 30, 32, 1.18)
    cam_scale = setup_camera("Cam_Scale", world_points(list(scl.objects)), 12, 22, 1.12)
    cpts = world_points([hc[1]]) + [Vector((0.16, -0.16, 0.17)), Vector((-0.16, 0.16, 0.17))]
    cam_close = setup_camera("Cam_Closeup", cpts, 20, -28, 1.06)
    render_setup(sc, -0.25)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + ".blend"))
    allc = [kit, hero, scl]
    if DO_RENDER:
        jobs = [("hero", cam_hero, "preview-hero-3q.png", [hero]), ("scale", cam_scale, "preview-scale-figure.png", [scl]),
                ("close", cam_close, "preview-closeup-rings.png", [hero])]
        for key, cam, fn, on in jobs:
            if not ONLY or key in ONLY: render_to(sc, cam, os.path.join(REN, fn), on, allc)
    if DO_EXPORT:
        sc.cycles.samples = 4
        kit.hide_render = False; hero.hide_render = True; scl.hide_render = True
        report["textures"] = {o.name: bake_object(sc, o, o.name) for o in (crown, plinth)}
        report["exports"] = {"crown": export_single(crown, os.path.join(EXP, "regalia-crown-of-rings")),
                             "plinth": export_single(plinth, os.path.join(EXP, "regalia-crown-plinth")),
                             "set": export_objs([root, plinth, crown], os.path.join(EXP, "regalia-crown-of-rings-set"))}
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, KIT + "-baked-export.blend"), copy=True)
    with open(os.path.join(ROOT, "build_report.json"), "w") as f: json.dump(report, f, indent=2)
    print("REPORT_JSON", json.dumps(report))

if __name__ == "__main__":
    main()
