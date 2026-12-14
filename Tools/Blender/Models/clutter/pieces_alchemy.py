"""Sheet 5: alchemy gear, ingredients and workshop furniture. Glass has a faint grey-green tint and is painted opaque;
nothing glows, nothing is lit, nothing is labelled."""
from common import *


def A(**o):
    d = dict(size=512, cage=0.005, ray=0.02); d.update(o); return d


def F(**o):
    d = dict(size=1024, cage=0.008, ray=0.03, views=("34", "front", "scale")); d.update(o); return d


def legs3(mat, r_top, r_foot, z_top, seed, thick=0.009, n=3, a0=0.5):
    out = []
    for k in range(n):
        a = a0 + k * 2 * math.pi / n; c, s = math.cos(a), math.sin(a)
        out.append(wire(mat, [(r_foot * c, r_foot * s, 0.0), ((r_foot + r_top) / 2 * c * 1.03, (r_foot + r_top) / 2 * s * 1.03, z_top * 0.55), (r_top * c, r_top * s, z_top)], thick, segs=5, n_lo=3, n_hi=20, seed=seed + k, up=(-s, c, 0)))
    return out


# ---- gear ------------------------------------------------------------------------------------------------------------

@piece("alembic", **A())
def alembic(seed=10000):
    """Alembic, 0.40 tall: a glass body under a copper cap with a down-turned spout, on an iron trivet."""
    parts = legs3(DIRON, 0.085, 0.11, 0.07, seed) + [hoop(DIRON, 0.088, 0.06, 0.014, t=0.006, seed=seed + 4)]
    parts.append(solid("glass", [(0.0, 0.07), (0.06, 0.07), (0.1, 0.11), (0.11, 0.17), (0.09, 0.23), (0.07, 0.25), (0.0, 0.25)], segs=12, seed=seed + 5, rough=0.0008))
    parts.append(solid(COPPER, [(0.0, 0.24), (0.078, 0.24), (0.082, 0.25), (0.078, 0.262), (0.07, 0.3), (0.045, 0.345), (0.012, 0.365), (0.01, 0.38), (0.018, 0.39), (0.012, 0.4), (0.0, 0.402)], segs=12, seed=seed + 6, rough=0.001))
    parts.append(wire(COPPER, [(0.06, 0, 0.3), (0.12, 0, 0.3), (0.16, 0, 0.27), (0.185, 0, 0.22)], 0.014, segs=6, n_lo=5, n_hi=30, seed=seed + 7, taper=lambda t: 1 - 0.55 * t, up=(0, 1, 0)))
    return parts


@piece("flask_on_stand", **A())
def flask_on_stand(seed=10001):
    """Round-bottomed glass flask, 0.30 tall, held on an iron ring stand."""
    parts = [solid(DIRON, [(0.0, 0.0), (0.07, 0.0), (0.073, 0.008), (0.05, 0.02), (0.0, 0.022)], segs=10, seed=seed)]
    parts.append(solid("glass", [(0.0, 0.03), (0.04, 0.035), (0.075, 0.07), (0.08, 0.11), (0.06, 0.16), (0.026, 0.19), (0.022, 0.28), (0.03, 0.292), (0.03, 0.3), (0.02, 0.3), (0.0, 0.29)], segs=12, seed=seed + 1, rough=0.0006))
    parts.append(wire(DIRON, [(0.03, 0, 0.012), (0.125, 0, 0.012), (0.135, 0, 0.03), (0.135, 0, 0.2), (0.12, 0, 0.215), (0.03, 0, 0.215)], 0.006, segs=5, n_lo=8, n_hi=50, seed=seed + 2, up=(0, 1, 0)))
    parts.append(hoop(DIRON, 0.03, 0.21, 0.012, t=0.005, segs=8, seed=seed + 3))
    return parts


@piece("mortar_pestle", **A())
def mortar_pestle(seed=10002):
    """Stone mortar, 0.15 across, with its pestle resting in it."""
    parts = [vessel("stone", [(0.04, 0.0), (0.05, 0.006), (0.052, 0.02), (0.07, 0.06), (0.075, 0.09), (0.075, 0.098)], wall=0.014, floor=0.022, segs=12, seed=seed, rough=0.0015)]
    pe = solid("stone", [(0.0, 0.0), (0.016, 0.004), (0.02, 0.02), (0.012, 0.06), (0.01, 0.13), (0.013, 0.145), (0.0, 0.15)], segs=7, seed=seed + 1, rough=0.0008)
    parts.append(pe.rot(38, "Y").move(-0.012, 0, 0.03))
    return parts


