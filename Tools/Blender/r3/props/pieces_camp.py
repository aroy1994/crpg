"""r3 props, camp and work: spears (single, a stack, a stand), a campfire ring with ash, the mill bakehouse's domed
outdoor bread oven and a cooling rack of loaves, a loose cart wheel and a cart with a wheel off.
docs/world-objects.md, "Missing models (draft)"; docs/examine-lines.md (`Company Tent 1`: spears stacked by the door,
heads together). Front faces -Y; pivot on the base centre unless noted. Nothing here glows."""
from common import *
from pieces_night import ground_trim, cart_parts


def S(**o):
    d = dict(size=512, cage=0.008, ray=0.025); d.update(o); return d


def T(**o):
    d = dict(size=1024, cage=0.02, ray=0.06); d.update(o); return d


# ---- spears ---------------------------------------------------------------------------------------------------------

def spear_parts(L=2.2, seed=0):
    """One spear built upright from its butt at z = 0: ash shaft, iron butt-cap, a socketed leaf-shaped head with a
    raised midrib and a rivet, a leather grip binding at the balance."""
    r = 0.0155
    parts = [solid("ashwood", [(0.0, 0.0), (r * 0.95, 0.0), (r, 0.3), (r * 1.02, L * 0.5), (r * 0.9, L - 0.27), (0.0, L - 0.27)], segs=7, seed=seed, rough=0.0006)]
    parts.append(solid("ironw", [(0.0, -0.01), (r * 0.7, -0.01), (r * 1.15, 0.02), (r * 1.15, 0.08), (r * 1.0, 0.085), (0.0, 0.085)], segs=8, seed=seed + 1))
    parts.append(solid("steel", [(0.0, L - 0.3), (r * 1.15, L - 0.3), (r * 1.1, L - 0.2), (0.008, L - 0.17), (0.0, L - 0.17)], segs=8, seed=seed + 2))
    # leaf blade: a lathe flattened into a lozenge section (midrib in the middle), 0.2 m long, 0.055 wide
    prof = [(0.0, L - 0.19), (0.012, L - 0.18), (0.026, L - 0.13), (0.028, L - 0.1), (0.022, L - 0.06), (0.01, L - 0.02), (0.0, L)]
    blade = solid("steel", prof, segs=4, seed=seed + 3, rough=0.0003, sharp=30.0)
    blade.xf(np.diag([1.0, 0.16, 1.0, 1.0]))
    parts.append(blade)
    parts.append(rod_between("ironw", (0, -0.019, L - 0.26), (0, 0.019, L - 0.26), 0.0035, segs=5, seed=seed + 4))
    parts.append(hoop("leather", r + 0.001, L * 0.42, 0.14, t=0.0025, segs=8, seed=seed + 5))
    return parts


@piece("spear", "spears", **S(size=1024, cage=0.006, ray=0.02))
def spear(seed=12000):
    """A single soldier's spear, 2.2 m, lying on the ground along X (head toward +X). Pivot: the middle of the shaft
    on the ground."""
    parts = spear_parts(2.2, seed)
    for p in parts:
        p.rot(90, "Y").move(-1.1, 0, 0.0)
    lo, hi = low_bounds(parts)
    for p in parts:
        p.move(0, 0, -lo[2])
    return parts


