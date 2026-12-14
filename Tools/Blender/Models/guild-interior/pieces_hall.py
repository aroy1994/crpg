"""Sheet A: guild hall architecture. Walls 4 m wide, 4 m high, 0.4 m thick, with a 1 m stone lower course."""
from common import *

WALL = dict(size=2048)
SILL, PLATE = ZS + 0.1, H - 0.1          # centre lines of the sill beam and the wall plate


def _wall(width=4.0, low=False, seed=1):
    hw = width / 2
    parts = course(-hw, hw, seed)
    if low:
        return parts + box("stone", (-hw, -T - 0.04, 0.99), (hw, T + 0.04, 1.0), FLAGS(seed + 1), faces="", res=0.008)
    parts.append(tim((-hw, SILL), (hw, SILL), 0.2, seed + 1))
    parts.append(tim((-hw, PLATE), (hw, PLATE), 0.2, seed + 2))
    z0, z1 = ZS + 0.2, H - 0.2
    posts = [-hw + 0.07, hw - 0.07] + ([-1.0, 1.0] if width > 3 else [])
    for k, x in enumerate(posts):
        parts.append(tim((x, z0), (x, z1), 0.14 if k < 2 else 0.18, seed + 10 + k))
    if width > 3:
        # arch braces in the middle panel, a rail in each side panel
        for sx in (-1, 1):
            parts.append(brace((sx * 0.93, 0, z0 + 0.5), (sx * 0.15, 0, z1 - 0.02), (sx, 0, 1.2), 0.15, seed + 20 + sx, depth=0.4))
            parts.append(tim((sx * 1.09, 2.45), (sx * (hw - 0.14), 2.45), 0.13, seed + 24 + sx, depth=0.36))
        parts += pegs([(x, zz) for x in (-1.0, 1.0) for zz in (SILL, PLATE)] + [(-0.9, z0 + 0.6), (0.9, z0 + 0.6)], seed)
    else:
        parts.append(tim((-hw + 0.14, 2.45), (hw - 0.14, 2.45), 0.13, seed + 24, depth=0.36))
    parts += infill(-hw + 0.1, hw - 0.1, z0, z1, seed)
    return parts


@piece("guild_wall_plain", **WALL)
def wall_plain():
    return _wall(4.0, seed=1)


@piece("guild_wall_plain_low", size=1024)
def wall_plain_low():
    return _wall(4.0, low=True, seed=3)


@piece("guild_wall_plain_2m", **WALL)
def wall_plain_2m():
    return _wall(2.0, seed=5)


@piece("guild_wall_plain_2m_low", size=1024)
def wall_plain_2m_low():
    return _wall(2.0, low=True, seed=7)


@piece("guild_wall_window", **WALL)
def wall_window(seed=21):
    """Long window: 2.4 x 1.4 m, sill at 1.5 m, six leaded lights."""
    hw = 2.0
    parts = course(-hw, hw, seed)
    parts.append(tim((-hw, SILL), (hw, SILL), 0.2, seed + 1))
    parts.append(tim((-hw, PLATE), (hw, PLATE), 0.2, seed + 2))
    z0, z1 = ZS + 0.2, H - 0.2
    for k, x in enumerate((-hw + 0.07, hw - 0.07, -1.28, 1.28)):
        parts.append(tim((x, z0), (x, z1), 0.14 if k < 2 else 0.16, seed + 10 + k))
    parts.append(tim((-1.2, 1.44), (1.2, 1.44), 0.12, seed + 15, depth=0.5))          # sill, standing proud
    parts.append(tim((-1.2, 2.96), (1.2, 2.96), 0.12, seed + 16, depth=0.42))
    for k in range(1, 6):
        x = -1.2 + 0.4 * k
        parts.append(tim((x, 1.5), (x, 2.9), 0.06, seed + 30 + k, depth=0.2, chamfer=0.008))
    pat = panes(seed)
    parts.append(poly_panel("pane", [(-1.2, -0.02, 1.5), (1.2, -0.02, 1.5), (1.2, -0.02, 2.9), (-1.2, -0.02, 2.9)], (1, 0, 0), pat, res=0.005))
    parts.append(poly_panel("pane", [(1.2, 0.02, 1.5), (-1.2, 0.02, 1.5), (-1.2, 0.02, 2.9), (1.2, 0.02, 2.9)], (-1, 0, 0), pat, res=0.005, uv0=(4, 0)))
    parts += infill(-hw + 0.1, -1.2, z0, z1, seed) + infill(1.2, hw - 0.1, z0, z1, seed + 1)
    parts += infill(-1.2, 1.2, z0, 1.5, seed + 2) + infill(-1.2, 1.2, 2.9, z1, seed + 3)
    parts += pegs([(x, zz) for x in (-1.28, 1.28) for zz in (SILL, PLATE, 1.44, 2.96)], seed)
    return parts


