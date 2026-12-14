"""Sheets 1 and 2: eleven magic weapons. Each is a masterwork (or common) base with one accent colour plus gold:
an inlaid line, a cut gem in a plain bezel, small lozenge plates. No runes, no letters, no rings, no glow meshes."""
from common import *


def magic_sword(L, g, w, t, half, pr, seed, grip_r, colour, gem_colour=None, lozenges=0):
    parts = B.sword("masterwork", L, g, w, t, half, pr, seed, grip_r=grip_r)
    y0 = g / 2 + 0.013
    bl = L - g - 0.013 - 2.0 * pr
    parts += inlay("glow_" + colour, (0, y0 + 0.03, t * 0.47), (0, y0 + bl * 0.6, t * 0.38), w * 0.11, (0, 0, 1))
    d = max(0.016, w * 0.42)
    if gem_colour:
        parts += gems(gem_colour, pr * 0.5, (0, -g / 2 + 0.002 - pr, pr * 0.84))
    for k in range(max(lozenges, 1)):
        x = (k - (max(lozenges, 1) - 1) / 2) * 0.016
        parts += diamond("gold", 0.007, (x, g / 2 + 0.008 + max(0.012, w * 0.3) * 0.25, d * 0.57), (0, 0, 1), along=(0, 1, 0))
    return parts


@piece("sword_arming_magic_gold")
def sword_arming_magic_gold():
    """Arming sword with a gold fuller inlay and an amber pommel gem."""
    return magic_sword(0.95, 0.105, 0.05, 0.0085, 0.09, 0.024, 4000, 0.0135, "gold", "amber")


@piece("sword_arming_magic_amber")
def sword_arming_magic_amber():
    """Arming sword with an amber fuller inlay and three gold lozenges on the guard; no gem."""
    return magic_sword(0.95, 0.105, 0.05, 0.0085, 0.09, 0.024, 4010, 0.0135, "amber", None, lozenges=3)


@piece("sword_great_magic_ember", size=2048)
def sword_great_magic_ember():
    """Great sword with an ember-orange fuller inlay and an ember pommel gem."""
    return magic_sword(1.45, 0.26, 0.06, 0.0095, 0.135, 0.03, 4020, 0.015, "ember", "ember")


@piece("dagger_magic_green")
def dagger_magic_green():
    """Dagger with a green fuller inlay and a green pommel gem."""
    return magic_sword(0.30, 0.082, 0.032, 0.006, 0.04, 0.0155, 4030, 0.0115, "green", "green")


@piece("axe_battle_magic_green")
def axe_battle_magic_green(seed=4100):
    """Battle axe: a green gem on the eye, a green line down the haft, gold lozenges on the blade."""
    r = 0.0155
    parts = Hh.axe("masterwork", 0.80, 0.15, 0.13, 0.06, seed, r=r, crook=0.0)
    yc = 0.69 - 0.035
    parts += gems("green", 0.009, (0, yc, r + 0.0082))
    parts += inlay("glow_green", (0, 0.11, r + 0.0002), (0, yc - 0.06, r + 0.0002), 0.004, (0, 0, 1))
    parts += diamond("gold", 0.009, (0.06, yc - 0.012, 0.0098), (0, 0, 1), along=(1, 0, 0))
    parts += diamond("gold", 0.006, (0.085, yc - 0.02, 0.0078), (0, 0, 1), along=(1, 0, 0))
    for k, y in enumerate((0.2, 0.4)):
        parts.append(band("gold", y, r + 0.001, 0.008, seed + 40 + k))
    return parts


@piece("mace_magic_red")
def mace_magic_red(seed=4200):
    """War mace: a faceted spiked head with a red gem on each face."""
    r = 0.015
    parts, y1 = hafted("masterwork", 0.65, 0.1, r, seed, top=0.5)
    yc = y1 + 0.01
    head = [(0.014, -0.052), (0.04, -0.036), (0.052, 0.0), (0.04, 0.036), (0.014, 0.052), (0.0, 0.054)]
    parts.append(along_y(lathe("steel", head, segs=8, res=0.002, seed=seed + 5, rough=0.0005, sharp=20.0), yc))
    spike = lambda: lathe("steel", [(0.011, 0.0), (0.006, 0.014), (0.0, 0.032)], segs=4, res=0.002, seed=seed + 6, rough=0.0003, sharp=20.0)
    for a in (0, 45, 135, 180, 225, 315):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        parts.append(spike().place((c * 0.046, yc, s * 0.046), (0, 1, 0), (c, 0, s)))
    parts.append(spike().place((0, yc + 0.05, 0), (1, 0, 0), (0, 1, 0)))
    parts += gems("red", 0.013, (0, yc, 0.0505))
    for sg in (-1, 1):
        parts += diamond("gold", 0.005, (0, yc + sg * 0.027, 0.047), (0, 0, 1))
    parts.append(band("bronze", yc - 0.062, r + 0.002, 0.022, seed + 30, lip=0.005))
    parts.append(band("gold", yc - 0.08, r + 0.002, 0.008, seed + 31, lip=0.003))
    return parts


