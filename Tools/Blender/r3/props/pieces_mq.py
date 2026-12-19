"""r3 Model queue (docs/world-objects.md "Model queue", MQ-2 to MQ-6) and the graveyard's lychgate and shrine
(TASKS.md FF-0, "For the owner" 3). Front faces -Y. Pivot on the base centre unless a docstring says otherwise.
Hinged leaves (shutter leaves, the field gate) pivot on the hinge line, so they swing about their own origin.
Glows: only the lamp_horn panes of the lantern post and the lychgate lamp (warm), on their own material slot."""
from common import *
from pieces_night import ground_trim
from pieces_camp import stone_face


def T(**o):
    d = dict(size=1024, cage=0.02, ray=0.06); d.update(o); return d


MIRROR_X = np.diag([-1.0, 1.0, 1.0, 1.0])


def mirror_x(parts):
    for p in parts:
        p.xf(MIRROR_X)
    return parts


def rot_z(parts, deg, about=(0.0, 0.0)):
    for p in parts:
        p.move(-about[0], -about[1], 0).rot(deg, "Z").move(about[0], about[1], 0)
    return parts


def nails(pts, face="-y", seed=0, mat="ironw", r=0.007):
    out = []
    for k, p in enumerate(pts):
        n = solid(mat, [(0.0, 0.0), (r, 0.0), (r * 0.93, 0.002), (0.0, 0.003)], segs=6, seed=seed + k, rough=0.0003)
        if face == "-y":
            n.rot(90, "X")
        elif face == "+y":
            n.rot(-90, "X")
        out.append(n.move(*p))
    return out


def key_parts(mat, L=0.16, seed=0):
    """St. Corvin's key standing in the XZ plane: a ring-shaped bow at the top, the shank, the bit at the foot (+X)."""
    rb, rw = 0.2 * L, 0.045 * L
    zc = L - rb - rw
    ring = [(rb * math.sin(a), 0.0, zc + rb * math.cos(a)) for a in np.linspace(0, 2 * math.pi, 17)]
    parts = [wire(mat, ring, rw, segs=6, n_lo=12, n_hi=40, seed=seed, up=(0, 1, 0))]
    parts.append(rod_between(mat, (0, 0, 0.04 * L), (0, 0, zc - rb + 0.3 * rw), 0.05 * L, segs=6, seed=seed + 1))
    parts.append(bx(mat, 0.16 * L, 0.06 * L, 0.2 * L, seed=seed + 2).move(0.08 * L, 0, 0.04 * L))
    parts.append(bx(mat, 0.06 * L, 0.065 * L, 0.06 * L, seed=seed + 3).move(0.13 * L, 0, 0.1 * L))
    return parts


# ---- MQ-2: shutters ----------------------------------------------------------------------------------------------------

def shutter_leaf(seed, W=0.5, H=1.2):
    """One ledged and braced shutter leaf, closed: hinge knuckles on the origin's vertical, the leaf running to +X,
    ledges, brace and strap hinges on its -Y (outer) face, the plain boards behind (board back at y = +0.051)."""
    parts = []
    t, yb, yl = 0.024, 0.039, 0.015
    n = 3
    for k in range(n):
        x = 0.02 + (k + 0.5) * (W - 0.02) / n
        parts.append(plank(WOODW, (x, yb, 0.0), (x, yb, H), (W - 0.02) / n - 0.0015, t, up=(0, 1, 0), seed=seed + k, chip=0.006))
    for i, z in enumerate((0.22, 0.98)):
        parts.append(beam_between(WOODW, (0.04, yl, z), (W - 0.03, yl, z), 0.11, 0.024, up=(0, 1, 0), seed=seed + 5 + i, chamfer=0.006, chip=0.006))
        parts.append(strap("ironw", [(-0.004, 0.0, z), (0.64 * W, 0.0, z)], 0.042, 0.005, n_lo=2, up=(0, 1, 0), seed=seed + 8 + i))
        parts.append(rod_between("ironw", (0, 0, z - 0.055), (0, 0, z + 0.055), 0.013, segs=8, seed=seed + 10 + i))
        parts += nails([(x, -0.003, z) for x in (0.07, 0.17, 0.27)], "-y", seed + 12 + 4 * i)
    a, b = np.array([0.075, yl + 0.004, 0.29]), np.array([W - 0.075, yl + 0.004, 0.91])     # butts into the ledges, a hair behind them
    parts.append(beam_between(WOODW, tuple(a), tuple(b), 0.085, 0.022, up=(0, 1, 0), seed=seed + 20, chamfer=0.006, chip=0.006))
    parts.append(rod_between("ironw", (W - 0.06, -0.004, 0.6), (W - 0.06, -0.004, 0.66), 0.006, segs=6, seed=seed + 21))   # catch pin
    return parts


@piece("house_shutter_leaf_l", "mq", **T(size=1024))
def house_shutter_leaf_l(seed=14000):
    """The left leaf of the 1.0 x 1.2 m window's pair, closed, 0.5 x 1.2 m. Pivot: the hinge line at the sill (the
    knuckles' axis); the leaf runs toward +X, so rotating it -180 deg about Z folds it back flat on the wall."""
    return shutter_leaf(seed)


