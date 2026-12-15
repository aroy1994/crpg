"""Nature set library: tree skeletons, bark tubes (baked from a high poly with _lib/mk.py), alpha-cut foliage cards on the
shared `nature_foliage` atlas (Nature/atlas.py), rocks baked from a faceted high poly, the vertex-colour attributes,
preview renders and FBX export.

Attributes (one colour layer per piece, per face corner, linear, exported as the FBX's only vertex colour):
  foliage pieces (trees, bushes, clumps): `sway`
      R = 0 at the trunk base (or a clump's roots), rising along the branches to 1 at the branch tips and card tips
      G = phase: one random value per main limb (inherited by its twigs and leaf cards), per card on clumps
      B = flutter: 0 on bark, on a card 0 at its stem edge rising to 1 at its far edge (leaf-level shiver)
  rocks: `wear`  R = damp at the foot, G = 0 (unused), B = moss on up-facing and north (-y) faces

Blender axes: z up, the front faces -y (north, as in Town), origin = trunk base / middle of the footprint on the ground.
"""
import math, os, sys, json
import bpy, bmesh
import numpy as np
from mathutils import Vector, kdtree

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
sys.path.insert(0, os.path.join(ROOT, "_lib"))
sys.path.insert(0, HERE)
import mk  # noqa: E402
import atlas  # noqa: E402

ATLAS = atlas.NAME
ATLAS_DIR = os.path.join(HERE, "maps", ATLAS)


def unit(v):
    v = np.asarray(v, float)
    return v / max(np.linalg.norm(v), 1e-9)


# ======================================================================================================================
# Skeleton
# ======================================================================================================================

class Branch:
    def __init__(self, pts, radii, level, phase, plen0=0.0):
        self.pts = np.asarray(pts, float); self.r = np.asarray(radii, float)
        self.level, self.phase = level, phase
        seg = np.linalg.norm(np.diff(self.pts, axis=0), axis=1)
        self.plen = plen0 + np.concatenate([[0], np.cumsum(seg)])

    def at(self, f):
        """Point, direction, radius and path length at fraction f of the branch."""
        L = self.plen - self.plen[0]
        d = f * L[-1]
        i = min(int(np.searchsorted(L, d, side="right") - 1), len(L) - 2)
        t = (d - L[i]) / max(L[i + 1] - L[i], 1e-9)
        p = self.pts[i] + (self.pts[i + 1] - self.pts[i]) * t
        return p, unit(self.pts[i + 1] - self.pts[i]), self.r[i] + (self.r[i + 1] - self.r[i]) * t, self.plen[0] + d


def grow(p0, d0, L, n, rng, wander=0.1, gravity=0.0, up=0.0, tip_up=0.0, r0=0.1, r1=0.02, rexp=1.0):
    """A polyline from p0 heading d0, wandering, bending down (gravity) or up, more toward the tip."""
    pts = [np.asarray(p0, float)]
    d = unit(d0)
    for i in range(n):
        f = (i + 1) / n
        d = unit(d + rng.normal(0, wander, 3) + np.array([0, 0, up - gravity * f + tip_up * f * f]))
        pts.append(pts[-1] + d * L / n)
    f = np.linspace(0, 1, n + 1)
    radii = r1 + (r0 - r1) * (1 - f) ** rexp
    return np.array(pts), radii


def dir_from(az, el):
    return np.array([math.cos(el) * math.cos(az), math.cos(el) * math.sin(az), math.sin(el)])


def perp_dir(d, rng, spread):
    """A direction rotated away from d by about `spread` radians, toward a random side."""
    a = unit(np.cross(d, rng.normal(0, 1, 3)))
    return unit(d * math.cos(spread) + a * math.sin(spread))


# ======================================================================================================================
# Bark (high poly materials and tube parts)
# ======================================================================================================================

