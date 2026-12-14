"""Shared parts for the shields. A shield faces +Y, top toward +Z; its pivot is the grip centre on the back.
Everything is built flat and bent at the end, so curved shields cost nothing extra."""
import sys, os, math
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(ROOT, "..", "_lib"))
import mk, surf
from mk import Part, beam_between, rod_between, lathe, rng, fbm, smooth, tube_path, lump
from surf import poly_panel

PIECES = {}
TIERS = ("crude", "common", "fine", "masterwork")
PT = 0.02          # plank thickness
TB = dict(chamfer=0.002, wander=0, facet=0.0006, chip=0.001, res=0.004)


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.012, ray=0.03, size=1024, ground_ao=False, views=("34", "yfront", "yback", "scale")); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    mk.mat_iron("iron_crude", "#4A4640", rust=0.3, metal=0.8, rough=0.74)
    mk.mat_iron("iron", "#6E6B66", rust=0.18, metal=0.85, rough=0.56)
    mk.mat_iron("steel", "#9a9e9e", rust=0.03, metal=0.9, rough=0.46)
    mk.mat_iron("steel_mw", "#b2b4b2", rust=0.0, metal=0.92, rough=0.4)
    mk.mat_iron("bronze", "#8C6A3A", rust=0.06, metal=0.9, rough=0.45)
    mk.mat_iron("gold", "#C9A227", rust=0.0, metal=0.92, rough=0.42)
    mk.mat_iron("silver", "#C0C4C8", rust=0.0, metal=0.9, rough=0.42)
    mk.mat_wood("wood_rough", "#8A6A44", dark=0.6, light=1.3, new=True)
    mk.mat_wood("wood", "#7A5634", dark=0.6, light=1.3, new=True)
    mk.mat_wood("wood_back", "#5e4630", dark=0.5, light=1.3)
    mk.mat_wood("bare", "#B79A70", dark=0.6, light=1.2, new=True)
    surf.mat_plaster("leather", "#5A3A24", daub="#3f2819")
    surf.mat_plaster("strap", "#4a3122", daub="#33221a")
    surf.mat_plaster("green", "#2F5233", daub="#274529")
    surf.mat_plaster("cream", "#D8CFAE", daub="#b9ae8c")
    surf.mat_plaster("redbrown", "#7A3A2A", daub="#653023")
    surf.mat_plaster("black", "#151515", daub="#1f1d1b")
    mk.mat_wood("red", "#8B1E1E", dark=0.75, light=1.2, grain=0.15, new=True)
    surf.mat_plaster("hb_red", "#7A3A2A", daub="#5A3F2E")
    surf.mat_plaster("hb_brown", "#5A3F2E", daub="#6b5238")
    mk.mat_rope("cord", "#8A7A5A")


def along_y(part, x=0.0, y=0.0, z=0.0):
    return part.place((x, y, z), (1, 0, 0), (0, 1, 0))


# ----------------------------------------------------------------------------------------------------------------------
# Outlines: top(x) and bottom(x) over -hw..hw
# ----------------------------------------------------------------------------------------------------------------------
class Outline:
    def __init__(self, hw, top, bot, bend=0.0):
        self.hw, self.top, self.bot, self.bend = hw, top, bot, bend

    def loop(self, n=20, inset=0.0):
        """Points round the edge, anticlockwise seen from the front (+Y), pulled in by 'inset' (a fraction)."""
        k = 1 - inset
        xs = self.hw * np.cos(np.linspace(0, math.pi, n))          # +hw .. -hw, bunched at the sides
        up = [(x * k, self.top(x) * k) for x in xs]
        dn = [(x * k, self.bot(x) * k) for x in xs[::-1]]
        pts = up + dn[1:-1]
        return [(p[0], p[1]) for p in pts]


def round_outline(R):
    f = lambda x: math.sqrt(max(R * R - x * x, 0.0))
    return Outline(R, f, lambda x: -f(x))


