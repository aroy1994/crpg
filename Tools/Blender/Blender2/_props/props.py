"""Shared base for the 2.6 sets (Dressing, Life, Story): the 14 December clutter kit's helpers and painted materials
(copied into this folder as c1..c5, re-pathed to ../_lib), plus outdoor materials, cloth, wheels, pegs, chains,
flat reliefs (heraldry), and `fit()`, which lays a rebuilt piece exactly into its old piece's bounding box.

Exec this file from a set's common.py after setting _PROPS (this folder). Blender: Z up, a piece's front faces -Y
(as in the old kit, Tools/Blender/build_kit.py)."""
import os, sys, re, math
sys.dont_write_bytecode = True
exec(compile(open(os.path.join(_PROPS, "c5_clutter.py")).read(), os.path.join(_PROPS, "c5_clutter.py"), "exec"))
PIECES.clear()
from mathutils import Matrix, Vector
_clutter_materials = materials

WOODW, WOODD, RAWW = "woodw", "woodd", "woodraw"


def piece(name, **opts):
    """Registers a piece. opts: size (map px), cage, ray, ground_ao, glow, fit (match the old bounds; default on)."""
    def deco(fn):
        o = dict(size=1024, cage=0.02, ray=0.06, ground_ao=True, glow=False, fit=True); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    _clutter_materials()
    # Old Dell's outdoor timber is silvered oak; indoor and new work is browner.
    mk.mat_wood(WOODW, "#6E6152", dark=0.5, light=1.38)
    mk.mat_wood(WOODD, "#4E3C2C", dark=0.55, light=1.35)
    mk.mat_wood(RAWW, "#8A6A46", dark=0.55, light=1.3, new=True)
    mat_paint("bark", "#6B5642", "#3E3226", rough=0.95, scale=90.0, bump=1.0, bump_dist=0.006)
    mat_endgrain("endgrain")
    mat_paint("canvas", "#C4B794", "#8E8062", rough=0.95, scale=220.0, bump=0.5)
    mat_paint("linen", "#D9D3C3", "#A69E8A", rough=0.95, scale=260.0, bump=0.4)
    mat_paint("wool_grey", "#77736A", "#4A4740", rough=0.97, scale=220.0, bump=0.7)
    mat_paint("cloth_blue", "#3A4E63", "#24303E", rough=0.95, scale=240.0, bump=0.4)
    mat_paint("cloth_red", "#7E3328", "#4E1E18", rough=0.95, scale=240.0, bump=0.4)
    mat_paint("cloth_brown", "#6A5440", "#3E3024", rough=0.95, scale=240.0, bump=0.5)
    mat_paint("cloth_ochre", "#A98A4A", "#6E5630", rough=0.95, scale=240.0, bump=0.4)
    mat_paint("thorne_green", "#2F5233", "#1C3320", rough=0.9, scale=200.0, bump=0.35)
    mat_paint("thorn_white", "#E8E4D8", "#BDB6A2", rough=0.9, scale=200.0, bump=0.2)
    mat_paint("paint_cream", "#DDD0A8", "#A89A74", rough=0.85, scale=80.0, bump=0.2)
    mat_paint("paint_dark", "#2E2A26", "#1A1816", rough=0.8, scale=80.0, bump=0.1)
    mat_paint("wax_green", "#2C5A34", "#173820", rough=0.45, scale=60.0, bump=0.1)
    mat_paint("wax_black", "#1C1A1A", "#2E2A2A", rough=0.4, scale=60.0, bump=0.1)
    mat_paint("ribbon_green", "#2F5233", "#1E3622", rough=0.55, scale=300.0, bump=0.2)
    mat_paint("onion", "#B5843C", "#7A5224", rough=0.6, scale=80.0, bump=0.2)
    mat_paint("pear", "#A9A040", "#6E7A2A", rough=0.55, scale=70.0, bump=0.1)
    mat_paint("blackpaint", "#24211E", "#121010", rough=0.7, scale=60.0, bump=0.3)
    mat_paint("tallow2", "#E6DCC0", "#BBAE88", rough=0.55, scale=60.0, bump=0.1)
    mat_paint("mud", "#5A4632", "#3A2C20", rough=0.95, scale=40.0, bump=0.8, bump_dist=0.006)
    mk.mat_iron("tin", "#8A8880", rust=0.15, metal=0.75, rough=0.52, pitting=0.5)
    mk.mat_iron("ironw", "#3A3631", rust=0.55, metal=0.8, rough=0.66, pitting=0.8)
    mk.mat_iron("rsilver", "#B8B8B0", rust=0.0, metal=1.0, rough=0.38, pitting=0.1)
    surf.mat_masonry("rubble", "#8E897D", "#6F6A5F", var=0.3, moss=0.3)
    surf.mat_masonry("roofslate", "#545B60", "#1E2124", var=0.5, moss=0.45, rough=0.8, bump=0.002)
    mk.mat_rope("rope", "#8F7A52")
    mk.mat_iron("coin_silver", "#9C9C94", rust=0.05, metal=0.95, rough=0.5, pitting=0.3)
    mat_flame("flame")


