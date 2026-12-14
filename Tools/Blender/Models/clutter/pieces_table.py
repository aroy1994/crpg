"""Sheet 1: tableware, food and cookware. Table items pivot at the centre of the base; hanging pots at the base too
(their bails stand up), so they can sit on a hearth or table."""
from common import *


def T(**o):
    d = dict(size=512); d.update(o); return d


# ---- tableware -------------------------------------------------------------------------------------------------------

@piece("plate_wood", **T())
def plate_wood(seed=9600):
    """Turned wooden plate, 0.24 across."""
    return [vessel(OAK, [(0.07, 0.0), (0.085, 0.006), (0.112, 0.018), (0.12, 0.024)], wall=0.007, floor=0.008, segs=16, seed=seed)]


@piece("plate_pewter", **T())
def plate_pewter(seed=9601):
    """Pewter plate with a broad flat rim, 0.26 across."""
    return [vessel(PEWTER, [(0.075, 0.0), (0.085, 0.004), (0.092, 0.014), (0.128, 0.018), (0.13, 0.02)], wall=0.004, floor=0.004, segs=16, seed=seed, rough=0.0006)]


@piece("bowl_clay", **T())
def bowl_clay(seed=9602):
    """Small clay bowl, 0.15 across."""
    return [vessel(CLAY, [(0.035, 0.0), (0.04, 0.004), (0.062, 0.03), (0.073, 0.058), (0.075, 0.075)], wall=0.007, segs=14, seed=seed)]


@piece("bowl_wood", **T())
def bowl_wood(seed=9603):
    """Wooden bowl, 0.20 across."""
    return [vessel(OAK, [(0.045, 0.0), (0.06, 0.008), (0.088, 0.04), (0.099, 0.07), (0.1, 0.085)], wall=0.009, segs=14, seed=seed)]


@piece("mug_pewter", **T())
def mug_pewter(seed=9604):
    """Pewter mug with a strap handle, 0.11 tall."""
    parts = [vessel(PEWTER, [(0.043, 0.0), (0.045, 0.006), (0.041, 0.012), (0.039, 0.1), (0.041, 0.106), (0.041, 0.11)], wall=0.004, segs=12, seed=seed, rough=0.0005)]
    parts.append(strap(PEWTER, arc((0.038, 0, 0.092), (0.04, 0, 0.022), (0.036, 0, 0.004), 14), 0.012, 0.005, n_lo=8, up=(0, 1, 0), seed=seed + 1))
    return parts


@piece("jug_clay", **T())
def jug_clay(seed=9605):
    """Clay jug with one handle, 0.22 tall."""
    parts = [vessel(CLAY, [(0.045, 0.0), (0.052, 0.006), (0.075, 0.05), (0.08, 0.09), (0.066, 0.135), (0.042, 0.168), (0.04, 0.195), (0.05, 0.215), (0.052, 0.22)], wall=0.007, segs=14, seed=seed)]
    parts.append(strap(CLAY, arc((0.044, 0, 0.2), (0.078, 0, 0.1), (0.04, 0, 0.02), 14), 0.022, 0.012, n_lo=8, up=(0, 1, 0), seed=seed + 1))
    return parts


@piece("goblet_pewter", **T())
def goblet_pewter(seed=9606):
    """Pewter goblet, 0.17 tall."""
    prof = [(0.0, 0.0), (0.04, 0.0), (0.041, 0.004), (0.02, 0.012), (0.009, 0.03), (0.008, 0.062), (0.013, 0.068), (0.009, 0.075), (0.02, 0.09), (0.04, 0.12), (0.043, 0.17),
            (0.04, 0.171), (0.037, 0.125), (0.018, 0.098), (0.0, 0.094)]
    return [solid(PEWTER, prof, segs=12, seed=seed, rough=0.0005)]


def _cutlery(mat, L, handle_w, t, head, seed):
    """Handle along +Y from 0 to the head; head(u) gives the width scale over the last part."""
    pts = [(0, y, t / 2) for y in np.linspace(0, L, 14)]
    return strap(mat, pts, handle_w, t, n_lo=14, up=(0, 0, 1), sc=lambda u: np.stack([head(u), np.ones(len(u))], 1), seed=seed, chamfer=t * 0.4)


