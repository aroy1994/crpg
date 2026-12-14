"""Sheet C: rails and carts. Track runs along Y; gauge 0.6 m; rail top 0.12 m above the floor."""
from common import *
from pieces_tunnel import rubble

RAILS = dict(cage=0.035, ray=0.09)


@piece("mine_rail_straight", size=1024, **RAILS)
def rail_straight():
    return track(line((0, -1), (0, 1)), [0.2, 0.6, 1.0, 1.4, 1.8], seed=1)


CURVE = arc((2, -2), 2.0, 180, 90, 48)


@piece("mine_rail_curve", size=2048, **RAILS)
def rail_curve():
    L = math.pi
    return track(CURVE, [(k + 0.5) * L / 8 for k in range(8)], seed=2, lo_step=0.36)


@piece("mine_rail_switch", size=2048, **RAILS)
def rail_switch():
    parts = track(line((0, -2), (0, 2)), [0.2 + 0.4 * k for k in range(10) if 0.2 + 0.4 * k > 1.3], seed=3)
    L = math.pi
    parts += track(CURVE, [(k + 0.5) * L / 8 for k in range(3, 8)], seed=4, lo_step=0.36)
    # Long timbers under the points, where the two tracks are still close.
    for k, y in enumerate((-1.8, -1.4, -1.0)):
        xc = 2 - math.sqrt(4 - (y + 2) ** 2)
        parts.append(beam_between("oak_old", (-0.48, y, SLEEPER_TOP - 0.045), (xc + 0.48, y, SLEEPER_TOP - 0.045), 0.15, 0.09,
                                  chamfer=0.016, seed=140 + k, stations=2, wander=0))
        for xx in (-HALF_GAUGE, HALF_GAUGE, xc - HALF_GAUGE, xc + HALF_GAUGE):
            for side in (-1, 1):
                parts.append(spike((xx + side * 0.04, y, SLEEPER_TOP + 0.002), (0, 0, 1), r=0.012, proud=0.012, seed=k))
    # Lever stand.
    parts.append(box_part("oak_old", 0.3, 0.22, 0.08, chamfer=0.012, seed=150).move(-0.78, -1.45, 0))
    parts.append(rod_between("iron_black", (-0.78, -1.45, 0.07), (-0.86, -1.45, 0.62), 0.014, segs=5, seed=151))
    parts.append(lathe("iron_black", [(0, -0.03), (0.03, -0.022), (0.034, 0.0), (0.03, 0.022), (0, 0.03)], segs=6, res=0.004, seed=152).move(-0.865, -1.45, 0.64))
    parts.append(rod_between("iron_black", (-0.72, -1.45, 0.1), (-0.36, -1.5, 0.1), 0.01, segs=4, seed=153))
    return parts


@piece("mine_rail_end_stop", size=1024, **RAILS)
def rail_end_stop():
    parts = track(line((0, -0.5), (0, 0.5)), [0.1, 0.5, 0.9], seed=5, ends=False)
    for k, sx in enumerate((-1, 1)):
        parts.append(beam_between("oak_old", (sx * HALF_GAUGE, 0.36, -0.02), (sx * HALF_GAUGE, 0.36, 0.3), 0.15, 0.15, up=(0, 1, 0), seed=160 + k, chamfer=0.016, stations=2))
        parts.append(beam_between("oak_old", (sx * HALF_GAUGE, 0.49, 0.05), (sx * HALF_GAUGE, 0.41, 0.3), 0.1, 0.09, up=(0, 1, 0), seed=163 + k, chamfer=0.012, stations=2))
        parts.append(spike((sx * HALF_GAUGE, 0.183, 0.32), (0, -1, 0), r=0.02, seed=k))
    parts.append(beam_between("oak_old", (-0.5, 0.27, 0.32), (0.5, 0.27, 0.32), 0.17, 0.17, seed=166, chamfer=0.02, stations=2))
    return parts


@piece("mine_rail_crossing", size=2048, **RAILS)
def rail_crossing():
    at = [0.2 + 0.4 * k for k in range(10) if abs(0.2 + 0.4 * k - 2) > 0.55]
    parts = track(line((0, -2), (0, 2)), at, seed=6) + track(line((-2, 0), (2, 0)), at, seed=7)
    parts.append(box_part("iron_rust", 1.0, 1.0, 0.014, chamfer=0.004, seed=170, facet=0.002, chip=0.002).move(0, 0, SLEEPER_TOP - 0.012))
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(spike((sx * 0.44, sy * 0.44, SLEEPER_TOP + 0.003), (0, 0, 1), r=0.016, seed=sx + sy))
    return parts