@piece("spear_stack", "spears", **T(size=1024, cage=0.01, ray=0.03))
def spear_stack(seed=12050):
    """Five spears stacked the old soldiers' way: butts spread in a ring on the ground, heads leaning together and
    crossed just below the sockets, tied there with a cord. About 2.15 m tall, 1.0 m across the butts."""
    parts = []
    n = 5
    rng = np.random.default_rng(seed)
    cross = np.array([0.0, 0.0, 1.78])
    for k in range(n):
        a = 2 * math.pi * k / n + rng.uniform(-0.15, 0.15)
        foot = np.array([math.cos(a) * 0.48, math.sin(a) * 0.48, 0.0])
        d = cross - foot + np.array([-math.cos(a) * 0.06, -math.sin(a) * 0.06, 0.0])   # cross a little past the middle
        d /= np.linalg.norm(d)
        sp = spear_parts(2.2 + rng.uniform(-0.05, 0.05), seed + 10 * k)
        # build upright, then turn +Z onto d about the foot
        z = np.array([0, 0, 1.0]); ax = np.cross(z, d); ang = math.acos(np.clip(np.dot(z, d), -1, 1))
        M = Matrix.Rotation(ang, 4, Vector(ax / np.linalg.norm(ax))) @ Matrix.Rotation(rng.uniform(0, 6.28), 4, "Z")
        for p in sp:
            p.xf(M); p.move(*foot)
        parts += sp
    # the binding cord where they cross
    for t in range(3):
        parts.append(hoop("rope", 0.035 - t * 0.003, 1.72 + t * 0.018, 0.012, t=0.004, segs=10, seed=seed + 90 + t))
    return ground_trim(parts)


@piece("spear_stand", "spears", **T(size=1024, cage=0.012, ray=0.04))
def spear_stand(seed=12100):
    """A plain spear stand: two squared uprights on cross-feet, a top rail notched for the shafts and a bottom rail
    with sockets for the butts, five spears in it leaning back a little. No shields, no badge (the Hollow Banners'
    racks in the Deep Works; the Grey Company's rack with shields is r2's weapon_rack). 1.4 m wide."""
    parts = []
    for i, x in enumerate((-0.65, 0.65)):
        parts.append(post(OAK, x, 0.08, 0.06, 1.55, 0.07, seed=seed + i))
        parts.append(beam_between(OAK, (x, -0.28, 0.035), (x, 0.36, 0.035), 0.08, 0.07, seed=seed + 2 + i, chamfer=0.012, chip=0.01))
        parts.append(beam_between(OAK, (x, -0.15, 0.06), (x, 0.06, 0.34), 0.04, 0.04, up=(1, 0, 0), seed=seed + 4 + i, chamfer=0.008))
    parts.append(beam_between(OAK, (-0.72, 0.08, 1.45), (0.72, 0.08, 1.45), 0.07, 0.09, seed=seed + 8, chamfer=0.012, chip=0.01))
    parts.append(beam_between(OAK, (-0.72, -0.12, 0.2), (0.72, -0.12, 0.2), 0.12, 0.06, seed=seed + 9, chamfer=0.012, chip=0.01))
    parts.append(beam_between(OAK, (-0.65, -0.12, 0.2), (-0.65, 0.08, 0.2), 0.06, 0.05, seed=seed + 10, chamfer=0.01))
    parts.append(beam_between(OAK, (0.65, -0.12, 0.2), (0.65, 0.08, 0.2), 0.06, 0.05, seed=seed + 11, chamfer=0.01))
    rng = np.random.default_rng(seed)
    for k in range(5):
        x = -0.48 + k * 0.24
        foot = np.array([x, -0.12, 0.17]); top = np.array([x + rng.uniform(-0.03, 0.03), 0.06, 1.48])
        d = top - foot; d /= np.linalg.norm(d)
        sp = spear_parts(2.15 + rng.uniform(-0.05, 0.05), seed + 20 + 10 * k)
        z = np.array([0, 0, 1.0]); ax = np.cross(z, d); ang = math.acos(np.clip(np.dot(z, d), -1, 1))
        M = Matrix.Rotation(ang, 4, Vector(ax / np.linalg.norm(ax))) @ Matrix.Rotation(rng.uniform(0, 6.28), 4, "Z")
        for p in sp:
            p.xf(M); p.move(*foot)
        parts += sp
    return ground_trim(parts)


# ---- campfire ring --------------------------------------------------------------------------------------------------