def _door_wall(low=False, seed=41):
    """4 m of wall with a 2.0 x 2.6 m opening in a stone surround with a flat lintel."""
    hw = 2.0
    t = T + 0.04
    parts = []
    for k, sx in enumerate((-1, 1)):
        a, b = (-hw, -1.25) if sx < 0 else (1.25, hw)
        parts += box("stone", (a, -t, 0), (b, t, ZS), STONE(seed + k), faces="-y+y+z", res=0.008)
        ja, jb = (-1.25, -1.0) if sx < 0 else (1.0, 1.25)
        top = 0.92 if low else 2.6
        parts += box("stone", (ja, -t - 0.04, 0), (jb, t + 0.04, top), FLAGS(seed + 4 + k), faces="-x+x-y+y" + ("+z" if low else ""), res=0.008)
        if not low:
            parts.append(tim((a, SILL), (b, SILL), 0.2, seed + 8 + k))
            x = sx * (hw - 0.07)
            parts.append(tim((x, ZS + 0.2), (x, H - 0.2), 0.14, seed + 10 + k))
            x = sx * 1.34
            parts.append(tim((x, ZS + 0.2), (x, H - 0.2), 0.16, seed + 12 + k))
    parts += box("stone", (-1.0, -t, 0.0), (1.0, t, 0.06), FLAGS(seed + 20), faces="-y+y+z", res=0.008)       # threshold
    if low:
        return parts
    parts += box("stone", (-1.4, -t - 0.06, 2.6), (1.4, t + 0.06, 2.9), FLAGS(seed + 21), faces="-x+x-y+y+z-z", res=0.008)
    parts.append(tim((-hw, PLATE), (hw, PLATE), 0.2, seed + 2))
    parts.append(tim((-0.0, 2.9), (0.0, H - 0.2), 0.14, seed + 3))
    parts += infill(-hw + 0.1, -1.25, ZS + 0.2, H - 0.2, seed)
    parts += infill(1.25, hw - 0.1, ZS + 0.2, H - 0.2, seed + 1)
    parts += infill(-1.3, 1.3, 2.9, H - 0.2, seed + 2)
    return parts


@piece("guild_wall_door", **WALL)
def wall_door():
    return _door_wall()


@piece("guild_wall_door_low", size=1024)
def wall_door_low():
    return _door_wall(low=True)


@piece("guild_door_leaf", size=2048)
def door_leaf(seed=51):
    """One 1.0 x 2.6 m leaf of the double doors, hinged on its left edge (x = 0). Mirror it for the other leaf."""
    t = 0.035
    parts = box(BOARD, (0, -t, 0), (1.0, t, 2.6), planks(seed, bw=0.2, vertical=True, gap=0.004), faces="-x+x-y+y+z-z", res=0.008)
    for k, z in enumerate((0.3, 1.3, 2.3)):
        parts.append(beam_between(BOARD, (0.04, t + 0.02, z), (0.96, t + 0.02, z), 0.16, 0.04, up=(0, 1, 0), seed=seed + 1 + k, chamfer=0.006, stations=2, wander=0))
        if k != 1:
            parts.append(strap((0.0, -t - 0.005, z), (0.66, -t - 0.005, z), 0.06, 0.01, (0, -1, 0), seed=seed + 5 + k))
            for f in (0.08, 0.3, 0.6):
                parts.append(peg((f, -t - 0.011, z), (0, -1, 0), seed + k, r=0.011, mat=IRON))
    # a plain iron pull: a bar on two stand-offs
    parts.append(strap((0.86, -t - 0.045, 1.15), (0.86, -t - 0.045, 1.4), 0.022, 0.022, (0, -1, 0), seed=seed + 9))
    for z in (1.17, 1.38):
        parts.append(strap((0.86, -t, z), (0.86, -t - 0.045, z), 0.02, 0.02, (0, 0, 1), seed=seed + 10))
    return parts


@piece("guild_column", size=2048)
def column(seed=61):
    """0.4 m square oak column, 4.0 m to the top of its head beams, on a 0.3 m stone base; four curved brackets."""
    parts = box("stone", (-0.32, -0.32, 0), (0.32, 0.32, 0.12), FLAGS(seed), faces="-x+x-y+y+z", res=0.008)
    parts += box("stone", (-0.26, -0.26, 0.12), (0.26, 0.26, 0.3), FLAGS(seed + 1), faces="-x+x-y+y+z", res=0.008)
    parts.append(beam_between(OAK, (0, 0, 0.3), (0, 0, 3.8), 0.4, 0.4, up=(0, 1, 0), seed=seed + 2, chamfer=0.03, stations=3, wander=0.004))
    parts.append(beam_between(OAK, (-0.6, 0, 3.9), (0.6, 0, 3.9), 0.3, 0.2, seed=seed + 3, **TB))
    parts.append(beam_between(OAK, (0, -0.6, 3.9), (0, 0.6, 3.9), 0.3, 0.2, seed=seed + 4, **TB))
    for k, (dx, dy) in enumerate(((1, 0), (-1, 0), (0, 1), (0, -1))):
        parts.append(brace((dx * 0.18, dy * 0.18, 2.95), (dx * 0.56, dy * 0.56, 3.8), (-dx, -dy, 0.6), 0.14, seed + 5 + k, bow=0.08, depth=0.16))
        parts.append(peg((dx * 0.2 + dy * 0.081, dy * 0.2 + dx * 0.081, 3.05), (dy, dx, 0), seed + k))
    return parts