def mat_bark(name, kind):
    """Bark for the bake. gco.x runs along the branch (m), gco.y/z go round it (m at the branch's base radius)."""
    m, nt = mk._new_mat(name)
    g = nt.attr()
    geo = nt.n.new("ShaderNodeNewGeometry")
    nz = nt.sep(geo.outputs["Normal"])[2]
    if kind == "oak":
        fur = nt.noise(nt.mapping(g, (0.8, 7.0, 7.0)), 1.0, 5, 0.55, 0.35)
        col = nt.ramp(fur, [(0.30, mk.hexc("#2a231d")), (0.47, mk.hexc("#4b4237")), (0.60, mk.hexc("#6a6152")),
                            (0.78, mk.hexc("#857b6a"))])
        lich = nt.ramp(nt.noise(g, 3.5, 4, 0.6), [(0.60, 0.0), (0.70, 0.55)])
        col = nt.mix(lich, col, mk.hexc("#8d9178"))
        moss = nt.math("MULTIPLY", nt.ramp(nz, [(0.25, 0.0), (0.8, 0.6)]), nt.ramp(nt.noise(g, 2.0, 3, 0.6), [(0.45, 0.0), (0.6, 1.0)]))
        col = nt.mix(moss, col, mk.hexc("#4a5428"))
        h = nt.math("ADD", fur, nt.math("MULTIPLY", nt.noise(g, 40.0, 3, 0.6), 0.15))
        rough = 0.9
    elif kind == "birch":
        x = nt.sep(nt.pos())[2]      # height above the ground (gco carries a random offset)
        len_ = nt.noise(nt.mapping(g, (55.0, 3.0, 3.0)), 1.0, 2, 0.5)
        lent = nt.ramp(len_, [(0.66, 0.0), (0.72, 1.0)])
        patch = nt.noise(nt.mapping(g, (2.2, 1.2, 1.2)), 1.0, 4, 0.6, 0.4)
        base_dark = nt.ramp(x, [(0.0, 0.85), (1.2, 0.0)])
        pm = nt.ramp(nt.math("ADD", patch, nt.math("MULTIPLY", base_dark, 0.35)), [(0.62, 0.0), (0.70, 1.0)])
        col = nt.ramp(nt.noise(g, 4.0, 3, 0.5), [(0.3, mk.hexc("#b9b2a2")), (0.7, mk.hexc("#d8d1c0"))])
        col = nt.mix(nt.ramp(nt.noise(g, 9.0, 3, 0.5), [(0.55, 0.0), (0.8, 0.35)]), col, mk.hexc("#c9a98a"))
        col = nt.mix(nt.math("MULTIPLY", lent, 0.85), col, mk.hexc("#3b332d"))
        col = nt.mix(pm, col, mk.hexc("#2e2925"))
        h = nt.math("SUBTRACT", nt.math("MULTIPLY", pm, 0.8), nt.math("MULTIPLY", lent, 0.3))
        rough = 0.78
    elif kind == "birch_twig":
        col = nt.ramp(nt.noise(g, 6.0, 3, 0.5), [(0.3, mk.hexc("#3a2a24")), (0.7, mk.hexc("#5a4234"))])
        h = nt.noise(g, 30.0, 2, 0.5); rough = 0.75
    elif kind == "pine":
        x = nt.sep(nt.pos())[2]
        vor = nt.n.new("ShaderNodeTexVoronoi"); vor.feature = "DISTANCE_TO_EDGE"
        nt.l.new(nt.mapping(g, (1.6, 6.0, 6.0)), vor.inputs["Vector"]); vor.inputs["Scale"].default_value = 1.0
        crack = nt.ramp(vor.outputs[0], [(0.0, 1.0), (0.06, 0.0)])
        low = nt.ramp(nt.noise(g, 3.0, 4, 0.6), [(0.3, mk.hexc("#3e3430")), (0.7, mk.hexc("#5e5046"))])
        high = nt.ramp(nt.noise(g, 3.0, 4, 0.6), [(0.3, mk.hexc("#8a4e2e")), (0.7, mk.hexc("#a86a42"))])
        col = nt.mix(nt.ramp(x, [(2.2, 0.0), (3.6, 1.0)]), low, high)
        col = nt.mix(crack, col, mk.hexc("#1e1814"))
        h = nt.math("SUBTRACT", nt.noise(g, 12.0, 3, 0.5), crack)
        rough = 0.85
    elif kind == "pine_twig":
        col = nt.ramp(nt.noise(g, 6.0, 3, 0.5), [(0.3, mk.hexc("#6a4a32")), (0.7, mk.hexc("#8a5e3c"))])
        h = nt.noise(g, 30.0, 2, 0.5); rough = 0.8
    elif kind == "bush":
        col = nt.ramp(nt.noise(g, 5.0, 4, 0.55), [(0.3, mk.hexc("#4a3e34")), (0.7, mk.hexc("#6a5a4a"))])
        lent = nt.ramp(nt.noise(nt.mapping(g, (40.0, 3.0, 3.0)), 1.0, 2, 0.5), [(0.68, 0.0), (0.74, 0.7)])
        col = nt.mix(lent, col, mk.hexc("#9a8a72"))
        h = nt.noise(g, 25.0, 3, 0.5); rough = 0.82
    else:
        raise KeyError(kind)
    return mk._finish(name, m, nt, col, rough, 0.0, h, bump_dist=0.006)


