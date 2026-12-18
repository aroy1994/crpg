"""r3 props, household and yard: child's toys, broom, mop, mop bucket, wheelbarrow (empty and with spoil), the
soldiers' shaving wash-stand, an eel trap, and a hen coop (no hens; animals are Meshy's job).
docs/world-objects.md, "Missing models (draft)". Front faces -Y; pivot on the base centre unless noted."""
from common import *
from pieces_night import ground_trim, nail_heads


def S(**o):
    d = dict(size=512, cage=0.008, ray=0.025); d.update(o); return d


def T(**o):
    d = dict(size=1024, cage=0.02, ray=0.06); d.update(o); return d


def rot_x(parts, deg, about=(0, 0, 0)):
    a = np.asarray(about, float)
    for p in parts:
        p.move(*(-a)).rot(deg, "X").move(*a)
    return parts


# ---- child's toys ----------------------------------------------------------------------------------------------------

@piece("toy_horse", "toys", **S())
def toy_horse(seed=11000):
    """A carved wooden pull-horse on a little wheeled board: a rounded body, arched neck and head, four peg legs,
    a red saddle cloth worn to the wood at its edges, a rope tail and a pull cord. About 0.27 m long."""
    parts = [bx(OAK, 0.26, 0.09, 0.018, seed=seed).move(0, 0, 0.032)]
    for i, (x, y) in enumerate([(-0.09, -0.05), (0.09, -0.05), (-0.09, 0.05), (0.09, 0.05)]):
        parts.append(solid(OAK, [(0.0, -0.007), (0.026, -0.007), (0.028, 0.0), (0.026, 0.007), (0.0, 0.007)], segs=10, seed=seed + 1 + i).rot(90, "X").move(x, y, 0.028))
    parts.append(rod_between(IRON, (-0.09, -0.06, 0.028), (-0.09, 0.06, 0.028), 0.004, segs=5, seed=seed + 6))
    parts.append(rod_between(IRON, (0.09, -0.06, 0.028), (0.09, 0.06, 0.028), 0.004, segs=5, seed=seed + 7))
    parts.append(blob(OAK, (0.065, 0.065, 0.17), seed=seed + 10, segs=12, lat=6, lumpy=0.003).move(0, 0, -0.085).rot(90, "Y").move(-0.005, 0, 0.125))
    for i, (x, y) in enumerate([(-0.06, -0.02), (0.055, -0.02), (-0.06, 0.02), (0.055, 0.02)]):
        parts.append(solid(OAK, [(0.0, 0.0), (0.012, 0.0), (0.011, 0.05), (0.013, 0.085), (0.0, 0.085)], segs=7, seed=seed + 20 + i).move(x, y, 0.04))
    neck = [(0.06, 0, 0.14), (0.085, 0, 0.18), (0.1, 0, 0.215)]
    parts.append(strap(OAK, neck, 0.036, 0.05, n_lo=3, up=(0, 1, 0), seed=seed + 30))
    head = blob(OAK, (0.082, 0.036, 0.042), seed=seed + 31, segs=10, lat=5, lumpy=0.002)
    parts.append(head.move(0, 0, -0.021).rot(35, "Y").move(0.128, 0, 0.207))   # muzzle down
    for i, y in enumerate((-0.008, 0.008)):
        parts.append(solid(OAK, [(0.0, 0.0), (0.006, 0.0), (0.0, 0.022)], segs=5, seed=seed + 32 + i).move(0.1, y, 0.232))
    parts.append(strap("wool_brown", [(0.06, 0, 0.17), (0.085, 0, 0.205), (0.1, 0, 0.235)], 0.012, 0.016, n_lo=3, up=(0, 1, 0), seed=seed + 34))
    parts.append(wire("rope", [(-0.083, 0, 0.13), (-0.105, 0, 0.115), (-0.115, 0, 0.08)], 0.008, segs=5, n_lo=3, n_hi=12, seed=seed + 35))
    # saddle cloth: painted red, worn
    sad = ccw([(-0.04, -0.045), (0.035, -0.045), (0.035, 0.045), (-0.04, 0.045)])
    for side in (-1, 1):
        parts.append(relief("toy_paint_red", [(a, b) for a, b in [(-0.035, 0.0), (0.03, 0.0), (0.028, -0.04), (-0.033, -0.04)]], 0.0012,
                            (0, side * 0.032, 0.16), (side * -1.0, 0, 0) if side < 0 else (1.0, 0, 0), (0, 0, 1), res=0.003, seed=seed + 40 + side))
    parts.append(relief("toy_paint_red", sad, 0.0012, (0, 0, 0.1615), (1, 0, 0), (0, 1, 0), res=0.003, seed=seed + 43))
    # pull cord from the front of the board
    cord = [(0.13, 0, 0.04), (0.15, 0.003, 0.022), (0.175, 0.01, 0.008), (0.21, 0.025, 0.004), (0.25, 0.038, 0.004), (0.29, 0.036, 0.004), (0.33, 0.045, 0.004)]
    parts.append(wire("rope", cord, 0.003, segs=4, n_lo=5, n_hi=40, seed=seed + 50))
    return ground_trim(parts)