def mat_flame(name):
    """A candle flame: pale yellow core going to amber; the only thing in these sets that glows."""
    m, nt = mk._new_mat(name)
    hr = nt.sep(nt.attr("hrel"))
    col = nt.ramp(hr[0], [(0.0, mk.hexc("#FFE9A8")), (0.6, mk.hexc("#FFC45A")), (1.0, mk.hexc("#E07A22"))])
    return mk._finish(name, m, nt, col, 0.6, 0.0, 0.0, emis=nt.value(1.0), bump_dist=0.001)


# ----------------------------------------------------------------------------------------------------------------------
# Old bounds and fitting
# ----------------------------------------------------------------------------------------------------------------------

def old_bounds(set_name, name):
    """(min, max) of the old piece in Blender axes, from old_sizes.md (x wide, y tall, z deep there; centre is x and
    Blender y, as measured by re-importing the old FBX)."""
    txt = open(os.path.join(_PROPS, "..", "old_sizes.md"), encoding="utf-8").read()
    sec = txt.split("## " + set_name)[1].split("\n## ")[0]
    m = re.search(r"\| %s \| ([\d.]+) × ([\d.]+) × ([\d.]+) \| ([-\d.]+) \| ([-\d.]+), ([-\d.]+) \| (\d+)" % name, sec)
    sx, sy_tall, sz_deep, low, cx, cy, tris = [float(m.group(i)) for i in range(1, 8)]
    lo = np.array([cx - sx / 2, cy - sz_deep / 2, low]); hi = np.array([cx + sx / 2, cy + sz_deep / 2, low + sy_tall])
    return lo, hi, int(tris)


def low_bounds(parts):
    v = np.vstack([p.lv for p in parts if p.lv is not None])
    return v.min(0), v.max(0)


def fit(parts, lo, hi, axes="xyz"):
    """Scales and moves every part so the low meshes' bounds are exactly lo..hi on the named axes. Returns the scale."""
    a, b = low_bounds(parts)
    s = np.ones(3); t = np.zeros(3)
    for i, ax in enumerate("xyz"):
        if ax in axes and b[i] - a[i] > 1e-6:
            s[i] = (hi[i] - lo[i]) / (b[i] - a[i]); t[i] = lo[i] - a[i] * s[i]
    M = np.diag([s[0], s[1], s[2], 1.0]); M[:3, 3] = t
    for p in parts:
        p.xf(M)
    return s


# ----------------------------------------------------------------------------------------------------------------------
# Helpers
# ----------------------------------------------------------------------------------------------------------------------

def plank(mat, p0, p1, w, h, up=(0, 0, 1), seed=0, chip=0.012, facet=0.005, ch=None):
    """A sawn or hewn board between two points: w across (local y), h thick along 'up'."""
    return beam_between(mat, p0, p1, w, h, up=up, seed=seed, chamfer=ch if ch is not None else min(w, h) * 0.18,
                        chip=chip, facet=facet, res=max(0.006, min(w, h) / 4))


def post(mat, x, y, z0, z1, w, d=None, seed=0, chip=0.014):
    """A square post standing from z0 to z1."""
    return beam_between(mat, (x, y, z0), (x, y, z1), w, d or w, up=(0, 1, 0), seed=seed, chamfer=w * 0.16, chip=chip,
                        facet=0.006, res=max(0.008, w / 5))


def pole(mat, p0, p1, r, seed=0, segs=8, bark=False):
    """A round pole (turned or barked) between two points."""
    return rod_between(mat, p0, p1, r, segs=segs, seed=seed, res=max(0.006, r / 3), rough=r * (0.06 if bark else 0.025))


