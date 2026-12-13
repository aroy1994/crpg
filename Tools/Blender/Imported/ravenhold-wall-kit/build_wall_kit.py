"""
Ravenhold Wall Kit - Blender build script, v2 POLISH PASS (Sheet 2, ravenhold-wall-kit-01.png)
Personal CRPG concept work for Anthony Roy (polish pass approved via Wesley 2026-12-12).

Run (headless):
  /workspace/tools/blender --threads 4 --background --factory-startup --python build_wall_kit.py -- [--render] [--export] [--quick]

Grid / snapping (1 Blender unit = 1 m; Unity 1:1; exported Y-up)
  * Base grid 4.0 m. ravenhold_wall_straight is a 2-grid (8.0 m) run (X -4..+4); the
    rock-outcrop wall and the parapet module are 1-grid (4.0 m, X -2..+2).
  * Wall thickness 2.0 m (Y -1..+1). Walkway paving top Z 4.53 (structural walkway Z 4.5).
  * Merlon rhythm: period 4/3 m (3 merlons per 4 m grid, 0.80 m merlon / 0.533 m embrasure),
    half-embrasure at every module end, so the rhythm is continuous across any seam.
  * Outer face -Y, inner face +Y. Wall pivot = footprint centre on the ground.
  * Inner curb on the straight wall has a 2.2 m stair-entry gap at local X +1.8..+4.0
    (paved flush). ravenhold_wall_stair uses the host wall pivot and lands exactly in that gap.
  * Attachment pieces (stair, buttress, parapet) share the HOST wall pivot; parapet adds Z +4.5
    when capping the body-only rock-outcrop wall.
  * Corner tower pivot = tower centre; tower faces at +-2.5 m; a wall's pivot sits
    2.5 + L/2 from tower centre (6.5 m for the 8 m wall, 4.5 m for a 4 m wall).
"""
import bpy, bmesh, sys, os, json, math, random
from math import radians
from mathutils import Vector, Euler, Matrix, noise

ROOT = os.path.dirname(os.path.abspath(__file__))
EXP = os.path.join(ROOT, "exports")
REN = os.path.join(ROOT, "renders")
TEX = os.path.join(EXP, "textures")
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DO_RENDER = "--render" in argv
DO_EXPORT = "--export" in argv
QUICK = "--quick" in argv

GRID = 4.0
WALL_LEN = 8.0
HT = 1.0
WALK = 4.5
TOWER_H = 7.0
TH = 2.5
MERLON_P = 4.0 / 3.0
MERLON_W = 0.80
GAP0 = WALL_LEN / 2 - 2.2   # curb gap start (local X) on the straight wall
TINY = 1e-6                  # m^2, near-zero-area triangle threshold

random.seed(7)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0
    return sc

# ---------------------------------------------------------------- material node helpers
def sock(sockets, ident):
    for s in sockets:
        if s.identifier == ident: return s
    raise KeyError(ident)

def mix(nt, fac, a, b, blend='MIX'):
    m = nt.nodes.new("ShaderNodeMix"); m.data_type = 'RGBA'; m.blend_type = blend
    if isinstance(fac, float): sock(m.inputs, "Factor_Float").default_value = fac
    else: nt.links.new(fac, sock(m.inputs, "Factor_Float"))
    for s_, v in (("A_Color", a), ("B_Color", b)):
        if isinstance(v, tuple): sock(m.inputs, s_).default_value = v + (1,) if len(v) == 3 else v
        else: nt.links.new(v, sock(m.inputs, s_))
    return sock(m.outputs, "Result_Color")

