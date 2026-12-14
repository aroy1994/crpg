"""Sheet A: bridges. They run along X; z = 0 is the walking surface at the ends. Banks and water are not modelled."""
from common import *


@piece("bridge_foot_deck")
def foot_deck(seed=1):
    """2.0 m of footbridge: a 1.2 m plank deck on two stringers."""
    parts = planking(-1.0, 1.0, 0.6, seed, nails=(-0.45, 0.45))
    for k, y in enumerate((-0.45, 0.45)):
        parts.append(beam_between(WET, (-1.0, y, -0.17), (1.0, y, -0.17), 0.14, 0.22, seed=seed + 50 + k, chamfer=0.018, stations=3, wander=0.003))
    return parts


@piece("bridge_foot_rail", size=1024)
def foot_rail(seed=11):
    """2.0 m of handrail for the -Y side of a footbridge deck: 1.0 m high, two posts, a knee brace. Turn it 180 for +Y."""
    y = -0.67
    parts = rail_run(-1.0, 1.0, y, (-0.94, 0.94), seed)
    parts.append(beam_between(WET, (-0.86, y, 0.08), (-0.45, y, 0.47), 0.05, 0.08, up=(0, 1, 0), seed=seed + 30, **TB))
    for x in (-0.94, 0.94):
        for z in (0.94, 0.5, -0.17):
            parts.append(nail((x, y - 0.061, z), (0, -1, 0), seed + int(z * 10)))
    return parts


@piece("bridge_foot_pier")
def foot_pier(seed=21):
    """Stone pier under a joint between footbridge sections: 0.6 m along the bridge, 1.5 m across, top at -0.28 m."""
    parts = box("stone", (-0.3, -0.75, -1.3), (0.3, 0.75, -0.28), RUBBLE(seed), faces="-x+x-y+y", res=0.008)
    parts += box("dressed", (-0.34, -0.79, -0.4), (0.34, 0.79, -0.28), COPING(seed + 1), faces="-x+x-y+y+z-z", res=0.008)
    return parts


@piece("bridge_foot_abutment")
def foot_abutment(seed=31):
    """Bank end for a footbridge. The span ends at x = 0; the abutment runs 1.2 m back into the bank (+X).
    The stringers sit on its ledge; its cobbled top is level with the deck."""
    parts = box("stone", (-0.3, -0.9, -1.3), (1.2, 0.9, -0.28), RUBBLE(seed), faces="-x+x-y+y+z", res=0.008)
    parts += box("stone", (0.0, -0.9, -0.28), (1.2, 0.9, 0.0), RUBBLE(seed + 1), faces="-x+x-y+y", res=0.008)
    parts += box("stone", (0.0, -0.9, -0.01), (1.2, 0.9, 0.0), COBBLE(seed + 2), faces="+z", res=0.006)
    for k, s in enumerate((-1, 1)):
        a, b = (-1.15, -0.9) if s < 0 else (0.9, 1.15)
        parts += box("stone", (0.15, a, -1.3), (1.2, b, 0.3), RUBBLE(seed + 3 + k), faces="-x+x-y+y", res=0.008)
        parts += box("dressed", (0.12, a - 0.03, 0.3), (1.2, b + 0.03, 0.4), COPING(seed + 5 + k), faces="-x+x-y+y+z-z", res=0.008)
    return parts


@piece("bridge_log")
def log_bridge(seed=41):
    """4 m log bridge: three logs, a rough plank deck 1.2 m wide and a pole rail on the -Y side."""
    parts = []
    r = rng(seed)
    for k, y in enumerate((-0.4, 0.0, 0.4)):
        parts.append(rod_between(WET, (-2.15 + r.uniform(-0.08, 0.08), y, -0.24), (2.15 + r.uniform(-0.08, 0.08), y + r.uniform(-0.03, 0.03), -0.24), 0.17, segs=8, rough=0.008, seed=seed + k))
    parts += planking(-2.0, 2.0, 0.6, seed + 10, pw=0.19, t=0.07, nails=(-0.4, 0.4))
    y = -0.6
    for k, x in enumerate((-1.8, 0.0, 1.8)):
        parts.append(rod_between(WET, (x, y - 0.05, -0.3), (x + r.uniform(-0.02, 0.02), y - 0.05, 0.95), 0.045, segs=6, rough=0.004, seed=seed + 60 + k))
    parts.append(rod_between(DECK, (-2.05, y - 0.05, 0.86), (2.05, y - 0.05, 0.9), 0.04, segs=6, rough=0.004, seed=seed + 70))
    return parts


