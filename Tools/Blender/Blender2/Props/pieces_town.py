"""Town (Blender-2 section 3): a readable fingerpost and the mine gate's warning board, both blank (Unity adds the
words), and a hanging sign for each shop, a picture each and no text (docs/world/silverdell-life.md, "Shops and
services"; the Lucky Strike's pick striking a star, owner-approved 2026-12-14, as Town's lucky_strike building).
The shop signs are the Life set's hanging_sign_board remade: same size (0.90 x 0.82 x 0.08), same chains 0.6 m apart,
pivot at the hinge on the arm, so they hang from Life's hanging_sign_frame or any bracket. Front faces -Y."""
from common import *


def T(**o):
    d = dict(size=1024, cage=0.03, ray=0.08); d.update(o); return d


# ---- painted boards ----------------------------------------------------------------------------------------------------

def paint_layers(shapes, y, side, base_t=0.0006, seed=0):
    """Paints a picture on a board face at depth y (side -1: the -Y face; +1: the +Y face), reading the right way
    round from both sides. shapes: [(mat, poly, layer)]; each picture shape gets a dark outline under it. Layer 0 is
    the panel ground."""
    xd = (1, 0, 0) if side < 0 else (-1, 0, 0)
    out = []
    for k, (mat, poly, layer) in enumerate(shapes):
        t = base_t * (1 + 2 * layer)
        if 0 < layer < 3 and mat != "paint_dark":
            out.append(relief("paint_dark", grow(poly, 0.01), t - base_t, (0, y, 0), xd, (0, 0, 1), res=0.006, seed=seed + 100 + k))
        out.append(relief(mat, poly, t, (0, y, 0), xd, (0, 0, 1), res=0.004, seed=seed + k))
    return out


def sign_board(shapes, ground, seed):
    """Life's hanging sign board, remade: two short iron chains from the hinge (the origin), a framed oak board, a
    painted panel on both faces with the picture. Hangs below its origin."""
    parts = []
    for i, x in enumerate((-0.3, 0.3)):
        parts += chain((x, 0, -0.005), (x, 0, -0.2), link=0.042, wire_r=0.0055, seed=seed + 10 * i)
        parts.append(wire("ironw", [(x - 0.018, 0, -0.205), (x - 0.02, 0, -0.23), (x + 0.02, 0, -0.23), (x + 0.018, 0, -0.205)], 0.006, segs=4, n_lo=4, n_hi=20, seed=seed + 5 + i, up=(0, 1, 0)))
    parts.append(beam_between(WOODW, (-0.42, 0, -0.52), (0.42, 0, -0.52), 0.04, 0.54, up=(0, 0, 1), seed=seed + 20, chamfer=0.006, chip=0.0015, facet=0.0008))
    for i, (a, b) in enumerate((((-0.45, -0.24), (0.45, -0.24)), ((-0.45, -0.8), (0.45, -0.8)))):
        parts.append(beam_between(WOODW, (a[0], 0, a[1]), (b[0], 0, b[1]), 0.07, 0.045, up=(0, 0, 1), seed=seed + 21 + i, chamfer=0.01, chip=0.006, facet=0.003))
    for i, x in enumerate((-0.428, 0.428)):
        parts.append(beam_between(WOODW, (x, 0, -0.78), (x, 0, -0.26), 0.07, 0.044, up=(1, 0, 0), seed=seed + 23 + i, chamfer=0.01, chip=0.006, facet=0.003))
    panel = [(-0.385, -0.77), (0.385, -0.77), (0.385, -0.27), (-0.385, -0.27)]
    pic = [(ground, panel, 0)] + [(m, [(a, b - 0.52) for a, b in poly], layer) for m, poly, layer in shapes]
    for side in (-1, 1):
        parts += paint_layers(pic, side * 0.0205, side, seed=seed + 30 + 50 * (side > 0))
    return parts


SIGN = dict(size=1024, cage=0.012, ray=0.03, ground_ao=False)


def anvil_pic():
    body = ccw([(-0.27, 0.07), (-0.14, 0.105), (0.2, 0.105), (0.2, 0.03), (0.12, 0.02), (0.07, -0.05), (0.13, -0.13), (0.16, -0.17),
                (-0.14, -0.17), (-0.11, -0.13), (-0.05, -0.05), (-0.09, 0.02), (-0.16, 0.035)])
    hammer = [bar_poly((0.02, 0.15), (0.2, 0.2), 0.03), ccw([(0.155, 0.145), (0.235, 0.17), (0.215, 0.24), (0.135, 0.215)])]
    return [("paint_steel", body, 1)] + [("paint_brown" if i == 0 else "paint_steel", p, 2) for i, p in enumerate(hammer)]