@piece("spoon_wood", **T(size=256))
def spoon_wood(seed=9607):
    """Wooden spoon, 0.18 long. Lies flat, handle toward -Y."""
    return [_cutlery(OAK, 0.18, 0.012, 0.007, lambda u: 1 + 2.6 * np.sin(np.clip((u - 0.66) / 0.34, 0, 1) * math.pi) ** 0.7, seed).move(0, -0.09, 0)]


@piece("spoon_pewter", **T(size=256))
def spoon_pewter(seed=9608):
    """Pewter spoon, 0.17 long."""
    return [_cutlery(PEWTER, 0.17, 0.007, 0.003, lambda u: 1 + 0.5 * (1 - np.clip(u / 0.3, 0, 1)) + 3.6 * np.sin(np.clip((u - 0.7) / 0.3, 0, 1) * math.pi) ** 0.7, seed).move(0, -0.085, 0)]


@piece("knife_table", **T(size=256))
def knife_table(seed=9609):
    """Plain table knife, 0.21 long, iron blade and handle in one."""
    return [_cutlery(DIRON, 0.21, 0.014, 0.004, lambda u: np.where(u < 0.4, 0.8, 1.25 * (1 - np.clip((u - 0.82) / 0.18, 0, 1) ** 2) + 0.05), seed).move(0, -0.105, 0)]


@piece("fork_pewter", **T(size=256))
def fork_pewter(seed=9610):
    """Three-tined pewter fork, 0.18 long."""
    parts = [_cutlery(PEWTER, 0.125, 0.007, 0.003, lambda u: 1 + 0.5 * (1 - np.clip(u / 0.3, 0, 1)) + 1.8 * np.clip((u - 0.8) / 0.2, 0, 1), seed).move(0, -0.09, 0)]
    for i, x in enumerate((-0.0075, 0.0, 0.0075)):
        parts.append(strap(PEWTER, [(x, 0.033, 0.0015), (x, 0.06, 0.0015), (x, 0.09, 0.0015)], 0.0034, 0.003, up=(0, 0, 1), sc=lambda u: np.stack([1 - 0.6 * u, 1 - 0.5 * u], 1), seed=seed + 1 + i))
    return parts


# ---- food ------------------------------------------------------------------------------------------------------------

@piece("loaf_round", **T())
def loaf_round(seed=9620):
    """Round loaf, 0.22 across, with three plain slashes dusted pale."""
    def sec(P):
        x = P[:, 0] + 0.25 * P[:, 1]
        s = np.abs(((x + 0.11) / 0.055) % 1.0 - 0.5) * 0.055
        return (1 - smooth(s, 0.004, 0.012)) * smooth(P[:, 2], 0.06, 0.09) * 0.9 + 0.25 * smooth(P[:, 2], 0.07, 0.11)
    return [blob("bread", (0.22, 0.21, 0.11), seed, tone=lambda P: 0.35 + 0.3 * P[:, 2] / 0.11, second=sec)]


@piece("cheese_wheel", **T())
def cheese_wheel(seed=9621):
    """Whole cheese wheel, 0.28 across and 0.10 tall."""
    return [solid("cheese", [(0.0, 0.0), (0.125, 0.0), (0.138, 0.012), (0.14, 0.05), (0.138, 0.088), (0.125, 0.1), (0.0, 0.1)], segs=16, seed=seed, rough=0.002)]


@piece("cheese_wedge", **T(size=256))
def cheese_wedge(seed=9622):
    """A cut wedge of cheese, 0.13 long: pale inside, rind on the back."""
    p = strap("cheese", [(0, 0.0, 0.045), (0, 0.065, 0.045), (0, 0.13, 0.045)], 0.1, 0.09, up=(0, 0, 1), sc=lambda u: np.stack([0.04 + 0.96 * u, np.ones(len(u))], 1), seed=seed, chamfer=0.004)
    a = np.tile([0.62, 0.0, 0.0], (len(p.hv), 1)); a[:, 1] = 0.8 * (1 - smooth(p.hv[:, 1], 0.118, 0.128)); p.aux = a
    return [p.move(0, -0.065, 0)]


