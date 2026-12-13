"""
barrow-no-one-enters - Section C (The Skarn North) Unity-ready low-poly kit. W17 recarve 2026-12-13 (spirals/knotwork only, rough weathered stone, no blue-white light, no violet, empty barrow chamber). Personal CRPG concept work for Anthony Roy (approved via Wesley 2026-12-12). Not City work.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python <this file> -- [--render] [--export] [--quick] | -- --verify
1 unit = 1 m, Z up in Blender, exported Y up. Pivots at ground (Z=0).
"""

# =====================================================================
# Shared Skarn-kit helpers (identical block in every Section C build script)
# =====================================================================
import bpy, bmesh, sys, os, json, math, random, struct
from math import radians, sin, cos, pi, sqrt, atan2
from mathutils import Vector, Euler, Matrix
from mathutils import noise as mnoise

ROOT = os.path.dirname(os.path.abspath(__file__))
EXP = os.path.join(ROOT, "exports"); REN = os.path.join(ROOT, "renders"); TEX = os.path.join(EXP, "textures")
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DO_RENDER = "--render" in argv; DO_EXPORT = "--export" in argv; DO_VERIFY = "--verify" in argv
QUICK = "--quick" in argv
AREA_EPS = 1e-6          # m^2: anything below this counts as a degenerate / near-zero-area triangle
SNOW = (0.76, 0.76, 0.75)   # W17: neutral white/grey snow (no blue-white, no violet)
THREADS = 4
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from w17_checks import clean_bmesh, mesh_checks, tri_areas
random.seed(13)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0
    sc.render.threads_mode = 'FIXED'; sc.render.threads = THREADS
    return sc

# ------------------------------------------------------------------ shader node helpers
def sock(sockets, ident):
    for s in sockets:
        if s.identifier == ident: return s
    raise KeyError(ident)

def vlink(nt, inp, v):
    if isinstance(v, (int, float)): inp.default_value = v
    elif isinstance(v, tuple): inp.default_value = (v + (1.0,)) if len(v) == 3 else v
    else: nt.links.new(v, inp)

def mix(nt, fac, a, b, blend='MIX'):
    m = nt.nodes.new("ShaderNodeMix"); m.data_type = 'RGBA'; m.blend_type = blend
    vlink(nt, sock(m.inputs, "Factor_Float"), fac)
    vlink(nt, sock(m.inputs, "A_Color"), a); vlink(nt, sock(m.inputs, "B_Color"), b)
    return sock(m.outputs, "Result_Color")

def maprange(nt, v, a, b, c=0.0, d=1.0):
    n = nt.nodes.new("ShaderNodeMapRange"); n.clamp = True
    vlink(nt, n.inputs[0], v); n.inputs[1].default_value = a; n.inputs[2].default_value = b
    n.inputs[3].default_value = c; n.inputs[4].default_value = d
    return n.outputs[0]