@piece("house_shutter_leaf_r", "mq", **T(size=1024))
def house_shutter_leaf_r(seed=14030):
    """The right leaf, the left one's mirror: the leaf runs toward -X from its hinge line; +180 deg opens it."""
    return mirror_x(shutter_leaf(seed))


@piece("house_shutters_open", "mq", **T(size=1024))
def house_shutters_open(seed=14060):
    """MQ-2: the pair folded back flat against the wall either side of the 1.0 x 1.2 m window, plain faces out, held by
    iron shutter dogs. Same origin as house_shutters (window centre, sill height); the wall face is y = 0 and the
    hinge pins run into it at x = +/-0.5. The swinging leaves are house_shutter_leaf_l / _r."""
    left = rot_z(shutter_leaf(seed), 180.0)
    for p in left:
        p.move(-0.5, 0, 0)
    right = rot_z(mirror_x(shutter_leaf(seed + 30)), 180.0)
    for p in right:
        p.move(0.5, 0, 0)
    parts = left + right
    for i, s in enumerate((-1, 1)):
        for j, z in enumerate((0.22, 0.98)):
            parts.append(rod_between("ironw", (0.5 * s, 0.0, z), (0.5 * s, 0.05, z), 0.008, segs=6, seed=seed + 60 + 2 * i + j))
        parts.append(strap("ironw", [(1.075 * s, 0.03, 0.56), (1.075 * s, -0.062, 0.56), (0.985 * s, -0.062, 0.6)], 0.03, 0.006,
                           n_lo=3, up=(0, 0, 1), seed=seed + 70 + i))
    return parts


# ---- MQ-3: lantern post -----------------------------------------------------------------------------------------------

def lantern(seed, s=1.0, base=True):
    """A square iron street lantern standing on z = 0: four horn panes (lamp_horn, the only glow), corner bars, a
    pyramid hood and a brass finial. 0.24 m square at s = 1."""
    parts = []
    a, h = 0.11 * s, 0.34 * s
    if base:
        parts.append(bx("ironw", 0.25 * s, 0.25 * s, 0.03 * s, seed=seed))
    for i, (x, y) in enumerate([(-a, -a), (a, -a), (a, a), (-a, a)]):
        parts.append(rod_between("ironw", (x, y, 0.02 * s), (x, y, h), 0.011 * s, segs=6, seed=seed + 1 + i))
    for j, z in enumerate((0.04 * s, h - 0.015 * s)):
        for i, (p0, p1) in enumerate([((-a, -a), (a, -a)), ((a, -a), (a, a)), ((a, a), (-a, a)), ((-a, a), (-a, -a))]):
            parts.append(rod_between("ironw", (p0[0], p0[1], z), (p1[0], p1[1], z), 0.009 * s, segs=5, seed=seed + 6 + 4 * j + i))
    for i, (c, up) in enumerate([((0, -a + 0.004 * s), (0, 1, 0)), ((0, a - 0.004 * s), (0, 1, 0)), ((-a + 0.004 * s, 0), (1, 0, 0)), ((a - 0.004 * s, 0), (1, 0, 0))]):
        parts.append(plank("lamp_horn", (c[0], c[1], 0.035 * s), (c[0], c[1], h - 0.01 * s), 2 * a - 0.012 * s, 0.005 * s, up=up, seed=seed + 20 + i, chip=0.0))
    parts.append(solid("ironw", [(0.0, 0.0), (0.185 * s, 0.0), (0.185 * s, 0.018 * s), (0.05 * s, 0.13 * s), (0.0, 0.14 * s)], segs=4,
                       seed=seed + 30, rough=0.0008).rot(45, "Z").move(0, 0, h - 0.005 * s))
    parts.append(solid("cbrass", [(0.0, 0.0), (0.034 * s, 0.0), (0.028 * s, 0.035 * s), (0.042 * s, 0.048 * s), (0.026 * s, 0.07 * s), (0.008 * s, 0.085 * s), (0.0, 0.088 * s)],
                       segs=10, seed=seed + 31, rough=0.0005).move(0, 0, h + 0.125 * s))
    parts.append(bx("cbrass", 0.03 * s, 0.012 * s, 0.05 * s, seed=seed + 32).move(a * 0.6, -a - 0.008 * s, 0.17 * s))      # door catch
    return parts


@piece("lantern_post", "mq", **T(size=1024, glow=True, glass_slot="lamp_horn"))
def lantern_post(seed=14100):
    """MQ-3: an oak street-lamp post with a square iron lantern on top and a cross-arm for the lamplighter's ladder.
    The four horn panes are on their own material slot (M_lantern_post_Glass): lit = emission on, dark = emission off.
    0.5 m wide (the arm), 2.6 m tall."""
    parts = [post(WOODW, 0, 0, 0.0, 2.02, 0.14, seed=seed)]
    parts.append(bx(WOODW, 0.22, 0.22, 0.28, ch=0.02, seed=seed + 1))
    parts.append(solid(WOODW, [(0.0, 0.0), (0.155, 0.0), (0.155, 0.02), (0.1, 0.06), (0.0, 0.06)], segs=4, seed=seed + 2).rot(45, "Z").move(0, 0, 0.27))
    parts.append(bx("ironw", 0.152, 0.152, 0.045, ch=0.004, seed=seed + 3).move(0, 0, 0.42))
    parts.append(bx("ironw", 0.152, 0.152, 0.045, ch=0.004, seed=seed + 4).move(0, 0, 1.9))
    parts.append(beam_between(WOODW, (-0.25, 0, 1.7), (0.25, 0, 1.7), 0.055, 0.06, seed=seed + 5, chamfer=0.008, chip=0.008))
    for i, s in enumerate((-1, 1)):
        parts.append(beam_between(WOODW, (0.06 * s, 0, 1.46), (0.2 * s, 0, 1.68), 0.04, 0.04, up=(0, 1, 0), seed=seed + 6 + i, chamfer=0.006))
    parts.append(bx("ironw", 0.26, 0.26, 0.03, seed=seed + 8).move(0, 0, 2.02))
    parts += [p.move(0, 0, 2.05) for p in lantern(seed + 20, 1.0, base=False)]
    return ground_trim(parts)