@piece("bridge_trestle")
def trestle(seed=51):
    """4 m of cart bridge, deck 2.5 m wide, on two timber bents with stone pads 2.4 m below the deck; rails both sides."""
    parts = planking(-2.0, 2.0, 1.25, seed, pw=0.2, t=0.07, nails=(-0.9, 0.0, 0.9))
    for k, y in enumerate((-0.9, 0.0, 0.9)):
        parts.append(beam_between(WET, (-2.0, y, -0.19), (2.0, y, -0.19), 0.16, 0.24, seed=seed + 40 + k, chamfer=0.018, stations=3, wander=0.003))
    k = 0
    for x in (-1.2, 1.2):
        parts.append(beam_between(WET, (x, -1.3, -0.42), (x, 1.3, -0.42), 0.2, 0.22, seed=seed + 50 + k, chamfer=0.018, stations=3, wander=0.003)); k += 1
        for s in (-1, 1):
            parts.append(beam_between(WET, (x, s * 0.85, -0.5), (x, s * 1.2, -2.4), 0.18, 0.18, up=(1, 0, 0), seed=seed + 50 + k, chamfer=0.018, stations=3, wander=0.003)); k += 1
            parts.append(beam_between(DECK, (x + 0.1, s * 0.82, -0.75), (x + 0.1, -s * 1.1, -2.15), 0.05, 0.14, up=(1, 0, 0), seed=seed + 50 + k, **TB)); k += 1
            parts += box("stone", (x - 0.4, s * 1.2 - 0.4, -2.75), (x + 0.4, s * 1.2 + 0.4, -2.4), RUBBLE(seed + 70 + k), faces="-x+x-y+y+z", res=0.008)
        parts.append(beam_between(WET, (x, -1.15, -2.3), (x, 1.15, -2.3), 0.14, 0.14, seed=seed + 50 + k, **TB)); k += 1
    for s in (-1, 1):
        parts += rail_run(-2.0, 2.0, s * 1.3, (-1.9, 0.0, 1.9), seed + 100 + (s > 0) * 30, base=-0.3)
    return parts


# ----------------------------------------------------------------------------------------------------------------------
# Stone arch bridge
# ----------------------------------------------------------------------------------------------------------------------
SPAN, RISE, SPRING, BASE, HW, PAR = 4.0, 1.4, -1.3, -1.9, 1.5, 0.3
R0 = ((SPAN / 2) ** 2 + RISE ** 2) / (2 * RISE)
CZ = SPRING + RISE - R0
A0 = math.asin(SPAN / 2 / R0)
deck_z = lambda x: 0.5 * math.cos(math.pi * x / 6.0) ** 2
top_z = lambda x: deck_z(x) + 0.8


def arch_pts(off=0.0, n=13):
    return [((R0 + off) * math.sin(a), CZ + (R0 + off) * math.cos(a)) for a in np.linspace(-A0, A0, n)]


def both(mat, polys, pat, y, seed=0, res=0.01):
    """Each (x, z) polygon on the -Y face at -y and, mirrored, on the +Y face at +y."""
    parts = []
    for poly in polys:
        x0 = min(p[0] for p in poly); z0 = min(p[1] for p in poly)
        parts.append(poly_panel(mat, [(x, -y, z) for x, z in poly], (1, 0, 0), pat, res=res, uv0=(x0 + 10 + seed, z0)))
        parts.append(poly_panel(mat, [(-x, y, z) for x, z in poly], (-1, 0, 0), pat, res=res, uv0=(x0 + 30 + seed, z0)))
    return parts


