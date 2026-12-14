"""Sheet A: chapel architecture."""
from common import *

WALL = dict(size=2048)
LANCET = dict(w=0.8, sill=1.2, hs=2.9, R=0.8)          # 0.8 x 2.4 m, equilateral head
ARCADE = dict(w=2.6, sill=0.0, hs=2.3, R=1.9)
DOOR = dict(w=1.2, sill=0.0, hs=1.9, R=1.05)           # 1.2 x about 2.6 m


def glass(op, seed):
    """Leaded glass set in the middle of the wall, both faces."""
    o = outline(op)
    pat = panes(seed)
    return [poly_panel("pane", [(x, -0.02, z) for x, z in o], (1, 0, 0), pat, res=0.005),
            poly_panel("pane", [(-x, 0.02, z) for x, z in o], (-1, 0, 0), pat, res=0.005, uv0=(3, 0))]


def sill_block(op, seed, t=T):
    hw = op["w"] / 2 + 0.2
    return box("dressed", (-hw, -t - 0.07, op["sill"] - 0.14), (hw, t + 0.07, op["sill"]), ASHLAR(seed), faces="-x+x-y+y+z-z", res=0.008)


@piece("chapel_wall_plain", **WALL)
def wall_plain():
    return wall_seg(4.0, 1)


@piece("chapel_wall_plain_2m", **WALL)
def wall_plain_2m():
    return wall_seg(2.0, 2)


@piece("chapel_wall_plain_low", size=1024)
def wall_plain_low():
    return wall_seg(4.0, 3, low=True)


@piece("chapel_wall_plain_2m_low", size=1024)
def wall_plain_2m_low():
    return wall_seg(2.0, 4, low=True)


@piece("chapel_wall_lancet", **WALL)
def wall_lancet():
    return wall_seg(4.0, 5, op=LANCET) + glass(LANCET, 6) + sill_block(LANCET, 7)


@piece("chapel_arcade_bay", **WALL)
def arcade_bay(seed=11):
    """Two square piers and one pointed arch; 2.6 m clear between the piers."""
    parts = wall_seg(4.0, seed, op=ARCADE)
    for k, sx in enumerate((-1, 1)):
        x0, x1 = (-2.0, -1.3) if sx < 0 else (1.3, 2.0)
        parts += box("ashlar", (x0, -0.3, ZB), (x1, 0.3, 2.3), ASHLAR(seed + 2 + k), faces="-y+y" + ("+x" if sx < 0 else "-x"), res=0.008)
        parts += box("dressed", (x0 - 0.0, -0.34, 2.3), (x1 + (0.04 if sx < 0 else 0.0) - (0.04 if sx > 0 else 0.0) * 0, 0.34, 2.42), ASHLAR(seed + 4 + k), faces="-y+y+z-z" + ("+x" if sx < 0 else "-x"), res=0.008)
    return parts


@piece("chapel_wall_doorway", **WALL)
def wall_doorway(seed=21):
    """2 m of wall with a pointed doorway and two steps on the outer (-Y) side."""
    parts = wall_seg(2.0, seed, op=DOOR)
    parts += box("ashlar", (-0.95, -0.95, 0.0), (0.95, -T - 0.05, 0.1), SQUARES(seed + 1), faces="-x+x-y+z", res=0.008)
    parts += box("ashlar", (-0.8, -0.65, 0.1), (0.8, -T - 0.05, 0.2), SQUARES(seed + 2), faces="-x+x-y+z", res=0.008)
    parts += box("ashlar", (-0.6, -T - 0.05, 0.0), (0.6, T + 0.05, 0.2), SQUARES(seed + 3), faces="+y+z", res=0.008)
    return parts


@piece("chapel_wall_doorway_low", size=1024)
def wall_doorway_low(seed=22):
    parts = wall_seg(2.0, seed, op=DOOR, low=True)
    parts += box("ashlar", (-0.95, -0.95, 0.0), (0.95, -T - 0.05, 0.1), SQUARES(seed + 1), faces="-x+x-y+z", res=0.008)
    parts += box("ashlar", (-0.8, -0.65, 0.1), (0.8, -T - 0.05, 0.2), SQUARES(seed + 2), faces="-x+x-y+z", res=0.008)
    parts += box("ashlar", (-0.6, -T - 0.05, 0.0), (0.6, T + 0.05, 0.2), SQUARES(seed + 3), faces="+y+z", res=0.008)
    return parts


