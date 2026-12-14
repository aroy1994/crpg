"""Sheet B: chapel furnishings. Front is -Y. Candles are unlit: a flame is a Unity light, never part of the model."""
from common import *

TB = dict(chamfer=0.012, stations=2, wander=0)


def placed(part, x=0.0, y=0.0, z=0.0):
    return part.move(x, y, z)


def candle(x, y, z, seed, r=0.014, h=0.16):
    return placed(lathe("wax", [(0.0, 0.0), (r, 0.0), (r, h - 0.01), (r * 0.7, h), (0.0, h - 0.004)], segs=6, res=0.004, seed=seed), x, y, z)


@piece("chapel_pew", size=2048)
def pew(seed=101):
    """2.0 m long, 0.9 m to the top of the back."""
    parts = []
    for k, sx in enumerate((-1, 1)):
        parts.append(placed(box_part(OAK, 0.05, 0.52, 0.9, chamfer=0.012, seed=seed + k), sx * 0.975, 0, 0))
    parts.append(beam_between(OAK, (-0.95, -0.04, 0.43), (0.95, -0.04, 0.43), 0.4, 0.04, seed=seed + 2, **TB))
    parts.append(beam_between(OAK, (-0.95, 0.19, 0.67), (0.95, 0.19, 0.67), 0.035, 0.44, up=(0, 0.13, 1), seed=seed + 3, **TB))
    parts.append(beam_between(OAK, (-0.95, -0.2, 0.36), (0.95, -0.2, 0.36), 0.035, 0.1, seed=seed + 4, **TB))
    parts.append(beam_between(OAK, (-0.95, 0.2, 0.1), (0.95, 0.2, 0.1), 0.05, 0.08, seed=seed + 5, **TB))
    return parts


@piece("chapel_font", size=2048)
def font(seed=111):
    """Plain eight-sided stone font, 0.9 m across the base, with an oak lid."""
    prof = [(0.45, 0.0), (0.45, 0.1), (0.36, 0.1), (0.36, 0.2), (0.27, 0.2), (0.2, 0.3), (0.2, 0.55), (0.4, 0.72), (0.4, 0.88), (0.34, 0.88)]
    a0 = math.pi / 8
    parts = prism("dressed", prof, 8, BLOCK(seed), a0=a0, a1=a0 + 2 * math.pi, res=0.008)
    parts += prism(OAK, [(0.34, 0.87), (0.34, 0.93)], 8, planks(seed + 1, bw=0.3), a0=a0, a1=a0 + 2 * math.pi, res=0.008)
    # The lid's top is one face with straight boards: a fan of triangles would draw rings.
    top = [(0.34 * math.cos(a0 + k * math.pi / 4), 0.34 * math.sin(a0 + k * math.pi / 4), 0.93) for k in range(8)]
    parts.append(poly_panel(OAK, top, (1, 0, 0), planks(seed + 2, bw=0.14), res=0.006))
    return parts


def leg(x, y, h, seed):
    s = h / 0.86
    prof = [(0.0, 0.0), (0.035, 0.0), (0.035, 0.1 * s), (0.046, 0.14 * s), (0.03, 0.2 * s), (0.05, 0.45 * s), (0.03, 0.68 * s), (0.046, 0.72 * s), (0.04, h), (0.0, h)]
    return placed(lathe(OAK, prof, segs=8, res=0.006, seed=seed), x, y, 0)


@piece("chapel_offering_table", size=2048)
def offering_table(seed=121):
    """1.2 x 0.6 x 0.9 m, with a linen runner, a wooden bowl and a pewter plate."""
    parts = [beam_between(OAK, (-0.6, 0, 0.875), (0.6, 0, 0.875), 0.6, 0.05, seed=seed, chamfer=0.012, stations=2, wander=0)]
    k = 0
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(leg(sx * 0.52, sy * 0.22, 0.85, seed + 1 + k)); k += 1
        parts.append(beam_between(OAK, (sx * 0.52, -0.22, 0.14), (sx * 0.52, 0.22, 0.14), 0.045, 0.05, seed=seed + 6 + k, **TB))
    parts.append(beam_between(OAK, (-0.52, 0, 0.14), (0.52, 0, 0.14), 0.045, 0.05, seed=seed + 9, **TB))
    parts += box("linen", (-0.45, -0.31, 0.62), (0.05, 0.31, 0.906), cloth(seed), faces="-x+x-y+y+z", res=0.006)
    bowl = lathe(OAK, [(0.0, 0.0), (0.05, 0.0), (0.1, 0.035), (0.115, 0.075), (0.105, 0.075), (0.09, 0.04), (0.0, 0.02)], segs=10, res=0.005, seed=seed)
    parts.append(placed(bowl, -0.2, 0.0, 0.908))
    plate = lathe("pewter", [(0.0, 0.0), (0.07, 0.0), (0.12, 0.014), (0.118, 0.02), (0.07, 0.008), (0.0, 0.008)], segs=12, res=0.005, seed=seed + 1)
    parts.append(placed(plate, 0.33, -0.03, 0.9))
    return parts


