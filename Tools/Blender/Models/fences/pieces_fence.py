"""Sheet A: fence panels, gates and posts. Panels run along X, 2 m between post centres; posts are separate pieces."""
from common import *


@piece("fence_picket_panel")
def picket_panel(seed=1):
    """2.0 m, eleven pointed pickets 8 cm wide, 1.1 m high, on two rails. The pickets are on the -Y side."""
    parts = []
    for k, z in enumerate((0.3, 0.85)):
        parts.append(beam_between(DARK, (-1.0, 0, z), (1.0, 0, z), 0.05, 0.09, seed=seed + k, chamfer=0.01, stations=3, wander=0.004))
    r = rng(seed)
    for k in range(11):
        x = -0.84 + 0.168 * k
        h = 1.1 + r.uniform(-0.02, 0.012)
        parts += picket(x + r.uniform(-0.006, 0.006), 0.08, 0.06 + r.uniform(0, 0.03), h, seed + 10 + k)
        for z in (0.3, 0.85):
            parts.append(nail((x, -0.048, z), (0, -1, 0), seed + k))
    return parts


@piece("fence_rail_panel")
def rail_panel(seed=21):
    """2.0 m of post-and-rail: three split rails, the top one at 1.05 m. They run a little past the post centres."""
    parts = []
    r = rng(seed)
    for k, z in enumerate((0.3, 0.68, 1.05)):
        a = (-1.12, r.uniform(-0.015, 0.015), z + r.uniform(-0.03, 0.03)); b = (1.12, r.uniform(-0.015, 0.015), z + r.uniform(-0.03, 0.03))
        parts.append(beam_between(PALE, a, b, 0.07, 0.11, seed=seed + k, chamfer=0.03, stations=5, wander=0.012, facet=0.012, chip=0.02, taper=0.12 * (1 if k % 2 else 0)))
    return parts


@piece("fence_wattle_panel", size=2048)
def wattle_panel(seed=31):
    """2.0 m of woven hazel on seven stakes, 1.1 m high."""
    parts = []
    r = rng(seed)
    for k in range(7):
        x = -0.9 + 0.3 * k
        parts.append(rod_between(DARK, (x, 0, -DEEP), (x + r.uniform(-0.02, 0.02), r.uniform(-0.01, 0.01), 1.1 + r.uniform(-0.04, 0.06)), 0.024, segs=6, rough=0.003, seed=seed + k))
    pat = hurdle(seed)
    z0, z1 = 0.07, 0.98
    parts.append(poly_panel("wattle", [(-1.0, -0.03, z0), (1.0, -0.03, z0), (1.0, -0.03, z1), (-1.0, -0.03, z1)], (1, 0, 0), pat, res=0.004))
    parts.append(poly_panel("wattle", [(1.0, 0.03, z0), (-1.0, 0.03, z0), (-1.0, 0.03, z1), (1.0, 0.03, z1)], (-1, 0, 0), pat, res=0.004, uv0=(0.3, 0.036)))
    for k, z in enumerate((z0, z1)):
        parts.append(rod_between("wattle" if False else DARK, (-1.02, 0, z), (1.02, 0, z), 0.032, segs=6, rough=0.004, seed=seed + 20 + k))
    return parts


def gate_leaf(x0, x1, seed, hinge_left=True, h=1.1):
    """A framed, braced gate leaf with six slats and two strap hinges; its outer face is -Y."""
    z0 = 0.1
    parts = []
    for k, x in enumerate((x0 + 0.04, x1 - 0.04)):
        parts.append(beam_between(DARK, (x, 0, z0), (x, 0, h), 0.08, 0.05, up=(0, 1, 0), seed=seed + k, **TB))
    for k, z in enumerate((z0 + 0.12, h - 0.14)):
        parts.append(beam_between(DARK, (x0 + 0.08, 0, z), (x1 - 0.08, 0, z), 0.05, 0.09, seed=seed + 2 + k, **TB))
    n = 6
    for k in range(n):
        x = x0 + 0.08 + (x1 - x0 - 0.16) * (k + 0.5) / n
        parts += picket(x, 0.075, z0 + 0.02, h - 0.03, seed + 10 + k, y0=-0.047, point=False)
    xa, xb = (x0 + 0.08, x1 - 0.08) if hinge_left else (x1 - 0.08, x0 + 0.08)
    parts.append(beam_between(PALE, (xa, 0.035, z0 + 0.14), (xb, 0.035, h - 0.16), 0.022, 0.08, up=(0, 1, 0), seed=seed + 20, **TB))
    xh = x0 if hinge_left else x1
    s = 1 if hinge_left else -1
    for k, z in enumerate((z0 + 0.12, h - 0.14)):
        parts.append(strap((xh - s * 0.02, -0.072, z), (xh + s * 0.42, -0.072, z), 0.045, 0.008, (0, -1, 0), seed=seed + 30 + k))
        for f in (0.06, 0.2, 0.36):
            parts.append(nail((xh + s * f, -0.077, z), (0, -1, 0), seed + k))
    return parts


