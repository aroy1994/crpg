"""Sheets 1 and 2: pendant relic, reliquary casket, hand censer, chalice, staff finial, standing plaque."""
from common import *


@piece("sun_pendant", size=1024, cage=0.0015, ray=0.005, views=("34", "front", "scale"))
def sun_pendant(seed=7000):
    """Pendant relic: a 0.07 m Sun on a pointed gold lug, on a loop of dark leather cord. Pivot at the top of the cord."""
    zs = -0.285
    parts = sun_small(0.02, zs, seed, back=True)
    lug = lathe("gold", [(0.0, 0.0), (0.0045, 0.012), (0.007, 0.034), (0.003, 0.046), (0.0, 0.05)], segs=4, res=0.001, seed=seed + 1, rough=0.0001, sharp=20.0)
    parts.append(lug.move(0, 0, zs + 0.028))
    zt = zs + 0.076
    for s in (-1, 1):
        pts = [(s * 0.002, 0, zt), (s * 0.012, 0, zt + 0.035), (s * 0.034, 0, zt + 0.11), (s * 0.036, 0, zt + 0.165), (s * 0.02, 0, -0.012), (0.0, 0, 0.0)]
        parts.append(mk.tube_path("cord", pts, 0.0022, segs=4, res=0.002, seed=seed + 3 + s, rough=0.0002, up=(0, 1, 0), lo_step=0.012, caps=True))
        f = lathe("gold", [(0.0, 0.0), (0.0034, 0.0), (0.0036, 0.004), (0.0032, 0.012), (0.0, 0.012)], segs=5, res=0.0008, seed=seed + 6 + s, rough=0.0001)
        parts.append(f.place((s * 0.0035, 0, zt + 0.004), (0, -1, 0), (s * 0.27, 0, 1)))
    return parts


@piece("sun_casket", size=2048, cage=0.006, ray=0.02, ground_ao=True)
def sun_casket(seed=7100):
    """Reliquary casket, 0.30 x 0.18 x 0.20: dark oak box and hipped lid, gold bands, corner posts, feet and clasp,
    and the Sun on a gold front panel."""
    hx, hy, z0, z1, zt = 0.142, 0.082, 0.012, 0.125, 0.195
    P = planks(seed, bw=0.038, groove=0.0025)
    parts = box(DARK, (-hx, -hy, z0), (hx, hy, z1), P, faces="-x+x-y+y", res=0.003)
    tx, ty = 0.05, 0.012
    lid = lambda x, y: z1 + 0.006 + (zt - 0.012 - z1) * min(1.0, min((hx + 0.006 - abs(x)) / (hx + 0.006 - tx), (hy + 0.006 - abs(y)) / (hy + 0.006 - ty)))
    ax, ay = hx + 0.006, hy + 0.006
    quads = [([(-ax, -ay), (ax, -ay), (tx, -ty), (-tx, -ty)], (1, 0, 0)), ([(ax, ay), (-ax, ay), (-tx, ty), (tx, ty)], (-1, 0, 0)),
             ([(ax, -ay), (ax, ay), (tx, ty), (tx, -ty)], (0, 1, 0)), ([(-ax, ay), (-ax, -ay), (-tx, -ty), (-tx, ty)], (0, -1, 0))]
    for k, (q, u) in enumerate(quads):
        parts.append(poly_panel(DARK, [(x, y, lid(x, y)) for x, y in q], u, planks(seed + 2 + k, bw=0.03, groove=0.002), res=0.003, uv0=(k * 3.1, 0)))
    parts.append(block("gold", 2 * tx + 0.012, 2 * ty + 0.012, 0.014, 0, 0, zt - 0.014, seed + 8))
    k = 0
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(gbar((sx * ax, sy * ay, z1 + 0.005), (sx * tx, sy * ty, zt - 0.009), 0.013, 0.008, (0, 0, 1), seed + 10 + k))
            parts.append(block("gold", 0.024, 0.024, z1 - 0.002, sx * (hx - 0.004), sy * (hy - 0.004), 0.004, seed + 20 + k))
            parts.append(block("gold", 0.034, 0.034, 0.012, sx * (hx - 0.008), sy * (hy - 0.008), 0.0, seed + 30 + k))
            k += 1
    for j, z in enumerate((z0 + 0.008, z1)):
        for s in (-1, 1):
            parts.append(gbar((-ax, s * (hy + 0.002), z), (ax, s * (hy + 0.002), z), 0.012, 0.014, (0, 0, 1), seed + 40 + 4 * j + s))
            parts.append(gbar((s * (hx + 0.002), -ay, z), (s * (hx + 0.002), ay, z), 0.012, 0.014, (0, 0, 1), seed + 42 + 4 * j + s))
    parts += box("gold", (-0.075, -hy - 0.004, 0.024), (0.075, -hy, 0.106), BLOCK(seed + 50), faces="-y-x+x+z-z", res=0.002)
    parts += sun_small(0.1 / 3.5, 0.062, seed + 51, y=-hy - 0.004)
    parts.append(block("gold", 0.026, 0.008, 0.03, 0, -hy - 0.011, z1 - 0.012, seed + 55, chamfer=0.0015))
    parts.append(block("gold", 0.014, 0.006, 0.018, 0, -hy - 0.016, z1 - 0.014, seed + 56, chamfer=0.0015))
    return parts