@piece("chapel_altar", size=2048)
def altar(seed=131):
    """1.8 x 0.8 x 1.0 m: a stone slab on two block supports, a linen cloth, two unlit candles in iron sticks."""
    parts = []
    for k, (x0, x1) in enumerate(((-0.8, -0.38), (0.38, 0.8))):
        parts += box("ashlar", (x0, -0.34, 0), (x1, 0.34, 0.84), ASHLAR(seed + k), faces="-x+x-y+y", res=0.008)
    parts += box("dressed", (-0.9, -0.4, 0.84), (0.9, 0.4, 0.97), BLOCK(seed + 2), faces="-x+x-y+y+z-z", res=0.008)
    parts += box("linen", (-0.62, -0.415, 0.5), (0.62, 0.415, 0.982), cloth(seed + 3), faces="-x+x-y+y+z", res=0.006)
    for k, x in enumerate((-0.35, 0.35)):
        stick = lathe(IRON, [(0.0, 0.0), (0.05, 0.0), (0.045, 0.012), (0.012, 0.03), (0.012, 0.1), (0.02, 0.11), (0.012, 0.12), (0.014, 0.17), (0.04, 0.185), (0.04, 0.19), (0.0, 0.188)], segs=8, res=0.004, seed=seed + 5 + k)
        parts.append(placed(stick, x, 0.05, 0.984))
        parts.append(candle(x, 0.05, 0.984 + 0.188, seed + 7 + k))
    return parts


@piece("chapel_lectern", size=2048)
def lectern(seed=141):
    """0.6 m wide, 1.2 m tall, with a closed book (no lettering)."""
    parts = [box_part(OAK, 0.5, 0.5, 0.08, chamfer=0.012, seed=seed), placed(box_part(OAK, 0.38, 0.38, 0.08, chamfer=0.012, seed=seed + 1), 0, 0, 0.08),
             placed(box_part(OAK, 0.14, 0.14, 0.86, chamfer=0.014, seed=seed + 2), 0, 0, 0.16)]
    up = (0, -0.5, 1)
    parts.append(beam_between(OAK, (-0.3, 0, 1.08), (0.3, 0, 1.08), 0.44, 0.035, up=up, seed=seed + 3, **TB))
    parts.append(beam_between(OAK, (-0.3, -0.19, 1.0), (0.3, -0.19, 1.0), 0.03, 0.05, up=up, seed=seed + 4, **TB))
    parts.append(beam_between("leather", (-0.14, 0.01, 1.125), (0.14, 0.01, 1.125), 0.21, 0.05, up=up, seed=seed + 5, chamfer=0.01, stations=2, wander=0, facet=0.002, chip=0.003))
    return parts


@piece("chapel_candle_stand", size=1024)
def candle_stand(seed=151):
    """Iron, 1.3 m to the pan, with one unlit candle."""
    prof = [(0.0, 0.12), (0.03, 0.12), (0.02, 0.2), (0.016, 0.6), (0.028, 0.63), (0.016, 0.66), (0.016, 1.1), (0.03, 1.13), (0.016, 1.16), (0.02, 1.22),
            (0.11, 1.27), (0.12, 1.29), (0.1, 1.3), (0.02, 1.29), (0.0, 1.29)]
    parts = [lathe(IRON, prof, segs=8, res=0.005, seed=seed)]
    for k in range(3):
        a = math.radians(90 + 120 * k)
        parts.append(beam_between(IRON, (0.015 * math.cos(a), 0.015 * math.sin(a), 0.16), (0.25 * math.cos(a), 0.25 * math.sin(a), 0.012), 0.022, 0.022,
                                  seed=seed + 1 + k, chamfer=0.004, stations=5, wander=0, bow=0.05, facet=0.001, chip=0.002, res=0.005))
    parts.append(candle(0, 0, 1.29, seed + 5, r=0.026, h=0.24))
    return parts


@piece("chapel_sun_relief", size=1024, ground_ao=False)
def sun_relief(seed=161):
    """The Sun motif as a flat gold relief to fix on a wall or the altar front: a solid disc and exactly seven rays.
    No ring, no halo, no glow. It lies in the XZ plane facing -Y, 0.64 m across."""
    parts = []
    disc = [(0.15 * math.cos(a), -0.006, 0.15 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 20, endpoint=False)]
    flat = BLOCK(seed)
    parts.append(poly_panel("gold", disc, (1, 0, 0), flat, res=0.004))
    for k in range(7):
        a = math.pi / 2 + 2 * math.pi * k / 7
        d = 0.2
        p = lambda r, da: (r * math.cos(a + da), -0.006, r * math.sin(a + da))
        parts.append(poly_panel("gold", [p(0.17, -d), p(0.17, d), p(0.32, 0)], (1, 0, 0), flat, res=0.004, uv0=(k, 1)))
    return parts