@piece("apples_three", **T())
def apples_three(seed=9623):
    """Three apples, 0.08 each, two on the table and one resting on them."""
    parts = []
    for i, (x, y, z) in enumerate(((-0.043, 0.0, 0.0), (0.043, 0.005, 0.0), (0.0, 0.02, 0.058))):
        a = blob("apple", (0.08, 0.08, 0.072), seed + i, second=lambda P, s=seed + i: 0.75 * fbm(P / 0.05 + s, s, 2) + 0.2)
        parts.append(a.move(x, y, z))
        parts.append(wire("stem", [(x, y, z + 0.066), (x + 0.003, y, z + 0.08), (x + 0.008, y + 0.002, z + 0.088)], 0.0016, segs=3, n_lo=3, n_hi=10, seed=seed + 5 + i, up=(0, 1, 0)))
    return parts


@piece("fish_on_board", **T())
def fish_on_board(seed=9624):
    """A whole fish, 0.35 long, lying on its side on a wooden board."""
    parts = [obox(DARKW, 0.42, 0.2, 0.022, chamfer=0.004, seed=seed)]
    path = lambda n: np.stack([np.linspace(-0.175, 0.175, n), np.zeros(n), np.zeros(n)], 1)
    def sc(u):
        body = np.sin(np.clip(u / 0.8, 0, 1) * math.pi) ** 0.55 * (1 - 0.35 * u) + 0.06
        tail = smooth(u, 0.8, 1.0) * 0.8
        thick = body * 0.42 * (1 - smooth(u, 0.74, 0.86)) + 0.05
        return np.stack([thick, np.maximum(body, tail)], 1)
    def disp(s, t, P, N, L, T):
        return 0.0012 * np.sin(s / 0.008 * math.pi) * np.sin(t / 0.008 * math.pi) * smooth(s / L, 0.22, 0.3) * (1 - smooth(s / L, 0.72, 0.8))
    f = sweep("fish", path(13), mk.circle_profile(0.05, 8), path(110), mk.circle_profile(0.05, 40), up=(0, 0, 1), caps=True,
              scale_lo=sc(np.linspace(0, 1, 13)), scale_hi=sc(np.linspace(0, 1, 110)), disp=disp, seed=seed + 1)
    a = np.tile([0.5, 0.0, 0.0], (len(f.hv), 1))
    a[:, 0] = 0.2 + 0.4 * smooth(-f.hv[:, 2], -0.03, 0.03); a[:, 1] = 0.45 * smooth(-f.hv[:, 2], 0.0, 0.035); f.aux = a
    f.rot(90, "X")
    parts.append(f.move(0, 0, 0.022 + 0.05 * 0.47 * 0.9))
    parts.append(solid("ciron", [(0.0, 0.0), (0.004, 0.001), (0.0, 0.003)], segs=6, seed=seed + 2).move(-0.135, 0.012, 0.022 + 0.034))
    return parts


def _on_plate(parts, seed):
    return [vessel(DARKW, [(0.08, 0.0), (0.095, 0.006), (0.135, 0.02), (0.14, 0.024)], wall=0.007, floor=0.008, segs=16, seed=seed)] + [p.move(0, 0, 0.008) for p in parts]


@piece("joint_on_plate", **T())
def joint_on_plate(seed=9625):
    """A cooked joint, 0.25 long, with the bone end showing, on a wooden plate."""
    j = blob("meat", (0.19, 0.13, 0.1), seed, tone=lambda P: 0.4 + 0.5 * fbm(P / 0.04 + seed, seed, 3), second=lambda P: 0.6 * smooth(fbm(P / 0.03, seed + 1, 2), 0.1, 0.5))
    b = wire("bonew", [(0.07, 0, 0.06), (0.12, 0.005, 0.07), (0.145, 0.008, 0.075)], 0.011, segs=6, n_lo=4, n_hi=24, seed=seed + 2, taper=lambda t: 0.8 + 0.5 * smooth(t, 0.7, 1.0), up=(0, 1, 0))
    return _on_plate([j.move(-0.02, 0, 0), b], seed + 5)