def mat_endgrain(name):
    """Sawn or broken end of a log: growth rings round the pith, radial checks, a grey weathered rim."""
    m, nt = mk._new_mat(name)
    g = nt.attr()
    vl = nt.n.new("ShaderNodeVectorMath"); vl.operation = "LENGTH"
    xyz = nt.sep(g)
    nt.l.new(nt.comb(0.0, xyz[1], xyz[2]), vl.inputs[0])
    r = vl.outputs["Value"]
    wob = nt.noise(g, 6.0, 3, 0.5)
    rr = nt.math("ADD", r, nt.math("MULTIPLY", wob, 0.012))
    ring = nt.math("SINE", nt.math("MULTIPLY", rr, 260.0))
    ringm = nt.ramp(ring, [(-1.0, 1.0), (0.4, 0.0)])
    col = nt.ramp(nt.noise(g, 3.0, 3, 0.5), [(0.3, mk.hexc("#8a7256")), (0.7, mk.hexc("#a68c6a"))])
    col = nt.mix(nt.math("MULTIPLY", ringm, 0.45), col, mk.hexc("#5e4a36"))
    check = nt.ramp(nt.noise(nt.mapping(g, (1.0, 30.0, 30.0)), 1.0, 2, 0.5, 2.0), [(0.70, 0.0), (0.74, 1.0)])
    col = nt.mix(check, col, mk.hexc("#2a2018"))
    col = nt.mix(nt.ramp(nt.noise(g, 5.0, 3, 0.6), [(0.5, 0.0), (0.75, 0.6)]), col, mk.hexc("#7a756a"))
    h = nt.math("SUBTRACT", nt.math("MULTIPLY", ringm, 0.3), check)
    return mk._finish(name, m, nt, col, 0.88, 0.0, h, bump_dist=0.004)


def mat_fieldstone(name):
    """Weathered limestone field rock (matches the library's limestone_rough palette), grey lichen, a little ochre."""
    m, nt = mk._new_mat(name)
    g = nt.attr()
    big = nt.noise(g, 1.1, 4, 0.55, 0.3)
    col = nt.ramp(big, [(0.25, mk.hexc("#6c665b")), (0.45, mk.hexc("#8a8373")), (0.62, mk.hexc("#a39b88")),
                        (0.8, mk.hexc("#b2a992"))])
    mott = nt.noise(g, 7.0, 5, 0.65)
    col = nt.mix(nt.ramp(mott, [(0.3, 0.3), (0.7, 0.0)]), col, mk.hexc("#5e584e"))
    col = nt.mix(nt.ramp(nt.noise(g, 2.0, 3, 0.5), [(0.5, 0.0), (0.75, 0.35)]), col, mk.hexc("#a98d5e"))
    lich = nt.math("MULTIPLY", nt.ramp(nt.noise(g, 19.0, 3, 0.6), [(0.62, 0.0), (0.67, 1.0)]),
                   nt.ramp(nt.noise(g, 1.6, 2, 0.5), [(0.42, 0.0), (0.6, 1.0)]))
    col = nt.mix(nt.math("MULTIPLY", lich, 0.5), col, mk.hexc("#b4b59c"))
    och = nt.math("MULTIPLY", nt.ramp(nt.noise(g, 14.0, 3, 0.6), [(0.66, 0.0), (0.70, 1.0)]),
                  nt.ramp(nt.noise(g, 1.3, 2, 0.5), [(0.55, 0.0), (0.65, 1.0)]))
    col = nt.mix(nt.math("MULTIPLY", och, 0.6), col, mk.hexc("#a8793a"))
    grit = nt.noise(g, 70.0, 4, 0.65)
    h = nt.math("ADD", nt.math("MULTIPLY", grit, 0.4), nt.math("MULTIPLY", lich, 0.25))
    r = nt.math("SUBTRACT", 0.92, nt.math("MULTIPLY", lich, 0.05))
    return mk._finish(name, m, nt, col, r, 0.0, h, bump_dist=0.004)