@piece("toy_rag_doll", "toys", **S())
def toy_rag_doll(seed=11050):
    """A rag doll dropped on its back: a linen head and body, a blue dress, stitched-cloth arms and legs, brown yarn
    hair, a kerchief; two dark thread stitches for eyes and nothing else on the face. About 0.33 m long, along Y."""
    parts = []
    parts.append(blob("linen", (0.085, 0.08, 0.075), seed=seed, segs=12, lat=6, lumpy=0.003).move(0, 0.12, 0.0))
    parts.append(blob("cloth_blue", (0.11, 0.15, 0.06), seed=seed + 1, segs=12, lat=6, lumpy=0.004).move(0, 0.0, 0.0))
    parts.append(blob("cloth_blue", (0.15, 0.1, 0.045), seed=seed + 2, segs=12, lat=5, lumpy=0.005).move(0, -0.085, 0.0))
    parts.append(blob("cloth_red", (0.095, 0.05, 0.03), seed=seed + 3, segs=10, lat=4, lumpy=0.002).move(0, 0.075, 0.032))   # kerchief at the neck
    for side in (-1, 1):
        arm = [(side * 0.045, 0.04, 0.03), (side * 0.085, 0.0, 0.02), (side * 0.105, -0.04, 0.012)]
        parts.append(wire("linen", arm, 0.013, segs=6, n_lo=3, n_hi=20, seed=seed + 10 + side))
        leg = [(side * 0.03, -0.12, 0.014), (side * 0.04, -0.17, 0.012), (side * 0.045, -0.21, 0.012)]
        parts.append(wire("linen", leg, 0.014, segs=6, n_lo=3, n_hi=20, seed=seed + 20 + side))
        parts.append(blob("leather", (0.032, 0.04, 0.026), seed=seed + 30 + side, segs=8, lat=4, lumpy=0.001).move(side * 0.046, -0.225, 0.0))
    # yarn hair: a cap over the crown and two short plaits lying out on the ground
    parts.append(blob("wool_brown", (0.094, 0.062, 0.07), seed=seed + 40, segs=12, lat=6, lumpy=0.004).move(0, 0.148, 0.004))
    for side in (-1, 1):
        plait = [(side * 0.04, 0.14, 0.03), (side * 0.06, 0.15, 0.012), (side * 0.085, 0.17, 0.008), (side * 0.1, 0.19, 0.008)]
        parts.append(wire("wool_brown", plait, 0.008, segs=5, n_lo=3, n_hi=16, seed=seed + 42 + side))
        parts.append(blob("cloth_red", (0.016, 0.016, 0.014), seed=seed + 45 + side, segs=6, lat=3, lumpy=0.0).move(side * 0.1, 0.19, 0.001))
    for side in (-1, 1):
        parts.append(relief("ink", ccw([(-0.006, -0.002), (0.006, -0.002), (0.006, 0.002), (-0.006, 0.002)]), 0.0008,
                            (side * 0.016, 0.115, 0.0752), (1, 0, 0), (0, 1, 0), res=0.0, seed=seed + 50 + side))
    return ground_trim(parts)


@piece("toy_hoop", "toys", **S(size=512))
def toy_hoop(seed=11100):
    """A bowling hoop of bent ash lying on the ground, its lapped joint bound with cord, and the stick to drive it
    lying across. Hoop 0.56 m across."""
    parts = [hoop("ashwood", 0.28, 0.0, 0.022, t=0.007, segs=28, seed=seed)]
    for k in range(5):
        a = 0.3 + k * 0.035
        parts.append(solid("rope", [(0.0, -0.013), (0.0115, -0.013), (0.0115, 0.013), (0.0, 0.013)], segs=6, seed=seed + 2 + k)
                     .rot(90, "X").rot(math.degrees(a) + 90, "Z").move(0.28 * math.cos(a), 0.28 * math.sin(a), 0.011))
    stick = shaft(0.46, 0.009, mat="ashwood", seed=seed + 10)
    parts.append(stick.rot(90, "Y").rot(-25, "Z").move(-0.2, -0.12, 0.009))
    return ground_trim(parts)


