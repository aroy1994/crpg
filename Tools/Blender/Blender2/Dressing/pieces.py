"""Dressing: 15 old pieces rebuilt (old layouts: Tools/Blender/build_kit.py, the Dressing section). Each keeps its
name, its old bounding box (fit()) and pivot. Old Dell outdoor timber is silvered oak (woodw); front faces -Y."""
from common import *


def T(**o):
    """Timber pieces: hewn surfaces stand up to ~3 cm off the low mesh."""
    d = dict(size=1024, cage=0.03, ray=0.08); d.update(o); return d


# ---- benches and tables ----------------------------------------------------------------------------------------------

@piece("bench", **T(size=512))
def bench(seed=8100):
    """Outdoor bench: a thick plank seat on two slab legs with through-tenons, a low stretcher."""
    parts = [plank(WOODW, (-0.8, 0, 0.465), (0.8, 0, 0.465), 0.38, 0.07, seed=seed)]
    for i, x in enumerate((-0.6, 0.6)):
        parts.append(plank(WOODW, (x, 0, 0.0), (x, 0, 0.432), 0.33, 0.07, up=(1, 0, 0), seed=seed + 1 + i))
        parts.append(bx(WOODW, 0.05, 0.12, 0.02, seed=seed + 5 + i).move(x, 0, 0.495))   # tenon end in the seat
        parts.append(bx(WOODW, 0.03, 0.08, 0.05, seed=seed + 7 + i).move(x - 0.06 * np.sign(x), 0, 0.12))   # wedge
    parts.append(plank(WOODW, (-0.66, 0, 0.15), (0.66, 0, 0.15), 0.06, 0.08, seed=seed + 3))
    return parts


@piece("table", **T())
def table(seed=8110):
    """Outdoor plank table: four boards on two cleats, square legs, aprons and low stretchers."""
    parts = []
    for i in range(4):
        y = -0.3375 + i * 0.225
        parts.append(plank(WOODW, (-0.8, y, 0.79), (0.8, y, 0.79), 0.218, 0.08, seed=seed + i, chip=0.008))
    for x in (-0.62, 0.62):
        parts.append(plank(WOODW, (x, -0.42, 0.715), (x, 0.42, 0.715), 0.07, 0.07, seed=seed + 10 + int(x > 0)))
    for i, (x, y) in enumerate([(-0.7, -0.35), (0.7, -0.35), (-0.7, 0.35), (0.7, 0.35)]):
        parts.append(post(WOODW, x, y, 0.0, 0.75, 0.09, seed=seed + 20 + i))
    for y in (-0.35, 0.35):
        parts.append(plank(WOODW, (-0.66, y, 0.62), (0.66, y, 0.62), 0.04, 0.11, seed=seed + 30 + int(y > 0)))
        parts.append(plank(WOODW, (-0.66, y, 0.16), (0.66, y, 0.16), 0.05, 0.06, seed=seed + 32 + int(y > 0)))
    parts.append(plank(WOODW, (0, -0.31, 0.16), (0, 0.31, 0.16), 0.05, 0.06, seed=seed + 40))
    return parts


# ---- fences and walls ------------------------------------------------------------------------------------------------

@piece("fence_section", **T())
def fence_section(seed=8120):
    """3 m of post-and-rail fence: two hewn posts, two split rails through their mortises, ends running past."""
    parts = []
    for i, x in enumerate((-1.4, 1.4)):
        parts.append(post(WOODW, x, 0, 0.0, 1.17, 0.16, seed=seed + i))
        parts.append(solid(WOODW, [(0.0, 0.0), (0.085, 0.0), (0.06, 0.03), (0.0, 0.035)], segs=4, seed=seed + 4 + i, sy=1.0).rot(45, "Z").move(x, 0, 1.165))
    rg = np.random.default_rng(seed)
    for j, z in enumerate((0.45, 0.95)):
        dy = rg.uniform(-0.01, 0.01)
        parts.append(beam_between(WOODW, (-1.55, dy, z + rg.uniform(-0.02, 0.02)), (1.55, -dy, z + rg.uniform(-0.02, 0.02)), 0.075, 0.11,
                                  up=(0, 0.3 * (1 if j else -1), 1), seed=seed + 10 + j, chamfer=0.02, chip=0.02, facet=0.008, bow=-0.02))
    return parts


