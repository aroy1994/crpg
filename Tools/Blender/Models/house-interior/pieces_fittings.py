"""Sheet C: openings and fittings."""
from common import *


def leaf(x0, x1, h, seed, ledges, hinge_left=True, t=0.022):
    """A ledged plank leaf standing on z = 0 between x0 and x1; ledges and ironwork on the -Y face."""
    parts = box(BOARD, (x0, -t, 0), (x1, t, h), planks(seed, bw=(x1 - x0) / max(3, round((x1 - x0) / 0.2)), vertical=True, gap=0.004), faces="-x+x-y+y+z-z", res=0.008)
    for k, z in enumerate(ledges):
        parts.append(beam_between(BOARD, (x0 + 0.03, -t - 0.02, z), (x1 - 0.03, -t - 0.02, z), 0.14, 0.04, up=(0, 1, 0), seed=seed + 1 + k, chamfer=0.006, stations=2, wander=0))
        xa, xb = (x0, x0 + 0.62 * (x1 - x0)) if hinge_left else (x1, x1 - 0.62 * (x1 - x0))
        parts.append(strap((xa, -t - 0.044, z), (xb, -t - 0.044, z), 0.05, 0.008, (0, -1, 0), seed=seed + 5 + k))
        for f in (0.15, 0.5, 0.9):
            parts.append(peg((xa + (xb - xa) * f, -t - 0.049, z), (0, -1, 0), seed + k, r=0.009, mat=IRON))
    return parts


@piece("house_door_leaf", size=2048)
def door_leaf(seed=151):
    """1.0 x 1.95 m. Pivot at the foot of the hinge edge, so it swings about its own origin."""
    parts = leaf(0.0, 1.0, 1.95, seed, (0.28, 1.0, 1.68))
    parts.append(beam_between(BOARD, (0.12, -0.042, 0.37), (0.88, -0.042, 0.92), 0.12, 0.036, up=(0, 1, 0), seed=seed + 9, chamfer=0.006, stations=2, wander=0))
    parts.append(strap((0.86, -0.05, 1.12), (0.86, -0.05, 1.3), 0.03, 0.014, (0, -1, 0), seed=seed + 10))
    parts.append(strap((0.78, -0.03, 1.21), (0.98, -0.03, 1.21), 0.035, 0.01, (0, -1, 0), seed=seed + 11))
    return parts


@piece("house_shutters", size=2048)
def shutters(seed=161):
    """A closed pair, each 0.5 x 1.2 m."""
    return leaf(-0.5, -0.005, 1.2, seed, (0.22, 0.98)) + leaf(0.005, 0.5, 1.2, seed + 20, (0.22, 0.98), hinge_left=False)


@piece("house_window_casement", size=1024)
def window_casement(seed=171):
    """Fits the 1.0 x 1.2 m opening. The glass is opaque."""
    parts = []
    fr = lambda a, b, w, k, d=0.1: tim(a, b, w, seed + k, depth=d, chamfer=0.008)
    parts += [fr((-0.465, 0), (-0.465, 1.2), 0.07, 0), fr((0.465, 0), (0.465, 1.2), 0.07, 1), fr((-0.43, 0.035), (0.43, 0.035), 0.07, 2),
              fr((-0.43, 1.165), (0.43, 1.165), 0.07, 3), fr((0, 0.07), (0, 1.13), 0.045, 4, 0.07), fr((-0.43, 0.6), (0.43, 0.6), 0.045, 5, 0.07)]
    pat = panes(seed)
    parts.append(poly_panel("pane", [(-0.43, -0.012, 0.07), (0.43, -0.012, 0.07), (0.43, -0.012, 1.13), (-0.43, -0.012, 1.13)], (1, 0, 0), pat, res=0.004))
    parts.append(poly_panel("pane", [(0.43, 0.012, 0.07), (-0.43, 0.012, 0.07), (-0.43, 0.012, 1.13), (0.43, 0.012, 1.13)], (-1, 0, 0), pat, res=0.004))
    return parts


@piece("house_hearth", size=2048)
def hearth(seed=181):
    """Stone fireplace, 1.6 m wide, unlit. A fire is a light in Unity, never part of the model."""
    parts = box("stone", (-0.8, -0.45, 0), (0.8, 0.45, 0.12), FLAGS(seed), faces="-x+x-y+z", res=0.008)
    parts += box("soot", (-0.5, 0.2, 0.12), (0.5, 0.21, 0.86), STONE(seed + 1), faces="-y", res=0.008)
    parts += box("stone", (-0.8, 0.2, 0.12), (0.8, 0.45, 1.2), STONE(seed + 2), faces="-x+x+y+z", res=0.008)
    for k, sx in enumerate((-1, 1)):
        x0, x1 = (-0.8, -0.5) if sx < 0 else (0.5, 0.8)
        parts += box("stone", (x0, -0.3, 0.12), (x1, 0.2, 0.86), STONE(seed + 3 + k), faces="-x+x-y", res=0.008)
    parts += box("soot", (-0.5, -0.3, 0.86), (0.5, 0.2, 0.87), FLAGS(seed + 5), faces="-z", res=0.01)
    parts += box("stone", (-0.8, -0.3, 0.86), (0.8, 0.2, 1.0), STONE(seed + 8), faces="-x+x", res=0.008)
    parts.append(beam_between(FRAME, (-0.84, -0.26, 0.93), (0.84, -0.26, 0.93), 0.24, 0.15, seed=seed + 6, chamfer=0.02, stations=3))
    parts += box("stone", (-0.62, -0.2, 1.0), (0.62, 0.2, 1.2), STONE(seed + 7), faces="-x+x-y+z", res=0.008)
    parts += box("stone", (-0.8, -0.3, 0.99), (0.8, 0.2, 1.0), FLAGS(seed + 9), faces="+z", res=0.008)
    # Iron crane, hook and pot; two cold logs.
    parts.append(rod_between(IRON, (-0.5, -0.02, 0.74), (0.5, -0.02, 0.74), 0.012, segs=5))
    parts.append(rod_between(IRON, (0.05, -0.02, 0.74), (0.05, -0.02, 0.52), 0.007, segs=4))
    pot = lathe(IRON, [(0.0, 0.0), (0.09, 0.0), (0.14, 0.05), (0.15, 0.13), (0.125, 0.2), (0.135, 0.22), (0.11, 0.225), (0.0, 0.2)], segs=10, res=0.006, seed=seed)
    parts.append(pot.move(0.05, -0.02, 0.31))
    parts.append(rod_between(BOARD, (-0.34, -0.12, 0.17), (0.1, 0.06, 0.17), 0.05, segs=6, rough=0.004))
    parts.append(rod_between(BOARD, (-0.3, 0.08, 0.17), (0.2, -0.1, 0.25), 0.045, segs=6, rough=0.004))
    return parts