# ---- broom, mop, bucket ------------------------------------------------------------------------------------------------

def twig_bundle(L, r0, r1, n, seed, mat="broomtwig"):
    """A besom's head: a low cone, with n twigs as a high-only fringe baked onto it. Built upright from z = 0 (tips)
    to L (the binding)."""
    rng = np.random.default_rng(seed)
    core = solid(mat, [(0.0, 0.0), (r1 * 0.85, 0.0), (r1 * 0.98, 0.03), (r0 * 1.0, L * 0.85), (r0 * 0.9, L), (0.0, L)], segs=10, seed=seed)
    parts = [core]
    for k in range(n):
        a = rng.uniform(0, 2 * math.pi); f = rng.uniform(0.6, 1.0)
        top = (math.cos(a) * r0 * 0.8 * f, math.sin(a) * r0 * 0.8 * f, L * 0.95)
        bot = (math.cos(a) * r1 * f * rng.uniform(0.95, 1.1), math.sin(a) * r1 * f * rng.uniform(0.95, 1.1), rng.uniform(-0.01, 0.03))
        mid = ((top[0] + bot[0]) / 2 + rng.normal(0, 0.006), (top[1] + bot[1]) / 2 + rng.normal(0, 0.006), L * 0.45)
        parts.append(wire(mat, [top, mid, bot], rng.uniform(0.0025, 0.004), segs=4, n_lo=3, n_hi=16, seed=seed + 10 + k).high_only())
    return parts


def leaning(parts, top_y=0.0, lean_deg=16.0, foot_y=None):
    """Turns a piece built upright along +Z (foot at the origin) so it leans back toward +Y, its top touching a wall
    on y = top_y. Returns the parts; the pivot ends up on the floor at the wall face below the top."""
    for p in parts:
        p.rot(-lean_deg, "X")
    lo, hi = low_bounds(parts)
    for p in parts:
        p.move(0, top_y - hi[1], -lo[2])
    return parts


@piece("broom", "house", **S(size=512))
def broom(seed=11200):
    """A besom: a birch-twig head bound twice with withy on an ash handle, 1.45 m, leaning against a wall on +Y.
    Pivot: the floor at the wall face, under the handle's top."""
    parts = []
    head = twig_bundle(0.42, 0.04, 0.12, 70, seed)
    parts += head
    for i, z in enumerate((0.34, 0.39)):
        parts.append(hoop("wicker", 0.041 - (z - 0.34) * 0.05, z, 0.02, t=0.006, segs=10, seed=seed + 100 + i))
    parts.append(shaft(1.15, 0.016, mat="ashwood", seed=seed + 110).move(0, 0, 0.3))
    return ground_trim(leaning(parts, lean_deg=16))


def mop_head(seed, n=40, L=0.32, r=0.06, wet=True):
    """A mop head: a mass of grey cotton strands hanging from a clamp, built upright from z = 0 (strand ends) up."""
    rng = np.random.default_rng(seed)
    core = solid("mopstring", [(0.0, 0.0), (r * 1.5, 0.0), (r * 1.45, 0.05), (r * 1.1, L * 0.7), (r * 0.8, L), (0.0, L)], segs=10, seed=seed)
    parts = [core]
    for k in range(n):
        a = rng.uniform(0, 2 * math.pi)
        top = (math.cos(a) * r * 0.7, math.sin(a) * r * 0.7, L)
        bot = (math.cos(a) * r * 1.5 * rng.uniform(0.8, 1.1), math.sin(a) * r * 1.5 * rng.uniform(0.8, 1.1), rng.uniform(0.0, 0.04))
        mid = ((top[0] + bot[0]) / 2 * 1.15, (top[1] + bot[1]) / 2 * 1.15, L * 0.5)
        parts.append(wire("mopstring", [top, mid, bot], 0.006, segs=4, n_lo=3, n_hi=16, seed=seed + 10 + k).high_only())
    return parts


@piece("mop", "house", **S(size=512))
def mop(seed=11250):
    """A rag mop: grey cotton strands clamped to an ash handle with an iron collar, 1.4 m, leaning against a wall on
    +Y. Pivot: the floor at the wall face, under the handle's top."""
    parts = mop_head(seed)
    parts.append(hoop("ironw", 0.038, 0.3, 0.05, t=0.005, segs=10, seed=seed + 100))
    parts.append(shaft(1.12, 0.016, mat="ashwood", seed=seed + 110).move(0, 0, 0.3))
    return ground_trim(leaning(parts, lean_deg=14))


