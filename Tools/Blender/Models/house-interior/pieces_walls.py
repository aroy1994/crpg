"""Sheet A: walls and floors."""
from common import *

WALL = dict(size=2048)
SILL, TOP = PLINTH + 0.09, 3.0 - 0.09          # centre heights of the sill plate and the top plate


def _wall(width=2.0, low=False, kind="plaster", seed=1):
    hw = width / 2
    parts = plinth(-hw, hw, seed)
    parts.append(tim((-hw, SILL), (hw, SILL), 0.18, seed))
    z0 = PLINTH + 0.18
    z1 = 0.82 if low else 3.0 - 0.18
    if low:
        parts.append(tim((-hw, 0.86), (hw, 0.86), 0.08, seed + 1))
    else:
        parts.append(tim((-hw, TOP), (hw, TOP), 0.18, seed + 1))
    posts = [-hw + 0.05, hw - 0.05]
    mids = [-0.34, 0.34] if width < 3 else [-1.34, -0.67, 0.0, 0.67, 1.34]
    for k, x in enumerate(posts + mids):
        parts.append(tim((x, z0), (x, z1), 0.1 if k < 2 else 0.13, seed + 10 + k))
    if not low:
        for sx in (-1, 1):
            parts.append(tim((sx * (hw - 0.12), z1 - 0.06), (sx * (abs(mids[0]) + 0.1), z0 + 0.05), 0.12, seed + 20 + sx, depth=0.28))
        if width > 3:
            parts.append(tim((-1.34, 1.75), (1.34, 1.75), 0.12, seed + 30, depth=0.29))
        parts += pegs([(x, zz) for x in mids for zz in (SILL, TOP)], seed)
    parts += infill(-hw + 0.1, hw - 0.1, z0, z1, seed, kind)
    return parts


@piece("house_wall_plain", **WALL)
def wall_plain():
    return _wall(seed=1)


@piece("house_wall_plain_low", size=1024)
def wall_plain_low():
    return _wall(low=True, seed=2)


@piece("house_wall_plain_4m", **WALL)
def wall_plain_4m():
    return _wall(4.0, seed=3)


@piece("house_wall_plain_4m_low", size=1024)
def wall_plain_4m_low():
    return _wall(4.0, low=True, seed=4)


@piece("house_wall_brick", **WALL)
def wall_brick():
    return _wall(kind="brick", seed=5)


@piece("house_wall_wattle", **WALL)
def wall_wattle():
    return _wall(kind="wattle", seed=6)


def _doorway(low=False, seed=11):
    """Opening 1.1 m wide and 2.0 m high, centred, down to the floor."""
    parts = plinth(-1.0, -0.67, seed, ends="+x") + plinth(0.67, 1.0, seed + 1, ends="-x")
    parts += box("stone", (-0.55, -0.19, 0.0), (0.55, 0.19, 0.05), FLAGS(seed), faces="-y+y+z", res=0.008)
    z0 = PLINTH + 0.18
    z1 = 0.82 if low else 3.0 - 0.18
    for k, sx in enumerate((-1, 1)):
        parts.append(tim((sx * 1.0, SILL), (sx * 0.66, SILL), 0.18, seed + k))
        parts.append(tim((sx * 0.95, z0), (sx * 0.95, z1), 0.1, seed + 4 + k))
        parts.append(tim((sx * 0.61, 0.05), (sx * 0.61, 0.9 if low else 2.0), 0.12, seed + 6 + k))
        if low:
            parts.append(tim((sx * 1.0, 0.86), (sx * 0.67, 0.86), 0.08, seed + 8 + k))
        parts += infill(sx * 0.9 if sx < 0 else 0.67, -0.67 if sx < 0 else 0.9, z0, z1, seed + k)
    if not low:
        parts.append(tim((-0.67, 2.08), (0.67, 2.08), 0.16, seed + 12))
        parts.append(tim((-1.0, TOP), (1.0, TOP), 0.18, seed + 13))
        parts.append(tim((0.0, 2.16), (0.0, z1), 0.12, seed + 14))
        parts += infill(-0.67, 0.67, 2.16, z1, seed + 3)
        parts += pegs([(sx * 0.61, 2.08) for sx in (-1, 1)] + [(0.0, TOP)], seed)
    return parts


@piece("house_wall_doorway", **WALL)
def wall_doorway():
    return _doorway()


@piece("house_wall_doorway_low", size=1024)
def wall_doorway_low():
    return _doorway(low=True, seed=12)


@piece("house_wall_window", **WALL)
def wall_window(seed=21):
    """Opening 1.0 m wide and 1.2 m high, sill at 1.0 m."""
    parts = plinth(-1.0, 1.0, seed)
    z0, z1 = PLINTH + 0.18, 3.0 - 0.18
    parts.append(tim((-1.0, SILL), (1.0, SILL), 0.18, seed))
    parts.append(tim((-1.0, TOP), (1.0, TOP), 0.18, seed + 1))
    for k, sx in enumerate((-1, 1)):
        parts.append(tim((sx * 0.95, z0), (sx * 0.95, z1), 0.1, seed + 4 + k))
        parts.append(tim((sx * 0.56, z0), (sx * 0.56, z1), 0.12, seed + 6 + k))
        parts += infill(-0.9 if sx < 0 else 0.62, -0.62 if sx < 0 else 0.9, z0, z1, seed + k)
    parts.append(tim((-0.66, 0.96), (0.66, 0.96), 0.08, seed + 8, depth=0.38))
    parts.append(tim((-0.5, 2.26), (0.5, 2.26), 0.12, seed + 9))
    parts += infill(-0.5, 0.5, z0, 0.92, seed + 2) + infill(-0.5, 0.5, 2.32, z1, seed + 3)
    parts += pegs([(sx * 0.56, zz) for sx in (-1, 1) for zz in (SILL, TOP, 2.26)], seed)
    return parts


def _corner(low=False, seed=31):
    """Stands on a grid node and covers the ends of the walls that meet there (corner, T or cross)."""
    parts = box("stone", (-0.21, -0.21, 0), (0.21, 0.21, PLINTH), STONE(seed), faces="-x+x-y+y+z", res=0.008)
    parts.append(beam_between(FRAME, (0, 0, PLINTH), (0, 0, 0.9 if low else 3.0), 0.34, 0.34, up=(0, 1, 0), seed=seed, chamfer=0.02, stations=2, wander=0))
    return parts


@piece("house_corner_post", size=1024)
def corner_post():
    return _corner()


@piece("house_corner_post_low", size=1024)
def corner_post_low():
    return _corner(low=True, seed=32)


@piece("house_floor_plank", size=1024)
def floor_plank():
    return box(BOARD, (-1, -1, 0), (1, 1, 0.06), planks(41, bw=0.2), faces="-x+x-y+y+z")


@piece("house_floor_flagstone", size=1024)
def floor_flagstone():
    return box("stone", (-1, -1, 0), (1, 1, 0.08), FLAGS(42), faces="-x+x-y+y+z", res=0.008)


@piece("house_ceiling", size=2048)
def ceiling():
    """Joists with boards over them. Its underside is z = 0; the boards' top is the floor above."""
    parts = box(BOARD, (-1, -1, 0.2), (1, 1, 0.24), planks(43, bw=0.22), faces="-x+x-y+y+z-z")
    for k, x in enumerate((-0.5, 0.5)):
        parts.append(beam_between(FRAME, (x, -1, 0.1), (x, 1, 0.1), 0.13, 0.2, seed=44 + k, chamfer=0.015, stations=2, wander=0))
    return parts