def bottle_pic():
    flask = ccw(disc_poly(0.125, 28, 0.0, -0.07))
    neck = ccw([(-0.035, 0.03), (0.035, 0.03), (0.035, 0.15), (-0.035, 0.15)])
    lip = ccw([(-0.05, 0.15), (0.05, 0.15), (0.05, 0.175), (-0.05, 0.175)])
    cork = ccw([(-0.03, 0.175), (0.03, 0.175), (0.026, 0.215), (-0.026, 0.215)])
    shine = ccw([(-0.085, -0.06), (-0.065, -0.1), (-0.05, -0.02), (-0.065, 0.02)])
    leaf = ccw([(0.11, 0.03), (0.2, 0.09), (0.24, 0.17), (0.17, 0.13)])
    return [("paint_bottle", flask, 1), ("paint_bottle", neck, 1), ("paint_bottle", lip, 1), ("paint_brown", cork, 2), ("paint_white", shine, 3),
            ("paint_green", leaf, 2)]


def sheaf_pic():
    out = []
    n = 9
    for k in range(n):
        u = (k - (n - 1) / 2) / ((n - 1) / 2)
        top = (u * 0.15, 0.13 - 0.03 * u * u); mid = (u * 0.03, -0.02); bot = (u * 0.11, -0.18)
        out.append(("paint_wheat", bar_poly(bot, mid, 0.022), 1))
        out.append(("paint_wheat", bar_poly(mid, top, 0.022), 1))
        d = np.array(top) - np.array(mid); d /= np.linalg.norm(d)
        c = np.array(top) + d * 0.04
        out.append(("paint_wheat", ccw([tuple(c - d * 0.05), tuple(c + np.array([-d[1], d[0]]) * 0.022), tuple(c + d * 0.05), tuple(c - np.array([-d[1], d[0]]) * 0.022)]), 2))
    out.append(("paint_brown", ccw([(-0.06, -0.05), (0.06, -0.05), (0.06, 0.005), (-0.06, 0.005)]), 3))
    return out


def coin_pic():
    out = []
    for k in range(4):        # a short stack, edges showing
        out.append(("paint_gold", ccw(disc_poly(0.11, 24, 0.09, -0.16 + 0.03 * k, 0.035)), 1 + (k == 3)))
    out.append(("paint_gold", ccw(disc_poly(0.13, 28, -0.07, 0.03)), 1))
    # a shine crescent on the coin's face and Fennimore's scales stamped small on it (no concentric rings: those are
    # Elder-only in this world's heraldry)
    a = np.linspace(math.radians(100), math.radians(190), 10)
    shine = [(-0.07 + 0.105 * math.cos(t), 0.03 + 0.105 * math.sin(t)) for t in a] + \
            [(-0.07 + 0.085 * math.cos(t), 0.03 + 0.085 * math.sin(t)) for t in a[::-1]]
    pass  # (a shine crescent here read as a letter C beside the scales; left out)
    polys = [bar_poly((0, -0.05), (0, 0.04), 0.012), bar_poly((-0.055, 0.035), (0.055, 0.035), 0.01), bar_poly((-0.025, -0.05), (0.025, -0.05), 0.012)]
    for sx in (-1, 1):
        x = sx * 0.05; aa = np.linspace(math.pi, 2 * math.pi, 7)
        polys.append(bar_poly((x, 0.035), (x, 0.0), 0.006))
        polys.append(ccw([(x + 0.026 * math.cos(t), 0.0 + 0.016 * math.sin(t)) for t in aa]))
    out += [("paint_brown", ccw([(px - 0.07, py + 0.03) for px, py in p]), 3) for p in polys]
    return out


def bed_pic():
    return [("paint_brown", ccw([(-0.26, -0.17), (-0.21, -0.17), (-0.21, 0.13), (-0.26, 0.13)]), 1),
            ("paint_brown", ccw([(0.21, -0.17), (0.26, -0.17), (0.26, 0.02), (0.21, 0.02)]), 1),
            ("paint_brown", ccw([(-0.21, -0.07), (0.21, -0.07), (0.21, -0.03), (-0.21, -0.03)]), 1),
            ("paint_white", ccw([(-0.21, -0.03), (0.21, -0.03), (0.21, 0.02), (-0.21, 0.02)]), 2),
            ("paint_white", ccw(disc_poly(0.06, 16, -0.14, 0.045, 0.03)), 3),
            ("paint_red", ccw([(-0.06, -0.04), (0.215, -0.04), (0.215, 0.03), (-0.06, 0.035)]), 3)]


def ray_pic():
    return [("paint_gold", p, 1) for p in sevenfold_ray(0.44)]


