"""Jewels and jewelry. Takes on everything in ../sun-artifacts/common.py (and the kits under it), then adds the gem
cutter, jewelry metals, settings, bands, wire and plates."""
import os, sys

_S = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "sun-artifacts")
exec(compile(open(os.path.join(_S, "common.py")).read(), os.path.join(_S, "common.py"), "exec"))
ROOT = os.path.dirname(os.path.abspath(__file__))
PIECES.clear()
_sun_materials = materials
from surf import _hash

GOLD, SILVER, BRONZE = "jgold", "jsilver", "jbronze"
COLOURS = {"ruby": "#9B1B30", "emerald": "#1F7A4D", "amber": "#D98E1F", "topaz": "#E3B23C", "garnet": "#6E1A22",
           "jade": "#7DB08C", "onyx": "#1C1C1E", "sapphire": "#1F3A7A"}
# Loose-stone sizes in metres: (width x, length y, depth)
CUTS = {"round": (0.008, 0.008, 0.005), "oval": (0.007, 0.010, 0.005), "cushion": (0.008, 0.008, 0.005),
        "emerald": (0.007, 0.010, 0.004), "pear": (0.007, 0.010, 0.005), "cabochon": (0.008, 0.008, 0.004),
        "rose": (0.008, 0.008, 0.003)}


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.0006, ray=0.002, size=512, ground_ao=False); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def mat_gem(name, base, rough=0.14, lift=1.0):
    """A cut or polished stone, painted: one tone per facet (aux.x), a soft inner cloud, never see-through and never
    lit from inside."""
    m, nt = mk._new_mat(name)
    g = nt.attr(); a = nt.sep(nt.attr("aux"))
    c = mk.hexc(base)
    k = lambda f, w=(1, 1, 1): tuple(min(1.0, c[i] * f * w[i] + (f - 1) * 0.03 * (f > 1)) for i in range(3)) + (1,)
    col = nt.ramp(a[0], [(0.0, k(0.16)), (0.25, k(0.42)), (0.5, k(0.9)), (0.75, k(1.4 * lift)), (1.0, k(2.2 * lift))])
    cloud = nt.noise(g, 420.0, 3, 0.55)
    col = nt.mix(nt.ramp(cloud, [(0.35, 0.22), (0.6, 0.0)]), col, k(0.55))
    col = nt.mix(nt.ramp(cloud, [(0.6, 0.0), (0.85, 0.14)]), col, k(1.5))
    hi = (1.0, 0.98, 0.94, 1)
    col = nt.mix(nt.math("MULTIPLY", a[1], 0.7), col, hi)
    return mk._finish(name, m, nt, col, rough, 0.0, nt.math("MULTIPLY", cloud, 0.05), bump_dist=0.00005)


def materials():
    _sun_materials()
    mk.mat_iron(GOLD, "#C9A44C", rust=0.0, metal=1.0, rough=0.34, pitting=0.0)
    mk.mat_iron(SILVER, "#A8A8A0", rust=0.0, metal=1.0, rough=0.4, pitting=0.0)
    mk.mat_iron(BRONZE, "#8C6A3A", rust=0.0, metal=0.9, rough=0.48, pitting=0.0)
    for n, h in COLOURS.items():
        mat_gem("gem_" + n, h, rough=0.3 if n == "jade" else 0.14, lift=0.75 if n in ("topaz", "jade", "amber") else 1.0)
    mat_gem("pearl", "#EDE4D3", rough=0.28, lift=0.5)
    mat_gem("stonegrey", "#8C9094", rough=0.3, lift=0.7)
    surf.mat_plaster("bone", "#D9CDB0", daub="#9c8d6c")
    mk.mat_rope("jchain", "#A8A8A0")
    mk.mat_rope("jcord", "#5A3A24")


# ----------------------------------------------------------------------------------------------------------------------
# Swept parts that always face outward
# ----------------------------------------------------------------------------------------------------------------------

