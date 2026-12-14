"""Sheet 6: smithy large props, smithing tools and stock, finished smith goods. Everything is cold: coals are black,
no fire, no glow, no emissive. No maker's marks."""
from common import *
from pieces_alchemy import P_, A, F

BRICK = lambda seed: coursed(seed, ch=(0.07, 0.08), lw=(0.2, 0.25), joint=0.008, depth=0.005, bulge=0.002, rough=0.003, warp=0.006)


def H(**o):
    d = dict(size=512, cage=0.003, ray=0.012); d.update(o); return d


def coals(n, R, z, seed, size=0.07, layers=2):
    r = rng(seed); out = []
    for i in range(n):
        lay_ = int(i * layers / n); a = r.uniform(0, 2 * math.pi); rad = R * (1 - 0.45 * lay_) * math.sqrt(r.uniform(0.02, 1))
        s = size * r.uniform(0.7, 1.15)
        out.append(blob("coal", (s, s * 0.9, s * 0.75), seed + i, segs=5, lat=3, lumpy=0.05, tone=lambda P: 0.5 + 0.4 * fbm(P / 0.02, seed, 2)).rot(r.uniform(0, 360), "Z").move(rad * math.cos(a), rad * math.sin(a), z + lay_ * size * 0.55))
    return out


def rod(mat, p0, p1, r, seed, segs=6, taper=None, up=(0, 0, 1)):
    return wire(mat, [p0, tuple((np.array(p0) + np.array(p1)) / 2), p1], r, segs=segs, n_lo=2, n_hi=24, seed=seed, taper=taper, up=up)


def horseshoe(seed, R=0.055, z=0.0):
    a = np.linspace(math.radians(-60), math.radians(240), 13)
    pts = [(R * math.cos(t) * (0.9 if abs(t - math.pi / 2) > 2 else 1.0), R * 1.15 * math.sin(t), z + 0.004) for t in a]
    return strap(DIRON, pts, 0.022, 0.008, n_lo=13, up=(0, 0, 1), seed=seed, chamfer=0.002)


# ---- large props -----------------------------------------------------------------------------------------------------

@piece("anvil_on_stump", **F())
def anvil_on_stump(seed=10100):
    """Anvil, 0.85 long and 0.30 tall, on a 0.45 oak stump bound with an iron hoop. Horn points +X."""
    z = 0.45
    parts = [solid(OAK, [(0.0, 0.0), (0.27, 0.0), (0.28, 0.02), (0.27, 0.43), (0.25, 0.45), (0.0, 0.45)], segs=14, seed=seed, rough=0.002, disp=staves(11, 0.004, 0.004)),
             hoop(IRON, 0.282, 0.24, 0.045, t=0.005, segs=14, seed=seed + 1)]
    parts += [obox(IRON, 0.42, 0.26, 0.07, chamfer=0.012, seed=seed + 2).move(0, 0, z), obox(IRON, 0.24, 0.17, 0.13, chamfer=0.012, seed=seed + 3).move(0, 0, z + 0.06),
              obox(IRON, 0.5, 0.2, 0.12, chamfer=0.008, seed=seed + 4).move(-0.04, 0, z + 0.18)]
    parts.append(wire(IRON, [(0.18, 0, z + 0.235), (0.34, 0, z + 0.25), (0.5, 0, z + 0.275)], 0.058, segs=8, n_lo=4, n_hi=30, seed=seed + 5, taper=lambda t: 1 - 0.85 * t, up=(0, 1, 0)))
    return parts


@piece("bellows", **F())
def bellows(seed=10101):
    """Forge bellows, 0.70 long, on a timber stand, nozzle down toward +X. No pull rope."""
    tear = lambda u: np.sin(math.pi * (0.2 + 0.75 * np.clip(u, 0, 1))) ** 0.7
    path = lambda z: [(-0.35 + 0.7 * k / 6, 0, z) for k in range(7)]
    body = [strap("leather", path(0.0), 0.4, 0.16, n_lo=7, up=(0, 0, 1), seed=seed, chamfer=0.02, sc=lambda u: np.stack([tear(u) * 0.93, 1.0 - 0.45 * u], 1), disp=lambda s, t, P, *_: 0.006 * np.sin(P[:, 2] * 180)),
            strap(DARKW, path(0.09), 0.42, 0.025, n_lo=7, up=(0, 0, 1), seed=seed + 1, chamfer=0.006, sc=lambda u: np.stack([tear(u), np.ones(len(u))], 1)),
            strap(DARKW, path(-0.09), 0.42, 0.025, n_lo=7, up=(0, 0, 1), seed=seed + 2, chamfer=0.006, sc=lambda u: np.stack([tear(u), np.ones(len(u))], 1)),
            rod(DIRON, (0.33, 0, 0), (0.47, 0, 0), 0.028, seed + 3, taper=lambda t: 1 - 0.4 * t, up=(0, 1, 0))]
    parts = [p.rot(14, "Y").move(0, 0, 0.66) for p in body]
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        parts.append(P_(OAK, 0.06, 0.06, 0.5 if sx > 0 else 0.62, seed + 5 + i).move(sx * 0.2, sy * 0.2, 0))
    for s in (-1, 1):
        parts.append(P_(OAK, 0.46, 0.04, 0.05, seed + 10 + s).move(0, s * 0.2, 0.12))
        parts.append(P_(OAK, 0.04, 0.4, 0.05, seed + 13 + s).move(s * 0.2, 0, 0.44 if s > 0 else 0.56))
    return parts