@piece("stone_wall_section", size=1024, cage=0.035, ray=0.08)
def stone_wall_section(seed=8130):
    """3 m of dry-stone field wall: battered rubble faces in rough courses, flat ends (so sections join), and a row of
    coping stones set on edge along the top."""
    x0, x1, h, b0, b1 = -1.5, 1.5, 0.92, 0.3, 0.235
    pat = stone_pat(seed)
    F = []
    F.append(surf.poly_panel("rubble", [(x0, -b0, 0), (x1, -b0, 0), (x1, -b1, h), (x0, -b1, h)], (1, 0, 0), pat, 0.01, (0.0, 0.0)))
    F.append(surf.poly_panel("rubble", [(x1, b0, 0), (x0, b0, 0), (x0, b1, h), (x1, b1, h)], (-1, 0, 0), stone_pat(seed + 1), 0.01, (5.0, 0.0)))
    F.append(surf.poly_panel("rubble", [(x1, -b0, 0), (x1, b0, 0), (x1, b1, h), (x1, -b1, h)], (0, 1, 0), stone_pat(seed + 2), 0.01, (11.0, 0.0)))
    F.append(surf.poly_panel("rubble", [(x0, b0, 0), (x0, -b0, 0), (x0, -b1, h), (x0, b1, h)], (0, -1, 0), stone_pat(seed + 3), 0.01, (13.0, 0.0)))
    F.append(surf.poly_panel("rubble", [(x0, -b1, h), (x1, -b1, h), (x1, b1, h), (x0, b1, h)], (1, 0, 0), stone_pat(seed + 4), 0.01, (17.0, 0.0)))
    rg = np.random.default_rng(seed)
    n = 21
    for i in range(n):
        x = x0 + (i + 0.5) * (x1 - x0) / n + rg.uniform(-0.012, 0.012)
        st = mk.lump("rubble", 0.13, seed=seed + 20 + i, squash=(0.75 + rg.uniform(-0.08, 0.1), 2.05 + rg.uniform(-0.15, 0.1), 1.25 + rg.uniform(-0.15, 0.1)), angular=0.25)
        st.aux = np.tile([rg.uniform(0.2, 0.8), 0.0, 0.0], (len(st.hv), 1))
        st.rot(rg.uniform(-9, 9), "Y").rot(rg.uniform(-4, 4), "Z").move(x, rg.uniform(-0.015, 0.015), h + 0.105)
        F.append(st)
    return F


# ---- yard ------------------------------------------------------------------------------------------------------------

@piece("trough", **T(size=1024))
def trough(seed=8140):
    """A plank water trough on two sleepers, iron-strapped, water standing a little below the rim."""
    parts = []
    for i, x in enumerate((-0.7, 0.7)):
        parts.append(plank(WOODW, (x, -0.3, 0.05), (x, 0.3, 0.05), 0.12, 0.1, seed=seed + i))
    parts.append(plank(WOODW, (-1.0, 0, 0.125), (1.0, 0, 0.125), 0.56, 0.05, seed=seed + 2))
    for i, y in enumerate((-0.275, 0.275)):
        parts.append(beam_between(WOODW, (-1.0, y, 0.34), (1.0, y, 0.34), 0.05, 0.42, up=(0, 0, 1), seed=seed + 3 + i, chamfer=0.01, chip=0.012, facet=0.005))
    for i, x in enumerate((-0.955, 0.955)):
        parts.append(beam_between(WOODW, (x, -0.25, 0.34), (x, 0.25, 0.34), 0.05, 0.42, up=(0, 0, 1), seed=seed + 6 + i, chamfer=0.01, chip=0.012, facet=0.005))
    for i, x in enumerate((-0.55, 0.55)):
        parts.append(bx("ironw", 0.05, 0.6, 0.012, ch=0.003, seed=seed + 8 + i).move(x, 0, 0.538))
        for s in (-1, 1):
            parts.append(bx("ironw", 0.05, 0.008, 0.43, ch=0.002, seed=seed + 10 + i).move(x, s * 0.304, 0.12))
    parts.append(bx("water", 1.86, 0.5, 0.01, ch=0.0, seed=seed + 12).move(0, 0, 0.455))
    return parts


