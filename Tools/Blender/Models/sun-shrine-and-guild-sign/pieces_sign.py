"""Sheet 3: the guild sign on a wall bracket and on a free-standing post, with and without the default emblem."""
from common import *


def _wall(seed, emblem):
    """Wall plate centre at the origin; the wall is the plane x = 0; the arm runs out along +X; the board faces -Y and +Y."""
    parts = [bar((0.0125, 0, -0.38), (0.0125, 0, 0.36), 0.1, 0.025, (1, 0, 0), seed)]
    for k, z in enumerate((-0.28, 0.0, 0.28)):
        r = lathe(IRON, [(0.016, 0.0), (0.014, 0.006), (0.0, 0.01)], segs=6, res=0.003, seed=seed + 1 + k, rough=0.0003)
        parts.append(r.rot(90, "Y").move(0.025, 0, z))
    za = 0.26
    parts.append(bar((0.02, 0, za), (1.22, 0, za), 0.036, 0.036, (0, 0, 1), seed + 5))
    arc = [(0.6 - 0.56 * math.cos(a), 0.0, -0.3 + 0.54 * math.sin(a)) for a in np.linspace(0.0, math.pi / 2, 9)]
    parts.append(mk.tube_path(IRON, arc, 0.015, segs=5, res=0.006, seed=seed + 6, rough=0.0006, up=(0, 1, 0), caps=True))
    top = -0.0
    for k, x in enumerate((0.36, 1.06)):
        parts += chain(x, 0, za - 0.018, top - 0.01, seed + 10 + 10 * k)
    parts += sign_board(0.71, top - 0.35, 0.9, 0.7, seed + 40, emblem)
    return parts


@piece("guild_sign_wall", ground_ao=False, views=("34", "front", "scale"))
def guild_sign_wall(seed=6300):
    """Wall-bracket guild sign with the default emblem: iron plate, arm and brace, two chains, 0.9 x 0.7 board."""
    return _wall(seed, True)


@piece("guild_sign_wall_blank", ground_ao=False)
def guild_sign_wall_blank(seed=6300):
    """The same sign with a bare board, for another emblem plate."""
    return _wall(seed, False)


def _post(seed, emblem):
    parts = tier(-0.3, 0.3, -0.3, 0.3, 0.0, 0.2, seed, 0.2, lw=(0.18, 0.34)) + tier(-0.21, 0.21, -0.21, 0.21, 0.2, 0.4, seed + 2, 0.2, lw=(0.18, 0.34))
    parts.append(timber((0, 0, 0.4), (0, 0, 2.6), 0.16, 0.16, seed + 4, up=(1, 0, 0), stations=5))
    za = 2.42
    parts.append(timber((-0.22, 0, za), (1.05, 0, za), 0.12, 0.14, seed + 5, stations=3))
    parts.append(timber((0.06, 0, 1.98), (0.42, 0, za - 0.06), 0.08, 0.09, seed + 6, stations=2))
    for k, x in enumerate((0.47, 0.93)):
        parts += strap((x, 0, za), (0, 1, 0), (0, 0, 1), 0.06, 0.07, 0.045, seed + 10 + 5 * k)
        parts += chain(x, 0, za - 0.075, 2.165, seed + 20 + 10 * k)
    parts += sign_board(0.7, 2.175 - 0.45, 0.7, 0.9, seed + 40, emblem)
    return parts


@piece("guild_sign_post", size=2048)
def guild_sign_post(seed=6400):
    """Free-standing guild sign, 2.6 m: oak post on a stone foot, arm with a knee brace, chains and a 0.7 x 0.9 board."""
    return _post(seed, True)


@piece("guild_sign_post_blank", size=2048)
def guild_sign_post_blank(seed=6400):
    """The same post sign with a bare board."""
    return _post(seed, False)


@piece("guild_emblem_plate", size=512, ground_ao=False)
def guild_emblem_plate(seed=6500):
    """The default emblem alone on a thin black-oak plate, 0.74 x 0.56, facing -Y, back at y = 0: fix it on a blank board."""
    parts = box(BLACK, (-0.37, -0.008, -0.28), (0.37, 0.0, 0.28), planks(seed, bw=0.15, vertical=True, groove=0.003), faces="-y-x+x+z-z", res=0.006)
    parts += emblem_picks(0, 0, 1.0, -0.013, -1, seed + 5)
    return parts