@piece("balance_scale", **A())
def balance_scale(seed=10003):
    """Brass balance, 0.30 tall: a turned post, a beam and two hanging pans on wires."""
    parts = [solid(BRASS, [(0.0, 0.0), (0.06, 0.0), (0.063, 0.008), (0.04, 0.016), (0.035, 0.024), (0.015, 0.034), (0.008, 0.06), (0.011, 0.066), (0.007, 0.075), (0.007, 0.25), (0.011, 0.256), (0.006, 0.27), (0.009, 0.285), (0.0, 0.3)], segs=10, seed=seed, rough=0.0005)]
    parts.append(strap(BRASS, [(-0.15, 0, 0.245), (0, 0, 0.252), (0.15, 0, 0.245)], 0.008, 0.01, n_lo=3, up=(0, 1, 0), seed=seed + 1))
    for s in (-1, 1):
        x = s * 0.145
        parts.append(vessel(BRASS, [(0.02, 0.0), (0.045, 0.008), (0.055, 0.02)], wall=0.003, floor=0.003, segs=10, seed=seed + 3 + s, rough=0.0004).move(x, 0, 0.085))
        for k in range(3):
            a = k * 2 * math.pi / 3 + 0.5
            parts.append(wire(BRASS, [(x + 0.053 * math.cos(a), 0.053 * math.sin(a), 0.105), (x, 0, 0.243)], 0.0015, segs=3, n_lo=2, n_hi=6, seed=seed + 6 + k + s, up=(0, 1, 0) if abs(math.sin(a)) < 0.9 else (1, 0, 0)))
    return parts


@piece("tripod_pot", **A())
def tripod_pot(seed=10004):
    """Round clay pot, 0.25 tall overall, sitting in an iron tripod ring."""
    parts = legs3(DIRON, 0.07, 0.11, 0.13, seed) + [hoop(DIRON, 0.072, 0.118, 0.014, t=0.006, seed=seed + 4)]
    parts.append(vessel(CLAY, [(0.03, 0.085), (0.06, 0.1), (0.09, 0.15), (0.088, 0.2), (0.064, 0.232), (0.07, 0.244), (0.07, 0.25)], wall=0.008, segs=12, seed=seed + 5))
    return parts


@piece("funnel_glass", **A(size=256))
def funnel_glass(seed=10005):
    """Glass funnel, 0.12 across, standing on its rim, spout up."""
    return [solid("glass", [(0.0, 0.004), (0.056, 0.004), (0.06, 0.0), (0.062, 0.004), (0.012, 0.075), (0.008, 0.08), (0.006, 0.14), (0.0, 0.14)], segs=12, seed=seed, rough=0.0004)]


@piece("crucible_tongs", **A())
def crucible_tongs(seed=10006):
    """Clay crucible, 0.08 tall, with a pair of iron tongs lying across it."""
    parts = [vessel(CLAY, [(0.025, 0.0), (0.03, 0.004), (0.045, 0.06), (0.047, 0.08)], wall=0.007, floor=0.01, segs=10, seed=seed)]
    for s in (-1, 1):
        parts.append(wire(DIRON, [(-0.1, s * 0.012, 0.086), (0.0, -s * 0.004, 0.09), (0.1, s * 0.004, 0.05), (0.16, s * 0.02, 0.012), (0.175, s * 0.012, 0.006)], 0.0045, segs=4, n_lo=6, n_hi=40, seed=seed + 2 + s, up=(0, 0, 1)))
    return parts