@piece("bridge_stone_arch")
def stone_arch(seed=61):
    """Humpbacked stone bridge about 6 m long with one 4 m arch; deck 2.4 m between 0.8 m parapets, 3.0 m overall.
    z = 0 is the road at each end; the crown is 0.5 m higher. The masonry goes 1.9 m below the road."""
    arc = arch_pts()
    xs = np.linspace(-3, 3, 13)
    polys = [[(-3, BASE), (-2, BASE), (-2, top_z(-2)), (-3, top_z(-3))], [(2, BASE), (3, BASE), (3, top_z(3)), (2, top_z(2))]]
    for a, b in zip(arc[:-1], arc[1:]):
        polys.append([a, b, (b[0], top_z(b[0])), (a[0], top_z(a[0]))])
    parts = both("stone", polys, RUBBLE(seed), HW, seed)
    # the arch ring, one curved block right through
    path = np.array([(x, 0.0, z) for x, z in arch_pts(0.16, 25)])
    pl = mk.rect_profile(0.32, 2 * HW + 0.08, 0.015)
    ph = mk.round_profile(mk.rect_profile(0.32, 2 * HW + 0.08, 0.015), 0.015)
    parts.append(mk.sweep("dressed", path, pl, mk.resample(path, 0.012), ph, up=(0, 1, 0), disp=stone_disp(seed, 0.28), seed=seed))
    # abutment faces under the arch
    for k, s in enumerate((-1, 1)):
        x = s * 2.0
        q = [(x, -HW, BASE), (x, HW, BASE), (x, HW, SPRING), (x, -HW, SPRING)]
        parts.append(poly_panel("stone", q if s < 0 else q[::-1], (0, 1, 0), RUBBLE(seed + 3 + k), res=0.01))
    # road, parapet inner faces and copings
    yi = HW - PAR
    for k, (xa, xb) in enumerate(zip(xs[:-1], xs[1:])):
        za, zb = deck_z(xa), deck_z(xb)
        parts.append(poly_panel("stone", [(xa, -yi, za), (xb, -yi, zb), (xb, yi, zb), (xa, yi, za)], (1, 0, 0), COBBLE(seed + 5), res=0.006, uv0=(xa + 3, 0)))
        ta, tb = za + 0.8, zb + 0.8
        for s in (-1, 1):
            inner = [(xb, s * yi, zb), (xa, s * yi, za), (xa, s * yi, ta), (xb, s * yi, tb)]
            parts.append(poly_panel("stone", inner if s < 0 else inner[::-1], (1, 0, 0), RUBBLE(seed + 6), uv0=(xa + 3, 0)))
            y0, y1 = (-HW - 0.04, -yi + 0.04) if s < 0 else (yi - 0.04, HW + 0.04)
            parts.append(poly_panel("dressed", [(xa, y0, ta + 0.06), (xb, y0, tb + 0.06), (xb, y1, tb + 0.06), (xa, y1, ta + 0.06)], (1, 0, 0), COPING(seed + 7), res=0.008, uv0=(xa + 3, 0)))
            ye = y0 if s < 0 else y1
            edge = [(xa, ye, ta - 0.02), (xb, ye, tb - 0.02), (xb, ye, tb + 0.06), (xa, ye, ta + 0.06)]
            parts.append(poly_panel("dressed", edge if s < 0 else edge[::-1], (1, 0, 0), COPING(seed + 8), res=0.008, uv0=(xa + 3, 0)))
            yj = y1 if s < 0 else y0
            edge = [(xb, yj, tb - 0.02), (xa, yj, ta - 0.02), (xa, yj, ta + 0.06), (xb, yj, tb + 0.06)]
            parts.append(poly_panel("dressed", edge if s < 0 else edge[::-1], (1, 0, 0), COPING(seed + 9), res=0.008, uv0=(xa + 3, 0)))
    # the ends of the bridge body and parapets
    for k, s in enumerate((-1, 1)):
        x = s * 3.0
        for (ya, yb, zt) in ((-HW, -yi, 0.86), (yi, HW, 0.86)):
            q = [(x, ya, BASE), (x, yb, BASE), (x, yb, zt), (x, ya, zt)]
            parts.append(poly_panel("stone", q[::-1] if s < 0 else q, (0, 1, 0), RUBBLE(seed + 12 + k), res=0.01))
        q = [(x, -yi, BASE), (x, yi, BASE), (x, yi, 0.0), (x, -yi, 0.0)]
        parts.append(poly_panel("stone", q[::-1] if s < 0 else q, (0, 1, 0), RUBBLE(seed + 14 + k), res=0.01))
    return parts


@piece("bridge_stone_ramp")
def stone_ramp(seed=71):
    """Approach for the stone bridge: 2 m of cobbled road, 2.4 m wide, between low wing walls that step down.
    The bridge end is at x = 0; the road runs out toward +X at z = 0."""
    yi = HW - PAR
    parts = box("stone", (0, -yi, -0.4), (2.0, yi, 0.0), COBBLE(seed), faces="+z+x", res=0.006)
    for k, s in enumerate((-1, 1)):
        a, b = (-HW, -yi) if s < 0 else (yi, HW)
        for j, (x0, x1, h) in enumerate(((0.0, 1.0, 0.6), (1.0, 2.0, 0.35))):
            parts += box("stone", (x0, a, -0.6), (x1, b, h), RUBBLE(seed + 1 + 2 * k + j), faces="-x+x-y+y", res=0.008)
            parts += box("dressed", (x0 - 0.02, a - 0.04, h), (x1 + 0.02, b + 0.04, h + 0.07), COPING(seed + 6 + 2 * k + j), faces="-x+x-y+y+z-z", res=0.008)
    return parts
