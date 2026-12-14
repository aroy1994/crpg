"""Sheets 3 and 5: bows, crossbows, arrows, the bolt and quivers."""
from common import *

C8 = mk.circle_profile(0.5, 8); C8H = mk.circle_profile(0.5, 40)


def bow(L, depth, r, seed):
    """Pivot at the grip. The bow stands along Y; the limbs curve back toward -X, where the string runs."""
    n = 13
    u = np.linspace(-1, 1, n)
    ys = u * L / 2
    xs = -depth * np.abs(u) ** 1.8
    rad = 2 * r * np.interp(np.abs(u), [0, 0.15, 1.0], [1.0, 1.05, 0.45])
    parts = [swept("yew", ys, xs, rad * 0.85, rad * 1.15, C8, seed, sharp=80.0, prof_hi=C8H)]
    parts.append(grip("leather", "bands", -0.065, 0.065, r * 1.12, seed + 1, swell=1.04))
    for k, sg in enumerate((-1, 1)):
        yt = sg * (L / 2 - 0.02)
        parts.append(band("haft_dark", yt, r * 0.5, 0.022, seed + 2 + k, lip=0.002, segs=6).move(-depth * 0.97, 0, 0))
    parts.append(rod_between("string", (-depth * 0.96, -L / 2 + 0.02, 0), (-depth * 0.96, L / 2 - 0.02, 0), 0.0016, segs=4, seed=seed + 5, rough=0.0002))
    return parts


@piece("bow_short")
def bow_short():
    """Short bow, 1.10 m."""
    return bow(1.10, 0.15, 0.0125, 1400)


@piece("bow_long", size=2048)
def bow_long():
    """Long bow, 1.80 m."""
    return bow(1.80, 0.2, 0.015, 1420)


RAVEN = [  # three convex pieces in (along the stock, up), in metres; the bird faces the bow
    [(-0.022, -0.004), (-0.006, -0.012), (0.014, -0.010), (0.024, 0.002), (0.012, 0.011), (-0.008, 0.009)],
    [(0.014, 0.004), (0.026, 0.003), (0.034, 0.009), (0.047, 0.010), (0.033, 0.017), (0.022, 0.018), (0.014, 0.012)],
    [(-0.050, -0.012), (-0.018, -0.008), (-0.010, 0.006), (-0.046, -0.004)],
]


def crossbow(L, half, seed, wood="haft", prod="yew", heavy=False, blackwood=False):
    """Pivot at the fore-grip under the lock. It shoots along +Y; the bow lies along X and the top faces +Z."""
    w, h = (0.044, 0.056) if heavy else (0.038, 0.048)
    zc = h / 2 + 0.004
    y0, y1 = -L * 0.56, L * 0.40
    kw = dict(stations=4, wander=0, facet=0.001, chip=0.002, res=0.004)
    parts = [beam_between(wood, (0, y0, zc - 0.006), (0, -0.03, zc), w * 0.82, h * 0.8, seed=seed, chamfer=0.008, **kw),
             beam_between(wood, (0, -0.05, zc), (0, y1, zc), w, h, seed=seed + 1, chamfer=0.007, **kw)]
    yp = y1 - 0.03
    pw, pt = (0.034, 0.011) if heavy else (0.03, 0.015)
    for k, sg in enumerate((-1, 1)):
        parts.append(beam_between(prod, (0, yp, zc), (sg * half, yp - half * 0.3, zc), pw, pt, up=(0, 1, 0), seed=seed + 2 + k, chamfer=0.003,
                                  stations=7, wander=0, facet=0.0008, chip=0.001, res=0.003, taper=0.45, bow=half * 0.09))
    parts.append(rod_between("string", (-half * 0.98, yp - half * 0.3, zc), (half * 0.98, yp - half * 0.3, zc), 0.0022, segs=4, seed=seed + 5, rough=0.0002))
    parts.append(block("iron" if heavy else "cord", w + 0.012, 0.04, h + 0.012, (0, yp, zc), seed + 6, chamfer=0.004))
    # the stirrup: a squared loop of three bars
    sx, sy = 0.036, 0.075
    for k, (a, b) in enumerate((((-sx, y1 - 0.005), (-sx, y1 + sy)), ((-sx, y1 + sy), (sx, y1 + sy)), ((sx, y1 + sy), (sx, y1 - 0.005)))):
        parts.append(rod_between("iron", (a[0], a[1], zc), (b[0], b[1], zc), 0.0045, segs=5, seed=seed + 7 + k, rough=0.0004))
    parts.append(block("iron", 0.022, 0.024, 0.016, (0, 0.0, zc + h / 2 + 0.004), seed + 10))                 # the nut
    parts.append(beam_between("iron", (0, 0.0, zc - h / 2 - 0.004), (0, -L * 0.3, zc - h / 2 - 0.022), 0.009, 0.006, seed=seed + 11, chamfer=0.002, stations=3, wander=0, facet=0.0006, chip=0.001, res=0.003))
    if heavy:
        parts.append(block("iron", w + 0.006, 0.11, h * 0.5, (0, 0.0, zc), seed + 12))
    if blackwood:
        for k, sg in enumerate((-1, 1)):
            x = sg * (w * 0.82 / 2 + 0.0012)
            yc, zr = y0 * 0.62, zc - 0.004
            for j, poly in enumerate(RAVEN):
                pts = [(x + sg * j * 0.0002, yc + a, zr + b) for a, b in poly]
                parts.append(flat("silver", pts if sg > 0 else pts[::-1], seed + 20 + j))
            # the thin red border: lines along the stock's edges, baked into its texture
            for j, dz in enumerate((-1, 1)):
                parts.append(beam_between("red", (x, y0 + 0.02, zr + dz * h * 0.3), (x, -0.05, zr + dz * h * 0.33), 0.0035, 0.003, up=(1, 0, 0), seed=seed + 30 + j + k * 2,
                                          chamfer=0.0008, stations=2, wander=0, facet=0.0002, chip=0.0002, res=0.002))
    return parts