def bucket(seed, h=0.32, r=0.16, mat=OAK):
    """A coopered wooden bucket with two iron hoops, ears and an iron bail, open, with grey water in it."""
    out = [(r * 0.86, 0.0), (r * 0.9, 0.02), (r, h)]
    parts = [vessel(mat, out, wall=0.012, floor=0.02, segs=16, seed=seed, disp=staves(14, 0.002, 0.004))]
    parts.append(hoop("ironw", r * 0.89 + 0.002, 0.04, 0.025, t=0.003, segs=16, seed=seed + 1))
    parts.append(hoop("ironw", r * 0.97 + 0.002, h - 0.06, 0.025, t=0.003, segs=16, seed=seed + 2))
    parts.append(solid("water", [(0.0, 0.0), (r * 0.93, 0.0), (r * 0.93, 0.004), (0.0, 0.004)], segs=16, seed=seed + 3).move(0, 0, h * 0.72))
    for side in (-1, 1):
        parts.append(bx(mat, 0.03, 0.025, 0.05, seed=seed + 4 + side).move(side * (r + 0.005), 0, h - 0.045))
    bail = [(-r - 0.01, 0, h - 0.02)] + [(-(r + 0.01) * math.cos(t), 0, h - 0.02 + 0.05 * math.sin(t) + 0.0) for t in np.linspace(0.15, math.pi - 0.15, 8)] + [(r + 0.01, 0, h - 0.02)]
    bail = [(x, 0.0, z) for x, _, z in bail]
    parts.append(wire("ironw", np.array(bail), 0.004, segs=4, n_lo=10, n_hi=60, seed=seed + 8))
    # the bail lies down over the back rim
    parts[-1].move(0, 0, -(h - 0.02)).rot(-75, "X").move(0, 0, h - 0.02)
    return parts


@piece("mop_bucket", "house", **S(size=1024))
def mop_bucket(seed=11300):
    """A wooden bucket of grey water with the mop standing in it, its handle leaning on the rim."""
    parts = bucket(seed)
    m = mop_head(seed + 50, n=30, L=0.28, r=0.055)
    m.append(hoop("ironw", 0.035, 0.26, 0.045, t=0.005, segs=10, seed=seed + 60))
    m.append(shaft(1.12, 0.016, mat="ashwood", seed=seed + 61).move(0, 0, 0.27))
    for p in m:
        p.rot(-13, "X").rot(25, "Z").move(0.01, -0.02, 0.03)
    parts += m
    return ground_trim(parts)


# ---- wheelbarrow -------------------------------------------------------------------------------------------------------

