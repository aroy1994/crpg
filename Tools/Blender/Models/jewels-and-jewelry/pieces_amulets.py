"""Sheet 2: six amulets on a cord or chain, and five brooches.
Amulets: pivot at the top of the cord loop, hanging along -Z, face toward -Y.
Brooches: pivot at the centre of the back plate, face toward -Y. Every brooch is a solid plate or a bar."""
from common import *

DROP = 0.2


def am(**opts):
    o = dict(size=1024, cage=0.0006, ray=0.002, views=("34", "front", "drop")); o.update(opts)
    return o


def br(**opts):
    o = dict(size=512, cage=0.0006, ray=0.002, views=("34", "front")); o.update(opts)
    return o


def hang(parts, top_z, metal, seed, cord="jcord", bail_y=0.0015):
    """Moves a pendant (built with its top edge at z = top_z, centred on x = 0) under a bail and a cord loop."""
    h = 0.0045
    out = [p.move(0, 0, -DROP - h + 0.0012 - top_z) for p in parts]
    out.append(bail(metal, -DROP - h + 0.0012, y=bail_y, seed=seed + 90))
    out.append(cord_loop(cord, DROP, y=bail_y, seed=seed + 91))
    return out


def teardrop(wb, top):
    return lambda th: wb * (1 + (top / wb - 1) * ((1 + np.sin(th)) / 2) ** 16)


@piece("amulet_teardrop_emerald", **am())
def amulet_teardrop_emerald(seed=9200):
    """Gold teardrop with a domed oval emerald in a plain collar, on a leather cord."""
    parts = [plate(GOLD, teardrop(0.0105, 0.021), 0.021, 0.0028, dome=0.0012, rim=0.0006, seed=seed)]
    parts += setting("emerald", "cabochon", 0.0095, (0, -0.0034, -0.001), (0, -1, 0), xdir=(1, 0, 0), l=0.0135, d=0.0035, seed=seed)
    return hang(parts, 0.021, GOLD, seed)


@piece("amulet_shield_bronze", **am())
def amulet_shield_bronze(seed=9210):
    """Plain bronze shield-shaped amulet with a raised border; no device on it."""
    def R(th):
        c, s = np.abs(np.cos(th)), np.sin(th)
        up = 0.0145 / (c ** 4 + (np.abs(s) * 0.0145 / 0.014) ** 4) ** 0.25
        dn = 0.0145 * (1 + 0.6 * np.clip(-s, 0, 1) ** 3)
        return np.where(s >= 0, up, dn)
    parts = [plate(BRONZE, R, 0.0232, 0.0026, dome=0.0014, rim=0.0007, seed=seed, hammer=0.00012, segs=24)]
    return hang(parts, 0.014, BRONZE, seed)


@piece("amulet_crescent_pearl", **am())
def amulet_crescent_pearl(seed=9220):
    """Silver crescent, open on one side (the horns do not meet), with a warm pearl on its inner edge, on a fine
    silver chain."""
    Rm = 0.0135
    def arc(n):
        a = np.linspace(math.radians(52), math.radians(308), n)
        w = np.sin((a - a[0]) / (a[-1] - a[0]) * math.pi) ** 0.8
        return np.stack([Rm * np.cos(a) + 0.0035 * w, np.full(n, -0.0015), Rm * np.sin(a)], 1), np.stack([0.12 + 0.88 * w, 0.45 + 0.55 * w], 1)
    pl, sl = arc(15); ph, sh = arc(160)
    prof = mk.rect_profile(0.0075, 0.003, 0.001)
    parts = [sweep(SILVER, pl, prof, ph, mk.round_profile(prof, 0.0003), up=(0, 1, 0), caps=True, scale_lo=sl, scale_hi=sh, seed=seed)]
    parts.append(turned("pearl", [(0.0, -0.0036), (0.0025, -0.0025), (0.0036, 0.0), (0.0025, 0.0025), (0.0, 0.0036)], segs=10, seed=seed + 1, sharp=180.0).move(-0.0045, -0.0016, -0.001))
    top = ph[np.argmax(ph[:, 2])]
    for p in parts:
        p.move(-top[0], 0, 0)
    return hang(parts, top[2] + 0.0028, SILVER, seed, cord="jchain")