@piece("forge_hearth", **F(size=2048, cage=0.012, ray=0.05))
def forge_hearth(seed=10102):
    """Brick forge hearth, 1.3 x 1.0 x 1.9, with a stone hood and a bed of cold black coals. Opening faces -Y."""
    parts = []
    parts += box("brick", (-0.65, -0.5, 0), (0.65, 0.5, 0.75), BRICK(seed), faces="-x+x-y+y+z", res=0.008)
    parts += box("brick", (-0.65, 0.3, 0.75), (0.65, 0.5, 1.2), BRICK(seed + 1), faces="-x+x-y+y", res=0.008)
    for s in (-1, 1):
        parts += box("brick", (min(s * 0.65, s * 0.43), -0.42, 0.75), (max(s * 0.65, s * 0.43), 0.3, 1.2), BRICK(seed + 3 + s), faces="-x+x-y", res=0.008)
    hood = lambda u: np.where(u < 0.16, 1.0, np.where(u < 0.8, 1.0 - 0.62 * (u - 0.16) / 0.64, 0.38))
    parts.append(strap("stone", [(0, 0, 1.2), (0, 0, 1.312), (0, 0, 1.76), (0, 0, 1.9)], 1.36, 1.06, n_lo=4, n_hi=60, up=(0, 1, 0), seed=seed + 6, chamfer=0.012, sc=lambda u: np.stack([hood(u), hood(u)], 1)))
    parts += [c.move(0, -0.08, 0) for c in coals(16, 0.3, 0.765, seed + 8, size=0.09)]
    return parts


@piece("quench_trough", **F())
def quench_trough(seed=10103):
    """Plank quench trough, 1.0 x 0.4 x 0.5, on four short feet, holding still dark water."""
    parts = [P_(OAK, 0.96, 0.36, 0.04, seed).move(0, 0, 0.1)]
    for s in (-1, 1):
        parts.append(P_(OAK, 1.0, 0.04, 0.4, seed + 2 + s).move(0, s * 0.18, 0.1))
        parts.append(P_(OAK, 0.04, 0.4, 0.4, seed + 5 + s).move(s * 0.48, 0, 0.1))
        for t in (-1, 1):
            parts.append(P_(DARKW, 0.08, 0.08, 0.1, seed + 9 + s + 3 * t).move(s * 0.4, t * 0.13, 0))
    parts.append(obox("water", 0.93, 0.33, 0.02, chamfer=0.002, seed=seed + 20).move(0, 0, 0.4))
    return parts


@piece("grindstone", **F())
def grindstone(seed=10104):
    """Grindstone, 0.70 tall: a stone wheel on an iron axle in a timber frame, with a hand crank."""
    parts = [solid("stone", [(0.0, -0.04), (0.2, -0.04), (0.215, -0.03), (0.215, 0.03), (0.2, 0.04), (0.0, 0.04)], segs=16, seed=seed, rough=0.002).rot(90, "X").move(0, 0, 0.48)]
    parts.append(rod(DIRON, (0, -0.2, 0.48), (0, 0.17, 0.48), 0.012, seed + 1, up=(0, 0, 1)))
    parts.append(wire(DIRON, [(0, -0.2, 0.48), (0, -0.2, 0.4), (0, -0.2, 0.36), (0, -0.27, 0.36)], 0.009, segs=5, n_lo=4, n_hi=20, seed=seed + 2, up=(1, 0, 0)))
    for i, sy in enumerate((-1, 1)):
        for sx in (-1, 1):
            parts.append(rod(OAK, (sx * 0.24, sy * 0.13, 0.0), (sx * 0.04, sy * 0.13, 0.5), 0.028, seed + 4 + i + 2 * sx, segs=4))
        parts.append(P_(OAK, 0.4, 0.04, 0.045, seed + 9 + i).move(0, sy * 0.13, 0.16))
    for sx in (-1, 1):
        parts.append(P_(OAK, 0.04, 0.3, 0.045, seed + 12 + sx).move(sx * 0.18, 0, 0.12))
    return parts