def mth(nt, op, a, b=0.0, clamp=False):
    n = nt.nodes.new("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
    vlink(nt, n.inputs[0], a); vlink(nt, n.inputs[1], b)
    return n.outputs[0]

def gray(nt, v):
    c = nt.nodes.new("ShaderNodeCombineColor")
    for i in range(3): vlink(nt, c.inputs[i], v)
    return c.outputs[0]

def noise(nt, vec, scale, detail=4.0, rough=0.55):
    n = nt.nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = scale
    n.inputs["Detail"].default_value = detail; n.inputs["Roughness"].default_value = rough
    if vec is not None: nt.links.new(vec, n.inputs["Vector"])
    return n.outputs["Fac"]

def uvmap(nt, name):
    n = nt.nodes.new("ShaderNodeUVMap"); n.uv_map = name; return n.outputs[0]

def texco(nt, which="Object"):
    return nt.nodes.new("ShaderNodeTexCoord").outputs[which]

def mapping(nt, vec, scale=(1, 1, 1), rot=(0, 0, 0)):
    n = nt.nodes.new("ShaderNodeMapping"); nt.links.new(vec, n.inputs["Vector"])
    n.inputs["Scale"].default_value = scale; n.inputs["Rotation"].default_value = rot
    return n.outputs[0]

def sepxyz(nt, vec):
    n = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(vec, n.inputs[0]); return n.outputs

def geom(nt):
    return nt.nodes.new("ShaderNodeNewGeometry").outputs

def ao_mul(nt, col, dist=0.5, lo=0.55):
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion"); ao.only_local = True; ao.samples = 8
    ao.inputs["Distance"].default_value = dist
    f = maprange(nt, ao.outputs["AO"], 0.0, 1.0, lo, 1.0)
    return mix(nt, 1.0, col, gray(nt, f), 'MULTIPLY')

def edge_wear(nt, col, amt, tint):
    e = maprange(nt, geom(nt)["Pointiness"], 0.52, 0.62, 0.0, amt)
    return mix(nt, e, col, tint)

def up_mask(nt, lo=0.6, hi=0.95):
    s = sepxyz(nt, geom(nt)["Normal"]); return maprange(nt, s[2], lo, hi, 0.0, 1.0)

def bump(nt, height, strength=0.4, dist=0.03):
    b = nt.nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = strength
    b.inputs["Distance"].default_value = dist; nt.links.new(height, b.inputs["Height"])
    return b.outputs["Normal"]

def _spiral(nt, u, v, cx, cy, rs, turns, width, phase=0.0):
    """One Archimedean spiral arm (open-ended, NOT closed rings) centred at (cx, cy), radius rs."""
    du = mth(nt, 'SUBTRACT', u, cx); dv = mth(nt, 'SUBTRACT', v, cy)
    r = mth(nt, 'SQRT', mth(nt, 'ADD', mth(nt, 'MULTIPLY', du, du), mth(nt, 'MULTIPLY', dv, dv)))
    x = mth(nt, 'SUBTRACT', mth(nt, 'MULTIPLY', r, turns / rs), mth(nt, 'ADD', mth(nt, 'DIVIDE', mth(nt, 'ARCTAN2', dv, du), 2 * pi), phase))
    d = mth(nt, 'ABSOLUTE', mth(nt, 'SUBTRACT', mth(nt, 'FRACT', x), 0.5))
    g = maprange(nt, d, 0.5 - width, 0.5 - width + 0.09, 0.0, 1.0)   # groove follows the spiral line
    return mth(nt, 'MULTIPLY', g, mth(nt, 'LESS_THAN', r, rs))

def _triskele(nt, u, v, R, width=0.16):
    """Three interlinked spirals (triskele) inside radius R - W17 replacement for concentric rings."""
    rs = 0.5 * R; d = 0.5 * R; g = None
    for i in range(3):
        a = pi / 2 + 2 * pi * i / 3
        gi = _spiral(nt, u, v, d * cos(a), d * sin(a), rs, 2.25, width, i / 3.0)
        g = gi if g is None else mth(nt, 'MAXIMUM', g, gi)
    return g

def _braid(nt, u, v, W, period, v0=-1e3, v1=1e3, width=0.2):
    """Three-strand braided knotwork band along v (|u| < W). Background is carved; strands weave over/under."""
    h = None
    for j in range(3):
        ph = 2 * pi * j / 3
        arg = mth(nt, 'ADD', mth(nt, 'MULTIPLY', v, 2 * pi / period), ph)
        c = mth(nt, 'MULTIPLY', mth(nt, 'SINE', arg), W * 0.62)
        dist = mth(nt, 'ABSOLUTE', mth(nt, 'SUBTRACT', u, c))
        strand = maprange(nt, dist, W * width, W * width * 0.55, 0.0, 1.0)
        over = maprange(nt, mth(nt, 'COSINE', arg), -1.0, 1.0, 0.55, 1.0)
        hj = mth(nt, 'MULTIPLY', strand, over)
        h = hj if h is None else mth(nt, 'MAXIMUM', h, hj)
    au = mth(nt, 'ABSOLUTE', u)
    band = mth(nt, 'MULTIPLY', mth(nt, 'LESS_THAN', au, W), mth(nt, 'MULTIPLY', mth(nt, 'GREATER_THAN', v, v0), mth(nt, 'LESS_THAN', v, v1)))
    rim = maprange(nt, mth(nt, 'ABSOLUTE', mth(nt, 'SUBTRACT', au, W * 0.93)), W * 0.05, W * 0.02, 0.0, 1.0)
    h = mth(nt, 'MAXIMUM', h, rim)
    return mth(nt, 'MULTIPLY', band, mth(nt, 'SUBTRACT', 1.0, h))   # 1 = carved-away background

def carve_groove(nt, kind, k=10.0, rmax=0.5, width=0.12):
    """W17 carved-groove mask from the per-part 'CarveUV' layer (metres, centred on the carving). Faces without carving sit at (50,50).
    kind: 'triskele' (three spirals), 'braid' (knotwork band along v, half-width rmax), 'triskele_braid' (triskele at origin + braid band below it),
    'braid_triskele' (braid band along v with a triskele boss in the middle). Concentric rings are not available (W17)."""
    uv = uvmap(nt, "CarveUV"); s_ = sepxyz(nt, uv); u, v = s_[0], s_[1]
    if kind == 'triskele':
        return _triskele(nt, u, v, rmax)
    if kind == 'braid':
        return _braid(nt, u, v, rmax, rmax * 2.6)
    if kind == 'triskele_braid':
        t = _triskele(nt, u, v, rmax)
        b = _braid(nt, u, v, rmax * 0.55, rmax * 1.4, -2.0 * rmax - 1.3, -1.12 * rmax)
        return mth(nt, 'MAXIMUM', t, b)
    if kind == 'braid_triskele':
        t = _triskele(nt, u, v, rmax)
        b = _braid(nt, u, v, rmax, rmax * 2.6, -50.0, -1.15 * rmax)
        b2 = _braid(nt, u, v, rmax, rmax * 2.6, 1.15 * rmax, 50.0)
        return mth(nt, 'MAXIMUM', t, mth(nt, 'MAXIMUM', b, b2))
    raise ValueError("W17: carving kind %r not allowed" % kind)

def new_mat(name):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; return m, nt, nt.nodes["Principled BSDF"]

def finish(nt, bsdf, col, h=None, rough=0.85, metal=0.0, bstr=0.4, bdist=0.03):
    nt.links.new(col, bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rough; bsdf.inputs["Metallic"].default_value = metal
    if h is not None: nt.links.new(bump(nt, h, bstr, bdist), bsdf.inputs["Normal"])

def scale_col(c, f): return tuple(min(1.0, x * f) for x in c)

# ------------------------------------------------------------------ material library
def wood_mat(name, base, boards=0.0, vertical=False, carve=None, ck=10.0, crmax=3.0, rough=0.82,
             snow=0.0, moss=0.0, bstr=0.45):
    m, nt, bsdf = new_mat(name)
    uv = uvmap(nt, "BoxUV")
    vb = mapping(nt, uv, (1, 1, 1), (0, 0, pi / 2) if vertical else (0, 0, 0))
    streak = mapping(nt, vb, (0.55, 9.0, 1.0))
    n1 = noise(nt, streak, 2.4, 5.0, 0.6)
    col = mix(nt, 1.0, base, gray(nt, maprange(nt, n1, 0.3, 0.7, 0.62, 1.25)), 'MULTIPLY')
    n2 = noise(nt, texco(nt), 0.8, 3.0)
    col = mix(nt, maprange(nt, n2, 0.35, 0.65, 0.0, 0.4), col, scale_col(base, 0.55))
    h = mth(nt, 'MULTIPLY', n1, 0.3)
    if boards > 0:
        br = nt.nodes.new("ShaderNodeTexBrick"); nt.links.new(vb, br.inputs["Vector"])
        br.inputs["Scale"].default_value = 1.0; br.inputs["Mortar Size"].default_value = 0.014
        br.inputs["Mortar Smooth"].default_value = 0.25
        br.inputs["Brick Width"].default_value = 3.1; br.inputs["Row Height"].default_value = boards
        br.inputs["Color1"].default_value = (1, 1, 1, 1); br.inputs["Color2"].default_value = (0.8, 0.8, 0.8, 1)
        br.inputs["Mortar"].default_value = (0.22, 0.22, 0.22, 1)
        col = mix(nt, 1.0, col, br.outputs["Color"], 'MULTIPLY')
        h = mth(nt, 'SUBTRACT', h, br.outputs["Fac"])
    if carve:
        g = carve_groove(nt, carve, ck, crmax)
        col = mix(nt, mth(nt, 'MULTIPLY', g, 0.7), col, scale_col(base, 0.3))
        h = mth(nt, 'SUBTRACT', h, mth(nt, 'MULTIPLY', g, 1.4))
    col = edge_wear(nt, col, 0.28, scale_col(base, 1.9))
    if moss > 0:
        tc = texco(nt)
        pm = mth(nt, 'MULTIPLY', maprange(nt, noise(nt, tc, 2.5, 6), 0.5, 0.65), moss)
        col = mix(nt, pm, col, (0.05, 0.065, 0.025))
    if snow > 0:
        sm = mth(nt, 'MULTIPLY', up_mask(nt, 0.7, 0.95), maprange(nt, noise(nt, texco(nt), 3.0, 4), 0.4, 0.55, 0, snow))
        col = mix(nt, sm, col, SNOW)
    col = ao_mul(nt, col, 0.4, 0.5)
    finish(nt, bsdf, col, h, rough, 0.0, bstr, 0.02)
    return m

def fieldstone_mat(name, c1, c2, mortar, scale=2.4, moss=0.5, snow=0.0, rough=0.88):
    m, nt, bsdf = new_mat(name)
    uv = uvmap(nt, "BoxUV")
    v1 = nt.nodes.new("ShaderNodeTexVoronoi"); v1.inputs["Scale"].default_value = scale
    nt.links.new(uv, v1.inputs["Vector"])
    v2 = nt.nodes.new("ShaderNodeTexVoronoi"); v2.feature = 'DISTANCE_TO_EDGE'; v2.inputs["Scale"].default_value = scale
    nt.links.new(uv, v2.inputs["Vector"])
    sc_ = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(v1.outputs["Color"], sc_.inputs[0])
    col = mix(nt, sc_.outputs[0], c1, c2)
    tc = texco(nt)
    col = mix(nt, 1.0, col, gray(nt, maprange(nt, noise(nt, tc, 5.0, 5), 0.3, 0.7, 0.75, 1.2)), 'MULTIPLY')
    dist = v2.outputs["Distance"]
    mm = maprange(nt, dist, 0.02, 0.07, 1.0, 0.0)
    col = edge_wear(nt, col, 0.25, scale_col(c2, 1.7))
    col = mix(nt, mm, col, mortar)
    if moss > 0:
        low = maprange(nt, sepxyz(nt, tc)[2], 0.9, 0.0, 0.0, 1.0)
        pm = mth(nt, 'MULTIPLY', mth(nt, 'ADD', low, up_mask(nt, 0.6, 1.0), clamp=True),
                 maprange(nt, noise(nt, tc, 2.2, 7), 0.45, 0.62, 0.0, moss))
        col = mix(nt, pm, col, (0.05, 0.07, 0.03))
    if snow > 0:
        sm = mth(nt, 'MULTIPLY', up_mask(nt, 0.55, 0.9), maprange(nt, noise(nt, tc, 2.5, 4), 0.35, 0.5, 0, snow))
        col = mix(nt, sm, col, SNOW)
    col = ao_mul(nt, col, 0.5, 0.45)
    h = mth(nt, 'ADD', maprange(nt, dist, 0.0, 0.16, 0.0, 1.0), mth(nt, 'MULTIPLY', noise(nt, tc, 9.0, 3), 0.25))
    finish(nt, bsdf, col, h, rough, 0.0, 0.7, 0.05)
    return m

def rock_mat(name, c1, c2, lichen=(0.07, 0.08, 0.04), lichen_amt=0.6, carve=None, ck=11.0, crmax=0.45,
             snow=0.0, rough=0.9, cwidth=0.12, edge=(0.2, 0.2, 0.2)):
    m, nt, bsdf = new_mat(name)
    tc = texco(nt)
    n1 = noise(nt, tc, 1.6, 7)
    col = mix(nt, maprange(nt, n1, 0.35, 0.65), c1, c2)
    n3 = noise(nt, tc, 7.0, 4)
    col = mix(nt, 1.0, col, gray(nt, maprange(nt, n3, 0.3, 0.7, 0.8, 1.15)), 'MULTIPLY')
    col = mix(nt, mth(nt, 'MULTIPLY', maprange(nt, noise(nt, tc, 2.6, 6), 0.5, 0.66), lichen_amt), col, lichen)
    col = edge_wear(nt, col, 0.35, edge)
    h = mth(nt, 'ADD', mth(nt, 'MULTIPLY', n1, 0.5), mth(nt, 'MULTIPLY', n3, 0.3))
    # W17 granite: mineral speckle + diagonal chisel/tool marks
    sp = maprange(nt, noise(nt, tc, 60.0, 2), 0.55, 0.7, 0.0, 0.35)
    col = mix(nt, sp, col, scale_col(c2, 1.6))
    wv = nt.nodes.new("ShaderNodeTexWave"); wv.inputs["Scale"].default_value = 16.0; wv.inputs["Distortion"].default_value = 0.0   # W17 polish: straight parallel tool marks
    wv.inputs["Detail"].default_value = 0.0; nt.links.new(mapping(nt, uvmap(nt, "BoxUV"), (1, 1, 1), (0, 0, 0.7)), wv.inputs["Vector"])   # BoxUV = per-face planar metres, so marks are straight lines on every face (an object-space wave made nested contour loops on curved stones)
    chis = maprange(nt, wv.outputs["Fac"], 0.0, 0.25, 1.0, 0.0)
    col = mix(nt, mth(nt, 'MULTIPLY', chis, 0.18), col, scale_col(c1, 0.6))
    h = mth(nt, 'SUBTRACT', h, mth(nt, 'MULTIPLY', chis, 0.25))
    if carve:
        g = carve_groove(nt, carve, ck, crmax, cwidth)
        col = mix(nt, mth(nt, 'MULTIPLY', g, 0.75), col, scale_col(c1, 0.35))
        h = mth(nt, 'SUBTRACT', h, mth(nt, 'MULTIPLY', g, 1.6))
    if snow > 0:
        sm = mth(nt, 'MULTIPLY', up_mask(nt, 0.55, 0.9), maprange(nt, noise(nt, tc, 2.0, 4), 0.38, 0.52, 0, snow))
        col = mix(nt, sm, col, SNOW)
    col = ao_mul(nt, col, 0.6, 0.45)
    finish(nt, bsdf, col, h, rough, 0.0, 0.6, 0.04)
    return m

def snow_mat(name="M_Snow", tint=SNOW):
    m, nt, bsdf = new_mat(name)
    tc = texco(nt)
    n1 = noise(nt, tc, 2.2, 5)
    col = mix(nt, 1.0, tint, gray(nt, maprange(nt, n1, 0.3, 0.7, 0.9, 1.04)), 'MULTIPLY')
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion"); ao.only_local = True; ao.samples = 8
    ao.inputs["Distance"].default_value = 0.6
    col = mix(nt, maprange(nt, ao.outputs["AO"], 0.3, 1.0, 0.55, 0.0), col, (0.42, 0.42, 0.41))
    h = mth(nt, 'ADD', mth(nt, 'MULTIPLY', n1, 0.6), mth(nt, 'MULTIPLY', noise(nt, tc, 9.0, 3), 0.2))
    finish(nt, bsdf, col, h, 0.75, 0.0, 0.35, 0.05)
    return m

def snowgrass_mat(name, cover=0.8):
    m, nt, bsdf = new_mat(name)
    tc = texco(nt)
    grass = mix(nt, maprange(nt, noise(nt, tc, 3.5, 5), 0.35, 0.65), (0.10, 0.08, 0.035), (0.045, 0.05, 0.022))
    n1 = noise(nt, tc, 2.2, 5)
    snowc = mix(nt, 1.0, SNOW, gray(nt, maprange(nt, n1, 0.3, 0.7, 0.9, 1.04)), 'MULTIPLY')
    slope = maprange(nt, sepxyz(nt, geom(nt)["Normal"])[2], 0.45, 0.85, 1.0, 0.0)
    n2 = noise(nt, tc, 1.1, 6)
    f = mth(nt, 'ADD', maprange(nt, n2, 0.5 + (cover - 0.8), 0.62 + (cover - 0.8), 0.0, 0.8),
            mth(nt, 'MULTIPLY', slope, 0.45), clamp=True)
    col = mix(nt, f, snowc, grass)
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion"); ao.only_local = True; ao.samples = 8
    ao.inputs["Distance"].default_value = 0.8
    col = mix(nt, maprange(nt, ao.outputs["AO"], 0.3, 1.0, 0.5, 0.0), col, (0.34, 0.34, 0.33))
    h = mth(nt, 'ADD', mth(nt, 'MULTIPLY', n1, 0.5), mth(nt, 'MULTIPLY', f, 0.4))
    finish(nt, bsdf, col, h, 0.8, 0.0, 0.35, 0.06)
    return m

def roof_mat(name, base=(0.07, 0.055, 0.04), turf=(0.055, 0.065, 0.028)):
    m, nt, bsdf = new_mat(name)
    uv = uvmap(nt, "BoxUV"); tc = texco(nt)
    br = nt.nodes.new("ShaderNodeTexBrick"); nt.links.new(uv, br.inputs["Vector"])
    br.inputs["Scale"].default_value = 1.0; br.inputs["Mortar Size"].default_value = 0.02
    br.inputs["Brick Width"].default_value = 0.32; br.inputs["Row Height"].default_value = 0.22
    br.inputs["Color1"].default_value = base + (1,); br.inputs["Color2"].default_value = scale_col(base, 1.35) + (1,)
    br.inputs["Mortar"].default_value = scale_col(base, 0.35) + (1,)
    col = mix(nt, 1.0, br.outputs["Color"], gray(nt, maprange(nt, noise(nt, tc, 6.0, 4), 0.3, 0.7, 0.75, 1.2)), 'MULTIPLY')
    pt = maprange(nt, noise(nt, tc, 1.4, 6), 0.46, 0.6, 0.0, 0.85)
    col = mix(nt, pt, col, turf)
    col = ao_mul(nt, col, 0.5, 0.5)
    h = mth(nt, 'ADD', maprange(nt, br.outputs["Fac"], 0.0, 1.0, 1.0, 0.0), mth(nt, 'MULTIPLY', pt, 0.6))
    finish(nt, bsdf, col, h, 0.9, 0.0, 0.55, 0.04)
    return m

def cloth_mat(name, base, stripe=None, sw=0.9, rough=0.9):
    m, nt, bsdf = new_mat(name)
    uv = uvmap(nt, "BoxUV"); tc = texco(nt)
    w = nt.nodes.new("ShaderNodeTexWave"); w.wave_type = 'BANDS'; w.bands_direction = 'X'
    w.inputs["Scale"].default_value = 1.0 / sw; w.inputs["Distortion"].default_value = 0.6
    nt.links.new(uv, w.inputs["Vector"])
    seam = maprange(nt, w.outputs["Fac"], 0.0, 0.08, 1.0, 0.0)
    col = mix(nt, 1.0, base, gray(nt, maprange(nt, noise(nt, tc, 2.5, 6), 0.3, 0.7, 0.72, 1.18)), 'MULTIPLY')
    if stripe:
        col = mix(nt, maprange(nt, w.outputs["Fac"], 0.45, 0.5, 0.0, 1.0), col, stripe)
    col = mix(nt, mth(nt, 'MULTIPLY', seam, 0.5), col, scale_col(base, 0.45))
    col = ao_mul(nt, col, 0.4, 0.55)
    h = mth(nt, 'ADD', mth(nt, 'MULTIPLY', seam, -0.6), mth(nt, 'MULTIPLY', noise(nt, tc, 14.0, 2), 0.2))
    finish(nt, bsdf, col, h, rough, 0.0, 0.3, 0.02)
    return m

def iron_mat(name="M_Iron_Dark", base=(0.04, 0.04, 0.042)):
    m, nt, bsdf = new_mat(name)
    tc = texco(nt)
    rust = maprange(nt, noise(nt, tc, 4.0, 6), 0.55, 0.7, 0.0, 0.55)
    col = mix(nt, rust, base, (0.12, 0.05, 0.025))
    col = edge_wear(nt, col, 0.4, (0.16, 0.16, 0.17))
    col = ao_mul(nt, col, 0.3, 0.5)
    hh = mth(nt, 'ADD', noise(nt, tc, 12.0, 3), mth(nt, 'MULTIPLY', noise(nt, tc, 40.0, 2), 0.5))   # hammered forge marks
    finish(nt, bsdf, col, hh, 0.55, 0.75, 0.7, 0.02)
    return m

def plain_mat(name, color, rough=0.85, var=0.15, scale=3.0, emit=None, estr=0.0):
    m, nt, bsdf = new_mat(name)
    tc = texco(nt)
    col = mix(nt, 1.0, color, gray(nt, maprange(nt, noise(nt, tc, scale, 5), 0.3, 0.7, 1 - var, 1 + var)), 'MULTIPLY')
    col = ao_mul(nt, col, 0.3, 0.6)
    finish(nt, bsdf, col, noise(nt, tc, scale * 4, 3), rough, 0.0, 0.15, 0.01)
    if emit:
        bsdf.inputs["Emission Color"].default_value = emit + (1,)
        bsdf.inputs["Emission Strength"].default_value = estr
    return m

def flat_mat(name, color, rough=1.0):
    m, nt, bsdf = new_mat(name)
    bsdf.inputs["Base Color"].default_value = color + (1,); bsdf.inputs["Roughness"].default_value = rough
    return m

# ------------------------------------------------------------------ geometry helpers (all built in world/piece coordinates, identity transforms)
def mesh_obj(name, verts, faces, mat, bevel=0.0, recalc=True, coll=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces]); me.update()
    if recalc:
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me)
    (coll or bpy.context.scene.collection).objects.link(ob)
    if mat is not None: ob.data.materials.append(mat)
    if bevel:
        b = ob.modifiers.new("Bevel", 'BEVEL'); b.width = bevel; b.segments = 1
        b.limit_method = 'ANGLE'; b.angle_limit = radians(35); b.profile = 0.5
    return ob