def cloth_strip(mat, x0, x1, z0, z1, t=0.006, wave=None, nx_lo=6, taper=None, y=0.0, seed=0, res=0.008):
    """A hanging piece of cloth in the XZ plane (facing -Y), from x0..x1 and z0 (bottom) to z1 (top), t thick. It is
    swept downward from the top edge; 'wave(x)' bends it in Y (vertical folds) and 'taper(u)' (u = 0 at the top, 1 at
    the bottom) scales its width toward the middle. Both faces are real faces (it bakes on both sides)."""
    wave = wave or (lambda x: 0.0 * x)
    xc = (x0 + x1) / 2
    def prof(n):
        xs = np.linspace(x0, x1, n) - xc
        f = np.stack([xs, wave(xs + xc) - t / 2], 1); b = np.stack([xs[::-1], wave(xs[::-1] + xc) + t / 2], 1)
        # profile is (side, up) seen along the path (downward): side = x, up = -y; anticlockwise
        P = np.vstack([f, b]); P[:, 1] = -P[:, 1]
        return P
    zs_lo = np.array([z1, (z1 + z0) / 2, z0]) if taper is None else np.linspace(z1, z0, 5)
    zs_hi = np.linspace(z1, z0, max(8, int((z1 - z0) / res)))
    path_lo = np.stack([np.full(len(zs_lo), xc), np.full(len(zs_lo), y), zs_lo], 1)
    path_hi = np.stack([np.full(len(zs_hi), xc), np.full(len(zs_hi), y), zs_hi], 1)
    kw = {}
    if taper is not None:
        ul = (z1 - zs_lo) / (z1 - z0); uh = (z1 - zs_hi) / (z1 - z0)
        kw = dict(scale_lo=np.stack([taper(ul), np.ones(len(ul))], 1), scale_hi=np.stack([taper(uh), np.ones(len(uh))], 1))
    def disp(s, tt, P, N, L, T):
        q = np.stack([P[:, 0] / 0.09, P[:, 2] / 0.12, np.zeros(len(P))], 1) + seed
        return fbm(q, seed, 3) * t * 0.35 + fbm(P * 160.0 + seed, seed + 1, 2) * 0.0004
    p = sweep(mat, path_lo, prof(nx_lo), path_hi, prof(max(24, int((x1 - x0) / res))), up=(0, -1, 0), disp=disp, seed=seed, **kw)
    return p


def relief(mat, poly, thick, at, xdir, up, res=0.002, seed=0, bend=None, low=False):
    """A flat 2D shape (list of (a, b) points, anticlockwise) extruded 'thick' toward up x ... the face normal
    (xdir x up, i.e. away from the surface it sits on), with its a axis along xdir and b along up, origin at 'at'.
    The top is a proper triangulation, so concave outlines (thorns, the raven) stay inside their outline. High mesh
    only (painted or raised heraldry baked into the maps) unless low=True. 'bend(P)' returns a per-vertex offset
    (n, 3) to follow a curved surface."""
    from mathutils.geometry import tessellate_polygon
    P = np.asarray(poly, float)
    if res:
        P = mk.resample(P, res, closed=True)
    n = len(P)
    x = np.asarray(xdir, float); x /= np.linalg.norm(x)
    u = np.asarray(up, float); u = u - x * np.dot(u, x); u /= np.linalg.norm(u)
    nrm = np.cross(x, u)
    at = np.asarray(at, float)
    def build(P):
        n = len(P)
        tris = tessellate_polygon([[Vector((a, b, 0.0)) for a, b in P]])
        top = np.array([[t[0], t[1], t[2]] for t in tris], np.int64)
        base = at + P[:, 0:1] * x + P[:, 1:2] * u
        v = np.vstack([base, base + nrm * thick])
        i = np.arange(n); j = (i + 1) % n
        side = np.stack([i, j, n + j, n + i], 1)
        # orient the top so it faces along nrm
        a, b, c = v[n + top[0, 0]], v[n + top[0, 1]], v[n + top[0, 2]]
        topf = n + top
        if np.dot(np.cross(b - a, c - a), nrm) < 0:
            topf = topf[:, ::-1]
        sd = side
        m0 = (v[side[0, 0]] + v[side[0, 2]]) / 2 - (base.mean(0) + nrm * thick / 2)
        nn = np.cross(v[side[0, 1]] - v[side[0, 0]], v[side[0, 3]] - v[side[0, 0]])
        if np.dot(nn, m0) < 0:
            sd = side[:, ::-1]
        return v, [topf, sd]
    hv, hf = build(P)
    if bend is not None:
        # split the top's long triangles (they run corner to corner across the outline) so it can follow the folds
        V = [r for r in hv]; cache = {}
        def mid(a, b):
            k = (min(a, b), max(a, b))
            if k not in cache:
                V.append((V[a] + V[b]) / 2); cache[k] = len(V) - 1
            return cache[k]
        tris = [tuple(t) for t in hf[0]]
        for _ in range(3):
            new = []
            for a, b, c in tris:
                ab, bc, ca = mid(a, b), mid(b, c), mid(c, a)
                new += [(a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca)]
            tris = new
        hv = np.array(V); hf = [np.array(tris, np.int64), hf[1]]
        hv = hv + bend(hv)
    p = Part(mat, None, None, None, hv, hf, hv * 7.0 + seed, 40.0)
    if low:
        Q = np.asarray(poly, float)
        lv, lf = build(Q)
        if bend is not None:
            lv = lv + bend(lv)
        p.lv, p.lf = lv, lf
        p._smart = True
    return p