# ---- MQ-4: field gate -------------------------------------------------------------------------------------------------

@piece("field_gate_hinged", "mq", **T(size=1024))
def field_gate_hinged(seed=14200):
    """MQ-4: a five-bar oak field gate, 3.0 m long. Pivot: the hinge axis at the ground; the gate runs toward +X from
    the hanging stile, so it swings about its own origin. Iron strap hinges with eyes round the (absent) pintles on
    the axis, a diagonal brace from the heel's foot to the top rail, a short middle stile, a hook latch at the head.
    Bottom rail 0.12 m off the ground; no posts (the fence's posts hang it)."""
    parts = []
    parts.append(post(WOODW, 0.07, 0, 0.1, 1.22, 0.1, d=0.11, seed=seed))                   # heel (hanging stile)
    parts.append(post(WOODW, 2.95, 0, 0.12, 1.16, 0.07, d=0.08, seed=seed + 1))             # head (shutting stile)
    for i, z in enumerate((0.2, 0.4, 0.62, 0.86, 1.1)):
        w = 0.1 if i == 4 else 0.075
        parts.append(beam_between(WOODW, (0.08, 0, z), (2.97, 0, z), 0.035 if i < 4 else 0.06, w, up=(0, 0, 1), seed=seed + 2 + i, chamfer=0.008, chip=0.008))
    parts.append(beam_between(WOODW, (0.14, 0.032, 0.2), (1.47, 0.032, 1.1), 0.075, 0.03, up=(0, 1, 0), seed=seed + 10, chamfer=0.006, chip=0.008))
    parts.append(beam_between(WOODW, (1.5, 0.032, 0.17), (1.5, 0.032, 1.12), 0.07, 0.03, up=(0, 1, 0), seed=seed + 11, chamfer=0.006, chip=0.008))
    for i, (z, yo) in enumerate(((0.2, 0.021), (1.1, 0.034))):
        parts.append(strap("ironw", [(0.0, -yo, z), (0.55, -yo, z)], 0.04, 0.007, n_lo=2, up=(0, 1, 0), seed=seed + 20 + i))
        parts.append(strap("ironw", [(0.0, yo + (0.026 if i == 0 else 0.0), z), (0.3, yo + (0.026 if i == 0 else 0.0), z)], 0.04, 0.007, n_lo=2,
                           up=(0, 1, 0), seed=seed + 22 + i))
        parts.append(hoop("ironw", 0.024, z - 0.025, 0.05, t=0.008, segs=10, seed=seed + 24 + i))
        parts += nails([(x, -yo - 0.004, z) for x in (0.12, 0.3, 0.47)], "-y", seed + 30 + 4 * i)
    parts.append(rod_between("ironw", (2.985, 0, 0.98), (3.04, 0, 0.98), 0.01, segs=6, seed=seed + 40))
    parts.append(strap("ironw", [(2.93, -0.022, 0.94), (2.93, -0.022, 1.02)], 0.035, 0.006, n_lo=2, up=(0, 1, 0), seed=seed + 41))
    return parts


# ---- MQ-5: job board --------------------------------------------------------------------------------------------------

