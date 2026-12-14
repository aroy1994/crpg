"""Shared parts for the weapons: tier recipes, blades, grips, guards, pommels, hafts.
A held weapon lies along +Y (tip or head toward +Y) with its pivot at the grip centre; blade flats face +Z and -Z."""
import sys, os, math
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(ROOT, "..", "_lib"))
import mk, surf
from mk import Part, beam, beam_between, rod, rod_between, lathe, rng, box_part, fbm, facets, smooth, tube_path, lump
from surf import poly_panel

PIECES = {}
TIERS = ("crude", "common", "fine", "masterwork")
# per tier: blade metal, fittings metal, grip material, grip style, trim (bands) metal or None
RECIPE = {
    "crude": dict(blade="iron_crude", fit="iron_crude", grip="cord", wrap="cord", band=None),
    "common": dict(blade="iron", fit="iron", grip="leather", wrap="bands", band=None),
    "fine": dict(blade="steel", fit="bronze", grip="leather", wrap="bands", band="bronze"),
    "masterwork": dict(blade="steel_mw", fit="bronze", grip="leather_dark", wrap="cross", band="gold"),
}
TB = dict(chamfer=0.003, stations=2, wander=0, facet=0.0008, chip=0.0015, res=0.004)


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.012, ray=0.03, size=1024, ground_ao=False, views=("34", "top", "scale")); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def tiered(base, **opts):
    """Registers fn(tier) once per tier as <base>_<tier>."""
    def deco(fn):
        for t in TIERS:
            piece(f"{base}_{t}", **opts)(lambda t=t: fn(t))
        return fn
    return deco


def materials():
    mk.mat_iron("iron_crude", "#4A4640", rust=0.28, metal=0.8, rough=0.74)
    mk.mat_iron("iron", "#6E6B66", rust=0.18, metal=0.85, rough=0.56)
    mk.mat_iron("steel", "#9a9e9e", rust=0.03, metal=0.9, rough=0.46)
    mk.mat_iron("steel_mw", "#b2b4b2", rust=0.0, metal=0.92, rough=0.4)
    mk.mat_iron("bronze", "#8C6A3A", rust=0.06, metal=0.9, rough=0.45)
    mk.mat_iron("gold", "#C9A227", rust=0.0, metal=0.92, rough=0.42)
    mk.mat_iron("silver", "#C0C4C8", rust=0.0, metal=0.9, rough=0.4)
    mk.mat_wood("haft", "#7A5634", dark=0.55, light=1.3)
    mk.mat_wood("haft_dark", "#4a3524", dark=0.55, light=1.3)
    mk.mat_wood("yew", "#8a6236", dark=0.6, light=1.3, new=True)
    surf.mat_plaster("leather", "#5A3A24", daub="#5A3A24")
    surf.mat_plaster("leather_dark", "#3a2a20", daub="#3a2a20")
    surf.mat_plaster("scabbard", "#4A2F20", daub="#4A2F20")
    mk.mat_wood("fletch", "#8A8A84", dark=0.6, light=1.25, grain=0.7)
    surf.mat_plaster("black", "#151515", daub="#151515")
    mk.mat_wood("red", "#8B1E1E", dark=0.75, light=1.2, grain=0.15, new=True)
    mk.mat_wood("old_red", "#7A3A2A", dark=0.45, light=1.25, grain=0.8)
    mk.mat_wood("old_brown", "#5A3F2E", dark=0.5, light=1.3)
    surf.mat_plaster("cloth_red", "#8B3A32", daub="#8B3A32")
    mk.mat_rope("cord", "#8A7A5A")
    mk.mat_rope("string", "#b8a888")


def along_y(part, y=0.0, x=0.0, z=0.0):
    """Stands a lathed or Z-up part along +Y at (x, y, z)."""
    return part.place((x, y, z), (1, 0, 0), (0, 1, 0))