@piece("brazier_iron", **A())
def brazier_iron(seed=10007):
    """Small iron brazier, 0.30 across, on three feet, with two lug handles and cold black coals. Unlit."""
    parts = [vessel(IRON, [(0.07, 0.05), (0.11, 0.065), (0.145, 0.12), (0.15, 0.17), (0.156, 0.18)], wall=0.01, floor=0.012, segs=14, seed=seed, rough=0.002)]
    parts += legs3(IRON, 0.085, 0.1, 0.07, seed + 1, thick=0.014)
    for s in (-1, 1):
        parts.append(strap(IRON, arc((s * 0.15, 0, 0.165), (s * 0.14, 0, 0.11), (s * 0.04, 0, 0), 9), 0.03, 0.01, n_lo=5, up=(0, 1, 0), seed=seed + 5 + s))
    r = rng(seed)
    for i in range(7):
        a = i * 2.4; rr = 0.03 + 0.012 * i
        parts.append(blob("ink", (0.05, 0.045, 0.035), seed + 10 + i, segs=6, lat=4, lumpy=0.03, tone=lambda P: 0.5 + 0.4 * fbm(P / 0.02, seed, 2)).move(rr * math.cos(a), rr * math.sin(a), 0.075 + r.uniform(0, 0.012)))
    return parts


@piece("retort_glass", **A())
def retort_glass(seed=10008):
    """Glass retort, 0.25 tall: a round bulb drawn up into a long bent neck."""
    def path(n):
        t = np.linspace(0, 1, n)
        return np.stack([0.13 * t ** 1.8, np.zeros(n), 0.085 + 0.2 * np.sin(t * math.pi * 0.62) ** 1.0 * (1 - 0.35 * t)], 1)
    sc = lambda t: (0.14 + 0.86 * (1 - smooth(t, 0.02, 0.4)))[:, None] * np.ones((1, 2))
    neck = sweep("glass", path(12), mk.circle_profile(0.05, 8), path(80), mk.circle_profile(0.05, 28), up=(0, 1, 0), caps=True, scale_lo=sc(np.linspace(0, 1, 12)), scale_hi=sc(np.linspace(0, 1, 80)), seed=seed)
    bulb = blob("glass", (0.17, 0.17, 0.17), seed + 1, lumpy=0.0)
    return [bulb, neck]


# ---- ingredients -----------------------------------------------------------------------------------------------------

def herb(L, r, seed, tips=0.0, mat="herbdry", n=10):
    """A tied bundle of dried herbs built along +Z: bare stems below the tie, flat ragged sprigs fanning out above."""
    rg = rng(seed)
    parts = [solid("stem", [(0.0, 0.0), (r * 0.16, 0.0), (r * 0.2, L * 0.3), (r * 0.1, L * 0.34), (0.0, L * 0.34)], segs=6, seed=seed, rough=r * 0.02),
             hoop("cord", r * 0.2, L * 0.22, L * 0.05, t=r * 0.07, segs=6, seed=seed + 3)]
    for k in range(n):
        a = k * 2 * math.pi / n + rg.uniform(-0.3, 0.3); tilt = rg.uniform(0.08, 0.3) if k else 0.0
        d = np.array([math.sin(tilt) * math.cos(a), math.sin(tilt) * math.sin(a), math.cos(tilt)])
        side = np.array([-math.sin(a + 0.6), math.cos(a + 0.6), 0.0])
        Lk = L * rg.uniform(0.74, 0.82); q = np.linspace(0, 1, 7)
        pts = np.array([0, 0, L * 0.2]) + d * (q[:, None] * Lk) + np.array([math.cos(a), math.sin(a), 0]) * (r * 0.25 * np.sin(q * math.pi * 0.5))[:, None]
        ph = rg.uniform(0, 6)
        sp = strap(mat, pts, r * 0.6, r * 0.1, n_lo=7, up=tuple(np.cross(d, side)), seed=seed + 5 + k, chamfer=r * 0.03,
                   sc=lambda u, ph=ph: np.stack([0.12 + 0.88 * np.sin(np.clip(u, 0, 1) * math.pi) ** 0.55 * (0.55 + 0.45 * np.sin(u * 40 + ph)) * smooth(u, 0.05, 0.3), np.ones(len(u))], 1))
        u = np.clip(((sp.hv - np.array([0, 0, L * 0.2])) @ d) / Lk, 0, 1)
        aa = np.tile([0.5, 0.0, 0.0], (len(sp.hv), 1)); aa[:, 0] = rg.uniform(0.25, 0.6) + 0.2 * np.sin(u * 34 + ph); aa[:, 1] = tips * smooth(u, 0.5, 0.85); sp.aux = aa
        parts.append(sp)
    return parts


@piece("herb_bundle", **A(cage=0.003, ray=0.012))
def herb_bundle(seed=10020):
    """Tied bundle of dried green herbs, 0.25 long, lying on its side."""
    return lay(herb(0.25, 0.06, seed), 0.25, 0.045)