@piece("amulet_caged_stone", **am())
def amulet_caged_stone(seed=9230):
    """A polished grey stone held in a cage of gold wire (six open wires crossing over it), on a leather cord."""
    H, Rm = 0.03, 0.0105
    rz = lambda z: Rm * np.sin(np.clip(z / H, 0, 1) * math.pi) ** 0.62 * (1.08 - 0.22 * np.clip(z / H, 0, 1))
    zs = np.linspace(0, H, 12)
    prof = [(float(rz(z)), float(z)) for z in zs]; prof[0] = (0.0, 0.0); prof[-1] = (0.0, H)
    stone = turned("stonegrey", prof, segs=14, seed=seed, sharp=180.0)
    hv = stone.hv; n = hv - np.array([0, 0, H / 2]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    lit = np.clip(n @ np.array([-0.45, -0.6, 0.6]), 0, 1)
    stone.aux = np.stack([0.3 + 0.35 * lit ** 2 + 0.1 * n[:, 2], smooth(lit, 0.97, 0.995), np.zeros(len(hv))], 1)
    parts = [stone]
    for k in range(6):
        sg = 1 if k % 2 == 0 else -1
        z = np.linspace(0.0012, H + 0.001, 40)
        th = k * math.pi / 3 + sg * 1.25 * math.pi * (z / H)
        r = rz(np.clip(z, 0.0012, H - 0.0006)) + 0.0004
        r = np.where(z > H - 0.0006, 0.0012, r)
        pts = np.stack([r * np.cos(th), r * np.sin(th), z], 1)
        parts.append(wire(GOLD, pts, 0.00042, segs=3, n_lo=14, n_hi=90, seed=seed + 2 + k, up=(0, 0, 1), hi_segs=8))
    parts.append(turned(GOLD, [(0.0, -0.0008), (0.0017, -0.0005), (0.0019, 0.0008), (0.001, 0.002), (0.0, 0.0022)], segs=8, seed=seed + 9).move(0, 0, H))
    return hang(parts, H + 0.0016, GOLD, seed, bail_y=0.0)


@piece("amulet_bone_tooth", **am())
def amulet_bone_tooth(seed=9240):
    """A plain bone tooth charm, 45 mm long, on a leather cord. Nothing is carved on it."""
    def path(n):
        u = np.linspace(0, 1, n)
        return np.stack([0.006 * u ** 2.2 - 0.001, np.zeros(n), -0.045 * u], 1), u
    def sc(u):
        w = (0.55 + 0.45 * smooth(u, 0.0, 0.1)) * (1 - u ** 1.6) + 0.04
        return np.stack([w * (1 + 0.25 * (1 - u)), w], 1)
    pl, ul = path(9); ph, uh = path(120)
    def disp(s, t, P, N, L, T):
        return fbm(np.stack([t / 0.004, s / 0.03, s * 0], 1) + seed, seed, 3) * 0.00025 * (1 - s / L) + fbm(P / 0.002 + seed, seed + 1, 2) * 0.00005
    tooth = sweep("bone", pl, mk.circle_profile(0.007, 8, 0.0052), ph, mk.circle_profile(0.007, 64, 0.0052), up=(0, 1, 0), caps=True, scale_lo=sc(ul), scale_hi=sc(uh), disp=disp, seed=seed)
    parts = [tooth]
    parts.append(wire("jcord", [(-0.0095, 0, -0.004), (-0.004, -0.0058, -0.0042), (0.004, -0.0058, -0.0042), (0.0095, 0, -0.004), (0.004, 0.0058, -0.0042), (-0.004, 0.0058, -0.0042), (-0.0095, 0, -0.004)], 0.0011, segs=4, n_lo=13, n_hi=60, seed=seed + 3, caps=False, up=(0, 0, 1)))
    out = [p.move(0, 0, -DROP + 0.0035) for p in parts]
    out.append(cord_loop("jcord", DROP, y=0.0, seed=seed + 91))
    return out


@piece("amulet_hex_ruby", **am())
def amulet_hex_ruby(seed=9250):
    """Gold six-sided pendant with a stepped border and a round domed ruby in a plain collar."""
    r = 0.0145
    R = lambda th: r * math.cos(math.pi / 6) / np.cos(np.mod(th - math.pi / 2, math.pi / 3) - math.pi / 6)
    parts = [plate(GOLD, R, r, 0.003, dome=0.0004, rim=0.0008, seed=seed, segs=12)]
    parts += setting("ruby", "cabochon", 0.0105, (0, -0.0031, 0), (0, -1, 0), xdir=(1, 0, 0), d=0.0038, seed=seed)
    return hang(parts, r, GOLD, seed)


# ----------------------------------------------------------------------------------------------------------------------
# Brooches
# ----------------------------------------------------------------------------------------------------------------------

@piece("brooch_round_garnet", **br())
def brooch_round_garnet(seed=9300):
    """Solid round gold plate, hammered, with a domed garnet in a collar and four claws. 40 mm across."""
    parts = [plate(GOLD, lambda th: np.full(np.shape(th), 0.02), 0.02, 0.0028, dome=0.0026, seed=seed, hammer=0.0002)]
    parts += setting("garnet", "cabochon", 0.0135, (0, -0.0049, 0), (0, -1, 0), xdir=(1, 0, 0), d=0.0048, style="both", seed=seed)
    return parts


@piece("brooch_bar_emerald", **br())
def brooch_bar_emerald(seed=9310):
    """Gold bar, 55 mm long, with a plain collar at each end and three domed emeralds."""
    prof = mk.rect_profile(0.0042, 0.0115, 0.0014)
    xs = lambda n: np.stack([np.linspace(-0.026, 0.026, n), np.full(n, -0.0021), np.zeros(n)], 1)
    def disp(s, t, P, N, L, T):
        return fbm(P / 0.003 + seed, seed, 2) * 0.00012
    parts = [sweep(GOLD, xs(2), prof, xs(80), mk.round_profile(prof, 0.0003), up=(0, 0, 1), caps=True, disp=disp, seed=seed)]
    for s in (-1, 1):
        cp = mk.rect_profile(0.0056, 0.0142, 0.0016)
        ce = lambda n: np.stack([np.linspace(s * 0.0225, s * 0.0275, n), np.full(n, -0.0021), np.zeros(n)], 1)
        parts.append(sweep(GOLD, ce(2), cp, ce(12), mk.round_profile(cp, 0.0003), up=(0, 0, 1), caps=True, seed=seed + 2 + s))
    for i, x in enumerate((-0.013, 0.0, 0.013)):
        parts += setting("emerald", "cabochon", 0.0066, (x, -0.0041, 0), (0, -1, 0), xdir=(1, 0, 0), style="both", seed=seed + 5 + i)
    return parts


@piece("brooch_kite_amber", **br())
def brooch_kite_amber(seed=9320):
    """Silver kite-shaped plate, four flat facets rising to the middle, with an oval domed amber. 62 mm tall."""
    def R(th):
        c, s = np.abs(np.cos(th)), np.sin(th)
        b = np.where(s >= 0, 0.027, 0.035)
        return 1.0 / (c / 0.021 + np.abs(s) / b)
    parts = [plate(SILVER, R, 0.035, 0.0024, dome=0.0034, cone=True, seed=seed, segs=24, hammer=0.0001)]
    parts += setting("amber", "cabochon", 0.0105, (0, -0.0052, -0.001), (0, -1, 0), xdir=(1, 0, 0), l=0.0155, d=0.0042, seed=seed)
    return parts


@piece("brooch_leaf_gold", **br())
def brooch_leaf_gold(seed=9330):
    """Gold leaf, 62 mm long, with a raised midrib and plain side veins, and a short stem."""
    a_, b_, tilt = 0.031, 0.0135, math.radians(38)
    def R(th):
        ph = th - tilt
        return 1.0 / ((np.abs(np.cos(ph)) / a_) ** 1.3 + (np.abs(np.sin(ph)) / b_) ** 1.3) ** (1 / 1.3)
    ct, st = math.cos(tilt), math.sin(tilt)
    def relief(x, z):
        u = x * ct + z * st; v = -x * st + z * ct
        rib = 0.0007 * np.exp(-(v / 0.0009) ** 2) * (1 - smooth(np.abs(u), a_ * 0.8, a_ * 0.97))
        q = (u + np.abs(v) * 0.9) / 0.0062
        vein = 0.00035 * np.exp(-((q - np.round(q)) * 0.0062 / 0.0005) ** 2) * smooth(np.abs(v), 0.0008, 0.002) * (1 - smooth(np.abs(v), b_ * 0.55, b_ * 0.8))
        fold = -0.0005 * np.abs(v) / b_
        return rib + vein + fold
    parts = [plate(GOLD, R, a_, 0.002, dome=0.0016, relief=relief, seed=seed, segs=24, hammer=0.00004)]
    e = np.array([-ct, -st]) * a_
    pts = [(e[0] * 0.9, -0.0016, e[1] * 0.9), (e[0] * 1.08, -0.0014, e[1] * 1.1), (e[0] * 1.2, -0.0012, e[1] * 1.3)]
    parts.append(wire(GOLD, pts, 0.0011, segs=4, n_lo=3, n_hi=20, seed=seed + 1, taper=lambda t: 1.1 - 0.3 * t, up=(0, 1, 0)))
    return parts


@piece("brooch_trefoil_ruby", **br())
def brooch_trefoil_ruby(seed=9340):
    """Bronze trefoil: three plain domed lobes round a small domed ruby. 45 mm across."""
    parts = []
    for k in range(3):
        a = math.pi / 2 + k * 2 * math.pi / 3
        lobe = plate(BRONZE, lambda th: np.full(np.shape(th), 0.0115), 0.0115, 0.0024, dome=0.0034, seed=seed + k, segs=16, hammer=0.00016)
        parts.append(lobe.move(0.0118 * math.cos(a), 0, 0.0118 * math.sin(a)))
    parts.append(plate(BRONZE, lambda th: np.full(np.shape(th), 0.0075), 0.0075, 0.0052, dome=0.0004, seed=seed + 4, segs=12))
    parts += setting("ruby", "cabochon", 0.0082, (0, -0.0055, 0), (0, -1, 0), xdir=(1, 0, 0), style="bezel", seed=seed)
    return parts