def mat_puddle(name):
    """Trodden road mud round a standing puddle: dry rim, wet dark bank, glassy brown water (gco = ellipse coords)."""
    m, nt = mk._new_mat(name)
    g = nt.attr()
    vl = nt.n.new("ShaderNodeVectorMath"); vl.operation = "LENGTH"
    xyz = nt.sep(g)
    nt.l.new(nt.comb(xyz[0], xyz[1], 0.0), vl.inputs[0])
    d = nt.math("ADD", vl.outputs["Value"], nt.math("MULTIPLY", nt.noise(g, 3.0, 3, 0.5), 0.14))
    water = nt.ramp(d, [(0.60, 1.0), (0.63, 0.0)])
    wet = nt.ramp(d, [(0.62, 1.0), (0.86, 0.0)])
    mud = nt.ramp(nt.noise(nt.mapping(g, (4, 4, 4)), 1.0, 4, 0.6), [(0.3, mk.hexc("#4c3c2a")), (0.7, mk.hexc("#6a5640"))])
    stones = nt.ramp(nt.voronoi(nt.mapping(g, (9, 9, 9)), 1.0, "F1", 0), [(0.0, 1.0), (0.12, 0.0)])
    stones = nt.math("MULTIPLY", stones, nt.ramp(nt.noise(g, 2.0, 2, 0.5), [(0.5, 0.0), (0.6, 1.0)]))
    col = nt.mix(nt.math("MULTIPLY", stones, 0.7), mud, mk.hexc("#7a7264"))
    col = nt.mix(nt.math("MULTIPLY", wet, 0.75), col, nt.mix(0.6, col, mk.hexc("#2a2118"), "MULTIPLY"))
    col = nt.mix(water, col, mk.hexc("#2c2820"))
    rough = nt.math("SUBTRACT", 0.92, nt.math("ADD", nt.math("MULTIPLY", wet, 0.4), nt.math("MULTIPLY", water, 0.45)))
    h = nt.math("MULTIPLY", nt.math("ADD", nt.noise(g, 30.0, 3, 0.6), stones), nt.math("SUBTRACT", 1.0, water))
    return mk._finish(name, m, nt, col, rough, 0.0, h, bump_dist=0.006)


def bark_disp(r0, kind, seed):
    """Geometric furrows on the high poly, scaled with the branch's thickness."""
    def f(s, t, P, N, L, T):
        q = np.stack([s / (0.5 if kind != "pine" else 0.35), t / max(0.06, r0 * 0.5), np.zeros_like(s)], 1) + seed
        if kind == "oak":
            v = np.abs(mk.fbm(q, seed, 4)) * -1
            return v * r0 * 0.14 + mk.fbm(q * 4, seed + 3, 2) * r0 * 0.015
        if kind == "pine":
            return mk.facets(q * np.array([1.0, 1.0, 1.0]), seed, 1.0, 1.0, 0.4) * r0 * 0.06
        return mk.fbm(q * 2, seed, 3) * r0 * 0.02
    return f


def branch_part(mat, br, sides, kind, seed, res=0.02, lo_step=None):
    """A tapered tube along a skeleton branch: low (sides x stations) and high (dense, furrowed)."""
    pts = br.pts
    r0 = float(br.r[0])
    L = br.plen[-1] - br.plen[0]
    lo_step = lo_step or max(L / max(2, len(pts) - 1), 0.25)
    path_lo = mk.resample(pts, lo_step)
    path_lo[-1] = pts[-1]
    path_hi = mk.resample(pts, res)
    def rad(path):
        s = mk._plen(path); s = s / max(s[-1], 1e-9)
        f0 = (br.plen - br.plen[0]) / max(L, 1e-9)
        return np.interp(s, f0, br.r) / r0
    hs = max(10, int(2 * math.pi * r0 / res))
    up = np.cross(unit(pts[1] - pts[0]), [0.31, 0.53, 0.79])
    return mk.sweep(mat, path_lo, mk.circle_profile(r0, sides), path_hi, mk.circle_profile(r0, hs), up=tuple(unit(up)),
                    caps=False, disp=bark_disp(r0, kind, seed), scale_lo=rad(path_lo), scale_hi=rad(path_hi), seed=seed,
                    sharp=70.0)


def bake_bark(name, parts, size, tex_dir):
    """Low and high from mk parts, baked; returns the low object (with its material) and the files."""
    low = mk.build_low(name, parts)
    highs = mk.build_high(name, parts)
    lo, hi = mk._bounds([low])
    bpy.ops.mesh.primitive_plane_add(size=float(max(hi[0] - lo[0], hi[1] - lo[1])) * 3 + 2, location=(0, 0, float(lo[2]) - 0.002))
    ground = bpy.context.active_object; ground.hide_render = True
    files = mk.bake_textures(name, low, highs, tex_dir, size, cage=0.05, ray=0.12, ground=ground)
    bpy.data.objects.remove(ground, do_unlink=True)
    hp = sum(mk.tri_count(h) for h in highs)
    for h in highs:
        me = h.data; bpy.data.objects.remove(h, do_unlink=True); bpy.data.meshes.remove(me)
    return low, files, hp