@piece("job_board", "mq", **T(size=1024))
def job_board(seed=14300):
    """MQ-5: the town's job board: a boarded panel between two oak posts under a little boarded gable roof, with
    papers and linen notices nailed up (blank: no text), a few torn stubs where old ones came down. 1.6 x 2.2 m."""
    parts = []
    for i, x in enumerate((-0.72, 0.72)):
        parts.append(post(WOODW, x, 0, 0.0, 2.05, 0.1, seed=seed + i))
        parts.append(post(WOODW, x, 0, 2.0, 2.16, 0.06, seed=seed + 2 + i))                    # king post under the ridge
    for k in range(5):
        z = 0.95 + (k + 0.5) * 0.18
        parts.append(plank(WOODW, (-0.68, 0.0, z), (0.68, 0.0, z), 0.176, 0.028, up=(0, 1, 0), seed=seed + 5 + k, chip=0.006))
    for i, z in enumerate((0.93, 1.87)):
        parts.append(beam_between(WOODW, (-0.68, -0.026, z), (0.68, -0.026, z), 0.05, 0.025, up=(0, 1, 0), seed=seed + 12 + i, chamfer=0.005))
    parts.append(beam_between(WOODW, (-0.77, 0, 2.0), (0.77, 0, 2.0), 0.08, 0.07, seed=seed + 14, chamfer=0.01, chip=0.008))
    parts.append(beam_between(WOODW, (-0.8, 0, 2.17), (0.8, 0, 2.17), 0.06, 0.06, seed=seed + 15, chamfer=0.008, chip=0.008))
    # boarded roof, two slopes; boards run down the slope
    a = math.atan2(0.17, 0.2)
    for side in (-1, 1):
        d = np.array([0.0, side * math.cos(a), -math.sin(a)])
        nrm = np.array([0.0, side * math.sin(a), math.cos(a)])
        top = np.array([0.0, 0.0, 2.19]) + nrm * 0.02
        for k in range(8):
            x = -0.8 + (k + 0.5) * 0.2
            p0 = top + np.array([x, 0, 0]) - d * 0.02
            p1 = top + np.array([x, 0, 0]) + d * 0.27
            parts.append(plank(WOODW, tuple(p0), tuple(p1), 0.195, 0.022, up=tuple(nrm), seed=seed + 20 + k + (10 if side > 0 else 0), chip=0.008))
    parts.append(beam_between(WOODW, (-0.82, 0, 2.215), (0.82, 0, 2.215), 0.05, 0.03, seed=seed + 40, chamfer=0.006))      # ridge capping
    # notices: (x centre, z bottom, w, h, tilt, mat)
    rng = np.random.default_rng(seed)
    notes = [(-0.44, 1.38, 0.26, 0.34, 0.02, "paper_old"), (-0.12, 1.47, 0.22, 0.3, -0.03, "paper_cream"), (0.2, 1.32, 0.3, 0.42, 0.01, "linen"),
             (0.5, 1.5, 0.2, 0.26, -0.04, "paper_old"), (-0.5, 1.0, 0.2, 0.27, -0.02, "paper_cream"), (-0.18, 1.04, 0.26, 0.3, 0.03, "paper_old"),
             (0.12, 1.0, 0.18, 0.24, 0.0, "paper_cream"), (0.47, 1.05, 0.22, 0.32, 0.02, "linen")]
    for k, (x, z, w, h, tl, m) in enumerate(notes):
        # pasted flat on the boards: high-only, baked into the board's maps (thin low sheets baked black)
        poly = [(x - w / 2, z), (x + w / 2, z + 0.006), (x + tl + w / 2, z + h), (x + tl - w / 2, z + h - 0.004)]
        parts.append(relief(m, poly, 0.0012, (0, -0.0142 - 0.0006 * k, 0), (1, 0, 0), (0, 0, 1), res=0.006, seed=seed + 50 + k))
        parts += nails([(x + tl * 0.92, -0.016 - 0.0006 * k, z + h - 0.03)], "-y", seed + 60 + k)
    for k, (x, z) in enumerate([(-0.28, 1.8), (0.38, 1.78), (-0.6, 1.62), (0.04, 1.8)]):       # torn stubs under old nails
        sw = rng.uniform(0.04, 0.08)
        poly = [(x - sw / 2, z - 0.05), (x - 0.01, z - 0.035), (x + sw / 2, z - 0.055), (x + sw / 2, z), (x - sw / 2, z)]
        parts.append(relief("paper_old", poly, 0.0012, (0, -0.0142, 0), (1, 0, 0), (0, 0, 1), res=0.006, seed=seed + 70 + k))
        parts += nails([(x, -0.0155, z - 0.015)], "-y", seed + 75 + k)
    return ground_trim(parts)


# ---- MQ-6: memorial board ---------------------------------------------------------------------------------------------