@piece("sun_censer", size=1024)
def sun_censer(seed=7200):
    """Hand censer, 0.45 m with chains: gold bowl 0.20 across on a foot, domed lid with a few plain vent holes,
    three chains to a top lug, the Sun on the bowl. Pivot at the top of the chains."""
    zc = -0.33; R = 0.1
    bowl = [(0.0, -0.45), (0.055, -0.45), (0.058, -0.444), (0.05, -0.437), (0.042, -0.43)]
    bowl += [(R * math.cos(a), zc + R * math.sin(a)) for a in np.linspace(-1.12, -0.04, 9)]
    bowl += [(R + 0.006, zc), (R + 0.006, zc + 0.008), (R, zc + 0.01)]
    bowl += [(R * 0.98 * math.cos(a), zc + 0.01 + R * 0.98 * math.sin(a)) for a in np.linspace(0.08, 1.4, 9)]
    bowl += [(0.012, zc + 0.108), (0.014, zc + 0.12), (0.0, zc + 0.126)]
    holes = []
    for k in range(5):
        a = 0.5 + 2 * math.pi * k / 5 + (0.25 if k % 2 else 0.0); el = 0.62 if k % 2 else 0.95
        holes.append((R * 0.98 * math.cos(el) * math.cos(a), R * 0.98 * math.cos(el) * math.sin(a), zc + 0.01 + R * 0.98 * math.sin(el)))
    def disp(s, t, Pp):
        d = fbm(np.stack([s / 0.03, t / 0.03, np.zeros_like(s)], 1) + seed, seed, 3) * 0.0006
        for h in holes:
            d = d - 0.009 * (1 - smooth(np.linalg.norm(Pp - np.array(h), axis=1), 0.0075, 0.0105))
        return d
    parts = [lathe("gold", bowl, segs=14, res=0.0025, seed=seed, disp=disp)]
    rz = lambda z: np.sqrt(np.maximum(R * R - (z - zc) ** 2, 1e-6))
    parts += wrap(sun_small(0.08 / 3.5, zc - 0.045, seed + 1), rz)
    top = (0.0, 0.0, -0.03)
    for k in range(3):
        a = math.pi / 2 + 2 * math.pi * k / 3
        p0 = ((R + 0.008) * math.cos(a), (R + 0.008) * math.sin(a), zc + 0.012)
        parts.append(lathe("gold", [(0.0, 0.0), (0.006, 0.0), (0.006, 0.006), (0.0, 0.009)], segs=5, res=0.001, seed=seed + 5 + k, rough=0.0001).move(p0[0] * 0.97, p0[1] * 0.97, zc + 0.004))
        parts += chain_between(p0, top, seed + 10 + 20 * k)
    ring = [(0.012 * math.cos(t), 0.0, -0.015 + 0.015 * math.sin(t)) for t in np.linspace(-math.pi / 2, 1.5 * math.pi, 11)]
    parts.append(mk.tube_path("gold", ring, 0.0035, segs=4, res=0.002, seed=seed + 80, rough=0.0001, up=(0, 1, 0), caps=True))
    return parts