def heater_outline(W, H, bend):
    hw = W / 2
    z1 = H * 0.12
    return Outline(hw, lambda x: H / 2 - 0.025 * (abs(x) / hw) ** 1.3, lambda x: -H / 2 + (z1 + H / 2) * (abs(x) / hw) ** 1.8, bend)


def kite_outline(W, H, bend):
    hw = W / 2
    z1 = H * 0.22
    return Outline(hw, lambda x: H / 2 - 0.085 * (abs(x) / hw) ** 1.4, lambda x: -H / 2 + (z1 + H / 2) * (abs(x) / hw) ** 1.45, bend)


def wood_pat(seed, rough=0.0006, chips=0.0):
    def pat(u, v):
        q = np.stack([u / 0.25, v / 0.012, np.zeros_like(u)], 1) + seed * 3.1
        d = fbm(q, seed, 3) * rough + fbm(q * (0.2, 1, 1), seed + 1, 2) * rough
        j = smooth(fbm(np.stack([u / 0.09, v / 0.05, np.zeros_like(u)], 1) + seed * 1.3, seed + 2, 3), 0.5 - chips * 0.6, 0.62 - chips * 0.6) if chips else np.zeros_like(u)
        return dict(d=d - j * 0.0008, id=np.full_like(u, (seed * 0.37) % 1.0), joint=j)
    return pat


def skin_pat(seed, rough=0.0005, chips=0.0):
    def pat(u, v):
        q = np.stack([u / 0.02, v / 0.02, np.zeros_like(u)], 1) + 7.7
        d = fbm(q, 5, 3) * rough
        j = smooth(fbm(q * 0.25 + seed, seed, 3), 0.62 - chips, 0.75 - chips) if chips else np.zeros_like(u)
        return dict(d=d, id=np.full_like(u, 0.5), joint=j, gco=np.stack([u, v, np.zeros_like(u)], 1))
    return pat


def boards(ol, mat, seed, y, front=True, n=7, pat=None, step=0.0015, zlo=None, zhi=None, margin=0.985, res=0.004):
    """The face as upright boards between the outline's top and bottom (or between zlo and zhi), at depth y."""
    r = rng(seed)
    w = r.uniform(0.8, 1.25, n); edges = np.concatenate([[0], np.cumsum(w)]) / w.sum()
    xs = (edges * 2 - 1) * ol.hw * margin
    out = []
    for i in range(n):
        x0, x1 = xs[i], xs[i + 1]; xm = (x0 + x1) / 2
        T = lambda x: ol.top(x) if zhi is None else min(ol.top(x), zhi)
        B = lambda x: ol.bot(x) if zlo is None else max(ol.bot(x), zlo)
        if max(T(x0) - B(x0), T(x1) - B(x1), T(xm) - B(xm)) < 0.004:
            continue
        yy = y + (r.uniform(-step, step) if step else 0.0)
        xi = np.linspace(x0, x1, 5)
        pts = [(x0, yy, B(x0))] + [(x, yy, max(T(x), B(x) + 1e-4)) for x in xi] + [(x, yy, B(x)) for x in xi[:0:-1]]
        if not front:
            pts = pts[::-1]
        p = pat(seed * 13 + i) if pat else wood_pat(seed * 13 + i)
        out.append(poly_panel(mat, pts, (0, 0, 1), p, res=res if ol.hw > 0.2 else res / 2, uv0=(i * 1.7, 0)))
    return out


def rim(ol, mat, seed, r=0.016, y=0.0, inset=0.0, segs=6, rough=0.0005, n=22):
    pts = [(x, y, z) for x, z in ol.loop(n, inset)]
    pts.append(pts[0])
    return tube_path(mat, pts, r, segs=segs, res=0.006, seed=seed, rough=rough, up=(0, 1, 0), caps=True)