@piece("crossbow_light", size=2048)
def crossbow_light():
    """Light crossbow, 0.65 m, wooden bow."""
    return crossbow(0.65, 0.3, 1500)


@piece("crossbow_heavy", size=2048)
def crossbow_heavy():
    """Heavy crossbow, 0.85 m, steel bow and an iron-plated lock."""
    return crossbow(0.85, 0.4, 1540, prod="iron", heavy=True)


@piece("crossbow_blackwood", size=2048, views=("34", "top", "xside", "scale"))
def crossbow_blackwood():
    """Blackwood Company crossbow: matte black, a thin red border, and a flat raised silver raven on each side of the butt."""
    return crossbow(0.85, 0.4, 1580, wood="black", prod="iron", heavy=True, blackwood=True)


# ----------------------------------------------------------------------------------------------------------------------
def fletching(y0, y1, r, h, n, seed, mat="fletch", single=False):
    out = []
    for k in range(n):
        a = 2 * math.pi * k / n + 0.5
        c, s = math.cos(a), math.sin(a)
        pts = [(c * r, y0, s * r), (c * (r + h), y0 + 0.006, s * (r + h)), (c * (r + h), y1 - (y1 - y0) * 0.3, s * (r + h)), (c * r, y1, s * r)]
        out += two_sided(mat, pts, seed + k, udir=(0, 1, 0))
    return out


def shaft(L, r, seed, y0=0.0, segs=5):
    return rod_between("haft", (0, y0, 0), (0, y0 + L, 0), r, segs=segs, seed=seed, rough=0.0002, res=0.003)


def arrow(head, seed, L=0.75):
    """Pivot at the nock; the point is toward +Y."""
    r = 0.004
    parts = fletching(0.02, 0.12, r, 0.012, 3, seed)
    if head == "broadhead":
        parts.append(shaft(L - 0.04, r, seed + 5))
        parts.append(blade("common", L - 0.062, 0.062, 0.026, 0.005, seed + 6, n=6, shape="barbed"))
    elif head == "bodkin":
        parts.append(shaft(L - 0.05, r, seed + 5))
        parts.append(along_y(lathe("iron", [(r * 1.15, 0.0), (r * 1.5, 0.012), (0.0006, 0.06)], segs=4, res=0.002, seed=seed + 6, rough=0.0002, sharp=30.0), L - 0.06))
    else:
        parts.append(shaft(L - 0.03, r, seed + 5))
        parts.append(along_y(lathe("haft_dark", [(r * 1.1, 0.0), (r * 2.6, 0.012), (r * 2.7, 0.03), (r * 1.6, 0.04), (0.0, 0.042)], segs=6, res=0.002, seed=seed + 6, rough=0.0003), L - 0.042))
    return parts


