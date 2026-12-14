"""Sheet 3: four circlets and five crowns. Pivot at the centre of the head opening on the base plane, +Z up, front
toward -Y. Points, leaves, scrolls and stones are built flat and then bent round the band."""
from common import *

RC, RK = 0.085, 0.09      # inner radius: circlets 0.17 across, crowns 0.18


def head(**opts):
    o = dict(size=1024, cage=0.002, ray=0.006, views=("34", "front", "scale")); o.update(opts)
    return o


def point(metal, x, z0, w, h, t, seed, shape=1.0, lean=0.0, rib=False, n_lo=3, base=1.0):
    """A flat point standing on z0 at arc position x: w wide at its widest, h tall. shape 1 = straight sides, above 1
    = hollow sides, 'leaf' = a leaf outline with a midrib. Built on y in [0, t] so wrap() puts it on the band."""
    def sc(u):
        if shape == "leaf":
            k = np.sin(np.clip(0.2 + 0.8 * u, 0, 1) * math.pi) ** 0.85 * (1 - u ** 6) + 0.03
        else:
            k = base * (1 - u) ** shape + 0.03
        return np.stack([k, 1 - 0.45 * u], 1)
    zl = np.linspace(0, 1, n_lo); zh = np.linspace(0, 1, 60)
    pth = lambda u: np.stack([np.zeros(len(u)), np.zeros(len(u)), u * h], 1)
    lo = np.array([(-w / 2, -t / 2), (0, -t / 2), (w / 2, -t / 2), (w / 2, t / 2), (0, t / 2), (-w / 2, t / 2)])
    hi = mk.round_profile(mk.rect_profile(w, t, t * 0.3), w / 40.0)
    def disp(s, tt, P, N, L, T):
        d = fbm(P / 0.004 + seed, seed, 2) * 0.00008
        if rib:
            wl = w * np.interp(s / L, zh, sc(zh)[:, 0])
            d = d + (0.0006 * np.exp(-(P[:, 0] / 0.0011) ** 2) - 0.0005 * np.abs(P[:, 0]) / np.maximum(wl, 1e-5)) * smooth(-N[:, 1], 0.5, 0.9) * (1 - smooth(s / L, 0.85, 1.0))
        return d
    p = sweep(metal, pth(zl), lo[:, ::-1] * np.array([1, 1]) if False else lo, pth(zh), hi, up=(0, -1, 0), caps=True, scale_lo=sc(zl), scale_hi=sc(zh), disp=disp, seed=seed)
    if lean:
        p.rot(lean, "Y")
    return p.move(x, t / 2, z0)


def scroll(metal, cx, cz, wx, hz, r, seed, flip=1, turns=0.8, n_lo=22, tilt=0.0):
    """An open S-scroll of wire: it curls tighter toward each end, the two ends curl opposite ways, and neither end
    closes on itself. Fits a box wx by hz centred on (cx, cz), on the plane y = 0."""
    s = np.linspace(-1, 1, 400)
    psi = np.abs(s) ** 2.0 * 2 * math.pi * turns      # heading is even in s, so the two ends curl opposite ways: an S
    x = np.cumsum(np.cos(psi)); z = np.cumsum(np.sin(psi)) * flip
    x -= (x.max() + x.min()) / 2; z -= (z.max() + z.min()) / 2
    if tilt:
        c, sn = math.cos(tilt), math.sin(tilt); x, z = x * c - z * sn, x * sn + z * c
        x -= (x.max() + x.min()) / 2; z -= (z.max() + z.min()) / 2
    x *= (wx - 2 * r) / (x.max() - x.min()); z *= (hz - 2 * r) / (z.max() - z.min())
    pts = np.stack([cx + x, np.zeros(len(s)), cz + z], 1)
    return wire(metal, pts, r, segs=3, n_lo=n_lo, n_hi=200, seed=seed, taper=lambda t: 1.0 - 0.35 * np.abs(2 * t - 1) ** 4, up=(0, 1, 0), hi_segs=8)


def rail(metal, R, z, r, seed, n_lo=32, a0=math.pi / 2, a1=None):
    pts, _ = ring_path(R, 241, "z", a0=a0, a1=a1, z=z)
    return wire(metal, pts, r, segs=4, n_lo=n_lo + 1, n_hi=400, seed=seed, caps=a1 is not None, up=(0, 0, 1), hi_segs=10)


