"""Sheet 1: six staves and five wands. Carving is straight bands and plain lozenges only."""
from common import *


def carve(bands, lozenges, r, seed):
    """Engraved rings of straight line round the shaft at the given heights, and lozenges on the two flat sides."""
    def f(s, t, P, N, Lx, T):
        d = fbm(np.stack([P[:, 0] / 0.01, P[:, 1] / 0.06, P[:, 2] / 0.01], 1) + seed, seed, 3) * 0.0005
        y = P[:, 1]
        for b in bands:
            d = d - 0.002 * (1 - smooth(np.abs(y - b), 0.002, 0.0038))
        face = smooth(np.abs(N[:, 2]), 0.55, 0.8)
        for c, a in lozenges:
            m = np.abs(P[:, 0]) / (a * 0.55) + np.abs(y - c) / a
            d = d - 0.002 * (1 - smooth(m, 0.8, 1.0)) * face
        return d
    return f


@piece("staff_walking", size=2048, has_glow=False)
def staff_walking(seed=5000):
    """Walking staff, 1.60 m: a plain peeled pole."""
    L = 1.60
    return [shaft("staff", -L / 3, 2 * L / 3, 0.019, 0.016, seed, wob=0.009)]


@piece("staff_shod", size=2048, has_glow=False)
def staff_shod(seed=5010):
    """Shod staff, 1.70 m: an iron spike shoe on the foot."""
    L = 1.70
    y0 = -L / 3
    parts = [shaft("staff", y0 + 0.07, 2 * L / 3, 0.019, 0.017, seed, wob=0.005)]
    shoe = [(0.0, 0.0), (0.012, 0.035), (0.024, 0.075), (0.025, 0.1), (0.021, 0.105), (0.021, 0.16), (0.019, 0.16)]
    parts.append(along_y(lathe("iron_crude", shoe, segs=8, res=0.003, seed=seed + 1, rough=0.0008), y0))
    return parts


@piece("staff_forked", size=2048, has_glow=False)
def staff_forked(seed=5020):
    """Forked staff, 1.55 m: a branch's natural crotch, lashed with leather below the fork."""
    L = 1.55
    y0, yf = -L / 3, 2 * L / 3 - 0.36
    parts = [shaft("staff", y0, yf + 0.03, 0.02, 0.021, seed, wob=0.012, knob=0.12)]
    for k, (sx, top, lean) in enumerate(((-1, 0.36, 0.075), (1, 0.3, 0.095))):
        pts = [(0, yf - 0.02, 0), (sx * lean * 0.45, yf + top * 0.3, 0.004 * sx), (sx * lean * 0.85, yf + top * 0.65, 0), (sx * lean, yf + top, -0.004 * sx)]
        n = 9
        u = np.linspace(0, 1, n)
        px = np.interp(u, [0, 0.3, 0.65, 1], [p[0] for p in pts])
        py = np.interp(u, [0, 0.3, 0.65, 1], [p[1] for p in pts])
        rad = np.interp(u, [0, 0.9, 1.0], [0.016, 0.009, 0.004]) / 0.016
        parts.append(swept("staff", py, px, rad, rad, mk.circle_profile(0.016, 7), seed + 3 + k, n_hi=120, sharp=80.0, prof_hi=mk.circle_profile(0.016, 32)))
    parts.append(grip("leather_dark", "cross", yf - 0.16, yf - 0.03, 0.026, seed + 8, swell=1.04))
    parts.append(beam_between("staff", (0.012, yf - 0.3, 0), (0.045, yf - 0.26, 0.004), 0.012, 0.012, seed=seed + 9, chamfer=0.003, stations=3, wander=0.002, facet=0.001, chip=0.001, res=0.003, taper=0.5))
    return parts


@piece("staff_wrapped", size=2048, has_glow=False)
def staff_wrapped(seed=5030):
    """Wrapped staff, 1.65 m: a long leather grip section with stitched ends."""
    L = 1.65
    parts = [shaft("staff", -L / 3, 2 * L / 3, 0.019, 0.017, seed, wob=0.004)]
    parts.append(grip("leather_dark", "cross", 0.3, 0.72, 0.0225, seed + 1, swell=1.02))
    for k, y in enumerate((0.3, 0.72)):
        parts.append(band("leather", y, 0.0225, 0.022, seed + 2 + k, lip=0.0018))
    return parts


@piece("staff_carved", size=2048, has_glow=False)
def staff_carved(seed=5040):
    """Carved staff, 1.75 m: a club-shaped head, groups of engraved bands and rows of plain lozenges."""
    L = 1.75
    y0, y1 = -L / 3, 2 * L / 3
    bands = [y1 - 0.1 - 0.018 * i for i in range(4)] + [0.6 + 0.018 * i for i in range(7)] + [0.3, 0.318] + [-0.2, -0.182]
    loz = [(y1 - 0.22 - 0.06 * i, 0.02) for i in range(3)] + [(0.36 + 0.06 * i, 0.02) for i in range(4)] + [(-0.1 + 0.07 * i, 0.02) for i in range(3)]
    return [shaft("staff", y0, y1, 0.018, 0.018, seed, wob=0.002, knob=0.02, n=16, n_hi=1500, hi_segs=120, disp=carve(bands, loz, 0.018, seed),
                  swell=[(0, 1.0), (0.82, 1.0), (0.93, 1.25), (1.0, 1.1)])]