def maprange(nt, val, a, b, c=0.0, d=1.0):
    n = nt.nodes.new("ShaderNodeMapRange"); n.clamp = True
    nt.links.new(val, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b
    n.inputs[3].default_value = c; n.inputs[4].default_value = d
    return n.outputs[0]

def math_(nt, op, a, b=None, clamp=False):
    n = nt.nodes.new("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
    for i, v in enumerate((a, b)):
        if v is None: continue
        if isinstance(v, (int, float)): n.inputs[i].default_value = v
        else: nt.links.new(v, n.inputs[i])
    return n.outputs[0]

def gray(nt, val):
    c = nt.nodes.new("ShaderNodeCombineColor")
    for i in range(3): nt.links.new(val, c.inputs[i])
    return c.outputs[0]

def new_mat(name):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; return m, nt, nt.nodes["Principled BSDF"]

def add_ao_moss(nt, col, moss_amt=1.0, ao_min=0.5):
    tc = nt.nodes.new("ShaderNodeTexCoord"); geo = nt.nodes.new("ShaderNodeNewGeometry")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(tc.outputs["Object"], sep.inputs[0])
    low = maprange(nt, sep.outputs["Z"], 1.2, 0.0, 0.0, 1.0)
    sepn = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(geo.outputs["Normal"], sepn.inputs[0])
    up = maprange(nt, sepn.outputs["Z"], 0.7, 1.0, 0.0, 0.4)
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 2.4; nz.inputs["Detail"].default_value = 8.0
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    patch = maprange(nt, nz.outputs["Fac"], 0.47, 0.62, 0.0, 1.0)
    f = math_(nt, 'MULTIPLY', math_(nt, 'ADD', low, up, True), patch, True)
    f = math_(nt, 'MULTIPLY', f, 0.75 * moss_amt)
    col = mix(nt, f, col, (0.040, 0.056, 0.022))
    edge = maprange(nt, geo.outputs["Pointiness"], 0.53, 0.62, 0.0, 0.25)
    col = mix(nt, edge, col, (0.15, 0.16, 0.17))
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion"); ao.only_local = True; ao.samples = 8
    ao.inputs["Distance"].default_value = 0.6
    col = mix(nt, 1.0, col, gray(nt, maprange(nt, ao.outputs["AO"], 0.0, 1.0, ao_min, 1.0)), 'MULTIPLY')
    return col

def slate_mat(name, c1, c2, mortar, bw, rh, tint=(1.0, 1.0, 1.0), moss_amt=1.0, flag=False):
    """Rough-cut weathered dark slate: noise-distorted coursed blocks with squashed every-3rd row
    (irregular coursing), per-block value variation, Voronoi chip facets, grain, mortar relief."""
    m, nt, bsdf = new_mat(name)
    uv = nt.nodes.new("ShaderNodeUVMap"); uv.uv_map = "BoxUV"
    dn = nt.nodes.new("ShaderNodeTexNoise"); dn.inputs["Scale"].default_value = 1.6; dn.inputs["Detail"].default_value = 3.0
    nt.links.new(uv.outputs[0], dn.inputs["Vector"])
    off = nt.nodes.new("ShaderNodeVectorMath"); off.operation = 'SUBTRACT'
    nt.links.new(dn.outputs["Color"], off.inputs[0]); off.inputs[1].default_value = (0.5, 0.5, 0.5)
    sc_ = nt.nodes.new("ShaderNodeVectorMath"); sc_.operation = 'SCALE'; sc_.inputs["Scale"].default_value = 0.11
    nt.links.new(off.outputs[0], sc_.inputs[0])
    dv = nt.nodes.new("ShaderNodeVectorMath"); dv.operation = 'ADD'
    nt.links.new(uv.outputs[0], dv.inputs[0]); nt.links.new(sc_.outputs[0], dv.inputs[1])
    br = nt.nodes.new("ShaderNodeTexBrick"); nt.links.new(dv.outputs[0], br.inputs["Vector"])
    br.offset = 0.5; br.offset_frequency = 2
    if not flag: br.squash = 0.62; br.squash_frequency = 3
    br.inputs["Color1"].default_value = c1 + (1,); br.inputs["Color2"].default_value = c2 + (1,)
    br.inputs["Mortar"].default_value = mortar + (1,)
    br.inputs["Scale"].default_value = 1.0; br.inputs["Mortar Size"].default_value = 0.035
    br.inputs["Mortar Smooth"].default_value = 0.5; br.inputs["Bias"].default_value = 0.0
    br.inputs["Brick Width"].default_value = bw; br.inputs["Row Height"].default_value = rh
    vo = nt.nodes.new("ShaderNodeTexVoronoi"); vo.inputs["Scale"].default_value = 3.2
    nt.links.new(dv.outputs[0], vo.inputs["Vector"])
    chip = maprange(nt, vo.outputs["Distance"], 0.0, 0.6, 0.86, 1.08)
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mn = nt.nodes.new("ShaderNodeTexNoise"); mn.inputs["Scale"].default_value = 0.9; mn.inputs["Detail"].default_value = 5.0
    nt.links.new(tc.outputs["Object"], mn.inputs["Vector"])
    mottle = maprange(nt, mn.outputs["Fac"], 0.3, 0.7, 0.72, 1.18)
    gn = nt.nodes.new("ShaderNodeTexNoise"); gn.inputs["Scale"].default_value = 26.0; gn.inputs["Detail"].default_value = 4.0
    nt.links.new(dv.outputs[0], gn.inputs["Vector"])
    grain = maprange(nt, gn.outputs["Fac"], 0.3, 0.7, 0.85, 1.12)
    v = math_(nt, 'MULTIPLY', math_(nt, 'MULTIPLY', chip, mottle), grain)
    col = mix(nt, 1.0, br.outputs["Color"], gray(nt, v), 'MULTIPLY')
    col = mix(nt, 1.0, col, tint, 'MULTIPLY')
    col = add_ao_moss(nt, col, moss_amt)
    nt.links.new(col, bsdf.inputs["Base Color"])
    nt.links.new(maprange(nt, br.outputs["Fac"], 0.0, 1.0, 0.82, 0.97), bsdf.inputs["Roughness"])
    # height: mortar grooves + pillowed block edges + chip relief + grain
    mort = maprange(nt, br.outputs["Fac"], 0.0, 1.0, 1.0, 0.0)
    h = math_(nt, 'ADD', mort, math_(nt, 'MULTIPLY', vo.outputs["Distance"], 0.18))
    h = math_(nt, 'ADD', h, math_(nt, 'MULTIPLY', gn.outputs["Fac"], 0.10))
    bump = nt.nodes.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.75
    bump.inputs["Distance"].default_value = 0.05
    nt.links.new(h, bump.inputs["Height"]); nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m

def rock_mat():
    m, nt, bsdf = new_mat("M_Rock_Crag")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 1.4; nz.inputs["Detail"].default_value = 7.0
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    col = mix(nt, maprange(nt, nz.outputs["Fac"], 0.35, 0.65), (0.022, 0.024, 0.027), (0.060, 0.064, 0.068))
    st = nt.nodes.new("ShaderNodeTexWave"); st.wave_type = 'BANDS'; st.bands_direction = 'Z'
    st.inputs["Scale"].default_value = 1.3; st.inputs["Distortion"].default_value = 4.0; st.inputs["Detail"].default_value = 4.0
    nt.links.new(tc.outputs["Object"], st.inputs["Vector"])
    col = mix(nt, 1.0, col, gray(nt, maprange(nt, st.outputs["Fac"], 0.0, 1.0, 0.98, 1.0)), 'MULTIPLY')
    col = add_ao_moss(nt, col, 1.2, 0.4)
    nt.links.new(col, bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.92
    gn = nt.nodes.new("ShaderNodeTexNoise"); gn.inputs["Scale"].default_value = 6.0; gn.inputs["Detail"].default_value = 8.0
    nt.links.new(tc.outputs["Object"], gn.inputs["Vector"])
    bump = nt.nodes.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.55; bump.inputs["Distance"].default_value = 0.08
    nt.links.new(math_(nt, 'ADD', gn.outputs["Fac"], math_(nt, 'MULTIPLY', st.outputs["Fac"], 0.08)), bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m

def earth_mat():
    m, nt, bsdf = new_mat("M_Earth_Moss")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 2.5; nz.inputs["Detail"].default_value = 8.0
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    col = mix(nt, maprange(nt, nz.outputs["Fac"], 0.42, 0.6), (0.032, 0.024, 0.016), (0.036, 0.052, 0.020))
    gn = nt.nodes.new("ShaderNodeTexNoise"); gn.inputs["Scale"].default_value = 14.0; gn.inputs["Detail"].default_value = 6.0
    nt.links.new(tc.outputs["Object"], gn.inputs["Vector"])
    col = mix(nt, 1.0, col, gray(nt, maprange(nt, gn.outputs["Fac"], 0.3, 0.7, 0.7, 1.25)), 'MULTIPLY')
    nt.links.new(col, bsdf.inputs["Base Color"]); bsdf.inputs["Roughness"].default_value = 0.97
    bump = nt.nodes.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.6; bump.inputs["Distance"].default_value = 0.05
    nt.links.new(gn.outputs["Fac"], bump.inputs["Height"]); nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m

def simple_mat(name, color, rough, metal=0.0, wood=False):
    m, nt, bsdf = new_mat(name)
    if wood:
        tc = nt.nodes.new("ShaderNodeTexCoord")
        w = nt.nodes.new("ShaderNodeTexWave"); w.wave_type = 'BANDS'; w.bands_direction = 'X'
        w.inputs["Scale"].default_value = 3.0; w.inputs["Distortion"].default_value = 6.0; w.inputs["Detail"].default_value = 3.0
        nt.links.new(tc.outputs["Object"], w.inputs["Vector"])
        col = mix(nt, 1.0, color, gray(nt, maprange(nt, w.outputs["Fac"], 0.0, 1.0, 0.65, 1.15)), 'MULTIPLY')
        nt.links.new(col, bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = color + (1,)
    bsdf.inputs["Roughness"].default_value = rough; bsdf.inputs["Metallic"].default_value = metal
    return m

def build_materials():
    M = {}
    M["stone"] = slate_mat("M_Stone_DarkSlate", (0.030, 0.033, 0.037), (0.088, 0.093, 0.100),
                           (0.012, 0.012, 0.012), 0.95, 0.44, tint=(0.95, 0.98, 1.03))
    M["cope"] = slate_mat("M_Stone_BlueGreyFlag", (0.050, 0.058, 0.070), (0.105, 0.118, 0.135),
                          (0.016, 0.017, 0.018), 0.92, 0.92, tint=(0.92, 0.98, 1.06), moss_amt=0.5, flag=True)
    M["rock"] = rock_mat()
    M["earth"] = earth_mat()
    M["timber"] = simple_mat("M_Timber_Weathered", (0.065, 0.044, 0.028), 0.8, wood=True)
    M["iron"] = simple_mat("M_Iron_Dark", (0.040, 0.040, 0.043), 0.55, metal=0.85)
    M["void"] = simple_mat("M_Slit_Void", (0.010, 0.010, 0.011), 0.95)
    M["figure"] = simple_mat("M_ScaleFigure", (0.030, 0.030, 0.033), 0.7)
    M["floor"] = simple_mat("M_Backdrop_MidGrey", (0.20, 0.20, 0.20), 1.0)
    return M

# ---------------------------------------------------------------- geometry helpers
def mesh_obj(name, verts, faces, mat, bevel=0.05, coll=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces); me.update()
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me)
    (coll or bpy.context.scene.collection).objects.link(ob)
    ob.data.materials.append(mat)
    if bevel:
        b = ob.modifiers.new("Bevel", 'BEVEL'); b.width = bevel; b.segments = 1
        b.limit_method = 'ANGLE'; b.angle_limit = radians(35); b.profile = 0.5
    return ob

def frustum(name, b, t, z0, z1, mat, bevel=0.04, coll=None):
    """b,t = (xmin,xmax,ymin,ymax) bottom and top rectangles."""
    v = [(b[0], b[2], z0), (b[1], b[2], z0), (b[1], b[3], z0), (b[0], b[3], z0),
         (t[0], t[2], z1), (t[1], t[2], z1), (t[1], t[3], z1), (t[0], t[3], z1)]
    f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    return mesh_obj(name, v, f, mat, bevel, coll)

def box(name, x0, x1, y0, y1, z0, z1, mat, bevel=0.05, coll=None):
    r = (x0, x1, y0, y1)
    return frustum(name, r, r, z0, z1, mat, bevel, coll)

def prism(name, profile, a0, a1, mat, axis='Y', bevel=0.05, coll=None):
    """Extrude a 2D profile. axis='Y': profile in (x,z) extruded y a0..a1.
       axis='X': profile in (y,z) extruded x a0..a1."""
    n = len(profile)
    if axis == 'Y':
        v = [(p[0], a0, p[1]) for p in profile] + [(p[0], a1, p[1]) for p in profile]
    else:
        v = [(a0, p[0], p[1]) for p in profile] + [(a1, p[0], p[1]) for p in profile]
    f = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    for i in range(n):
        j = (i + 1) % n
        f.append((i, j, n + j, n + i))
    return mesh_obj(name, v, f, mat, bevel, coll)

def cylinder(name, center, r, length, axis, mat, segs=12, coll=None):
    cx, cy, cz = center
    v = []
    for end in (-0.5, 0.5):
        for k in range(segs):
            a = 2 * math.pi * k / segs
            u, w = r * math.cos(a), r * math.sin(a)
            if axis == 'X': v.append((cx + end * length, cy + u, cz + w))
            else: v.append((cx + u, cy + end * length, cz + w))
    f = [tuple(range(segs)), tuple(range(2 * segs - 1, segs - 1, -1))]
    for k in range(segs):
        j = (k + 1) % segs
        f.append((k, j, segs + j, segs + k))
    return mesh_obj(name, v, f, mat, 0, coll)


CRAG_MAX_Z = 4.30   # C1: crag capped below the 4.5 m walkway (hard limit 4.4 m)
CRAG_MAX_X = 1.78   # C1: crag stays inside the X +-2.0 snap planes and tapers (no flat cut end faces)

# (cx, cy, half_x, half_y, height, lean_x, lean_y): jagged slate blades, tallest at centre,
# stepping down toward both module ends.
CRAG_BLADES = [
    (0.00, -1.60, 1.72, 1.20, 1.90, 0.00, -0.10),
    (-0.55, -1.30, 0.72, 0.70, 3.85, -0.12, -0.18),
    (0.38, -1.22, 0.78, 0.72, 4.30, 0.12, -0.12),
    (1.10, -1.42, 0.58, 0.62, 2.85, 0.22, -0.22),
    (-1.25, -1.50, 0.50, 0.60, 2.30, -0.18, -0.22),
    (-0.05, -2.20, 0.72, 0.60, 2.45, 0.00, -0.40),
    (-0.90, -2.50, 0.58, 0.50, 1.55, -0.10, -0.32),
    (0.92, -2.55, 0.58, 0.50, 1.75, 0.12, -0.32),
    (1.45, -2.15, 0.33, 0.45, 1.10, 0.10, -0.12),
    (-1.50, -2.35, 0.33, 0.45, 0.95, -0.10, -0.12),
]

def crag(name, mat, coll=None):
    """C1 crag: one cohesive solid built as the exact boolean UNION of faceted convex slate blades
    (sharp chisel tops, tilted outward, tallest at centre and stepping down toward the ends).
    Every point is kept at Z <= 4.30 and |X| <= 1.78, so nothing is sliced at the snap planes."""
    rnd = random.Random(1201)
    obs = []
    for k, (cx, cy, hx, hy, h, lx, ly) in enumerate(CRAG_BLADES):
        pts = []
        for ring, (zf, sc, n) in enumerate(((-0.3 / h, 1.0, 9), (0.0, 1.0, 7), (0.45, 0.82, 6), (0.80, 0.52, 4))):
            for i in range(n):
                ang = 2 * math.pi * (i + rnd.uniform(-0.3, 0.3)) / n
                z = max(-0.3, zf * h)
                j = rnd.uniform(0.8, 1.08)
                x = cx + math.cos(ang) * hx * sc * j + lx * max(0.0, z) / h
                y = cy + math.sin(ang) * hy * sc * j + ly * max(0.0, z) / h
                pts.append((x, y, z + rnd.uniform(-0.08, 0.08) * h * (ring > 1)))
        for i in range(2):
            pts.append((cx + lx + (0.38 if i else -0.38) * hx * rnd.uniform(0.6, 1.0), cy + ly + rnd.uniform(-0.15, 0.15), h * (1.0 - 0.10 * i)))
        pts = [(max(-CRAG_MAX_X, min(CRAG_MAX_X, x)), min(0.80, y), max(-0.3, min(CRAG_MAX_Z, z))) for x, y, z in pts]
        bm = bmesh.new()
        vs = [bm.verts.new(p) for p in pts]
        res = bmesh.ops.convex_hull(bm, input=vs)
        dead = list({g for g in res["geom_interior"] + res["geom_unused"] if isinstance(g, bmesh.types.BMVert)})
        if dead: bmesh.ops.delete(bm, geom=dead, context='VERTS')
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        me = bpy.data.meshes.new(name + "_b%d" % k); bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o)
        obs.append(o)
    base = obs[0]
    cc = bpy.data.collections.new(name + "_blades"); bpy.context.scene.collection.children.link(cc)
    for o in obs[1:]:
        bpy.context.scene.collection.objects.unlink(o); cc.objects.link(o)
    m = base.modifiers.new("Union", 'BOOLEAN'); m.operation = 'UNION'; m.operand_type = 'COLLECTION'
    m.collection = cc; m.solver = 'EXACT'
    select_only([base]); bpy.ops.object.convert(target='MESH')
    for o in obs[1:]: bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(cc)
    base.name = name; base.data.materials.clear(); base.data.materials.append(mat)
    if coll is not None:
        for c in base.users_collection: c.objects.unlink(base)
        coll.objects.link(base)
    return base


def ground_patch(name, cx, cy, rx, ry, mat, seed=1, xclamp=None, segs=18, coll=None):
    """Low domed earth/moss grounding patch (edge Z 0.006, centre Z 0.04)."""
    rnd = random.Random(seed)
    v = [(cx, cy, 0.04)]
    for ring, (sc, z) in enumerate(((0.62, 0.032), (1.0, 0.006))):
        for k in range(segs):
            a = 2 * math.pi * k / segs
            j = rnd.uniform(0.78, 1.06) if ring else rnd.uniform(0.85, 1.0)
            x = cx + math.cos(a) * rx * sc * j; y = cy + math.sin(a) * ry * sc * j
            if xclamp is not None: x = max(-xclamp, min(xclamp, x))
            v.append((x, y, z))
    f = []
    for k in range(segs):
        k1 = (k + 1) % segs
        f.append((0, 1 + k, 1 + k1))
        f.append((1 + k, 1 + segs + k, 1 + segs + k1, 1 + k1))
    return mesh_obj(name, v, f, mat, 0, coll)

def count_tiny(me):
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    n = sum(1 for f in bm.faces if f.calc_area() < TINY)
    bm.free(); return n

def clean_mesh(ob):
    """Mesh hygiene: dissolve degenerate geometry and collinear valence-2 verts, beauty-triangulate,
    then remove any remaining near-zero-area triangles (collapse a micro edge, or flip the long edge
    of a collinear sliver). Returns (before, after) near-zero-area triangle counts."""
    me = ob.data
    before = count_tiny(me)
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=1e-4)
    col = []
    for v in bm.verts:
        if len(v.link_edges) == 2 and len(v.link_faces) >= 1:
            a, b = [e.other_vert(v).co - v.co for e in v.link_edges]
            if a.length > 1e-9 and b.length > 1e-9 and a.normalized().dot(b.normalized()) < -0.99999:
                col.append(v)
    if col: bmesh.ops.dissolve_verts(bm, verts=col)
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')
    for it in range(12):
        tiny = [f for f in bm.faces if f.is_valid and f.calc_area() < TINY]
        if not tiny: break
        for f in tiny:
            if not f.is_valid: continue
            es = sorted(f.edges, key=lambda e: e.calc_length())
            if es[0].calc_length() < 2e-3:
                bmesh.ops.collapse(bm, edges=[es[0]])
            elif len(es[-1].link_faces) == 2:
                bmesh.ops.rotate_edges(bm, edges=[es[-1]], use_ccw=False)
        bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=1e-5)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    loose = [v for v in bm.verts if not v.link_faces]
    if loose: bmesh.ops.delete(bm, geom=loose, context='VERTS')
    bm.to_mesh(me); bm.free()
    return before, count_tiny(me)

def select_only(objs, active=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = active or objs[0]

def box_uv(me):
    """World-scaled planar projection by dominant normal -> 'BoxUV' (drives procedural masonry)."""
    bm = bmesh.new(); bm.from_mesh(me)
    lay = bm.loops.layers.uv.new("BoxUV")
    for f in bm.faces:
        n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = l.vert.co
            if ax == 0: uv = (p.y * (1 if n.x > 0 else -1), p.z)
            elif ax == 1: uv = (p.x * (-1 if n.y > 0 else 1), p.z)
            else: uv = (p.x, p.y)
            l[lay].uv = uv
    bm.to_mesh(me); bm.free()

def finalize(name, parts, cutters=(), transfer=False):
    """Boolean cutters -> apply modifiers -> join -> mesh hygiene -> UVs -> flat shading."""
    cc = None
    if cutters:
        cc = bpy.data.collections.new(name + "_cutters"); bpy.context.scene.collection.children.link(cc)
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
    for c in cutters: bpy.data.objects.remove(c, do_unlink=True)
    if cc: bpy.data.collections.remove(cc)
    ob["tiny_before"], ob["tiny_after"] = clean_mesh(ob)
    for p in ob.data.polygons: p.use_smooth = False
    ob.data.uv_layers.new(name="UVMap")
    select_only([ob]); bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=radians(60), island_margin=0.012, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    box_uv(ob.data)
    ob.data.uv_layers["UVMap"].active = True; ob.data.uv_layers["UVMap"].active_render = True
    return ob

def tris(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)

# ---------------------------------------------------------------- shared sub-assemblies
def parapet_parts(M, z0, x0, x1, pre="par"):
    """Outer crenellated parapet on the -Y edge; z0 = walkway level. Merlon period 4/3 m."""
    P = []
    P.append(frustum(pre + "_corbel", (x0, x1, -1.02, -0.55), (x0, x1, -1.14, -0.55), z0 - 0.34, z0, M["cope"], 0.03))
    P.append(box(pre + "_sill", x0, x1, -1.04, -0.50, z0, z0 + 0.60, M["stone"], 0.04))
    P.append(frustum(pre + "_sillcap", (x0, x1, -1.09, -0.45), (x0, x1, -1.03, -0.51), z0 + 0.58, z0 + 0.70, M["cope"], 0.02))
    n = int(round((x1 - x0) / MERLON_P)); hw = MERLON_W / 2
    for i in range(n):
        c = x0 + MERLON_P / 2 + MERLON_P * i
        P.append(box(pre + "_merlon%d" % i, c - hw, c + hw, -1.04, -0.50, z0 + 0.70, z0 + 1.42, M["stone"], 0.04))
        P.append(frustum(pre + "_mcap%d" % i, (c - hw - 0.06, c + hw + 0.06, -1.10, -0.44), (c - hw + 0.1, c + hw - 0.1, -0.92, -0.62),
                         z0 + 1.40, z0 + 1.56, M["cope"], 0.02))
    return P

def wall_body_parts(M, pre, L, plinth=True, curb_gap=False):
    hx = L / 2; P = []
    if plinth:
        P.append(frustum(pre + "_plinth", (-hx, hx, -1.26, 1.26), (-hx, hx, -1.02, 1.02), 0.0, 0.75, M["stone"], 0.04))
    P.append(box(pre + "_body", -hx + 0.01, hx - 0.01, -HT, HT, 0.0, WALK, M["stone"], 0.05))  # 1 cm end inset
    P.append(box(pre + "_course", -hx, hx, -1.07, 1.07, 2.55, 2.80, M["cope"], 0.035))
    P.append(box(pre + "_paving", -hx, hx, -0.50, 0.64, WALK - 0.08, WALK + 0.03, M["cope"], 0.0))
    c1 = (GAP0 if curb_gap else hx)
    P.append(box(pre + "_curb", -hx, c1, 0.64, 1.04, WALK, WALK + 0.42, M["stone"], 0.035))
    P.append(frustum(pre + "_curbcap", (-hx, c1, 0.60, 1.09), (-hx, c1, 0.68, 1.01), WALK + 0.40, WALK + 0.50, M["cope"], 0.02))
    if curb_gap:
        P.append(box(pre + "_gappave", GAP0, hx, 0.64, 1.02, WALK - 0.08, WALK + 0.03, M["cope"], 0.0))
    P.append(frustum(pre + "_innercorbel", (-hx, hx, 1.0, 1.02), (-hx, hx, 1.0, 1.12), WALK - 0.34, WALK, M["cope"], 0.03))
    return P

# ---------------------------------------------------------------- the 6 kit pieces
def build_wall_straight(M):
    hx = WALL_LEN / 2
    P = wall_body_parts(M, "ws", WALL_LEN, curb_gap=True) + parapet_parts(M, WALK, -hx, hx, pre="ws")
    return finalize("ravenhold_wall_straight", P)

def build_parapet(M):
    return finalize("ravenhold_parapet_crenellated", parapet_parts(M, 0.0, -GRID / 2, GRID / 2, pre="pc"))

def build_corner_tower(M):
    P = []
    P.append(frustum("ct_plinth", (-3.15, 3.15, -3.15, 3.15), (-2.62, 2.62, -2.62, 2.62), 0.0, 1.0, M["stone"], 0.05))
    P.append(box("ct_step", -2.66, 2.66, -2.66, 2.66, 0.95, 1.18, M["cope"], 0.035))
    body = box("ct_body", -TH, TH, -TH, TH, 0.0, TOWER_H, M["stone"], 0.05); body["cut"] = True; P.append(body)
    P.append(box("ct_course", -2.58, 2.58, -2.58, 2.58, 3.80, 4.05, M["cope"], 0.035))
    P.append(frustum("ct_corbel", (-2.5, 2.5, -2.5, 2.5), (-2.68, 2.68, -2.68, 2.68), 6.60, TOWER_H, M["cope"], 0.03))
    z0 = TOWER_H; s, i_ = 2.64, 2.14
    P.append(box("ct_sillS", -s, s, -s, -i_, z0, z0 + 0.62, M["stone"], 0.04))
    P.append(box("ct_sillN", -s, s, i_, s, z0, z0 + 0.62, M["stone"], 0.04))
    P.append(box("ct_sillW", -s, -i_, -i_, i_, z0, z0 + 0.62, M["stone"], 0.04))
    P.append(box("ct_sillE", i_, s, -i_, i_, z0, z0 + 0.62, M["stone"], 0.04))
    e = 0.05
    for nm, r in (("S", (-s - e, s + e, -s - e, -i_ + e)), ("N", (-s - e, s + e, i_ - e, s + e)),
                  ("W", (-s - e, -i_ + e, -i_ + e, i_ - e)), ("E", (i_ - e, s + e, -i_ + e, i_ - e))):
        P.append(box("ct_cap" + nm, r[0], r[1], r[2], r[3], z0 + 0.60, z0 + 0.72, M["cope"], 0.02))
    m0, m1 = z0 + 0.72, z0 + 1.42
    k = 0
    for sx in (-1, 1):
        for sy in (-1, 1):
            xa, xb = sorted((sx * s, sx * 1.62)); ya, yb = sorted((sy * s, sy * 1.62))
            P.append(box("ct_mc%d" % k, xa, xb, ya, yb, m0, m1, M["stone"], 0.045))
            P.append(frustum("ct_mcc%d" % k, (xa - 0.06, xb + 0.06, ya - 0.06, yb + 0.06), (xa + 0.14, xb - 0.14, ya + 0.14, yb - 0.14), m1 - 0.02, m1 + 0.16, M["cope"], 0.02))
            k += 1
    for nm, (xa, xb, ya, yb) in (("S", (-0.5, 0.5, -s, -i_)), ("N", (-0.5, 0.5, i_, s)), ("W", (-s, -i_, -0.5, 0.5)), ("E", (i_, s, -0.5, 0.5))):
        P.append(box("ct_mm" + nm, xa, xb, ya, yb, m0, m1, M["stone"], 0.045))
        P.append(frustum("ct_mmc" + nm, (xa - 0.06, xb + 0.06, ya - 0.06, yb + 0.06), (xa + 0.14, xb - 0.14, ya + 0.14, yb - 0.14), m1 - 0.02, m1 + 0.16, M["cope"], 0.02))
    P.append(box("ct_deck", -i_, i_, -i_, i_, z0 - 0.08, z0 + 0.03, M["cope"], 0.0))
    P.append(box("ct_hatchframe", 0.55, 1.55, 0.55, 1.55, z0 + 0.0, z0 + 0.06, M["iron"], 0.01))
    P.append(box("ct_hatch", 0.62, 1.48, 0.62, 1.48, z0 + 0.02, z0 + 0.09, M["timber"], 0.015))
    # cutters: arrow slits (void) and arched walkway doors (timber)
    C = []
    for c in (-1.6, 1.6):
        C.append(box("cut_sS%g" % c, c - 0.11, c + 0.11, -2.9, -2.22, 1.75, 3.0, M["void"], 0))
        C.append(box("cut_sW%g" % c, -2.9, -2.22, c - 0.11, c + 0.11, 1.75, 3.0, M["void"], 0))
        C.append(box("cut_sE%g" % c, 2.22, 2.9, c - 0.11, c + 0.11, 1.75, 3.0, M["void"], 0))
        C.append(box("cut_sN%g" % c, c - 0.11, c + 0.11, 2.22, 2.9, 1.75, 3.0, M["void"], 0))
    C.append(box("cut_uS", -0.12, 0.12, -2.9, -2.22, 4.6, 5.9, M["void"], 0))
    C.append(box("cut_uW", -2.9, -2.22, -0.12, 0.12, 4.6, 5.9, M["void"], 0))
    C.append(box("cut_dE", 2.2, 2.9, -0.48, 0.48, WALK + 0.02, 5.85, M["timber"], 0))
    C.append(cylinder("cut_dEa", (2.55, 0, 5.85), 0.48, 0.7, 'X', M["timber"]))
    C.append(box("cut_dN", -0.48, 0.48, 2.2, 2.9, WALK + 0.02, 5.85, M["timber"], 0))
    C.append(cylinder("cut_dNa", (0, 2.55, 5.85), 0.48, 0.7, 'Y', M["timber"]))
    return finalize("ravenhold_corner_tower", P, C, transfer=True)

STAIR = dict(rise=0.30, run=0.40, n=14, x0=-3.2, xl=2.4, xe=3.8, y0=0.98, y1=2.50)

def build_wall_stair(M):
    """14 risers to Z 4.2 + a 1.4 m landing at walkway height (Z 4.5, paved top 4.53) that sits in the
    host wall's curb gap (local X +1.8..+4.0). Side wall with stepped merlons along the flight and landing."""
    S = STAIR; rise, run, n, x0, xl, xe, y0, y1 = S["rise"], S["run"], S["n"], S["x0"], S["xl"], S["xe"], S["y0"], S["y1"]
    prof = [(x0, 0.0)]
    for i in range(n):
        xa = x0 + i * run; z = (i + 1) * rise
        prof += [(xa, z), (xa + run, z)]
    prof += [(xl, WALK), (xe, WALK), (xe, 0.0)]
    core = prism("st_core", prof, y0, y1, M["stone"], 'Y', 0.03); core["cut"] = True
    P = [core]
    for i in range(n):
        xa = x0 + i * run; z = (i + 1) * rise
        P.append(box("st_tread%d" % i, xa - 0.05, xa + run, y0, y1 + 0.04, z - 0.12, z + 0.025, M["cope"], 0.02))
    P.append(box("st_landing", xl - 0.05, xe, y0, y1 + 0.04, WALK - 0.12, WALK + 0.03, M["cope"], 0.02))
    line = lambda x: 1.2 + (x - x0) * (rise / run)       # side-wall top = nosing line + 0.9 m
    top_l = WALK + 0.9
    rail = [(x0, 0.0), (xe, 0.0), (xe, top_l), (xl, top_l), (x0, line(x0))]
    r = prism("st_rail", rail, y1, y1 + 0.34, M["stone"], 'Y', 0.035); r["cut"] = True; P.append(r)
    cap = [(x0 - 0.04, line(x0) - 0.06), (xl, top_l - 0.06), (xe + 0.04, top_l - 0.06),
           (xe + 0.04, top_l + 0.10), (xl, top_l + 0.10), (x0 - 0.04, line(x0) + 0.10)]
    P.append(prism("st_railcap", cap, y1 - 0.05, y1 + 0.39, M["cope"], 'Y', 0.02))
    # stepped merlons on the stair side (flight + landing)
    k = 0; xa = x0 + 0.5
    while xa + 0.6 <= xl - 0.15:
        zb = line(xa) + 0.05; zt = line(xa + 0.6) + 0.10 + 0.62
        P.append(box("st_merlon%d" % k, xa, xa + 0.6, y1, y1 + 0.34, zb, zt, M["stone"], 0.035))
        P.append(frustum("st_mcap%d" % k, (xa - 0.05, xa + 0.65, y1 - 0.05, y1 + 0.39), (xa + 0.08, xa + 0.52, y1 + 0.06, y1 + 0.28), zt - 0.02, zt + 0.13, M["cope"], 0.015))
        xa += 1.25; k += 1
    for xa in (xl + 0.15, xe - 0.6):
        zb = top_l + 0.08; zt = zb + 0.66
        P.append(box("st_merlon%d" % k, xa, xa + 0.6, y1, y1 + 0.34, zb, zt, M["stone"], 0.035))
        P.append(frustum("st_mcap%d" % k, (xa - 0.05, xa + 0.65, y1 - 0.05, y1 + 0.39), (xa + 0.08, xa + 0.52, y1 + 0.06, y1 + 0.28), zt - 0.02, zt + 0.13, M["cope"], 0.015))
        k += 1
    P.append(frustum("st_foot", (x0 - 0.15, x0 + 0.5, y0, y1 + 0.5), (x0 - 0.05, x0 + 0.4, y0, y1 + 0.4), 0.0, 0.25, M["cope"], 0.03))
    C = [box("cut_arch", 0.7, 2.3, 0.8, 3.0, -0.2, 1.4, M["stone"], 0),
         cylinder("cut_archtop", (1.5, 1.9, 1.4), 0.8, 2.2, 'Y', M["stone"], segs=14)]
    return finalize("ravenhold_wall_stair", P, C, transfer=False)

def build_buttress(M):
    P = []
    P.append(frustum("bt_foot", (-1.05, 1.05, -2.95, -0.9), (-0.95, 0.95, -2.85, -0.9), 0.0, 0.35, M["cope"], 0.03))
    low = [(-0.9, 0.0), (-2.65, 0.0), (-2.65, 1.75), (-2.05, 2.35), (-0.9, 2.35)]
    P.append(prism("bt_low", low, -0.85, 0.85, M["stone"], 'X', 0.045))
    P.append(prism("bt_lowcap", [(-0.9, 2.3), (-2.0, 2.3), (-2.0, 2.42), (-0.9, 2.42)], -0.9, 0.9, M["cope"], 'X', 0.02))
    mid = [(-0.9, 2.3), (-2.05, 2.3), (-2.05, 3.05), (-1.55, 3.55), (-0.9, 3.55)]
    P.append(prism("bt_mid", mid, -0.68, 0.68, M["stone"], 'X', 0.04))
    top = [(-0.9, 3.5), (-1.55, 3.5), (-1.55, 3.85), (-0.92, 4.12)]
    P.append(prism("bt_top", top, -0.55, 0.55, M["stone"], 'X', 0.035))
    P.append(prism("bt_topcap", [(-0.95, 4.16), (-1.62, 3.88), (-1.62, 3.80), (-0.95, 4.08)], -0.6, 0.6, M["cope"], 'X', 0.015))
    P.append(prism("bt_midcap", [(-1.5, 3.62), (-2.12, 3.0), (-2.12, 2.94), (-1.5, 3.54)], -0.73, 0.73, M["cope"], 'X', 0.015))
    P.append(prism("bt_lowslope", [(-2.0, 2.4), (-2.72, 1.72), (-2.72, 1.66), (-2.0, 2.32)], -0.9, 0.9, M["cope"], 'X', 0.015))
    return finalize("ravenhold_buttress", P)

def build_wall_rock(M):
    P = wall_body_parts(M, "wr", GRID, plinth=False, curb_gap=False)
    P.append(frustum("wr_innerplinth", (-2, 2, 0.0, 1.26), (-2, 2, 0.0, 1.02), 0.0, 0.75, M["stone"], 0.04))
    P.append(crag("wr_crag", M["rock"]))
    P.append(ground_patch("wr_ground", 0.0, -2.9, 2.3, 1.3, M["earth"], seed=11, xclamp=1.95))
    ob = finalize("ravenhold_wall_rock_outcrop", P)
    ri = [i for i, s in enumerate(ob.material_slots) if s.material.name == "M_Rock_Crag"][0]
    rv = {vi for p in ob.data.polygons if p.material_index == ri for vi in p.vertices}
    ob["crag_max_z"] = max(ob.data.vertices[i].co.z for i in rv)
    ob["crag_max_abs_x"] = max(abs(ob.data.vertices[i].co.x) for i in rv)
    assert ob["crag_max_z"] <= 4.4, ob["crag_max_z"]
    return ob

# ---------------------------------------------------------------- layout helpers
def scale_figure(M, name, loc, coll):
    parts = [frustum(name + "_legs", (-0.17, 0.17, -0.12, 0.12), (-0.2, 0.2, -0.13, 0.13), 0.0, 0.9, M["figure"], 0.04),
             frustum(name + "_torso", (-0.2, 0.2, -0.13, 0.13), (-0.25, 0.25, -0.14, 0.14), 0.9, 1.52, M["figure"], 0.05),
             frustum(name + "_neck", (-0.06, 0.06, -0.06, 0.06), (-0.06, 0.06, -0.06, 0.06), 1.50, 1.58, M["figure"], 0)]
    me = bpy.data.meshes.new(name + "_head"); bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.115)
    bmesh.ops.translate(bm, verts=bm.verts[:], vec=(0, 0, 1.685)); bm.to_mesh(me); bm.free()
    h = bpy.data.objects.new(name + "_head", me); bpy.context.scene.collection.objects.link(h)
    h.data.materials.append(M["figure"]); parts.append(h)
    select_only(parts); bpy.ops.object.convert(target='MESH'); select_only(parts); bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = name
    for c in ob.users_collection: c.objects.unlink(ob)
    coll.objects.link(ob); ob.location = loc
    return ob

def instance(src, coll, loc, rot_z=0.0, name=None):
    ob = bpy.data.objects.new(name or (src.name + "_inst"), src.data)
    coll.objects.link(ob); ob.location = loc; ob.rotation_euler = (0, 0, radians(rot_z))
    return ob

def world_points(objs):
    pts = []
    bpy.context.view_layer.update()
    for o in objs:
        for c in o.bound_box:
            pts.append(o.matrix_world @ Vector(c))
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

def setup_world_and_lights(sc, M):
    w = bpy.data.worlds.new("World"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.19, 0.19, 0.20, 1); bg.inputs[1].default_value = 0.45
    fl = bpy.data.meshes.new("Backdrop"); bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=200); bm.to_mesh(fl); bm.free()
    flo = bpy.data.objects.new("Backdrop_MidGrey", fl); sc.collection.objects.link(flo); fl.materials.append(M["floor"])
    def light(name, kind, energy, direction, color=(1, 1, 1), size=None, loc=None, angle=None):
        d = bpy.data.lights.new(name, kind); d.energy = energy; d.color = color
        if angle is not None: d.angle = radians(angle)
        if size is not None: d.size = size
        o = bpy.data.objects.new(name, d); sc.collection.objects.link(o)
        o.rotation_euler = Vector(direction).to_track_quat('Z', 'Y').to_euler()
        if loc: o.location = loc
        return o
    light("Key_Sun", 'SUN', 4.2, (-0.55, -1.0, 1.25), color=(1.0, 0.95, 0.88), angle=3.0)
    light("Fill_Sun", 'SUN', 0.9, (1.0, -0.35, 0.6), color=(0.80, 0.87, 1.0), angle=12.0)
    light("Rim_Sun", 'SUN', 1.2, (0.4, 1.0, 0.8), color=(0.85, 0.9, 1.0), angle=6.0)
    return flo