def lucky_pic():
    """A gold pick whose lower point strikes a pale five-pointed star, three short sparks flying off the strike (as
    Town's lucky_strike)."""
    h0, h1 = np.array([-0.23, -0.21]), np.array([-0.02, 0.07])
    d = (h1 - h0) / np.linalg.norm(h1 - h0); n = np.array([-d[1], d[0]])
    tip = h1 - n * 0.17
    star_c = tip - n * 0.085 + d * 0.01
    out = [("paint_star", ccw(star_poly(0.095, 0.04, cx=star_c[0], cy=star_c[1], rot=math.atan2(n[1], n[0]))), 1)]
    out.append(("paint_brown", bar_poly(h0, h1 + d * 0.02, 0.032), 1))
    s = np.linspace(-1, 1, 21)
    c = [h1 + n * 0.17 * -u + d * 0.045 * (1 - u * u) for u in s]
    w = [0.036 * (1 - abs(u) ** 1.6) + 0.004 for u in s]
    head = [tuple(p + d * ww / 2) for p, ww in zip(c, w)] + [tuple(p - d * ww / 2) for p, ww in zip(c[::-1], w[::-1])]
    out.append(("paint_gold", ccw(head), 2))
    for k, a in enumerate((-0.75, 0.0, 0.75)):
        ang = math.atan2(n[1], n[0]) + a + math.pi * 0.0
        u = np.array([math.cos(ang), math.sin(ang)])
        u = -u if np.dot(u, star_c - tip) > 0 else u
        u = (u + d * 0.6) / np.linalg.norm(u + d * 0.6)
        base = tip + u * 0.03
        q = np.array([-u[1], u[0]]) * 0.009
        out.append(("paint_star", ccw([tuple(base - q), tuple(base + u * 0.06), tuple(base + q)]), 3))
    return out


@piece("shop_sign_anvil", "town", **SIGN)
def shop_sign_anvil(seed=9400):
    """Ironvein Smithy: a steel anvil and hammer on dark red."""
    return sign_board(anvil_pic(), "paint_red", seed)


@piece("shop_sign_bottle", "town", **SIGN)
def shop_sign_bottle(seed=9410):
    """Pike's Remedies: a green flask with a cork and a leaf on cream."""
    return sign_board(bottle_pic(), "paint_cream", seed)


@piece("shop_sign_sheaf", "town", **SIGN)
def shop_sign_sheaf(seed=9420):
    """Hesketh's Wares (general goods): a bound wheat sheaf on green."""
    return sign_board(sheaf_pic(), "paint_green", seed)


@piece("shop_sign_coin", "town", **SIGN)
def shop_sign_coin(seed=9430):
    """The Counting-House (House Fennimore's colours): gold coins on purple."""
    return sign_board(coin_pic(), "paint_purple", seed)


@piece("shop_sign_bed", "town", **SIGN)
def shop_sign_bed(seed=9440):
    """Rooms (the Lucky Strike's lodging, or any inn): a bed with a red blanket on blue."""
    return sign_board(bed_pic(), "paint_blue", seed)


@piece("shop_sign_ray", "town", **SIGN)
def shop_sign_ray(seed=9450):
    """The chapel stores: the Church's Sevenfold Ray in gold on white."""
    return sign_board(ray_pic(), "paint_white", seed)


@piece("shop_sign_lucky_strike", "town", **SIGN)
def shop_sign_lucky_strike(seed=9460):
    """The Lucky Strike: a gold pick striking a pale star, sparks flying, on dark green (as the building's own
    sign)."""
    return sign_board(lucky_pic(), "paint_green", seed)


# ---- signposts and boards ------------------------------------------------------------------------------------------------

def finger(L, h, t, seed, tip=0.12):
    """A pointing arm board along +X from x = 0, h tall, t thick (in Y), centred on z = 0, its painted faces blank."""
    poly = ccw([(0.0, -h / 2), (L - tip, -h / 2), (L, 0.0), (L - tip, h / 2), (0.0, h / 2)])
    parts = [slab(WOODW, poly, t, seed=seed, res=0.03, rough=0.0015).rot(90, "X").move(0, t / 2, 0)]
    face = grow(poly, -0.014)
    for side in (-1, 1):
        parts.append(relief("paint_cream", face if side < 0 else face, 0.0008, (0, side * t / 2, 0), (1, 0, 0) if side < 0 else (-1, 0, 0), (0, 0, 1), res=0.01, seed=seed + 1 + side)
                     if side < 0 else relief("paint_cream", [(-a, b) for a, b in face], 0.0008, (0, side * t / 2, 0), (-1, 0, 0), (0, 0, 1), res=0.01, seed=seed + 2))
    return parts