def cart_body(seed=0, zb=0.29, wheels=True):
    """Hopper on a timber chassis with two axles and four flanged wheels. Runs along Y; stands on z=0."""
    parts = [hopper("oak_old", 0.58, 0.98, 0.54, taper=1.3, seed=seed).move(0, 0, zb)]
    # Iron: corner straps and a rim band (baked), plus bolts.
    for sx in (-1, 1):
        for sy in (-1, 1):
            b0 = np.array([sx * 0.29, sy * 0.49, zb + 0.01]); b1 = np.array([sx * 0.29 * 1.3, sy * 0.49 * 1.3, zb + 0.535])
            for off, up in (((-sx * 0.03, 0, 0), (0, sy, 0)), ((0, -sy * 0.03, 0), (sx, 0, 0))):
                o = np.array(off, float) + np.array(up, float) * 0.004
                parts.append(strap(b0 + o, b1 + o * 1.3, 0.052, 0.008, up, seed=seed + 3))
                for a in (0.18, 0.5, 0.82):
                    parts.append(spike(b0 + (b1 - b0) * a + o * (1 + 0.3 * a) + np.array(up, float) * 0.004, up, r=0.009, proud=0.006, seed=seed + int(a * 10)))
    zr = zb + 0.515
    c = [(-0.375, -0.635), (0.375, -0.635), (0.375, 0.635), (-0.375, 0.635), (-0.375, -0.635)]
    for k in range(4):
        up = [(0, -1, 0), (1, 0, 0), (0, 1, 0), (-1, 0, 0)][k]
        o = np.array(up, float) * 0.004
        parts.append(strap(np.array([c[k][0], c[k][1], zr]) + o, np.array([c[k + 1][0], c[k + 1][1], zr]) + o, 0.04, 0.008, up, seed=seed + 10 + k))
    for k, sx in enumerate((-1, 1)):
        parts.append(beam_between("oak_old", (sx * 0.2, -0.56, zb - 0.045), (sx * 0.2, 0.56, zb - 0.045), 0.08, 0.09, seed=seed + 20 + k, chamfer=0.012, stations=2))
    za = zb - 0.14
    for k, y in enumerate((-0.33, 0.33)):
        parts.append(rod_between("iron_rust", (-0.36, y, za), (0.36, y, za), 0.02, segs=6, seed=seed + 30 + k))
        for sx in (-1, 1):
            parts.append(box_part("iron_rust", 0.07, 0.09, 0.1, chamfer=0.008, seed=seed + 33, facet=0.002, chip=0.002).move(sx * 0.2, y, za - 0.015).high_only())
            if wheels:
                parts += on_axis(iron_wheel(0.15, seed + k * 2 + sx), (sx * HALF_GAUGE, y, za), (sx, 0, 0))
    return parts