@piece("cabbage", **T())
def cabbage(seed=9626):
    """A cabbage, 0.20 across: a tight head inside looser outer leaves."""
    head = blob("leaf", (0.15, 0.15, 0.14), seed, tone=lambda P: 0.55 + 0.3 * P[:, 2] / 0.14, second=lambda P: smooth(np.abs(fbm(P / 0.03 + seed, seed, 2)), 0.0, 0.08) * -0.7 + 0.7)
    parts = [head.move(0, 0, 0.005)]
    for k in range(5):
        a = k * 2 * math.pi / 5 + 0.3
        q = np.linspace(0, 1, 9)
        prof_pts = np.stack([0.05 + 0.055 * np.sin(q * math.pi * 0.62) , np.zeros(9), 0.005 + 0.12 * q], 1)
        leafp = strap("leaf", prof_pts, 0.13, 0.006, n_lo=6, up=(1, 0, 0), sc=lambda u: np.stack([np.sin(np.clip(0.15 + 0.85 * u, 0, 1) * math.pi) ** 0.6 + 0.05, np.ones(len(u))], 1), seed=seed + 1 + k, chamfer=0.002,
                      disp=lambda s, t, P, N, L, T, kk=k: 0.003 * fbm(np.stack([s, t, s * 0], 1) / 0.03 + kk, seed + kk, 2))
        aa = np.tile([0.3, 0.0, 0.0], (len(leafp.hv), 1)); aa[:, 0] = 0.25 + 0.2 * leafp.hv[:, 2] / 0.12; leafp.aux = aa
        leafp.rot(math.degrees(a), "Z")
        parts.append(leafp)
    return parts


@piece("carrots_bunch", **T())
def carrots_bunch(seed=9627):
    """Five carrots tied with their tops on, 0.18 of root. Lies flat, tops toward +Y."""
    parts = []
    r = rng(seed)
    for i in range(5):
        x = (i - 2) * 0.016; ang = (i - 2) * 0.09
        z = 0.011 + (0.014 if i % 2 else 0.0)
        tip = (x - math.sin(ang) * 0.17, -0.17 * math.cos(ang), z * 0.6)
        top = (x * 0.5, 0.0, z)
        parts.append(wire("carrot", [tip, ((tip[0] + top[0]) / 2, -0.085, z * 0.9), top], 0.011, segs=5, n_lo=4, n_hi=30, seed=seed + i, taper=lambda t: 0.12 + 0.88 * t ** 0.6, up=(0, 0, 1)))
        for j in range(2):
            ex = x * 0.5 + r.uniform(-0.03, 0.03)
            parts.append(wire("stem", [top, (x * 0.4, 0.03, z + 0.004), (ex, 0.09 + r.uniform(0, 0.03), z + r.uniform(0, 0.015))], 0.0035, segs=3, n_lo=3, n_hi=14, seed=seed + 10 + i * 2 + j, taper=lambda t: 1 - 0.6 * t, up=(0, 0, 1)))
    parts.append(wire("cord", ring_path(0.028, 13, "y")[0] * np.array([1, 1, 0.55]) + np.array([0, 0.022, 0.016]), 0.0022, segs=3, n_lo=9, n_hi=40, seed=seed + 30, caps=False, up=(0, 1, 0)))
    return parts


@piece("sausages_string", **T())
def sausages_string(seed=9628):
    """A string of six sausages in a loop, 0.30 long. Lies flat."""
    parts = []
    n = 6
    for k in range(n):
        a0 = k * 2 * math.pi / n + 0.1; a1 = (k + 1) * 2 * math.pi / n - 0.1
        a = np.linspace(a0, a1, 9)
        pts = np.stack([0.075 * np.cos(a), 0.13 * np.sin(a), np.full(9, 0.017)], 1)
        parts.append(wire("meat", pts, 0.017, segs=6, n_lo=5, n_hi=30, seed=seed + k, taper=lambda t: 0.25 + 0.75 * np.sin(np.clip(t, 0.02, 0.98) * math.pi) ** 0.35, up=(0, 0, 1)))
    a = np.linspace(0, 2 * math.pi, 25)
    parts.append(wire("cord", np.stack([0.075 * np.cos(a), 0.13 * np.sin(a), np.full(25, 0.017)], 1), 0.003, segs=3, n_lo=25, n_hi=80, seed=seed + 9, caps=False, up=(0, 0, 1)))
    return parts


