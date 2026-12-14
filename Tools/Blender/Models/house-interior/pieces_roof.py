"""Sheet B: stairs and roof. Roofs pitch at 45 degrees over a 4 m span; z = 0 is the top of the wall."""
from common import *

RISE, RUN = 3.0 / 17, 0.28
OVER = 0.3      # eave overhang


def flight(n, seed, treads=None, width=1.0):
    """n risers going up along +Y from the origin, with 'treads' treads (n by default), a boarded soffit and strings."""
    treads = n if treads is None else treads
    w = width / 2
    parts = []
    for k in range(n):
        y, z = k * RUN, k * RISE
        parts.append(poly_panel(BOARD, [(-w, y, z), (w, y, z), (w, y, z + RISE), (-w, y, z + RISE)], (1, 0, 0),
                                planks(seed + k, bw=0.4), uv0=(k * 1.3, 0.1)))
        if k < treads:
            parts.append(poly_panel(BOARD, [(-w, y, z + RISE), (w, y, z + RISE), (w, y + RUN, z + RISE), (-w, y + RUN, z + RISE)], (1, 0, 0),
                                    planks(seed + 40 + k, bw=0.31), uv0=(k * 2.1, 0.015)))
    L = treads * RUN; s = RISE / RUN
    parts.append(poly_panel(BOARD, [(w, 0, -0.04), (-w, 0, -0.04), (-w, L, L * s - 0.04), (w, L, L * s - 0.04)], (-1, 0, 0), planks(seed + 90, bw=0.2, vertical=True)))
    for k, sx in enumerate((-1, 1)):
        x = sx * (w + 0.03)
        parts.append(beam_between(FRAME, (x, -0.1, -0.1 * s + RISE / 2), (x, L, L * s + RISE / 2), 0.06, 0.34, seed=seed + 95 + k, chamfer=0.01, stations=2, wander=0))
    return parts


def rail(pts, seed, x, post=0.08, h=0.95):
    """Posts at each (y, z) base point on the line x, and a handrail over them."""
    parts = []
    for k, (y, z) in enumerate(pts):
        parts.append(beam_between(FRAME, (x, y, z), (x, y, z + h + 0.06), post, post, up=(0, 1, 0), seed=seed + k, chamfer=0.01, stations=2, wander=0))
    for a, b in zip(pts[:-1], pts[1:]):
        parts.append(beam_between(FRAME, (x, a[0], a[1] + h), (x, b[0], b[1] + h), 0.07, 0.08, seed=seed + 9, chamfer=0.012, stations=2, wander=0))
    return parts


def moved(parts, x=0.0, y=0.0, z=0.0, rot=0.0):
    for p in parts:
        if rot:
            p.rot(rot)
        p.move(x, y, z)
    return parts


@piece("house_stairs_straight", size=2048)
def stairs_straight():
    parts = flight(17, 51)
    s = RISE / RUN
    parts += rail([(y, y * s + RISE) for y in (0.05, 2.38, 4.7)], 55, 0.53)
    return moved(parts, y=-17 * RUN / 2)


@piece("house_stairs_l", size=2048)
def stairs_l():
    """Eight risers up to a 1 m square landing, then nine more at a right angle (toward +X)."""
    zl = 8 * RISE
    parts = flight(8, 61, treads=7)
    y0 = 7 * RUN
    parts += box(BOARD, (-0.5, y0, zl - 0.05), (0.5, y0 + 1.0, zl), planks(63, bw=0.2), faces="-x+y+z-z")
    for k, (x, y) in enumerate(((-0.44, y0 + 0.06), (0.44, y0 + 0.06), (-0.44, y0 + 0.94), (0.44, y0 + 0.94))):
        parts.append(beam_between(FRAME, (x, y, -0.02), (x, y, zl - 0.05), 0.1, 0.1, up=(0, 1, 0), seed=64 + k, chamfer=0.012, stations=2, wander=0))
    parts += moved(flight(9, 71), rot=-90, x=0.5, y=y0 + 0.5, z=zl)
    s = RISE / RUN
    parts += rail([(0.05, RISE), (y0 + 0.06, zl), (y0 + 0.94, zl)], 75, -0.53)
    parts += moved(rail([(0.06, zl), (9 * RUN - 0.05, zl + 9 * RISE)], 78, 0.53), rot=-90, x=0.5, y=y0 + 0.5)
    return moved(parts, x=-(9 * RUN) / 2, y=-(y0 + 1.0) / 2)