def studs(ol, mat, seed, y, inset=0.08, r=0.008, spacing=0.085):
    """Dome-headed nails just inside the rim (baked into the texture)."""
    loop = np.array(ol.loop(60, inset)); loop = np.vstack([loop, loop[:1]])
    pts = mk.resample(loop, spacing)[:-1]
    out = []
    for k, (x, z) in enumerate(pts):
        d = lathe(mat, [(r, 0.0), (r * 0.9, r * 0.35), (r * 0.5, r * 0.62), (0.0, r * 0.7)], segs=6, res=0.0015, seed=seed + k, rough=0.0002)
        out.append(along_y(d, x, y, z).high_only())
    return out


def boss(mat, r, h, y, seed, lumpy=False, sharp=50.0):
    """One plain low dome: no flange, steps or rings."""
    if lumpy:
        return [lump(mat, r, seed, squash=(1, h / r * 0.95, 1), sub_lo=2, sub_hi=4, angular=0.12).move(0, y, 0)]
    prof = [(r, 0.0), (r * 0.97, h * 0.22), (r * 0.84, h * 0.55), (r * 0.58, h * 0.84), (r * 0.3, h * 0.96), (0.0, h)]
    return [along_y(lathe(mat, prof, segs=12, res=0.003, seed=seed, rough=0.0005, sharp=sharp), 0, y, 0)]


def strap(mat, p0, p1, seed, w=0.035, lift=0.02, rivets="iron"):
    """A leather strap on the back, bowed away from the boards so an arm fits under it."""
    out = [beam_between(mat, p0, p1, w, 0.005, up=(0, -1, 0), seed=seed, stations=7, bow=lift, **TB)]
    if rivets:
        for k, p in enumerate((p0, p1)):
            d = lathe(rivets, [(0.007, 0.0), (0.006, 0.003), (0.0, 0.005)], segs=6, res=0.0015, seed=seed + 1 + k, rough=0.0002)
            out.append(d.place((p[0], p[1] - 0.002, p[2]), (1, 0, 0), (0, -1, 0)).high_only())
    return out


RAVEN = [  # convex pieces in (across, up); the bird is about 1.2 units tall, perched, body on the slant, facing +across
    [(-0.30, -0.22), (-0.05, -0.30), (0.22, -0.12), (0.30, 0.12), (0.18, 0.30), (-0.02, 0.28), (-0.22, 0.05)],     # body
    [(0.10, 0.22), (0.30, 0.14), (0.36, 0.34), (0.34, 0.46), (0.24, 0.54), (0.12, 0.50), (0.06, 0.36)],            # shaggy neck and head
    [(0.30, 0.36), (0.44, 0.33), (0.58, 0.34), (0.50, 0.40), (0.34, 0.46)],                                         # heavy beak
    [(-0.50, -0.22), (-0.72, -0.56), (-0.62, -0.62), (-0.30, -0.22), (-0.22, 0.02)],                                # wedge tail
    [(-0.02, -0.52), (0.03, -0.52), (0.06, -0.26), (-0.02, -0.26)],                                                 # legs
    [(0.12, -0.50), (0.17, -0.50), (0.18, -0.20), (0.10, -0.20)],
    [(-0.06, -0.56), (0.10, -0.56), (0.10, -0.51), (-0.06, -0.51)],                                                 # feet
    [(0.08, -0.54), (0.24, -0.54), (0.24, -0.49), (0.08, -0.49)],
]


def raven(cx, cz, scale, y, seed):
    """A flat raised silver silhouette on the face. Seen from the front the bird faces left."""
    out = []
    for j, poly in enumerate(RAVEN):
        pts = [(cx + a * scale, y + j * 0.0003, cz + b * scale) for a, b in poly][::-1]
        out.append(poly_panel("silver", pts, (0, 0, 1), skin_pat(seed + j, 0.0003), res=0.0012))
    return out


def bend(parts, ol, shift):
    """Curves the flat shield about its upright axis and moves the grip to the origin."""
    k = ol.bend / (ol.hw ** 2) if ol.bend else 0.0
    for p in parts:
        for attr in ("lv", "hv"):
            v = getattr(p, attr)
            if v is not None:
                v = v.copy(); v[:, 1] += shift - k * v[:, 0] ** 2
                setattr(p, attr, v)
    return parts