def barrow(seed, load=False):
    """A wooden barrow: two long handles that are also the frame, a spoked wheel between their front ends, a flared
    plank tray with iron corner straps, two back legs; front to -X... built with the wheel at +X, handles toward -X."""
    rng = np.random.default_rng(seed)
    parts = []
    wr = 0.22
    hx0, hx1 = -0.95, 0.42           # handles: grip end to the wheel
    for i, s in enumerate((-1, 1)):
        a = (hx0, s * 0.29, 0.56); b = (-0.2, s * 0.2, 0.36); c = (hx1, s * 0.07, wr)
        parts.append(beam_between(OAK, a, b, 0.05, 0.06, up=(0, 0, 1), seed=seed + i, chamfer=0.012, chip=0.008))
        parts.append(beam_between(OAK, b, c, 0.05, 0.06, up=(0, 0, 1), seed=seed + 2 + i, chamfer=0.012, chip=0.008))
        parts.append(solid(OAK, [(0.0, 0.0), (0.022, 0.0), (0.024, 0.12), (0.02, 0.15), (0.0, 0.15)], segs=8, seed=seed + 4 + i).rot(-90, "Y").move(hx0 + 0.02, s * 0.29, 0.56))
        parts.append(beam_between(OAK, (-0.48, s * 0.24, 0.0), (-0.48, s * 0.235, 0.46), 0.05, 0.05, up=(1, 0, 0), seed=seed + 6 + i, chamfer=0.01, chip=0.008))
        parts.append(beam_between(OAK, (-0.48, s * 0.24, 0.12), (-0.25, s * 0.205, 0.33), 0.035, 0.035, up=(0, 1, 0), seed=seed + 8 + i, chamfer=0.008))
    parts += [p.move(hx1 - 0.0, 0, wr) for p in wheel(wr, 0.06, 6, seed=seed + 20, hub_len=0.16)]
    parts.append(rod_between("ironw", (hx1, -0.09, wr), (hx1, 0.09, wr), 0.012, segs=6, seed=seed + 30))
    for i, x in enumerate((-0.42, -0.05)):
        parts.append(beam_between(OAK, (x, -0.27, 0.38 + (x + 0.42) * -0.1), (x, 0.27, 0.38 + (x + 0.42) * -0.1), 0.05, 0.04, seed=seed + 32 + i, chamfer=0.01))
    # tray: bottom boards, flared sides and back, sloped front
    z0 = 0.4
    for i in range(4):
        y = -0.18 + i * 0.12
        parts.append(plank(OAK, (-0.5, y, z0), (0.08, y, z0 - 0.04), 0.118, 0.025, seed=seed + 40 + i, chip=0.006))
    for i, s in enumerate((-1, 1)):
        parts.append(beam_between(OAK, (-0.52, s * 0.27, z0 + 0.13), (0.12, s * 0.25, z0 + 0.09), 0.022, 0.24, up=(0, -s * 0.35, 1), seed=seed + 50 + i, chamfer=0.006, chip=0.008))
        for j, x in enumerate((-0.5, 0.08)):
            parts.append(strap("ironw", [(x, s * 0.262, z0 - 0.0), (x, s * 0.29, z0 + 0.24)], 0.03, 0.004, n_lo=2, up=(1, 0, 0), seed=seed + 54 + j + 2 * i))
    parts.append(beam_between(OAK, (-0.56, -0.26, z0 + 0.12), (-0.56, 0.26, z0 + 0.12), 0.022, 0.24, up=(1, 0, 0.3), seed=seed + 60, chamfer=0.006, chip=0.008))
    parts.append(beam_between(OAK, (0.15, -0.24, z0 + 0.1), (0.15, 0.24, z0 + 0.1), 0.022, 0.22, up=(-1, 0, 0.7), seed=seed + 61, chamfer=0.006, chip=0.008))
    if load:
        for k in range(14):
            r_ = rng.uniform(0.05, 0.1)
            parts.append(mk.lump("stone", r_, seed=seed + 70 + k, squash=(1, 0.9, 0.7), sub_lo=1, sub_hi=4, angular=0.3)
                         .move(rng.uniform(-0.38, 0.02), rng.uniform(-0.15, 0.15), z0 + 0.04 + r_ * 0.6 + (k % 3) * 0.04))
        parts.append(blob("earth", (0.55, 0.42, 0.14), seed=seed + 90, lumpy=0.02).move(-0.2, 0, z0 - 0.01))
    for p in parts:
        p.move(0.27, 0, 0)          # centre the footprint on the origin
    return ground_trim(parts)


@piece("wheelbarrow", "yard", **T())
def wheelbarrow(seed=11400):
    """An empty wooden wheelbarrow; the wheel toward +X, handles toward -X, standing on its wheel and back legs."""
    return barrow(seed)


@piece("wheelbarrow_spoil", "yard", **T())
def wheelbarrow_spoil(seed=11400):
    """The same barrow loaded with mine spoil: broken rock on a heap of earth."""
    return barrow(seed, load=True)


# ---- the soldiers' wash-stand --------------------------------------------------------------------------------------------