def thorn_poly(w, h, bend=0.12, n=7):
    """One thorn, point up: a slim, slightly curved spike on a broad foot (House Thorne's charge)."""
    t = np.linspace(0, 1, n)
    right = np.stack([w / 2 * (1 - t) ** 1.6 + bend * w * t ** 2, t * h], 1)       # foot (t=0) to tip (t=1)
    left = np.stack([-w / 2 * (1 - t) ** 1.25 + bend * w * t ** 2, t * h], 1)
    return np.vstack([right, left[::-1][1:-1]]).tolist() + [[-w / 2, 0.0]]


def raven_poly(s=1.0):
    """House Blackwood's raven, wings spread, seen from the front (a plain silhouette about 1 x 0.82 at s=1),
    head turned to the left."""
    pts = [(0.0, -0.34), (0.04, -0.24), (0.14, -0.30), (0.08, -0.14), (0.10, 0.02), (0.20, 0.06), (0.30, 0.10),
           (0.42, 0.14), (0.40, 0.20), (0.48, 0.26), (0.44, 0.32), (0.50, 0.40), (0.36, 0.42), (0.22, 0.36),
           (0.10, 0.26), (0.07, 0.31), (0.05, 0.38), (0.0, 0.44), (-0.06, 0.45), (-0.16, 0.43), (-0.07, 0.38),
           (-0.07, 0.30), (-0.10, 0.26), (-0.22, 0.36), (-0.36, 0.42), (-0.50, 0.40), (-0.44, 0.32), (-0.48, 0.26),
           (-0.40, 0.20), (-0.42, 0.14), (-0.30, 0.10), (-0.20, 0.06), (-0.10, 0.02), (-0.08, -0.14), (-0.14, -0.30),
           (-0.04, -0.24)]
    return [(x * s, y * s) for x, y in pts]


def peg(seed=0):
    """A wooden clothes peg, 6 cm, its top at z = 0 (it hangs below its origin, on a line along X)."""
    return [bx(RAWW, 0.022, 0.018, 0.06, ch=0.004, seed=seed).move(0, 0, -0.06)]


def _ring(rr, n=26):
    a = np.linspace(0, 2 * math.pi, n + 1)
    return np.stack([rr * np.cos(a), np.zeros(n + 1), rr * np.sin(a)], 1)


def hoop_y(mat, r, w, t, seed=0, n=26):
    """A flat band round the Y axis (a wheel's felloe or tyre): t radial, w along Y, centred on the origin."""
    pl = mk.rect_profile(t, w, min(t, w) * 0.2)
    return sweep(mat, _ring(r, n), pl, mk.resample(_ring(r, n), 0.015), mk.round_profile(pl, min(t, w) / 6), up=(0, 1, 0), caps=False, seed=seed)


def wheel(r, w, spokes, seed=0, mat=WOODW, tyre="ironw", hub_len=None):
    """A spoked cart wheel in the XZ plane (axle along Y), centred on the origin: felloe, iron tyre, hub, spokes."""
    parts = [hoop_y(mat, r - 0.04, w * 0.85, 0.08, seed, n=20), hoop_y(tyre, r - 0.006, w, 0.014, seed + 1, n=20).high_only()]
    hl = hub_len or w * 2.4
    hub = solid(mat, [(0.0, -hl / 2), (r * 0.12, -hl / 2), (r * 0.19, -hl * 0.15), (r * 0.19, hl * 0.15), (r * 0.12, hl / 2), (0.0, hl / 2)], segs=10, seed=seed + 2)
    parts.append(hub.rot(90, "X"))
    for k in range(spokes):
        ang = 2 * math.pi * k / spokes + 0.1
        d = np.array([math.cos(ang), 0, math.sin(ang)])
        parts.append(pole(mat, d * r * 0.15, d * (r - 0.075), max(0.012, w * 0.2), seed=seed + 10 + k, segs=5))
    return parts