# ======================================================================================================================
# Cards
# ======================================================================================================================

class Cards:
    """Foliage cards collected as triangles with per-corner data."""

    def __init__(self):
        self.v, self.uv, self.t, self.n, self.c = [], [], [], [], []   # per card: verts, uvs, tris, normals, sway rgb

    def card(self, base, updir, nhint, w, h, cell, fold=0.12, rows=1, droop=0.0, sway0=0.0, sway1=1.0, phase=0.0,
             normal_fn=None, flip_u=False, ground=False):
        u0, v0, u1, v1 = atlas.cell_uv(cell)
        if flip_u:
            u0, u1 = u1, u0
        up = unit(updir)
        side = np.cross(up, unit(nhint))
        if np.linalg.norm(side) < 1e-4:
            side = np.cross(up, [1, 0, 0]) if abs(up[0]) < 0.9 else np.cross(up, [0, 1, 0])
        side = unit(side); nrm = unit(np.cross(side, up))
        V, UV, F = [], [], []
        for j in range(rows + 1):
            y = j / rows
            for i, x in enumerate((0.0, 0.5, 1.0)):
                p = np.asarray(base, float) + side * (x - 0.5) * w + up * y * h
                p = p + nrm * (fold * w * (1 - abs(2 * x - 1))) + nrm * droop * h * y * y
                V.append(p); UV.append((u0 + (u1 - u0) * x, v0 + (v1 - v0) * y))
        for j in range(rows):
            a = j * 3
            for i in range(2):
                q = (a + i, a + i + 1, a + i + 4, a + i + 3)
                F.append((q[0], q[1], q[2])); F.append((q[0], q[2], q[3]))
        V = np.array(V); UV = np.array(UV)
        if ground:      # clump cards: the root edge stays on the ground plane
            V[:3, 2] = float(np.asarray(base)[2])
        yfrac = np.repeat(np.arange(rows + 1) / rows, 3)
        if normal_fn is not None:
            N = np.array([normal_fn(p) for p in V])
        else:
            N = np.tile(nrm, (len(V), 1))
        C = np.stack([np.clip(sway0 + (sway1 - sway0) * yfrac, 0, 1), np.full(len(V), phase), yfrac], 1)
        self.v.append(V); self.uv.append(UV); self.t.append(np.array(F)); self.n.append(N); self.c.append(C)

    def count(self):
        return len(self.v)

    def tris(self, keep=None):
        idx = range(len(self.v)) if keep is None else keep
        return sum(len(self.t[i]) for i in idx)

    def corners(self, keep=None, scale=1.0):
        """Per-corner arrays: positions (k,3,3), uv (k,3,2), normals (k,3,3), colours (k,3,4)."""
        P, U, N, C = [], [], [], []
        idx = range(len(self.v)) if keep is None else keep
        for i in idx:
            v = self.v[i]
            if scale != 1.0:
                b = (v[0] + v[2]) / 2
                v = b + (v - b) * scale
            f = self.t[i]
            P.append(v[f]); U.append(self.uv[i][f]); N.append(self.n[i][f])
            c = self.c[i]; C.append(np.concatenate([c, np.ones((len(c), 1))], 1)[f])
        if not P:
            return np.zeros((0, 3, 3)), np.zeros((0, 3, 2)), np.zeros((0, 3, 3)), np.zeros((0, 3, 4))
        return np.concatenate(P), np.concatenate(U), np.concatenate(N), np.concatenate(C)

    def bounds(self):
        a = np.concatenate(self.v)
        return a.min(0), a.max(0)


def ellipsoid_normal(c, radii, up_bias=0.25):
    c = np.asarray(c, float); r2 = np.asarray(radii, float) ** 2
    def f(p):
        return unit((np.asarray(p) - c) / r2 * radii.max() + np.array([0, 0, up_bias]))
    return f


# ======================================================================================================================
# Mesh assembly, attributes, LODs
# ======================================================================================================================