@piece("staff_ornate", size=2048, cage=0.003, ray=0.009)
def staff_ornate(seed=5050):
    """Ornate staff, 1.80 m: dark shaft, bronze bands and pointed shoe, and a claw-prong head holding one amber gem."""
    L = 1.80
    y0, y1 = -0.75, L - 0.75 - 0.09
    parts = [shaft("wand", y0 + 0.05, y1, 0.018, 0.018, seed, wob=0.001, knob=0.02, n=10)]
    shoe = [(0.0, 0.0), (0.014, 0.03), (0.022, 0.06), (0.0225, 0.1), (0.019, 0.1)]
    parts.append(along_y(lathe("bronze", shoe, segs=8, res=0.003, seed=seed + 1, rough=0.0004), y0))
    for k, y in enumerate((y0 + 0.14, -0.12, 0.14, 0.5)):
        parts.append(band("bronze", y, 0.019, 0.03 if k in (1, 2) else 0.018, seed + 2 + k, lip=0.003))
    parts.append(grip("leather_dark", "cross", -0.1, 0.12, 0.021, seed + 8, swell=1.02))
    head = [(0.019, -0.06), (0.024, -0.055), (0.025, -0.03), (0.021, -0.02), (0.021, -0.008), (0.026, 0.0), (0.018, 0.006), (0.0, 0.006)]
    parts.append(along_y(lathe("bronze", head, segs=8, res=0.002, seed=seed + 10, rough=0.0004), y1))
    parts += prong_gem("amber", y1 + 0.006, 0.021, 0.085, 0.022, seed + 20)
    return parts


# ----------------------------------------------------------------------------------------------------------------------
WB = 0.07      # a wand's grip centre is this far from its butt


@piece("wand_bone", size=512, cage=0.006, ray=0.02, has_glow=False)
def wand_bone(seed=5100):
    """Bone wand, 0.30 m: knobbly, with a few plain straight notches."""
    L = 0.30
    notch = carve([0.02 + 0.008 * i for i in range(4)], [], 0.007, seed)
    return [shaft("bone", -WB, L - WB, 0.0075, 0.006, seed, wob=0.0015, knob=0.14, n=14, disp=notch, segs=7)]


@piece("wand_wood", size=512, cage=0.006, ray=0.02, has_glow=False)
def wand_wood(seed=5110):
    """Wooden wand, 0.32 m: a dark twig, lightly shaped."""
    L = 0.32
    return [shaft("wand", -WB, L - WB, 0.0075, 0.0055, seed, wob=0.002, knob=0.12, n=12, segs=7)]


def wand_cap(y, r, h, seed, up=True):
    prof = [(r, 0.0), (r + 0.0025, 0.002), (r + 0.0025, h * 0.3), (r + 0.001, h * 0.36), (r + 0.001, h * 0.8), (r + 0.003, h * 0.86), (r + 0.003, h), (0.0, h)]
    p = lathe("bronze", prof, segs=8, res=0.001, seed=seed, rough=0.0002)
    if not up:
        p.rot(180, "X")
    return along_y(p, y)


@piece("wand_brass", size=512, cage=0.006, ray=0.02, has_glow=False)
def wand_brass(seed=5120):
    """Brass-capped wand, 0.30 m."""
    L = 0.30
    parts = [shaft("wand", -WB + 0.01, L - WB - 0.01, 0.0065, 0.006, seed, wob=0.0005, knob=0.03, n=8, segs=7)]
    parts.append(wand_cap(L - WB - 0.03, 0.0062, 0.03, seed + 1))
    parts.append(wand_cap(-WB + 0.03, 0.0068, 0.03, seed + 2, up=False))
    return parts


@piece("wand_gem", size=512, cage=0.0025, ray=0.008)
def wand_gem(seed=5130):
    """Gem-tipped wand, 0.33 m: an emerald in four prongs."""
    L = 0.33
    yt = L - WB - 0.03
    parts = [shaft("wand", -WB, yt, 0.007, 0.006, seed, wob=0.0012, knob=0.08, n=10, segs=7)]
    parts.append(band("bronze", yt - 0.008, 0.0062, 0.018, seed + 1, lip=0.002))
    parts += prong_gem("green", yt + 0.002, 0.0075, 0.028, 0.0085, seed + 5)
    return parts


@piece("wand_ornate", size=512, cage=0.0025, ray=0.008)
def wand_ornate(seed=5140):
    """Ornate wand, 0.35 m: bronze butt cap and bands, a ruby in four prongs."""
    L = 0.35
    yt = L - WB - 0.03
    parts = [shaft("wand", -WB + 0.01, yt, 0.007, 0.0065, seed, wob=0.0005, knob=0.04, n=10, segs=7)]
    parts.append(wand_cap(-WB + 0.03, 0.007, 0.03, seed + 1, up=False))
    for k, y in enumerate((0.03, yt - 0.05, yt - 0.01)):
        parts.append(band("bronze", y, 0.0068, 0.014 if k else 0.02, seed + 2 + k, lip=0.002))
    parts += prong_gem("red", yt + 0.002, 0.0078, 0.03, 0.009, seed + 8)
    return parts