def bm_obj(name, bm, mat, bevel=0.0, recalc=True):
    if recalc: bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    if mat is not None: ob.data.materials.append(mat)
    if bevel:
        b = ob.modifiers.new("Bevel", 'BEVEL'); b.width = bevel; b.segments = 1
        b.limit_method = 'ANGLE'; b.angle_limit = radians(35)
    return ob

def frustum(name, b, t, z0, z1, mat, bevel=0.0):
    v = [(b[0], b[2], z0), (b[1], b[2], z0), (b[1], b[3], z0), (b[0], b[3], z0),
         (t[0], t[2], z1), (t[1], t[2], z1), (t[1], t[3], z1), (t[0], t[3], z1)]
    f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    return mesh_obj(name, v, f, mat, bevel)

def box(name, x0, x1, y0, y1, z0, z1, mat, bevel=0.0):
    r = (min(x0, x1), max(x0, x1), min(y0, y1), max(y0, y1))
    return frustum(name, r, r, min(z0, z1), max(z0, z1), mat, bevel)

def loft(name, secs, mat, cap=True, bevel=0.0, recalc=True):
    m = len(secs[0]); verts = [tuple(v) for s in secs for v in s]; faces = []
    for i in range(len(secs) - 1):
        for k in range(m):
            a = i * m + k; b = i * m + (k + 1) % m
            faces.append((a, b, b + m, a + m))
    if cap:
        faces.append(tuple(range(m))[::-1]); faces.append(tuple(range((len(secs) - 1) * m, len(secs) * m)))
    return mesh_obj(name, verts, faces, mat, bevel, recalc)

def prism(name, profile, a0, a1, mat, axis='Y', bevel=0.0):
    """Extrude 2D profile. axis='Y': profile (x,z) along y; 'X': profile (y,z) along x; 'Z': profile (x,y) along z."""
    def P(p, a):
        if axis == 'Y': return (p[0], a, p[1])
        if axis == 'X': return (a, p[0], p[1])
        return (p[0], p[1], a)
    return loft(name, [[P(p, a0) for p in profile], [P(p, a1) for p in profile]], mat, True, bevel)

def frame_of(d):
    d = Vector(d).normalized()
    a = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
    u = d.cross(a).normalized(); v = d.cross(u).normalized()
    return d, u, v

def rod(name, p0, p1, r0, r1=None, mat=None, segs=8, caps=True):
    p0, p1 = Vector(p0), Vector(p1); d, u, v = frame_of(p1 - p0)
    r1 = r0 if r1 is None else r1
    secs = [[p + (u * cos(2 * pi * k / segs) + v * sin(2 * pi * k / segs)) * r for k in range(segs)] for p, r in ((p0, r0), (p1, r1))]
    return loft(name, secs, mat, caps)

def polyrod(name, pts, radii, mat, segs=8):
    pts = [Vector(p) for p in pts]; secs = []
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        d, u, v = frame_of(t)
        secs.append([p + (u * cos(2 * pi * k / segs) + v * sin(2 * pi * k / segs)) * radii[i] for k in range(segs)])
    return loft(name, secs, mat, True)

