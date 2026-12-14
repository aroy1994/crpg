"""Sheet 2: six finger rings. Pivot at the centre of the band hole, axis along Y; the stone or top sits at +Z."""
from common import *

RI = 0.009      # inner radius: 18 mm inner diameter
TOP = lambda a, s=0.55: np.exp(-((a - math.pi / 2) / s) ** 2)


def ring(**opts):
    o = dict(size=512, cage=0.0005, ray=0.0016, views=("34", "front", "top")); o.update(opts)
    return o


@piece("ring_plain_gold", **ring())
def ring_plain_gold(seed=9100):
    """Plain gold band, 6 mm wide, softly domed."""
    return [band(GOLD, RI + 0.0009, 0.0018, 0.006, seed=seed)]


@piece("ring_ruby_silver", **ring())
def ring_ruby_silver(seed=9110):
    """Silver band rising to a four-claw setting with an oval ruby."""
    t = 0.0017
    parts = [band(SILVER, RI + t / 2, t, 0.0034, wf=lambda a: 1 + 0.7 * TOP(a), tf=lambda a: 1 + 0.25 * TOP(a), seed=seed)]
    parts += setting("ruby", "oval", 0.0056, (0, 0, RI + t * 1.05), (0, 0, 1), xdir=(0, 1, 0), metal=SILVER, style="prong", seed=seed)
    return parts


@piece("ring_signet_gold", **ring())
def ring_signet_gold(seed=9120):
    """Gold signet: broad shoulders and a plain flat oval top. Nothing is engraved on it."""
    t = 0.0017
    parts = [band(GOLD, RI + t / 2, t, 0.0038, wf=lambda a: 1 + 2.0 * TOP(a, 0.62), tf=lambda a: 1 + 0.7 * TOP(a, 0.5), seed=seed)]
    top = turned(GOLD, [(0.0, 0.0), (0.0058, 0.0), (0.0064, 0.0006), (0.0064, 0.002), (0.0059, 0.0026), (0.0, 0.0026)], segs=16, seed=seed + 1, sy=0.8)
    parts.append(top.move(0, 0, RI + t * 0.75))
    return parts


@piece("ring_twist_emerald", **ring())
def ring_twist_emerald(seed=9130):
    """Two gold wires twisted together into a band, with a small round emerald in four claws."""
    R, rs, k = RI + 0.0015, 0.00072, 8
    parts = []
    for ph in (0.0, math.pi):
        a = np.linspace(-math.pi / 2, 1.5 * math.pi, 193)
        rr = R + rs * np.cos(k * a + ph)
        pts = np.stack([rr * np.cos(a), rs * np.sin(k * a + ph), rr * np.sin(a)], 1)
        parts.append(wire(GOLD, pts, 0.0008, segs=4, n_lo=46, n_hi=260, seed=seed + int(ph), caps=False, hi_segs=10))
    parts += setting("emerald", "round", 0.0042, (0, 0, R + rs + 0.0002), (0, 0, 1), xdir=(1, 0, 0), metal=GOLD, style="prong", seed=seed)
    return parts


@piece("ring_amber_bronze", **ring())
def ring_amber_bronze(seed=9140):
    """Bronze band with a raised ridge along its middle and a domed amber in a plain collar."""
    t = 0.002
    parts = [band(BRONZE, RI + t / 2, t, 0.0052, wf=lambda a: 1 + 0.55 * TOP(a), ridge=lambda v: 0.00035 * np.exp(-(v / 0.0007) ** 2), seed=seed, hammer=0.00007)]
    parts += setting("amber", "cabochon", 0.0078, (0, 0, RI + t * 0.95), (0, 0, 1), xdir=(1, 0, 0), metal=BRONZE, style="bezel", seed=seed)
    return parts


@piece("ring_three_garnet", **ring())
def ring_three_garnet(seed=9150):
    """Wide gold band with three small garnets in a row across the top."""
    t = 0.002; Ro = RI + t * 0.97
    parts = [band(GOLD, RI + t / 2, t, 0.008, seed=seed)]
    for i, da in enumerate((-0.4, 0.0, 0.4)):
        a = math.pi / 2 + da
        parts += setting("garnet", "round", 0.0034, (Ro * math.cos(a), 0, Ro * math.sin(a)), (math.cos(a), 0, math.sin(a)), xdir=(0, 1, 0), metal=GOLD, style="both", seed=seed + i)
    return parts