@piece("warhammer_magic_green")
def warhammer_magic_green(seed=4300):
    """Warhammer: a green line and gem along the head, gold bands on the haft."""
    parts = Hh.warhammer(seed)
    yc = 0.56
    parts += inlay("glow_green", (0.028, yc, 0.0203), (0.054, yc, 0.0203), 0.004, (0, 0, 1))
    parts += inlay("glow_green", (-0.022, yc, 0.0203), (0.0, yc, 0.0203), 0.004, (0, 0, 1))
    parts += gems("green", 0.008, (0.014, yc, 0.0205))
    for k, y in enumerate((0.13, 0.3, 0.47)):
        parts.append(band("gold", y, 0.0165, 0.008, seed + 40 + k))
    return parts


@piece("maul_magic_amber", size=2048)
def maul_magic_amber(seed=4400):
    """Maul: an amber gem on the head's centre block, gold lines across the striking blocks, gold bands on the haft."""
    parts = Hh.maul(seed)
    yc = 0.845
    parts += gems("amber", 0.014, (0, yc, 0.0505))
    for sx in (-1, 1):
        for dx in (0.062, 0.076):
            parts += inlay("gold", (sx * dx, yc - 0.05, 0.0592), (sx * dx, yc + 0.05, 0.0592), 0.004, (0, 0, 1))
    for k, y in enumerate((0.2, 0.45, 0.7)):
        parts.append(band("gold", y, 0.021, 0.01, seed + 40 + k))
    return parts


@piece("spear_magic_gold", size=2048)
def spear_magic_gold():
    """Spear: a gold line on the head's midrib and an amber gem on the socket."""
    parts = Hh.spear("masterwork")
    y1, r = 0.91, 0.0145
    parts += inlay("glow_gold", (0, y1 + 0.095, 0.0054), (0, y1 + 0.19, 0.0046), 0.004, (0, 0, 1))
    parts += gems("amber", 0.007, (0, y1 + 0.012, r + 0.0048))
    return parts


@piece("halberd_magic_green", size=2048)
def halberd_magic_green():
    """Halberd: a green gem and line on the long socket."""
    parts = Hh.halberd("masterwork", 4500)
    y1, r = 1.0, 0.016
    parts += gems("green", 0.008, (0, y1 - 0.2, r + 0.0046))
    parts += inlay("glow_green", (0, y1 - 0.17, r + 0.0046), (0, y1 - 0.03, r + 0.0046), 0.004, (0, 0, 1))
    return parts


@piece("bow_long_magic_amber", size=2048)
def bow_long_magic_amber(seed=4600):
    """Long bow: gold bands on the limbs and an amber gem on the grip, facing the target."""
    L, depth, r = 1.80, 0.2, 0.015
    parts = R.bow(L, depth, r, seed)
    for k, u in enumerate((-0.62, -0.36, 0.36, 0.62)):
        rr = r * float(np.interp(abs(u), [0, 0.15, 1.0], [1.0, 1.05, 0.45])) * 1.12
        parts.append(band("gold", u * L / 2, rr, 0.012, seed + 40 + k, lip=0.002).move(-depth * abs(u) ** 1.8, 0, 0))
    parts += gem("amber", 0.008, (r * 1.12 + 0.001, 0, 0), (1, 0, 0))
    return parts


@piece("crossbow_magic_green", size=2048)
def crossbow_magic_green(seed=4700):
    """Heavy crossbow: a green line along the bolt channel, a green gem on each lock plate, gold bands on the stock."""
    parts = R.crossbow(0.85, 0.4, seed, wood="haft_dark", prod="iron", heavy=True)
    w, h = 0.044, 0.056
    zc = h / 2 + 0.004
    parts += inlay("glow_green", (0, 0.06, zc + h / 2 + 0.0002), (0, 0.29, zc + h / 2 + 0.0002), 0.005, (0, 0, 1), both=None)
    parts += gems("green", 0.008, (w / 2 + 0.0032, 0.0, zc), axis="x")
    for k, y in enumerate((-0.38, -0.2)):
        parts.append(block("gold", w * 0.82 + 0.004, 0.012, h * 0.8 + 0.004, (0, y, zc - 0.004 + (h * 0.8 + 0.004) / 2 - (h * 0.8) / 2), seed + 40 + k, chamfer=0.0015))
    return parts