def chain(p0, p1, link=0.045, wire_r=0.005, mat="ironw", seed=0):
    """Iron chain between two points: oval links, every other one turned a quarter."""
    p0 = np.asarray(p0, float); p1 = np.asarray(p1, float)
    L = np.linalg.norm(p1 - p0); d = (p1 - p0) / L
    n = max(1, int(round(L / (link * 0.7))))
    step = L / n
    a = np.linspace(0, 2 * math.pi, 17)
    lw = link * 0.55
    loop = np.stack([lw / 2 * np.cos(a), np.zeros(17), (link - lw) / 2 * np.sign(np.sin(a)) + lw / 2 * np.sin(a)], 1)
    out = []
    z = np.array([0, 0, 1.0])
    for i in range(n):
        part = wire(mat, loop, wire_r, segs=4, n_lo=9, n_hi=48, seed=seed + i, caps=False)
        part.rot(90 * (i % 2), "Z")
        c = np.dot(z, d)
        if abs(c) < 0.999:
            ax = np.cross(z, d)
            part.xf(Matrix.Rotation(math.acos(np.clip(c, -1, 1)), 4, Vector(ax / np.linalg.norm(ax))))
        elif c < 0:
            part.rot(180, "X")
        part.move(*(p0 + d * (step * (i + 0.5))))
        out.append(part)
    return out


def stone_pat(seed, big=False):
    return coursed(seed, ch=(0.14, 0.26) if not big else (0.2, 0.34), lw=(0.2, 0.45), joint=0.011, depth=0.02,
                   bulge=0.016, rough=0.008, warp=0.06)


# ----------------------------------------------------------------------------------------------------------------------
# End grain, logs
# ----------------------------------------------------------------------------------------------------------------------

def mat_endgrain(name, base="#B48C5C"):
    """Sawn end grain: growth rings round the log's axis (the high mesh's 'gco' is set to local disc coordinates),
    a darker heart, radial checks."""
    m, nt = mk._new_mat(name)
    g = nt.attr(); s = nt.sep(g)
    r = nt.math("SQRT", nt.math("ADD", nt.math("MULTIPLY", s[0], s[0]), nt.math("MULTIPLY", s[1], s[1])))
    wob = nt.noise(g, 18.0, 3, 0.55)
    rr = nt.math("ADD", r, nt.math("MULTIPLY", wob, 0.012))
    rings = nt.math("SINE", nt.math("MULTIPLY", rr, 260.0))
    c0 = mk.hexc(base)
    col = nt.ramp(rings, [(-1.0, tuple(x * 0.62 for x in c0[:3]) + (1,)), (0.2, c0), (1.0, tuple(min(1, x * 1.18) for x in c0[:3]) + (1,))])
    heart = nt.ramp(r, [(0.0, 0.55), (0.045, 0.0)])
    col = nt.mix(heart, col, tuple(x * 0.5 for x in c0[:3]) + (1,))
    ang = nt.math("ARCTAN2", s[1], s[0])
    chk = nt.ramp(nt.noise(nt.comb(nt.math("MULTIPLY", ang, 3.0), 0.0, 0.0), 6.0, 2, 0.5), [(0.0, 0.0), (0.3, 0.0), (0.32, 1.0), (0.34, 0.0)])
    col = nt.mix(nt.math("MULTIPLY", chk, nt.ramp(r, [(0.02, 0.0), (0.06, 0.7)])), col, tuple(x * 0.3 for x in c0[:3]) + (1,))
    grime = nt.ramp(nt.noise(g, 9.0, 3, 0.6), [(0.4, 0.0), (0.75, 0.45)])
    col = nt.mix(grime, col, mk.hexc("#5A4632"))
    h = nt.math("ADD", nt.math("MULTIPLY", rings, 0.2), nt.math("MULTIPLY", wob, 0.4))
    return mk._finish(name, m, nt, col, 0.9, 0.0, h, bump_dist=0.003)


def end_disc(r, at, axis, seed=0, segs=8, t=0.006):
    """An end-grain disc of radius r centred at 'at', facing along 'axis' (+-x or +-y)."""
    d = solid("endgrain", [(0.0, 0.0), (r, 0.0), (r * 1.0, t), (0.0, t)], segs=segs, seed=seed, rough=0.0005)
    d.hg = d.hv.copy()
    ax = np.asarray(axis, float)
    if abs(ax[1]) > 0.5:
        d.rot(-90 if ax[1] > 0 else 90, "X")
    else:
        d.rot(90 if ax[0] > 0 else -90, "Y")
    return d.move(*at)


