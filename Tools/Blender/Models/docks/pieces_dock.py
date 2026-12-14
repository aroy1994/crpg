"""Sheet A: dock decks, piles, steps, bollard, crane, berth and a rowing boat. Water and banks are not modelled."""
from common import *


@piece("dock_deck")
def deck(seed=1):
    """2 x 2 m of deck: thirteen planks on three beams. Pivot at the centre of its underside; the surface is 0.26 m up."""
    parts = planking(-1.0, 1.0, -1.0, 1.0, seed, nails=(-0.8, 0.0, 0.8))
    for k, y in enumerate((-0.8, 0.0, 0.8)):
        parts.append(beam_between(WET, (-1.0, y, BEAM / 2), (1.0, y, BEAM / 2), 0.16, BEAM, seed=seed + 40 + k, chamfer=0.018, stations=3, wander=0.003))
    return parts


@piece("dock_pile", size=1024)
def pile_tall(seed=11):
    """Pier post: 0.3 m round, 2.5 m above its pivot (the water line), with an iron strap. It goes 1 m below the pivot."""
    return pile(2.5, seed, strap=1.55)


@piece("dock_pile_short", size=1024)
def pile_short(seed=15):
    """A pile cut off flat to carry a deck: 1.0 m above the water-line pivot. Set the deck's pivot at its top."""
    return pile(1.0, seed, dome=False)


@piece("dock_steps")
def steps(seed=21):
    """Five treads down 1.0 m, 1.2 m wide, descending toward -Y from the deck surface (z = 1.0) to z = 0.
    Pivot at the centre of the footprint at the foot."""
    rise, run = 0.2, 0.27
    parts = []
    L = 5 * run
    for k in range(5):
        y = -L / 2 + (k + 0.5) * run
        z = (k + 1) * rise - 0.2 + 0.2
        parts.append(beam_between(PLANK, (-0.6, y, (k + 1) * rise - 0.03), (0.6, y, (k + 1) * rise - 0.03), run + 0.03, 0.06, seed=seed + k, chamfer=0.012, stations=2, wander=0))
        for x in (-0.5, 0.5):
            parts.append(nail((x, y, (k + 1) * rise), (0, 0, 1), seed + k))
    for k, x in enumerate((-0.57, 0.57)):
        parts.append(beam_between(WET, (x, -L / 2 - 0.12, -0.02), (x, L / 2 + 0.05, 1.0 - 0.1), 0.07, 0.26, seed=seed + 10 + k, **TB))
    for k, x in enumerate((-0.57, 0.57)):
        parts.append(beam_between(WET, (x, L / 2 - 0.02, -0.6), (x, L / 2 - 0.02, 0.78), 0.12, 0.12, up=(0, 1, 0), seed=seed + 20 + k, **TB))
    parts.append(beam_between(WET, (-0.57, L / 2 - 0.02, 0.35), (0.57, L / 2 - 0.02, 0.35), 0.06, 0.1, seed=seed + 30, **TB))
    return parts


@piece("dock_bollard", size=1024)
def bollard(seed=31):
    """Mooring bollard, 0.3 m thick, 0.8 m high, with hemp rope wound round it. Pivot at the deck surface."""
    parts = pile(0.8, seed, deep=0.3, strap=0.12)
    parts += rope_wrap(0.15, 0.34, 0.58, seed + 5, rr=0.024)
    return parts


