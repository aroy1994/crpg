"""Flat built surfaces for the kits: a polygon in space with a dense, patterned high-poly skin to bake from.

A pattern is a function pat(u, v) -> dict(d=offset along the normal, id=0..1 value per stone/board/slate,
joint=0..1 mask of joints or gaps, gco=optional material coordinate). u and v are metres on the surface.
The materials here read 'aux' = (id, joint, extra) from the high mesh, so every stone or slate gets its own tone.
"""
import math
import numpy as np
import mk
from mk import Part, fbm, facets, smooth, rng, hexc, _hash


def _unit(a):
    a = np.asarray(a, float)
    return a / np.linalg.norm(a)


def _inside(px, py, X, Y):
    inside = np.zeros(px.shape, bool)
    k = len(X)
    for i in range(k):
        x0, y0, x1, y1 = X[i], Y[i], X[(i + 1) % k], Y[(i + 1) % k]
        if y0 == y1:
            continue
        c = ((y0 > py) != (y1 > py)) & (px < (x1 - x0) * (py - y0) / (y1 - y0) + x0)
        inside ^= c
    return inside


def poly_panel(mat, pts, udir, pat, res=0.01, uv0=(0.0, 0.0), uvscale=1.0):
    """pts: a planar polygon, anticlockwise seen from outside (convex, or at least fan-able from its first point).
    udir: the direction the pattern's u runs in."""
    P = np.array(pts, float)
    n = np.zeros(3)
    for i in range(len(P)):
        a, b = P[i], P[(i + 1) % len(P)]
        n += np.array([(a[1] - b[1]) * (a[2] + b[2]), (a[2] - b[2]) * (a[0] + b[0]), (a[0] - b[0]) * (a[1] + b[1])])
    n = _unit(n)
    u = np.asarray(udir, float); u = _unit(u - n * np.dot(n, u))
    v = np.cross(n, u)
    U = (P - P[0]) @ u; V = (P - P[0]) @ v
    umin, vmin = U.min(), V.min()
    luv = np.stack([U - umin, V - vmin], 1)
    lf = [np.array([[0, i, i + 1] for i in range(1, len(P) - 1)])]
    nu = max(2, int(math.ceil((U.max() - umin) / res)) + 1); nv = max(2, int(math.ceil((V.max() - vmin) / res)) + 1)
    us = np.linspace(umin, U.max(), nu); vs = np.linspace(vmin, V.max(), nv)
    UU, VV = np.meshgrid(us, vs, indexing="ij")
    cu, cv = U.mean(), V.mean()
    ins = _inside(UU.ravel(), VV.ravel(), cu + (U - cu) * 1.002, cv + (V - cv) * 1.002).reshape(nu, nv)
    cell = ins[:-1, :-1] & ins[1:, :-1] & ins[1:, 1:] & ins[:-1, 1:]
    idx = np.arange(nu * nv).reshape(nu, nv)
    q = np.stack([idx[:-1, :-1][cell], idx[1:, :-1][cell], idx[1:, 1:][cell], idx[:-1, 1:][cell]], 1)
    used = np.unique(q)
    remap = np.zeros(nu * nv, np.int64); remap[used] = np.arange(len(used))
    pu = UU.ravel()[used] - umin + uv0[0]; pv = VV.ravel()[used] - vmin + uv0[1]
    r = pat(pu, pv)
    hv = P[0] + np.outer(UU.ravel()[used], u) + np.outer(VV.ravel()[used], v) + np.outer(r["d"], n)
    g = r.get("gco")
    if g is None:
        g = np.stack([pu, pv, r["id"] * 31.0], 1)
    part = Part(mat, P, lf, luv * uvscale, hv, [remap[q]], g, 180.0, 1.0)
    part.aux = np.stack([r["id"], r["joint"], r.get("extra", np.zeros_like(pu))], 1)
    return part