@piece("work_bench_vise", **F())
def work_bench_vise(seed=10105):
    """Smith's work bench, 1.4 x 0.6 x 0.9, with an iron vise on the front right."""
    parts = [P_(OAK, 1.4, 0.6, 0.09, seed).move(0, 0, 0.81)]
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        parts.append(P_(OAK, 0.1, 0.1, 0.81, seed + 1 + i).move(sx * 0.6, sy * 0.22, 0))
    for s in (-1, 1):
        parts.append(P_(OAK, 1.12, 0.04, 0.08, seed + 7 + s).move(0, s * 0.22, 0.2))
        parts.append(P_(OAK, 0.04, 0.36, 0.08, seed + 10 + s).move(s * 0.6, 0, 0.2))
    parts += [obox(DIRON, 0.16, 0.035, 0.17, chamfer=0.006, seed=seed + 14).move(0.42, -0.318, 0.76), obox(DIRON, 0.16, 0.03, 0.14, chamfer=0.006, seed=seed + 15).move(0.42, -0.375, 0.79)]
    parts.append(rod(DIRON, (0.42, -0.31, 0.83), (0.42, -0.45, 0.83), 0.012, seed + 16, up=(0, 0, 1)))
    parts.append(rod(OAK, (0.42, -0.44, 0.92), (0.42, -0.44, 0.7), 0.011, seed + 17, up=(0, 1, 0)))
    return parts


# ---- tools and stock -------------------------------------------------------------------------------------------------

@piece("tongs_smith", **H())
def tongs_smith(seed=10120):
    """Smith's tongs, 0.50 long, lying flat."""
    parts = []
    for s in (-1, 1):
        parts.append(wire(DIRON, [(-0.25, s * 0.035, 0.008), (-0.05, s * 0.02, 0.008), (0.13, -s * 0.004, 0.008 + 0.004 * s), (0.17, -s * 0.03, 0.008), (0.23, -s * 0.022, 0.008), (0.25, -s * 0.008, 0.008)], 0.007, segs=5, n_lo=8, n_hi=50, seed=seed + s, taper=lambda t: 0.8 + 0.7 * smooth(t, 0.6, 0.8), up=(0, 0, 1)))
    parts.append(solid(DIRON, [(0.0, 0.0), (0.012, 0.0), (0.012, 0.02), (0.0, 0.022)], segs=6, seed=seed + 3).move(0.128, 0, 0))
    return parts


def hammer(L, head, seed):
    hx, hy, hz = head
    return [rod(DARKW, (-L + hx / 2, 0, hz / 2), (hx * 0.4, 0, hz / 2), min(hy, hz) * 0.3, seed, segs=6, up=(0, 0, 1)), obox(IRON, hx, hy, hz, chamfer=hz * 0.12, seed=seed + 1)]


@piece("hammer_smith", **H())
def hammer_smith(seed=10121):
    """Smith's hand hammer, 0.35 long, lying flat."""
    return hammer(0.35, (0.05, 0.12, 0.045), seed)


@piece("sledge", **H(cage=0.005, ray=0.02))
def sledge(seed=10122):
    """Sledgehammer, 0.80 long, lying flat."""
    return hammer(0.8, (0.075, 0.18, 0.07), seed)


@piece("punches_three", **H())
def punches_three(seed=10123):
    """Three iron punches and chisels, 0.18 long, side by side."""
    return [wire(DIRON, [(i * 0.035 - 0.035, -0.09 + 0.036 * k, 0.009) for k in range(6)], 0.009, segs=6, n_lo=6, n_hi=30, seed=seed + i, taper=lambda t, i=i: 1.15 - 0.3 * smooth(t, 0.05, 0.15) - (0.75 if i != 1 else 0.45) * smooth(t, 0.82, 1.0), up=(0, 0, 1)) for i in range(3)]


@piece("file_rasp", **H())
def file_rasp(seed=10124):
    """Flat iron file with a wooden handle, 0.25 long."""
    return [strap(DIRON, [(-0.07, 0, 0.004), (0.03, 0, 0.004), (0.14, 0, 0.004)], 0.024, 0.006, n_lo=3, up=(0, 0, 1), seed=seed, chamfer=0.0012, sc=lambda u: np.stack([1 - 0.55 * u, np.ones(len(u))], 1)),
            wire(OAK, [(-0.11, 0, 0.009), (-0.085, 0, 0.009), (-0.06, 0, 0.009)], 0.0105, segs=6, n_lo=3, n_hi=16, seed=seed + 1, taper=lambda t: 1.1 - 0.35 * t, up=(0, 0, 1))]