@piece("herbs_hanging", **A(cage=0.003, ray=0.012))
def herbs_hanging(seed=10021):
    """Bundle of dried flowering herbs hung head-down by a cord loop, 0.28 long. Pivot at the top of the loop."""
    parts = [p.rot(180, "X").move(0, 0, -0.03) for p in herb(0.25, 0.065, seed, tips=0.9)]
    parts.append(wire("cord", [(0, 0, -0.035), (0.006, 0, -0.015), (0, 0, 0.0)], 0.003, segs=3, n_lo=3, n_hi=8, seed=seed + 9, up=(0, 1, 0)))
    return parts


def heaped(mat, r, h, z, seed, second=0.0):
    p = solid(mat, [(0.0, 0.0), (r, 0.0), (r * 0.8, h * 0.5), (r * 0.35, h * 0.92), (0.0, h)], segs=10, seed=seed, rough=r * 0.03)
    a = np.tile([0.5, second, 0.0], (len(p.hv), 1)); a[:, 0] = 0.35 + 0.4 * p.hv[:, 2] / h; p.aux = a
    return p.move(0, 0, z)


@piece("jar_powder", **A())
def jar_powder(seed=10022):
    """Round clay jar, 0.16 tall, heaped with pale powder."""
    return [vessel(CLAY, [(0.04, 0.0), (0.05, 0.006), (0.08, 0.05), (0.082, 0.09), (0.06, 0.13), (0.064, 0.14), (0.064, 0.146)], wall=0.008, floor=0.1, segs=12, seed=seed), heaped("powder", 0.054, 0.035, 0.125, seed + 1, second=0.9)]


@piece("mushroom_box", **A())
def mushroom_box(seed=10023):
    """Shallow wooden tray, 0.26 x 0.2, of dried mushrooms."""
    w, d, h, t = 0.26, 0.2, 0.07, 0.012
    parts = [bx(OAK, w, d, t, seed=seed)]
    for s in (-1, 1):
        parts.append(bx(OAK, w, t, h, seed=seed + 2 + s).move(0, s * (d - t) / 2, 0))
        parts.append(bx(OAK, t, d - 2 * t + 0.002, h, seed=seed + 5 + s).move(s * (w - t) / 2, 0, 0))
    r = rng(seed)
    for i in range(11):
        x, y = r.uniform(-0.09, 0.09), r.uniform(-0.06, 0.06)
        m = solid("mushroom", [(0.0, 0.0), (0.008, 0.0), (0.007, 0.012), (0.026, 0.016), (0.022, 0.026), (0.0, 0.03)], segs=6, seed=seed + 10 + i, rough=0.0008)
        m.rot(r.uniform(-60, 60), "X"); m.rot(r.uniform(0, 360), "Z")
        parts.append(m.move(x, y, 0.035 + r.uniform(0, 0.015)))
    parts.append(bx("mushroom", w - 2 * t, d - 2 * t, 0.03, ch=0.002, seed=seed + 40).move(0, 0, t - 0.002))
    return parts


@piece("jar_herbs_glass", **A())
def jar_herbs_glass(seed=10024):
    """Corked glass jar, 0.16 tall, two-thirds full of dried leaves."""
    from pieces_coins import bottle
    return bottle("jarherb", [(0.04, 0.0), (0.05, 0.006), (0.052, 0.11), (0.04, 0.132), (0.036, 0.145), (0.043, 0.152), (0.043, 0.16)], seed, level=0.68, segs=12)


@piece("sack_seeds", **A(cage=0.012, ray=0.04))
def sack_seeds(seed=10025):
    """Small open sack, 0.22 across, its rim rolled down, full of round seeds."""
    body = vessel("burlap", [(0.07, 0.0), (0.1, 0.012), (0.11, 0.07), (0.095, 0.13), (0.1, 0.15), (0.092, 0.16)], wall=0.012, floor=0.11, segs=12, seed=seed, rough=0.004)
    return [body, heaped("seed", 0.082, 0.03, 0.125, seed + 1)]


@piece("bowl_powder", **A())
def bowl_powder(seed=10026):
    """Stone bowl, 0.16 across, heaped with orange powder."""
    return [vessel("stone", [(0.035, 0.0), (0.045, 0.005), (0.07, 0.035), (0.08, 0.06), (0.08, 0.066)], wall=0.008, floor=0.03, segs=12, seed=seed), heaped("powder", 0.062, 0.04, 0.03, seed + 1)]