@piece("chapel_door", size=2048)
def door(seed=31):
    """Pointed oak leaf for the doorway. Pivot at the foot of the hinge edge; stands 0.2 m up, on the top step."""
    op = dict(DOOR, w=1.16, R=1.03)
    o = [(x + 0.58, z) for x, z in outline(op)]
    pat = planks(seed, bw=0.193, vertical=True, gap=0.004)
    parts = [poly_panel(OAK, [(x, -0.03, z) for x, z in o], (1, 0, 0), pat, res=0.008),
             poly_panel(OAK, [(1.16 - x, 0.03, z) for x, z in o], (-1, 0, 0), pat, res=0.008, uv0=(5, 0))]
    # the edge all round
    for a, b in zip(o, o[1:] + o[:1]):
        parts.append(poly_panel(OAK, [(a[0], 0.03, a[1]), (a[0], -0.03, a[1]), (b[0], -0.03, b[1]), (b[0], 0.03, b[1])], (0, 1, 0), planks(seed + 1, bw=0.2), res=0.01))
    for k, z in enumerate((0.35, 1.55)):
        parts.append(beam_between(IRON, (0.0, -0.036, z), (0.8, -0.036, z), 0.06, 0.01, up=(0, -1, 0), seed=seed + 3 + k, chamfer=0.002, stations=2, wander=0, facet=0.0006, chip=0.001, res=0.005))
    parts.append(beam_between(IRON, (0.98, -0.04, 1.0), (0.98, -0.04, 1.2), 0.03, 0.016, up=(0, -1, 0), seed=seed + 6, chamfer=0.003, stations=2, wander=0, facet=0.0006, chip=0.001, res=0.005))
    return parts


@piece("chapel_apse", size=2048)
def apse(seed=41):
    """Five sides of a ten-sided end, 4 m across, bulging toward -Y. The three middle sides have small lancets."""
    R = 2.0
    L = 2 * R * math.sin(math.radians(18)) + 2 * T * math.tan(math.radians(18))
    small = dict(w=0.4, sill=1.7, hs=2.75, R=0.4)
    parts = []
    for k in range(5):
        am = math.radians(180 + 36 * k + 18)
        r = R * math.cos(math.radians(18))
        op = small if 1 <= k <= 3 else None
        seg = wall_seg(L, seed + k * 10, op=op)
        if op:
            seg += glass(op, seed + k) + sill_block(op, seed + k + 5)
        parts += moved(seg, rot=math.degrees(am) + 90)
        moved(seg, x=r * math.cos(am), y=r * math.sin(am))
    return parts


@piece("chapel_apse_roof", size=2048, ground_ao=False)
def apse_roof(seed=51):
    """Half a ten-sided slate cone over the apse. z = 0 is the wall top; the flat side meets the nave gable."""
    return prism("slate", [(2.75, -0.25), (0.0, 1.9)], 5, slates(seed), a0=math.pi, a1=2 * math.pi)


@piece("chapel_buttress", size=2048)
def buttress(seed=61):
    """Two-stage stone buttress. Its back (y = 0) goes against the wall's outer face; it stands out 0.8 m toward -Y."""
    parts = box("ashlar", (-0.45, -0.9, 0), (0.45, 0, 0.5), ASHLAR(seed), faces="-x+x-y+z", res=0.008)
    parts += box("ashlar", (-0.35, -0.8, 0.5), (0.35, 0, 2.2), ASHLAR(seed + 1), faces="-x+x-y", res=0.008)
    parts += box("ashlar", (-0.35, -0.5, 2.2), (0.35, 0, 3.3), ASHLAR(seed + 2), faces="-x+x-y", res=0.008)
    # sloped weatherings
    for k, (y0, y1, z0, z1) in enumerate(((-0.8, -0.5, 2.2, 2.6), (-0.5, 0.0, 3.3, 3.8))):
        parts.append(poly_panel("dressed", [(-0.37, y0 - 0.03, z0), (0.37, y0 - 0.03, z0), (0.37, y1, z1), (-0.37, y1, z1)], (1, 0, 0), ASHLAR(seed + 5 + k), res=0.008))
        for sx in (-1, 1):
            tri = [(sx * 0.35, y0, z0), (sx * 0.35, y1, z0), (sx * 0.35, y1, z1)]
            parts.append(poly_panel("ashlar", tri if sx > 0 else tri[::-1], (0, 1, 0), ASHLAR(seed + 8 + k), res=0.008))
    return parts


@piece("chapel_floor_flagstone", size=1024)
def floor():
    return box("ashlar", (-1, -1, 0), (1, 1, 0.08), SQUARES(71), faces="-x+x-y+y+z", res=0.008)