def stones(R, items, metal, seed):
    """Stones on the outside of a band of outer radius R: items are (arc x, z, colour, cut, width, style)."""
    out = []
    for i, (x, z, colour, cut, w, style) in enumerate(items):
        out += setting(colour, cut, w, (x, 0, z), (0, -1, 0), xdir=(1, 0, 0), metal=metal, style=style, seed=seed + i)
    return wrap(out, lambda zz: np.full(np.shape(zz), R))


# ----------------------------------------------------------------------------------------------------------------------
# Circlets
# ----------------------------------------------------------------------------------------------------------------------

@piece("circlet_plain_gold", **head())
def circlet_plain_gold(seed=9400):
    """Plain gold circlet, 12 mm tall, softly domed."""
    t = 0.0022
    return [band(GOLD, RC + t / 2, t, 0.012, axis="z", n_lo=36, n_hi=300, z=0.006, seed=seed, hammer=0.00008)]


@piece("circlet_emerald_silver", **head())
def circlet_emerald_silver(seed=9410):
    """Silver circlet, 14 mm tall, with one oval emerald at the front between two pairs of small beads."""
    t = 0.0022; Ro = RC + t
    parts = [band(SILVER, RC + t / 2, t, 0.014, axis="z", n_lo=36, n_hi=300, z=0.007, seed=seed, hammer=0.00008)]
    parts += stones(Ro - 0.0002, [(0, 0.007, "emerald", "oval", 0.0085, "both")], SILVER, seed)
    parts += wrap([bead(SILVER, 0.0011, (s * (0.0082 + 0.0032 * k), -0.0004, 0.007), seed + 3 + k) for s in (-1, 1) for k in (0, 1)], lambda zz: np.full(np.shape(zz), Ro))
    return parts


@piece("circlet_leaf_bronze", **head())
def circlet_leaf_bronze(seed=9420):
    """Bronze circlet with sixteen raised leaf points standing from a narrow band. 30 mm tall."""
    t = 0.0022; C = 2 * math.pi * (RC + t)
    parts = [band(BRONZE, RC + t / 2, t, 0.008, axis="z", n_lo=32, n_hi=300, z=0.004, seed=seed, hammer=0.0001)]
    leaves = [point(BRONZE, (k + 0.5) / 16 * C - C / 2, 0.005, 0.0285, 0.025, t * 0.8, seed + 2 + k, shape="leaf", rib=True, n_lo=7) for k in range(16)]
    return parts + wrap(leaves, lambda zz: np.full(np.shape(zz), RC + t))


@piece("circlet_filigree_garnet", **head())
def circlet_filigree_garnet(seed=9430):
    """Open filigree gold circlet, 20 mm tall: two wire rails joined by six open S-scrolls, with a small garnet
    and two beads between each pair of scrolls."""
    r = 0.001; R = RC + 0.0012; C = 2 * math.pi * R; n = 6
    parts = [rail(GOLD, R, r, r, seed, n_lo=30), rail(GOLD, R, 0.02 - r, r, seed + 1, n_lo=30)]
    flat = []
    for k in range(n):
        x = (k + 0.5) / n * C - C / 2
        flat.append(scroll(GOLD, x, 0.01, C / n - 0.011, 0.02 - 2.2 * r, 0.00085, seed + 2 + k, flip=1 if k % 2 == 0 else -1))
    parts += wrap(flat, lambda zz: np.full(np.shape(zz), R))
    its = [(k / n * C - C / 2, 0.01, "garnet", "cabochon", 0.0056, "bezel") for k in range(n)]
    parts += stones(R - 0.0005, its, GOLD, seed + 20)
    parts += wrap([bead(GOLD, 0.0011, (k / n * C - C / 2, 0, zz), seed + 40 + k) for k in range(n) for zz in (0.0042, 0.0158)], lambda zz: np.full(np.shape(zz), R))
    return parts


# ----------------------------------------------------------------------------------------------------------------------
# Crowns
# ----------------------------------------------------------------------------------------------------------------------