def log(p0, p1, r, seed=0, segs=7, ends=True):
    """A barked round log from p0 to p1 with sawn end-grain ends."""
    p0 = np.asarray(p0, float); p1 = np.asarray(p1, float); d = (p1 - p0) / np.linalg.norm(p1 - p0)
    out = [rod_between("bark", p0, p1, r, segs=segs, seed=seed, res=max(0.006, r / 4), rough=r * 0.06, caps=False)]
    if ends:
        ax = (0, 1, 0) if abs(d[1]) > abs(d[0]) else (1, 0, 0)
        sgn = np.sign(d[1] if abs(d[1]) > abs(d[0]) else d[0])
        a = np.array(ax, float) * sgn
        out.append(end_disc(r * 0.99, p1 - d * 0.004, a, seed + 1, segs))
        out.append(end_disc(r * 0.99, p0 + d * 0.004, -a, seed + 2, segs))
    return out


# ----------------------------------------------------------------------------------------------------------------------
# Washing (Life's garments and Dressing's laundry line share these). Each hangs below its origin: the origin is the
# middle of its pegs on the line; the cloth faces -Y.
# ----------------------------------------------------------------------------------------------------------------------

def _folds(amp, per, ph=0.0, amp2=None, per2=None):
    amp2 = amp * 0.4 if amp2 is None else amp2; per2 = per * 0.37 if per2 is None else per2
    return lambda x: amp * np.sin(2 * math.pi * x / per + ph) + amp2 * np.sin(2 * math.pi * x / per2 + ph * 2.1)


def _band(mat, x0, x1, z0, z1, t, wave, seed=0):
    """A woven stripe across a cloth (both faces), following its folds. Cut into 2 cm strips: one long quad would be
    triangulated corner to corner and dip under the fold crests."""
    out = []
    xs = np.linspace(x0, x1, max(2, int((x1 - x0) / 0.02) + 1))
    bend = lambda P: np.stack([np.zeros(len(P)), wave(P[:, 0]), np.zeros(len(P))], 1)
    for k in range(len(xs) - 1):
        a0, a1 = xs[k], xs[k + 1] + 0.0005
        poly = [(a0, z0), (a1, z0), (a1, z1), (a0, z1)]
        out.append(relief(mat, poly, 0.0008, (0, -t / 2 - 0.0028, 0), (1, 0, 0), (0, 0, 1), res=0.01, seed=seed + k, bend=bend))
        out.append(relief(mat, [(-a, b) for a, b in poly][::-1], 0.0008, (0, t / 2 + 0.0028, 0), (-1, 0, 0), (0, 0, 1), res=0.01,
                          seed=seed + k, bend=bend))
    return out

def garment_sheet(seed=7100, mat="linen", stripe="cloth_blue"):
    """A sheet pegged at three points, 0.95 x 0.9, a blue woven stripe near the top."""
    t = 0.006; wave = _folds(0.008, 0.31, 0.6)
    parts = [cloth_strip(mat, -0.475, 0.475, -0.92, -0.015, t=t, wave=wave, nx_lo=10, seed=seed)]
    parts += _band(stripe, -0.475, 0.475, -0.33, -0.27, t, wave, seed + 1)
    for i, x in enumerate((-0.4, 0.0, 0.4)):
        parts += [p.move(x, wave(np.array([x]))[0], 0) for p in peg(seed + 3 + i)]
    return parts


def garment_shirt(seed=7110, mat="linen"):
    """A shirt hung by its shoulders: body, two sleeves hanging out and down, a collar."""
    t = 0.006; wave = _folds(0.006, 0.17, 1.1)
    parts = [cloth_strip(mat, -0.25, 0.25, -0.62, -0.03, t=t, wave=wave, nx_lo=6, seed=seed,
                         taper=lambda u: 1 + 0.06 * u)]
    for s in (-1, 1):
        sl = cloth_strip(mat, -0.1, 0.1, -0.42, 0.0, t=t, wave=_folds(0.004, 0.11, s), nx_lo=4, seed=seed + 2 + s,
                         taper=lambda u: 1 - 0.18 * u)
        sl.rot(-s * 28, "Y").move(s * 0.27, 0.004 * s, -0.06)
        parts.append(sl)
    col = cloth_strip(mat, -0.08, 0.08, -0.07, -0.02, t=t * 1.4, wave=lambda x: 0.0 * x - 0.003, nx_lo=3, seed=seed + 5)
    parts.append(col)
    for i, x in enumerate((-0.2, 0.2)):
        parts += [p.move(x, wave(np.array([x]))[0], 0) for p in peg(seed + 7 + i)]
    return parts