def ore_heap(seed, x0, x1, y0, y1, zbase, n=14, rmin=0.09, rmax=0.15, peak=0.12, mat="ore", fill=True):
    """A pile of broken ore: real rocks, the larger ones with more faces, over a dark filler that closes the gaps."""
    r = rng(seed)
    parts = []
    cx, cy, hx, hy = (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2
    for k in range(n):
        rad = r.uniform(rmin, rmax) * (1.15 if k < 5 else 0.85)
        x = r.uniform(x0 + rad * 0.7, x1 - rad * 0.7); y = r.uniform(y0 + rad * 0.7, y1 - rad * 0.7)
        u = 1 - max(abs((x - cx) / hx), abs((y - cy) / hy)) ** 2
        z = zbase + peak * u + r.uniform(-0.02, 0.02)
        sq = (1, r.uniform(0.75, 1), r.uniform(0.6, 0.85))
        parts.append(lump(mat, rad, seed * 17 + k, squash=sq, sub_lo=2 if k < 5 else 1, sub_hi=5).rot(r.uniform(0, 360), "Z").move(x, y, z))
    if fill:
        g = {}
        for tag, nx, ny in (("l", 4, 5), ("h", 40, 60)):
            X, Y = np.meshgrid(np.linspace(x0, x1, nx), np.linspace(y0, y1, ny), indexing="ij")
            u = 1 - np.maximum(np.abs((X - cx) / hx), np.abs((Y - cy) / hy)) ** 2
            Z = zbase - 0.05 + peak * 0.7 * u
            if tag == "h":
                qq = np.stack([X.ravel(), Y.ravel(), 0 * X.ravel()], 1)
                Z = Z + (mk.worley(qq / 0.05 + seed, seed)[3] * 0.02).reshape(X.shape)
            g[tag] = (np.stack([X, Y, Z], 2), np.stack([X, Y], 2))
        parts.append(height_part(mat, g["l"][0], g["h"][0], g["l"][1], flip=True, uvscale=0.5))
    return parts


CART = dict(size=2048, cage=0.03, ray=0.09)


@piece("mine_cart_empty", **CART)
def cart_empty():
    return cart_body(1)


@piece("mine_cart_loaded", **CART)
def cart_loaded():
    return cart_body(2) + ore_heap(3, -0.33, 0.33, -0.58, 0.58, 0.72)


@piece("mine_cart_wrecked", **CART)
def cart_wrecked():
    body = cart_body(4, zb=0.0, wheels=False)
    for (sx, y, s) in ((-1, -0.33, 1), (1, -0.33, 2), (-1, 0.33, 3)):
        body += on_axis(iron_wheel(0.15, s), (sx * HALF_GAUGE, y, -0.14), (sx, 0, 0))
    M = mk.Matrix.Translation((-0.3, 0, 0.5)) @ mk.Matrix.Rotation(math.radians(8), 4, "Z") @ mk.Matrix.Rotation(math.radians(-97), 4, "Y")
    for p in body:
        p.xf(M)
    parts = body
    # The fourth wheel lies where it rolled, and two staves are torn off.
    parts += on_axis(iron_wheel(0.15, 7), (0.95, -0.78, 0.036), (0.08, 0.05, 1))
    parts.append(beam_between("oak_old", (0.5, 0.75, 0.03), (1.0, 0.95, 0.04), 0.13, 0.03, seed=41, chamfer=0.006, stations=2, chip=0.02))
    parts.append(beam_between("oak_old", (0.42, -0.35, 0.035), (0.66, -0.8, 0.03), 0.12, 0.03, seed=42, chamfer=0.006, stations=2, chip=0.02))
    parts += ore_heap(5, 0.2, 1.05, -0.5, 0.55, 0.03, n=13, rmin=0.08, rmax=0.14, peak=0.09, fill=False)
    parts += rubble(7, 8, 1.0, 0.1, 0.5, 0.05, 0.1, mat="ore")
    return parts


@piece("mine_hand_cart", size=2048, cage=0.03, ray=0.09)
def hand_cart():
    parts = [hopper("oak_old", 0.62, 0.95, 0.24, taper=1.06, wall=0.03, floor=0.035, seed=6, planks=2).move(0, 0, 0.3)]
    for k, sx in enumerate((-1, 1)):
        parts.append(beam_between("oak_old", (sx * 0.27, 0.5, 0.27), (sx * 0.33, -1.25, 0.42), 0.05, 0.06, seed=50 + k, chamfer=0.012, taper=0.25))
        parts.append(beam_between("oak_old", (sx * 0.27, -0.42, 0.28), (sx * 0.29, -0.5, 0.0), 0.05, 0.05, up=(0, 1, 0), seed=53 + k, chamfer=0.01, stations=2))
        parts += on_axis(wood_wheel(0.25, 60 + k), (sx * 0.39, 0.12, 0.25), (sx, 0, 0))
    parts.append(rod_between("iron_rust", (-0.42, 0.12, 0.25), (0.42, 0.12, 0.25), 0.018, segs=6, seed=57))
    parts.append(beam_between("oak_old", (-0.33, -1.2, 0.415), (0.33, -1.2, 0.415), 0.04, 0.04, seed=58, chamfer=0.01, stations=2))
    parts += rubble(4, 9, 0.0, 0.05, 0.2, 0.05, 0.085, z=0.33, mat="ore")
    return parts