@piece("firewood_stack", **T(size=1024, cage=0.02, ray=0.05))
def firewood_stack(seed=8150):
    """Sawn logs stacked 5, 4, 3 along Y (pivot at the back end, the stack running toward -Y), bark on, end grain
    showing."""
    rg = np.random.default_rng(seed)
    parts = []
    k = 0
    for row in range(3):
        for i in range(5 - row):
            r = rg.uniform(0.088, 0.108)
            x = -0.42 + i * 0.21 + row * 0.105 + rg.uniform(-0.01, 0.01)
            z = r + row * 0.175 + rg.uniform(-0.005, 0.005)
            y0, y1 = rg.uniform(-0.03, 0.0), -1.0 + rg.uniform(0.0, 0.05)
            parts += log((x, y0, z), (x, y1, z), r, seed=seed + k * 5, segs=10)
            k += 1
    return parts


@piece("well", size=1024, cage=0.03, ray=0.08)
def well(seed=8160):
    """The village well: a round rubble well head with a dressed coping, two posts with a windlass (drum, iron crank,
    rope down to a bucket), and a small slate roof on a crossbeam."""
    parts = []
    prof = [(1.05, 0.0), (1.0, 0.82), (1.045, 0.82), (1.045, 0.95), (0.74, 0.95), (0.74, 0.84), (0.74, 0.2)]
    parts += surf.prism("rubble", prof, 14, stone_pat(seed, big=True), res=0.012)
    parts.append(solid("water", [(0.0, 0.0), (0.745, 0.0), (0.745, 0.21), (0.0, 0.21)], segs=14, seed=seed + 1, rough=0.0))
    for i, x in enumerate((-0.9, 0.9)):
        parts.append(post(WOODW, x, 0, 0.55, 2.3, 0.15, seed=seed + 2 + i))
    parts.append(plank(WOODW, (-1.02, 0, 2.24), (1.02, 0, 2.24), 0.15, 0.14, seed=seed + 4))
    # windlass: drum between the posts, an iron crank outside the +x post
    parts += log((-0.82, 0, 1.4), (0.82, 0, 1.4), 0.1, seed=seed + 5, segs=9)
    parts.append(wire("ironw", [(0.82, 0, 1.4), (1.02, 0, 1.4), (1.02, 0, 1.12), (1.14, 0, 1.12)], 0.016, segs=5, n_lo=4, n_hi=60, seed=seed + 8, up=(0, 1, 0)))
    for i, x in enumerate(np.linspace(-0.12, 0.2, 7)):
        parts.append(hoop("rope", 0.105, 0.0, 0.026, t=0.012, segs=10, seed=seed + 10 + i).rot(90, "Y").move(x, 0, 1.4))
    parts.append(wire("rope", [(0.2, -0.1, 1.4), (0.21, -0.1, 1.1), (0.22, -0.1, 0.83)], 0.012, segs=5, n_lo=3, n_hi=40, seed=seed + 20, up=(1, 0, 0)))
    bucket = vessel(OAK, [(0.11, 0.0), (0.115, 0.01), (0.14, 0.22), (0.142, 0.24)], wall=0.012, floor=0.014, segs=12, seed=seed + 21, disp=staves(14))
    parts.append(bucket.move(0.22, -0.1, 0.58))
    for z in (0.62, 0.78):
        parts.append(hoop("ironw", 0.118 + (z - 0.58) * 0.11, z, 0.014, t=0.004, segs=12, seed=seed + 22).move(0.22, -0.1, 0))
    parts.append(wire("ironw", [(0.08, -0.1, 0.8), (0.1, -0.1, 0.84), (0.22, -0.1, 0.86), (0.34, -0.1, 0.84), (0.36, -0.1, 0.8)], 0.006, segs=4, n_lo=5, n_hi=40, seed=seed + 23, up=(0, 1, 0)))
    # roof: two slate slopes on rafters, ridge along X
    xe, ye, ze, zr, t = 1.2, 0.9, 2.36, 2.95, 0.05
    for s in (-1, 1):
        top = [(-xe, s * ye, ze + t), (xe, s * ye, ze + t), (xe, 0, zr), (-xe, 0, zr)]
        if s > 0:
            top = top[::-1]
        parts.append(surf.poly_panel("roofslate", top, (1, 0, 0), slates(seed + 30 + s, expo=0.11, wr=(0.1, 0.18)), 0.008, (s * 3.0, 0.0)))
        und = [(-xe, s * ye, ze), (-xe, 0, zr - t), (xe, 0, zr - t), (xe, s * ye, ze)]
        if s > 0:
            und = und[::-1]
        parts.append(surf.poly_panel(WOODW, und, (1, 0, 0), planks(seed + 33 + s, bw=0.16), 0.01, (s * 4.0, 0.0)))
        parts.append(beam_between(WOODW, (-xe, s * ye, ze - 0.02), (xe, s * ye, ze - 0.02), 0.035, 0.1, up=(0, -s * 0.6, 1), seed=seed + 36 + s, chamfer=0.008, chip=0.008, facet=0.004))
        for x in (-xe + 0.03, xe - 0.03):
            parts.append(beam_between(WOODW, (x, s * ye, ze + 0.01), (x, 0, zr - 0.015), 0.05, 0.08, up=(0, 0, 1), seed=seed + 40 + int(x > 0) + 2 * (s > 0), chamfer=0.01, chip=0.01, facet=0.004))
    parts.append(beam_between(WOODW, (-xe - 0.02, 0, zr - 0.02), (xe + 0.02, 0, zr - 0.02), 0.09, 0.08, up=(0, 0, 1), seed=seed + 45, chamfer=0.015, chip=0.01))
    return parts