def render_to(sc, cam, path, colls_on, all_colls):
    for c in all_colls:
        c.hide_render = c not in colls_on
    sc.camera = cam
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("RENDERED", path)


def patch_under(M, ob, coll, seed):
    bpy.context.view_layer.update()
    pts = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    x0, x1 = min(p.x for p in pts), max(p.x for p in pts); y0, y1 = min(p.y for p in pts), max(p.y for p in pts)
    return ground_patch("Ground_" + ob.name, (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2 + 0.9, (y1 - y0) / 2 + 0.9,
                        M["earth"], seed=seed, segs=22, coll=coll)

# ---------------------------------------------------------------- bake + export
def bake_piece(sc, ob, base, size=1024):
    col = bpy.data.images.new(base + "_color", size, size, alpha=False); col.colorspace_settings.name = 'sRGB'
    nrm = bpy.data.images.new(base + "_normal", size, size, alpha=False); nrm.colorspace_settings.name = 'Non-Color'
    nodes = []
    for i, slot in enumerate(ob.material_slots):
        m = slot.material.copy(); m.name = slot.material.name + "_" + ob.name + "_bake"
        nc = m.node_tree.nodes.new("ShaderNodeTexImage"); nc.image = col
        nn = m.node_tree.nodes.new("ShaderNodeTexImage"); nn.image = nrm
        ob.material_slots[i].material = m; nodes.append((m, nc, nn))
    select_only([ob])
    for m, nc, nn in nodes: m.node_tree.nodes.active = nc
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, margin=8, use_clear=True)
    for m, nc, nn in nodes: m.node_tree.nodes.active = nn
    bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', margin=8, use_clear=True)
    os.makedirs(TEX, exist_ok=True)
    paths = {}
    for img in (col, nrm):
        fp = os.path.join(TEX, img.name + ".png"); img.filepath_raw = fp; img.file_format = 'PNG'; img.save()
        paths[img.name.rsplit("_", 1)[1]] = fp
    em, nt, bsdf = new_mat("M_" + ob.name)
    tc_ = nt.nodes.new("ShaderNodeTexImage"); tc_.image = col
    tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = nrm; tn.image.colorspace_settings.name = 'Non-Color'
    nm = nt.nodes.new("ShaderNodeNormalMap"); nm.space = 'TANGENT'; nm.uv_map = "UVMap"
    nt.links.new(tc_.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = 0.9; bsdf.inputs["Metallic"].default_value = 0.0
    ob.data.materials.clear(); ob.data.materials.append(em)
    for p in ob.data.polygons: p.material_index = 0
    if "BoxUV" in ob.data.uv_layers: ob.data.uv_layers.remove(ob.data.uv_layers["BoxUV"])
    return paths

def export_sel(objs, base):
    select_only(objs); out = {}
    bpy.ops.export_scene.gltf(filepath=base + ".glb", export_format='GLB', use_selection=True,
                              export_apply=True, export_yup=True, export_materials='EXPORT', export_tangents=True)
    out["glb"] = base + ".glb"
    try:
        bpy.ops.export_scene.fbx(filepath=base + ".fbx", use_selection=True, apply_unit_scale=True,
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                                 object_types={'MESH'}, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                                 use_tspace=True, path_mode='COPY', embed_textures=True, bake_space_transform=False)
        out["fbx"] = base + ".fbx"
    except Exception as e:
        out["fbx_error"] = str(e)
    return out

FILES = {"ravenhold_wall_straight": "ravenhold-wall-straight", "ravenhold_corner_tower": "ravenhold-corner-tower",
         "ravenhold_wall_stair": "ravenhold-wall-stair", "ravenhold_parapet_crenellated": "ravenhold-parapet-crenellated",
         "ravenhold_buttress": "ravenhold-buttress", "ravenhold_wall_rock_outcrop": "ravenhold-wall-rock-outcrop"}

def main():
    sc = reset(); M = build_materials()
    pieces = [build_wall_straight(M), build_corner_tower(M), build_wall_stair(M),
              build_parapet(M), build_buttress(M), build_wall_rock(M)]
    kit = bpy.data.collections.new("Kit_Pieces_AtOrigin"); sc.collection.children.link(kit)
    for p in pieces:
        for c in p.users_collection: c.objects.unlink(p)
        kit.objects.link(p)
    P = {p.name: p for p in pieces}
    report = {"blender": bpy.app.version_string, "pieces": {}}
    for p in pieces:
        bb = [Vector(c) for c in p.bound_box]
        report["pieces"][p.name] = {"blender_verts": len(p.data.vertices), "tris": tris(p),
            "tiny_tris_before_cleanup": int(p["tiny_before"]), "tiny_tris_after_cleanup": int(p["tiny_after"]),
            "bbox_min": [round(min(v[i] for v in bb), 3) for i in range(3)],
            "bbox_max": [round(max(v[i] for v in bb), 3) for i in range(3)],
            "materials": [s.material.name for s in p.material_slots]}
        if "crag_max_z" in p: report["pieces"][p.name].update(crag_max_z=round(p["crag_max_z"], 4), crag_max_abs_x=round(p["crag_max_abs_x"], 4))
    report["total_tris"] = sum(v["tris"] for v in report["pieces"].values())
    report["total_blender_verts"] = sum(v["blender_verts"] for v in report["pieces"].values())

    sep = bpy.data.collections.new("Layout_Separated"); sc.collection.children.link(sep)
    s_objs = [instance(P["ravenhold_wall_straight"], sep, (-13, 7, 0)),
              instance(P["ravenhold_corner_tower"], sep, (0, 7, 0)),
              instance(P["ravenhold_wall_stair"], sep, (11.0, 7.0, 0), 90),
              instance(P["ravenhold_parapet_crenellated"], sep, (-13, -3.2, 0.34)),   # lifted: corbel base at Z 0
              instance(P["ravenhold_buttress"], sep, (0, -1.5, 0)),
              instance(P["ravenhold_wall_rock_outcrop"], sep, (12.5, -2.0, 0))]
    scale_figure(M, "ScaleFigure_Sep", (-18.4, 5.4, 0), sep)
    for i, o in enumerate(s_objs):
        if o.data.name != "ravenhold_wall_rock_outcrop": patch_under(M, o, sep, 20 + i)

    asm = bpy.data.collections.new("Layout_Assembly"); sc.collection.children.link(asm)
    a_objs = [instance(P["ravenhold_corner_tower"], asm, (0, 0, 0), name="A_tower"),
              instance(P["ravenhold_wall_straight"], asm, (6.5, 0, 0), name="A_wallA"),
              instance(P["ravenhold_buttress"], asm, (6.5, 0, 0), name="A_buttress"),
              instance(P["ravenhold_wall_rock_outcrop"], asm, (12.5, 0, 0), name="A_rockwall"),
              instance(P["ravenhold_parapet_crenellated"], asm, (12.5, 0, WALK), name="A_parapet_on_rockwall"),
              instance(P["ravenhold_wall_straight"], asm, (0, 6.5, 0), -90, name="A_wallB"),
              instance(P["ravenhold_wall_stair"], asm, (0, 6.5, 0), -90, name="A_stair_on_wallB")]
    scale_figure(M, "ScaleFigure_Asm", (2.6, -4.6, 0), asm)
    for i, o in enumerate(a_objs):
        if o.name in ("A_tower", "A_wallA", "A_wallB", "A_stair_on_wallB"): patch_under(M, o, asm, 40 + i)
    bpy.context.view_layer.update()
    def bbw(o):
        pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
        return [round(f(p[i] for p in pts), 3) for i in range(3) for f in (min, max)]
    O = bpy.data.objects
    report["snap_audit"] = {
        "tower_E_face_x": TH, "wallA_x": bbw(O["A_wallA"])[0:2], "rockwall_x": bbw(O["A_rockwall"])[0:2],
        "tower_N_face_y": TH, "wallB_y": bbw(O["A_wallB"])[2:4],
        "stair_landing_world_y": sorted([round(6.5 - STAIR["xl"], 3), round(6.5 - STAIR["xe"], 3)]),
        "wallB_curb_gap_world_y": sorted([round(6.5 - GAP0, 3), round(6.5 - WALL_LEN / 2, 3)]),
        "landing_top_z": WALK + 0.03, "walkway_paving_top_z": WALK + 0.03,
        "parapet_base_z_on_rockwall": WALK, "merlon_period_m": round(MERLON_P, 4)}

    setup_world_and_lights(sc, M)
    os.makedirs(REN, exist_ok=True); os.makedirs(EXP, exist_ok=True)
    cam_sep = setup_camera("Cam_Separated", world_points(list(sep.objects)), 35, 45, 1.04)
    cam_asm = setup_camera("Cam_Assembly", world_points([o for o in asm.objects if not o.name.startswith("Ground")]), 35, 45, 1.10)
    close_pts = [Vector(p) for p in ((4.0, -4.4, 0), (14.7, -4.4, 0), (4.0, 1.2, 6.2), (14.7, 1.2, 6.2), (4.0, -1.2, 6.2))]
    cam_close = setup_camera("Cam_Closeup", close_pts, 24, 32, 1.02)
    r = sc.render; r.engine = 'CYCLES'; r.resolution_x = 1600; r.resolution_y = 900; r.resolution_percentage = 100
    r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'; r.film_transparent = False
    sc.cycles.device = 'CPU'; sc.cycles.samples = 24 if QUICK else (48 if ("--skip-sep" in argv or "--render-only" in argv) else 80)
    sc.cycles.use_denoising = True
    try: sc.cycles.denoiser = 'OPENIMAGEDENOISE'
    except Exception: pass
    sc.cycles.max_bounces = 6
    sc.view_settings.view_transform = 'AgX'
    try: sc.view_settings.look = 'AgX - Medium High Contrast'
    except Exception: pass
    sc.view_settings.exposure = -0.35
    kit.hide_render = True
    if "--skip-sep" not in argv and "--render-only" not in argv:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "ravenhold-wall-kit.blend"))
    if DO_RENDER:
        allc = [kit, sep, asm]
        if "--skip-sep" not in argv:
            render_to(sc, cam_sep, os.path.join(REN, "preview-separated-iso.png"), [sep], allc)
        render_to(sc, cam_asm, os.path.join(REN, "preview-snapped-assembly.png"), [asm], allc)
        render_to(sc, cam_close, os.path.join(REN, "preview-closeup-materials.png"), [asm], allc)
    if DO_EXPORT:
        sc.cycles.samples = 16
        kit.hide_render = False; sep.hide_render = True; asm.hide_render = True
        report["textures"] = {p.name: bake_piece(sc, p, FILES[p.name]) for p in pieces}
        report["exports"] = {p.name: export_sel([p], os.path.join(EXP, FILES[p.name])) for p in pieces}
        report["exports"]["combined"] = export_sel([o for o in s_objs], os.path.join(EXP, "ravenhold-wall-kit-combined"))
        report["exports"]["assembly_demo"] = export_sel(a_objs, os.path.join(EXP, "ravenhold-wall-kit-assembly-demo"))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "ravenhold-wall-kit-baked-export.blend"), copy=True)
    if "--skip-sep" in argv or "--render-only" in argv: return
    with open(os.path.join(ROOT, "build_report.json"), "w") as f: json.dump(report, f, indent=2)
    print("REPORT_JSON", json.dumps(report))

if __name__ == "__main__":
    main()