def sweep(mat, path_lo, prof_lo, path_hi, prof_hi, **kw):
    """mk.sweep, then every face block turned outward: sides away from the path, end caps away from the middle."""
    p = mk.sweep(mat, path_lo, prof_lo, path_hi, prof_hi, **kw)
    for vat, fat, path in (("lv", "lf", np.asarray(path_lo, float)), ("hv", "hf", np.asarray(path_hi, float))):
        v = getattr(p, vat); blocks = getattr(p, fat); mid = v.mean(0); fixed = []
        ps = path[::max(1, len(path) // 300)]
        for bi, f in enumerate(blocks):
            f = np.asarray(f)
            n = np.zeros((len(f), 3))
            for k in range(1, f.shape[1] - 1):
                n += np.cross(v[f[:, k]] - v[f[:, 0]], v[f[:, k + 1]] - v[f[:, 0]])
            cen = v[f].mean(1)
            if bi == 0:
                st = max(1, len(cen) // 3000)
                cs = cen[::st]
                near = ps[np.argmin(((cs[:, None, :] - ps[None, :, :]) ** 2).sum(2), axis=1)]
                good = np.einsum("ij,ij->i", n[::st], cs - near) > 0
            else:
                good = np.einsum("ij,ij->i", n, cen - mid) > 0
            fixed.append(f if good.mean() >= 0.5 else f[:, ::-1])
        setattr(p, fat, fixed)
    return p


def wire(mat, pts, r, segs=4, n_lo=None, n_hi=None, seed=0, taper=None, caps=True, up=(0, 1, 0), hi_segs=12):
    """Round wire along a polyline. 'taper(t)' scales the radius along it (t from 0 to 1)."""
    pts = np.asarray(pts, float)
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))])
    def rs(n):
        s = np.linspace(0, L[-1], n)
        return np.stack([np.interp(s, L, pts[:, i]) for i in range(3)], 1), s / L[-1]
    n_hi = n_hi or max(8, int(L[-1] / (r * 0.8)))
    n_lo = n_lo or max(3, len(pts))
    pl, tl = rs(n_lo); ph, th = rs(n_hi)
    kw = {}
    if taper is not None:
        kw = dict(scale_lo=taper(tl), scale_hi=taper(th))
    return sweep(mat, pl, mk.circle_profile(r, segs), ph, mk.circle_profile(r, hi_segs), up=up, caps=caps, seed=seed, **kw)


def ring_path(R, n, axis="y", a0=-math.pi / 2, a1=None, z=0.0):
    """Points on a circle of radius R: round the Y axis (finger rings, in the XZ plane) or the Z axis (head bands)."""
    a1 = a0 + 2 * math.pi if a1 is None else a1
    a = np.linspace(a0, a1, n)
    if axis == "y":
        return np.stack([R * np.cos(a), np.zeros(n), R * np.sin(a)], 1), a
    return np.stack([R * np.cos(a), R * np.sin(a), np.full(n, z)], 1), a


def band(mat, R, t, w, axis="y", n_lo=24, n_hi=200, prof=None, tf=None, wf=None, seed=0, hammer=0.00004, z=0.0, ridge=None):
    """A closed band: mean radius R, t thick (radially), w wide (along the axis). 'tf(a)' and 'wf(a)' scale the
    thickness and width round the band (a is the angle); 'ridge(v)' adds relief across the outer face (v in metres
    from the middle of the width)."""
    prof = mk.rect_profile(t, w, min(t, w) * 0.32) if prof is None else prof
    up = (0, 1, 0) if axis == "y" else (0, 0, 1)
    a0 = -math.pi / 2 if axis == "y" else math.pi / 2     # seam under the finger, or at the back of the head
    pl, al = ring_path(R, n_lo + 1, axis, a0=a0, z=z); ph, ah = ring_path(R, n_hi + 1, axis, a0=a0, z=z)
    sc = lambda a: np.stack([np.ones(len(a)) if tf is None else tf(a), np.ones(len(a)) if wf is None else wf(a)], 1)
    def disp(s, tt, P, N, L, T):
        d = fbm(P / (t * 2.0) + seed, seed, 2) * hammer
        if ridge is not None:
            ax = P[:, 1] if axis == "y" else P[:, 2] - z
            rad = np.hypot(P[:, 0], P[:, 2] if axis == "y" else P[:, 1])
            d = d + ridge(ax) * smooth(rad, R, R + t * 0.35)
        return d
    hp = mk.round_profile(prof, min(t, w) / 14.0)
    return sweep(mat, pl, prof, ph, hp, up=up, caps=False, disp=disp, scale_lo=sc(al), scale_hi=sc(ah), seed=seed)


# ----------------------------------------------------------------------------------------------------------------------
# Gems
# ----------------------------------------------------------------------------------------------------------------------

