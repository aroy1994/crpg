"""Life: the 7 moving props of V-1 (old builder: Tools/Blender/build_town_life.py), rebuilt with their names, sizes and
pivots: the sign board's origin is its hinge at the arm (it hangs below), each garment's origin is its pegs on the line.
Front faces -Y."""
from common import *

ARM_REACH, ARM_HEIGHT, ROPE_HEIGHT = 1.15, 2.45, 2.05


def T(**o):
    d = dict(size=1024, cage=0.03, ray=0.08); d.update(o); return d


def C(**o):
    """Cloth: thin, both faces baked; small cage so the front and back don't pick each other up."""
    d = dict(size=512, cage=0.02, ray=0.045, ground_ao=False); d.update(o); return d


@piece("hanging_sign_frame", **T())
def hanging_sign_frame(seed=8300):
    """The still part of a hanging sign: a hewn post with a capped top, an arm with a brace and an iron strap at the
    joint, two iron staples under the arm for the board's chains."""
    parts = [post(WOODW, 0, 0, 0.0, 2.64, 0.16, seed=seed)]
    parts.append(solid(WOODW, [(0.0, 0.0), (0.11, 0.0), (0.1, 0.03), (0.0, 0.07)], segs=4, seed=seed + 1).rot(45, "Z").move(0, 0, 2.63))
    parts.append(beam_between(WOODW, (-0.06, 0, ARM_HEIGHT), (1.53, 0, ARM_HEIGHT), 0.11, 0.12, seed=seed + 2, chamfer=0.02, chip=0.014))
    parts.append(beam_between(WOODW, (0.05, 0, 1.93), (0.56, 0, 2.4), 0.07, 0.07, up=(0, 1, 0), seed=seed + 3, chamfer=0.012, chip=0.01))
    # iron strap round the post-and-arm joint
    for z in (ARM_HEIGHT,):
        pts = [(-0.085, -0.085, z), (0.085, -0.085, z), (0.085, 0.085, z), (-0.085, 0.085, z), (-0.085, -0.085, z)]
        parts.append(strap("ironw", pts, 0.05, 0.005, n_lo=5, up=(0, 0, 1), seed=seed + 4, caps=False))
    for i, x in enumerate((ARM_REACH - 0.3, ARM_REACH + 0.3)):
        parts.append(wire("ironw", [(x - 0.022, 0, ARM_HEIGHT - 0.05), (x - 0.022, 0, ARM_HEIGHT - 0.085), (x, 0, ARM_HEIGHT - 0.1),
                                     (x + 0.022, 0, ARM_HEIGHT - 0.085), (x + 0.022, 0, ARM_HEIGHT - 0.05)], 0.007, segs=5, n_lo=5, n_hi=30, seed=seed + 5 + i, up=(0, 1, 0)))
    parts.append(solid(WOODW, [(0.0, 0.0), (0.06, 0.0), (0.055, 0.02), (0.0, 0.025)], segs=6, seed=seed + 8).rot(90, "Y").move(1.53, 0, ARM_HEIGHT))
    return parts


def _bar_poly(a, b, w):
    a = np.array(a, float); b = np.array(b, float); d = (b - a) / np.linalg.norm(b - a); n = np.array([-d[1], d[0]]) * w / 2
    return [tuple(a - n), tuple(b - n), tuple(b + n), tuple(a + n)]


def _pick_and_shovel():
    """The Diggings' mark painted on the old board, redrawn: a pick and a shovel crossed (outlines in the board's
    plane, a = x, b = z)."""
    shapes = []
    # pick: handle low-left to high-right, the curved head across its top end
    h0, h1 = np.array([-0.2, -0.74]), np.array([0.15, -0.37])
    shapes.append(_bar_poly(h0, h1, 0.032))
    d = (h1 - h0) / np.linalg.norm(h1 - h0); n = np.array([-d[1], d[0]])
    t = np.linspace(-1, 1, 11)
    top = [tuple(h1 + d * 0.012 + n * 0.15 * s - d * 0.05 * s * s) for s in t]
    th = 0.018 + 0.022 * (1 - t ** 2)
    bot = [tuple(h1 + d * 0.012 + n * 0.15 * s - d * 0.05 * s * s - d * k) for s, k in zip(t[::-1], th[::-1])]
    shapes.append(top + bot[1:-1])
    # shovel: handle high-left to low-right with a T grip, blade at the low end
    s0, s1 = np.array([-0.15, -0.36]), np.array([0.12, -0.63])
    shapes.append(_bar_poly(s0, s1, 0.028))
    e = (s1 - s0) / np.linalg.norm(s1 - s0); m = np.array([-e[1], e[0]])
    shapes.append(_bar_poly(s0 - m * 0.05, s0 + m * 0.05, 0.026))
    b0 = s1 - e * 0.01
    blade = [b0 + m * 0.055, b0 + e * 0.12 + m * 0.05, b0 + e * 0.17, b0 + e * 0.12 - m * 0.05, b0 - m * 0.055]
    shapes.append([tuple(p) for p in blade])
    return shapes