@piece("wash_stand_shaving", "camp", **T(size=1024))
def wash_stand_shaving(seed=11500):
    """A camp wash-stand: a plank top on four splayed legs with a low shelf, a tin basin of water set in it, a jug on
    the shelf, a back post carrying a small polished steel mirror on a nail, a closed razor with a horn handle on the
    top, a leather strop hanging from a peg on the post, a linen towel over the front rail, a soap dish."""
    parts = []
    W, D, H = 0.62, 0.42, 0.78
    for i in range(3):
        y = -0.14 + i * 0.14
        parts.append(plank(OAK, (-W / 2, y, H - 0.012), (W / 2, y, H - 0.012), 0.138, 0.025, seed=seed + i, chip=0.006))
    for i, (x, y) in enumerate([(-0.26, -0.16), (0.26, -0.16), (-0.26, 0.16), (0.26, 0.16)]):
        parts.append(beam_between(OAK, (x * 1.12, y * 1.15, 0.0), (x, y, H - 0.025), 0.04, 0.04, up=(1, 0, 0), seed=seed + 10 + i, chamfer=0.008, chip=0.006))
    for i, y in enumerate((-0.17, 0.17)):
        parts.append(plank(OAK, (-0.28, y, 0.25), (0.28, y, 0.25), 0.03, 0.06, up=(0, 1, 0), seed=seed + 20 + i, chip=0.005))
    for i in range(3):
        y = -0.12 + i * 0.12
        parts.append(plank(OAK, (-0.27, y, 0.285), (0.27, y, 0.285), 0.11, 0.018, seed=seed + 24 + i, chip=0.004))
    parts.append(plank(OAK, (-W / 2 - 0.02, -0.235, H - 0.07), (W / 2 + 0.02, -0.235, H - 0.07), 0.02, 0.03, up=(0, 1, 0), seed=seed + 28, chip=0.004))
    for i, x in enumerate((-W / 2 - 0.0, W / 2)):
        parts.append(beam_between(OAK, (x, -0.2, H - 0.04), (x, -0.245, H - 0.07), 0.025, 0.025, seed=seed + 29 + i, chamfer=0.005))
    # basin and water
    parts.append(vessel("tin", [(0.1, H), (0.11, H + 0.005), (0.17, H + 0.08), (0.18, H + 0.085)], wall=0.004, floor=0.004, segs=20, seed=seed + 30).move(-0.06, -0.01, 0))
    parts.append(solid("water", [(0.0, 0.0), (0.158, 0.0), (0.158, 0.003), (0.0, 0.003)], segs=20, seed=seed + 31).move(-0.06, -0.01, H + 0.055))
    # jug on the shelf
    parts.append(vessel("stoneware", [(0.055, 0.0), (0.07, 0.04), (0.075, 0.1), (0.055, 0.17), (0.045, 0.2), (0.05, 0.22)], wall=0.005, floor=0.008, segs=14, seed=seed + 32).move(0.1, 0.02, 0.294))
    parts.append(strap("stoneware", rounded([(0.145, 0.02, 0.49), (0.19, 0.02, 0.47), (0.19, 0.02, 0.38), (0.165, 0.02, 0.36)], 0.02), 0.022, 0.01, n_lo=6, up=(0, 1, 0), seed=seed + 33))
    # back post, mirror, strop
    parts.append(post(OAK, 0.0, 0.18, H - 0.01, 1.42, 0.045, seed=seed + 40))
    parts.append(beam_between(OAK, (-0.05, 0.18, H + 0.04), (0.05, 0.18, H + 0.04), 0.06, 0.04, seed=seed + 41, chamfer=0.006))
    mz = 1.22
    parts.append(beam_between(OAK, (-0.11, 0.155, mz - 0.13), (0.11, 0.155, mz - 0.13), 0.018, 0.026, up=(0, 1, 0), seed=seed + 42, chamfer=0.004))
    parts.append(beam_between(OAK, (-0.11, 0.155, mz + 0.13), (0.11, 0.155, mz + 0.13), 0.018, 0.026, up=(0, 1, 0), seed=seed + 43, chamfer=0.004))
    for i, x in enumerate((-0.11, 0.11)):
        parts.append(beam_between(OAK, (x, 0.155, mz - 0.143), (x, 0.155, mz + 0.143), 0.018, 0.026, up=(1, 0, 0), seed=seed + 44 + i, chamfer=0.004))
    parts.append(bx("mirror_steel", 0.2, 0.004, 0.24, ch=0.001, seed=seed + 46).move(0, 0.148, mz - 0.12))
    parts.append(wire("cord", [(-0.06, 0.16, mz + 0.143), (0.0, 0.17, mz + 0.2), (0.06, 0.16, mz + 0.143)], 0.003, segs=4, n_lo=3, n_hi=14, seed=seed + 47))
    parts.append(rod_between("ironw", (0.0, 0.2, mz + 0.2), (0.0, 0.14, mz + 0.2), 0.003, segs=5, seed=seed + 48))
    parts.append(rod_between(OAK, (0.0225, 0.18, 1.0), (0.075, 0.18, 1.0), 0.008, segs=6, seed=seed + 49))
    strop = [(0.07, 0.172, 1.0), (0.075, 0.17, 0.92), (0.08, 0.168, 0.84)]
    parts.append(strap("leather_tan", strop, 0.05, 0.005, n_lo=3, up=(0, 1, 0), seed=seed + 50))
    parts.append(wire("leather", [(0.062, 0.18, 1.005), (0.07, 0.18, 1.02), (0.078, 0.18, 1.005)], 0.0035, segs=4, n_lo=3, n_hi=10, seed=seed + 51))
    # the razor, closed: horn scales with the blade folded between, lying on the top
    rz = bx("horn", 0.15, 0.018, 0.011, ch=0.003, seed=seed + 55).move(0, 0, H + 0.0)
    parts.append(rz.rot(20, "Z").move(0.2, -0.12, 0.0))
    parts.append(bx("steel", 0.03, 0.012, 0.006, ch=0.001, seed=seed + 56).move(0, 0, H + 0.003).rot(20, "Z").move(0.265, -0.096, 0.0))
    # soap dish and soap
    parts.append(vessel("tin", [(0.03, H), (0.045, H + 0.015)], wall=0.003, floor=0.003, segs=12, seed=seed + 57).move(0.2, 0.08, 0))
    parts.append(blob("tallow2", (0.055, 0.035, 0.022), seed=seed + 58, lumpy=0.002).move(0.2, 0.08, H + 0.004))
    # the towel over the front rail
    tw = cloth_strip("linen", -0.2, 0.05, H - 0.28, H - 0.05, t=0.006, wave=lambda x: 0.008 * np.sin(x * 40), nx_lo=6, y=-0.252, seed=seed + 60)
    parts.append(tw)
    parts.append(cloth_strip("linen", -0.2, 0.05, H - 0.2, H - 0.05, t=0.006, wave=lambda x: 0.006 * np.sin(x * 33 + 1), nx_lo=6, y=-0.218, seed=seed + 61))
    return ground_trim(parts)