def corners_from_object(ob, attr_fn=None):
    """Triangulated mesh object -> per-corner positions, uvs, normals (and attribute colours via attr_fn(points))."""
    me = ob.data
    me.calc_loop_triangles()
    nt = len(me.loop_triangles)
    li = np.empty(nt * 3, np.int32); me.loop_triangles.foreach_get("loops", li)
    vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", vi)
    co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    uv = np.empty(len(me.loops) * 2); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    cn = np.empty(len(me.loops) * 3); me.corner_normals.foreach_get("vector", cn); cn = cn.reshape(-1, 3)
    P = co[vi[li]].reshape(-1, 3, 3)
    U = uv[li].reshape(-1, 3, 2); N = cn[li].reshape(-1, 3, 3)
    C = attr_fn(P.reshape(-1, 3), N.reshape(-1, 3)).reshape(-1, 3, 4) if attr_fn else np.ones((nt, 3, 4))
    return P, U, N, C


def assemble(name, groups, attr_name, slot_names):
    """groups: list of (P, U, N, C, slot_index). One mesh, triangles, UV0, custom normals, one colour attribute."""
    P = np.concatenate([g[0] for g in groups]); U = np.concatenate([g[1] for g in groups])
    N = np.concatenate([g[2] for g in groups]); C = np.concatenate([g[3] for g in groups])
    S = np.concatenate([np.full(len(g[0]), g[4]) for g in groups])
    # Weld identical positions so smooth bark stays connected (normals are custom anyway).
    flat = P.reshape(-1, 3)
    key = np.round(flat / 1e-5).astype(np.int64)
    _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
    verts = flat[first]
    faces = inv.reshape(-1, 3)
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts.tolist(), [], faces.tolist())
    me.update()
    # from_pydata keeps face order and corner order (triangles), so corner data maps 1:1 to loops.
    ul = me.uv_layers.new(name="UVMap"); ul.data.foreach_set("uv", U.reshape(-1).astype(np.float32))
    if attr_name:
        ca = me.color_attributes.new(attr_name, "FLOAT_COLOR", "CORNER")
        ca.data.foreach_set("color", C.reshape(-1).astype(np.float32))
        me.color_attributes.active_color = ca
        me.color_attributes.render_color_index = me.color_attributes.active_color_index
    me.polygons.foreach_set("material_index", S.astype(np.int32))
    me.polygons.foreach_set("use_smooth", np.ones(len(faces), bool))
    nn = N.reshape(-1, 3); nn = nn / np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9)
    me.normals_split_custom_set([tuple(x) for x in nn])
    for s in slot_names:
        me.materials.append(bpy.data.materials.get(s) or bpy.data.materials.new(s))
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def decimate(ob, ratio):
    c = ob.copy(); c.data = ob.data.copy(); bpy.context.scene.collection.objects.link(c)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = c; c.select_set(True)
    md = c.modifiers.new("dec", "DECIMATE"); md.ratio = ratio; md.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="dec")
    return c


def skeleton_sampler(branches, plen_max):
    """KD tree over skeleton samples -> (sway, phase) for any point."""
    pts, vals = [], []
    for b in branches:
        for k in range(len(b.pts) - 1):
            for t in np.linspace(0, 1, 5, endpoint=False):
                p = b.pts[k] + (b.pts[k + 1] - b.pts[k]) * t
                pl = b.plen[k] + (b.plen[k + 1] - b.plen[k]) * t
                pts.append(p); vals.append((sway_of(pl, plen_max), b.phase))
        pts.append(b.pts[-1]); vals.append((sway_of(b.plen[-1], plen_max), b.phase))
    kd = kdtree.KDTree(len(pts))
    for i, p in enumerate(pts):
        kd.insert(Vector(p), i)
    kd.balance()
    def f(P, N):
        out = np.zeros((len(P), 4)); out[:, 3] = 1
        for i, p in enumerate(P):
            _, j, _ = kd.find(Vector(p))
            out[i, 0], out[i, 1] = vals[j]
        return out
    return f


def sway_of(pl, plen_max):
    return float(np.clip(pl / plen_max, 0, 1) ** 1.3)