def beam(name, p0, p1, w, h, mat, up=(0, 0, 1), bevel=0.0):
    """Box from p0 to p1; w measured along side = dir x up, h along the in-plane normal."""
    p0, p1 = Vector(p0), Vector(p1); d = (p1 - p0).normalized()
    side = d.cross(Vector(up)).normalized(); nrm = side.cross(d).normalized()
    sec = lambda p: [p + side * w / 2 + nrm * h / 2, p - side * w / 2 + nrm * h / 2, p - side * w / 2 - nrm * h / 2, p + side * w / 2 - nrm * h / 2]
    return loft(name, [sec(p0), sec(p1)], mat, True, bevel)

def sweep_rect(name, path, w, h, mat, up=(0, 1, 0), taper=None):
    """Rectangular tube along a path: w along 'up'-ish normal, h along the in-plane side."""
    secs = []; n = len(path); U = Vector(up)
    for i, p in enumerate(path):
        p = Vector(p); t = (Vector(path[min(i + 1, n - 1)]) - Vector(path[max(i - 1, 0)])).normalized()
        side = t.cross(U).normalized(); nrm = side.cross(t).normalized()
        s = taper[i] if taper else 1.0
        secs.append([p + nrm * w / 2 + side * h * s / 2, p - nrm * w / 2 + side * h * s / 2,
                     p - nrm * w / 2 - side * h * s / 2, p + nrm * w / 2 - side * h * s / 2])
    return loft(name, secs, mat, True)

def lathe(name, prof, mat, segs=16, center=(0, 0, 0), bevel=0.0):
    """Surface of revolution about local Z. prof = [(r, z), ...]; r == 0 gives a pole. Open ends are capped."""
    cx, cy, cz = center; verts = []; rings = []
    for (r, z) in prof:
        if r < 1e-6:
            rings.append([len(verts)]); verts.append((cx, cy, cz + z))
        else:
            ring = []
            for k in range(segs):
                a = 2 * pi * k / segs; ring.append(len(verts)); verts.append((cx + r * cos(a), cy + r * sin(a), cz + z))
            rings.append(ring)
    faces = []
    for i in range(len(rings) - 1):
        A, B = rings[i], rings[i + 1]
        if len(A) == 1 and len(B) == 1: continue
        for k in range(segs):
            j = (k + 1) % segs
            if len(A) == 1: faces.append((A[0], B[k], B[j]))
            elif len(B) == 1: faces.append((A[k], B[0], A[j]))
            else: faces.append((A[k], A[j], B[j], B[k]))
    if len(rings[0]) > 1: faces.append(tuple(rings[0]))
    if len(rings[-1]) > 1: faces.append(tuple(rings[-1]))
    return mesh_obj(name, verts, faces, mat, bevel)

def torus(name, center, R, r, normal, mat, seg=12, rseg=6):
    n, u, v = frame_of(normal); c0 = Vector(center); verts = []; faces = []
    for i in range(seg):
        th = 2 * pi * i / seg; cd = u * cos(th) + v * sin(th); c = c0 + cd * R
        for j in range(rseg):
            ph = 2 * pi * j / rseg; verts.append(c + cd * cos(ph) * r + n * sin(ph) * r)
    for i in range(seg):
        for j in range(rseg):
            a = i * rseg + j; b = ((i + 1) % seg) * rseg + j
            c = ((i + 1) % seg) * rseg + (j + 1) % rseg; d = i * rseg + (j + 1) % rseg
            faces.append((a, b, c, d))
    return mesh_obj(name, verts, faces, mat)

def blob(name, center, size, mat, sub=2, jitter=0.12, zmin=None, seed=1, rot=(0, 0, 0), smooth_noise=0.0):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
    rng = random.Random(seed); R = Euler(rot).to_matrix(); off = Vector((rng.uniform(0, 50), rng.uniform(0, 50), rng.uniform(0, 50)))
    for vv in bm.verts:
        p = vv.co.copy()
        f = 1 + rng.uniform(-jitter, jitter) + smooth_noise * mnoise.noise(p * 1.3 + off)
        p = p * f; p = Vector((p.x * size[0], p.y * size[1], p.z * size[2])); p = R @ p + Vector(center)
        if zmin is not None: p.z = max(zmin, p.z)
        vv.co = p
    return bm_obj(name, bm, mat)

def slab_grid(name, top, bot, mat):
    """Closed slab from two row-major grids (rows x cols) of points."""
    R, C = len(top), len(top[0]); verts = [tuple(p) for row in top for p in row] + [tuple(p) for row in bot for p in row]
    o = R * C; faces = []
    for i in range(R - 1):
        for j in range(C - 1):
            a = i * C + j; faces.append((a, a + 1, a + C + 1, a + C)); faces.append((o + a, o + a + C, o + a + C + 1, o + a + 1))
    ring = [(0, j) for j in range(C)] + [(i, C - 1) for i in range(1, R)] + [(R - 1, j) for j in range(C - 2, -1, -1)] + [(i, 0) for i in range(R - 2, 0, -1)]
    for k in range(len(ring)):
        i0, j0 = ring[k]; i1, j1 = ring[(k + 1) % len(ring)]
        a, b = i0 * C + j0, i1 * C + j1; faces.append((a, b, o + b, o + a))
    return mesh_obj(name, verts, faces, mat)

def xform(ob, M):
    ob.data.transform(M); ob.data.update(); return ob

def set_carve_uv(ob, origin, uaxis, vaxis, dirs, min_dot=0.5, max_nz=None):
    """Write CarveUV = planar (u,v) metres about origin on faces whose normal faces one of dirs."""
    me = ob.data
    lay = me.uv_layers.get("CarveUV") or me.uv_layers.new(name="CarveUV")
    o = Vector(origin); U = Vector(uaxis); V = Vector(vaxis); D = [Vector(d).normalized() for d in dirs]
    for p in me.polygons:
        hit = max(p.normal.dot(d) for d in D) > min_dot and (max_nz is None or abs(p.normal.z) < max_nz)
        for li in p.loop_indices:
            if hit:
                co = me.vertices[me.loops[li].vertex_index].co - o
                lay.data[li].uv = (co.dot(U), co.dot(V))
            else:
                lay.data[li].uv = (50.0, 50.0)