CH = [(0.0, 0.0), (0.045, 0.0), (0.047, 0.004), (0.04, 0.012), (0.036, 0.014), (0.03, 0.022), (0.027, 0.024), (0.014, 0.05), (0.011, 0.07),
      (0.014, 0.076), (0.02, 0.086), (0.02, 0.094), (0.013, 0.104), (0.011, 0.112), (0.02, 0.127), (0.04, 0.147), (0.051, 0.177), (0.055, 0.22)]


@piece("sun_chalice", size=1024, ground_ao=True)
def sun_chalice(seed=7300):
    """Chalice, 0.22 m high, bowl 0.11 across: stepped foot, stem with a knop, tapering bowl with the Sun on it."""
    prof = CH + [(0.052, 0.22), (0.048, 0.178), (0.037, 0.151), (0.0, 0.138)]
    parts = [lathe("gold", prof, segs=14, res=0.002, seed=seed, rough=0.0004)]
    zz = np.array([p[1] for p in CH]); rr = np.array([p[0] for p in CH])
    parts += wrap(sun_small(0.02, 0.181, seed + 1), lambda z: np.interp(z, zz, rr))
    return parts


@piece("sun_staff_finial", size=1024, cage=0.002, ray=0.006, views=("34", "top", "scale"))
def sun_staff_finial(seed=7400):
    """Staff finial: gold ferrule collar, neck and flat plate, with a 0.14 m Sun standing on a short stem.
    Pivot at the base of the collar on the staff axis; the staff runs along +Y; the Sun faces +Z and -Z."""
    col = [(0.0, 0.0), (0.021, 0.0), (0.023, 0.004), (0.022, 0.03), (0.025, 0.034), (0.025, 0.044), (0.021, 0.048), (0.019, 0.08), (0.022, 0.084),
           (0.016, 0.092), (0.014, 0.104), (0.033, 0.108), (0.035, 0.112), (0.035, 0.119), (0.032, 0.122), (0.008, 0.122), (0.006, 0.14), (0.0, 0.14)]
    parts = [lathe("gold", col, segs=10, res=0.002, seed=seed, rough=0.0004)]
    parts += sun_small(0.04, 0.122 + 0.085, seed + 1, back=True)
    for p in parts:
        p.rot(-90, "X")
    return parts


@piece("sun_plaque_standing", size=2048, ground_ao=True)
def sun_plaque_standing(seed=7500):
    """Standing plaque, 0.35 H x 0.25 W x 0.12 D: arch-topped oak board with a gold edge band and the Sun, on a stepped
    oak base with two feet."""
    parts = []
    for s in (-1, 1):
        parts.append(block(DARK, 0.05, 0.12, 0.016, s * 0.095, 0, 0.0, seed + s + 1))
    parts.append(block(DARK, 0.25, 0.12, 0.03, 0, 0, 0.014, seed + 3, chamfer=0.003))
    parts.append(block(OAKW, 0.21, 0.09, 0.036, 0, 0, 0.044, seed + 4, chamfer=0.003))
    zb, zs, hw, t = 0.08, 0.27, 0.095, 0.011
    arch = [(hw * math.cos(a), zs + 0.07 * math.sin(a)) for a in np.linspace(0, math.pi, 11)]
    front = [(-hw, zb), (hw, zb)] + arch
    P = planks(seed + 5, bw=0.065, vertical=True, groove=0.0015)
    parts.append(poly_panel(OAKW, [(x, -t, z) for x, z in front], (1, 0, 0), P, res=0.003))
    parts.append(poly_panel(OAKW, [(-x, t, z) for x, z in front], (-1, 0, 0), P, res=0.003, uv0=(3, 0)))
    path = np.array([(hw + 0.002, 0.0, zb)] + [((hw + 0.002) * math.cos(a), 0.0, zs + 0.072 * math.sin(a)) for a in np.linspace(0, math.pi, 15)] + [(-hw - 0.002, 0.0, zb)])
    pl = mk.rect_profile(0.008, 2 * t + 0.006, 0.0015)
    parts.append(mk.sweep("gold", path, pl, mk.resample(path, 0.003), mk.round_profile(mk.rect_profile(0.008, 2 * t + 0.006, 0.0015), 0.002), up=(0, 1, 0), seed=seed + 6))
    parts += sun_small(0.18 / 3.5, 0.2, seed + 7, y=-t)
    return parts