# ----------------------------------------------------------------------------------------------------------------------
# Blades: a cross-section carried along Y, its width and thickness scaled apart at each station
# ----------------------------------------------------------------------------------------------------------------------
DIAMOND = np.array([(-0.5, 0.0), (-0.13, -0.5), (0.13, -0.5), (0.5, 0.0), (0.13, 0.5), (-0.13, 0.5)])
WEDGE = np.array([(0.0, -0.5), (0.35, -0.42), (1.0, 0.0), (0.35, 0.42), (0.0, 0.5)])     # back at 0, edge at 1


def swept(mat, ys, xs, wid, thick, prof, seed, disp=None, n_hi=140, zs=None, sharp=40.0, prof_hi=None):
    """Stations at heights ys with centre-line offsets xs; 'wid' and 'thick' scale the unit profile."""
    ys = np.asarray(ys, float); xs = np.asarray(xs, float)
    zs = np.zeros_like(ys) if zs is None else np.asarray(zs, float)
    lo = np.stack([xs, ys, zs], 1)
    u = np.linspace(0, 1, n_hi); ul = (ys - ys[0]) / (ys[-1] - ys[0])
    it = lambda a: np.interp(u, ul, np.asarray(a, float))
    hi = np.stack([it(xs), it(ys), it(zs)], 1)
    sl = np.stack([wid, thick], 1); sh = np.stack([it(wid), it(thick)], 1)
    ph = mk.resample(prof, 1.0 / 60, closed=True) if prof_hi is None else prof_hi
    if disp is None:
        disp = lambda s_, t_, P, N, Lx, T: fbm(P / 0.012 + seed, seed, 3) * 0.0003
    # up is -Z so that the profile's first axis runs toward +X
    return mk.sweep(mat, lo, prof, hi, ph, up=(0, 0, -1), disp=disp, scale_lo=sl, scale_hi=sh, seed=seed, sharp=sharp)


def blade_disp(tier, seed, w, y0, L, fuller=True):
    def f(s, t, P, N, Lx, T):
        flat = smooth(np.abs(N[:, 2]), 0.5, 0.8)
        d = fbm(np.stack([P[:, 0] / 0.01, P[:, 1] / 0.05, P[:, 2] / 0.01], 1) + seed, seed, 3) * 0.00025
        if tier == "crude":
            q = np.stack([P[:, 0] / 0.03, P[:, 1] / 0.035, P[:, 2] / 0.03], 1) + seed
            d = d + facets(q, seed) * 0.0022 + fbm(q * 2.5, seed + 1, 3) * 0.0012
        elif fuller:
            fw = w * 0.13
            run = smooth(P[:, 1], y0 + 0.01, y0 + 0.03) * (1 - smooth(P[:, 1], y0 + L * 0.55, y0 + L * 0.68))
            d = d - 0.0012 * (1 - smooth(np.abs(P[:, 0]), fw * 0.5, fw)) * run * flat
        if tier == "masterwork":
            # engraved border: two fine lines following the edges, and short open strokes between them
            e = np.abs(np.abs(P[:, 0]) - w * 0.2)
            run = smooth(P[:, 1], y0 + 0.01, y0 + 0.02) * (1 - smooth(P[:, 1], y0 + L * 0.42, y0 + L * 0.5))
            d = d - 0.0005 * (1 - smooth(e, 0.0005, 0.0014)) * run * flat
            k = (P[:, 1] / 0.012 + np.sign(P[:, 0]) * P[:, 0] / 0.012) % 1.0
            band = (np.abs(P[:, 0]) > w * 0.22) & (np.abs(P[:, 0]) < w * 0.33)
            d = d - 0.0004 * (1 - smooth(np.abs(k - 0.5), 0.05, 0.12)) * run * flat * band
        return d
    return f