def select_only(objs, active=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = active or objs[0]

def drop_empty_slots(ob):
    """CRPG fix for Blender 5.3 (W-1b): the Exact boolean now adds an empty material slot for cutters with no material
    (4.2 did not). Faces on an empty slot go back to slot 0, as in 4.2, and the empty slots are removed."""
    me = ob.data
    mats = list(me.materials)
    keep = [i for i, m in enumerate(mats) if m is not None]
    if len(keep) == len(mats) or not keep: return
    remap = {old: new for new, old in enumerate(keep)}
    idx = [remap.get(p.material_index, 0) for p in me.polygons]
    me.materials.clear()
    for i in keep: me.materials.append(mats[i])
    me.polygons.foreach_set("material_index", idx)

def bool_apply(ob, cutters, transfer=True):
    """Exact boolean difference of a set of cutter objects, applied immediately; cutters are kept for re-use."""
    cc = bpy.data.collections.new(ob.name + "_cut"); bpy.context.scene.collection.children.link(cc)
    for c in cutters: cc.objects.link(c)
    b = ob.modifiers.new("Cut", 'BOOLEAN'); b.operation = 'DIFFERENCE'; b.operand_type = 'COLLECTION'
    b.collection = cc; b.solver = 'EXACT'
    try: b.material_mode = 'TRANSFER' if transfer else 'INDEX'
    except Exception: pass
    select_only([ob]); bpy.ops.object.modifier_apply(modifier=b.name)
    drop_empty_slots(ob)   # CRPG W-1b: Blender 5.3 fix
    for c in cutters: cc.objects.unlink(c)
    bpy.data.collections.remove(cc)
    return ob

def cutter_box(name, x0, x1, y0, y1, z0, z1, mat):
    ob = box(name, x0, x1, y0, y1, z0, z1, mat)
    bpy.context.scene.collection.objects.unlink(ob)
    return ob

def box_uv(me):
    bm = bmesh.new(); bm.from_mesh(me)
    lay = bm.loops.layers.uv.get("BoxUV") or bm.loops.layers.uv.new("BoxUV")
    for f in bm.faces:
        n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = l.vert.co
            if ax == 0: uv = (p.y * (1 if n.x > 0 else -1), p.z)
            elif ax == 1: uv = (p.x * (-1 if n.y > 0 else 1), p.z)
            else: uv = (p.x, p.y)
            l[lay].uv = uv
    bm.to_mesh(me); bm.free()

def clean_mesh(ob, merge=1e-5, shrink=0.0):
    """Post-C1 cleanup (as elder-stair-and-bridge): merge by distance, dissolve degenerate edges/faces,
    collapse the shortest edge of any tri < 1e-6 m2, then close open shells and orient every shell outward."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    clean_bmesh(bm, merge=merge, edge_min=2e-4, sliver=AREA_EPS, passes=8)
    bnd = [e for e in bm.edges if e.is_boundary]
    if bnd:
        res = bmesh.ops.holes_fill(bm, edges=bnd, sides=0)
        nf = [f for f in res["faces"] if len(f.verts) > 3]
        if nf: bmesh.ops.triangulate(bm, faces=nf, quad_method='BEAUTY', ngon_method='BEAUTY')
    bad = [f for f in bm.faces if f.calc_area() < AREA_EPS]
    if bad: bmesh.ops.delete(bm, geom=bad, context='FACES_ONLY')
    bmesh.ops.delete(bm, geom=[e for e in bm.edges if not e.link_faces], context='EDGES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.faces.ensure_lookup_table(); seen = set()
    for f in bm.faces:
        if f.index in seen: continue
        shell = []; stack = [f]; seen.add(f.index); vol = 0.0
        while stack:
            g = stack.pop(); shell.append(g); vs = [x.co for x in g.verts]
            for k in range(1, len(vs) - 1): vol += vs[0].dot(vs[k].cross(vs[k + 1])) / 6.0
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in seen: seen.add(h.index); stack.append(h)
        if vol < 0: bmesh.ops.reverse_faces(bm, faces=shell)
    if shrink > 0:   # W17: pull each closed part in by a fraction of a mm so touching parts never share coincident verts/faces
        bm.normal_update()
        for v in bm.verts: v.co -= v.normal * shrink
    bm.to_mesh(ob.data); bm.free()

UV_CARVE_BOOST = 3.0
def boost_carved_islands(ob, factor):
    """Give carved faces (CarveUV != 50) more texels: scale their UV islands up before re-packing."""
    me = ob.data
    if "CarveUV" not in me.uv_layers or factor <= 1.0: return
    bm = bmesh.new(); bm.from_mesh(me); uvl = bm.loops.layers.uv["UVMap"]; cl = bm.loops.layers.uv["CarveUV"]
    bm.faces.ensure_lookup_table(); isl = {}; cur = 0
    def same(e):
        if len(e.link_loops) != 2: return False
        l1, l2 = e.link_loops
        return ((l1[uvl].uv - l2.link_loop_next[uvl].uv).length < 1e-6 and (l1.link_loop_next[uvl].uv - l2[uvl].uv).length < 1e-6)
    for f in bm.faces:
        if f.index in isl: continue
        stack = [f]; isl[f.index] = cur
        while stack:
            g = stack.pop()
            for e in g.edges:
                if not same(e): continue
                for h in e.link_faces:
                    if h.index not in isl: isl[h.index] = cur; stack.append(h)
        cur += 1
    carved = {isl[f.index] for f in bm.faces if any(abs(l[cl].uv.x - 50.0) > 1e-3 for l in f.loops)}
    for f in bm.faces:
        # CRPG W-1b: Blender 5 dropped per-loop UV selection; face selection (UV sync) does the same job there.
        f.select_set(True)
        try:
            for l in f.loops: l[uvl].select = True; l[uvl].select_edge = True   # so pack_islands sees every island
        except AttributeError: pass
    for i in carved:
        fs = [f for f in bm.faces if isl[f.index] == i]
        pts = [l[uvl].uv.copy() for f in fs for l in f.loops]; c = sum(pts, Vector((0, 0))) / len(pts)
        for f in fs:
            for l in f.loops: l[uvl].uv = c + (l[uvl].uv - c) * factor
    bm.to_mesh(me); bm.free()

def finalize(name, parts, smooth=35.0, margin=0.006, ground=False):
    """Apply modifiers, join into one object at the origin, clean + triangulate, UV unwrap, smooth-by-angle."""
    parts = [p for p in parts if p is not None]
    for p in parts:
        if "CarveUV" not in p.data.uv_layers:
            lay = p.data.uv_layers.new(name="CarveUV")
            for d in lay.data: d.uv = (50.0, 50.0)
    select_only(parts); bpy.ops.object.convert(target='MESH')
    for p in parts: clean_mesh(p, merge=1e-5, shrink=0.0004)   # post-C1 clean per part (merge-by-distance never welds separate parts)
    me = bpy.data.meshes.new(name); anchor = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(anchor)
    select_only(parts + [anchor], anchor); bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = name; ob.data.name = name
    drop_empty_slots(ob)   # CRPG W-1b: Blender 5.3 fix (empty slots after the join)
    if ground:
        zmin = min(v.co.z for v in ob.data.vertices)
        ob.data.transform(Matrix.Translation((0, 0, -zmin)))
    clean_mesh(ob, merge=1e-9)
    uvm = ob.data.uv_layers.new(name="UVMap"); ob.data.uv_layers.active = uvm
    for ang in (60, 45, 35, 25, 15):   # W17: retry the unwrap until the UV map has 0% overlap
        select_only([ob]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=radians(ang), island_margin=margin, scale_to_bounds=False)
        bpy.ops.object.mode_set(mode='OBJECT')
        boost_carved_islands(ob, UV_CARVE_BOOST)
        select_only([ob]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.select_all(action='SELECT')
        bpy.ops.uv.pack_islands(rotate=True, scale=True, margin=0.006)
        bpy.ops.object.mode_set(mode='OBJECT')
        mc = mesh_checks(ob)
        if mc["uv_overlap_cells"] == 0 and mc["uv_in_0_1"]: break
        print("UV_RETRY", name, ang, mc["uv_overlap_cells"])
    box_uv(ob.data)
    ob.data.uv_layers.active = ob.data.uv_layers["UVMap"]; ob.data.uv_layers["UVMap"].active_render = True
    select_only([ob])
    if smooth: bpy.ops.object.shade_smooth_by_angle(angle=radians(smooth), keep_sharp_edges=True)
    else: bpy.ops.object.shade_flat()
    return ob

def mesh_stats(ob):
    me = ob.data
    pts = [v.co for v in me.vertices]
    mn = [round(min(p[i] for p in pts), 3) for i in range(3)]; mx = [round(max(p[i] for p in pts), 3) for i in range(3)]
    return {"verts": len(me.vertices), "tris": sum(len(p.vertices) - 2 for p in me.polygons),
            "degenerate_tris": sum(1 for p in me.polygons if p.area < AREA_EPS),
            "min_tri_area_m2": round(min(p.area for p in me.polygons), 8),
            "non_tri_faces": sum(1 for p in me.polygons if len(p.vertices) != 3),
            "bbox_min": mn, "bbox_max": mx, "size_m": [round(mx[i] - mn[i], 3) for i in range(3)],
            "materials_render": [s.material.name for s in ob.material_slots],
            "w17_checks": {k: v for k, v in mesh_checks(ob).items() if k in ("nonmanifold_edges", "shells", "inward_shells", "degenerate_tris_lt_1e-9", "sliver_tris_lt_1e-6", "uv_in_0_1", "uv_overlap_cells")}}

# ------------------------------------------------------------------ figure, layout, camera, lights, render
def scale_figure(M, name, loc, coll, rot_z=0.0):
    parts = [frustum(name + "_legs", (-0.17, 0.17, -0.12, 0.12), (-0.2, 0.2, -0.13, 0.13), 0.0, 0.9, M["figure"]),
             frustum(name + "_torso", (-0.2, 0.2, -0.13, 0.13), (-0.25, 0.25, -0.14, 0.14), 0.9, 1.52, M["figure"]),
             frustum(name + "_neck", (-0.06, 0.06, -0.06, 0.06), (-0.06, 0.06, -0.06, 0.06), 1.50, 1.58, M["figure"])]
    me = bpy.data.meshes.new(name + "_head"); bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.115)
    bmesh.ops.translate(bm, verts=bm.verts[:], vec=(0, 0, 1.685)); bm.to_mesh(me); bm.free()
    h = bpy.data.objects.new(name + "_head", me); bpy.context.scene.collection.objects.link(h)
    h.data.materials.append(M["figure"]); parts.append(h)
    select_only(parts); bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = name
    for c in ob.users_collection: c.objects.unlink(ob)
    coll.objects.link(ob); ob.location = loc; ob.rotation_euler = (0, 0, radians(rot_z))
    return ob

def instance(src, coll, loc=(0, 0, 0), rot_z=0.0, name=None):
    ob = bpy.data.objects.new(name or (src.name + "_inst"), src.data)
    coll.objects.link(ob); ob.location = loc; ob.rotation_euler = (0, 0, radians(rot_z))
    return ob

def new_coll(sc, name):
    c = bpy.data.collections.new(name); sc.collection.children.link(c); return c

def world_points(objs):
    bpy.context.view_layer.update(); pts = []
    for o in objs:
        for c in o.bound_box: pts.append(o.matrix_world @ Vector(c))
    return pts

def setup_camera(name, pts, elev, azim, margin=1.10, aspect=16 / 9, shift=(0, 0)):
    cam_d = bpy.data.cameras.new(name); cam_d.type = 'ORTHO'; cam_d.clip_end = 2000
    cam = bpy.data.objects.new(name, cam_d); bpy.context.scene.collection.objects.link(cam)
    rot = Euler((radians(90 - elev), 0, radians(azim)))
    m = rot.to_matrix(); right, up, back = m.col[0], m.col[1], m.col[2]
    us = [p.dot(right) for p in pts]; vs = [p.dot(up) for p in pts]; ws = [p.dot(back) for p in pts]
    uc, vc = (max(us) + min(us)) / 2, (max(vs) + min(vs)) / 2
    du, dv = max(us) - min(us), max(vs) - min(vs)
    cam.location = right * (uc + shift[0]) + up * (vc + shift[1]) + back * (max(ws) + 200)
    cam.rotation_euler = rot
    cam_d.ortho_scale = max(du, dv * aspect) * margin
    return cam

def setup_world_and_lights(sc, M, key=4.2):
    w = bpy.data.worlds.new("World"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.19, 0.19, 0.20, 1); bg.inputs[1].default_value = 0.45
    fl = bpy.data.meshes.new("Backdrop"); bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=300); bm.to_mesh(fl); bm.free()
    flo = bpy.data.objects.new("Backdrop_MidGrey", fl); sc.collection.objects.link(flo); fl.materials.append(M["floor"])
    def light(name, energy, direction, color, angle):
        d = bpy.data.lights.new(name, 'SUN'); d.energy = energy; d.color = color; d.angle = radians(angle)
        o = bpy.data.objects.new(name, d); sc.collection.objects.link(o)
        o.rotation_euler = Vector(direction).to_track_quat('Z', 'Y').to_euler()
    light("Key_Sun", key, (-0.55, -1.0, 1.25), (1.0, 0.95, 0.88), 3.0)
    light("Fill_Sun", key * 0.22, (1.0, -0.35, 0.6), (0.95, 0.94, 0.92), 12.0)
    light("Rim_Sun", key * 0.28, (0.4, 1.0, 0.8), (0.96, 0.95, 0.93), 6.0)
    return flo

def setup_render(sc, exposure=-0.85, samples=72):
    r = sc.render; r.engine = 'CYCLES'; r.resolution_x = 1600; r.resolution_y = 900; r.resolution_percentage = 100
    r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'; r.film_transparent = False
    sc.cycles.device = 'CPU'; sc.cycles.samples = 24 if QUICK else 26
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

# ------------------------------------------------------------------ bake + export
def bake_piece(sc, ob, size=1024, rough=0.85):
    col = bpy.data.images.new("T_" + ob.name + "_BaseColor", size, size, alpha=False)
    nrm = bpy.data.images.new("T_" + ob.name + "_Normal", size, size, alpha=False)
    col.colorspace_settings.name = 'sRGB'; nrm.colorspace_settings.name = 'Non-Color'
    nodes = []
    for i, slot in enumerate(ob.material_slots):
        m = slot.material.copy(); m.name = slot.material.name + "_" + ob.name + "_bake"
        nc = m.node_tree.nodes.new("ShaderNodeTexImage"); nc.image = col
        nn = m.node_tree.nodes.new("ShaderNodeTexImage"); nn.image = nrm
        slot.material = m; nodes.append((m, nc, nn))
    select_only([ob]); ob.data.uv_layers.active = ob.data.uv_layers["UVMap"]
    for m, nc, nn in nodes: m.node_tree.nodes.active = nc; nc.select = True
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, margin=8, use_clear=True)
    for m, nc, nn in nodes: m.node_tree.nodes.active = nn; nn.select = True
    bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', margin=8, use_clear=True)
    os.makedirs(TEX, exist_ok=True)
    out = {}
    for img in (col, nrm):
        fp = os.path.join(TEX, img.name + ".png"); img.filepath_raw = fp; img.file_format = 'PNG'; img.save()
        out[img.name] = fp
    em, nt, bsdf = new_mat("M_" + ob.name)
    tc = nt.nodes.new("ShaderNodeTexImage"); tc.image = col
    nt.links.new(tc.outputs["Color"], bsdf.inputs["Base Color"])
    tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = nrm; tn.image.colorspace_settings.name = 'Non-Color'
    nm = nt.nodes.new("ShaderNodeNormalMap"); nm.space = 'TANGENT'; nm.uv_map = "UVMap"
    nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = rough; bsdf.inputs["Metallic"].default_value = 0.0
    ob.data.materials.clear(); ob.data.materials.append(em)
    for p in ob.data.polygons: p.material_index = 0
    for ln in ("BoxUV", "CarveUV"):
        if ln in ob.data.uv_layers: ob.data.uv_layers.remove(ob.data.uv_layers[ln])
    ob.data.uv_layers.active = ob.data.uv_layers["UVMap"]
    try:
        import numpy as np
        a = np.empty(size * size * 4, dtype=np.float32); nrm.pixels.foreach_get(a); a = a.reshape(-1, 4)
        out["normal_rg_std"] = round(float(a[:, :2].std()), 4)
    except Exception as e:
        out["normal_rg_std"] = str(e)
    return out

def export_sel(objs, base):
    select_only(objs); out = {}
    bpy.ops.export_scene.gltf(filepath=base + ".glb", export_format='GLB', use_selection=True,
                              export_apply=True, export_yup=True, export_materials='EXPORT')
    out["glb"] = base + ".glb"
    try:
        bpy.ops.export_scene.fbx(filepath=base + ".fbx", use_selection=True, apply_unit_scale=True,
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                                 object_types={'MESH'}, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                                 path_mode='COPY', embed_textures=True, bake_space_transform=False)
        out["fbx"] = base + ".fbx"
    except Exception as e:
        out["fbx_error"] = str(e)
    return out

# ------------------------------------------------------------------ verification (re-import every export headless)
def glb_info(fp):
    data = open(fp, 'rb').read()
    clen, ctype = struct.unpack_from('<II', data, 12); js = json.loads(data[20:20 + clen].decode())
    acc = js['accessors']; meshes = js.get('meshes', []); nodes = js.get('nodes', [])
    verts = tris = 0; per = []
    for nd in nodes:
        if 'mesh' not in nd: continue
        mv = mt = 0; uvsets = set()
        for pr in meshes[nd['mesh']]['primitives']:
            mv += acc[pr['attributes']['POSITION']]['count']; mt += acc[pr['indices']]['count'] // 3
            uvsets |= {k for k in pr['attributes'] if k.startswith('TEXCOORD')}
        verts += mv; tris += mt
        per.append({"node": nd.get('name'), "verts": mv, "tris": mt, "uv_sets": sorted(uvsets),
                    "translation": [round(x, 3) for x in nd.get('translation', [0, 0, 0])],
                    "rotation": [round(x, 4) for x in nd.get('rotation', [0, 0, 0, 1])]})
    mats = js.get('materials', [])
    return {"glb_verts": verts, "glb_tris": tris, "nodes": per, "materials": len(mats),
            "all_mats_basecolor_tex": all('baseColorTexture' in m.get('pbrMetallicRoughness', {}) for m in mats),
            "all_mats_normal_tex": all('normalTexture' in m for m in mats),
            "embedded_images": len(js.get('images', [])), "bytes": len(data)}

def verify_all():
    import numpy as np
    res = {}
    for fn in sorted(os.listdir(EXP)):
        fp = os.path.join(EXP, fn)
        if fn.endswith('.glb'):
            info = glb_info(fp)
            reset(); bpy.ops.import_scene.gltf(filepath=fp)
            obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
            tri = deg = 0; zmin = 1e9; uvmin = [1e9, 1e9]; uvmax = [-1e9, -1e9]; minarea = 1e9; uvl = []
            for o in obs:
                me = o.data; mw = o.matrix_world
                tri += sum(len(p.vertices) - 2 for p in me.polygons)
                for p in me.polygons:
                    minarea = min(minarea, p.area)
                    if p.area < AREA_EPS: deg += 1
                zmin = min(zmin, min((mw @ v.co).z for v in me.vertices))
                uvl.append(len(me.uv_layers))
                if me.uv_layers:
                    a = np.empty(len(me.loops) * 2, dtype=np.float32); me.uv_layers[0].data.foreach_get('uv', a)
                    a = a.reshape(-1, 2); uvmin = [min(uvmin[i], float(a[:, i].min())) for i in range(2)]
                    uvmax = [max(uvmax[i], float(a[:, i].max())) for i in range(2)]
            imgs = sorted({(i.name, i.size[0], i.size[1]) for i in bpy.data.images if i.size[0] > 0})
            nmap = all(any(n.type == 'NORMAL_MAP' and n.outputs[0].is_linked for n in m.node_tree.nodes)
                       for m in bpy.data.materials if m.users and m.node_tree)
            info.update({"import_tris": tri, "degenerate_tris": deg, "min_tri_area_m2": round(minarea, 8),
                         "ground_zmin_m": round(zmin, 3), "uv_layers_per_mesh": sorted(set(uvl)),
                         "uv_min": [round(x, 4) for x in uvmin], "uv_max": [round(x, 4) for x in uvmax],
                         "images": imgs, "normal_map_wired": nmap,
                         "object_origins": sorted({tuple(round(x, 3) for x in o.location) for o in obs})})
            res[fn] = info
        elif fn.endswith('.fbx'):
            reset()
            try:
                bpy.ops.import_scene.fbx(filepath=fp)
                obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
                tri = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in obs)
                nmap = any(n.type == 'NORMAL_MAP' for m in bpy.data.materials if m.node_tree for n in m.node_tree.nodes)
                imgs = sorted({(i.name, i.size[0]) for i in bpy.data.images if i.size[0] > 0})
                res[fn] = {"fbx_tris": tri, "fbx_objects": len(obs), "fbx_normal_map_node": nmap, "fbx_images": imgs,
                           "bytes": os.path.getsize(fp)}
            except Exception as e:
                res[fn] = {"fbx_import_error": str(e)}
    with open(os.path.join(ROOT, "verify_report.json"), "w") as f: json.dump(res, f, indent=2)
    print("VERIFY_DONE", len(res))

# ------------------------------------------------------------------ generic kit runner
def run_kit(kit_name, build_fn, layout_fn, files, rough=None, exposure=-0.85, key=4.2):
    """build_fn(M) -> list of piece objects at origin; layout_fn(sc, M, P) -> (renders, combos)
    renders = [(filename, camera, [collections])]; combos = [(export_basename, [objects])]."""
    if DO_VERIFY:
        verify_all(); return
    sc = reset(); M = build_materials()
    pieces = build_fn(M)
    kit = new_coll(sc, "Kit_Pieces_AtOrigin")
    for p in pieces:
        for c in p.users_collection: c.objects.unlink(p)
        kit.objects.link(p)
    P = {p.name: p for p in pieces}
    report = {"kit": kit_name, "blender": bpy.app.version_string, "pieces": {p.name: mesh_stats(p) for p in pieces}}
    report["total_blender_verts"] = sum(v["verts"] for v in report["pieces"].values())
    report["total_tris"] = sum(v["tris"] for v in report["pieces"].values())
    setup_world_and_lights(sc, M, key)
    setup_render(sc, exposure)
    renders, combos = layout_fn(sc, M, P)
    allc = [c for c in sc.collection.children]
    kit.hide_render = True
    os.makedirs(REN, exist_ok=True); os.makedirs(EXP, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, kit_name + ".blend"))
    if DO_RENDER:
        for fn, cam, colls in renders:
            render_to(sc, cam, os.path.join(REN, fn), colls, allc)
    if DO_EXPORT:
        sc.cycles.samples = 1   # W17 polite texture bake
        for c in allc: c.hide_render = True
        kit.hide_render = False
        report["textures"] = {}
        for p in pieces:
            report["textures"][p.name] = bake_piece(sc, p, 1024, (rough or {}).get(p.name, 0.85))
        report["exports"] = {}
        for p in pieces:
            report["exports"][p.name] = export_sel([p], os.path.join(EXP, files[p.name]))
        for base, objs in combos:
            report["exports"][base] = export_sel(objs, os.path.join(EXP, base))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, kit_name + "-baked-export.blend"), copy=True)
    with open(os.path.join(ROOT, "build_report.json"), "w") as f: json.dump(report, f, indent=2)
    print("REPORT_JSON", json.dumps({k: v for k, v in report.items() if k != "exports"}))

def build_materials():
    M = {}
    M["figure"] = flat_mat("M_ScaleFigure", (0.035, 0.035, 0.038), 0.7)
    M["floor"] = flat_mat("M_Backdrop_MidGrey", (0.20, 0.20, 0.20), 1.0)
    M["wood"] = wood_mat("M_Wood_Weathered", (0.085, 0.062, 0.042), boards=0.0)
    M["wood_dark"] = wood_mat("M_Wood_Dark", (0.055, 0.04, 0.03))
    M["iron"] = iron_mat()
    M["rope"] = plain_mat("M_Rope", (0.12, 0.09, 0.05), 0.95, 0.2, 20.0)
    M["snow"] = snow_mat()
    M["void"] = flat_mat("M_Void", (0.008, 0.008, 0.009), 1.0)
    M["mound"] = snowgrass_mat("M_Mound_SnowGrass", 0.82)
    # W17: weathered grey granite fieldstone with speckle, chisel marks, lichen and white snow; spirals/knotwork only
    M["kerb_tri"] = rock_mat("M_Kerb_Granite_Triskele", (0.15, 0.148, 0.14), (0.28, 0.275, 0.26), carve='triskele', crmax=0.34, snow=0.8, edge=(0.36, 0.35, 0.33))
    M["kerb_knot"] = rock_mat("M_Kerb_Granite_Knotwork", (0.15, 0.148, 0.14), (0.28, 0.275, 0.26), carve='braid', crmax=0.17, snow=0.8, edge=(0.36, 0.35, 0.33))
    M["portal_jamb"] = rock_mat("M_Portal_Jamb_Knotwork", (0.16, 0.155, 0.145), (0.29, 0.28, 0.265), lichen_amt=0.35, carve='braid', crmax=0.15, edge=(0.36, 0.35, 0.33))
    M["portal_lintel"] = rock_mat("M_Portal_Lintel_Triskele_Knotwork", (0.16, 0.155, 0.145), (0.29, 0.28, 0.265), lichen_amt=0.35, carve='braid_triskele', crmax=0.15, edge=(0.36, 0.35, 0.33))
    M["lining"] = rock_mat("M_Lining_Hewn_Granite", (0.15, 0.145, 0.135), (0.27, 0.26, 0.24), lichen_amt=0.3, edge=(0.34, 0.33, 0.31))
    M["seal"] = fieldstone_mat("M_Doorway_Seal_Fieldstone", (0.17, 0.165, 0.155), (0.27, 0.26, 0.245), (0.06, 0.055, 0.05), 5.0, 0.4)
    M["floor_st"] = fieldstone_mat("M_Floor_Flags_Granite", (0.16, 0.15, 0.14), (0.24, 0.23, 0.21), (0.07, 0.065, 0.06), 1.6, 0.0)
    M["earth"] = plain_mat("M_Earth_Section", (0.085, 0.055, 0.032), 0.95, 0.3, 4.0)
    M["straw"] = plain_mat("M_Dry_Grass", (0.2, 0.15, 0.07), 0.9, 0.2)
    M["clay"] = plain_mat("M_Clay", (0.30, 0.15, 0.07), 0.8, 0.15)
    M["ribbon"] = cloth_mat("M_Ribbon_Ochre", (0.42, 0.26, 0.06), sw=0.3)
    return M

KIT = "barrow-no-one-enters"
R = 7.0; H = 3.4
def zdome(r): return H * max(0.0, 1 - (min(r, R) / R) ** 2.4) ** 0.75
def dome(M):
    prof = [(0, H)] + [(R * i / 14, zdome(R * i / 14)) for i in range(1, 14)] + [(R, 0.0), (0, 0.0)]
    ob = lathe("dome", prof, M["mound"], 40)
    for v in ob.data.vertices:
        if v.co.z > 0.05: v.co.z += 0.12 * mnoise.noise(v.co * 0.45)
    return ob
def kerb(M, keep):
    out = []
    for i in range(40):
        th = 2 * pi * i / 40 + 0.02 * mnoise.noise(Vector((i * 0.7, 1.3, 0.0)))
        rk = 7.15 + 0.14 * mnoise.noise(Vector((i * 0.9, 4.1, 0.0)))   # W17: irregular hand-set kerb, not a clean ring
        c = Vector((rk * cos(th), rk * sin(th), 0.42))
        if abs(c.x) < 1.3 and c.y < 0: continue
        if not keep(c): continue
        tri = (i % 2 == 0)
        ob = blob("kerb", c, (0.27, 0.5, 0.52), M["kerb_tri"] if tri else M["kerb_knot"], 2, 0.06, -0.05, i, (0, 0, th))
        n = Vector((cos(th), sin(th), 0)); t = Vector((-sin(th), cos(th), 0))
        if tri: set_carve_uv(ob, c, t, Vector((0, 0, 1)), [n], 0.35, 0.5)      # triskele of three spirals
        else: set_carve_uv(ob, c, Vector((0, 0, 1)), t, [n], 0.35, 0.5)         # (W17 polish: side faces only, so no clipped band edge / stray glyph on the sloped top) horizontal braided knotwork band
        out.append(ob)
    return out
def ring_drift(M):
    top = []; bot = []; NT = 64
    for i in range(6):
        rt = []; rb = []
        rr0 = 6.75 + 2.25 * i / 5
        for j in range(NT):
            th = 2 * pi * j / NT
            rr = rr0 + (i / 5) * 0.9 * mnoise.noise(Vector((cos(th) * 1.7, sin(th) * 1.7, 9.0)))   # W17: wind-blown irregular drift edge
            x, y = rr * cos(th), rr * sin(th)
            hd = 0.55 + 0.3 * (0.5 + 0.5 * mnoise.noise(Vector((cos(th) * 2, sin(th) * 2, 4))))
            if y < 0 and abs(cos(th)) < 0.22: hd = 0.35
            h = max(0.03, hd * (1 - i / 5) ** 1.4)
            rt.append((x, y, h)); rb.append((x, y, -0.02))
        top.append(rt + [rt[0]]); bot.append(rb + [rb[0]])
    ob = slab_grid("ring_drift", top, bot, M["snow"])
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    seam = [f for f in bm.faces if all(abs(v.co.y) < 1e-4 and v.co.x > 6.0 for v in f.verts)]   # W17 fix: drop the doubled internal wall at the ring seam (was 12 non-manifold edges)
    if seam: bmesh.ops.delete(bm, geom=seam, context='FACES_ONLY')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bm.to_mesh(ob.data); bm.free()
    return ob
def facade(M, half=False, closed=False):
    p = []
    for s in ((-1,) if half else (-1, 1)):
        for k, (z0, z1) in enumerate(((0, 0.45), (0.47, 0.9), (0.92, 1.3))):
            jb = box("jamb", s * 0.5, s * (0.95 - 0.04 * k), -5.78, -5.3, z0, z1, M["portal_jamb"], 0.03)
            set_carve_uv(jb, (s * 0.72, -5.78, 0.65), (1, 0, 0), (0, 0, 1), [(0, -1, 0)], 0.6); p.append(jb)
    lt = box("lintel", -1.1, 0 if half else 1.1, -5.88, -5.1, 1.3, 1.66, M["portal_lintel"], 0.04)
    set_carve_uv(lt, (0, -5.88, 1.48), (0, 0, 1), (1, 0, 0), [(0, -1, 0)], 0.6); p.append(lt)
    p.append(blob("lintel_snow", (-0.3 if half else 0, -5.5, 1.66), (0.75 if half else 1.0, 0.42, 0.14), M["snow"], 2, 0.1, 1.6, 3))
    for s in ((-1,) if half else (-1, 1)):
        p.append(blob("door_drift", (s * 0.75, -5.95, 0), (0.55, 0.5, 0.6), M["snow"], 2, 0.12, -0.02, 5 + s))
    p.append(blob("threshold_drift", (-0.25 if half else 0, -6.05, 0), (0.55 if half else 0.75, 0.45, 0.22), M["snow"], 2, 0.1, -0.02, 9))
    if closed:
        p.append(box("door_seal", -0.5, 0.5, -5.45, -5.15, 0.0, 1.3, M["seal"]))   # backing
        rs = random.Random(21)   # W17 polish: three courses of individual granite blocks proud of the notch's earth face (y -5.5) so the seal reads as stacked stone
        for k, (z0, z1) in enumerate(((0.0, 0.43), (0.43, 0.86), (0.86, 1.3))):
            x = -0.5 + (0.0 if k != 1 else 0.0)
            while x < 0.5 - 0.05:
                L = min(rs.uniform(0.28, 0.46), 0.5 - x)
                if 0.5 - (x + L) < 0.12: L = 0.5 - x
                p.append(box("seal_blk", x + 0.012, x + L - 0.012, -5.78, -5.4, z0 + 0.012, z1 - 0.012, M["lining"], 0.03)); x += L
    for s in ((-1,) if half else (-1, 1)):
        for y0 in (-6.9, -6.4, -5.9):
            hh = max(0.25, zdome(Vector((1.0, y0, 0)).length) - 0.08)
            p.append(box("sidewall", s * 0.98, s * 1.08, y0, y0 + 0.48, 0, hh, M["lining"], 0.03))
    return p
def lining(M, half=False):
    p = []; rng = random.Random(4)
    def wall_y(x0, x1, y0, y1, zs):
        for (z0, z1) in zs:
            y = y0
            while y < y1 - 0.05:
                L = min(rng.uniform(0.5, 0.8), y1 - y); p.append(box("blk", x0, x1, y + 0.01, y + L - 0.01, z0 + 0.01, z1 - 0.01, M["lining"], 0.03)); y += L
    def wall_x(x0, x1, y0, y1, zs):
        for (z0, z1) in zs:
            x = x0
            while x < x1 - 0.05:
                L = min(rng.uniform(0.5, 0.8), x1 - x); p.append(box("blk", x + 0.01, x + L - 0.01, y0, y1, z0 + 0.01, z1 - 0.01, M["lining"], 0.03)); x += L
    pz = ((0.06, 0.48), (0.48, 0.9), (0.9, 1.3)); cz = ((0.06, 0.55), (0.55, 1.05), (1.05, 1.55), (1.55, 2.0))
    sides = (-1,) if half else (-1, 1)
    for s in sides:
        wall_y(min(s * 0.5, s * 0.82), max(s * 0.5, s * 0.82), -5.3, -2.28, pz)
        wall_y(min(s * 1.4, s * 1.72), max(s * 1.4, s * 1.72), -2.28, 1.48, cz)
        wall_x(min(s * 0.5, s * 1.4), max(s * 0.5, s * 1.4), -2.28, -2.0, cz)
    wall_x(-1.4, 0.0 if half else 1.4, 1.2, 1.48, cz)
    wall_x(-0.5, 0.0 if half else 0.5, -2.28, -2.0, ((1.3, 2.0),))
    xr = 0.0 if half else 0.85
    y = -5.3
    while y < -2.3:
        p.append(box("cap", -0.85, xr, y + 0.01, y + 0.6, 1.3, 1.58, M["lining"], 0.03)); y += 0.62
    y = -2.3
    while y < 1.45:
        p.append(box("ccap", -1.75, 0.0 if half else 1.75, y + 0.01, min(1.5, y + 0.95), 2.0, 2.3, M["lining"], 0.04)); y += 0.96
    p.append(box("floor_p", -0.5, 0.0 if half else 0.5, -5.3, -2.0, 0, 0.06, M["floor_st"]))
    p.append(box("floor_c", -1.4, 0.0 if half else 1.4, -2.0, 1.2, 0, 0.06, M["floor_st"]))
    return p
def tufts(M, keep):
    p = []; rng = random.Random(8)
    for i in range(22):
        r = rng.uniform(0.5, 5.2); th = rng.uniform(0, 2 * pi); x, y = r * cos(th), r * sin(th)
        if not keep(Vector((x, y, 0))) or (abs(x) < 1.3 and y < -4.5): continue
        z = zdome(r) - 0.06
        for k in range(3):
            a = rng.uniform(0, 2 * pi); tip = (x + 0.12 * cos(a), y + 0.12 * sin(a), z + rng.uniform(0.25, 0.4))
            p.append(mesh_obj("tuft", [(x - 0.03, y, z), (x + 0.03, y, z), (x, y + 0.03, z), tip], [(0, 1, 2), (0, 3, 1), (1, 3, 2), (2, 3, 0)], M["straw"]))
    return p
def offerings(M):
    p = []
    for (x, y, mat) in ((-0.55, 0.2, M["clay"]), (-0.28, 0.32, M["clay"]), (-0.65, -0.12, M["wood"])):
        p.append(lathe("bowl", [(0, 0.025), (0.09, 0.03), (0.115, 0.08), (0.13, 0.08), (0.105, 0.012), (0.06, 0.0), (0, 0.0)], mat, 14, (x, y, 0)))
    p.append(rod("post", (0, 0, 0), (0.05, 0.03, 1.35), 0.06, 0.05, M["wood"], 8))
    p.append(rod("wrap", (0.038, 0.023, 1.02), (0.042, 0.025, 1.12), 0.066, 0.066, M["ribbon"], 8))
    for k in range(4):
        a = pi / 2 * k + 0.4; ox, oy = 0.07 * cos(a), 0.07 * sin(a)
        p.append(beam("ribbon", (0.04 + ox, 0.024 + oy, 1.07), (0.04 + ox * 1.9, 0.024 + oy * 1.9, 0.5 + 0.08 * k), 0.05, 0.01, M["ribbon"], up=(-sin(a), cos(a), 0)))
    P0, P1 = Vector((0.3, -0.4, 0.025)), Vector((1.5, 0.3, 0.025))
    p.append(rod("spear_a", P0, P1, 0.025, mat=M["wood"], segs=7))
    d = (P1 - P0).normalized()
    p.append(rod("socket", P1 - d * 0.02, P1 + d * 0.12, 0.03, 0.022, M["iron"], 7))
    tip = P1 + d * 0.45; sdir = Vector((-d.y, d.x, 0)); b0 = P1 + d * 0.12
    mid = P1 + d * 0.22
    p.append(mesh_obj("blade", [tuple(b0), tuple(mid + sdir * 0.06), tuple(tip), tuple(mid - sdir * 0.06), tuple(mid + Vector((0, 0, 0.012))), tuple(mid - Vector((0, 0, 0.012)))],
                      [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (1, 0, 5), (2, 1, 5), (3, 2, 5), (0, 3, 5)], M["iron"]))
    Q0, Q1 = Vector((1.6, -0.5, 0.025)), Vector((0.7, 0.15, 0.0935))
    p.append(rod("spear_b", Q0, Q1, 0.025, mat=M["wood"], segs=7))
    for (E, dd) in ((P0, -d), (Q1, (Q1 - Q0).normalized())):
        for k in range(3):
            a = 2 * pi * k / 3; off = Vector((0.012 * cos(a) * -dd.y, 0.012 * cos(a) * dd.x, 0.012 * sin(a)))
            p.append(rod("splinter", E + off, E + off * 1.4 + dd * (0.06 + 0.03 * k), 0.012, 0.003, M["wood"], 4))
    return p

def build_pieces(M):
    earth = M["earth"]
    notch = lambda: cutter_box("notch", -1.0, 1.0, -9.5, -5.5, -0.5, 5, earth)
    cav = lambda: [cutter_box("cav_p", -0.85, 0.85, -5.6, -2.2, -0.3, 1.6, earth), cutter_box("cav_c", -1.75, 1.75, -2.3, 1.5, -0.3, 2.32, earth)]
    half = lambda: cutter_box("half", 0.0, 30, -30, 30, -5, 10, earth)
    allk = lambda c: True
    d1 = bool_apply(dome(M), [notch()])
    closed = finalize("barrow_mound_closed", [d1, ring_drift(M)] + kerb(M, allk) + facade(M, closed=True) + tufts(M, allk), 45, ground=False)
    d2 = bool_apply(dome(M), [notch()] + cav())
    opened = finalize("barrow_mound_open", [d2, ring_drift(M)] + kerb(M, allk) + facade(M) + tufts(M, allk), 45)
    lin = finalize("barrow_passage_chamber", lining(M), 30)
    off = finalize("barrow_offerings", offerings(M), 35)
    d3 = bool_apply(dome(M), [notch(), half()] + cav())
    rd = bool_apply(ring_drift(M), [half()])
    kl = lambda c: c.x < -0.55
    cut = finalize("barrow_cutaway_section", [d3, rd] + kerb(M, kl) + facade(M, half=True) + lining(M, half=True) + tufts(M, kl), 45)
    return [closed, opened, lin, off, cut]

FILES = {"barrow_mound_closed": "barrow-mound-closed-exterior", "barrow_mound_open": "barrow-mound-open-walkable",
         "barrow_passage_chamber": "barrow-passage-chamber-lining", "barrow_offerings": "barrow-offerings-set",
         "barrow_cutaway_section": "barrow-cutaway-section"}
OFF = (-0.6, -10.4, 0)
def layouts(sc, M, P):
    ext = new_coll(sc, "Layout_Exterior")
    a = instance(P["barrow_mound_closed"], ext); b = instance(P["barrow_offerings"], ext, OFF)
    scale_figure(M, "Fig", (2.2, -10.0, 0), ext)
    inn = new_coll(sc, "Layout_Interior")
    i1 = instance(P["barrow_mound_open"], inn); i2 = instance(P["barrow_passage_chamber"], inn); i3 = instance(P["barrow_offerings"], inn, OFF)
    cutc = new_coll(sc, "Layout_Cutaway")
    c1 = instance(P["barrow_cutaway_section"], cutc)   # W17: cutaway layout shows only the empty section
    scale_figure(M, "Fig3", (0.3, -11.6, 0), cutc, 90)
    cam1 = setup_camera("Cam_Overview", world_points([a, b]), 30, 30, 1.06)
    cam2 = setup_camera("Cam_Cutaway", world_points([c1]), 10, 90, 1.04)
    cam4 = setup_camera("Cam_Chamber", [Vector(p) for p in ((0, -5.6, 0), (0, 1.7, 0), (0, -5.6, 2.45), (0, 1.7, 2.45))], 14, 90, 1.12)
    cam5 = setup_camera("Cam_Portal", [Vector(p) for p in ((-2.9, -7.3, 0), (2.9, -7.3, 0), (-2.9, -5.2, 1.95), (2.9, -5.2, 1.95))], 12, 0, 1.06)
    close = [Vector(p) for p in ((-2.5, -11.5, 0), (2.5, -11.5, 0), (-2.5, -5.0, 2.2), (2.5, -5.0, 2.2))]
    cam3 = setup_camera("Cam_Door", close, 20, 20, 1.08)
    return ([("preview-overview-iso.png", cam1, [ext]), ("preview-cutaway-section.png", cam2, [cutc]),
             ("preview-closeup-doorway-offerings.png", cam3, [ext]),
             ("preview-closeup-empty-chamber-cutaway.png", cam4, [cutc]), ("preview-closeup-portal-kerb-carvings.png", cam5, [ext])],
            [("barrow-assembly-exterior", [a, b]), ("barrow-assembly-interior-walkable", [i1, i2, i3])])
def main():
    run_kit(KIT, build_pieces, layouts, FILES, exposure=-1.1)
main()
