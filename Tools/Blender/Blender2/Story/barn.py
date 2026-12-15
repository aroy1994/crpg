"""The tithe barn of Old Dell (side quest S6: Church land, the Bishop's agent claims it and the mill). Built on the Town
set's building parts (copied here: townlib.py, parts.py, detail.py) with the shared library materials and metric UVs,
like Town's buildings; the `wear` colours as Town's.

Old piece (Tools/Blender/build_kit.py tithe_barn): 16 x 8 m stone walls 4 m high, a 4 m thatched roof (16.6 x 8.8), the
big doors in the -X gable end. Kept: size, pivot (middle of the footprint on the ground), doors at -X.
New: coursed rubble walls with dressed quoins, three buttresses on each long side, tall ventilation slits, stone
gables, a pair of boarded cart doors under a timber lintel and relieving arch stones, the Church's seven-rayed sun
plaque over them (the barn is Church land), a small side door on the -Y long side, a deep thatch roof."""
import math
from townlib import Rz, T
import parts as P
from parts import Opening

L, D, H, RISE = 16.0, 8.0, 4.0, 4.0
TW = 0.55


def tithe_barn(g):
    g.big_zcuts += [H - 0.5, 2.6]; g.grid = 2.0; g.damp_h = 0.5
    X, Y = L / 2, D / 2
    slits = [-5.6, -2.0, 2.0, 5.6]
    def long_ops(face):
        ops = [Opening("window", u - 0.07, u + 0.07, 1.3, 2.9, lit=False) for u in slits]
        if face == "front":
            ops.append(Opening("door", -1.45, -0.5, 0.0, 2.1))
        return ops
    for face, m in (("front", T(0, -Y, 0)), ("back", T(0, Y, 0) @ Rz(180))):
        with g.xf(m):
            P.stone_wall(g, -X, X, 0.0, H, long_ops(face), T_=TW, quoins=(True, True), quoin_band="quoin_rough")
            for u in (-3.8, 0.0, 3.8):
                g.block((u - 0.3, -0.45, 0.0), (u + 0.3, 0.0, 2.6), "limestone_rough", skip="-z+y")
                g.stone_band((u - 0.33, -0.48, 2.6), (u + 0.33, 0.02, 2.82), "coping", along="x", skip="+y")
    dr = Opening("door", -1.4, 1.4, 0.0, 3.4)
    for sx, m, ops in ((1, T(X, 0, 0) @ Rz(90), []), (-1, T(-X, 0, 0) @ Rz(-90), [dr])):
        with g.xf(m):
            P.stone_wall(g, -(Y - TW), Y - TW, 0.0, H, ops, T_=TW, plinth=True, surrounds=False)
            if ops:
                # timber lintel, voussoir-like relieving stones above it, the Church's ray plaque, worn threshold
                g.beam((-1.65, -0.08, 3.5), (1.65, -0.08, 3.5), 0.24, 0.22)
                for k in range(9):
                    a0 = math.pi * k / 9; a1 = math.pi * (k + 1) / 9
                    c0, s0, c1, s1 = math.cos(a0), math.sin(a0), math.cos(a1), math.sin(a1)
                    r0, r1 = 1.62, 2.02
                    pts = [(r0 * c0, -0.03, 3.62 + r0 * s0 * 0.42), (r1 * c0, -0.03, 3.62 + r1 * s0 * 0.42),
                           (r1 * c1, -0.03, 3.62 + r1 * s1 * 0.42), (r0 * c1, -0.03, 3.62 + r0 * s1 * 0.42)]
                    if g.lod0 or k % 2 == 0:
                        g.stone_band((min(p[0] for p in pts), -0.05, min(p[2] for p in pts)), (max(p[0] for p in pts), 0.02, max(p[2] for p in pts)), "lintel", along="x", skip="+y")
                g.atlas_quad((-0.4, -0.06, 4.55), (0.4, -0.06, 4.55), (0.4, -0.06, 5.35), (-0.4, -0.06, 5.35), "plaque_ray", facing=(0, -1, 0))
                g.stone_band((-1.5, -0.35, 0.0), (1.5, 0.0, 0.1), "step", along="x", skip="-z+y")
    tv = P.gable_roof(g, X + 0.3, Y + 0.4, H, RISE, kind="thatch")
    for sx, m in ((1, T(X, 0, 0) @ Rz(90)), (-1, T(-X, 0, 0) @ Rz(-90))):
        with g.xf(m):
            P.gable_wall(g, Y, H, Y + 0.4, RISE, tv, frame=False, T_=TW)
            # an owl hole high in each gable
            g.atlas_quad((-0.18, -0.01, 6.0), (0.18, -0.01, 6.0), (0.18, -0.01, 6.45), (-0.18, -0.01, 6.45), "soot", facing=(0, -1, 0))


PIECES = {"tithe_barn": tithe_barn}