@piece("hanging_sign_board", **T(size=512, cage=0.012, ray=0.03, ground_ao=False))
def hanging_sign_board(seed=8310):
    """Hangs below its origin (the hinge at the arm): two short iron chains, then a framed board with a cream panel
    and the crossed pick and shovel painted on both faces. No lettering."""
    parts = []
    for i, x in enumerate((-0.3, 0.3)):
        parts += chain((x, 0, -0.005), (x, 0, -0.2), link=0.042, wire_r=0.0055, seed=seed + 10 * i)
        parts.append(wire("ironw", [(x - 0.018, 0, -0.205), (x - 0.02, 0, -0.23), (x + 0.02, 0, -0.23), (x + 0.018, 0, -0.205)], 0.006, segs=4, n_lo=4, n_hi=20, seed=seed + 5 + i, up=(0, 1, 0)))
    parts.append(beam_between(WOODW, (-0.42, 0, -0.52), (0.42, 0, -0.52), 0.04, 0.54, up=(0, 0, 1), seed=seed + 20, chamfer=0.006, chip=0.0015, facet=0.0008))
    for i, (a, b) in enumerate((((-0.45, -0.24), (0.45, -0.24)), ((-0.45, -0.8), (0.45, -0.8)))):
        parts.append(beam_between(WOODW, (a[0], 0, a[1]), (b[0], 0, b[1]), 0.07, 0.045, up=(0, 0, 1), seed=seed + 21 + i, chamfer=0.01, chip=0.006, facet=0.003))
    for i, x in enumerate((-0.428, 0.428)):
        parts.append(beam_between(WOODW, (x, 0, -0.78), (x, 0, -0.26), 0.07, 0.044, up=(1, 0, 0), seed=seed + 23 + i, chamfer=0.01, chip=0.006, facet=0.003))
    panel = [(-0.38, -0.765), (0.38, -0.765), (0.38, -0.275), (-0.38, -0.275)]
    for side in (-1, 1):
        y = side * (0.02 + 0.0025)
        xd = (1, 0, 0) if side < 0 else (-1, 0, 0)
        flip = (lambda P: P) if side < 0 else (lambda P: [(-a, b) for a, b in P][::-1])
        parts.append(relief("paint_cream", flip(panel), 0.0006, (0, y, 0), xd, (0, 0, 1), res=0.01, seed=seed + 30 + side))
        for k, sh in enumerate(_pick_and_shovel()):
            parts.append(relief("paint_dark", flip(sh), 0.0012, (0, y, 0), xd, (0, 0, 1), res=0.004, seed=seed + 40 + k + 10 * side))
    return parts


@piece("washing_posts", **T())
def washing_posts(seed=8320):
    """Two posts and a taut line at 2.05 m, tied round each post (the garments hang from it)."""
    parts = [post(WOODW, x, 0, 0.0, 2.2, 0.1, seed=seed + i) for i, x in enumerate((-2.5, 2.5))]
    for i, x in enumerate((-2.5, 2.5)):
        parts.append(solid(WOODW, [(0.0, 0.0), (0.072, 0.0), (0.05, 0.025), (0.0, 0.03)], segs=4, seed=seed + 2 + i).rot(45, "Z").move(x, 0, 2.195))
    xs = np.linspace(-2.45, 2.45, 30)
    parts.append(wire("rope", np.stack([xs, np.zeros(30), ROPE_HEIGHT - 0.012 * (1 - (xs / 2.45) ** 2)], 1), 0.007, segs=5, n_lo=7, n_hi=400, seed=seed + 4, up=(0, 0, 1)))
    for i, x in enumerate((-2.5, 2.5)):
        parts.append(hoop("rope", 0.058, ROPE_HEIGHT - 0.025, 0.045, t=0.01, segs=8, seed=seed + 5 + i).move(x, 0, 0))
    return parts


@piece("washing_shirt", **C())
def washing_shirt(seed=8330):
    return garment_shirt(seed, mat="linen")


@piece("washing_sheet", **C())
def washing_sheet(seed=8340):
    return garment_sheet(seed, mat="canvas", stripe="cloth_blue")


@piece("washing_trousers", **C())
def washing_trousers(seed=8350):
    return garment_trousers(seed, mat="cloth_brown")


@piece("washing_cloth_red", **C())
def washing_cloth_red(seed=8360):
    return garment_cloth(seed, mat="cloth_red")