@piece("memorial_board", "mq", **T(size=1024))
def memorial_board(seed=14400):
    """MQ-6: the miners' memorial: a dark painted board on two oak stakes, pegged, made to be set into Brannoc Stone's
    cairn. Painted in pale paint: a thin border, St. Wendel's pick crossed with a wheat stalk at the top, and seven
    short lines for the seven names (strokes, no letters). A dried posy at its foot. 0.9 x 1.3 m."""
    parts = []
    for i, x in enumerate((-0.36, 0.36)):
        parts.append(post(WOODW, x, 0, 0.0, 1.27, 0.06, seed=seed + i))
        parts.append(solid(WOODW, [(0.0, 0.0), (0.043, 0.0), (0.0, 0.03)], segs=4, seed=seed + 2 + i).rot(45, "Z").move(x, 0, 1.27))
    yb = -0.043
    for k in range(3):
        z = 0.62 + (k + 0.5) * 0.2
        parts.append(plank("memorial_paint", (-0.43, yb, z), (0.43, yb, z), 0.198, 0.025, up=(0, 1, 0), seed=seed + 5 + k, chip=0.004))
    yf = yb - 0.0125 - 0.0004
    def paint(poly, k, thick=0.0006):
        return relief("paint_white", poly, thick, (0, yf, 0), (1, 0, 0), (0, 0, 1), res=0.004, seed=seed + 100 + k)
    fr = [(-0.4, 0.645), (0.4, 0.645), (0.4, 1.195), (-0.4, 1.195)]
    fi = [(-0.385, 0.66), (0.385, 0.66), (0.385, 1.18), (-0.385, 1.18)]
    parts.append(paint([fr[0], fr[1], fi[1], fi[0]], 0)); parts.append(paint([fr[1], fr[2], fi[2], fi[1]], 1))
    parts.append(paint([fr[2], fr[3], fi[3], fi[2]], 2)); parts.append(paint([fr[3], fr[0], fi[0], fi[3]], 3))
    rng = np.random.default_rng(seed)
    for k in range(7):
        z = 1.0 - k * 0.046
        w = rng.uniform(0.26, 0.44)
        x0 = -w / 2 + rng.uniform(-0.03, 0.03)
        n = 7
        top = [(x0 + w * i / (n - 1), z + 0.006 + rng.uniform(-0.002, 0.002)) for i in range(n)]
        bot = [(x0 + w * i / (n - 1), z - 0.006 + rng.uniform(-0.002, 0.002)) for i in range(n)]
        parts.append(paint(bot + top[::-1], 10 + k))
    # St. Wendel's sign: a pick crossed with a wheat stalk
    def bar(c, ang, L, w):
        ca, sa = math.cos(ang), math.sin(ang)
        return [(c[0] - ca * L / 2 + sa * w / 2, c[1] - sa * L / 2 - ca * w / 2), (c[0] + ca * L / 2 + sa * w / 2, c[1] + sa * L / 2 - ca * w / 2),
                (c[0] + ca * L / 2 - sa * w / 2, c[1] + sa * L / 2 + ca * w / 2), (c[0] - ca * L / 2 - sa * w / 2, c[1] - sa * L / 2 + ca * w / 2)]
    c = (0.0, 1.1)
    parts.append(paint(bar(c, math.radians(50), 0.12, 0.011), 30))
    u = (math.cos(math.radians(50)), math.sin(math.radians(50)))
    hc = (c[0] + u[0] * (0.06 - 0.075), c[1] + u[1] * (0.06 - 0.075))        # the head's arc centre, down the handle
    t0 = math.radians(50)
    ang = np.linspace(t0 - 0.75, t0 + 0.75, 11)
    rr = lambda t: 0.0075 * (1.0 - (abs(t - t0) / 0.75) ** 2) + 0.0015
    outer = [(hc[0] + (0.075 + rr(t)) * math.cos(t), hc[1] + (0.075 + rr(t)) * math.sin(t)) for t in ang]
    inner = [(hc[0] + (0.075 - rr(t)) * math.cos(t), hc[1] + (0.075 - rr(t)) * math.sin(t)) for t in ang[::-1]]
    parts.append(paint(outer + inner, 31))
    parts.append(paint(bar(c, math.radians(130), 0.13, 0.008), 32))
    v = (math.cos(math.radians(130)), math.sin(math.radians(130)))
    ear = (c[0] + v[0] * 0.07, c[1] + v[1] * 0.07)
    parts.append(paint([(ear[0] + 0.03 * math.cos(t) * v[0] - 0.011 * math.sin(t) * v[1], ear[1] + 0.03 * math.cos(t) * v[1] + 0.011 * math.sin(t) * v[0])
                        for t in np.linspace(0, 2 * math.pi, 13)[:-1]], 33))
    for i, x in enumerate((-0.36, 0.36)):                                    # oak pegs through the board into the stakes
        for j, z in enumerate((0.72, 1.12)):
            parts.append(solid(WOODD, [(0.0, 0.0), (0.013, 0.0), (0.012, 0.012), (0.0, 0.014)], segs=8, seed=seed + 40 + 2 * i + j)
                         .rot(90, "X").move(x, yf + 0.004, z))
    # dried posy at the foot, a tallow stub
    for k in range(5):
        parts.append(rod_between("broomtwig", (0.05 + 0.012 * k, -0.09, 0.0), (-0.04 + 0.02 * k, -0.068, 0.26 + 0.02 * (k % 2)), 0.004, segs=4, seed=seed + 50 + k))
    for k in range(4):
        parts.append(blob("herbdry", (0.05, 0.04, 0.045), seed=seed + 60 + k, lumpy=0.006).move(-0.05 + 0.025 * k, -0.08 - 0.005 * (k % 2), 0.24 + 0.012 * (k % 2)))
    parts.append(blob("cloth_red", (0.03, 0.02, 0.025), seed=seed + 70, lumpy=0.004).move(0.02, -0.08, 0.12))
    parts.append(solid("tallow", [(0.0, 0.0), (0.018, 0.0), (0.018, 0.05), (0.012, 0.056), (0.0, 0.057)], segs=8, seed=seed + 71).move(-0.2, -0.07, 0.0))
    return ground_trim(parts)


# ---- the graveyard: lychgate and St. Corvin's shrine ------------------------------------------------------------------