@piece("arrow_broadhead", size=512, cage=0.006, ray=0.02, lods=())
def arrow_broadhead():
    """Arrow, 0.75 m, barbed hunting head."""
    return arrow("broadhead", 1600)


@piece("arrow_bodkin", size=512, cage=0.006, ray=0.02, lods=())
def arrow_bodkin():
    """Arrow, 0.75 m, square armour-piercing point."""
    return arrow("bodkin", 1620)


@piece("arrow_blunt", size=512, cage=0.006, ray=0.02, lods=())
def arrow_blunt():
    """Arrow, 0.75 m, wooden blunt."""
    return arrow("blunt", 1640)


@piece("bolt", size=512, cage=0.006, ray=0.02, lods=())
def bolt(seed=1660):
    """Crossbow bolt, 0.40 m: thicker shaft, two leather vanes, short square head."""
    r = 0.0055
    parts = fletching(0.015, 0.1, r, 0.011, 2, seed, mat="leather")
    parts.append(shaft(0.36, r, seed + 5))
    parts.append(along_y(lathe("iron", [(r * 1.1, 0.0), (r * 1.6, 0.012), (0.0008, 0.05)], segs=4, res=0.002, seed=seed + 6, rough=0.0002, sharp=30.0), 0.35))
    return parts


def quiver(count, seed):
    """Pivot at the bottom centre; it stands along +Z with its mouth up."""
    H = 0.55
    def stitch(aa, ll, P):
        d = fbm(P / 0.015 + seed, seed, 3) * 0.0008
        seam = (1 - smooth(np.abs(P[:, 0] + 0.0), 0.001, 0.003)) * (P[:, 1] < 0)
        return d - 0.0008 * seam
    body = [(0.0, 0.0), (0.04, 0.0), (0.046, 0.012), (0.05, 0.2), (0.058, H - 0.02), (0.06, H), (0.052, H), (0.05, H - 0.05), (0.0, H - 0.05)]
    parts = [lathe("leather", body, segs=10, res=0.004, seed=seed, disp=stitch)]
    for k, z in enumerate((0.03, H - 0.035)):
        rr = 0.047 if k == 0 else 0.0585
        parts.append(lathe("leather_dark", [(rr - 0.002, -0.014), (rr + 0.003, -0.014), (rr + 0.0035, 0.014), (rr - 0.002, 0.014)], segs=10, res=0.003, seed=seed + 1 + k, rough=0.0004).move(0, 0, z))
    # the shoulder strap's two tabs and a short run of strap between them
    parts.append(beam_between("leather_dark", (0, -0.056, 0.1), (0, -0.064, H - 0.08), 0.03, 0.005, up=(0, 1, 0), seed=seed + 5, chamfer=0.0015, stations=5, wander=0, facet=0.0005, chip=0.0005, res=0.003, bow=-0.012))
    r = rng(seed)
    for k in range(count):
        ring, per = (0, 6) if k < 6 else ((1, 6) if k < 12 else (2, 12))
        a = 2 * math.pi * (k % per) / per + ring * 0.5
        rad = (0.018, 0.034, 0.042)[ring] if count > 6 else 0.026
        x, y = math.cos(a) * rad, math.sin(a) * rad
        top = H + 0.17 + r.uniform(-0.02, 0.02)
        lean = (x * 0.25 + r.uniform(-0.004, 0.004), y * 0.25 + r.uniform(-0.004, 0.004))
        # each arrow is built along local X, then stood up with a slight outward lean
        ar = [rod_between("haft", (0, 0, 0), (0.3, 0, 0), 0.004, segs=3, seed=seed + 10 + k, rough=0.0002, res=0.004)]
        for j in range(3):
            aa = 2 * math.pi * j / 3 + k
            c, s = math.cos(aa), math.sin(aa)
            pts = [(0.19, c * 0.004, s * 0.004), (0.2, c * 0.015, s * 0.015), (0.265, c * 0.015, s * 0.015), (0.285, c * 0.004, s * 0.004)]
            ar += two_sided("fletch", pts, seed + 40 + k * 3 + j, udir=(1, 0, 0))
        for p in ar:
            p.place((x, y, top - 0.3), (lean[0] * 0.25, lean[1] * 0.25, 0.3), (0, 1, 0.01))
        parts += ar
    return parts


for _n in (0, 6, 12, 24):
    piece("quiver_%s" % ("empty" if _n == 0 else _n))(lambda _n=_n: quiver(_n, 1700 + _n))
