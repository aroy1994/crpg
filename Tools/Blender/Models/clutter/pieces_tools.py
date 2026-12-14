"""Sheet 3: hand tools, sacks, baskets and barrels, crates and cargo. Tools lie flat on the ground along Y; ground props
pivot at the centre of the footprint."""
from common import *


def G(**o):
    d = dict(size=512, cage=0.005, ray=0.02); d.update(o); return d


# ---- tools -----------------------------------------------------------------------------------------------------------

@piece("hammer", **G())
def hammer(seed=9800):
    """Claw-less hammer, 0.30 long: wooden handle, iron head with one flat face and one wedge."""
    L = 0.3
    parts = [shaft(L, 0.013, seed=seed, swell=0.15)]
    parts.append(strap(DIRON, [(-0.055, 0, L - 0.025), (0.0, 0, L - 0.025), (0.055, 0, L - 0.025)], 0.03, 0.03, n_lo=5, up=(0, 1, 0), sc=lambda u: np.stack([1 - 0.75 * smooth(u, 0.6, 1.0), 1 - 0.2 * smooth(u, 0.6, 1.0)], 1), seed=seed + 1, chamfer=0.004))
    return lay(parts, L, 0.015)


@piece("saw", **G())
def saw(seed=9801):
    """Hand saw, 0.60 long: tapering iron blade and a wooden grip. Teeth are in the texture relief only."""
    def disp(s, t, P, N, L, T):
        return 0.0
    parts = [strap(DIRON, [(0.01, 0, 0.11), (0.0, 0, 0.35), (-0.012, 0, 0.6)], 0.1, 0.0025, n_lo=4, up=(0, 1, 0), sc=lambda u: np.stack([1 - 0.6 * u, np.ones(len(u))], 1), seed=seed, chamfer=0.0008)]
    parts.append(bx(OAK, 0.11, 0.024, 0.13, ch=0.008, seed=seed + 1).move(0.012, 0, 0.0))
    return lay(parts, 0.6, 0.012)


@piece("shovel", **G())
def shovel(seed=9802):
    """Shovel, 1.1 long: pointed iron blade, wooden shaft and a T grip."""
    L = 1.1
    parts = [shaft(0.8, 0.017, seed=seed).move(0, 0, 0.29)]
    parts.append(strap(DIRON, [(0, 0.004, 0.0), (0, 0.0, 0.12), (0, 0.0, 0.26), (0, 0.006, 0.32)], 0.2, 0.004, n_lo=6, up=(0, 1, 0),
                       sc=lambda u: np.stack([0.06 + 0.94 * np.minimum(1, (u / 0.55)) ** 0.7 * (1 - 0.25 * smooth(u, 0.85, 1.0)), np.ones(len(u))], 1), seed=seed + 1, chamfer=0.001))
    parts.append(solid(DIRON, [(0.0, 0.0), (0.021, 0.0), (0.019, 0.1), (0.0, 0.1)], segs=7, seed=seed + 2).move(0, 0, 0.27))
    parts.append(solid(OAK, [(0.0, 0.0), (0.014, 0.0), (0.016, 0.06), (0.014, 0.12), (0.0, 0.12)], segs=6, seed=seed + 3).rot(90, "Y").move(-0.06, 0, L - 0.016))
    return lay(parts, L, 0.02)


@piece("pickaxe", **G())
def pickaxe(seed=9803):
    """Pickaxe, 0.90 long, with a curved double-pointed iron head."""
    L = 0.9
    parts = [shaft(L, 0.018, seed=seed, swell=0.1)]
    parts.append(wire(DIRON, [(-0.26, 0, L - 0.11), (-0.14, 0, L - 0.05), (0, 0, L - 0.03), (0.14, 0, L - 0.05), (0.26, 0, L - 0.11)], 0.019, segs=5, n_lo=9, n_hi=60, seed=seed + 1, taper=lambda t: 0.2 + 0.8 * np.sin(np.clip(t, 0, 1) * math.pi) ** 0.5, up=(0, 1, 0)))
    parts.append(bx(DIRON, 0.06, 0.05, 0.05, seed=seed + 2).move(0, 0, L - 0.055))
    return lay(parts, L, 0.025)