@piece("guild_roof_truss", size=2048, ground_ao=False)
def roof_truss(seed=71):
    """King-post oak truss, 6 m span, 3 m high. z = 0 is the wall top; the tie beam rests on the wall plates."""
    y = dict(up=(0, 1, 0))
    parts = [beam_between(OAK, (-3.15, 0, 0.13), (3.15, 0, 0.13), 0.24, 0.22, seed=seed, chamfer=0.02, stations=3, wander=0.004)]
    parts.append(beam_between(OAK, (0, 0, 0.26), (0, 0, 2.92), 0.2, 0.2, seed=seed + 1, **TB, **y))
    for k, sx in enumerate((-1, 1)):
        parts.append(beam_between(OAK, (sx * 2.98, 0, 0.2), (sx * 0.05, 0, 3.0), 0.22, 0.2, seed=seed + 2 + k, **TB, **y))
        parts.append(beam_between(OAK, (sx * 1.5, 0, 0.26), (sx * 1.5, 0, 1.55), 0.16, 0.18, seed=seed + 4 + k, **TB, **y))
        parts.append(beam_between(OAK, (sx * 0.1, 0, 0.45), (sx * 1.38, 0, 1.52), 0.14, 0.16, seed=seed + 6 + k, **TB, **y))
        parts.append(beam_between(OAK, (sx * 0.1, 0, 1.75), (sx * 0.72, 0, 2.2), 0.12, 0.16, seed=seed + 8 + k, **TB, **y))
        parts.append(beam_between(OAK, (sx * 0.1, 0, 1.62), (sx * 1.42, 0, 1.62), 0.14, 0.16, seed=seed + 10 + k, **TB, **y))
        for p in ((sx * 1.5, 1.5), (sx * 2.75, 0.35), (sx * 1.5, 0.14), (sx * 0.4, 2.62)):
            parts.append(peg((p[0], -0.101, p[1]), (0, -1, 0), seed + k, mat=IRON))
            parts.append(peg((p[0], 0.101, p[1]), (0, 1, 0), seed + k + 9, mat=IRON))
    return parts


@piece("guild_roof_bay", size=2048, ground_ao=False)
def roof_bay(seed=81):
    """4 m of slate roof over a 6 m span, with purlins, common rafters and a ridge board. z = 0 is the wall top.
    The trusses are a separate piece: put one at each bay line."""
    e = 3.45
    h = lambda x, y: 3.3 - abs(x)
    parts = roof_face([(0, -2), (e, -2), (e, 2), (0, 2)], h, (1, 0), seed) + roof_face([(-e, -2), (0, -2), (0, 2), (-e, 2)], h, (-1, 0), seed + 1)
    parts.append(beam_between(OAK, (0, -2, 3.33), (0, 2, 3.33), 0.15, 0.15, up=(1, 1, 1.4), seed=seed + 2, chamfer=0.012, stations=3, wander=0.004))
    k = 0
    for sx in (-1, 1):
        for px in (1.1, 2.2):
            z = 3.3 - px - 0.19
            parts.append(beam_between(OAK, (sx * (px - 0.1), -2, z - 0.1), (sx * (px - 0.1), 2, z - 0.1), 0.15, 0.15, up=(sx, 0, 1), seed=seed + 10 + k, **TB)); k += 1
        for yy in (-1.5, -0.5, 0.5, 1.5):
            a = (sx * 3.3, yy, 3.3 - 3.3 - 0.14); b = (sx * 0.08, yy, 3.3 - 0.08 - 0.14)
            parts.append(beam_between(OAK, a, b, 0.1, 0.09, up=(0, 1, 0), seed=seed + 10 + k, **TB)); k += 1
    parts.append(beam_between(OAK, (0, -2, 3.05), (0, 2, 3.05), 0.08, 0.2, seed=seed + 40, **TB))
    return parts


@piece("guild_floor_plank", size=1024)
def floor_plank():
    return box(BOARD, (-1, -1, 0), (1, 1, 0.06), planks(91, bw=0.25, gap=0.006), faces="-x+x-y+y+z", res=0.008)