# ----------------------------------------------------------------------------------------------------------------------
# Roofs
# ----------------------------------------------------------------------------------------------------------------------

def roof_face(plan, h, dn, seed, under=True):
    """One flat slope. plan: its outline seen from above; h(x, y): the roof height; dn: the downhill direction."""
    pts = [(x, y, h(x, y)) for x, y in plan]
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(plan, plan[1:] + plan[:1]))
    if area < 0:
        pts = pts[::-1]
    u = (-dn[1], dn[0], 0)
    parts = [poly_panel("slate", pts, u, slates(seed))]
    if under:
        n = np.array([dn[0], dn[1], 1.0]) / math.sqrt(2)
        low = [tuple(np.array(p) - n * 0.06) for p in pts][::-1]
        parts.append(poly_panel(BOARD, low, (-u[0], -u[1], 0), planks(seed + 5, bw=0.18), res=0.014, uvscale=0.5))
    return parts


def cap(p0, p1, seed, w=0.15, mat=FRAME):
    """A ridge or hip board, set on its corner."""
    return beam_between(mat, p0, p1, w, w, up=(1, 1, 1.4), seed=seed, chamfer=0.012, stations=3, wander=0.004)


def rafter(y, sx, seed, x_out=2.0 + OVER, x_in=0.06):
    """Under the slope on the side sx, at the position y along the roof."""
    off = 0.13 / math.sqrt(2)
    a = (sx * (x_out - off), y, 2 - x_out - off); b = (sx * (x_in - off), y, 2 - x_in - off)
    return beam_between(FRAME, a, b, 0.14, 0.1, up=(0, 1, 0), seed=seed, chamfer=0.012, stations=2, wander=0)


ROOF = dict(size=2048, ground_ao=False)


@piece("house_roof_gable", **ROOF)
def roof_gable():
    h = lambda x, y: 2 - abs(x)
    e = 2 + OVER
    parts = roof_face([(0, -1), (e, -1), (e, 1), (0, 1)], h, (1, 0), 81) + roof_face([(-e, -1), (0, -1), (0, 1), (-e, 1)], h, (-1, 0), 82)
    k = 0
    for y in (-0.667, 0.0, 0.667):
        for sx in (-1, 1):
            parts.append(rafter(y, sx, 83 + k)); k += 1
    parts.append(beam_between(FRAME, (-0.95, 0, 0.9), (0.95, 0, 0.9), 0.12, 0.1, up=(0, 1, 0), seed=90, chamfer=0.012, stations=2, wander=0))
    parts.append(cap((0, -1, 2.03), (0, 1, 2.03), 91))
    for sx in (-1, 1):
        parts.append(beam_between(FRAME, (sx * (e - 0.03), -1, -OVER - 0.04), (sx * (e - 0.03), 1, -OVER - 0.04), 0.05, 0.1, up=(sx, 0, 1), seed=92 + sx, chamfer=0.008, stations=2, wander=0))
    return parts


@piece("house_roof_ridge", size=1024, ground_ao=False)
def roof_ridge():
    """A 2 m ridge board with a lead apron each side, for runs the roof pieces do not cap themselves."""
    parts = [cap((0, -1, 0.03), (0, 1, 0.03), 95)]
    for sx in (-1, 1):
        parts.append(beam_between("lead", (sx * 0.16, -1, -0.15), (sx * 0.16, 1, -0.15), 0.22, 0.012, up=(sx, 0, 1), seed=96 + sx, chamfer=0.003, stations=2, wander=0, facet=0.002, chip=0.002))
    return parts


@piece("house_roof_hip_end", **ROOF)
def roof_hip_end():
    """Closes a gable run: 4 x 4 m cell, hip toward -Y, ridge from the centre to +Y."""
    h = lambda x, y: min(x + 2, 2 - x, y + 2)
    e = 2 + OVER
    parts = roof_face([(-e, -e), (e, -e), (0, 0)], h, (0, -1), 101)
    parts += roof_face([(e, -e), (e, 2), (0, 2), (0, 0)], h, (1, 0), 102) + roof_face([(-e, 2), (-e, -e), (0, 0), (0, 2)], h, (-1, 0), 103)
    parts.append(cap((0, 0, 2.03), (0, 2, 2.03), 104))
    for sx in (-1, 1):
        parts.append(cap((sx * e, -e, -OVER + 0.03), (0, 0, 2.05), 105 + sx, w=0.13))
    return parts