@piece("dock_crane")
def crane(seed=41):
    """Small dock crane: a 2.8 m post on crossed sole beams, a 2.0 m jib toward +X, a block, rope and iron hook."""
    parts = [beam_between(WET, (-0.8, 0, 0.09), (0.8, 0, 0.09), 0.2, 0.18, seed=seed, chamfer=0.018, stations=3, wander=0.003),
             beam_between(WET, (0, -0.8, 0.09), (0, 0.8, 0.09), 0.2, 0.18, seed=seed + 1, chamfer=0.018, stations=3, wander=0.003),
             beam_between(WET, (0, 0, 0.18), (0, 0, 2.8), 0.22, 0.22, up=(0, 1, 0), seed=seed + 2, chamfer=0.02, stations=3, wander=0.004)]
    for k, (dx, dy) in enumerate(((1, 0), (-1, 0), (0, 1), (0, -1))):
        parts.append(beam_between(PLANK, (dx * 0.68, dy * 0.68, 0.18), (dx * 0.1, dy * 0.1, 0.95), 0.09, 0.09, up=(-dy, dx, 0), seed=seed + 3 + k, **TB))
    parts.append(beam_between(WET, (-0.35, 0, 2.52), (2.0, 0, 2.72), 0.14, 0.18, up=(0, 0, 1), seed=seed + 8, chamfer=0.016, stations=3, wander=0.003))
    parts.append(beam_between(PLANK, (0.08, 0, 1.5), (1.15, 0, 2.55), 0.1, 0.12, up=(0, 1, 0), seed=seed + 9, **TB))
    for k, z in enumerate((1.5, 2.5)):
        parts.append(beam_between(IRON, (0.0, -0.118, z - 0.12), (0.0, -0.118, z + 0.12), 0.05, 0.01, up=(0, -1, 0), seed=seed + 10 + k, chamfer=0.002, stations=2, wander=0, facet=0.0006, chip=0.001, res=0.005))
        parts.append(nail((0.0, -0.124, z), (0, -1, 0), seed + k, r=0.014))
    # block, rope and hook at the jib's end
    xb = 1.88
    parts.append(box_part(PLANK, 0.07, 0.11, 0.2, chamfer=0.012, seed=seed + 12).move(xb, 0, 2.36))
    parts.append(tube_path(ROPE, np.array([(xb, 0, 2.62), (xb, 0, 2.55)]), 0.014, segs=5, res=0.006, seed=seed + 13))
    parts.append(tube_path(ROPE, np.array([(xb, 0, 2.37), (xb + 0.004, 0.002, 1.8), (xb, 0, 1.3)]), 0.014, segs=5, res=0.006, seed=seed + 14, up=(0, 1, 0)))
    a = np.linspace(math.pi * 0.5, math.pi * 1.9, 9)
    hook = [(xb, 0, 1.3), (xb, 0, 1.2)] + [(xb + 0.055 * np.cos(t) + 0.0, 0, 1.145 + 0.055 * np.sin(t)) for t in a]
    parts.append(tube_path(IRON, np.array(hook), 0.012, segs=5, res=0.005, seed=seed + 15, up=(0, 1, 0)))
    return parts


@piece("dock_berth")
def berth(seed=51):
    """Rowing-boat berth: two 4 m finger decks 0.8 m wide with a 1.6 m slip between, joined at the +X end, on eight
    piles. Pivot at the centre, at the underside of the deck beams (same level as dock_deck)."""
    parts = []
    for k, s in enumerate((-1, 1)):
        y0, y1 = (-1.6, -0.8) if s < 0 else (0.8, 1.6)
        parts += planking(-2.0, 1.2, y0, y1, seed + 40 * k, nails=((y0 + 0.12), (y1 - 0.12)))
        for j, y in enumerate((y0 + 0.12, y1 - 0.12)):
            parts.append(beam_between(WET, (-2.0, y, BEAM / 2), (2.0, y, BEAM / 2), 0.14, BEAM, seed=seed + 90 + 2 * k + j, chamfer=0.018, stations=3, wander=0.003))
        for j, x in enumerate((-1.85, -0.3, 1.25, 1.85)):
            tall = j in (0, 3)
            parts += pile(1.0 if tall else 0.0, seed + 100 + 4 * k + j, x=x, y=s * (1.6 - 0.02) if tall else s * 1.2, r=0.13, deep=1.8, dome=tall)
    parts += planking(1.2, 2.0, -1.6, 1.6, seed + 200, nails=(-1.48, -0.92, 0.92, 1.48))
    parts.append(beam_between(WET, (1.9, -0.9, BEAM / 2), (1.9, 0.9, BEAM / 2), 0.14, BEAM, seed=seed + 210, chamfer=0.018, stations=3, wander=0.003))
    parts += rope_wrap(0.13, 0.45, 0.6, seed + 220, x=-1.85, y=-1.58, rr=0.022)
    return parts