# ---- vehicles --------------------------------------------------------------------------------------------------------

@piece("cart", **T())
def cart(seed=8170):
    """A two-wheeled handcart: plank bed with staked sideboards, axle under the middle, two shafts running out to
    +X, a prop leg under them so it stands level."""
    parts = []
    for i in range(5):
        y = -0.44 + i * 0.22
        parts.append(plank(WOODW, (-0.8, y, 0.62), (0.8, y, 0.62), 0.215, 0.04, seed=seed + i, chip=0.008))
    for i, y in enumerate((-0.35, 0.35)):
        parts.append(beam_between(WOODW, (-0.85, y, 0.565), (2.3, y, 0.565), 0.07, 0.07, up=(0, 0, 1), seed=seed + 10 + i, taper=0.25, chamfer=0.015, chip=0.012))
        parts.append(solid(WOODW, [(0.0, 0.0), (0.028, 0.0), (0.03, 0.1), (0.026, 0.2), (0.0, 0.2)], segs=6, seed=seed + 12 + i).rot(90, "Y").move(2.1, y, 0.565))
    parts.append(beam_between(WOODW, (1.6, -0.39, 0.565), (1.6, 0.39, 0.565), 0.05, 0.05, seed=seed + 14, chamfer=0.01))
    parts.append(beam_between(WOODW, (0, -0.6, 0.5), (0, 0.6, 0.5), 0.09, 0.08, seed=seed + 15, chamfer=0.015))
    for i, y in enumerate((-0.53, 0.53)):
        parts.append(plank(WOODW, (-0.8, y, 0.9), (0.8, y, 0.9), 0.04, 0.22, seed=seed + 20 + i))
        parts.append(plank(WOODW, (-0.8, y, 1.08), (0.8, y, 1.08), 0.04, 0.1, seed=seed + 22 + i))
        for j, x in enumerate((-0.75, -0.25, 0.25, 0.75)):
            parts.append(post(WOODW, x, y * 1.06, 0.6, 1.15, 0.045, seed=seed + 30 + j + 4 * i))
    for i, x in enumerate((-0.78, 0.78)):
        parts.append(beam_between(WOODW, (x, -0.5, 0.84), (x, 0.5, 0.84), 0.035, 0.24, up=(0, 0, 1), seed=seed + 40 + i, chamfer=0.008, chip=0.01))
    for i, y in enumerate((-0.645, 0.645)):
        parts += [p.move(0, y, 0.5) for p in wheel(0.5, 0.075, 8, seed=seed + 50 + 30 * i, hub_len=0.15)]
    parts.append(post(WOODW, 2.0, 0, 0.0, 0.53, 0.06, seed=seed + 90))
    parts.append(beam_between(WOODW, (2.0, -0.34, 0.53), (2.0, 0.34, 0.53), 0.05, 0.05, seed=seed + 91, chamfer=0.01))
    return parts