@piece("pitchfork", **G())
def pitchfork(seed=9804):
    """Three-tined pitchfork, 1.5 long."""
    L = 1.5
    parts = [shaft(1.15, 0.016, seed=seed), solid(DIRON, [(0.0, 0.0), (0.02, 0.0), (0.016, 0.1), (0.0, 0.1)], segs=6, seed=seed + 1).move(0, 0, 1.1)]
    parts.append(wire(DIRON, [(-0.085, 0, 1.24), (-0.05, 0, 1.2), (0, 0, 1.19), (0.05, 0, 1.2), (0.085, 0, 1.24)], 0.008, segs=4, n_lo=5, n_hi=30, seed=seed + 2, up=(0, 1, 0)))
    for i, x in enumerate((-0.085, 0.0, 0.085)):
        parts.append(wire(DIRON, [(x, 0, 1.19 if x == 0 else 1.24), (x, 0.012, 1.36), (x, 0.0, L)], 0.007, segs=4, n_lo=3, n_hi=30, seed=seed + 3 + i, taper=lambda t: 1 - 0.7 * t ** 2, up=(1, 0, 0)))
    return lay(parts, L, 0.02)


@piece("hoe", **G())
def hoe(seed=9805):
    """Hoe, 1.4 long, with a broad iron blade set square to the shaft."""
    L = 1.4
    parts = [shaft(L, 0.016, seed=seed), solid(DIRON, [(0.0, 0.0), (0.022, 0.0), (0.02, 0.06), (0.0, 0.06)], segs=6, seed=seed + 1).move(0, 0, L - 0.07)]
    parts.append(bx(DIRON, 0.17, 0.13, 0.006, ch=0.001, seed=seed + 2).move(0, 0.045, L - 0.04))
    return lay(parts, L, 0.022)


@piece("axe_felling", **G())
def axe_felling(seed=9806):
    """Felling axe, 0.75 long, with a flared iron head."""
    L = 0.75
    parts = [shaft(L, 0.017, seed=seed, swell=0.25)]
    parts.append(strap(DIRON, [(-0.035, 0, L - 0.07), (0.03, 0, L - 0.07), (0.1, 0, L - 0.075), (0.16, 0, L - 0.08)], 0.075, 0.04, n_lo=5, up=(0, 1, 0),
                       sc=lambda u: np.stack([0.85 + 1.1 * u ** 1.6, 1 - 0.93 * u ** 0.8], 1), seed=seed + 1, chamfer=0.003))
    return lay(parts, L, 0.02)


@piece("mallet", **G(size=256))
def mallet(seed=9807):
    """Wooden mallet, 0.30 long."""
    L = 0.3
    parts = [shaft(L, 0.014, seed=seed)]
    parts.append(solid(OAK, [(0.0, 0.0), (0.036, 0.0), (0.04, 0.006), (0.04, 0.114), (0.036, 0.12), (0.0, 0.12)], segs=8, seed=seed + 1).rot(90, "Y").move(-0.06, 0, L - 0.045))
    return lay(parts, L, 0.04)


@piece("chisel", **G(size=256))
def chisel(seed=9808):
    """Wood chisel, 0.24 long."""
    L = 0.24
    parts = [solid(OAK, [(0.0, 0.0), (0.012, 0.0), (0.015, 0.01), (0.014, 0.09), (0.01, 0.1), (0.0, 0.1)], segs=7, seed=seed)]
    parts.append(strap(DIRON, [(0, 0, 0.095), (0, 0, 0.17), (0, 0, L)], 0.012, 0.006, n_lo=3, up=(0, 1, 0), sc=lambda u: np.stack([0.8 + 0.9 * u, 1 - 0.8 * smooth(u, 0.75, 1.0)], 1), seed=seed + 1, chamfer=0.001))
    return lay(parts, L, 0.015)