def garment_trousers(seed=7120, mat="cloth_brown"):
    """Trousers hung by the waistband: a short seat and two legs, slightly apart."""
    t = 0.007; wave = _folds(0.005, 0.14, 0.3)
    parts = [cloth_strip(mat, -0.205, 0.205, -0.24, -0.02, t=t, wave=wave, nx_lo=5, seed=seed)]
    parts.append(cloth_strip(mat, -0.21, 0.21, -0.07, -0.02, t=t * 1.5, wave=lambda x: wave(x) - 0.001, nx_lo=5, seed=seed + 9))
    for s in (-1, 1):
        leg = cloth_strip(mat, -0.095, 0.095, -0.62, -0.2, t=t, wave=_folds(0.004, 0.1, s * 0.7), nx_lo=4, seed=seed + 2 + s,
                          taper=lambda u: 1 - 0.12 * u)
        leg.rot(-s * 3, "Y").move(s * 0.105, 0.002 * s, 0)
        parts.append(leg)
    for i, x in enumerate((-0.17, 0.17)):
        parts += [p.move(x, wave(np.array([x]))[0], 0) for p in peg(seed + 7 + i)]
    return parts


def garment_cloth(seed=7130, mat="cloth_red"):
    """A cloth folded over the line: a long fall in front, a shorter one behind, the fold on top."""
    parts = [cloth_strip(mat, -0.225, 0.225, -0.5, 0.03, t=0.005, wave=_folds(0.004, 0.15, 0.2, 0.0), nx_lo=5, seed=seed, y=-0.008),
             cloth_strip(mat, -0.22, 0.22, -0.34, 0.03, t=0.005, wave=_folds(0.003, 0.17, 2.0, 0.0), nx_lo=5, seed=seed + 1, y=0.009)]
    parts.append(wire(mat, [(-0.225, 0, 0.032), (0.0, 0, 0.034), (0.225, 0, 0.032)], 0.012, segs=6, n_lo=3, n_hi=40, seed=seed + 2, up=(0, 0, 1)))
    parts += [p.move(0.0, -0.012, 0.045) for p in peg(seed + 3)]
    return parts


# ----------------------------------------------------------------------------------------------------------------------
# Sacks, tools, produce
# ----------------------------------------------------------------------------------------------------------------------

def sack_standing(h=0.78, r=0.26, seed=0, lean=0.0):
    """A full burlap sack standing, tied at the neck with cord (the clutter kit's sack, sized up)."""
    k = r / 0.2; kz = h / 0.55
    def disp(a, l, P):
        th = np.arctan2(P[:, 1], P[:, 0])
        return 0.012 * k * fbm(P / (0.12 * k) + seed, seed, 3) + 0.006 * k * np.sin(th * 9 + P[:, 2] * 20 / kz) * smooth(P[:, 2], 0.36 * kz, 0.44 * kz)
    prof = [(0.0, 0.0), (0.14, 0.0), (0.19, 0.03), (0.2, 0.14), (0.17, 0.3), (0.09, 0.42), (0.045, 0.45), (0.05, 0.48), (0.085, 0.54), (0.06, 0.55), (0.0, 0.52)]
    body = solid("burlap", [(a * k, b * kz) for a, b in prof], segs=12, seed=seed, rough=0.003, sy=0.86, disp=disp)
    parts = [body, hoop("cord", 0.047 * k, 0.44 * kz, 0.02 * kz, t=0.006, segs=8, seed=seed + 1)]
    if lean:
        for p in parts:
            p.rot(lean, "X")
    return parts


def sack_lying(L=0.8, w=0.5, h=0.32, seed=0):
    """A full sack lying on its side along X, its tied neck toward +X."""
    body = blob("burlap", (L * 0.9, w, h), seed, lumpy=0.02 * L / 0.5, tone=lambda P: 0.45 + 0.25 * fbm(P / 0.12, seed, 2))
    body.move(-L * 0.05, 0, 0)
    neck = solid("burlap", [(0.0, 0.0), (0.05, 0.0), (0.035, 0.05), (0.045, 0.08), (0.07, 0.12), (0.05, 0.13), (0.0, 0.12)], segs=8, seed=seed + 1, rough=0.002)
    neck.rot(90, "Y").move(L * 0.38, 0, h * 0.48)
    tie = hoop("cord", 0.037, 0.045, 0.018, t=0.005, segs=8, seed=seed + 2).rot(90, "Y").move(L * 0.38, 0, h * 0.48)
    return [body, neck, tie]