@piece("fowl_on_plate", **T())
def fowl_on_plate(seed=9629):
    """A roast fowl, 0.24 long, on a wooden plate."""
    tn = lambda P: 0.45 + 0.4 * fbm(P / 0.05 + seed, seed, 3) + 0.2 * P[:, 2] / 0.12
    body = blob("fowl", (0.2, 0.14, 0.12), seed, tone=tn, second=lambda P: 0.5 * smooth(fbm(P / 0.04, seed + 3, 2), 0.15, 0.5))
    parts = [body]
    for s in (-1, 1):
        leg = blob("fowl", (0.09, 0.05, 0.05), seed + 2 + s, tone=tn)
        leg.rot(-25 * s, "Z"); parts.append(leg.move(0.075, s * 0.062, 0.03))
        parts.append(wire("bonew", [(0.11, s * 0.075, 0.055), (0.135, s * 0.082, 0.062)], 0.005, segs=4, n_lo=2, n_hi=8, seed=seed + 6 + s, up=(0, 0, 1)))
        wing = blob("fowl", (0.08, 0.03, 0.04), seed + 8 + s, tone=tn)
        parts.append(wing.move(-0.03, s * 0.068, 0.05))
    return _on_plate(parts, seed + 20)


# ---- cookware --------------------------------------------------------------------------------------------------------

def _bail(mat, r, z, h, seed, thick=0.005):
    """A wire bail handle standing over a pot: ends at (+-r, 0, z), top at z + h, with a small lug at each end."""
    a = np.linspace(0, math.pi, 17)
    pts = np.stack([r * np.cos(a), np.zeros(17), z + h * np.sin(a) ** 0.8], 1)
    parts = [wire(mat, pts, thick, segs=5, n_lo=11, n_hi=60, seed=seed, up=(0, 1, 0))]
    for s in (-1, 1):
        parts.append(obox(mat, 0.012, 0.02, 0.03, chamfer=0.003, seed=seed + 2 + s).move(s * (r + 0.002), 0, z - 0.02))
    return parts


@piece("pot_iron", **T())
def pot_iron(seed=9640):
    """Iron cooking pot, 0.30 across, with a bail handle standing up."""
    parts = [vessel(IRON, [(0.12, 0.0), (0.135, 0.008), (0.148, 0.05), (0.15, 0.15), (0.156, 0.16), (0.156, 0.17)], wall=0.008, segs=16, seed=seed, rough=0.0015)]
    return parts + _bail(IRON, 0.156, 0.16, 0.14, seed + 1, 0.006)


@piece("pan_iron", **T())
def pan_iron(seed=9641):
    """Iron frying pan, 0.28 across, with a long flat handle ending in an open hanging hook."""
    parts = [vessel(IRON, [(0.105, 0.0), (0.115, 0.004), (0.136, 0.04), (0.14, 0.046)], wall=0.006, floor=0.006, segs=16, seed=seed, rough=0.001)]
    parts.append(strap(IRON, [(0.132, 0, 0.04), (0.2, 0, 0.05), (0.3, 0, 0.056), (0.335, 0, 0.056), (0.35, 0.014, 0.056), (0.335, 0.026, 0.056)], 0.022, 0.007, n_lo=8, up=(0, 0, 1), sc=lambda u: np.stack([1 - 0.45 * smooth(u, 0.75, 0.9), np.ones(len(u))], 1), seed=seed + 1))
    return parts