@piece("dock_rowboat")
def rowboat(seed=61):
    """A 3.5 m clinker rowing boat, bow toward +X, with two thwarts and a pair of oars. No name, flag or symbol.
    Pivot at the water line amidships: the keel is 0.15 m below it."""
    half, depth, th = 0.6, 0.42, 0.035
    outer = [(-1.0, 0.0), (-0.95, -0.45), (-0.7, -0.82), (-0.22, -1.0), (0.22, -1.0), (0.7, -0.82), (0.95, -0.45), (1.0, 0.0)]
    prof = [(x * half, z * depth) for x, z in outer]
    prof += [(x * (half - th) , z * (depth - th)) for x, z in outer[::-1]]
    prof = np.array(prof)[::-1].copy()
    def stations(n):
        u = np.linspace(0, 1, n)
        sc = np.interp(u, [0, 0.12, 0.3, 0.55, 0.75, 0.9, 1.0], [0.7, 0.88, 1.0, 1.0, 0.8, 0.45, 0.06])
        zz = 0.27 + 0.14 * (2 * u - 1) ** 2
        return np.stack([-1.75 + 3.5 * u, np.zeros(n), zz], 1), sc
    pl, sl = stations(11)
    ph, sh = stations(120)
    def strakes(s, t, P, N, L, T):
        return 0.006 * ((t / 0.118) % 1.0) - 0.003 + fbm(np.stack([s / 0.2, t / 0.04, np.zeros_like(s)], 1) + seed, seed, 3) * 0.0015
    prof_h = mk.resample(prof, 0.01, closed=True)
    parts = [mk.sweep("boat", pl, prof, ph, prof_h, up=(0, 0, 1), caps=False, disp=strakes, scale_lo=sl, scale_hi=sh, seed=seed)]
    # transom, stem post, keel
    zt = pl[0][2]
    tr = [(-1.75, x * half * 0.7, zt + z * depth * 0.7) for x, z in outer]
    pat = surf.planks(seed + 1, bw=0.14)
    parts.append(poly_panel("boat", tr[::-1], (0, 1, 0), pat, res=0.008))
    parts.append(poly_panel("boat", [(x + 0.03, y, z) for x, y, z in tr], (0, 1, 0), pat, res=0.008, uv0=(2, 0)))
    parts.append(beam_between(WET, (1.72, 0, pl[-1][2] - 0.1), (1.8, 0, pl[-1][2] + 0.1), 0.05, 0.07, up=(0, 1, 0), seed=seed + 2, **TB))
    parts.append(beam_between(WET, (-1.7, 0, -0.155), (1.1, 0, -0.155), 0.04, 0.05, seed=seed + 3, chamfer=0.008, stations=4, wander=0, bow=-0.012))
    # thwarts and a stern seat
    for k, (x, sc) in enumerate(((-0.45, 1.0), (0.55, 0.92), (-1.45, 0.82))):
        z = 0.27 + 0.14 * ((x + 1.75) / 3.5 * 2 - 1) ** 2 - 0.13
        w = (half - th) * sc * 0.97
        parts.append(beam_between(PLANK, (x, -w, z), (x, w, z), 0.2 if k < 2 else 0.3, 0.03, seed=seed + 5 + k, chamfer=0.008, stations=2, wander=0))
    # oars lying on the thwarts
    for k, s in enumerate((-1, 1)):
        y = s * 0.2
        parts.append(rod_between(PLANK, (-1.3, y, 0.19), (0.55, y * 0.9, 0.2), 0.02, segs=6, rough=0.002, seed=seed + 10 + k))
        parts.append(beam_between(PLANK, (0.55, y * 0.9, 0.2), (1.15, y * 0.6, 0.21), 0.11, 0.016, seed=seed + 12 + k, chamfer=0.005, stations=2, wander=0))
    return parts