@piece("plane_wood", **G())
def plane_wood(seed=9809):
    """Carpenter's plane, 0.25 long: iron sole, wooden grips, and a blade wedged at a slope."""
    parts = [bx(DIRON, 0.065, 0.25, 0.022, seed=seed), bx(DIRON, 0.065, 0.11, 0.03, ch=0.006, seed=seed + 1).move(0, 0.0, 0.02)]
    parts.append(blob(DARKW, (0.035, 0.05, 0.075), seed + 2, lumpy=0.0).move(0, -0.09, 0.02))
    parts.append(blob(DARKW, (0.035, 0.045, 0.055), seed + 3, lumpy=0.0).move(0, 0.095, 0.02))
    parts.append(bx(DIRON, 0.045, 0.006, 0.1, ch=0.001, seed=seed + 4).rot(-35, "X").move(0, 0.03, 0.02))
    return parts


# ---- sacks, baskets, barrels -----------------------------------------------------------------------------------------

@piece("sack_tied", **G(cage=0.02, ray=0.05))
def sack_tied(seed=9820):
    """Full burlap sack tied at the neck with cord, 0.55 tall."""
    def disp(a, l, P):
        th = np.arctan2(P[:, 1], P[:, 0])
        return 0.012 * fbm(P / 0.12 + seed, seed, 3) + 0.006 * np.sin(th * 9 + P[:, 2] * 20) * smooth(P[:, 2], 0.36, 0.44)
    body = solid("burlap", [(0.0, 0.0), (0.14, 0.0), (0.19, 0.03), (0.2, 0.14), (0.17, 0.3), (0.09, 0.42), (0.045, 0.45), (0.05, 0.48), (0.085, 0.54), (0.06, 0.55), (0.0, 0.52)], segs=12, seed=seed, rough=0.003, sy=0.85, disp=disp)
    return [body, hoop("cord", 0.047, 0.44, 0.02, t=0.006, segs=8, seed=seed + 1)]


@piece("sack_slumped", **G(cage=0.02, ray=0.05))
def sack_slumped(seed=9821):
    """Half-empty sack lying slumped with its mouth rolled open, 0.5 long."""
    body = blob("burlap", (0.5, 0.36, 0.24), seed, lumpy=0.03, tone=lambda P: 0.4 + 0.3 * fbm(P / 0.1, seed, 2))
    mouth = vessel("burlap", [(0.07, 0.0), (0.1, 0.03), (0.105, 0.07), (0.095, 0.085)], wall=0.012, floor=0.02, segs=10, seed=seed + 1, rough=0.004)
    a = np.tile([0.5, 0.0, 0.0], (len(mouth.hv), 1)); rr = np.hypot(mouth.hv[:, 0], mouth.hv[:, 1]); a[:, 0] = 0.12 + 0.4 * smooth(rr, 0.06, 0.1); mouth.aux = a
    mouth.rot(62, "Y")
    return [body, mouth.move(0.17, 0, 0.1)]


@piece("basket_open", **G(cage=0.008))
def basket_open(seed=9822):
    """Open wicker basket, 0.40 across."""
    return [vessel("wicker", [(0.13, 0.0), (0.15, 0.01), (0.185, 0.12), (0.198, 0.22), (0.205, 0.235), (0.2, 0.25)], wall=0.014, floor=0.015, segs=14, seed=seed, rough=0.0, disp=weave(0.02, 16, 0.004))]


@piece("basket_lidded", **G(cage=0.008))
def basket_lidded(seed=9823):
    """Lidded wicker basket with a knob, 0.36 across."""
    return [solid("wicker", [(0.0, 0.0), (0.12, 0.0), (0.15, 0.02), (0.18, 0.12), (0.172, 0.2), (0.165, 0.215), (0.178, 0.222), (0.178, 0.235), (0.14, 0.27), (0.06, 0.295), (0.022, 0.3), (0.02, 0.31), (0.032, 0.322), (0.026, 0.335), (0.0, 0.338)],
                  segs=14, seed=seed, rough=0.0, disp=weave(0.02, 16, 0.004))]