@piece("fence_gate_single", size=2048)
def gate_single(seed=41):
    """A 1.2 m gate leaf, 1.1 m high, hinged at -X, with a latch bar at +X. Gate posts are a separate piece."""
    parts = gate_leaf(-0.6, 0.6, seed)
    parts.append(strap((0.38, -0.075, 0.72), (0.7, -0.075, 0.72), 0.04, 0.012, (0, -1, 0), seed=seed + 40))
    parts.append(strap((0.5, -0.07, 0.67), (0.5, -0.07, 0.77), 0.03, 0.02, (0, -1, 0), seed=seed + 41))
    return parts


@piece("fence_gate_double", size=2048)
def gate_double(seed=51):
    """Two 1.5 m leaves closing a 3.0 m opening, with a wooden drop bar across the meeting stiles."""
    parts = gate_leaf(-1.5, -0.01, seed) + gate_leaf(0.01, 1.5, seed + 100, hinge_left=False)
    parts.append(beam_between(PALE, (-0.42, -0.09, 0.66), (0.42, -0.09, 0.66), 0.03, 0.07, seed=seed + 60, **TB))
    for k, x in enumerate((-0.3, 0.3)):
        parts.append(strap((x, -0.11, 0.6), (x, -0.11, 0.72), 0.03, 0.008, (0, -1, 0), seed=seed + 61 + k))
    return parts


@piece("fence_post")
def line_post(seed=61):
    """Line post, 0.13 m square, 1.2 m, with a weathered cap."""
    return post(1.2, 0.13, seed)


@piece("fence_post_round")
def round_post(seed=65):
    """Rough round post for the post-and-rail and wattle runs, 1.25 m."""
    return [rod_between(DARK, (0, 0, -DEEP), (0.015, -0.01, 1.25), 0.075, segs=8, rough=0.006, seed=seed)]


@piece("fence_post_corner")
def corner_post(seed=71):
    """Corner post, 0.15 m square, 1.3 m, with two iron bands and a raking brace toward +X."""
    parts = post(1.3, 0.15, seed)
    for k, z in enumerate((0.45, 1.05)):
        for j, (n, a, b) in enumerate((((0, -1, 0), (-0.08, -0.079, z), (0.08, -0.079, z)), ((0, 1, 0), (0.08, 0.079, z), (-0.08, 0.079, z)),
                                       ((1, 0, 0), (0.079, -0.08, z), (0.079, 0.08, z)), ((-1, 0, 0), (-0.079, 0.08, z), (-0.079, -0.08, z)))):
            parts.append(strap(a, b, 0.045, 0.008, n, seed=seed + 10 + 4 * k + j))
    parts.append(beam_between(PALE, (0.06, 0, 0.9), (0.6, 0, -0.1), 0.06, 0.08, up=(0, 1, 0), seed=seed + 30, **TB))
    return parts


@piece("fence_post_end")
def end_post(seed=81):
    """End post, 0.15 m square, 1.3 m, packed with stones at its foot, with a short brace toward -X."""
    parts = post(1.3, 0.15, seed)
    parts.append(beam_between(PALE, (-0.06, 0, 0.5), (-0.36, 0, -0.1), 0.05, 0.07, up=(0, 1, 0), seed=seed + 5, **TB))
    r = rng(seed)
    for k in range(6):
        a = k * 1.05 + r.uniform(-0.2, 0.2)
        d = 0.2 + r.uniform(-0.03, 0.05)
        s = 0.07 + r.uniform(0, 0.04)
        rock = lathe("stone", [(0.0, -0.04), (s, -0.03), (s * 1.05, s * 0.5), (s * 0.6, s * 1.1), (0.0, s * 1.2)], segs=6, res=0.008, seed=seed + k, rough=0.006)
        parts.append(rock.move(d * math.cos(a), d * math.sin(a), 0))
    return parts


@piece("fence_gate_post")
def gate_post(seed=91):
    """Gate post, 0.16 m square, 1.4 m."""
    return post(1.4, 0.16, seed)