SHAPES = {"sword": ([0, 0.7, 0.9, 1.0], [1.0, 0.8, 0.46, 0.03]), "leaf": ([0, 0.12, 0.3, 0.75, 1.0], [0.4, 0.85, 1.0, 0.5, 0.03]),
          "barbed": ([0, 0.04, 0.12, 1.0], [0.3, 1.0, 0.8, 0.03]), "spike": ([0, 0.1, 1.0], [0.8, 1.0, 0.04])}


def blade(tier, y0, L, w, t, seed, n=11, fuller=True, shape="sword", mat=None):
    """A straight double-edged blade from y0 to y0 + L, w wide and t thick at its widest."""
    r = rng(seed)
    u = np.linspace(0, 1, n) ** 0.85
    wid = w * np.interp(u, *SHAPES[shape])
    thick = t * np.interp(u, [0, 0.8, 1.0], [1.0, 0.7, 0.12])
    xs = np.zeros(n)
    if tier == "crude":
        wid = wid * (1 + r.uniform(-0.13, 0.13, n)); xs = r.uniform(-0.05, 0.05, n) * w * (u < 0.98)
        thick = thick * 1.25
    return swept(mat or RECIPE[tier]["blade"], y0 + L * u, xs, wid, thick, DIAMOND, seed, blade_disp(tier, seed, w, y0, L, fuller and shape == "sword"))


# ----------------------------------------------------------------------------------------------------------------------
# Grips, bands, pommels, guards, hafts
# ----------------------------------------------------------------------------------------------------------------------
def wrap_disp(style, r, seed):
    def f(aa, ll, P):
        turn = aa / (2 * math.pi * r)
        n = fbm(np.stack([aa / 0.004, ll / 0.004, np.zeros_like(aa)], 1) + seed, seed, 2) * 0.0003
        if style == "cord":
            return 0.0016 * np.abs(np.sin(math.pi * (ll / 0.0065 + turn))) - 0.0008 + n * 2
        if style == "bands":
            return 0.0011 * ((ll / 0.017 + turn) % 1.0) - 0.0005 + n
        if style == "cloth":
            return 0.0014 * ((ll / 0.022 + turn * 2) % 1.0) - 0.0006 + n * 2
        g1 = np.abs((ll / 0.034 + turn) % 1.0 - 0.5); g2 = np.abs((ll / 0.034 - turn) % 1.0 - 0.5)
        return -0.0011 * ((1 - smooth(g1, 0.02, 0.07)) + (1 - smooth(g2, 0.02, 0.07))) + n
    return f


def grip(mat, style, y0, y1, r, seed, swell=1.08, segs=8):
    L = y1 - y0
    prof = [(r * 0.94, 0.0), (r * swell, L * 0.4), (r * 0.9, L)]
    return along_y(lathe(mat, prof, segs=segs, res=0.0012, seed=seed, disp=wrap_disp(style, r, seed)), y0)


def band(mat, y, r, h, seed=0, lip=0.0025, segs=8):
    prof = [(r - 0.002, -h / 2), (r + lip, -h / 2), (r + lip * 1.25, 0.0), (r + lip, h / 2), (r - 0.002, h / 2)]
    return along_y(lathe(mat, prof, segs=segs, res=0.0012, seed=seed, rough=0.0002), y)


def pommel(tier, y, r, seed):
    """Sits below y (its top is at y). Plain solid shapes: no rings or wheels."""
    fit = RECIPE[tier]["fit"]
    if tier == "crude":
        return [lump(fit, r * 1.05, seed, squash=(1, 1, 0.95), sub_lo=1, sub_hi=4, angular=0.22).move(0, y - r * 0.9, 0)]
    if tier == "common":
        prof = [(0.0, -1.75), (0.6, -1.6), (1.0, -1.0), (1.0, -0.55), (0.62, -0.12), (0.5, 0.0), (0.0, 0.0)]
        return [along_y(lathe(fit, [(a * r, b * r) for a, b in prof], segs=10, res=0.0015, seed=seed, rough=0.0004), y)]
    prof = [(0.0, -2.0), (0.45, -1.7), (1.0, -1.0), (0.72, -0.3), (0.5, -0.12), (0.5, 0.0), (0.0, 0.0)]
    mat = fit if tier == "fine" else RECIPE[tier]["blade"]
    out = [along_y(lathe(mat, [(a * r, b * r) for a, b in prof], segs=6, res=0.0015, seed=seed, rough=0.0003, sharp=30.0), y)]
    if tier == "masterwork":
        out.append(band("gold", y - r * 0.08, r * 0.5, r * 0.16, seed + 1, lip=0.0012))
        out.append(band("gold", y - r * 1.0, r * 0.98, r * 0.1, seed + 2, lip=0.0012, segs=6))
    return out