def _outline(cut, n, a0=0.0):
    """Unit outline (fits a 1 x 1 box centred on the origin), n points anticlockwise."""
    a = a0 + np.arange(n) * 2 * math.pi / n
    c, s = np.cos(a), np.sin(a)
    if cut == "cushion":
        e = 2 / 3.2
        x, y = np.sign(c) * np.abs(c) ** e, np.sign(s) * np.abs(s) ** e
    elif cut == "pear":
        # round at -y, drawn to a point at +y
        k = 0.5 * (1 + s)
        x, y = c * (1 - 0.62 * k ** 1.7), s + 0.1 * k ** 3
        y = (y - (y.max() + y.min()) / 2) * 2 / (y.max() - y.min())
        x = x / np.abs(x).max()
    else:
        x, y = c, s
    return np.stack([x * 0.5, y * 0.5], 1)


def _tris_part(mat, v, faces, tone, sharp, hl=None):
    """A part from polygons, one flat tone per polygon ('tone' in 0..1). Low and high meshes are the same shape."""
    v = np.asarray(v, float); ctr = v.mean(0)
    tv, tt, th = [], [], []
    for fi, f in enumerate(faces):
        p = v[list(f)]
        nrm = np.zeros(3)
        for k in range(1, len(f) - 1):
            nrm += np.cross(p[k] - p[0], p[k + 1] - p[0])
        if np.dot(nrm, p.mean(0) - ctr) < 0:
            p = p[::-1]
        for k in range(1, len(f) - 1):
            tv += [p[0], p[k], p[k + 1]]; tt += [tone[fi]] * 3; th += [0.0 if hl is None else hl[fi]] * 3
    sv = np.array(tv); sf = [np.arange(len(sv)).reshape(-1, 3)]
    p = Part(mat, sv, sf, None, sv.copy(), [sf[0].copy()], sv / 0.004 * 0.01 + 3.0, sharp)
    p.aux = np.stack([np.array(tt), np.array(th), np.zeros(len(tt))], 1)
    return p