@piece("campfire_ring", "camp", **T(size=1024, cage=0.015, ray=0.05))
def campfire_ring(seed=12200):
    """An old fire ring: twelve fieldstones round a low bed of grey ash with a black heart of charcoal, three half-burnt
    logs pushed in from the sides, a few dark coals. Cold: nothing glows. 1.4 m across."""
    rng = np.random.default_rng(seed)
    parts = []
    n = 12
    for k in range(n):
        a = 2 * math.pi * k / n + rng.uniform(-0.08, 0.08)
        R = 0.52 + rng.uniform(-0.03, 0.03)
        r_ = rng.uniform(0.13, 0.17)
        st = mk.lump("stone", r_, seed=seed + k, squash=(1.15, 0.9, 0.68), sub_lo=1, sub_hi=4, angular=0.35)
        parts.append(st.rot(math.degrees(a) + rng.uniform(-20, 20), "Z").move(math.cos(a) * R, math.sin(a) * R, r_ * 0.3))
    parts.append(blob("ash", (0.92, 0.9, 0.06), seed=seed + 60, segs=16, lat=5, lumpy=0.01))
    parts.append(blob("charcoal", (0.42, 0.38, 0.05), seed=seed + 61, segs=12, lat=4, lumpy=0.01).move(0.02, -0.01, 0.02))
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.4 + rng.uniform(-0.15, 0.15)
        c, s_ = math.cos(a), math.sin(a)
        p1 = (c * 0.08, s_ * 0.08, 0.07); pm = (c * 0.42, s_ * 0.42, 0.1); p0 = (c * 0.8, s_ * 0.8, 0.13)
        parts.append(rod_between("char", p1, pm, 0.05, segs=7, seed=seed + 70 + k, rough=0.005))
        parts.append(rod_between("bark", pm, p0, 0.052, segs=7, seed=seed + 75 + k, rough=0.003))
    for k in range(14):
        a = rng.uniform(0, 2 * math.pi); rr = rng.uniform(0.0, 0.3)
        parts.append(mk.lump("coal", rng.uniform(0.025, 0.045), seed=seed + 80 + k, sub_lo=0, sub_hi=3, angular=0.4)
                     .move(math.cos(a) * rr, math.sin(a) * rr, 0.05))
    return ground_trim(parts)


# ---- bread oven and cooling rack --------------------------------------------------------------------------------------

def stone_face(x0, x1, y, z0, z1, seed, axis="x", out=-1):
    """High-only rough stones laid in courses over a plinth face (baked into the low box's maps)."""
    rng = np.random.default_rng(seed)
    parts = []
    z = z0
    while z < z1 - 0.05:
        ch = rng.uniform(0.14, 0.2)
        a = x0 - rng.uniform(0.0, 0.15)
        while a < x1:
            L = rng.uniform(0.22, 0.4)
            b = min(a + L, x1)
            c = (a + b) / 2
            sx, sz = b - a - 0.012, min(ch, z1 - z) - 0.012
            blk = bx("stone", max(sx, 0.05), 0.04, max(sz, 0.04), ch=0.014, seed=seed + int(a * 100) + int(z * 1000))
            if axis == "x":
                blk.move(c, y + out * 0.006, z)
            else:
                blk.rot(90, "Z").move(y + out * 0.006, c, z)
            parts.append(blk.high_only())
            a = b
        z += ch
    return parts


