"""Sheet 4: coins, purses, potion bottles, bottles, jars and jugs. Coins are plain discs with a raised rim and no
marks. Glass is painted and opaque; potion liquids are plain warm colours and never glow."""
from common import *


def C(**o):
    d = dict(size=256, cage=0.002, ray=0.01); d.update(o); return d


COINS = {"gold": "jgold", "silver": "coin_silver", "copper": "coin_copper"}


def coin(kind, seed=0, segs=8):
    r, t = 0.0125, 0.002
    return solid(COINS[kind], [(0.0, 0.0), (r * 0.94, 0.0), (r, t * 0.25), (r, t * 0.75), (r * 0.94, t), (r * 0.8, t * 0.82), (0.0, t * 0.82)], segs=segs, seed=seed, rough=0.00005)


def _reg_coin(kind, k):
    @piece("coin_" + kind, **C(size=128, cage=0.0006, ray=0.003, views=("34", "top")))
    def _f(seed=9900 + k):
        return [coin(kind, seed, segs=10)]
    _f.__doc__ = "One plain %s coin, 25 mm across and 2 mm thick." % kind


for _k, _kind in enumerate(COINS):
    _reg_coin(_kind, _k)


def scatter(kinds, n, R, seed, layers=3, segs=7):
    """Coins heaped loosely: each layer smaller and higher, every coin tipped a little so none are coplanar."""
    r = rng(seed); parts = []
    for i in range(n):
        lay_ = int(i * layers / n)
        rad = R * (1 - 0.3 * lay_) * math.sqrt(r.uniform(0.02, 1.0)); a = r.uniform(0, 2 * math.pi)
        c = coin(kinds[int(r.integers(len(kinds)))], seed + i, segs=segs)
        c.rot(r.uniform(-11, 11) * (1 + lay_), "X"); c.rot(r.uniform(-11, 11) * (1 + lay_), "Y")
        parts.append(c.move(rad * math.cos(a), rad * math.sin(a), 0.0012 + lay_ * 0.0034 + r.uniform(0, 0.0012)))
    return parts


@piece("coin_stack_gold", **C(cage=0.0008, ray=0.004))
def coin_stack_gold(seed=9910):
    """Stack of five gold coins, 10 mm tall, a little uneven."""
    r = rng(seed)
    return [coin("gold", seed + i, segs=10).move(r.uniform(-0.0012, 0.0012), r.uniform(-0.0012, 0.0012), i * 0.002) for i in range(5)]


@piece("coin_pile_mixed", **C(size=512, cage=0.0008, ray=0.004))
def coin_pile_mixed(seed=9911):
    """Loose pile of gold, silver and copper coins, 0.15 across."""
    return scatter(["gold", "silver", "copper", "copper", "silver"], 26, 0.05, seed)


@piece("coin_heap_copper", **C(size=512, cage=0.0008, ray=0.004))
def coin_heap_copper(seed=9912):
    """Heap of copper coins, 0.15 across."""
    return scatter(["copper"], 28, 0.05, seed, layers=4)


@piece("pouch_cloth", **C(size=512, cage=0.008, ray=0.03))
def pouch_cloth(seed=9913):
    """Small cloth pouch drawn shut with a cord, 0.12 tall."""
    def disp(a, l, P):
        th = np.arctan2(P[:, 1], P[:, 0])
        return 0.003 * fbm(P / 0.03 + seed, seed, 3) + 0.002 * np.sin(th * 9) * smooth(P[:, 2], 0.07, 0.09)
    body = solid("cloth", [(0.0, 0.0), (0.04, 0.0), (0.056, 0.01), (0.058, 0.04), (0.04, 0.075), (0.015, 0.09), (0.016, 0.098), (0.03, 0.118), (0.02, 0.12), (0.0, 0.112)], segs=10, seed=seed, rough=0.001, disp=disp)
    return [body, hoop("cord", 0.016, 0.089, 0.006, t=0.003, segs=7, seed=seed + 1)]


@piece("purse_open", **C(size=512, cage=0.003, ray=0.012))
def purse_open(seed=9914):
    """Open leather purse, 0.15 across, with coins showing inside."""
    parts = [vessel("leather", [(0.045, 0.0), (0.068, 0.012), (0.075, 0.04), (0.062, 0.065), (0.058, 0.08)], wall=0.006, floor=0.04, segs=12, seed=seed, rough=0.002)]
    return parts + [c.move(0, 0, 0.04) for c in scatter(["gold", "copper", "gold", "silver"], 9, 0.04, seed + 2, layers=2, segs=6)]


@piece("coin_box", **C(size=512, cage=0.003, ray=0.012))
def coin_box(seed=9915):
    """Small dark wooden coin box, 0.20 x 0.12 x 0.10, with a plain iron lock plate."""
    parts = [bx(DARKW, 0.2, 0.12, 0.065, seed=seed), bx(DARKW, 0.204, 0.124, 0.034, seed=seed + 1).move(0, 0, 0.066)]
    parts.append(bx(DIRON, 0.028, 0.006, 0.036, seed=seed + 2).move(0, -0.063, 0.045))
    return parts