def guard(tier, y, half, seed, t=0.014, d=0.02):
    """Cross-guard centred at y; 'half' is its half length."""
    fit = RECIPE[tier]["fit"]
    if tier == "crude":
        out = [beam_between(fit, (-half, y, 0), (half, y, 0), t * 1.15, d, seed=seed, chamfer=0.004, stations=5, wander=0.003, facet=0.004, chip=0.004, res=0.003)]
        for k, s in enumerate((-1, 1)):
            out.append(lump(fit, t * 0.95, seed + 3 + k, squash=(1, 1, 1), sub_lo=1, sub_hi=3, angular=0.2).move(s * half, y, 0))
        return out
    if tier == "common":
        return [beam_between(fit, (-half, y, 0), (half, y, 0), t, d * 0.9, seed=seed, **TB)]
    out = [beam_between(fit, (-half, y, 0), (half, y, 0), d, t, up=(0, 1, 0), seed=seed, chamfer=0.003, stations=7, wander=0, facet=0.0008, chip=0.001, res=0.003, bow=-half * 0.1)]
    for k, sg in enumerate((-1, 1)):
        ye = y + half * 0.1
        out.append(beam_between(fit, (sg * half * 0.8, ye - half * 0.035, 0), (sg * half * 1.03, ye, 0), d * 1.3, t * 1.2, up=(0, 1, 0), seed=seed + 2 + k, **TB))
    out.append(beam_between(fit, (-t * 0.9, y + t * 0.25, 0), (t * 0.9, y + t * 0.25, 0), d * 1.12, t * 1.5, up=(0, 1, 0), seed=seed + 5, **TB))
    return out


def haft(mat, y0, y1, r, seed, segs=7, crook=0.0, crude=False):
    """A round wooden haft; 'crook' bends it a little, and a crude one is knotty."""
    n = 7
    u = np.linspace(0, 1, n)
    r_ = rng(seed)
    xs = crook * np.sin(math.pi * u) + (r_.uniform(-0.004, 0.004, n) if crude else 0)
    zs = r_.uniform(-0.003, 0.003, n) if crude else np.zeros(n)
    pts = np.stack([xs, y0 + (y1 - y0) * u, zs], 1)
    return tube_path(mat, pts, r, segs=segs, res=0.004, seed=seed, rough=0.0014 if crude else 0.0005, up=(0, 0, 1))


def cap(mat, y, r, h, seed, down=True, point=False):
    """A metal shoe on a haft's end, below y if 'down'."""
    prof = [(0.0, -h), (r * (0.25 if point else 0.92), -h * (0.6 if point else 1.0)), (r * 1.12, -h * 0.25), (r * 1.08, 0.0), (r * 0.9, 0.0)]
    p = lathe(mat, prof, segs=8, res=0.0015, seed=seed, rough=0.0004)
    if not down:
        p.xf(mk.Matrix.Rotation(math.pi, 4, "X"))
    return along_y(p, y)


def flat_pat(seed):
    return lambda a, b: dict(d=fbm(np.stack([a / 0.01, b / 0.01, np.zeros_like(a)], 1) + seed, seed, 2) * 0.0002, id=np.full_like(a, 0.5), joint=np.zeros_like(a))