@piece("crown_four_points", **head())
def crown_four_points(seed=9500):
    """Gold crown: a 30 mm band with four plain points. 80 mm tall."""
    t = 0.0025; C = 2 * math.pi * (RK + t)
    parts = [band(GOLD, RK + t / 2, t, 0.03, axis="z", n_lo=36, n_hi=300, z=0.015, seed=seed, hammer=0.0001)]
    pts = [point(GOLD, k / 4 * C - C / 2, 0.029, 0.056, 0.051, t * 0.9, seed + 2 + k, shape=1.3) for k in range(4)]
    return parts + wrap(pts, lambda zz: np.full(np.shape(zz), RK + t))


@piece("crown_six_points_ruby", **head())
def crown_six_points_ruby(seed=9510):
    """Gold crown with six tall points and six low ones, a ruby under each tall point, small rubies between and one
    on each tall point. 98 mm tall."""
    t = 0.0025; Ro = RK + t; C = 2 * math.pi * Ro
    parts = [band(GOLD, RK + t / 2, t, 0.028, axis="z", n_lo=36, n_hi=300, z=0.014, seed=seed, hammer=0.0001,
                  ridge=lambda v: 0.0006 * (np.exp(-((v - 0.0115) / 0.0012) ** 2) + np.exp(-((v + 0.0115) / 0.0012) ** 2)))]
    flat, its = [], []
    for k in range(6):
        x = (k + 0.5) / 6 * C - C / 2
        flat.append(point(GOLD, x, 0.027, 0.046, 0.071, t * 0.9, seed + 2 + k, shape=1.25))
        flat.append(point(GOLD, x + C / 12, 0.027, 0.03, 0.03, t * 0.9, seed + 10 + k, shape=1.1))
        its += [(x, 0.014, "ruby", "cabochon", 0.0095, "bezel"), (x + C / 12, 0.014, "ruby", "cabochon", 0.0058, "bezel"), (x, 0.047, "ruby", "cabochon", 0.0055, "bezel")]
    return parts + wrap(flat, lambda zz: np.full(np.shape(zz), Ro)) + stones(Ro - 0.0003, its, GOLD, seed + 30)


@piece("crown_leaf_bronze", **head())
def crown_leaf_bronze(seed=9520):
    """Bronze leaf wreath, open at the back where the two stems end: eighteen leaves leaning away from the front,
    with five oval ambers. 62 mm tall."""
    t = 0.002; Ro = RK + t; C = 2 * math.pi * Ro
    gap = math.radians(34)
    parts = [rail(BRONZE, RK + t / 2, 0.006, 0.0026, seed, n_lo=30, a0=math.pi / 2 + gap / 2, a1=2.5 * math.pi - gap / 2)]
    flat = []
    r = rng(seed)
    for k in range(18):
        f = (k + 0.5) / 18
        x = (f - 0.5) * C * (1 - gap / (2 * math.pi)) * 0.97
        side = -1 if x < 0 else 1
        lean = side * (22 + 10 * (k % 2)) * (0.4 if abs(f - 0.5) < 0.06 else 1.0)
        flat.append(point(BRONZE, x, 0.004 + 0.004 * (k % 2), 0.03, 0.05 + 0.008 * ((k + 1) % 2), t * 0.75, seed + 2 + k, shape="leaf", rib=True, n_lo=7, lean=lean))
    parts += wrap(flat, lambda zz: np.full(np.shape(zz), Ro))
    its = [(x, 0.013, "amber", "cabochon", 0.0075, "bezel") for x in (-0.3 * C, -0.15 * C, 0.0, 0.15 * C, 0.3 * C)]
    for i in range(len(its)):
        its[i] = its[i][:4] + (0.0075, "bezel")
    out = []
    for i, (x, z, colour, cut, w, style) in enumerate(its):
        out += setting(colour, cut, w, (x, -t, z), (0, -1, 0), xdir=(1, 0, 0), metal=BRONZE, style=style, l=0.0105, seed=seed + 40 + i)
    return parts + wrap(out, lambda zz: np.full(np.shape(zz), Ro))