# ---- potions ---------------------------------------------------------------------------------------------------------

SHAPES = {
    "round": [(0.018, 0.0), (0.032, 0.006), (0.04, 0.03), (0.034, 0.055), (0.014, 0.07), (0.011, 0.088), (0.016, 0.094), (0.016, 0.1)],
    "tall": [(0.014, 0.0), (0.017, 0.004), (0.017, 0.075), (0.009, 0.088), (0.009, 0.102), (0.013, 0.106), (0.013, 0.11)],
    "stout": [(0.028, 0.0), (0.034, 0.005), (0.034, 0.075), (0.02, 0.092), (0.018, 0.108), (0.024, 0.113), (0.024, 0.12)],
    "pear": [(0.012, 0.0), (0.02, 0.005), (0.023, 0.022), (0.012, 0.048), (0.007, 0.062), (0.007, 0.074), (0.01, 0.077), (0.01, 0.08)],
    "cone": [(0.03, 0.0), (0.037, 0.005), (0.035, 0.02), (0.014, 0.075), (0.011, 0.092), (0.016, 0.097), (0.016, 0.102)],
}


def bottle(mat, shape, seed, level=None, cork=True, scale=1.0, segs=12):
    """A stoppered bottle. 'level' (0..1 of its height) paints everything below it in the material's second colour."""
    prof = [(r * scale, z * scale) for r, z in SHAPES[shape]] if isinstance(shape, str) else shape
    h = prof[-1][1]; rn = prof[-1][0]
    p = solid(mat, [(0.0, 0.0)] + prof + [(rn * 0.72, h), (rn * 0.72, h - rn * 0.4), (0.0, h - rn * 0.4)], segs=segs, seed=seed, rough=rn * 0.01)
    a = np.tile([0.55, 0.0, 0.0], (len(p.hv), 1))
    if level is not None:
        a[:, 1] = 1 - smooth(p.hv[:, 2], h * level - h * 0.01, h * level + h * 0.01)
        a[:, 0] = 0.55 - 0.12 * a[:, 1] * (p.hv[:, 2] / (h * level))
    p.aux = a
    parts = [p]
    if cork:
        parts.append(solid("cork", [(0.0, 0.0), (rn * 0.7, 0.0), (rn * 0.82, rn * 1.2), (rn * 0.74, rn * 1.35), (0.0, rn * 1.35)], segs=7, seed=seed + 1, rough=rn * 0.03).move(0, 0, h - rn * 0.5))
    return parts


def _reg_potion(name, shape, colour, level, scale, k, doc):
    @piece(name, **C(cage=0.004, ray=0.015))
    def _f(seed=9930 + k):
        return bottle("potion_" + colour if colour else "glass", shape, seed, level=level, scale=scale)
    _f.__doc__ = doc


for _k, (_n, _s, _c, _l, _sc, _d) in enumerate((
        ("potion_round_red", "round", "red", 0.38, 1.0, "Round flask, 0.10 tall, a third full of red liquid, corked."),
        ("potion_tall_amber", "tall", "amber", 0.6, 1.0, "Tall vial, 0.11, amber liquid, corked."),
        ("potion_stout_green", "stout", "green", 0.5, 1.0, "Stout bottle, 0.12, green liquid, corked."),
        ("potion_round_amber", "round", "amber", 0.32, 1.0, "Round flask, 0.10, amber liquid, corked."),
        ("potion_pear_yellow", "pear", "yellow", 0.3, 1.0, "Small pear-shaped vial, 0.08, pale yellow liquid, corked."),
        ("potion_stout_dark", "stout", "dark", 0.6, 1.0, "Stout bottle, 0.12, dark brown liquid, corked."),
        ("potion_cone_yellow", "cone", "yellow", 0.4, 1.0, "Conical flask, 0.10, yellow liquid, corked."),
        ("potion_vial_empty", "tall", None, None, 0.75, "Small empty vial, 0.08, corked."),
        ("potion_round_red_large", "round", "red", 0.45, 1.2, "Large round flask, 0.12, red liquid, corked."))):
    _reg_potion(_n, _s, _c, _l, _sc, _k, _d)


# ---- bottles, jars, jugs ---------------------------------------------------------------------------------------------

WINE = [(0.03, 0.0), (0.037, 0.006), (0.037, 0.16), (0.03, 0.19), (0.014, 0.225), (0.013, 0.285), (0.017, 0.29), (0.017, 0.3)]


@piece("bottle_wine_green", **C(size=512, cage=0.005, ray=0.02))
def bottle_wine_green(seed=9950):
    """Dark green wine bottle, 0.30 tall, no label, no stopper."""
    return bottle("glass_green", WINE, seed, cork=False)


@piece("bottle_clear", **C(size=512, cage=0.005, ray=0.02))
def bottle_clear(seed=9951):
    """Clear glass bottle, 0.28 tall, corked, no label."""
    return bottle("glass", [(r * 1.05, z * 0.93) for r, z in WINE], seed)


