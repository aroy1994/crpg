"""Sheets 3 and 4: drinking horn, knotwork axe head, bone comb, carved stave head and the triskele amulet."""
from common import *
from mk import sweep, tube_path, rect_profile, circle_profile


_sweep = sweep


def sweep(mat, path_lo, prof_lo, path_hi, prof_hi, **kw):
    """mk.sweep, then every face block turned to face outward: side faces away from the path, end caps away from the
    middle of the part. The stock orientation test can leave sides and caps disagreeing, which sends the bake rays
    inward on thin collars."""
    p = _sweep(mat, path_lo, prof_lo, path_hi, prof_hi, **kw)
    for vat, fat, path in (("lv", "lf", np.asarray(path_lo, float)), ("hv", "hf", np.asarray(path_hi, float))):
        v = getattr(p, vat); blocks = getattr(p, fat); mid = v.mean(0); fixed = []
        for bi, f in enumerate(blocks):
            f = np.asarray(f)
            n = np.zeros((len(f), 3))
            for k in range(1, f.shape[1] - 1):
                n += np.cross(v[f[:, k]] - v[f[:, 0]], v[f[:, k + 1]] - v[f[:, 0]])
            cen = v[f].mean(1)
            if bi == 0:
                step = max(1, len(cen) // 4000)
                cs = cen[::step]
                near = path[np.argmin(((cs[:, None, :] - path[None, ::max(1, len(path) // 200), :]) ** 2).sum(2), axis=1) * max(1, len(path) // 200)]
                good = np.einsum("ij,ij->i", n[::step], cs - near) > 0
            else:
                good = np.einsum("ij,ij->i", n, cen - mid) > 0
            fixed.append(f if good.mean() >= 0.5 else f[:, ::-1])
        setattr(p, fat, fixed)
    return p


def _grid_aux(p, cols):
    """Per-vertex 'aux' for a swept part: 'cols' covers the grid, the cap verts after it get plain values."""
    a = np.stack(cols, 1)
    pad = np.tile([0.5, 0.0, 0.0], (len(p.hv) - len(a), 1))
    p.aux = np.vstack([a, pad])
    return p


@piece("skarn_drinking_horn", size=1024, cage=0.004, ray=0.012)
def drinking_horn(seed=8300):
    """Carved drinking horn, 0.40 long, lying on its side: bronze rim band, plain bronze tip cap, and a three-strand
    plait band carved along the upper side. Pivot at the centre of the curve, mouth toward +Y."""
    def path(n):
        u = np.linspace(0, 1, n)
        return np.stack([0.05 * (1 - (2 * u - 1) ** 2) - 0.033, 0.2 - 0.4 * u, np.zeros(n)], 1), u
    rad = lambda u: 0.012 + 0.036 * (1 - u) ** 0.85
    plo, ulo = path(13); phi, uhi = path(260)
    keep = {}
    def disp(s, t, P, N, L, T):
        u = s / L
        v = (t / 0.03 - math.pi / 2) * rad(u)
        b, fl = carve.band(s, v, 0.25, 0.0, 0.19, 0.05, 0.0125, 0.0074, 3, channel=0.0035, soft=0.3)
        streak = fbm(np.stack([s / 0.2, t / 0.25, np.zeros_like(s)], 1) + seed, seed, 3)
        keep["a"] = [np.clip(0.78 - 0.62 * smooth(u, 0.25, 0.95) + streak * 0.35, 0.05, 0.95), fl, np.zeros_like(s)]
        return b + streak * 0.0004
    body = sweep("horn", plo, circle_profile(0.03, 16), phi, circle_profile(0.03, 120), up=(0, 0, 1), caps=False, disp=disp,
                 scale_lo=rad(ulo) / 0.03, scale_hi=rad(uhi) / 0.03, seed=seed)
    _grid_aux(body, keep["a"])
    body.hg = body.hv + rng(seed).uniform(-20, 20, 3)
    parts = [body]
    pt = lambda u: np.stack([0.05 * (1 - (2 * u - 1) ** 2) - 0.033, 0.2 - 0.4 * u, np.zeros(len(u))], 1)
    def collar(mat, us, ks, n_hi, segs, sd):
        us = np.array(us, float); uh = np.linspace(us[0], us[-1], n_hi)
        return sweep(mat, pt(us), circle_profile(0.03, segs), pt(uh), circle_profile(0.03, 96), up=(0, 0, 1), caps=True,
                     scale_lo=rad(np.clip(us, 0, 1)) * np.array(ks) / 0.03, scale_hi=rad(np.clip(uh, 0, 1)) * np.interp(uh, us, ks) / 0.03, seed=sd)
    # Bronze rim band with a rolled lip, the dark mouth set into its face, and a plain rounded tip cap.
    parts.append(collar(BRZ, [-0.004, 0.006, 0.014, 0.02, 0.075, 0.082], [1.1, 1.11, 1.1, 1.05, 1.05, 1.0], 60, 16, seed + 1))
    parts.append(collar("horndark", [-0.0046, 0.004], [0.93, 0.93], 4, 16, seed + 2))
    parts.append(collar(BRZ, [0.905, 0.915, 0.93, 0.985, 1.005, 1.018, 1.024], [1.12, 1.24, 1.2, 1.2, 1.05, 0.7, 0.25], 60, 12, seed + 3))
    return parts


@piece("skarn_axe_head", size=1024, cage=0.004, ray=0.012)
def axe_head(seed=8400):
    """Knotwork axe head, 0.20 long: a socketed bronze head with a raised three-strand plait band on each face.
    Pivot at the socket centre, blade toward +X."""
    sock = lathe(BRZ, [(0.0, 0.03), (0.017, 0.03), (0.019, 0.0), (0.0255, 0.0), (0.0265, 0.004), (0.0255, 0.008), (0.0255, 0.06), (0.021, 0.068), (0.0, 0.068)],
                 segs=12, res=0.0015, seed=seed, rough=0.0005)
    sock.rot(90, "Y").move(-0.03, 0, 0).xf(np.diag([1.0, 0.72, 1.0, 1.0]))
    x0, x1 = 0.012, 0.17
    def path(u):
        n = len(u)
        top = 0.021 + 0.03 * u ** 1.3; bot = -0.021 - 0.088 * u ** 1.9
        w = np.clip((u - 0.86) / 0.14, 0, 1); mid = (top + bot) / 2; k = np.sqrt(1 - (0.7 * w) ** 2)
        top = mid + (top - mid) * k; bot = mid + (bot - mid) * k
        pts = np.stack([x0 + (x1 - x0) * u, np.zeros(n), (top + bot) / 2], 1)
        th = 0.031 * (1 - u) ** 0.75 + 0.0016
        return pts, np.stack([th / 0.02, (top - bot) / 0.09], 1)
    plo, slo = path(np.array([0, 0.15, 0.3, 0.45, 0.6, 0.75, 0.86, 0.92, 0.97, 1.0])); phi, shi = path(np.linspace(0, 1, 200))
    zc = lambda x: -0.004 - 0.22 * (x - 0.04)
    def disp(s, t, P, N, L, T):
        wf = smooth(np.abs(N[:, 1]), 0.75, 0.93)
        u = P[:, 0] - 0.092; v = P[:, 2] - zc(P[:, 0])
        ends = 1 - smooth(np.abs(u), 0.047, 0.053)
        h = carve.braid(u, v, 0.044, 0.0085, 0.0041, 3) * ends
        return h * 0.5 * wf + fbm(P / 0.012 + seed, seed, 3) * 0.0004
    blade = sweep(BRZ, plo, rect_profile(0.02, 0.09, 0.003), phi, mk.round_profile(rect_profile(0.02, 0.09, 0.003), 0.0008), up=(0, 0, 1), caps=True,
                  disp=disp, scale_lo=slo, scale_hi=shi, seed=seed + 1)
    blade.hg = blade.hv + rng(seed).uniform(-20, 20, 3)
    return [sock, blade]


@piece("skarn_bone_comb", size=1024, cage=0.003, ray=0.008)
def bone_comb(seed=8500):
    """Bone comb, 0.14 x 0.11 x 0.008: one row of teeth under a rope-twist band. Stands in the XZ plane with the
    teeth down; pivot at the centre of the top edge."""
    plo = np.array([[-0.07, 0, -0.029], [0.07, 0, -0.029]]); phi = np.stack([np.linspace(-0.07, 0.07, 280), np.zeros(280), np.full(280, -0.029)], 1)
    def disp(s, t, P, N, L, T):
        wf = smooth(np.abs(N[:, 1]), 0.75, 0.93)
        ends = 1 - smooth(np.abs(P[:, 0]), 0.06, 0.066)
        h = carve.braid(P[:, 0], P[:, 2] + 0.0125, 0.021, 0.0036, 0.0034, 2) * ends * 0.3
        h = h + 0.0011 * np.exp(-((P[:, 2] + 0.0245) / 0.0016) ** 2) * ends + 0.0008 * np.exp(-((P[:, 2] + 0.003) / 0.0014) ** 2) * ends
        return h * wf + fbm(P / 0.006 + seed, seed, 3) * 0.00012
    prof = rect_profile(0.008, 0.058, 0.0022)
    parts = [sweep("bone", plo, prof, phi, mk.round_profile(prof, 0.0008), up=(0, 0, 1), caps=True, disp=disp, seed=seed)]
    xs = [-0.066, 0.066] + list(np.linspace(-0.0565, 0.0565, 15))
    for i, x in enumerate(xs):
        w = 0.008 if i < 2 else 0.0047
        tp = rect_profile(w, 0.0056, 0.0012)
        zl = np.array([-0.054, -0.11]); zh = np.linspace(-0.054, -0.11, 40)
        mkp = lambda zz: np.stack([np.full(len(zz), x), np.zeros(len(zz)), zz], 1)
        tap = lambda zz: 1.0 - 0.45 * smooth(zz, -0.085, -0.11)
        parts.append(sweep("bone", mkp(zl), tp, mkp(zh), mk.round_profile(tp, 0.0005), up=(0, 1, 0), caps=True, scale_lo=tap(zl), scale_hi=tap(zh), seed=seed + 5 + i))
    return parts


@piece("skarn_stave_head", size=1024, cage=0.012, ray=0.04)
def stave_head(seed=8600):
    """Carved stave head: the top 0.45 of a dark oak stave, an egg-shaped knob over a sleeve of plaited strands.
    Pivot at the base on the axis; the stave runs up +Z."""
    z0, z1 = 0.105, 0.315
    keep = {}
    lo = [(0.0, 0.0), (0.027, 0.0), (0.028, 0.095), (0.046, 0.11), (0.047, 0.3), (0.052, 0.325), (0.066, 0.36), (0.066, 0.395), (0.052, 0.43), (0.026, 0.447), (0.0, 0.45)]
    hi = [(0.0, 0.0), (0.027, 0.0), (0.028, 0.095), (0.03, 0.11), (0.03, 0.3), (0.042, 0.318), (0.058, 0.338), (0.066, 0.365), (0.067, 0.39), (0.06, 0.415), (0.046, 0.435), (0.024, 0.447), (0.0, 0.45)]
    def disp(a, l, P):
        th = np.arctan2(P[:, 1], P[:, 0]); z = P[:, 2]
        zone = smooth(z, z0 - 0.012, z0 + 0.012) * (1 - smooth(z, z1 - 0.012, z1 + 0.012))
        h = carve.sleeve(th, z, 0.036, 4, 0.125, 0.0155) * zone
        adze = facets(P / 0.03 + seed, seed, concave=True) * 0.0016 * (1 - zone) + fbm(P / 0.008 + seed, seed + 1, 3) * 0.0004
        keep["a"] = np.clip(0.5 + (h / 0.027 - 0.45) * zone * 1.1, 0, 1)
        return h + adze
    p = lathe("skoak", lo, segs=16, res=0.0016, seed=seed, prof_hi=hi, disp=disp)
    p.aux = np.stack([keep["a"], np.zeros(len(p.hv)), np.zeros(len(p.hv))], 1)
    p.hg = p.hv[:, [2, 0, 1]] + rng(seed).uniform(-20, 20, 3)
    return [p]


@piece("skarn_triskele_amulet", size=1024, cage=0.0012, ray=0.004)
def triskele_amulet(seed=8700):
    """Triskele amulet, 0.05 across: three flat bronze arms (5 mm wide, 6 mm apart, 0.65 of a turn each) round an open
    hub, hung on a cord from a small lug behind one arm. Hangs in the XZ plane facing -Y; pivot at the top of the cord."""
    zc = -0.145
    parts = []
    tips = []
    for k in range(3):
        ph = 0.9 + 2 * math.pi * k / 3
        def arm(step):
            x, z = carve.spiral(0.0038, (0.0238 - 0.0038) / 0.65, 0.65, phase=ph, cx=0.0, cy=zc, step=step)
            return np.stack([x, np.zeros_like(x), z], 1)
        alo, ahi = arm(0.004), arm(0.0006)
        def sc(n):
            e = np.minimum(np.arange(n), np.arange(n)[::-1]) / max(n - 1, 1)
            return 0.55 + 0.45 * smooth(e, 0.0, 2.5 / n if n > 12 else 0.12)
        prof = rect_profile(0.005, 0.0026, 0.0007)
        parts.append(sweep(BRZ, alo, prof, ahi, mk.round_profile(prof, 0.0004), up=(0, -1, 0), caps=True, scale_lo=sc(len(alo)), scale_hi=sc(len(ahi)), seed=seed + k))
        tips.append(ahi)
        parts.append(beam_between(BRZ, (0, 0.0021, zc), (ahi[0][0], 0.0021, ahi[0][2]), 0.002, 0.0014, up=(0, 1, 0), seed=seed + 10 + k, chamfer=0.0003, res=0.0005, facet=0.0, chip=0.0))
    allp = np.vstack(tips)
    top = allp[np.argmax(allp[:, 2])]
    parts.append(box_part(BRZ, 0.0045, 0.003, 0.005, chamfer=0.0008, seed=seed + 20, res=0.0006, facet=0.0, chip=0.0).move(top[0], 0.0026, top[2] - 0.0035))
    t = np.linspace(0, 1, 30)
    pts = np.stack([top[0] * (1 - t) ** 1.5 + 0.0025 * np.sin(t * 9.0) * t * (1 - t) * 4, np.full(30, 0.0045) - 0.004 * t, top[2] - 0.001 + (0 - top[2] + 0.001) * t], 1)
    parts.append(tube_path("cord", pts, 0.0013, segs=5, res=0.0012, seed=seed + 30, rough=0.0001, up=(0, 1, 0)))
    return parts