@piece("barrel", **G())
def barrel(seed=9824):
    """Oak barrel, 0.55 tall and 0.40 across, with four plain flat iron hoops."""
    prof = [(0.0, 0.012), (0.15, 0.012), (0.152, 0.0), (0.165, 0.0), (0.188, 0.14), (0.2, 0.275), (0.188, 0.41), (0.165, 0.55), (0.152, 0.55), (0.15, 0.538), (0.0, 0.538)]
    parts = [solid(OAK, prof, segs=14, seed=seed, rough=0.001, disp=staves(14))]
    for i, (z, r) in enumerate(((0.035, 0.172), (0.15, 0.191), (0.38, 0.192), (0.495, 0.173))):
        parts.append(hoop(IRON, r, z, 0.03, t=0.004, segs=14, seed=seed + 1 + i))
    return parts


@piece("bucket", **G())
def bucket(seed=9825):
    """Wooden bucket, 0.30 tall, two iron hoops, with a rope handle fallen to one side."""
    parts = [vessel(OAK, [(0.11, 0.0), (0.115, 0.004), (0.145, 0.29), (0.145, 0.3)], wall=0.014, floor=0.02, segs=14, seed=seed, rough=0.001, disp=staves(12, 0.002, 0.003))]
    parts += [hoop(IRON, 0.121, 0.04, 0.025, segs=14, seed=seed + 1), hoop(IRON, 0.14, 0.22, 0.025, segs=14, seed=seed + 2)]
    parts.append(wire("cord", arc((-0.145, 0, 0.28), (0.145, 0, 0.28), (0, -0.2, -0.04), 15), 0.007, segs=4, n_lo=9, n_hi=60, seed=seed + 3, up=(0, 0, 1)))
    return parts


@piece("jar_clay_tall", **G())
def jar_clay_tall(seed=9826):
    """Tall two-handled clay jar, 0.40 tall."""
    parts = [vessel(CLAY, [(0.06, 0.0), (0.075, 0.01), (0.125, 0.1), (0.14, 0.2), (0.115, 0.29), (0.07, 0.335), (0.062, 0.36), (0.08, 0.392), (0.083, 0.4)], wall=0.01, segs=14, seed=seed)]
    for s in (-1, 1):
        parts.append(strap(CLAY, arc((s * 0.066, 0, 0.365), (s * 0.125, 0, 0.25), (s * 0.055, 0, 0.03), 12), 0.03, 0.016, n_lo=7, up=(0, 1, 0), seed=seed + 2 + s))
    return parts


@piece("waterskin", **G())
def waterskin(seed=9827):
    """Leather water skin, 0.35 long, with a tied neck."""
    parts = [blob("leather", (0.3, 0.2, 0.12), seed, lumpy=0.02, tone=lambda P: 0.4 + 0.35 * fbm(P / 0.06, seed, 2))]
    parts.append(solid("leather", [(0.0, 0.0), (0.03, 0.0), (0.02, 0.04), (0.024, 0.06), (0.018, 0.07), (0.0, 0.07)], segs=7, seed=seed + 1).rot(90, "Y").rot(20, "Z").move(0.12, 0.03, 0.06))
    parts.append(hoop("cord", 0.022, 0.0, 0.01, t=0.004, segs=6, seed=seed + 2).rot(90, "Y").rot(20, "Z").move(0.16, 0.045, 0.06))
    return parts