@piece("jug_stoneware", **C(size=512, cage=0.004, ray=0.02))
def jug_stoneware(seed=9952):
    """Grey stoneware jug with one handle, 0.25 tall."""
    parts = [vessel("stoneware", [(0.05, 0.0), (0.06, 0.006), (0.088, 0.07), (0.09, 0.12), (0.07, 0.175), (0.04, 0.205), (0.038, 0.225), (0.048, 0.245), (0.05, 0.25)], wall=0.008, segs=14, seed=seed)]
    parts.append(strap("stoneware", arc((0.042, 0, 0.228), (0.086, 0, 0.13), (0.04, 0, 0.02), 12), 0.024, 0.013, n_lo=7, up=(0, 1, 0), seed=seed + 1))
    return parts


@piece("jar_clay_lidded", **C(size=512, cage=0.004, ray=0.02))
def jar_clay_lidded(seed=9953):
    """Small lidded clay jar, 0.15 tall with its knob."""
    return [solid(CLAY, [(0.0, 0.0), (0.04, 0.0), (0.05, 0.006), (0.07, 0.045), (0.068, 0.08), (0.056, 0.1), (0.06, 0.105), (0.06, 0.11), (0.04, 0.124), (0.014, 0.13), (0.012, 0.137), (0.02, 0.144), (0.016, 0.151), (0.0, 0.153)], segs=12, seed=seed, rough=0.0012)]


@piece("pot_glazed", **C(size=512, cage=0.004, ray=0.02))
def pot_glazed(seed=9954):
    """Round dark-glazed pot, 0.14 tall, with a pale glaze run unevenly down from the rim."""
    p = vessel("glaze", [(0.04, 0.0), (0.05, 0.006), (0.075, 0.05), (0.072, 0.095), (0.055, 0.125), (0.058, 0.136), (0.058, 0.14)], wall=0.008, segs=12, seed=seed)
    th = np.arctan2(p.hv[:, 1], p.hv[:, 0]); run = 0.1 + 0.022 * np.sin(th * 5 + 1) + 0.014 * np.sin(th * 11)
    a = np.tile([0.5, 0.0, 0.0], (len(p.hv), 1)); a[:, 1] = smooth(p.hv[:, 2], run - 0.004, run + 0.004) * 0.9; p.aux = a
    return [p]


@piece("jar_glass_corked", **C(size=512, cage=0.005, ray=0.02))
def jar_glass_corked(seed=9955):
    """Wide glass jar with a broad cork, 0.15 tall, empty."""
    return bottle("glass", [(0.04, 0.0), (0.05, 0.006), (0.05, 0.1), (0.04, 0.118), (0.036, 0.128), (0.042, 0.134), (0.042, 0.14)], seed, segs=12)


@piece("bottle_wicker", **C(size=512, cage=0.006, ray=0.02))
def bottle_wicker(seed=9956):
    """Glass bottle in a wicker jacket, 0.26 tall, corked."""
    parts = bottle("glass_green", [(0.05, 0.004), (0.062, 0.02), (0.065, 0.1), (0.05, 0.15), (0.02, 0.2), (0.016, 0.245), (0.021, 0.25), (0.021, 0.26)], seed, segs=12)
    parts.append(solid("wicker", [(0.0, 0.0), (0.056, 0.0), (0.07, 0.02), (0.073, 0.1), (0.06, 0.15), (0.052, 0.158), (0.05, 0.15), (0.0, 0.15)], segs=12, seed=seed + 3, rough=0.0, disp=weave(0.014, 14, 0.003)))
    return parts


@piece("tankard_wood", **C(size=512, cage=0.004, ray=0.02))
def tankard_wood(seed=9957):
    """Staved wooden tankard with two iron hoops and a wooden handle, 0.13 tall."""
    parts = [vessel(OAK, [(0.05, 0.0), (0.052, 0.004), (0.043, 0.125), (0.043, 0.13)], wall=0.007, floor=0.01, segs=12, seed=seed, rough=0.0005, disp=staves(10, 0.0015, 0.002))]
    parts += [hoop(IRON, 0.0515, 0.008, 0.014, t=0.002, seed=seed + 1), hoop(IRON, 0.0455, 0.09, 0.012, t=0.002, seed=seed + 2)]
    parts.append(strap(OAK, arc((0.044, 0, 0.11), (0.05, 0, 0.03), (0.04, 0, 0.0), 12), 0.016, 0.01, n_lo=7, up=(0, 1, 0), seed=seed + 3))
    return parts


@piece("flask_stoneware", **C(size=512, cage=0.004, ray=0.02))
def flask_stoneware(seed=9958):
    """Pear-shaped stoneware flask with a stopper, 0.20 tall."""
    return bottle("stoneware", [(0.03, 0.0), (0.045, 0.008), (0.058, 0.05), (0.045, 0.1), (0.02, 0.14), (0.014, 0.17), (0.02, 0.176), (0.02, 0.182)], seed, segs=12)