@piece("signpost_fingerpost", "town", **T())
def signpost_fingerpost(seed=9470):
    """A crossroads fingerpost: a hewn oak post with a cap, three pointing arms at different heights and bearings,
    their faces lime-washed and blank (Unity adds the place names), each held by an iron strap round the post."""
    parts = [post(WOODW, 0, 0, 0.0, 2.45, 0.14, seed=seed)]
    parts.append(solid(WOODW, [(0.0, 0.0), (0.1, 0.0), (0.09, 0.03), (0.0, 0.08)], segs=4, seed=seed + 1).rot(45, "Z").move(0, 0, 2.44))
    for k, (z, ang, L) in enumerate(((2.18, -25.0, 0.78), (1.93, 160.0, 0.72), (1.68, 70.0, 0.66))):
        arm = finger(L, 0.17, 0.035, seed + 10 * (k + 1))
        for p in arm:
            p.move(0.05, 0, 0).rot(ang, "Z").move(0, 0, z)
        parts += arm
        # the arm's root is housed in a slot through the post; two iron pins hold it
        for j, dz in enumerate((-0.045, 0.045)):
            parts.append(solid("ironw", [(0.0, 0.0), (0.011, 0.0), (0.01, 0.004), (0.0, 0.006)], segs=6, seed=seed + 50 + 2 * k + j)
                         .rot(90, "X").move(0.15, -0.0175, dz).rot(ang, "Z").move(0, 0, z))
    # stones heaped round the foot
    rg = np.random.default_rng(seed)
    for k in range(6):
        a = 2 * math.pi * k / 6 + rg.uniform(-0.3, 0.3); rr = rg.uniform(0.15, 0.2)
        s_ = rg.uniform(0.09, 0.14)
        parts.append(blob("stone", (s_ * 1.3, s_, s_ * 0.7), seed + 60 + k, segs=8, lat=4, lumpy=0.012).move(rr * math.cos(a), rr * math.sin(a), -0.01))
    return parts


@piece("gate_board", "town", **T())
def gate_board(seed=9480):
    """The warning board by the mine gate ("Going in alone?"; docs/systems/batch-8.md): a lime-washed board between two
    posts under a small pent roof of boards, blank (Unity adds the words), the posts dug in with a few stones at the
    foot."""
    parts = []
    W, zb0, zb1 = 1.3, 0.95, 1.75
    for i, x in enumerate((-0.72, 0.72)):
        parts.append(post(WOODW, x, 0, 0.0, 2.05, 0.12, seed=seed + i))
    # the board: three planks edge to edge, a frame of battens, the painted face on the front
    for k in range(3):
        z = zb0 + (k + 0.5) * (zb1 - zb0) / 3
        parts.append(plank(WOODW, (-W / 2 - 0.04, 0.0, z), (W / 2 + 0.04, 0.0, z), (zb1 - zb0) / 3 - 0.004, 0.035, up=(0, -1, 0), seed=seed + 10 + k, chip=0.002, facet=0.0015))
    face = ccw([(-W / 2 + 0.02, zb0 + 0.02), (W / 2 - 0.02, zb0 + 0.02), (W / 2 - 0.02, zb1 - 0.02), (-W / 2 + 0.02, zb1 - 0.02)])
    parts.append(relief("paint_cream", face, 0.001, (0, -0.0215, 0), (1, 0, 0), (0, 0, 1), res=0.01, seed=seed + 15))
    for i, z in enumerate((zb0 - 0.03, zb1 + 0.03)):
        parts.append(plank(WOODW, (-0.78, -0.03, z), (0.78, -0.03, z), 0.07, 0.03, up=(0, -1, 0), seed=seed + 20 + i, chip=0.008))
    # pent roof: two boards on brackets, falling to the front
    for i, x in enumerate((-0.72, 0.72)):
        parts.append(beam_between(WOODW, (x, 0.08, 2.03), (x, -0.32, 1.93), 0.06, 0.05, up=(0, 0, 1), seed=seed + 30 + i, chamfer=0.01))
    for k in range(2):
        y0 = 0.1 - k * 0.2; y1 = y0 - 0.24
        parts.append(plank(WOODW, (-0.86, (y0 + y1) / 2, 2.06 - 0.06 * k - 0.03), (0.86, (y0 + y1) / 2, 2.06 - 0.06 * k - 0.03), 0.25, 0.025,
                           up=(0, 0.25, 1), seed=seed + 40 + k, chip=0.01))
    rg = np.random.default_rng(seed)
    for k in range(7):
        x = (-0.72 if k < 4 else 0.72) + rg.uniform(-0.16, 0.16); y = rg.uniform(-0.14, 0.14)
        s_ = rg.uniform(0.07, 0.12)
        parts.append(blob("stone", (s_ * 1.3, s_, s_ * 0.7), seed + 60 + k, segs=8, lat=4, lumpy=0.01).move(x, y, -0.01))
    return parts