@piece("wagon", **T(size=1024))
def wagon(seed=8180):
    """A four-wheeled freight wagon: plank bed on sills and bolsters, staked sideboards, five hoops under an arched
    canvas cover gathered at the ends, smaller front wheels, the tongue running out to +X and resting on the ground."""
    parts = []
    for i, y in enumerate((-0.42, 0.42)):
        parts.append(beam_between(WOODW, (-1.72, y, 0.74), (1.72, y, 0.74), 0.09, 0.1, seed=seed + i, chamfer=0.015, chip=0.014))
    for i, (x, r) in enumerate(((-1.2, 0.55), (1.2, 0.48))):
        parts.append(beam_between(WOODW, (x, -0.98, r), (x, 0.98, r), 0.09, 0.09, seed=seed + 2 + i, chamfer=0.015))
        parts.append(beam_between(WOODW, (x, -0.8, 0.66), (x, 0.8, 0.66), 0.11, 0.1, seed=seed + 4 + i, chamfer=0.015))
        for j, y in enumerate((-0.9, 0.9)):
            parts += [p.move(x, y, r) for p in wheel(r, 0.085, 12, seed=seed + 10 + 40 * i + 20 * j, hub_len=0.2)]
    for i in range(7):
        y = -0.69 + i * 0.23
        parts.append(plank(WOODW, (-1.7, y, 0.81), (1.7, y, 0.81), 0.228, 0.04, seed=seed + 100 + i, chip=0.008))
    for i, y in enumerate((-0.8, 0.8)):
        for j, z in enumerate((0.95, 1.17)):
            parts.append(plank(WOODW, (-1.7, y, z), (1.7, y, z), 0.04, 0.2, up=(0, 0, 1), seed=seed + 110 + 2 * i + j))
        for j, x in enumerate(np.linspace(-1.62, 1.62, 6)):
            parts.append(post(WOODW, x, y * 1.04, 0.72, 1.3, 0.05, seed=seed + 120 + j + 6 * i))
    for i, x in enumerate((-1.68, 1.68)):
        parts.append(beam_between(WOODW, (x, -0.77, 1.05), (x, 0.77, 1.05), 0.04, 0.44, up=(0, 0, 1), seed=seed + 140 + i, chamfer=0.008, chip=0.01))
    # hoops and cover
    arch = lambda th, k=1.0: (0.9 * k * np.sin(th), 1.28 + 1.2 * k * np.cos(th))
    for i, x in enumerate(np.linspace(-1.45, 1.45, 5)):
        th = np.linspace(-math.pi / 2, math.pi / 2, 17)
        y, z = arch(th, 0.975)
        parts.append(wire(WOODW, np.stack([np.full(17, x), y, z], 1), 0.022, segs=5, n_lo=11, n_hi=90, seed=seed + 150 + i, up=(1, 0, 0)))
    def cprof(n, t=0.012):
        th = np.linspace(-math.pi / 2, math.pi / 2, n)
        y, z = arch(th)
        outer = np.stack([y, z], 1); inner = np.stack([y * (1 - t / 0.9), 1.28 + (z - 1.28) * (1 - t / 1.2)], 1)[::-1]
        P = np.vstack([outer, inner]); P[:, 1] -= 1.28
        return P[::-1]
    xs_lo = np.array([-1.78, -1.71, -1.62, -1.45, -1.09, -0.725, -0.36, 0.0, 0.36, 0.725, 1.09, 1.45, 1.62, 1.71, 1.78]); xs_hi = np.linspace(-1.78, 1.78, 180)
    hoops = np.linspace(-1.45, 1.45, 5)
    def shape(x):
        d = np.min(np.abs(x[:, None] - hoops[None, :]), 1)
        sagk = 1 - 0.028 * np.sin(np.clip(d / 0.3625, 0, 1) * math.pi / 2) ** 2 * (np.abs(x) < 1.46)
        return (1 - 0.1 * smooth(np.abs(x), 1.5, 1.78)) * sagk
    def sag(s, tt, P, N, L, T):
        return fbm(P / 0.25 + seed, seed, 3) * 0.006 + fbm(P / 0.05 + seed, seed + 3, 2) * 0.0015
    cov = sweep("canvas", np.stack([xs_lo, np.zeros(len(xs_lo)), np.full(len(xs_lo), 1.28)], 1), cprof(13), np.stack([xs_hi, np.zeros(180), np.full(180, 1.28)], 1), cprof(120),
                up=(0, 0, 1), caps=False, disp=sag, seed=seed + 160, scale_lo=shape(xs_lo), scale_hi=shape(xs_hi))
    parts.append(cov)
    # tongue and double tree
    parts.append(beam_between(WOODW, (1.2, 0, 0.6), (3.55, 0, 0.09), 0.08, 0.09, up=(0, 0, 1), seed=seed + 170, taper=0.3, chamfer=0.015))
    parts.append(beam_between(WOODW, (1.6, -0.42, 0.66), (2.05, 0, 0.5), 0.06, 0.06, seed=seed + 171, chamfer=0.012))
    parts.append(beam_between(WOODW, (1.6, 0.42, 0.66), (2.05, 0, 0.5), 0.06, 0.06, seed=seed + 172, chamfer=0.012))
    parts.append(beam_between(WOODW, (3.35, -0.42, 0.17), (3.35, 0.42, 0.17), 0.06, 0.07, seed=seed + 173, chamfer=0.012))
    parts.append(hoop("ironw", 0.045, -0.02, 0.06, t=0.006, segs=8, seed=seed + 174).rot(90, "Y").rot(-12, "Y").move(3.55, 0, 0.09))
    return parts


