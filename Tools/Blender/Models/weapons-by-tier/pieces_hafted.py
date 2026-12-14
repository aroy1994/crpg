"""Sheets 2 and 3: axes, maces, hammers, spears and polearms."""
from common import *


def socket(tier, yc, r, h, seed):
    """What holds a head on its haft: cord lashing on a crude weapon, an iron or bronze eye on the rest."""
    if tier == "crude":
        return [grip("cord", "cord", yc - h / 2, yc + h / 2, r + 0.004, seed, swell=1.1)]
    out = [band(RECIPE[tier]["blade"], yc, r + 0.002, h, seed, lip=0.006)]
    if RECIPE[tier]["band"]:
        out.append(band(RECIPE[tier]["band"], yc - h / 2 - 0.006, r + 0.002, 0.01, seed + 1, lip=0.004))
    return out


def axe(tier, L, reach, hb, ht, seed, r=0.0155, butt=0.11, crook=0.012):
    parts, y1 = hafted(tier, L, butt, r, seed, crook=crook)
    yc = y1 - max(ht * 0.55, 0.035)
    parts.append(axe_blade(tier, yc, r, reach, hb, ht, seed + 10))
    parts += socket(tier, yc, r, 0.06 if L < 1.0 else 0.08, seed + 20)
    return parts


@tiered("axe_battle")
def axe_battle(tier):
    """Battle axe, 0.80 m, bearded blade."""
    return axe(tier, 0.80, 0.15, 0.13, 0.06, 600 + TIERS.index(tier) * 30)


@piece("axe_hand")
def axe_hand():
    """Hand axe, 0.45 m (common tier)."""
    return axe("common", 0.45, 0.105, 0.065, 0.045, 720, r=0.014, butt=0.09, crook=0.0)


@piece("axe_great", size=2048)
def axe_great():
    """Great axe, 1.50 m, two-handed (common tier): the battle axe scaled up, as the NOTES ask."""
    return axe("common", 1.50, 0.22, 0.2, 0.13, 740, r=0.019, butt=0.4, crook=0.0)


def mace(tier, seed, L=0.65, wood=None, wrap=None, flange=1.0):
    R = RECIPE[tier]
    r = 0.015
    parts, y1 = hafted(tier, L, 0.1, r, seed, top=L - 0.1 - 0.05)
    if wood:
        parts[0] = haft(wood, -0.1, y1, r, seed)
    if wrap:
        parts[1] = grip(wrap[0], wrap[1], -0.11 / 1.0 + 0.03, 0.17, r + 0.0016, seed + 1, swell=1.03)
    yc = y1 - 0.02
    if tier == "crude":
        parts.append(lump(R["blade"], 0.058, seed + 5, squash=(1, 1.15, 1), sub_lo=2, sub_hi=4, angular=0.3).move(0, yc + 0.01, 0))
        parts.append(grip("cord", "cord", yc - 0.11, yc - 0.045, r + 0.004, seed + 6, swell=1.12))
        return parts
    core = [(r + 0.004, -0.075), (r + 0.008, -0.06), (r + 0.007, 0.05), (r * 0.6, 0.07), (0.0, 0.078)]
    parts.append(along_y(lathe(R["blade"], core, segs=8, res=0.002, seed=seed + 5, rough=0.0004), yc))
    n = {"common": 6, "fine": 7, "masterwork": 8}[tier]
    for k in range(n):
        a = 2 * math.pi * k / n
        c, s = math.cos(a), math.sin(a)
        rm = r + 0.004 + 0.017 * flange
        parts.append(beam_between(R["blade"], (c * rm, yc - 0.058, s * rm), (c * rm, yc + 0.052, s * rm), 0.008 * flange, 0.034 * flange, up=(c, 0, s),
                                  seed=seed + 10 + k, chamfer=0.0035, stations=3, wander=0, facet=0.0008, chip=0.0015, res=0.003))
    parts.append(band(R["fit"], yc - 0.085, r + 0.002, 0.022, seed + 30, lip=0.005))
    if R["band"]:
        parts.append(band(R["band"], yc - 0.102, r + 0.002, 0.008, seed + 31, lip=0.003))
    return parts


@tiered("mace_war")
def mace_war(tier):
    """War mace, 0.65 m: a rough lump when crude, flanged otherwise."""
    return mace(tier, 800 + TIERS.index(tier) * 40)


@piece("mace_hollow_banner")
def mace_hollow_banner():
    """Hollow Banner mace: the common mace with heavier flanges, old red-brown paint, a dull red cloth grip, and a pale
    cut patch of bare wood where a mark was chiselled off. No emblem."""
    parts = mace("common", 960, wood="old_red", wrap=("cloth_red", "cloth"), flange=1.22)
    parts.append(band("haft", 0.26, 0.0148, 0.05, 961, lip=0.0006))       # the bare patch
    parts.append(band("old_brown", 0.215, 0.015, 0.03, 962, lip=0.0008))
    return parts


@piece("warhammer")
def warhammer(seed=980):
    """Warhammer, 0.70 m (common tier): a square face one side, a curved beak the other."""
    parts, y1 = hafted("common", 0.70, 0.11, 0.0155, seed)
    yc = y1 - 0.03
    parts.append(beam_between("iron", (-0.03, yc, 0), (0.062, yc, 0), 0.04, 0.04, seed=seed + 5, chamfer=0.005, stations=2, wander=0, facet=0.001, chip=0.002, res=0.003))
    parts.append(beam_between("iron", (0.055, yc, 0), (0.075, yc, 0), 0.048, 0.048, seed=seed + 6, chamfer=0.006, stations=2, wander=0, facet=0.001, chip=0.002, res=0.003))
    parts.append(beam_between("iron", (-0.02, yc + 0.004, 0), (-0.135, yc - 0.05, 0), 0.022, 0.03, up=(0, 1, 0), seed=seed + 7, chamfer=0.004, stations=6, wander=0, facet=0.001, chip=0.001, res=0.003, taper=0.85, bow=0.016))
    parts += socket("common", yc - 0.045, 0.0155, 0.03, seed + 8)
    return parts