@piece("chapel_roof_truss_bay", size=2048, ground_ao=False)
def roof_truss_bay(seed=81):
    """4 m of nave roof over a 4 m span (walls on the grid lines): slate, purlins, and one arch-braced oak truss.
    z = 0 is the wall top. The braces and wall posts hang 1 m below it, against the inner wall faces."""
    e = 2.6
    h = lambda x, y: 2.3 - abs(x)
    parts = roof_face([(0, -2), (e, -2), (e, 2), (0, 2)], h, (1, 0), seed) + roof_face([(-e, -2), (0, -2), (0, 2), (-e, 2)], h, (-1, 0), seed + 1)
    parts.append(cap((0, -2, 2.33), (0, 2, 2.33), seed + 2))
    off = 0.14 / math.sqrt(2)
    tb = dict(chamfer=0.015, stations=2, wander=0)
    k = 0
    for sx in (-1, 1):
        # principal rafter, common rafters, purlin, wall post and arch brace
        a = (sx * (e - 0.1 - off), 0, 2.3 - (e - 0.1) - off); b = (sx * (0.08 - off), 0, 2.3 - 0.08 - off)
        parts.append(beam_between(OAK, a, b, 0.2, 0.16, up=(0, 1, 0), seed=seed + 10 + k, **tb)); k += 1
        for y in (-1.5, 1.5):
            a2 = (a[0], y, a[2]); b2 = (b[0], y, b[2])
            parts.append(beam_between(OAK, a2, b2, 0.12, 0.09, up=(0, 1, 0), seed=seed + 10 + k, **tb)); k += 1
        px = 1.25
        parts.append(beam_between(OAK, (sx * (px - 0.22), -2, 2.3 - px - 0.22), (sx * (px - 0.22), 2, 2.3 - px - 0.22), 0.14, 0.14, up=(sx, 0, 1), seed=seed + 10 + k, **tb)); k += 1
        parts.append(beam_between(OAK, (sx * 1.66, 0, -1.0), (sx * 1.66, 0, 0.35), 0.16, 0.16, up=(0, 1, 0), seed=seed + 10 + k, **tb)); k += 1
        parts.append(beam_between(OAK, (sx * 1.62, 0, -0.75), (sx * 0.42, 0, 1.22), 0.16, 0.12, up=(0, 1, 0), seed=seed + 10 + k, chamfer=0.015, stations=7, wander=0, bow=-0.22 * 1)); k += 1
    parts.append(beam_between(OAK, (-1.05, 0, 1.3), (1.05, 0, 1.3), 0.18, 0.16, up=(0, 1, 0), seed=seed + 30, **tb))
    return parts


@piece("chapel_bell_turret", size=2048)
def bell_turret(seed=91):
    """1.2 m square: stone curb, four oak posts, a slate spire and a hung bell. Stands on the ridge or a flat."""
    parts = box("ashlar", (-0.6, -0.6, 0), (0.6, 0.6, 0.3), ASHLAR(seed), faces="-x+x-y+y+z", res=0.008)
    tb = dict(chamfer=0.012, stations=2, wander=0)
    k = 0
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(beam_between(OAK, (sx * 0.5, sy * 0.5, 0.3), (sx * 0.5, sy * 0.5, 1.4), 0.12, 0.12, up=(0, 1, 0), seed=seed + 1 + k, **tb)); k += 1
    for z, w in ((1.33, 0.12), (0.62, 0.08)):
        for s in (-1, 1):
            parts.append(beam_between(OAK, (-0.56, s * 0.5, z), (0.56, s * 0.5, z), 0.09, w, seed=seed + 1 + k, **tb)); k += 1
            parts.append(beam_between(OAK, (s * 0.5, -0.56, z), (s * 0.5, 0.56, z), 0.09, w, seed=seed + 1 + k, **tb)); k += 1
    parts += prism("slate", [(1.0, 1.36), (0.0, 2.45)], 4, slates(seed + 20, expo=0.11, wr=(0.1, 0.18)), a0=math.pi / 4, a1=math.pi / 4 + 2 * math.pi)
    c = 0.98 / math.sqrt(2)
    parts.append(poly_panel(OAK, [(-c, c, 1.38), (c, c, 1.38), (c, -c, 1.38), (-c, -c, 1.38)], (1, 0, 0), planks(seed + 21, bw=0.16), res=0.014))
    parts.append(beam_between(OAK, (-0.5, 0, 1.2), (0.5, 0, 1.2), 0.1, 0.1, seed=seed + 30, **tb))
    bell = lathe("bronze", [(0.0, 0.03), (0.19, 0.0), (0.21, 0.02), (0.2, 0.05), (0.15, 0.12), (0.125, 0.26), (0.09, 0.34), (0.0, 0.37)], segs=10, res=0.006, seed=seed)
    parts.append(bell.move(0, 0, 0.76))
    parts.append(rod_between(IRON, (0, 0, 1.1), (0, 0, 1.2), 0.02, segs=5))
    return parts