@piece("lychgate", "mq", **T(size=2048, cage=0.03, ray=0.08, glow=True, glass_slot="lamp_horn"))
def lychgate(seed=14500):
    """The Dell graveyard's lychgate: four oak posts on stone pads 2.5 m apart across the wall gap, wall plates and
    tie beams, a stone-slated gable roof (ridge along the path, gables facing in and out), open gable trusses, a bench
    down each side for the bearers. On the outer left post (-X, -Y), St. Corvin's niche with his iron key hung inside;
    on the outer right post, an iron bracket and a small lamp (lamp_horn panes on their own slot, like lantern_post).
    The path runs along Y through it; the graveyard wall meets it along X at y = 0. About 3.3 x 3.6 x 2.6 m."""
    parts = []
    X, Y, Hp = 1.25, 0.8, 2.2
    for i, (x, y) in enumerate([(-X, -Y), (X, -Y), (-X, Y), (X, Y)]):
        parts.append(bx("stone", 0.34, 0.34, 0.14, ch=0.03, seed=seed + i).move(x, y, 0))
        parts.append(post(WOODW, x, y, 0.13, Hp, 0.18, seed=seed + 4 + i, chip=0.016))
    for i, x in enumerate((-X, X)):
        parts.append(beam_between(WOODW, (x, -1.3, Hp + 0.08), (x, 1.3, Hp + 0.08), 0.2, 0.16, seed=seed + 10 + i, chamfer=0.02, chip=0.014))
        for j, s in enumerate((-1, 1)):
            parts.append(beam_between(WOODW, (x, s * Y, Hp - 0.5), (x, s * (Y - 0.5), Hp + 0.01), 0.11, 0.1, up=(1, 0, 0), seed=seed + 12 + 2 * i + j, chamfer=0.012))
    tan_a = 0.78
    a = math.atan(tan_a)
    zt = Hp + 0.24                                   # tie beam centre
    zr = zt + 0.08 + X * tan_a                       # rafter underside at the ridge
    for i, y in enumerate((-Y, Y)):
        parts.append(beam_between(WOODW, (-1.45, y, zt), (1.45, y, zt), 0.2, 0.16, seed=seed + 20 + i, chamfer=0.02, chip=0.014))
        parts.append(post(WOODW, 0, y, zt + 0.08, zr + 0.02, 0.14, seed=seed + 22 + i))                     # king post
        for j, s in enumerate((-1, 1)):
            parts.append(beam_between(WOODW, (0.0, y, zt + 0.5), (s * 0.55, y, zt + 0.08), 0.09, 0.09, up=(0, 1, 0), seed=seed + 24 + 2 * i + j, chamfer=0.01))
    # rafters and barge boards
    rl = lambda s, y, x0, x1, off, w, h, sd: beam_between(WOODW, (s * x0, y, zr - x0 * tan_a + off), (s * x1, y, zr - x1 * tan_a + off), w, h,
                                                          up=(-s * math.sin(a), 0, math.cos(a)), seed=sd, chamfer=0.012, chip=0.01)
    for j, s in enumerate((-1, 1)):
        for i, y in enumerate((-1.22, -Y, 0.0, Y, 1.22)):
            barge = abs(y) > 1.0
            parts.append(rl(s, y, 0.02, 1.62, 0.06, 0.06 if barge else 0.08, 0.2 if barge else 0.12, seed + 30 + 5 * j + i))
    parts.append(beam_between(WOODW, (0, -1.3, zr + 0.06), (0, 1.3, zr + 0.06), 0.12, 0.2, seed=seed + 45, chamfer=0.015, chip=0.01))
    # stone slates, laid in courses from the eaves up; each course a little flatter than the roof so its foot stands proud
    rng = np.random.default_rng(seed)
    L = 1.62 / math.cos(a)
    n = 9
    for j, s in enumerate((-1, 1)):
        d = np.array([s * math.cos(a), 0, -math.sin(a)])         # down the slope
        nrm = np.array([s * math.sin(a), 0, math.cos(a)])
        ridge = np.array([0.0, 0.0, zr + 0.12]) + nrm * 0.03
        for k in range(n):
            s0 = L - (k + 1) * L / n - 0.06
            s1 = L - k * L / n + (0.04 if k == 0 else 0.0)
            c = ridge + d * (s0 + s1) / 2 + nrm * 0.012
            up = nrm * math.cos(0.07) - d * math.sin(0.07)
            y = -1.32 + rng.uniform(0.0, 0.2) * (k % 2)
            first = True
            while y < 1.32:
                w = rng.uniform(0.24, 0.42)
                y1 = min(y + w, 1.32) if not first else y + w * 0.5
                first = False
                if y1 - y > 0.06:
                    parts.append(plank("slate" if rng.uniform() < 0.6 else ("slate_b" if rng.uniform() < 0.6 else "slate_c"),tuple(c + np.array([0, y + 0.004, 0])), tuple(c + np.array([0, y1 - 0.004, 0])), s1 - s0,
                                       0.03, up=tuple(up), seed=seed + 100 + 40 * j + 3 * k + int(y * 10), chip=0.01))
                y = y1
    parts.append(beam_between("stone", (0, -1.34, zr + 0.21), (0, 1.34, zr + 0.21), 0.2, 0.1, seed=seed + 300, chamfer=0.035, chip=0.012))
    # bearers' benches
    for i, x in enumerate((-1.02, 1.02)):
        for j, y in enumerate((-0.45, 0.45)):
            parts.append(bx("stone", 0.26, 0.2, 0.4, ch=0.025, seed=seed + 310 + 2 * i + j).move(x, y, 0))
        parts.append(plank(WOODW, (x, -0.68, 0.425), (x, 0.68, 0.425), 0.3, 0.05, seed=seed + 315 + i, chip=0.01))
    # St. Corvin's niche on the outer left post, his iron key inside
    nx, ny = -X, -Y - 0.09
    parts.append(bx(WOODD, 0.3, 0.025, 0.4, ch=0.004, seed=seed + 320).move(nx, ny - 0.0125, 1.4))
    for i, s in enumerate((-1, 1)):
        parts.append(bx(WOODD, 0.025, 0.18, 0.4, ch=0.004, seed=seed + 321 + i).move(nx + s * 0.1375, ny - 0.09, 1.4))
        parts.append(plank(WOODD, (nx, ny + 0.01, 1.86), (nx + s * 0.19, ny + 0.01, 1.76), 0.22, 0.02, up=(-s * 0.47, 0, 0.88), seed=seed + 324 + i, chip=0.004).move(0, -0.1, 0))
    parts.append(bx(WOODD, 0.3, 0.2, 0.025, ch=0.004, seed=seed + 326).move(nx, ny - 0.09, 1.385))
    parts += nails([(nx, ny - 0.028, 1.645)], "-y", seed + 327)
    parts += [p.move(nx - 0.005, ny - 0.04, 1.47) for p in key_parts("ironw", 0.2, seed + 330)]
    parts.append(solid("tallow", [(0.0, 0.0), (0.016, 0.0), (0.016, 0.05), (0.011, 0.055), (0.0, 0.056)], segs=8, seed=seed + 340).move(nx + 0.08, ny - 0.13, 1.41))
    # the lamp on the outer right post
    lx, ly = X, -Y - 0.09
    parts.append(strap("ironw", [(lx, ly + 0.0, 1.88), (lx, ly - 0.4, 1.88)], 0.03, 0.012, n_lo=2, up=(0, 0, 1), seed=seed + 350))
    parts.append(rod_between("ironw", (lx, ly, 1.62), (lx, ly - 0.3, 1.87), 0.009, segs=6, seed=seed + 351))
    parts.append(hoop("ironw", 0.02, 1.84, 0.035, t=0.006, segs=8, seed=seed + 352).move(lx, ly - 0.36, 0))
    lamp = lantern(seed + 360, 0.6)
    parts += [p.move(lx, ly - 0.36, 1.53) for p in lamp]
    parts.append(rod_between("ironw", (lx, ly - 0.36, 1.77), (lx, ly - 0.36, 1.83), 0.005, segs=4, seed=seed + 380))
    return ground_trim(parts)