@piece("bread_oven", "bakery", **T(size=1024, cage=0.05, ray=0.1))
def bread_oven(seed=12300):
    """The mill bakehouse's outdoor oven: a clay dome on a rubble-stone plinth, its arched mouth framed in stone and
    sooted above, a flue stub at the back, the oak door board leaning against the plinth and a long baker's peel
    beside it. 1.7 m wide; the mouth faces -Y. Cold: nothing glows."""
    parts = []
    W, D, Hp = 1.6, 1.5, 0.75
    parts.append(bx("stone", W, D, Hp, ch=0.04, seed=seed))
    parts += stone_face(-W / 2, W / 2, -D / 2, 0.0, Hp, seed + 1, "x", -1)
    parts += stone_face(-W / 2, W / 2, D / 2, 0.0, Hp, seed + 2, "x", 1)
    parts += stone_face(-D / 2, D / 2, -W / 2, 0.0, Hp, seed + 3, "y", -1)
    parts += stone_face(-D / 2, D / 2, W / 2, 0.0, Hp, seed + 4, "y", 1)
    parts.append(bx("stone", W + 0.06, D + 0.06, 0.07, ch=0.02, seed=seed + 5).move(0, 0, Hp - 0.03))    # hearth slab
    # the dome: clay, thick at the foot, a little lopsided by hand
    R, Hd = 0.68, 0.62
    q = np.linspace(0, math.pi / 2, 9)
    prof = [(0.0, 0.0)] + [(R * math.cos(t) * (1.0 + 0.04 * math.sin(3 * t)), Hd * math.sin(t)) for t in q[:-1]] + [(0.0, Hd)]
    prof[1] = (R * 1.04, 0.0)
    dome = solid("oven_clay", prof, segs=16, seed=seed + 10, rough=0.006)
    parts.append(dome.move(0, 0.05, Hp + 0.04))
    # mouth: a stone arch frame standing out of the dome's front, its opening dark
    def arch(w, h, n=10):
        pts = [(-w / 2, 0.0), (w / 2, 0.0)]
        for t in np.linspace(0, math.pi, n):
            pts.append((w / 2 * math.cos(t), h - w / 2 + w / 2 * math.sin(t)))
        return ccw(pts)
    zb = Hp + 0.04
    parts.append(relief("stone", arch(0.5, 0.44), 0.24, (0, -0.45, zb), (1, 0, 0), (0, 0, 1), res=0.02, seed=seed + 20, low=True))
    parts.append(relief("soot", arch(0.38, 0.34), 0.004, (0, -0.691, zb), (1, 0, 0), (0, 0, 1), res=0.01, seed=seed + 21, low=True))
    parts.append(relief("char", arch(0.32, 0.29), 0.003, (0, -0.695, zb + 0.01), (1, 0, 0), (0, 0, 1), res=0.01, seed=seed + 22, low=True))
    parts.append(bx("stone", 0.6, 0.14, 0.06, ch=0.015, seed=seed + 23).move(0, -0.72, zb - 0.06))      # sill
    # soot licked up the clay over the mouth
    parts.append(relief("soot", ccw([(-0.16, 0.0), (0.16, 0.0), (0.1, 0.22), (0.0, 0.3), (-0.1, 0.22)]), 0.003,
                        (0, -0.47, zb + 0.4), (1, 0, 0), (0, 0.6, 1), res=0.01, seed=seed + 24))
    # flue stub at the back
    parts.append(vessel("oven_clay", [(0.09, 0.0), (0.08, 0.12), (0.085, 0.18)], wall=0.02, floor=0.0, segs=10, seed=seed + 30).move(0, 0.38, Hp + 0.48))
    parts.append(solid("soot", [(0.0, 0.0), (0.06, 0.0), (0.06, 0.002), (0.0, 0.002)], segs=10, seed=seed + 31).move(0, 0.38, Hp + 0.65))
    # door board leaning on the plinth, and the peel
    door = [plank(OAK, (0, 0, 0.0), (0, 0, 0.44), 0.42, 0.03, up=(0, 1, 0), seed=seed + 40)]
    door.append(beam_between(OAK, (-0.05, -0.04, 0.3), (0.05, -0.04, 0.3), 0.03, 0.03, seed=seed + 41, chamfer=0.005))
    door.append(beam_between(OAK, (-0.07, -0.025, 0.3), (-0.07, -0.0, 0.3), 0.02, 0.02, seed=seed + 42, chamfer=0.004))
    door.append(beam_between(OAK, (0.07, -0.025, 0.3), (0.07, -0.0, 0.3), 0.02, 0.02, seed=seed + 43, chamfer=0.004))
    for p in door:
        p.rot(-12, "X").move(0.5, -D / 2 - 0.16, 0)
    parts += door
    # the peel stands blade-down, its handle resting on the plinth's corner, clear of the dome
    peel = [shaft(1.6, 0.016, mat="ashwood", seed=seed + 50).move(0, 0, 0.3)]
    bl = [(-0.14 * math.cos(t), 0.12 - 0.12 * math.sin(t) * 0.9) for t in np.linspace(0, math.pi, 9)][::-1]
    bl = ccw([(0.14, 0.12), (0.12, 0.3), (0.03, 0.34), (-0.03, 0.34), (-0.12, 0.3), (-0.14, 0.12)] + [(-x, y) for x, y in bl[::-1]][::-1])
    peel.append(relief(OAK, bl, 0.012, (0, 0.006, 0.0), (1, 0, 0), (0, 0, 1), res=0.02, seed=seed + 51, low=True))
    for p in peel:
        p.rot(25, "Y").move(-1.2, -0.3, 0.0)
    parts += peel
    return ground_trim(parts)