@piece("backpack", **G())
def backpack(seed=9828):
    """Leather pack, 0.50 tall, with a flap, two strap closures, a side pocket and shoulder straps."""
    parts = [bx("leather", 0.36, 0.2, 0.46, ch=0.05, seed=seed)]
    parts.append(bx("leather", 0.37, 0.21, 0.035, ch=0.015, seed=seed + 1).move(0, 0, 0.44))
    parts.append(bx("leather", 0.37, 0.02, 0.2, ch=0.008, seed=seed + 2).move(0, -0.102, 0.26))
    for i, x in enumerate((-0.09, 0.09)):
        parts.append(bx("leather_tan", 0.03, 0.008, 0.2, seed=seed + 3 + i).move(x, -0.114, 0.14))
        parts.append(bx(BRASS, 0.042, 0.008, 0.03, seed=seed + 5 + i).move(x, -0.118, 0.22))
    parts.append(bx("leather", 0.2, 0.05, 0.13, ch=0.015, seed=seed + 7).move(0, -0.115, 0.02))
    for i, x in enumerate((-0.11, 0.11)):
        parts.append(strap("leather_tan", arc((x, 0.1, 0.42), (x, 0.1, 0.06), (0, 0.07, 0), 11), 0.035, 0.006, n_lo=7, up=(1, 0, 0), seed=seed + 8 + i))
    return parts


# ---- crates and cargo ------------------------------------------------------------------------------------------------

def crate(w, d, h, seed, mat=None, lid=True, bat=0.045):
    """A plank crate: a box with corner posts, top and bottom rails on each side, and lid battens."""
    mat = mat or OAK; t = 0.012
    parts = [bx(mat, w - 2 * t, d - 2 * t, h - t if lid else h * 0.2, ch=0.004, seed=seed)]
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        parts.append(bx(mat, bat, bat, h, ch=0.004, seed=seed + 1 + i).move(sx * (w - bat) / 2, sy * (d - bat) / 2, 0))
    for i, z in enumerate((0.0, h - bat)):
        for s in (-1, 1):
            parts.append(bx(mat, w - 2 * bat + 0.004, t * 1.6, bat, ch=0.003, seed=seed + 6 + i + s).move(0, s * (d - t * 1.6) / 2, z))
            parts.append(bx(mat, t * 1.6, d - 2 * bat + 0.004, bat, ch=0.003, seed=seed + 10 + i + s).move(s * (w - t * 1.6) / 2, 0, z))
    if lid:
        for i, x in enumerate((-w * 0.3, 0.0, w * 0.3)):
            parts.append(bx(mat, bat * 1.3, d - 0.01, t, ch=0.003, seed=seed + 14 + i).move(x, 0, h - t * 0.4))
    return parts


@piece("crate_small", **G())
def crate_small(seed=9840):
    """Small plank crate, 0.35 cube."""
    return crate(0.35, 0.35, 0.35, seed)


@piece("crate_large", **G(size=1024))
def crate_large(seed=9841):
    """Large plank crate, 0.60 x 0.45 x 0.40."""
    return crate(0.6, 0.45, 0.4, seed, bat=0.055)


@piece("crate_open", **G())
def crate_open(seed=9842):
    """Open empty crate, 0.45 x 0.35 x 0.28, with its lid leaning against the back."""
    w, d, h, t = 0.45, 0.35, 0.28, 0.016
    parts = [bx(OAK, w, d, t, seed=seed)]
    for s in (-1, 1):
        parts.append(bx(OAK, w, t, h, seed=seed + 2 + s).move(0, s * (d - t) / 2, 0))
        parts.append(bx(OAK, t, d - 2 * t + 0.002, h, seed=seed + 5 + s).move(s * (w - t) / 2, 0, 0))
    parts.append(bx(OAK, w, d, t, seed=seed + 8).rot(-72, "X").move(0, d / 2 + 0.065, 0.165))
    return parts