# ---- eel trap ---------------------------------------------------------------------------------------------------------------

@piece("eel_trap", "river", **S(size=1024))
def eel_trap(seed=11600):
    """A woven willow eel trap lying on the bank: a long tapering basket 1.05 m with an inward funnel at its open
    mouth, hoops of split withy every so often, the narrow end plugged with a wooden bung tied in with cord. Lies
    along X, mouth toward -X."""
    L = 1.05
    out = [(0.035, 0.0), (0.05, 0.05), (0.09, 0.35), (0.13, 0.75), (0.15, 0.98), (0.155, L)]
    parts = [vessel("wicker", out, wall=0.008, floor=0.012, segs=14, seed=seed, disp=weave(0.018, 18, 0.0035))]
    funnel = [(0.05, 0.0), (0.09, 0.12), (0.135, 0.22)]
    parts.append(vessel("wicker", funnel, wall=0.006, floor=0.0, segs=12, seed=seed + 1, disp=weave(0.016, 16, 0.003)).move(0, 0, L - 0.22))
    for i, z in enumerate((0.2, 0.5, 0.8)):
        r = np.interp(z, [p[1] for p in out], [p[0] for p in out])
        parts.append(hoop("broomtwig", r + 0.006, z - 0.012, 0.024, t=0.006, segs=14, seed=seed + 10 + i))
    parts.append(solid(OAK, [(0.0, -0.06), (0.03, -0.06), (0.037, 0.02), (0.0, 0.02)], segs=10, seed=seed + 20))
    parts.append(wire("rope", [(0.035, 0, -0.03), (0.06, 0, 0.0), (0.06, 0, 0.06), (0.04, 0, 0.09)], 0.005, segs=4, n_lo=4, n_hi=20, seed=seed + 21))
    for p in parts:
        p.rot(-90, "Y").move(L / 2, 0, 0)          # lay it down: the bung end to +X, the mouth to -X
    lo, hi = low_bounds(parts)
    for p in parts:
        p.rot(4, "Z").move(0, 0, -lo[2])
    return ground_trim(parts)


# ---- hen coop ----------------------------------------------------------------------------------------------------------------