@piece("graveyard_shrine", "mq", **T(size=1024, cage=0.05, ray=0.1))
def graveyard_shrine(seed=14700):
    """St. Corvin's shrine in the Dell graveyard: a squat rubble-stone pillar on a step, with a niche under a gabled
    cap stone. His key (ring-shaped bow) is cut in the niche's back wall; on the ledge, tallow stubs in a clay dish
    and a dried posy. Cold: nothing glows. 0.8 x 1.75 m."""
    parts = []
    parts.append(bx("stone", 0.8, 0.7, 0.16, ch=0.03, seed=seed))
    parts.append(bx("stone", 0.52, 0.44, 0.72, ch=0.025, seed=seed + 1).move(0, 0, 0.16))
    # stones run 3 cm past each corner, so the corners bake as stone, not as gaps
    parts += stone_face(-0.29, 0.29, -0.22, 0.16, 0.86, seed + 2, "x", -1)
    parts += stone_face(-0.29, 0.29, 0.22, 0.16, 0.86, seed + 3, "x", 1)
    parts += stone_face(-0.25, 0.25, -0.26, 0.16, 0.86, seed + 4, "y", -1)
    parts += stone_face(-0.25, 0.25, 0.26, 0.16, 0.86, seed + 5, "y", 1)
    parts.append(bx("stone", 0.58, 0.54, 0.07, ch=0.02, seed=seed + 6).move(0, -0.03, 0.84))        # ledge
    parts.append(bx("stone", 0.52, 0.16, 0.5, ch=0.02, seed=seed + 7).move(0, 0.14, 0.9))           # back wall
    for i, s in enumerate((-1, 1)):
        parts.append(bx("stone", 0.11, 0.44, 0.5, ch=0.02, seed=seed + 8 + i).move(s * 0.205, 0, 0.9))
    parts.append(bx("stone", 0.6, 0.52, 0.13, ch=0.025, seed=seed + 10).move(0, 0, 1.39))
    parts.append(relief("stone", [(-0.36, 0.0), (0.36, 0.0), (0.0, 0.24)], 0.6, (0, 0.3, 1.51), (1, 0, 0), (0, 0, 1), res=0.0,
                        seed=seed + 11, low=True))
    kp = key_parts("stone", 0.3, seed + 20)
    parts += [p.move(-0.02, 0.064, 1.0).high_only() for p in kp]
    # on the ledge
    parts.append(solid("clay", [(0.0, 0.0), (0.06, 0.0), (0.075, 0.025), (0.07, 0.03), (0.0, 0.012)], segs=12, seed=seed + 30).move(0.08, -0.08, 0.91))
    for k, (x, y, h) in enumerate([(0.06, -0.07, 0.07), (0.1, -0.1, 0.045), (0.11, -0.05, 0.03)]):
        parts.append(solid("tallow", [(0.0, 0.0), (0.014, 0.0), (0.014, h), (0.009, h + 0.005), (0.0, h + 0.006)], segs=8, seed=seed + 31 + k).move(x, y, 0.92))
    for k in range(4):
        parts.append(rod_between("broomtwig", (-0.1 + 0.01 * k, -0.12, 0.91), (-0.16 + 0.03 * k, -0.05, 1.08 + 0.01 * (k % 2)), 0.003, segs=4, seed=seed + 40 + k))
        parts.append(blob("herbdry", (0.04, 0.035, 0.035), seed=seed + 45 + k, lumpy=0.005).move(-0.16 + 0.03 * k, -0.05, 1.06 + 0.01 * (k % 2)))
    return ground_trim(parts)