@piece("house_roof_valley", **ROOF)
def roof_valley():
    """Turns a gable run through 90 degrees: one arm leaves toward -Y, the other toward +X."""
    h = lambda x, y: min(x + 2, 2 - y, max(2 - x, y + 2))
    e = 2 + OVER
    parts = roof_face([(-e, -2), (0, -2), (0, 0), (-e, e)], h, (-1, 0), 111) + roof_face([(-e, e), (0, 0), (2, 0), (2, e)], h, (0, 1), 112)
    parts += roof_face([(0, -2), (2, -2), (0, 0)], h, (1, 0), 113) + roof_face([(2, -2), (2, 0), (0, 0)], h, (0, -1), 114)
    parts.append(cap((0, -2, 2.03), (0, 0.05, 2.03), 115)); parts.append(cap((-0.05, 0, 2.03), (2, 0, 2.03), 116))
    parts.append(cap((-e, e, -OVER + 0.03), (0, 0, 2.05), 117, w=0.13))
    parts.append(beam_between("lead", (0, 0, 2.0), (2, -2, 0.0), 0.3, 0.016, seed=118, chamfer=0.004, stations=2, wander=0, facet=0.002, chip=0.002))
    return parts


@piece("house_roof_eave", size=2048, ground_ao=False)
def roof_eave():
    """A 2 m lean-to strip: one slope dropping toward -Y, with rafter tails and a drip edge."""
    h = lambda x, y: y + 1.0
    parts = roof_face([(-1, -1 - OVER), (1, -1 - OVER), (1, 0), (-1, 0)], h, (0, -1), 121)
    off = 0.13 / math.sqrt(2)
    for k, x in enumerate((-0.667, 0.0, 0.667)):
        parts.append(beam_between(FRAME, (x, -1 - OVER + off, -OVER - off), (x, 0 + off - 0.03, 1.0 - off - 0.03), 0.1, 0.14, seed=122 + k, chamfer=0.012, stations=2, wander=0))
    parts.append(beam_between(FRAME, (-1, -1 - OVER + 0.03, -OVER - 0.04), (1, -1 - OVER + 0.03, -OVER - 0.04), 0.05, 0.1, up=(0, -1, 1), seed=126, chamfer=0.008, stations=2, wander=0))
    return parts


@piece("house_gable_end", size=2048)
def gable_end(seed=131):
    """The triangle of wall under a gable roof's end: 4 m wide, 2 m to the peak. Stands on the wall top."""
    parts = [tim((-2, 0.09), (2, 0.09), 0.18, seed)]
    for k, sx in enumerate((-1, 1)):
        parts.append(tim((sx * 1.95, 0.12), (sx * 0.02, 1.93), 0.16, seed + 1 + k))
        parts.append(tim((sx * 0.9, 0.18), (sx * 0.9, 1.0), 0.12, seed + 3 + k))
    parts.append(tim((0, 0.18), (0, 1.9), 0.14, seed + 5))
    pat = plaster(seed)
    parts.append(poly_panel("plaster", [(-1.9, -PL, 0.1), (1.9, -PL, 0.1), (0, -PL, 1.95)], (1, 0, 0), pat))
    parts.append(poly_panel("plaster", [(1.9, PL, 0.1), (-1.9, PL, 0.1), (0, PL, 1.95)], (-1, 0, 0), pat, uv0=(9, 0)))
    parts += pegs([(0, 0.09), (-0.9, 0.09), (0.9, 0.09)], seed)
    return parts


@piece("house_chimney", size=2048)
def chimney(seed=141):
    """Stone stack 0.7 m square under a 0.9 m cap stone on four stubs. Cold: no smoke, no glow."""
    parts = box("stone", (-0.35, -0.35, 0), (0.35, 0.35, 1.28), STONE(seed), faces="-x+x-y+y+z", res=0.008)
    for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        parts += box("stone", (sx * 0.34 - 0.09, sy * 0.34 - 0.09, 1.28), (sx * 0.34 + 0.09, sy * 0.34 + 0.09, 1.48), STONE(seed + 1 + k), faces="-x+x-y+y", res=0.008)
    parts += box("stone", (-0.45, -0.45, 1.48), (0.45, 0.45, 1.6), FLAGS(seed + 6), faces="-x+x-y+y+z-z", res=0.008)
    parts += box("soot", (-0.24, -0.24, 1.27), (0.24, 0.24, 1.29), FLAGS(seed + 7), faces="+z", res=0.01)
    return parts