def loaf(kind, seed):
    if kind == 0:     # round cob
        return blob("bread", (0.2, 0.2, 0.1), seed=seed, segs=10, lat=4, lumpy=0.006)
    if kind == 1:     # long loaf
        return blob("bread", (0.3, 0.13, 0.09), seed=seed, segs=10, lat=4, lumpy=0.006)
    return blob("bread", (0.15, 0.15, 0.08), seed=seed, segs=8, lat=4, lumpy=0.005)


@piece("cooling_rack", "bakery", **T(size=1024, cage=0.015, ray=0.05))
def cooling_rack(seed=12400):
    """A baker's cooling rack: four square posts and four shelves of spaced slats, the lower three with loaves set
    out to cool (round cobs, long loaves, small rolls), the top one empty but for a cloth. 1.1 m wide, 1.55 m tall."""
    rng = np.random.default_rng(seed)
    parts = []
    W, D, H = 1.1, 0.45, 1.55
    for i, (x, y) in enumerate([(-W / 2, -D / 2), (W / 2, -D / 2), (-W / 2, D / 2), (W / 2, D / 2)]):
        parts.append(post(OAK, x, y, 0.0, H, 0.045, seed=seed + i))
    zs = [0.3, 0.7, 1.1, 1.48]
    for j, z in enumerate(zs):
        for i, y in enumerate((-D / 2, D / 2)):
            parts.append(beam_between(OAK, (-W / 2, y, z - 0.03), (W / 2, y, z - 0.03), 0.03, 0.04, seed=seed + 10 + 2 * j + i, chamfer=0.006))
        for k in range(6):
            x = -W / 2 + 0.07 + k * (W - 0.14) / 5
            parts.append(plank(OAK, (x, -D / 2, z), (x, D / 2, z), 0.045, 0.016, seed=seed + 30 + 6 * j + k, chip=0.004))
    parts.append(beam_between(OAK, (-W / 2, D / 2, 0.1), (W / 2, D / 2, 0.1), 0.03, 0.04, seed=seed + 70, chamfer=0.006))
    for j, z in enumerate(zs[:3]):
        x = -W / 2 + 0.14
        while x < W / 2 - 0.12:
            kind = rng.integers(0, 3)
            lf = loaf(kind, seed + 100 + int(x * 100) + j * 37)
            ang = 90 if kind == 1 else rng.uniform(0, 360)
            step = {0: 0.22, 1: 0.16, 2: 0.17}[kind]
            lf.rot(ang, "Z").move(x + step / 2 - 0.05, rng.uniform(-0.06, 0.06), z + 0.008)
            parts.append(lf)
            if kind == 2:
                parts.append(loaf(2, seed + 300 + int(x * 100) + j).move(x + 0.03, 0.12 * rng.choice([-1, 1]), z + 0.008))
            x += step
    parts.append(bx("linen", 0.45, 0.35, 0.012, ch=0.003, seed=seed + 401).move(-0.1, 0.0, zs[3] + 0.008))
    return ground_trim(parts)