# ---- goods -----------------------------------------------------------------------------------------------------------

@piece("sacks", size=1024, cage=0.025, ray=0.06)
def sacks(seed=8190):
    """Three full sacks: two standing tied (one leaning on the other), one lying."""
    parts = sack_standing(0.78, 0.26, seed)
    parts += [p.move(0.45, 0.22, 0) for p in sack_standing(0.72, 0.25, seed + 5, lean=-8)]
    parts += [p.rot(-30, "Z").move(0.2, -0.42, 0) for p in sack_lying(0.78, 0.48, 0.34, seed + 10)]
    return parts


@piece("sack_pile", size=1024, cage=0.025, ray=0.06)
def sack_pile(seed=8200):
    """A pile of grain sacks stacked three high (four lying, two across them, one on top), standing sacks at the ends."""
    rg = np.random.default_rng(seed)
    parts = []
    for i, (x, y) in enumerate(((-0.4, -0.3), (0.22, -0.34), (-0.36, 0.3), (0.26, 0.27))):
        parts += [p.rot(rg.uniform(-10, 10), "Z").move(x, y, 0) for p in sack_lying(0.86, 0.56, 0.44, seed + 10 * i)]
    for i, (x, y, a) in enumerate(((-0.12, -0.14, 80), (0.06, 0.2, 97))):
        parts += [p.rot(a, "Z").move(x, y, 0.38) for p in sack_lying(0.84, 0.54, 0.42, seed + 60 + 10 * i)]
    parts += [p.rot(8, "Z").move(-0.04, 0.03, 0.76) for p in sack_lying(0.82, 0.54, 0.4, seed + 80)]
    parts += [p.move(0.64, 0.4, 0) for p in sack_standing(1.05, 0.29, seed + 90, lean=-5)]
    parts += [p.move(-0.68, 0.46, 0) for p in sack_standing(0.98, 0.28, seed + 95, lean=6)]
    parts += [p.move(0.68, -0.36, 0) for p in sack_standing(0.92, 0.28, seed + 99)]
    return parts