@piece("chest_wood", **G(size=1024))
def chest_wood(seed=9843):
    """Iron-bound wooden chest with a rounded lid, 0.70 x 0.40 x 0.40, and a plain lock plate."""
    w, d, hb, hl = 0.7, 0.4, 0.25, 0.15
    xs = lambda n, x0, x1: np.stack([np.linspace(x0, x1, n), np.zeros(n), np.zeros(n)], 1)
    parts = [bx(OAK, w, d, hb, ch=0.006, seed=seed)]
    parts.append(sweep(OAK, xs(2, -w / 2, w / 2), dprof(d, hl, 8), xs(40, -w / 2, w / 2), dprof(d, hl, 40), up=(0, 0, 1), caps=True, seed=seed + 1).move(0, 0, hb))
    for i, x in enumerate((-w / 2 + 0.03, 0.0, w / 2 - 0.03)):
        parts.append(sweep(IRON, xs(2, x - 0.025, x + 0.025), dprof(d + 0.012, hl + 0.006, 8), xs(6, x - 0.025, x + 0.025), dprof(d + 0.012, hl + 0.006, 40), up=(0, 0, 1), caps=True, seed=seed + 2 + i).move(0, 0, hb))
        parts.append(bx(IRON, 0.05, d + 0.012, hb, ch=0.002, seed=seed + 6 + i).move(x, 0, 0))
    parts.append(bx(IRON, w + 0.008, d + 0.008, 0.03, ch=0.002, seed=seed + 10).move(0, 0, hb - 0.03))
    parts.append(bx(DIRON, 0.07, 0.012, 0.09, seed=seed + 11).move(0, -d / 2 - 0.008, hb - 0.08))
    return parts


@piece("strongbox_iron", **G())
def strongbox_iron(seed=9844):
    """Iron strongbox, 0.50 x 0.35 x 0.30, with flat straps and a plain hasp."""
    w, d, h = 0.5, 0.35, 0.3
    parts = [bx(DIRON, w, d, h, ch=0.006, seed=seed)]
    for i, x in enumerate((-0.15, 0.15)):
        parts.append(bx(IRON, 0.04, d + 0.012, h + 0.006, ch=0.002, seed=seed + 1 + i).move(x, 0, 0))
    parts.append(bx(IRON, w + 0.012, d + 0.012, 0.03, ch=0.002, seed=seed + 4).move(0, 0, h * 0.68))
    parts.append(bx(IRON, 0.06, 0.014, 0.09, seed=seed + 5).move(0, -d / 2 - 0.01, h * 0.5))
    return parts


@piece("rope_coil", **G())
def rope_coil(seed=9845):
    """Coil of rope, 0.35 across, with a loose tail."""
    a = np.linspace(0, 2 * math.pi * 5, 160)
    r = 0.15 - 0.012 * np.sin(a / 2.5)
    pts = np.stack([r * np.cos(a), r * np.sin(a), 0.016 + a / (2 * math.pi) * 0.024], 1)
    tail = np.array([[0.15, 0.0, 0.014], [0.2, -0.06, 0.012], [0.19, -0.14, 0.012], [0.24, -0.2, 0.012]])
    return [wire("cord", pts, 0.015, segs=5, n_lo=70, n_hi=500, seed=seed, up=(0, 0, 1)), wire("cord", tail, 0.015, segs=5, n_lo=6, n_hi=40, seed=seed + 1, up=(0, 0, 1))]


@piece("hay_bale", **G(cage=0.012))
def hay_bale(seed=9846):
    """Hay bale, 0.80 x 0.45 x 0.35, bound with two cords."""
    parts = [obox("straw", 0.8, 0.45, 0.35, chamfer=0.04, seed=seed, res=0.012, facet=0.006, chip=0.01)]
    for i, x in enumerate((-0.2, 0.2)):
        parts.append(bx("cord", 0.014, 0.462, 0.362, ch=0.004, seed=seed + 1 + i).move(x, 0, -0.004))
    return parts


@piece("bedroll", **G())
def bedroll(seed=9847):
    """Rolled blanket, 0.55 long, held by two leather straps. Lies along X."""
    def spiral(a, l, P):
        return 0.0
    body = solid("blanket", [(0.0, 0.0), (0.08, 0.0), (0.1, 0.015), (0.1, 0.535), (0.08, 0.55), (0.0, 0.55)], segs=10, seed=seed, rough=0.0015)
    parts = [body] + [hoop("leather", 0.1, z, 0.035, t=0.004, segs=10, seed=seed + 1 + i) for i, z in enumerate((0.12, 0.4))]
    return [p.rot(90, "Y").move(-0.275, 0, 0.1) for p in parts]