@piece("crown_tall_point_silver", **head())
def crown_tall_point_silver(seed=9530):
    """Silver crown with one tall hollow-sided point at the front, four lower points, and seven oval emeralds on
    the band. 155 mm tall."""
    t = 0.0025; Ro = RK + t; C = 2 * math.pi * Ro
    parts = [band(SILVER, RK + t / 2, t, 0.026, axis="z", n_lo=36, n_hi=300, z=0.013, seed=seed, hammer=0.00012,
                  ridge=lambda v: 0.0006 * (np.exp(-((v - 0.0108) / 0.0012) ** 2) + np.exp(-((v + 0.0108) / 0.0012) ** 2)))]
    flat = [point(SILVER, 0.0, 0.025, 0.05, 0.13, t * 0.95, seed + 2, shape=1.9, n_lo=6)]
    for i, f in enumerate((-0.3, -0.16, 0.16, 0.3)):
        flat.append(point(SILVER, f * C, 0.025, 0.03, 0.046, t * 0.9, seed + 3 + i, shape=1.4, n_lo=4))
    its = [(f * C, 0.013, "emerald", "cabochon", 0.0105 if f == 0 else 0.0078, "bezel") for f in (-0.375, -0.25, -0.125, 0.0, 0.125, 0.25, 0.375)]
    out = []
    for i, (x, z, colour, cut, w, style) in enumerate(its):
        out += setting(colour, cut, w, (x, 0, z), (0, -1, 0), xdir=(1, 0, 0), metal=SILVER, style=style, l=w * 1.35, seed=seed + 20 + i)
    return parts + wrap(flat, lambda zz: np.full(np.shape(zz), Ro)) + wrap(out, lambda zz: np.full(np.shape(zz), Ro - 0.0003))




@piece("crown_filigree_garnet", **head())
def crown_filigree_garnet(seed=9540):
    """Gold open-filigree crown: six wire arches rise from a narrow band and meet under a plain round knob; an open
    S-scroll stands between each pair of arches, and a garnet sits on the front of the band. 118 mm tall."""
    t = 0.0024; Ro = RK + t; R = RK + t / 2; C = 2 * math.pi * R; n = 6
    z0, H = 0.011, 0.094
    parts = [band(GOLD, R, t, 0.012, axis="z", n_lo=36, n_hi=300, z=0.006, seed=seed, hammer=0.00008)]
    q = np.linspace(0, math.pi / 2, 80)
    for k in range(n):
        ph = math.radians(30 + 60 * k)
        r = R * np.cos(q) ** 0.62; z = z0 + H * np.sin(q) ** 0.95
        pts = np.stack([r * math.cos(ph), r * math.sin(ph), z], 1)
        parts.append(wire(GOLD, pts, 0.0023, segs=4, n_lo=10, n_hi=160, seed=seed + 2 + k, up=(-math.sin(ph), math.cos(ph), 0), hi_segs=10))
        for f in (0.3, 0.52, 0.72):
            i = int(f * 79)
            parts.append(bead(GOLD, 0.0036 - 0.0008 * f, tuple(pts[i]), seed + 20 + k))
    flat = []
    for k in range(n):
        cx = (k + 0.5) / n * C - C / 2 + C / 12 * 0   # between the arch feet
        cx = k / n * C - C / 2
        flat.append(scroll(GOLD, cx, z0 + 0.016, C / n - 0.012, 0.03, 0.0015, seed + 30 + k, flip=1 if k % 2 == 0 else -1, n_lo=26))
        flat.append(bead(GOLD, 0.0024, (cx, 0, z0 + 0.016), seed + 50 + k))
    parts += wrap(flat, lambda zz: np.full(np.shape(zz), R))
    knob = turned(GOLD, [(0.0, -0.004), (0.006, -0.003), (0.0045, 0.002), (0.0095, 0.007), (0.012, 0.014), (0.0095, 0.021), (0.0045, 0.0255), (0.0, 0.0265)], segs=12, seed=seed + 80, sharp=180.0)
    parts.append(knob.move(0, 0, z0 + H - 0.002))
    out = setting("garnet", "cabochon", 0.0095, (0, 0, 0.006), (0, -1, 0), xdir=(1, 0, 0), metal=GOLD, style="bezel", l=0.0095, seed=seed + 90)
    return parts + wrap(out, lambda zz: np.full(np.shape(zz), Ro - 0.0003))