def flat(mat, pts, seed, res=0.003):
    """A flat polygon, anticlockwise seen from outside."""
    p = np.array(pts, float)
    return poly_panel(mat, [tuple(q) for q in p], tuple(p[1] - p[0]), flat_pat(seed), res=res)


def block(mat, sx, sy, sz, at, seed, chamfer=0.003):
    """A small block centred at 'at'."""
    return box_part(mat, sx, sy, sz, chamfer=chamfer, seed=seed, res=0.003, facet=0.0006, chip=0.001).move(at[0], at[1], at[2] - sz / 2)


def two_sided(mat, pts, seed, off=0.0006, udir=None, res=0.003):
    """A thin flat shape seen from both sides. pts lie in one plane."""
    p = np.array(pts, float)
    n = np.cross(p[1] - p[0], p[2] - p[0]); n /= np.linalg.norm(n)
    u = udir if udir is not None else tuple(p[1] - p[0])
    pat = flat_pat(seed)
    return [poly_panel(mat, [tuple(q + n * off) for q in p], u, pat, res=res), poly_panel(mat, [tuple(q - n * off) for q in p[::-1]], u, pat, res=res, uv0=(1, 0))]


def axe_blade(tier, yc, r, reach, hb, ht, seed, t=0.026, mat=None, side=1):
    """An axe blade on the +X side of a haft of radius r, its eye at yc: hb of blade below the eye, ht above, edge 'reach' out.
    It is swept outward from the eye, so its section stays square to the haft."""
    u = np.array([0.0, 0.12, 0.3, 0.5, 0.7, 0.85, 0.94, 1.0])
    H = hb + ht
    eye = min(0.055, H * 0.4)
    hgt = eye + (H - eye) * np.interp(u, [0, 0.12, 0.5, 0.85, 0.94, 1.0], [0.0, 0.0, 0.32, 0.93, 1.0, 0.86])
    thick = t * np.interp(u, [0, 0.12, 0.85, 1.0], [1.0, 0.95, 0.28, 0.04])
    drift = (hb - ht) / 2 * np.interp(u, [0, 0.12, 1.0], [0.0, 0.0, 1.0]) ** 1.2
    if tier == "crude":
        rr = rng(seed)
        hgt = hgt * (1 + rr.uniform(-0.08, 0.02, len(u))); thick = thick * 1.2
    x0 = r * 0.5
    p = swept(mat or RECIPE[tier]["blade"], x0 + (reach - x0) * u, drift, hgt, thick, DIAMOND, seed,
              blade_disp("crude" if tier == "crude" else "common", seed, H, x0, reach, False))
    p.rot(-90 if side > 0 else 90, "Z")
    return p.move(0, yc, 0)


def hafted(tier, L, butt, r, seed, wrap_len=0.16, cap_h=0.035, point=False, crook=0.0, top=None):
    """Haft from -butt up, a grip wrap round the pivot and a butt cap: the shared part of axes, maces, hammers and spears."""
    R = RECIPE[tier]
    wood = {"crude": "haft_dark", "masterwork": "haft_dark"}.get(tier, "haft")
    y1 = (L - butt) if top is None else top
    parts = [haft(wood, -butt, y1, r, seed, crook=crook, crude=tier == "crude")]
    parts.append(grip(R["grip"], R["wrap"], -wrap_len / 2, wrap_len / 2, r + 0.0012, seed + 1, swell=1.03))
    if tier != "crude":
        parts.append(cap(R["fit"], -butt + cap_h * 0.75, r, cap_h, seed + 2, point=point))
    if R["band"]:
        parts.append(band(R["band"], wrap_len / 2 + 0.004, r + 0.001, 0.008, seed + 3))
        parts.append(band(R["band"], -wrap_len / 2 - 0.004, r + 0.001, 0.008, seed + 4))
    return parts, y1