# ---- MQ-12: narrow field gate (wicket) and its posts ----------------------------------------------------------------
# Both pieces share one origin, the hinge axis at the ground: place them at the same transform, then swing the leaf
# about its own up axis. The posts are a separate piece so they stay put while the leaf turns.
WK_L = 1.35            # leaf length, hinge axis to the head stile's outer face
WK_HINGE_Z = (0.2, 1.05)


@piece("field_gate_wicket", "mq", **T(size=1024))
def field_gate_wicket(seed=14800):
    """MQ-12: a three-bar oak wicket for Old Dell's narrow field gaps, 1.35 m long and 1.1 m tall. Pivot: the hinge
    axis at the ground, running toward +X. Heel and head stiles, three bars (the top one heavier), one brace from the
    heel's foot to the head's top, strap hinges with eyes on the axis, a drop latch rod at the head."""
    parts = []
    parts.append(post(WOODW, 0.06, 0, 0.06, 1.16, 0.085, d=0.095, seed=seed))                # heel (hanging stile)
    parts.append(post(WOODW, WK_L - 0.034, 0, 0.08, 1.12, 0.065, d=0.075, seed=seed + 1))   # head (shutting stile)
    for i, z in enumerate((0.2, 0.6, 1.05)):
        top = i == 2
        parts.append(beam_between(WOODW, (0.07, 0, z), (WK_L - 0.02, 0, z), 0.055 if top else 0.035, 0.085 if top else 0.07,
                                  up=(0, 0, 1), seed=seed + 2 + i, chamfer=0.008, chip=0.008))
    parts.append(beam_between(WOODW, (0.12, 0.03, 0.2), (WK_L - 0.09, 0.03, 1.04), 0.07, 0.028, up=(0, 1, 0), seed=seed + 10,
                              chamfer=0.006, chip=0.008))
    for i, z in enumerate(WK_HINGE_Z):
        yo = 0.02 if i == 0 else 0.03
        parts.append(strap("ironw", [(0.0, -yo, z), (0.42, -yo, z)], 0.038, 0.007, n_lo=2, up=(0, 1, 0), seed=seed + 20 + i))
        parts.append(hoop("ironw", 0.022, z - 0.022, 0.044, t=0.008, segs=10, seed=seed + 24 + i))
        parts += nails([(x, -yo - 0.004, z) for x in (0.11, 0.25, 0.37)], "-y", seed + 30 + 4 * i)
    # latch: a flat iron bar on a pin, its tip dropping onto the catch on the shutting post
    parts.append(beam_between("ironw", (WK_L - 0.16, -0.045, 0.95), (WK_L + 0.045, -0.045, 0.95), 0.012, 0.03, up=(0, 0, 1),
                              seed=seed + 40, chamfer=0.003, chip=0.002))
    parts += nails([(WK_L - 0.15, -0.052, 0.95)], "-y", seed + 41, r=0.01)
    parts.append(strap("ironw", [(WK_L - 0.06, -0.04, 0.9), (WK_L - 0.06, -0.04, 1.0)], 0.03, 0.006, n_lo=2, up=(0, 1, 0), seed=seed + 42))
    return parts


@piece("field_gate_wicket_posts", "mq", **T(size=1024))
def field_gate_wicket_posts(seed=14850):
    """MQ-12: the wicket's own pair of oak posts, 0.14 m square and 1.3 m out of the ground, with the iron pintles the
    leaf hangs on and the latch catch. Same origin as field_gate_wicket (the hinge axis at the ground): the hanging
    post stands behind the axis (-X), the shutting post 1.38 m beyond it, a 1.41 m clear opening."""
    parts = []
    w = 0.14
    xs = (-0.03 - w / 2, WK_L + 0.03 + w / 2)
    for i, x in enumerate(xs):
        parts.append(post(WOODW, x, 0, -0.04, 1.3, w, seed=seed + i))
        parts.append(post(WOODW, x, 0, 1.285, 1.325, w + 0.03, seed=seed + 3 + i, chip=0.006))   # weathering cap
    for i, z in enumerate(WK_HINGE_Z):
        parts.append(beam_between("ironw", (xs[0] + 0.02, 0, z - 0.034), (0.0, 0, z - 0.034), 0.022, 0.018, up=(0, 0, 1),
                                  seed=seed + 10 + i, chamfer=0.003, chip=0.002))             # pintle arm
        parts.append(rod_between("ironw", (0, 0, z - 0.043), (0, 0, z + 0.032), 0.012, segs=8, seed=seed + 12 + i))
    x = xs[1] - w / 2
    parts.append(beam_between("ironw", (x - 0.025, -0.045, 0.925), (x + 0.03, -0.045, 0.925), 0.03, 0.03, up=(0, 0, 1),
                              seed=seed + 20, chamfer=0.004, chip=0.002))                      # catch: notched block
    parts.append(beam_between("ironw", (x - 0.025, -0.045, 0.96), (x - 0.01, -0.045, 0.96), 0.03, 0.04, up=(0, 0, 1),
                              seed=seed + 21, chamfer=0.003, chip=0.002))                      # its lip
    parts += nails([(x + 0.015, -w / 2 - 0.004, 0.925)], "-y", seed + 22, r=0.009)
    return parts