@piece("market_goods", size=1024, cage=0.015, ray=0.04)
def market_goods(seed=8210):
    """Produce for a stall front: three wide wicker baskets heaped with apples, onions and pears, and a slatted crate
    of cabbages behind the middle one."""
    parts = []
    for i, mat in enumerate(("apple", "onion", "pear")):
        bk = vessel("wicker", [(0.27, 0.0), (0.29, 0.01), (0.33, 0.18), (0.355, 0.27), (0.36, 0.29)], wall=0.016, floor=0.02, segs=16, seed=seed + i, rough=0.0, disp=weave(0.022, 18, 0.004))
        parts.append(bk.move(i * 0.75, 0, 0))
        parts.append(hoop("wicker", 0.36, 0.272, 0.03, t=0.012, segs=16, seed=seed + 10 + i).move(i * 0.75, 0, 0))
        parts += [p.move(i * 0.75, 0, 0) for p in produce_heap(mat, 0.33, 16, 0.045 if mat != "onion" else 0.042, seed + 20 + 30 * i, 0.27)]
    cx, cy = 0.75, 0.75
    for j, z in enumerate((0.05, 0.2, 0.36)):
        for s in (-1, 1):
            parts.append(plank(RAWW, (cx - 0.27, cy + s * 0.265, z + 0.05), (cx + 0.27, cy + s * 0.265, z + 0.05), 0.022, 0.1, up=(0, 0, 1), seed=seed + 100 + j * 2 + (s > 0), chip=0.005, facet=0.003))
            parts.append(plank(RAWW, (cx + s * 0.265, cy - 0.25, z + 0.05), (cx + s * 0.265, cy + 0.25, z + 0.05), 0.022, 0.1, up=(0, 0, 1), seed=seed + 110 + j * 2 + (s > 0), chip=0.005, facet=0.003))
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
        parts.append(post(RAWW, cx + sx * 0.255, cy + sy * 0.255, 0.0, 0.46, 0.04, seed=seed + 120 + i, chip=0.004))
    parts.append(plank(RAWW, (cx - 0.25, cy, 0.03), (cx + 0.25, cy, 0.03), 0.5, 0.02, seed=seed + 125, chip=0.004))
    for i, (x, y) in enumerate(((-0.12, -0.12), (0.12, -0.12), (-0.12, 0.12), (0.12, 0.12), (0.0, 0.0))):
        cab = blob("leaf", (0.24, 0.24, 0.2), seed + 130 + i, segs=10, lat=5, lumpy=0.012, tone=lambda P: 0.4 + 0.3 * fbm(P / 0.05, 3, 2))
        parts.append(cab.move(cx + x, cy + y, 0.3 + (0.05 if i == 4 else 0.0)))
    return parts


@piece("tools_rack", **T(size=1024, cage=0.02, ray=0.05))
def tools_rack(seed=8220):
    """A yard tool rack: two posts and a top rail with pegs; a shovel, hay fork and rake lean against it, a saw and a
    coil of rope hang from the pegs."""
    parts = [post(WOODW, x, 0, 0.0, 1.6, 0.1, seed=seed + i) for i, x in enumerate((-0.8, 0.8))]
    parts.append(plank(WOODW, (-0.9, 0, 1.4), (0.9, 0, 1.4), 0.09, 0.1, seed=seed + 2))
    parts.append(plank(WOODW, (-0.8, 0, 0.35), (0.8, 0, 0.35), 0.05, 0.08, seed=seed + 3))
    for i, x in enumerate((-0.55, -0.15, 0.62)):
        parts.append(rod_between(OAK, (x, 0.0, 1.43), (x, 0.075, 1.47), 0.012, segs=6, seed=seed + 4 + i))
    def lean(ps, x, top):
        for p in ps:
            p.rot(-8, "X").move(x, 0.055, 0.0)
        return ps
    parts += lean([p.rot(6, "Y") for p in tool_shovel(seed=seed + 10)], -0.42, 1.1)
    parts += lean([p.rot(-5, "Y") for p in tool_fork(L=1.48, seed=seed + 20)], 0.05, 1.48)
    parts += lean([p.rot(4, "Y") for p in tool_rake(L=1.45, seed=seed + 30)], 0.38, 1.45)
    parts += [p.rot(-20, "Y").move(-0.62, 0.06, 1.3) for p in tool_saw(seed=seed + 40)]
    rope = []
    for k in range(5):
        a = np.linspace(0, 2 * math.pi, 25)
        rr = 0.11 + 0.006 * k
        rope.append(wire("rope", np.stack([rr * np.cos(a) * 0.95 + 0.62, np.full(25, 0.075 + 0.004 * (k % 2)), 1.33 + rr * np.sin(a) * 1.2 - 0.12], 1), 0.009, segs=5, n_lo=13, n_hi=90, seed=seed + 50 + k, up=(0, 1, 0), caps=False))
    parts += rope
    return parts


# ---- banners and washing ---------------------------------------------------------------------------------------------