@piece("roots_on_cloth", **A())
def roots_on_cloth(seed=10027):
    """Three knobbly roots, 0.2 long, on a square of rag."""
    parts = [slab("rag", 0.26, 0.24, 0.003, seed=seed)]
    for i, (x, a) in enumerate(((-0.05, 12), (0.0, -8), (0.055, 20))):
        t = math.radians(a)
        pts = [(x - 0.09 * math.sin(t) * k, -0.09 * math.cos(t) * k, 0.017) for k in (-1, -0.3, 0.4, 1)]
        parts.append(wire("mushroom", pts, 0.016, segs=5, n_lo=5, n_hi=40, seed=seed + 1 + i, taper=lambda q: 0.15 + 0.85 * np.sin(np.clip(0.12 + 0.75 * q, 0, 1) * math.pi) ** 0.7 * (1 + 0.15 * np.sin(q * 25)), up=(0, 0, 1)))
    return parts


@piece("dish_bone_feather", **A())
def dish_bone_feather(seed=10028):
    """Dark wooden dish, 0.24 across, holding a clean dry bone and a russet feather."""
    parts = [vessel(DARKW, [(0.08, 0.0), (0.095, 0.006), (0.115, 0.02), (0.12, 0.026)], wall=0.007, floor=0.008, segs=14, seed=seed)]
    parts.append(wire("bonew", [(-0.075, 0.03, 0.022), (-0.02, 0.02, 0.02), (0.04, 0.012, 0.022)], 0.008, segs=5, n_lo=5, n_hi=30, seed=seed + 1, taper=lambda q: 1 + 0.9 * (smooth(q, 0.8, 1.0) + 1 - smooth(q, 0.0, 0.2)), up=(0, 0, 1)))
    parts.append(strap("carrot", [(-0.03, -0.06, 0.014), (0.02, -0.035, 0.016), (0.085, -0.02, 0.03)], 0.03, 0.002, n_lo=5, up=(0, 0, 1), sc=lambda u: np.stack([0.08 + 0.92 * np.sin(np.clip(u, 0, 1) * math.pi) ** 0.6 * smooth(u, 0.12, 0.3), np.ones(len(u))], 1), seed=seed + 2, chamfer=0.0006))
    return parts


# ---- furniture -------------------------------------------------------------------------------------------------------

def P_(mat, sx, sy, sz, seed):
    return obox(mat, sx, sy, sz, chamfer=0.006, seed=seed, chip=0.0012, facet=0.001)


@piece("work_table", **F())
def work_table(seed=10040):
    """Workshop table, 1.2 x 0.6 x 0.85, with a low shelf."""
    parts = [P_(OAK, 1.2, 0.6, 0.05, seed).move(0, 0, 0.8), P_(OAK, 1.04, 0.46, 0.03, seed + 1).move(0, 0, 0.2)]
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        parts.append(P_(OAK, 0.075, 0.075, 0.8, seed + 2 + i).move(sx * 0.53, sy * 0.24, 0))
    for s in (-1, 1):
        parts.append(P_(OAK, 0.99, 0.03, 0.09, seed + 7 + s).move(0, s * 0.24, 0.71))
        parts.append(P_(OAK, 0.03, 0.41, 0.09, seed + 10 + s).move(s * 0.53, 0, 0.71))
    return parts


@piece("shelf_unit", **F())
def shelf_unit(seed=10041):
    """Open shelf unit, 0.9 x 0.3 x 1.6, four shelves, empty."""
    parts = []
    for s in (-1, 1):
        parts.append(P_(OAK, 0.04, 0.3, 1.6, seed + 1 + s).move(s * 0.43, 0, 0))
    for i, z in enumerate((0.1, 0.55, 1.0, 1.42)):
        parts.append(P_(OAK, 0.83, 0.29, 0.035, seed + 4 + i).move(0, 0, z))
    parts.append(P_(DARKW, 0.84, 0.015, 1.4, seed + 9).move(0, 0.14, 0.08))
    return parts