def tri_count(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def bounds(obs):
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi


# ======================================================================================================================
# Materials for previews (how Unity's Lit shader will read the maps)
# ======================================================================================================================

def _img(path, cs):
    im = bpy.data.images.load(path, check_existing=True)
    im.colorspace_settings.name = cs
    if cs == "Non-Color":
        im.alpha_mode = "CHANNEL_PACKED"
    return im


def preview_material(slot, files, alpha_clip=False, wear=False):
    """Principled reading BaseColor / Normal / Mask (G AO, A smoothness); alpha clip at 0.5 for the atlas; for rocks,
    the wear blend (B moss over the stone, R damp darkening)."""
    m = bpy.data.materials.new("R_" + slot); m.use_nodes = True
    nt = m.node_tree; n = nt.nodes; L = nt.links; n.clear()
    out = n.new("ShaderNodeOutputMaterial"); b = n.new("ShaderNodeBsdfPrincipled")
    c = n.new("ShaderNodeTexImage"); c.image = _img(files["BaseColor"], "sRGB")
    k = n.new("ShaderNodeTexImage"); k.image = _img(files["Mask"], "Non-Color")
    nm_t = n.new("ShaderNodeTexImage"); nm_t.image = _img(files["Normal"], "Non-Color")
    if alpha_clip:
        c.image.alpha_mode = "STRAIGHT"
    for t in (c, k, nm_t):
        t.interpolation = "Linear"
    sp = n.new("ShaderNodeSeparateColor"); L.new(k.outputs["Color"], sp.inputs[0])
    inv = n.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1.0
    L.new(k.outputs["Alpha"], inv.inputs[1])
    # Unity multiplies AO into indirect light only; the preview darkens the colour a little by it.
    aom = n.new("ShaderNodeMix"); aom.data_type = "RGBA"; aom.blend_type = "MULTIPLY"; aom.inputs[0].default_value = 0.35
    L.new(c.outputs["Color"], aom.inputs[6]); L.new(sp.outputs[1], aom.inputs[7])
    col = aom.outputs[2]; rough = inv.outputs[0]
    if wear:
        va = n.new("ShaderNodeVertexColor"); va.layer_name = "wear"
        ws = n.new("ShaderNodeSeparateColor"); L.new(va.outputs["Color"], ws.inputs[0])
        dm = n.new("ShaderNodeMix"); dm.data_type = "RGBA"; dm.blend_type = "MULTIPLY"
        f = n.new("ShaderNodeMath"); f.operation = "MULTIPLY"; f.inputs[1].default_value = 0.55
        L.new(ws.outputs[0], f.inputs[0]); L.new(f.outputs[0], dm.inputs[0])
        L.new(col, dm.inputs[6]); dm.inputs[7].default_value = (0.35, 0.32, 0.28, 1)
        mm = n.new("ShaderNodeMix"); mm.data_type = "RGBA"
        f2 = n.new("ShaderNodeMath"); f2.operation = "MULTIPLY"; f2.inputs[1].default_value = 0.9
        L.new(ws.outputs[2], f2.inputs[0]); L.new(f2.outputs[0], mm.inputs[0])
        L.new(dm.outputs[2], mm.inputs[6]); mm.inputs[7].default_value = (0.075, 0.095, 0.035, 1)
        col = mm.outputs[2]
        rm = n.new("ShaderNodeMix"); rm.data_type = "FLOAT"
        L.new(f.outputs[0], rm.inputs[0]); L.new(rough, rm.inputs[2]); rm.inputs[3].default_value = 0.5
        rough = rm.outputs[0]
    L.new(col, b.inputs["Base Color"]); L.new(rough, b.inputs["Roughness"])
    nm = n.new("ShaderNodeNormalMap"); L.new(nm_t.outputs[0], nm.inputs["Color"]); L.new(nm.outputs[0], b.inputs["Normal"])
    if alpha_clip:
        gt = n.new("ShaderNodeMath"); gt.operation = "GREATER_THAN"; gt.inputs[1].default_value = 0.5
        L.new(c.outputs["Alpha"], gt.inputs[0])
        tr = n.new("ShaderNodeBsdfTransparent"); mx = n.new("ShaderNodeMixShader")
        L.new(gt.outputs[0], mx.inputs[0]); L.new(tr.outputs[0], mx.inputs[1]); L.new(b.outputs[0], mx.inputs[2])
        L.new(mx.outputs[0], out.inputs[0])
    else:
        L.new(b.outputs[0], out.inputs[0])
    return m


def debug_material(attr):
    m = bpy.data.materials.new("R_debug_" + attr); m.use_nodes = True
    n = m.node_tree.nodes; L = m.node_tree.links
    b = n["Principled BSDF"]; b.inputs["Roughness"].default_value = 1.0
    va = n.new("ShaderNodeVertexColor"); va.layer_name = attr
    L.new(va.outputs["Color"], b.inputs["Base Color"])
    return m


def atlas_files():
    return {k: os.path.join(ATLAS_DIR, "T_%s_%s.png" % (ATLAS, k)) for k in ("BaseColor", "Normal", "Mask")}


# ======================================================================================================================
# Renders
# ======================================================================================================================

def _gpu(sc):
    try:
        prefs = bpy.context.preferences.addons["cycles"].preferences
        prefs.compute_device_type = "OPTIX"; prefs.get_devices()
        for d in prefs.devices:
            d.use = d.type == "OPTIX"
        sc.cycles.device = "GPU"
    except Exception as e:
        print("GPU not available:", e)


def render_preview(name, ob, out_png, preview_mats, debug_attr, res=640, samples=48, side_yaw=90):
    """Four panels: three-quarter from the game camera (50 deg down), front, side, and the three-quarter view showing
    the raw colour attribute. The 1.8 m figure stands at the front-right corner."""
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; _gpu(sc)
    sc.cycles.samples = samples; sc.cycles.use_denoising = True
    sc.cycles.transparent_max_bounces = 64; sc.cycles.max_bounces = 8
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.image_settings.file_format = "PNG"
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    w = bpy.data.worlds.new("w"); w.use_nodes = True; sc.world = w
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.42, 0.44, 0.48, 1); bg.inputs[1].default_value = 0.6
    lo, hi = bounds([ob])
    size = (hi - lo).length
    bpy.ops.mesh.primitive_plane_add(size=max(60, size * 12), location=(0, 0, min(0.0, lo.z) - 0.002 if lo.z > -0.3 else -0.002))
    ground = bpy.context.active_object
    gm = bpy.data.materials.new("ground"); gm.use_nodes = True
    gb = gm.node_tree.nodes["Principled BSDF"]; gb.inputs["Base Color"].default_value = (0.105, 0.088, 0.066, 1)
    gb.inputs["Roughness"].default_value = 1.0
    ground.data.materials.append(gm)
    ground.location.z = -0.002
    extra = [ground]
    def sun(rot, energy, color, angle):
        d = bpy.data.lights.new("sun", "SUN"); d.energy = energy; d.color = color; d.angle = math.radians(angle)
        o = bpy.data.objects.new("sun", d); sc.collection.objects.link(o)
        o.rotation_euler = [math.radians(a) for a in rot]; return o
    extra += [sun((50, 0, 130), 3.4, (1.0, 0.92, 0.80), 4), sun((65, 0, -60), 0.8, (0.75, 0.85, 1.0), 25)]
    fig = mk.figure(); extra.append(fig)
    fig.location = (hi.x + 0.6, lo.y - 0.2, 0); bpy.context.view_layer.update()
    cam_d = bpy.data.cameras.new("cam"); cam_d.lens = 50
    cam = bpy.data.objects.new("cam", cam_d); sc.collection.objects.link(cam); sc.camera = cam; extra.append(cam)
    me = ob.data
    orig = [m for m in me.materials]
    def use(mats):
        for i, m in enumerate(mats):
            me.materials[i] = m
    shots = []
    dbg = debug_material(debug_attr)
    last = ("attr", 50, 45) if debug_attr != "none" else ("top", 80, 30)
    for tag, pitch, yaw in (("34", 50, 45), ("front", 6, 0), ("side", 6, side_yaw), last):
        use([dbg] * len(orig) if tag == "attr" else preview_mats)
        blo, bhi = bounds([ob, fig])
        c = (blo + bhi) / 2; r = (bhi - blo).length / 2
        dist = r / math.sin(cam_d.angle / 2) * 1.02
        pr, yr = math.radians(pitch), math.radians(yaw)
        d = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))
        cam.location = c + d * dist
        cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
        cam_d.clip_end = dist * 4 + 100; cam_d.clip_start = 0.05
        p = os.path.join(os.path.dirname(out_png), "_%s_%s.png" % (name, tag)); sc.render.filepath = p
        bpy.ops.render.render(write_still=True); shots.append(p)
    use(orig)
    imgs = []
    for p in shots:
        im = bpy.data.images.load(p); a = np.empty(res * res * 4, np.float32); im.pixels.foreach_get(a)
        imgs.append(a.reshape(res, res, 4)); bpy.data.images.remove(im); os.remove(p)
    sheet = np.concatenate(imgs, 1)
    o = bpy.data.images.new("sheet", res * len(imgs), res, alpha=False)
    o.pixels.foreach_set(sheet.ravel()); o.filepath_raw = out_png; o.file_format = "PNG"; o.save()
    bpy.data.images.remove(o)
    for x in extra:
        bpy.data.objects.remove(x, do_unlink=True)
    return out_png


def export_fbx(objs, path):
    """Same axes as the old kit; the colour attribute goes out as the FBX vertex colour (linear), custom normals kept."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.hide_set(False); o.hide_render = False; o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_tspace=True, add_leaf_bones=False,
                             bake_anim=False, path_mode="STRIP", embed_textures=False, colors_type="LINEAR",
                             prioritize_active_color=True)