@piece("banner_pole", size=1024, cage=0.015, ray=0.05)
def banner_pole(seed=8230):
    """A turned pole with an iron ferrule and cap, an arm with a brace, and House Thorne's banner (three white thorns,
    points up, on deep green) hanging from a batten, cut to a point."""
    parts = [pole(WOODW, (0, 0, 0.0), (0, 0, 3.95), 0.055, seed=seed, segs=10)]
    parts.append(solid("ironw", [(0.0, 0.0), (0.06, 0.0), (0.06, 0.3), (0.0, 0.3)], segs=10, seed=seed + 1))
    parts.append(solid("ironw", [(0.0, 3.9), (0.062, 3.9), (0.058, 3.95), (0.03, 4.0), (0.0, 4.0)], segs=10, seed=seed + 2))
    parts.append(beam_between(WOODW, (0.0, 0, 3.8), (1.0, 0, 3.8), 0.06, 0.06, seed=seed + 3, chamfer=0.012, chip=0.01))
    parts.append(beam_between(WOODW, (0.03, 0, 3.42), (0.38, 0, 3.78), 0.045, 0.045, up=(0, 1, 0), seed=seed + 4, chamfer=0.01, chip=0.008))
    wave = lambda x: 0.016 * np.sin(2 * math.pi * (x - 0.05) / 0.3 + 0.4) + 0.006 * np.sin(2 * math.pi * x / 0.11)
    z1, z0 = 3.72, 1.57
    parts.append(cloth_strip("thorne_green", 0.05, 0.95, z0, z1, t=0.008, wave=wave, nx_lo=10, seed=seed + 5,
                             taper=lambda u: np.where(u < 0.8, 1.0, 1 - (u - 0.8) / 0.2 * 0.97), res=0.01))
    parts.append(rod_between(WOODW, (0.03, 0, 3.73), (0.97, 0, 3.73), 0.014, segs=6, seed=seed + 6))
    for x in (0.12, 0.88):
        parts.append(wire("cord", [(x, 0, 3.74), (x, 0, 3.78)], 0.005, segs=4, n_lo=2, n_hi=6, seed=seed + 7, up=(1, 0, 0)))
    bend = lambda P: np.stack([np.zeros(len(P)), wave(P[:, 0]), np.zeros(len(P))], 1)
    for i, x in enumerate((0.27, 0.5, 0.73)):
        tp = thorn_poly(0.2, 0.5, bend=0.05)
        parts.append(relief("thorn_white", [(a + x, b + 2.56) for a, b in tp], 0.0015, (0, -0.0095, 0), (1, 0, 0), (0, 0, 1), res=0.004, seed=seed + 10 + i, bend=bend))
        parts.append(relief("thorn_white", [(-(a + x), b + 2.56) for a, b in tp][::-1], 0.0015, (0, 0.0095, 0), (-1, 0, 0), (0, 0, 1), res=0.004, seed=seed + 20 + i, bend=bend))
    return parts


@piece("laundry_line", size=1024, cage=0.02, ray=0.05)
def laundry_line(seed=8240):
    """Two posts and a line with the week's washing: a sheet, a blue shirt, a cloth, trousers and a second sheet."""
    parts = [post(WOODW, x, 0, 0.0, 2.2, 0.1, seed=seed + i) for i, x in enumerate((-2.5, 2.5))]
    xs = np.linspace(-2.47, 2.47, 40)
    parts.append(wire("rope", np.stack([xs, np.zeros(40), 2.05 - 0.03 * (1 - (xs / 2.47) ** 2)], 1), 0.007, segs=5, n_lo=9, n_hi=400, seed=seed + 2, up=(0, 0, 1)))
    for x in (-2.5, 2.5):
        parts.append(hoop("rope", 0.06, 2.03, 0.04, t=0.01, segs=8, seed=seed + 3).move(x, 0, 0))
    line_z = lambda x: 2.05 - 0.03 * (1 - (x / 2.47) ** 2) - 0.007
    items = [(-1.8, garment_sheet(seed + 10, mat="linen")), (-0.95, garment_shirt(seed + 20, mat="cloth_blue")),
             (-0.1, garment_cloth(seed + 30, mat="canvas")), (0.75, garment_trousers(seed + 40)),
             (1.75, garment_sheet(seed + 50, mat="linen", stripe="cloth_red"))]
    for x, ps in items:
        parts += [p.move(x, 0, line_z(x)) for p in ps]
    return parts