@piece("hen_coop", "yard", **T(size=1024))
def hen_coop(seed=11700):
    """A small boarded hen house on two skids: a pent roof of boards with battens, a pop-hole with a sliding door on
    the front and a cleated ramp down to the yard, a nest box on the right side with a lifting lid, a little straw at
    the door. 1.3 m wide; no hens (animals are Meshy's)."""
    parts = []
    W, D = 1.1, 0.8
    zf = 0.22
    for i, y in enumerate((-0.32, 0.32)):
        parts.append(beam_between(WOODW, (-0.65, y, 0.05), (0.65, y, 0.05), 0.08, 0.1, seed=seed + i, chamfer=0.015, chip=0.01))
    for i, (x, y, h) in enumerate([(-0.53, -0.37, 0.95), (0.53, -0.37, 0.95), (-0.53, 0.37, 0.78), (0.53, 0.37, 0.78)]):
        parts.append(post(WOODW, x, y, 0.1, zf + h, 0.06, seed=seed + 5 + i))
    parts.append(beam_between(WOODW, (-0.55, -0.37, zf), (0.55, -0.37, zf), 0.06, 0.07, seed=seed + 10, chamfer=0.01))
    parts.append(beam_between(WOODW, (-0.55, 0.37, zf), (0.55, 0.37, zf), 0.06, 0.07, seed=seed + 11, chamfer=0.01))
    # walls: vertical boards; the front (-Y) leaves a pop-hole
    def boards(y, x0, x1, ztop, seed_, hole=None, side=False):
        n = int(round((x1 - x0) / 0.12))
        out = []
        for k in range(n):
            a = x0 + (k + 0.5) * (x1 - x0) / n
            zt = ztop(a)
            if hole and hole[0] < a < hole[1]:
                out.append(plank(WOODW, (a, y, hole[2]), (a, y, zt), (x1 - x0) / n - 0.006, 0.02, up=(0, 1, 0) if not side else (1, 0, 0), seed=seed_ + k, chip=0.006))
                continue
            p0 = (a, y, zf - 0.02) if not side else (y, a, zf - 0.02)
            p1 = (a, y, zt) if not side else (y, a, zt)
            out.append(plank(WOODW, p0, p1, (x1 - x0) / n - 0.006, 0.02, up=(0, 1, 0) if not side else (1, 0, 0), seed=seed_ + k, chip=0.006))
        return out
    parts += boards(-0.39, -0.55, 0.55, lambda a: zf + 0.95, seed + 20, hole=(-0.3, -0.1, zf + 0.3))
    parts += boards(0.39, -0.55, 0.55, lambda a: zf + 0.78, seed + 40)
    roof = lambda y: zf + 0.95 - (y + 0.39) / 0.78 * 0.17
    for sx, s_ in ((-0.57, 60), (0.57, 80)):
        parts += boards(sx, -0.38, 0.38, roof, seed + s_, side=True)
    # pop-hole door slid up in its runners
    parts.append(plank(WOODW, (-0.2, -0.415, zf + 0.33), (-0.2, -0.415, zf + 0.6), 0.22, 0.018, up=(0, 1, 0), seed=seed + 100, chip=0.005))
    for i, x in enumerate((-0.33, -0.07)):
        parts.append(plank(WOODW, (x, -0.42, zf + 0.0), (x, -0.42, zf + 0.62), 0.03, 0.02, up=(0, 1, 0), seed=seed + 101 + i))
    # ramp with cleats
    a, b = np.array([-0.2, -0.41, zf]), np.array([-0.2, -0.95, 0.01])
    parts.append(plank(WOODW, tuple(a), tuple(b), 0.22, 0.025, up=(0, 0.6, 1), seed=seed + 110, chip=0.006))
    for k in range(4):
        c = a + (b - a) * (0.15 + 0.22 * k)
        parts.append(beam_between(WOODW, tuple(c + np.array([-0.1, 0, 0.02])), tuple(c + np.array([0.1, 0, 0.02])), 0.025, 0.018, seed=seed + 111 + k, chamfer=0.004))
    # roof boards and battens, overhanging
    for k in range(9):
        x = -0.66 + (k + 0.5) * 1.32 / 9
        parts.append(plank(WOODW, (x, -0.52, roof(-0.52) + 0.04), (x, 0.52, roof(0.52) + 0.04), 1.32 / 9 - 0.004, 0.022, seed=seed + 120 + k, chip=0.008))
    for i, y in enumerate((-0.45, 0.0, 0.45)):
        parts.append(beam_between(WOODW, (-0.68, y, roof(y) + 0.07), (0.68, y, roof(y) + 0.07), 0.04, 0.03, seed=seed + 135 + i, chamfer=0.006))
    # nest box on the +X side
    nb = [bx(WOODW, 0.32, 0.6, 0.3, seed=seed + 140).move(0.74, 0.0, zf + 0.25)]
    lid = plank(WOODW, (0.6, -0.33, zf + 0.62), (0.94, -0.33, zf + 0.5), 0.66, 0.025, up=(0, 0, 1), seed=seed + 141)
    nb.append(lid.move(0, 0.33, 0))
    nb += [strap("ironw", [(0.6, y, zf + 0.63), (0.66, y, zf + 0.61)], 0.03, 0.004, n_lo=2, up=(0, 0, 1), seed=seed + 142 + i) for i, y in enumerate((-0.2, 0.2))]
    parts += nb
    parts.append(post(WOODW, 0.86, -0.26, 0.1, zf + 0.25, 0.04, seed=seed + 150))
    parts.append(post(WOODW, 0.86, 0.26, 0.1, zf + 0.25, 0.04, seed=seed + 151))
    rng = np.random.default_rng(seed)
    for k in range(10):
        parts.append(blob("straw", (rng.uniform(0.05, 0.12), rng.uniform(0.04, 0.1), 0.015), seed=seed + 160 + k, lumpy=0.004)
                     .move(rng.uniform(-0.4, 0.1), rng.uniform(-1.05, -0.45), 0.0))
    return ground_trim(parts)