def tool_shovel(L=1.1, seed=0):
    """Standing on its blade along +Z (blade at the bottom), in the XZ plane."""
    parts = [shaft(0.8, 0.017, seed=seed).move(0, 0, 0.29)]
    parts.append(strap(DIRON, [(0, 0.004, 0.0), (0, 0.0, 0.12), (0, 0.0, 0.26), (0, 0.006, 0.32)], 0.2, 0.004, n_lo=6, up=(0, 1, 0),
                       sc=lambda u: np.stack([0.06 + 0.94 * np.minimum(1, (u / 0.55)) ** 0.7 * (1 - 0.25 * smooth(u, 0.85, 1.0)), np.ones(len(u))], 1), seed=seed + 1, chamfer=0.001))
    for p in parts[1:]:
        p.rot(180, "X").move(0, 0, 0.32)
    parts.append(solid(DIRON, [(0.0, 0.0), (0.021, 0.0), (0.019, 0.1), (0.0, 0.1)], segs=7, seed=seed + 2).move(0, 0, 0.27))
    parts.append(solid(OAK, [(0.0, 0.0), (0.014, 0.0), (0.016, 0.06), (0.014, 0.12), (0.0, 0.12)], segs=6, seed=seed + 3).rot(90, "Y").move(-0.06, 0, L - 0.016))
    return parts


def tool_fork(L=1.5, seed=0):
    """Three-tined hay fork standing on its handle end, tines up, in the XZ plane."""
    parts = [shaft(1.15, 0.016, seed=seed), solid(DIRON, [(0.0, 0.0), (0.02, 0.0), (0.016, 0.1), (0.0, 0.1)], segs=6, seed=seed + 1).move(0, 0, 1.1)]
    parts.append(wire(DIRON, [(-0.085, 0, 1.24), (-0.05, 0, 1.2), (0, 0, 1.19), (0.05, 0, 1.2), (0.085, 0, 1.24)], 0.008, segs=4, n_lo=5, n_hi=30, seed=seed + 2, up=(0, 1, 0)))
    for i, x in enumerate((-0.085, 0.0, 0.085)):
        parts.append(wire(DIRON, [(x, 0, 1.19 if x == 0 else 1.24), (x, 0.012, 1.36), (x, 0.0, L)], 0.007, segs=4, n_lo=3, n_hi=30, seed=seed + 3 + i, taper=lambda t: 1 - 0.7 * t ** 2, up=(1, 0, 0)))
    return parts


def tool_rake(L=1.45, seed=0):
    """Wooden hay rake standing on its handle end, head up, in the XZ plane."""
    parts = [shaft(L - 0.03, 0.015, seed=seed)]
    parts.append(bx(OAK, 0.5, 0.035, 0.04, ch=0.006, seed=seed + 1).move(0, 0, L - 0.04))
    for i in range(9):
        x = -0.22 + i * 0.055
        parts.append(rod_between(OAK, (x, 0, L - 0.03), (x, -0.008, L + 0.06), 0.006, segs=5, seed=seed + 5 + i))
    return parts


def tool_saw(L=0.6, seed=0):
    """A hand saw lying in the XZ plane, blade along X, handle at -X."""
    parts = [strap(DIRON, [(0.11, 0, 0.0), (0.35, 0, -0.01), (0.6, 0, -0.022)], 0.1, 0.0025, n_lo=4, up=(0, 1, 0),
                   sc=lambda u: np.stack([1 - 0.6 * u, np.ones(len(u))], 1), seed=seed, chamfer=0.0008)]
    parts.append(bx(OAK, 0.024, 0.11, 0.13, ch=0.008, seed=seed + 1).rot(90, "X").move(0.06, 0.0, -0.065))
    return parts


def produce_heap(mat, R, n, r, seed, z0, segs=7, lat=4, dome=0.55):
    """A heap of round produce in a basket of radius R: a low filler mound (blob base at its z) and n fruit sitting
    on it, half proud, so each fruit reads on its own."""
    rg = np.random.default_rng(seed)
    Rd = R * dome
    base = z0 - Rd * 0.75
    out = [blob(mat, (2 * R * 0.95, 2 * R * 0.95, Rd), seed, segs=10, lat=5, lumpy=r * 0.3).move(0, 0, base)]
    gold = math.pi * (3 - math.sqrt(5))
    n = int(n * 1.6)
    for i in range(n):
        rr = R * 0.86 * math.sqrt((i + 0.5) / n); a = i * gold + rg.uniform(-0.3, 0.3)
        x, y = rr * math.cos(a), rr * math.sin(a)
        surf_z = base + Rd * 0.5 * (1 + math.sqrt(max(0.0, 1 - (rr / (R * 0.95)) ** 2)))
        s = r * rg.uniform(0.85, 1.15)
        out.append(blob(mat, (2 * s, 2 * s, 1.8 * s), seed + 10 + i, segs=segs, lat=lat, lumpy=s * 0.08,
                        tone=lambda P, q=rg.uniform(0.3, 0.7): q + 0.0 * P[:, 0]).move(x, y, surf_z - s * 0.7))
    return out