def box(mat, lo, hi, pat, faces="-x+x-y+y+z", res=0.01, uvscale=1.0):
    """The named faces of an axis-aligned box, each a poly_panel. The pattern runs on across the vertical faces."""
    x0, y0, z0 = lo; x1, y1, z1 = hi
    spec = {
        "-y": ([(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)], (1, 0, 0), (x0, z0)),
        "+y": ([(x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1)], (-1, 0, 0), (-x1 + 7.3, z0)),
        "+x": ([(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], (0, 1, 0), (y0 + 3.1, z0)),
        "-x": ([(x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1)], (0, -1, 0), (-y1 + 5.7, z0)),
        "+z": ([(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], (1, 0, 0), (x0, y0)),
        "-z": ([(x0, y1, z0), (x1, y1, z0), (x1, y0, z0), (x0, y0, z0)], (1, 0, 0), (x0, -y1 + 9.9)),
    }
    return [poly_panel(mat, spec[f][0], spec[f][1], pat, res, spec[f][2], uvscale) for f in spec if f in faces]

# ----------------------------------------------------------------------------------------------------------------------
# Patterns
# ----------------------------------------------------------------------------------------------------------------------

def _rows(uw, j, seed, lw):
    """Splits each row j into pieces of random length along u. Returns piece index and the distances to its ends."""
    i = np.zeros(len(uw), np.int64); cl = np.zeros(len(uw)); cr = np.zeros(len(uw))
    for jj in np.unique(j):
        m = j == jj
        rr = rng(seed * 7919 + int(jj) + 100000)
        nmax = int((uw[m].max() + 22) / lw[0]) + 3
        xs = -20.0 - rr.uniform(0, lw[1]) + np.concatenate([[0.0], np.cumsum(rr.uniform(lw[0], lw[1], nmax))])
        k = np.searchsorted(xs, uw[m], side="right") - 1
        i[m] = k; cl[m] = uw[m] - xs[k]; cr[m] = xs[k + 1] - uw[m]
    return i, cl, cr


def coursed(seed, ch=(0.16, 0.26), lw=(0.25, 0.55), joint=0.014, depth=0.02, bulge=0.012, rough=0.006, warp=0.02, rot=0.0):
    """Stone or brick laid in courses of uneven height, each stone its own length, face and set-back."""
    r0 = rng(seed)
    ys = -20.0 + np.concatenate([[0.0], np.cumsum(r0.uniform(ch[0], ch[1], int(60 / ch[0]) + 2))])

    def pat(u, v):
        if rot:
            c, s = math.cos(rot), math.sin(rot)
            u, v = u * c + v * s, -u * s + v * c
        q = np.stack([u / 0.5, v / 0.5, np.zeros_like(u)], 1)
        uw = u + warp * fbm(q + seed, seed, 2); vw = v + warp * fbm(q + seed + 5.5, seed + 1, 2)
        j = np.searchsorted(ys, vw, side="right") - 1
        a = vw - ys[j]; b = ys[j + 1] - vw
        i, cl, cr = _rows(uw, j, seed, lw)
        e = np.minimum(np.minimum(a, b), np.minimum(cl, cr))
        idh = _hash(i, j, np.zeros_like(i), seed + 3)
        jm = 1 - smooth(e, joint * 0.4, joint * 1.4)
        pil = smooth(e, 0, 0.045)
        fq = np.stack([u / 0.09, v / 0.07, idh * 40], 1)
        d = -depth * jm + bulge * pil * (0.5 + idh) + (idh - 0.5) * bulge * 0.8
        d = d + facets(fq, seed + 9, concave=True) * rough * (1 - jm) + fbm(q * 25, seed + 4, 3) * rough * 0.25
        return dict(d=d, id=idh, joint=jm, gco=np.stack([u, v, idh * 31.0], 1))
    return pat


def slates(seed, expo=0.135, wr=(0.13, 0.24), thick=0.012):
    """Roof slates in overlapping rows; v runs up the slope."""
    def pat(u, v):
        q = np.stack([u / 0.4, v / 0.4, np.zeros_like(u)], 1)
        t = v / expo + 0.06 * fbm(q + seed, seed, 2)
        j = np.floor(t).astype(np.int64); f = t - j
        i, cl, cr = _rows(u, j, seed, wr)
        idh = _hash(i, j, np.zeros_like(i), seed + 3)
        e = np.minimum(cl, cr)
        gap = 1 - smooth(e, 0.002, 0.007)
        # A few slates have a corner broken off at the exposed lower edge.
        chip = (idh > 0.82) * (1 - smooth(e + f * expo * 0.8, 0.02, 0.05))
        lift = (thick + (idh - 0.5) * 0.008) * (1 - f)
        d = lift * (1 - gap) * (1 - chip) + fbm(q * 12, seed + 4, 3) * 0.0012 + (idh - 0.5) * 0.002
        under = smooth(f, 0.9, 1.0)
        moss = smooth(fbm(q * 0.5 + seed, seed + 6, 3), 0.12, 0.45)
        return dict(d=d, id=idh, joint=np.maximum(np.maximum(gap, chip), under * 0.85), extra=moss,
                    gco=np.stack([u, v, idh * 31.0], 1))
    return pat


def planks(seed, bw=0.2, gap=0.005, vertical=False, groove=0.008):
    """Boards side by side with butt joints here and there. Boards run along u unless 'vertical'."""
    def pat(u, v):
        s, a = (v, u) if vertical else (u, v)
        t = a / bw + seed * 0.37
        j = np.floor(t).astype(np.int64); f = (t - j) * bw
        z = np.zeros_like(j)
        idh = _hash(j, z, z, seed)
        L = 1.7 + 1.8 * _hash(j, z, z, seed + 1)
        ts = (s + 50.0 + _hash(j, z, z, seed + 2) * 3.0) / L
        ef = (ts - np.floor(ts)) * L
        e = np.minimum(np.minimum(f, bw - f), np.minimum(ef, L - ef))
        g = 1 - smooth(e, gap * 0.5, gap * 1.5 + 0.002)
        q = np.stack([s / 0.5, a / 0.1, idh * 9], 1)
        d = -groove * g + (idh - 0.5) * 0.004 - 0.0015 * np.cos(2 * math.pi * f / bw) + fbm(q, seed + 3, 3) * 0.0012
        return dict(d=d, id=idh, joint=g, gco=np.stack([s + idh * 37.0, a, idh * 11.0], 1))
    return pat


def plaster(seed, chips=0.5):
    """Hand-trowelled lime plaster: soft swells, trowel sweeps, and places where it has broken away to the daub."""
    def pat(u, v):
        q = np.stack([u, v, np.zeros_like(u)], 1) + seed * 1.7
        d = fbm(q / 0.5, seed, 3) * 0.005 + facets(q / np.array([0.3, 0.13, 1.0]), seed + 1, concave=True) * 0.004
        d = d + fbm(q / 0.07, seed + 2, 2) * 0.0006
        c = fbm(q / 0.55, seed + 4, 3) + 0.2 * fbm(q / 0.06, seed + 5, 2)
        cm = smooth(c, 0.52 - 0.16 * chips, 0.55 - 0.16 * chips)
        d = d - cm * 0.012 + cm * fbm(q / 0.02, seed + 6, 2) * 0.003
        stain = smooth(fbm(q / 0.9, seed + 7, 3) + 0.3 * fbm(q / 0.2, seed + 8, 2), -0.45, 0.45)
        return dict(d=d, id=stain, joint=cm)
    return pat


def wattle(seed, sp=0.11, r=0.015):
    """Woven hazel rods on the diagonal over rough daub."""
    def pat(u, v):
        a = (u + v) * 0.7071; b = (u - v) * 0.7071
        out = np.zeros_like(u); idh = np.zeros_like(u)
        for k, (x, y) in enumerate(((a, b), (b, a))):
            t = x / sp
            j = np.floor(t); fa = (t - j - 0.5) * sp
            rr = r * (0.8 + 0.4 * _hash(j.astype(np.int64), np.zeros(len(j), np.int64), np.zeros(len(j), np.int64), seed + k))
            h = np.sqrt(np.maximum(rr * rr - fa * fa, 0)) + 0.007 * np.cos(math.pi * y / sp + math.pi * j + k * math.pi) * (np.abs(fa) < rr)
            idh = np.where(h > out, _hash(j.astype(np.int64), np.full(len(j), k, np.int64), np.zeros(len(j), np.int64), seed + 5), idh)
            out = np.maximum(out, h)
        q = np.stack([u / 0.05, v / 0.05, np.zeros_like(u)], 1)
        daub = fbm(q, seed, 3) * 0.003
        stick = smooth(out, 0.002, 0.005)
        return dict(d=np.maximum(out, daub) - 0.004, id=idh, joint=1 - stick,
                    gco=np.stack([np.where(stick > 0.5, b, u), np.where(stick > 0.5, a, v), idh * 13.0], 1))
    return pat


def panes(seed, sp=0.085):
    """Small diamond panes in lead cames."""
    def pat(u, v):
        a = (u + v) * 0.7071 / sp; b = (u - v) * 0.7071 / sp
        ia, ib = np.floor(a), np.floor(b)
        e = np.minimum(np.minimum(a - ia, 1 - a + ia), np.minimum(b - ib, 1 - b + ib)) * sp
        lead = 1 - smooth(e, 0.0035, 0.006)
        idh = _hash(ia.astype(np.int64), ib.astype(np.int64), np.zeros(len(u), np.int64), seed)
        q = np.stack([u / 0.06, v / 0.06, idh * 5], 1)
        d = lead * 0.004 + fbm(q, seed, 2) * 0.0008 * (1 - lead) + (idh - 0.5) * 0.0012 * (1 - lead)
        return dict(d=d, id=idh, joint=lead)
    return pat

# ----------------------------------------------------------------------------------------------------------------------
# Materials
# ----------------------------------------------------------------------------------------------------------------------

def _mul(c, k, w=(1, 1, 1)):
    return tuple(min(1.0, c[i] * k * w[i]) for i in range(3)) + (1,)


def mat_masonry(name, base, mortar, var=0.22, moss=0.0, rough=0.88, moss_col="#5b6136", bump=0.004):
    """Stone, brick or slate: one tone per unit (aux.x), darker joints (aux.y), moss where aux.z and noise agree."""
    m, nt = mk._new_mat(name)
    g = nt.attr(); a = nt.sep(nt.attr("aux"))
    c = hexc(base)
    col = nt.ramp(a[0], [(0.0, _mul(c, 1 - var, (1.08, 1.0, 0.88))), (0.3, _mul(c, 1 - var * 0.3)), (0.55, c), (0.8, _mul(c, 1 + var * 0.7, (1.04, 1.0, 0.94))), (1.0, _mul(c, 1 - var * 0.5, (0.92, 1.0, 1.1)))])
    mott = nt.noise(g, 11.0, 5, 0.65)
    col = nt.mix(nt.ramp(mott, [(0.3, 0.3), (0.7, 0.0)]), col, _mul(c, 0.62))
    col = nt.mix(nt.ramp(mott, [(0.6, 0.0), (0.9, 0.25)]), col, _mul(c, 1.35))
    big = nt.noise(g, 1.3, 3, 0.5)
    col = nt.mix(nt.ramp(big, [(0.35, 0.25), (0.6, 0.0)]), col, _mul(c, 0.7))
    col = nt.mix(nt.math("MULTIPLY", a[1], 0.9), col, hexc(mortar))
    if moss:
        mm = nt.ramp(nt.noise(g, 2.3, 4, 0.6), [(0.5, 0.0), (0.68, 1.0)])
        mm = nt.math("MULTIPLY", mm, nt.math("ADD", nt.math("MULTIPLY", nt.math("MAXIMUM", a[1], a[2]), 0.75), 0.25))
        col = nt.mix(nt.math("MULTIPLY", mm, moss), col, nt.ramp(nt.noise(g, 30.0, 3, 0.6), [(0.3, _mul(hexc(moss_col), 0.7)), (0.8, hexc(moss_col))]))
    h = nt.math("ADD", nt.math("MULTIPLY", nt.noise(g, 70.0, 4, 0.7), 0.5), nt.math("MULTIPLY", mott, 0.5))
    return mk._finish(name, m, nt, col, rough, 0.0, h, bump_dist=bump)


def mat_plaster(name, base, daub="#8a7355"):
    """Limewashed plaster: stained and mottled, grimy low down, daub showing in the chips (aux.y)."""
    m, nt = mk._new_mat(name)
    g = nt.attr(); a = nt.sep(nt.attr("aux")); hr = nt.sep(nt.attr("hrel"))
    c = hexc(base)
    col = nt.ramp(a[0], [(0.1, _mul(c, 0.66, (1.0, 0.95, 0.86))), (0.5, c), (0.9, _mul(c, 1.2, (1.0, 1.0, 1.06)))])
    mott = nt.noise(g, 6.0, 5, 0.6)
    col = nt.mix(nt.ramp(mott, [(0.3, 0.22), (0.6, 0.0)]), col, _mul(c, 0.7, (1.0, 0.95, 0.85)))
    col = nt.mix(nt.ramp(mott, [(0.62, 0.0), (0.9, 0.2)]), col, _mul(c, 1.25))
    grime = nt.math("MULTIPLY", nt.ramp(hr[0], [(0.0, 0.7), (0.3, 0.0)]), nt.ramp(nt.noise(g, 2.0, 4, 0.6), [(0.3, 0.3), (0.65, 1.0)]))
    col = nt.mix(grime, col, _mul(c, 0.5, (0.9, 0.95, 0.8)))
    dc = hexc(daub)
    col = nt.mix(a[1], col, nt.ramp(nt.noise(g, 40.0, 3, 0.6), [(0.3, _mul(dc, 0.7)), (0.8, _mul(dc, 1.15))]))
    h = nt.math("MULTIPLY", nt.noise(g, 45.0, 4, 0.65), 0.5)
    return mk._finish(name, m, nt, col, 0.92, 0.0, h, bump_dist=0.003)


def mat_pane(name, glass="#56685a", lead="#34383a"):
    """Old greenish window glass in lead. Opaque: the kit has no transparency."""
    m, nt = mk._new_mat(name)
    g = nt.attr(); a = nt.sep(nt.attr("aux"))
    c = hexc(glass)
    col = nt.ramp(a[0], [(0.0, _mul(c, 0.7)), (0.5, c), (1.0, _mul(c, 1.3, (1.0, 1.05, 0.9)))])
    col = nt.mix(nt.ramp(nt.noise(g, 18.0, 3, 0.5), [(0.4, 0.0), (0.8, 0.25)]), col, _mul(c, 1.5))
    col = nt.mix(a[1], col, hexc(lead))
    r = nt.math("ADD", 0.22, nt.math("MULTIPLY", a[1], 0.4))
    return mk._finish(name, m, nt, col, r, 0.0, nt.math("MULTIPLY", nt.noise(g, 25.0, 2, 0.5), 0.2), bump_dist=0.001)


def cloth(seed):
    """Plain woven cloth lying on something: soft folds and a fine weave."""
    def pat(u, v):
        q = np.stack([u, v, np.zeros_like(u)], 1) + seed * 2.3
        d = fbm(q / 0.22, seed, 3) * 0.005 + fbm(q / 0.04, seed + 2, 2) * 0.0008
        return dict(d=d, id=0.5 + 0.35 * fbm(q / 0.5, seed + 1, 3), joint=np.zeros_like(u))
    return pat


def prism(mat, prof, sides, pat, a0=0.0, a1=2 * math.pi, res=0.01, uvscale=1.0):
    """A many-sided solid of flat faces: the (radius, z) profile, bottom to top, turned in 'sides' steps from a0 to a1."""
    parts = []
    P = lambda a, r, z: (r * math.cos(a), r * math.sin(a), z)
    for k in range(sides):
        ak, ak1 = a0 + (a1 - a0) * k / sides, a0 + (a1 - a0) * (k + 1) / sides
        run = 0.0
        for (r0, z0), (r1, z1) in zip(prof[:-1], prof[1:]):
            pts = [P(ak, r0, z0), P(ak1, r0, z0), P(ak1, r1, z1), P(ak, r1, z1)]
            if r0 < 1e-6:
                pts = [pts[0], pts[2], pts[3]]
            elif r1 < 1e-6:
                pts = pts[:3]
            u = (-math.sin((ak + ak1) / 2), math.cos((ak + ak1) / 2), 0)
            parts.append(poly_panel(mat, pts, u, pat, res, uv0=(k * 1.7, run), uvscale=uvscale))
            run += math.hypot(r1 - r0, z1 - z0)
    return parts