@piece("cauldron_small", **T())
def cauldron_small(seed=9642):
    """Round-bellied iron cauldron, 0.35 across, on three short legs, with a bail handle."""
    body = vessel(IRON, [(0.06, 0.035), (0.12, 0.05), (0.162, 0.1), (0.175, 0.16), (0.16, 0.215), (0.148, 0.235), (0.158, 0.245), (0.158, 0.255)], wall=0.009, segs=16, seed=seed, rough=0.002)
    parts = [body]
    for k in range(3):
        a = k * 2 * math.pi / 3 + 0.5
        parts.append(wire(IRON, [(0.125 * math.cos(a), 0.125 * math.sin(a), 0.0), (0.118 * math.cos(a), 0.118 * math.sin(a), 0.03), (0.105 * math.cos(a), 0.105 * math.sin(a), 0.058)], 0.012, segs=5, n_lo=3, n_hi=14, seed=seed + 1 + k, taper=lambda t: 0.75 + 0.5 * t, up=(math.cos(a), math.sin(a), 0)))
    return parts + _bail(IRON, 0.158, 0.245, 0.16, seed + 5, 0.006)


@piece("ladle_iron", **T(size=256))
def ladle_iron(seed=9643):
    """Iron ladle, 0.35 long, with an open hook at the end of the handle. Lies with the bowl on the table."""
    parts = [vessel(DIRON, [(0.012, 0.0), (0.03, 0.006), (0.043, 0.022), (0.046, 0.036)], wall=0.004, floor=0.004, segs=12, seed=seed, rough=0.0005)]
    parts.append(strap(DIRON, [(0.043, 0, 0.032), (0.12, 0, 0.07), (0.24, 0, 0.12), (0.305, 0, 0.143), (0.32, 0.01, 0.146), (0.31, 0.02, 0.144)], 0.009, 0.005, n_lo=8, up=(0, 1, 0), seed=seed + 1))
    return parts


@piece("kettle_copper", **T())
def kettle_copper(seed=9644):
    """Copper kettle, 0.25 tall to the top of its handle, with a lid, spout and fixed arched handle."""
    body = solid(COPPER, [(0.0, 0.0), (0.075, 0.0), (0.085, 0.006), (0.098, 0.04), (0.1, 0.075), (0.085, 0.115), (0.058, 0.135), (0.058, 0.14), (0.06, 0.145), (0.04, 0.156), (0.012, 0.16), (0.01, 0.168), (0.017, 0.175), (0.012, 0.184), (0.0, 0.186)], segs=14, seed=seed, rough=0.0012)
    parts = [body]
    parts.append(wire(COPPER, [(0.09, 0, 0.06), (0.13, 0, 0.085), (0.15, 0, 0.125), (0.168, 0, 0.14)], 0.017, segs=6, n_lo=5, n_hi=30, seed=seed + 1, taper=lambda t: 1 - 0.55 * t, up=(0, 1, 0)))
    a = np.linspace(0.12, math.pi - 0.12, 15)
    parts.append(strap(BRASS, np.stack([0.062 * np.cos(a), np.zeros(15), 0.135 + 0.115 * np.sin(a) ** 0.75], 1), 0.014, 0.005, n_lo=11, up=(0, 1, 0), seed=seed + 2))
    return parts


@piece("pot_clay_lidded", **T())
def pot_clay_lidded(seed=9645):
    """Lidded clay cooking pot, 0.25 across, with two lug handles and a knobbed lid."""
    body = solid(CLAY, [(0.0, 0.0), (0.075, 0.0), (0.09, 0.008), (0.12, 0.06), (0.125, 0.1), (0.108, 0.14), (0.1, 0.152), (0.108, 0.158), (0.108, 0.164),
                        (0.1, 0.17), (0.07, 0.186), (0.03, 0.194), (0.016, 0.198), (0.014, 0.206), (0.024, 0.214), (0.02, 0.224), (0.0, 0.227)], segs=14, seed=seed, rough=0.002)
    parts = [body]
    for s in (-1, 1):
        parts.append(strap(CLAY, arc((s * 0.118, 0, 0.125), (s * 0.123, 0, 0.085), (s * 0.03, 0, 0), 9), 0.03, 0.012, n_lo=5, up=(0, 1, 0), seed=seed + 2 + s))
    return parts