# ---- cart wheels -----------------------------------------------------------------------------------------------------------

@piece("cart_wheel_loose", "cart", **T(size=1024, cage=0.015, ray=0.05))
def cart_wheel_loose(seed=12500):
    """A loose cart wheel lying flat (Dressing's handcart wheel: 1.0 m, eight spokes, iron tyre), one spoke broken
    short and the broken piece beside it. Pivot: the hub's centre on the ground."""
    parts = wheel(0.5, 0.075, 8, seed=seed, hub_len=0.15)
    parts = [p for k, p in enumerate(parts) if k != 5]            # spoke index 5 (parts 0-2 are felloe, tyre, hub)
    ang = 2 * math.pi * 2 / 8 + 0.1
    d = np.array([math.cos(ang), 0, math.sin(ang)])
    parts.append(pole(WOODW, d * 0.075, d * 0.2, 0.015, seed=seed + 40, segs=5))
    for p in parts:
        p.rot(90, "X")
    lo, hi = low_bounds(parts)
    for p in parts:
        p.move(0, 0, -lo[2])
    parts.append(pole(WOODW, (0.62, -0.2, 0.016), (0.86, -0.32, 0.016), 0.015, seed=seed + 41, segs=5))
    return ground_trim(parts)


@piece("cart_wheel_off", "cart", **T(size=1024))
def cart_wheel_off(seed=12550):
    """Dressing's handcart waiting at the smithy: its -Y wheel off and leaning against the bed side, that end of the
    axle propped on a stack of sawn blocks, the shafts resting on their prop leg, a spare spoke and the linchpin on
    the ground. Same footprint and pivot as Dressing's `cart` (the bed centred on the origin, shafts to +X)."""
    parts = cart_parts(seed=8170)
    # cart_parts ends with the two wheels (8 spokes each: felloe, tyre, hub + 8 spokes = 11 parts per wheel)
    wheel_a = parts[-22:-11]          # the -Y wheel
    parts = parts[:-22] + parts[-11:]
    parts.append(post(WOODW, 2.0, 0, 0.0, 0.53, 0.06, seed=8170 + 90))
    parts.append(beam_between(WOODW, (2.0, -0.34, 0.53), (2.0, 0.34, 0.53), 0.05, 0.05, seed=8170 + 91, chamfer=0.01))
    # tip the cart about the +Y wheel's ground contact so the bare axle end sits on the blocks (0.44 m)
    tilt = math.degrees(math.atan2(0.5 - 0.44, 1.24))
    for p in parts:
        p.move(0, -0.618, 0).rot(tilt, "X").move(0, 0.618, 0)
    # blocks under the axle end
    hs = (0.14, 0.14, 0.12)
    for k, (h, a) in enumerate(zip(hs, (0, 90, 8))):
        z = sum(hs[:k])
        parts.append(bx(WOODD, 0.36, 0.16, h, ch=0.02, seed=seed + 10 + k).rot(a, "Z").move(0.0, -0.62, z))
    # the wheel off, standing on its rim against the bed side, top leaning in
    for p in wheel_a:
        p.move(0, 0.618, -0.5).rot(-14, "X").move(0.62, -0.76, 0.0)
    lo, hi = low_bounds(wheel_a)
    for p in wheel_a:
        p.move(0, 0, -lo[2])
    parts += wheel_a
    parts.append(pole(WOODW, (0.6, -1.15, 0.016), (0.95, -1.05, 0.016), 0.016, seed=seed + 30, segs=5))
    parts.append(rod_between("ironw", (0.3, -0.95, 0.01), (0.42, -0.98, 0.01), 0.008, segs=5, seed=seed + 31))
    return ground_trim(parts)