@piece("maul", size=2048)
def maul(seed=990):
    """Maul, 1.20 m, two-handed (common tier): a heavy iron head in three blocks."""
    parts, y1 = hafted("common", 1.20, 0.3, 0.02, seed, wrap_len=0.22)
    yc = y1 - 0.055
    kw = dict(stations=2, wander=0, facet=0.0015, chip=0.003, res=0.004)
    parts.append(beam_between("iron", (-0.045, yc, 0), (0.045, yc, 0), 0.1, 0.1, seed=seed + 5, chamfer=0.008, **kw))
    for k, s in enumerate((-1, 1)):
        parts.append(beam_between("iron", (s * 0.04, yc, 0), (s * 0.125, yc, 0), 0.118, 0.118, seed=seed + 6 + k, chamfer=0.012, **kw))
    parts += socket("common", yc - 0.075, 0.02, 0.04, seed + 9)
    return parts


@tiered("spear", size=2048)
def spear(tier):
    """Spear, 1.90 m: a leaf head on a socket."""
    seed = 1000 + TIERS.index(tier) * 30
    R = RECIPE[tier]
    r = 0.0145
    parts, y1 = hafted(tier, 1.90, 0.75, r, seed, top=1.15 - 0.24, point=tier in ("fine", "masterwork"), wrap_len=0.2 if tier != "common" else 0.0001)
    if tier == "crude":
        parts.append(blade(tier, y1 - 0.03, 0.27, 0.07, 0.014, seed + 5, shape="leaf"))
        parts.append(grip("cord", "cord", y1 - 0.09, y1 + 0.02, r + 0.004, seed + 6, swell=1.1))
        return parts
    sock = [(r + 0.004, -0.02), (r + 0.005, 0.0), (r + 0.001, 0.05), (0.008, 0.085)]
    parts.append(along_y(lathe(R["blade"], sock, segs=8, res=0.002, seed=seed + 5, rough=0.0004), y1))
    parts.append(blade(tier, y1 + 0.07, 0.17, 0.056, 0.011, seed + 6, shape="leaf"))
    if tier == "common":
        parts.append(grip("leather_dark", "cross", y1 - 0.2, y1 - 0.03, r + 0.0014, seed + 7, swell=1.02))
    if R["band"]:
        parts.append(band(R["band"], y1 - 0.03, r + 0.003, 0.02, seed + 8, lip=0.004))
    return parts


def polearm_base(tier, L, seed, sock_h):
    R = RECIPE[tier]
    r = 0.016
    parts, y1 = hafted(tier, L, 0.8, r, seed, point=True, wrap_len=0.26 if tier == "masterwork" else 0.0001)
    parts.append(band(R["blade"], y1 - sock_h / 2, r + 0.0015, sock_h, seed + 3, lip=0.003))
    if R["band"]:
        parts.append(band(R["band"], y1 - sock_h - 0.008, r + 0.002, 0.014, seed + 4, lip=0.004))
    return parts, y1, r


def halberd(tier, seed):
    parts, y1, r = polearm_base(tier, 2.10 - 0.3, seed, 0.26)
    parts.append(blade(tier, y1 - 0.02, 0.32, 0.034, 0.012, seed + 5, shape="spike"))
    yc = y1 - 0.11
    parts.append(axe_blade(tier, yc, r, 0.17, 0.13, 0.1, seed + 6, t=0.02))
    parts.append(beam_between(RECIPE[tier]["blade"], (-0.012, yc + 0.02, 0), (-0.115, yc + 0.012, 0), 0.016, 0.03, up=(0, 1, 0), seed=seed + 7, chamfer=0.003, stations=4, wander=0, facet=0.0008, chip=0.001, res=0.003, taper=0.9))
    return parts


@piece("halberd_common", size=2048)
def halberd_common():
    """Halberd, 2.10 m: spike, axe blade and back spike."""
    return halberd("common", 1200)


@piece("halberd_masterwork", size=2048)
def halberd_masterwork():
    return halberd("masterwork", 1230)


def glaive(tier, seed):
    parts, y1, r = polearm_base(tier, 2.00 - 0.5, seed, 0.12)
    n = 13
    u = np.linspace(0, 1, n)
    ys = y1 - 0.02 + 0.52 * u
    xs = -0.022 - 0.1 * u ** 2.4 + 0.02 * np.sin(math.pi * u)
    wid = 0.066 * np.interp(u, [0, 0.12, 0.6, 1.0], [0.55, 1.0, 0.9, 0.05])
    thick = 0.011 * np.interp(u, [0, 0.8, 1.0], [1.0, 0.7, 0.15])
    parts.append(swept(RECIPE[tier]["blade"], ys, xs, wid, thick, WEDGE, seed + 5, blade_disp("common", seed, 0.06, ys[0], 0.52, False)))
    return parts


@piece("glaive_common", size=2048)
def glaive_common():
    """Glaive, 2.00 m: a single-edged blade that sweeps back to its point."""
    return glaive("common", 1300)


@piece("glaive_masterwork", size=2048)
def glaive_masterwork():
    return glaive("masterwork", 1330)