def dome(mat, w, l, d, nseg=18, lat=6, base=True):
    """A polished cabochon dome w x l across and d high, flat underneath, painted smooth: darker toward the rim, a lit
    patch upper left with a small neutral highlight, a little bounce low on the far side."""
    def mesh(nseg, lat):
        a = np.arange(nseg) * 2 * math.pi / nseg
        V = []
        for j in range(lat):
            ph = (j / lat) ** 0.85 * math.pi / 2
            for t in a:
                V.append((w / 2 * math.cos(ph) * math.cos(t), l / 2 * math.cos(ph) * math.sin(t), d * math.sin(ph)))
        V.append((0, 0, d))
        V = np.array(V); F = []
        for j in range(lat - 1):
            for i in range(nseg):
                F.append((j * nseg + i, j * nseg + (i + 1) % nseg, (j + 1) * nseg + (i + 1) % nseg, (j + 1) * nseg + i))
        tri = [((lat - 1) * nseg + i, (lat - 1) * nseg + (i + 1) % nseg, len(V) - 1) for i in range(nseg)]
        blocks = [np.array(F), np.array(tri)]
        if base:      # the flat underside gets its own vertices so its UVs can sit beside the dome, not under it
            V = np.vstack([V, V[:nseg]])
            blocks.append(np.array([list(range(len(V) - nseg, len(V)))[::-1]]))
        return V, blocks
    lv, lf = mesh(nseg, lat); hv, hf = mesh(48, 14)
    n = hv / np.array([w / 2, l / 2, d]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    lit = np.clip(n @ np.array([-0.45, 0.45, 0.77]), 0, 1)
    tone = 0.2 + 0.2 * n[:, 2] + 0.34 * lit ** 3 + 0.22 * np.clip(n @ np.array([0.6, -0.6, 0.25]), 0, 1) ** 2
    th = np.arctan2(lv[:, 1], lv[:, 0]); rr = np.hypot(lv[:, 0] / (w / 2), lv[:, 1] / (l / 2))
    uv = np.stack([rr * np.cos(th), rr * np.sin(th)], 1) * max(w, l) * 0.6
    if base:
        uv[-nseg:] = uv[-nseg:] * 0.55 + np.array([max(w, l) * 1.05, 0.0])
    p = Part(mat, lv, lf, uv, hv, hf, hv / 0.004 * 0.01 + 3.0, 180.0)
    p.aux = np.stack([np.clip(tone, 0, 1), smooth(lit, 0.965, 0.99), np.zeros(len(hv))], 1)
    return p


def gem(colour, cut, w=None, l=None, d=None, crown_only=False, seed=0, mat=None):
    """A loose stone, table toward +Z, girdle on z = 0. Sizes default to the sheet's loose-stone sizes. 'crown_only'
    leaves off the pavilion for stones sunk in a setting."""
    w0, l0, d0 = CUTS[cut]
    w = w or w0; l = l or l0 * w / w0; d = d or d0 * w / w0
    mat = mat or "gem_" + colour
    r = rng(seed * 7 + sum(map(ord, cut)))
    sc = np.array([w, l])
    V, F = [], []
    def ring(pts2, z):
        i0 = len(V)
        for x, y in pts2:
            V.append((x, y, z))
        return list(range(i0, i0 + len(pts2)))
    def strip(a, b):
        n = len(a)
        for i in range(n):
            F.append((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    if cut == "cabochon":
        return dome(mat, w, l, d)
    if cut == "rose":
        g = ring(_outline("round", 12) * sc, 0.0)
        m = ring(_outline("round", 6, a0=math.pi / 12) * sc * 0.56, d * 0.68)
        V.append((0, 0, d)); apex = len(V) - 1
        for i in range(6):
            F.append((g[2 * i], g[2 * i + 1], m[i]))
            F.append((g[2 * i + 1], g[(2 * i + 2) % 12], m[i]))
            F.append((g[(2 * i + 2) % 12], m[(i + 1) % 6], m[i]))
            F.append((m[i], m[(i + 1) % 6], apex))
        F.append(tuple(g[::-1]))
    elif cut == "emerald":
        k = 0.22
        o = np.array([(0.5, -0.5 + k * w0 / l0 * 1.4), (0.5, 0.5 - k * w0 / l0 * 1.4), (0.5 - k, 0.5), (-0.5 + k, 0.5), (-0.5, 0.5 - k * w0 / l0 * 1.4), (-0.5, -0.5 + k * w0 / l0 * 1.4), (-0.5 + k, -0.5), (0.5 - k, -0.5)])
        ch, ph = d * 0.36, d * 0.58
        t = ring(o * sc * 0.6, ch); s1 = ring(o * sc * 0.82, ch * 0.6); g1 = ring(o * sc, d * 0.03); g0 = ring(o * sc, -d * 0.03)
        strip(s1, t); strip(g1, s1); strip(g0, g1)
        F.append(tuple(t))
        if crown_only:
            F.append(tuple(g0[::-1]))
        else:
            p1 = ring(o * sc * 0.72, -ph * 0.5); p2 = ring(o * sc * np.array([0.12, 0.42]), -ph)
            strip(p1, g0); strip(p2, p1); F.append(tuple(p2[::-1]))
    else:
        n = 6 if w < 0.005 else 8
        ch, ph = d * 0.32, d * 0.62
        t = ring(_outline(cut, n, a0=math.pi / n) * sc * 0.56, ch)
        g1 = ring(_outline(cut, 2 * n) * sc, d * 0.03); g0 = ring(_outline(cut, 2 * n) * sc, -d * 0.03)
        F.append(tuple(t))
        for i in range(n):
            F.append((g1[2 * i], g1[2 * i + 1], t[i]))
            F.append((g1[2 * i + 1], g1[(2 * i + 2) % (2 * n)], t[i]))
            F.append((g1[(2 * i + 2) % (2 * n)], t[(i + 1) % n], t[i]))
        strip(g0, g1)
        if crown_only:
            F.append(tuple(g0[::-1]))
        else:
            off = np.array([0.0, 0.12 * l if cut == "pear" else 0.0])
            pm = ring(_outline(cut, 2 * n) * sc * 0.5 - off * 0.5, -ph * 0.62)
            V.append((-off[0], -off[1], -(d - ch))); cul = len(V) - 1
            strip(pm, g0)
            for i in range(2 * n):
                F.append((pm[(i + 1) % (2 * n)], pm[i], cul))
    v = np.array(V)
    fc = np.array([v[list(f)].mean(0) for f in F])
    fn = []
    for f in F:
        p = v[list(f)]; nn = np.zeros(3)
        for k2 in range(1, len(f) - 1):
            nn += np.cross(p[k2] - p[0], p[k2 + 1] - p[0])
        if np.dot(nn, p.mean(0) - v.mean(0)) < 0:
            nn = -nn
        fn.append(nn / max(np.linalg.norm(nn), 1e-12))
    fn = np.array(fn)
    # Painted facets: lit from the upper left, then shuffled a little so neighbours never match.
    lit = np.clip(fn @ np.array([-0.4, 0.5, 0.77]), -1, 1)
    tone = 0.38 + 0.3 * lit + r.uniform(-0.26, 0.26, len(F)) + 0.3 * (r.random(len(F)) < 0.14) - 0.1 * (fc[:, 2] < -d * 0.05)
    tone[0] = 0.42 if cut != "rose" else tone[0]
    return _tris_part(mat, V, F, np.clip(tone, 0.04, 0.98), 12.0)


# ----------------------------------------------------------------------------------------------------------------------
# Settings, plates, cords
# ----------------------------------------------------------------------------------------------------------------------

def _px(n):
    n = np.array(n, float); a = np.array([1.0, 0, 0]) if abs(n[0]) < 0.8 else np.array([0, 1.0, 0])
    x = np.cross(a, n); return tuple(x / np.linalg.norm(x))


def turned(mat, prof, segs=12, res=None, seed=0, sy=1.0, sharp=50.0):
    """mk.lathe for millimetre work: no surface noise to speak of, optional squash along Y for ovals."""
    rmax = max(p[0] for p in prof)
    p = lathe(mat, prof, segs=segs, res=res or max(rmax / 24.0, 0.00008), seed=seed, rough=rmax * 0.002, sharp=sharp)
    if sy != 1.0:
        p.xf(np.diag([1.0, sy, 1.0, 1.0]))
    return p


def setting(colour, cut, w, at, normal, xdir=None, metal=GOLD, style="bezel", l=None, d=None, seed=0, mat=None):
    """A stone in its setting, sitting on a surface at 'at' and facing along 'normal'. style: 'bezel' (plain collar),
    'prong' (low cup and four claws) or 'both'."""
    w0, l0, d0 = CUTS[cut]
    l = l or l0 * w / w0; d = d or d0 * w / w0
    rw, h0, wall = w / 2, w * 0.1, w * 0.1
    if cut == "cabochon":
        g = dome(mat or "gem_" + colour, w, l, d, nseg=8 if w < 0.007 else 12, lat=3 if w < 0.007 else 4, base=False)
    else:
        g = gem(colour, cut, w, l, d, crown_only=True, seed=seed, mat=mat)
    parts = [g.move(0, 0, h0)]
    if style in ("bezel", "both"):
        prof = [(rw * 0.86, 0.0), (rw + wall, 0.0), (rw + wall, h0 + d * 0.1), (rw + wall * 0.45, h0 + d * 0.2), (rw * 0.96, h0 + d * 0.12), (rw * 0.86, h0 * 0.5)]
    else:
        prof = [(rw * 0.5, 0.0), (rw * 0.92, 0.0), (rw * 1.0, h0 * 0.95), (rw * 0.5, h0 * 0.95)]
    if w < 0.007 and style == "bezel":
        prof = [(rw * 0.86, 0.0), (rw + wall, 0.0), (rw + wall, h0 + d * 0.12), (rw * 0.94, h0 + d * 0.16)]
    parts.append(turned(metal, prof, segs=8 if w < 0.007 else 12, seed=seed + 1, sy=l / w))
    if style in ("prong", "both"):
        for k in range(4):
            a = math.pi / 4 + k * math.pi / 2
            x, y = rw * math.cos(a), l / 2 * math.sin(a)
            o = 1.0 + (wall / rw if style == "both" else 0.0)
            pts = [(x * 0.95 * o, y * 0.95 * o, 0.0), (x * 1.08 * o, y * 1.08 * o, h0 * 0.9), (x * 1.07 * o, y * 1.07 * o, h0 + d * 0.15), (x * 0.97, y * 0.97, h0 + d * 0.24), (x * 0.8, y * 0.8, h0 + d * 0.25)]
            parts.append(wire(metal, pts, w * 0.075, segs=3 if w < 0.005 else 4, n_lo=4, n_hi=18, seed=seed + 2 + k, taper=lambda t: 1.0 - 0.35 * smooth(t, 0.7, 1.0), up=(math.cos(a + 1.57), math.sin(a + 1.57), 0)))
    xd = xdir or _px(normal)
    for p in parts:
        p.place(tuple(at), tuple(xd), tuple(normal))
    return parts


def bead(metal, r, at, seed=0):
    """A small round bead (half sunk where it sits)."""
    p = turned(metal, [(0.0, -r), (r * 0.85, -r * 0.5), (r * 0.85, r * 0.5), (0.0, r)], segs=5, seed=seed, sharp=180.0)
    p.hv = p.hv * 1.0
    return p.move(*at)


def plate(mat, R, r0, thick, dome=0.0, rim=0.0, cone=False, segs=24, relief=None, seed=0, hammer=0.00005, upright=True):
    """A solid plate facing -Y, standing in the XZ plane with its back on y = 0. R(theta) gives the outline radius
    (theta = 0 toward +X, 90 degrees toward +Z); r0 is its largest value. 'dome' swells the face, 'cone' makes the
    swell straight-sided (a rhombus outline then gives four flat facets), 'rim' raises a plain border,
    'relief(x, z)' adds height on the face."""
    def top(rr):
        s = np.clip(rr / 0.93, 0, 1)
        return thick + dome * ((1 - s) if cone else (1 - s * s))
    lo = [(0.0, 0.0), (r0 * 0.97, 0.0), (r0, thick * 0.35), (r0, thick * 0.75 + rim), (r0 * 0.93, thick + rim)]
    hi = list(lo)
    if rim > 0:
        lo += [(r0 * 0.83, thick + rim), (r0 * 0.8, top(0.8))]; hi += [(r0 * 0.84, thick + rim), (r0 * 0.815, thick + rim * 0.5), (r0 * 0.8, top(0.8))]
        start = 0.7
    else:
        start = 0.8
    lo += [(r0 * 0.45, top(0.45)), (0.0, top(0.0))]
    hi += [(r0 * q, top(q)) for q in np.linspace(start, 0.0, 12)]
    def disp(a, l, P):
        th = np.arctan2(P[:, 1], P[:, 0]); k = R(th) / r0
        d = fbm(np.stack([P[:, 0] * k, P[:, 1] * k, P[:, 2]], 1) / (r0 * 0.22) + seed, seed, 2) * hammer
        if relief is not None:
            d = d + relief(P[:, 0] * k, P[:, 1] * k) * smooth(P[:, 2], thick * 0.8, thick * 0.98)
        return d
    p = lathe(mat, lo, segs=segs, res=r0 / 60.0, seed=seed, prof_hi=hi, disp=disp, sharp=40.0)
    for at in ("lv", "hv"):
        v = getattr(p, at); k = R(np.arctan2(v[:, 1], v[:, 0])) / r0
        v[:, 0] *= k; v[:, 1] *= k
    return p.rot(90, "X") if upright else p


def bail(metal, z, y=0.0015, b=0.0016, h=0.0045, r=0.0007, seed=0):
    """A small staple the cord runs through, standing on top of a pendant at height z."""
    pts = [(0, y - b, z - 0.001), (0, y - b * 1.05, z + h * 0.55), (0, y - b * 0.6, z + h * 0.92), (0, y, z + h), (0, y + b * 0.6, z + h * 0.92), (0, y + b * 1.05, z + h * 0.55), (0, y + b, z - 0.001)]
    return wire(metal, pts, r, segs=4, n_lo=7, n_hi=40, seed=seed, up=(1, 0, 0))


def cord_loop(mat, drop=0.2, width=0.1, r=0.0011, y=0.0015, seed=0, n_lo=36):
    """A hanging loop of cord or fine chain about half a metre round: top at the origin, bottom at z = -drop."""
    a = np.linspace(0, 2 * math.pi, 241)
    f = 0.25 + 0.75 * np.sqrt(np.clip((1 + np.cos(a)) / 2, 0, 1))
    pts = np.stack([width / 2 * np.sin(a) * f, np.full(len(a), y) + 0.0012 * np.sin(a * 3), -drop / 2 + drop / 2 * np.cos(a)], 1)
    return wire(mat, pts, r, segs=4, n_lo=n_lo + 1, n_hi=420, seed=seed, caps=False, up=(0, 1, 0), hi_segs=8)