@piece("stool", **F(size=512))
def stool(seed=10042):
    """Round four-legged stool, 0.45 tall, with stretchers."""
    parts = [solid(OAK, [(0.0, 0.41), (0.16, 0.41), (0.17, 0.42), (0.17, 0.44), (0.16, 0.45), (0.0, 0.45)], segs=12, seed=seed, rough=0.001)]
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2; c, s = math.cos(a), math.sin(a)
        parts.append(wire(OAK, [(0.17 * c, 0.17 * s, 0.0), (0.11 * c, 0.11 * s, 0.415)], 0.021, segs=6, n_lo=2, n_hi=20, seed=seed + 1 + k, up=(-s, c, 0)))
        a2 = a + math.pi / 2
        parts.append(wire(OAK, [(0.148 * c, 0.148 * s, 0.15), (0.148 * math.cos(a2), 0.148 * math.sin(a2), 0.15)], 0.012, segs=5, n_lo=2, n_hi=12, seed=seed + 6 + k, up=(0, 0, 1)))
    return parts


@piece("basin_stone", **F(size=512))
def basin_stone(seed=10043):
    """Stone basin, 0.5 across at the rim (0.35 inside), on three block feet, empty."""
    parts = [vessel("stone", [(0.1, 0.1), (0.17, 0.12), (0.235, 0.22), (0.25, 0.3), (0.25, 0.32)], wall=0.03, floor=0.05, segs=14, seed=seed, rough=0.003)]
    for k in range(3):
        a = 0.5 + k * 2 * math.pi / 3
        parts.append(P_("stone", 0.09, 0.09, 0.14, seed + 1 + k).rot(math.degrees(a), "Z").move(0.15 * math.cos(a), 0.15 * math.sin(a), 0))
    return parts


@piece("writing_desk", **F())
def writing_desk(seed=10044):
    """Slant-top desk, 0.9 x 0.5 x 0.8 at the front (1.05 at the back), with a drawer front and an open shelf."""
    parts = []
    for s in (-1, 1):
        parts.append(P_(OAK, 0.04, 0.5, 1.0, seed + 1 + s).move(s * 0.43, 0, 0))
    parts.append(P_(OAK, 0.82, 0.48, 0.03, seed + 4).move(0, 0, 0.12))
    parts.append(P_(OAK, 0.82, 0.48, 0.03, seed + 5).move(0, 0, 0.62))
    parts.append(P_(OAK, 0.82, 0.03, 0.13, seed + 6).move(0, -0.235, 0.65))
    parts.append(P_(DARKW, 0.84, 0.02, 0.9, seed + 7).move(0, 0.24, 0.1))
    lid = P_(OAK, 0.9, 0.56, 0.03, seed + 8)
    parts.append(lid.rot(25, "X").move(0, 0.0, 0.885))
    parts.append(solid(DIRON, [(0.0, 0.0), (0.014, 0.0), (0.016, 0.012), (0.0, 0.018)], segs=7, seed=seed + 9).rot(90, "X").move(0, -0.25, 0.715))
    return parts


@piece("drying_rack", **F(cage=0.003, ray=0.012))
def drying_rack(seed=10045):
    """Hanging drying rack, 0.6 x 0.5: two rails and two stiles lashed with cord, five herb bundles hung from the
    top rail. Pivot at the top of the hanging cords."""
    parts = []
    for i, z in enumerate((-0.2, -0.62)):
        parts.append(wire(DARKW, [(-0.33, 0, z), (0.33, 0, z)], 0.016, segs=6, n_lo=2, n_hi=30, seed=seed + i, up=(0, 0, 1)))
    for i, x in enumerate((-0.28, 0.28)):
        parts.append(wire(DARKW, [(x, 0.012, -0.16), (x, 0.012, -0.68)], 0.014, segs=6, n_lo=2, n_hi=30, seed=seed + 3 + i, up=(0, 1, 0)))
        parts.append(wire("cord", [(x, 0, -0.2), (x * 0.5, 0, -0.08), (0, 0, 0)], 0.005, segs=4, n_lo=3, n_hi=20, seed=seed + 6 + i, up=(0, 1, 0)))
    for i in range(5):
        x = -0.2 + 0.1 * i
        for p in herb(0.3 + 0.03 * (i % 2), 0.05, seed + 10 + 7 * i, tips=0.9 if i == 4 else 0.0, n=5):
            parts.append(p.rot(180, "X").move(x, -0.02, -0.215))
    return parts