@piece("ingot_stack", **H())
def ingot_stack(seed=10125):
    """Six iron ingots, each 0.20 x 0.06 x 0.04, stacked three, two, one."""
    r = rng(seed); parts = []
    for row, n in enumerate((3, 2, 1)):
        for k in range(n):
            parts.append(obox(DIRON, 0.2, 0.06, 0.04, chamfer=0.003, seed=seed + row * 3 + k).rot(r.uniform(-5, 5), "Z").move(r.uniform(-0.01, 0.01), (k - (n - 1) / 2) * 0.066, row * 0.04))
    return parts


@piece("bar_stock", **H(cage=0.004))
def bar_stock(seed=10126):
    """Bundle of five square iron bars, 0.9 long."""
    r = rng(seed)
    return [obox(DIRON, 0.9, 0.028, 0.028, chamfer=0.003, seed=seed + k).rot(r.uniform(-3, 3), "Z").move(r.uniform(-0.03, 0.03), (k % 3 - 1) * 0.032 + (0.016 if k > 2 else 0), 0.028 * (k // 3)) for k in range(5)]


@piece("horseshoe", **H(size=256))
def horseshoe_piece(seed=10127):
    """One iron horseshoe, 0.13 long."""
    return [horseshoe(seed)]


@piece("coal_heap", **H(cage=0.008, ray=0.03))
def coal_heap(seed=10128):
    """Heap of black coal, 0.45 across. Cold."""
    return [blob("coal", (0.3, 0.28, 0.06), seed + 90, segs=9, lat=4, lumpy=0.05)] + coals(30, 0.13, 0.025, seed, size=0.08, layers=3)


# ---- finished goods --------------------------------------------------------------------------------------------------

def rivet(x, y, z, seed, r=0.007):
    return solid(DIRON, [(0.0, 0.0), (r, 0.0), (r * 0.7, r * 0.5), (0.0, r * 0.65)], segs=6, seed=seed).move(x, y, z)


@piece("hinge_strap", **H())
def hinge_strap(seed=10140):
    """Iron strap hinge, 0.20 long, with a pointed leaf, a barrel and four rivets."""
    parts = [strap(DIRON, [(-0.1, 0, 0.002), (-0.03, 0, 0.002), (0.03, 0, 0.002), (0.1, 0, 0.002)], 0.075, 0.004, n_lo=6, up=(0, 0, 1), seed=seed, chamfer=0.001, sc=lambda u: np.stack([np.where(u < 0.3, 1.0, 1.0 - 0.8 * (u - 0.3) / 0.7), np.ones(len(u))], 1)),
             rod(DIRON, (-0.108, -0.04, 0.008), (-0.108, 0.04, 0.008), 0.008, seed + 1, up=(0, 0, 1))]
    parts += [rivet(x, y, 0.004, seed + 3 + i) for i, (x, y) in enumerate(((-0.075, -0.022), (-0.075, 0.022), (-0.01, 0.0), (0.05, 0.0)))]
    return parts


@piece("spikes_bundle", **H())
def spikes_bundle(seed=10141):
    """Five forged iron spikes, 0.2 long, in a loose fan."""
    parts = []
    for i in range(5):
        a = math.radians(-14 + 7 * i); d = (math.cos(a), math.sin(a))
        parts.append(rod(DIRON, (-0.1 * d[0], -0.1 * d[1], 0.006 + 0.003 * (i % 2)), (0.1 * d[0], 0.1 * d[1], 0.006), 0.006, seed + i, segs=4, taper=lambda t: 1.9 * (t < 0.06) + (1 - 0.9 * t) * (t >= 0.06), up=(0, 0, 1)))
    return parts


@piece("padlock_key", **H())
def padlock_key(seed=10142):
    """Plain iron padlock, 0.10 long, lying flat, with its key beside it. No keyhole detail, no marks."""
    a = np.linspace(0, math.pi, 9)
    parts = [obox(DIRON, 0.07, 0.06, 0.024, chamfer=0.005, seed=seed),
             wire(DIRON, [(-0.022, 0.03, 0.012)] + [(-0.022 * math.cos(t), 0.045 + 0.025 * math.sin(t), 0.012) for t in a] + [(0.022, 0.03, 0.012)], 0.006, segs=6, n_lo=11, n_hi=40, seed=seed + 1, up=(0, 0, 1))]
    parts += [rod(DIRON, (0.075, -0.03, 0.004), (0.075, 0.025, 0.004), 0.004, seed + 2), hoop(DIRON, 0.011, 0.0, 0.006, t=0.004, segs=8, seed=seed + 3).move(0.075, 0.036, 0),
              obox(DIRON, 0.014, 0.012, 0.005, chamfer=0.001, seed=seed + 4).move(0.084, -0.024, 0)]
    return parts


@piece("hook_s", **H(size=256))
def hook_s(seed=10143):
    """Iron S-hook, 0.15 long, lying flat."""
    lo = [(0.03 * math.cos(t), -0.035 + 0.035 * math.sin(t), 0.006) for t in np.radians(np.linspace(405, 90, 9))]
    hi = [(0.03 * math.cos(t), 0.035 + 0.035 * math.sin(t), 0.006) for t in np.radians(np.linspace(270, 585, 9))[1:]]
    return [wire(DIRON, lo + hi, 0.006, segs=5, n_lo=17, n_hi=70, seed=seed, taper=lambda q: 0.5 + 0.5 * np.sin(np.clip(q, 0, 1) * math.pi) ** 0.4, up=(0, 0, 1))]


@piece("chain_length", **H(cage=0.002, ray=0.008))
def chain_length(seed=10144):
    """Length of iron chain, 0.5 long, ten links, lying straight."""
    parts = []
    a = np.linspace(0.12, 2 * math.pi - 0.12, 11)
    for i in range(10):
        link = wire(DIRON, [(0.031 * math.cos(t), 0.015 * math.sin(t), 0.0) for t in a], 0.0045, segs=4, n_lo=11, n_hi=40, seed=seed + i, up=(0, 0, 1))
        if i % 2:
            link.rot(90, "X")
        else:
            link.rot(12, "X")
        parts.append(link.move(-0.225 + 0.05 * i, 0, 0.017))
    return parts


@piece("hook_wall", **H(size=256))
def hook_wall(seed=10145):
    """Iron hanging hook, 0.15 long, with an eye at the top, lying flat."""
    a = np.linspace(0, 1.6 * math.pi, 9)
    pts = [(0.014 * math.sin(t), 0.06 + 0.014 * (1 - math.cos(t)) - 0.014, 0.006) for t in a[::-1]][:-1] + [(0.0, 0.03, 0.006), (0.0, -0.03, 0.006)] + [(0.025 - 0.025 * math.cos(t), -0.03 - 0.03 * math.sin(t), 0.006) for t in np.linspace(0.2, 0.85 * math.pi, 7)]
    return [wire(DIRON, pts, 0.006, segs=5, n_lo=len(pts), n_hi=60, seed=seed, taper=lambda q: 1 - 0.6 * smooth(q, 0.85, 1.0), up=(0, 0, 1))]


@piece("horseshoes_pair", **H())
def horseshoes_pair(seed=10146):
    """Two iron horseshoes, one leaning on the other."""
    return [horseshoe(seed), horseshoe(seed + 1).rot(-9, "Y").rot(25, "Z").move(0.05, -0.02, 0.01)]


@piece("blade_blank", **H())
def blade_blank(seed=10147):
    """Rough-forged knife blank, 0.28 long: an unsharpened leaf blade and a bare tang."""
    prof = lambda u: np.where(u < 0.3, 0.38, np.sin(np.clip((u - 0.3) / 0.7 * 0.92 + 0.08, 0, 1) * math.pi) ** 0.7)
    return [strap(DIRON, [(-0.14 + 0.28 * k / 8, 0, 0.003) for k in range(9)], 0.045, 0.005, n_lo=9, up=(0, 0, 1), seed=seed, chamfer=0.0012, sc=lambda u: np.stack([np.maximum(prof(u), 0.06), np.ones(len(u))], 1))]


@piece("handles_pair", **H())
def handles_pair(seed=10148):
    """Two iron pull handles, 0.16 long, each a bowed bar between two round feet."""
    parts = []
    for i, x in enumerate((-0.035, 0.035)):
        parts.append(wire(DIRON, [(x, -0.065, 0.004), (x, -0.06, 0.02), (x, 0.0, 0.03), (x, 0.06, 0.02), (x, 0.065, 0.004)], 0.007, segs=6, n_lo=7, n_hi=40, seed=seed + i, up=(1, 0, 0)))
        parts += [solid(DIRON, [(0.0, 0.0), (0.016, 0.0), (0.016, 0.004), (0.008, 0.008), (0.0, 0.008)], segs=8, seed=seed + 4 + i + 2 * k).move(x, y, 0) for k, y in enumerate((-0.065, 0.065))]
    return parts
