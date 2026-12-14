"""Sheet D: ladder, crates and the windlass."""
from common import *


@piece("mine_ladder", size=1024, cage=0.02, ray=0.05)
def ladder():
    r = rng(12)
    parts = []
    for k, sx in enumerate((-1, 1)):
        parts.append(beam_between("oak_old", (sx * 0.175, 0, 0), (sx * 0.172, 0, 3.0), 0.07, 0.05, up=(1, 0, 0), seed=180 + k, chamfer=0.01, stations=4, wander=0.004))
    for k in range(11):
        z = 0.22 + 0.26 * k
        dz = r.uniform(-0.008, 0.008)
        parts.append(rod_between("oak_new" if k in (3, 8) else "oak_old", (-0.2, 0, z - dz), (0.2, 0, z + dz), 0.019, segs=6, seed=190 + k, rough=0.002))
    return parts


def crate(w, d, h, seed, mat="oak_old"):
    """A nailed plank crate: boarded box, corner battens, a diagonal on every side and battens across the lid."""
    r = rng(seed)
    bt = 0.022
    pl = mk.rect_profile(d - 2 * bt, h - bt, 0.006)
    ph = mk.round_profile(pl, 0.008, 1)
    L = w - 2 * bt
    xs = np.linspace(0, L, int(L / 0.008))
    z2 = np.zeros(2); zh = np.zeros_like(xs)
    body = mk.sweep(mat, np.stack([[0, L], z2, z2], 1), pl, np.stack([xs, zh, zh], 1), ph, disp=plank_disp(seed, 0.118, "t", offset=0.03), seed=seed)
    body.move(-L / 2, 0, (h - bt) / 2)
    # Grain runs along the boards on every face, the ends included (a plain sweep would give them end grain).
    hv = body.hv
    onx = np.abs(hv[:, 0]) / w > np.abs(hv[:, 1]) / d
    top = hv[:, 2] > h - bt - 0.004
    g = np.stack([np.where(onx, hv[:, 1], hv[:, 0]), hv[:, 2], np.zeros(len(hv))], 1)
    g[top] = np.stack([hv[top, 0], hv[top, 1], np.zeros(top.sum())], 1)
    body.hg = g + r.uniform(-30, 30, 3)
    parts = [body]
    k = 0
    zt = h - bt - 0.003
    for sx in (-1, 1):
        # Boards on the two ends, baked: the sweep's end caps are flat.
        for i in range(4):
            z0 = (h - bt) * i / 4
            parts.append(beam_between(mat, (sx * (L / 2 + 0.003), -(d / 2 - bt), z0 + (h - bt) / 8), (sx * (L / 2 + 0.003), d / 2 - bt, z0 + (h - bt) / 8),
                                      0.01, (h - bt) / 4 - 0.005, seed=seed + 60 + i, chamfer=0.002, stations=2, wander=0, res=0.006, facet=0.002, chip=0.003))
        for sy in (-1, 1):
            x = sx * (w / 2 - 0.035); y = sy * (d / 2 - bt / 2)
            parts.append(beam_between(mat, (x, y, 0), (x, y, zt), 0.07, bt, up=(0, 1, 0), seed=seed + 10 + k, chamfer=0.005, stations=2, wander=0, chip=0.008)); k += 1
            x = sx * (w / 2 - bt / 2); y = sy * (d / 2 - 0.05)
            parts.append(beam_between(mat, (x, y, 0), (x, y, zt), bt, 0.06, up=(0, 1, 0), seed=seed + 10 + k, chamfer=0.005, stations=2, wander=0, chip=0.008)); k += 1
            for zz in (0.07, h - 0.1):
                parts.append(spike((sx * (w / 2 - 0.035), sy * (d / 2 + 0.001), zz), (0, sy, 0), r=0.008, proud=0.004, seed=k))
                parts.append(spike((sx * (w / 2 + 0.001), sy * (d / 2 - 0.05), zz), (sx, 0, 0), r=0.008, proud=0.004, seed=k))
        y0, y1 = -(d / 2 - 0.085), d / 2 - 0.085
        za, zb = (0.07, zt - 0.07) if sx > 0 else (zt - 0.07, 0.07)
        x = sx * (w / 2 - bt / 2)
        parts.append(beam_between(mat, (x, y0, za), (x, y1, zb), bt, 0.06, up=(1, 0, 0), seed=seed + 35 + sx, chamfer=0.005, stations=2, wander=0, chip=0.008))
    for sy in (-1, 1):
        y = sy * (d / 2 - bt / 2)
        a = (-(w / 2 - 0.09), y, 0.07); b = ((w / 2 - 0.09), y, zt - 0.07)
        if sy > 0:
            a, b = (a[0], y, b[2]), (b[0], y, a[2])
        parts.append(beam_between(mat, a, b, 0.065, bt, up=(0, 1, 0), seed=seed + 31 + sy, chamfer=0.005, stations=2, wander=0, chip=0.008))
    nb = max(3, int(round(d / 0.13)))
    for i in range(nb):
        y = -(d / 2 - bt) + (d - 2 * bt) * (i + 0.5) / nb
        parts.append(beam_between(mat, (-L / 2, y, h - bt - 0.001), (L / 2, y, h - bt - 0.001), (d - 2 * bt) / nb - 0.006, 0.006, seed=seed + 70 + i,
                                  chamfer=0.002, stations=2, wander=0, res=0.006, facet=0.002, chip=0.003).high_only())
    for i in range(3):
        x = -(w / 2 - 0.06) + i * (w - 0.12) / 2
        parts.append(beam_between(mat, (x, -d / 2 - 0.006, h - bt / 2), (x, d / 2 + 0.006, h - bt / 2), 0.075 + r.uniform(-0.01, 0.01), bt,
                                  seed=seed + 40 + i, chamfer=0.005, stations=2, wander=0, chip=0.008))
        for sy in (-1, 1):
            parts.append(spike((x, sy * (d / 2 - 0.04), h + 0.0005), (0, 0, 1), r=0.008, proud=0.004, seed=i))
    return parts


@piece("mine_crate_small", size=1024, cage=0.02, ray=0.05)
def crate_small():
    return crate(0.5, 0.5, 0.5, 200)


@piece("mine_crate_large", size=1024, cage=0.02, ray=0.05)
def crate_large():
    return crate(0.9, 0.6, 0.6, 210)


@piece("mine_crate_stack", size=2048, cage=0.02, ray=0.05)
def crate_stack():
    return (moved(crate(0.9, 0.6, 0.6, 220), 0, 0, 0, 4) + moved(crate(0.5, 0.5, 0.5, 230), -0.12, 0.02, 0.6, -9)
            + moved(crate(0.5, 0.5, 0.5, 240), -0.05, 0.0, 1.1, 14) + moved(crate(0.5, 0.5, 0.5, 250), 0.78, -0.12, 0, -18))


@piece("mine_windlass", size=2048, cage=0.025, ray=0.07)
def windlass():
    parts = []
    za = 1.05
    k = 0
    for sx in (-1, 1):
        x = sx * 0.44
        for sy in (-1, 1):
            parts.append(beam_between("oak_old", (x, sy * 0.46, 0.08), (x, -sy * 0.045, 1.3), 0.1, 0.085, up=(1, 0, 0), seed=260 + k, chamfer=0.012, stations=3)); k += 1
        parts.append(beam_between("oak_old", (x + sx * 0.012, -0.36, 0.5), (x + sx * 0.012, 0.36, 0.5), 0.06, 0.09, seed=270 + k, chamfer=0.01, stations=2)); k += 1
        parts.append(beam_between("oak_old", (x, -0.56, 0.05), (x, 0.56, 0.05), 0.12, 0.1, seed=270 + k, chamfer=0.014, stations=2)); k += 1
        parts.append(spike((x + sx * 0.045, 0, 1.2), (sx, 0, 0), r=0.018, seed=k))
    for sy in (-1, 1):
        parts.append(beam_between("oak_old", (-0.54, sy * 0.4, 0.14), (0.54, sy * 0.4, 0.14), 0.09, 0.08, seed=281 + sy, chamfer=0.012, stations=2))

    def staves(aa, ll, P):
        fr = (aa / 0.058) % 1.0
        return -0.004 * np.exp(-((np.minimum(fr, 1 - fr) * 0.058) / 0.003) ** 2) + mk.fbm(np.stack([aa / 0.03, ll / 0.3, 0 * aa], 1), 5, 3) * 0.0015

    drum = lathe("oak_old", [(0, -0.38), (0.105, -0.38), (0.115, -0.36), (0.115, 0.36), (0.105, 0.38), (0, 0.38)], segs=10, res=0.006, seed=285, disp=staves)
    hoops = [lathe("iron_rust", [(0.112, y - 0.02), (0.121, y - 0.02), (0.121, y + 0.02), (0.112, y + 0.02), (0.112, y - 0.02)], segs=10, res=0.004, seed=286).high_only()
             for y in (-0.33, 0.33)]
    sleeve = lathe("rope", [(0.11, -0.21), (0.136, -0.2), (0.14, 0.0), (0.136, 0.2), (0.11, 0.21)], segs=10, res=0.01, seed=287)
    sleeve.hv = sleeve.hf = sleeve.hg = None
    a = np.linspace(0, 2 * math.pi * 14, 14 * 28)
    helix = np.stack([0.128 * np.cos(a), 0.128 * np.sin(a), -0.19 + 0.38 * a / a[-1]], 1)
    coil = tube_path("rope", helix, 0.0135, segs=5, res=0.006, seed=288, up=(0, 0, 1)).high_only()
    a2 = np.linspace(0, 2 * math.pi * 6, 6 * 28)
    helix2 = np.stack([0.146 * np.cos(a2 + 1), 0.146 * np.sin(a2 + 1), -0.12 + 0.17 * a2 / a2[-1]], 1)
    coil2 = tube_path("rope", helix2, 0.0135, segs=5, res=0.006, seed=289, up=(0, 0, 1)).high_only()
    parts += on_axis([drum, sleeve, coil, coil2] + hoops, (0, 0, za), (1, 0, 0))
    parts.append(rod_between("iron_rust", (-0.5, 0, za), (0.6, 0, za), 0.018, segs=6, seed=290))
    crank = np.array([(0.58, 0, za), (0.6, 0, za), (0.615, 0.0, za - 0.03), (0.615, 0.0, za - 0.2), (0.63, 0, za - 0.22), (0.8, 0, za - 0.22)])
    parts.append(tube_path("iron_rust", crank, 0.013, segs=5, res=0.005, seed=291, up=(0, 1, 0)))
    parts.append(rod_between("oak_new", (0.65, 0, za - 0.22), (0.8, 0, za - 0.22), 0.024, segs=6, seed=292, rough=0.002))
    bx, by = 0.04, 0.142
    parts.append(tube_path("rope", np.array([(bx, by, za - 0.02), (bx, by, 0.6), (bx + 0.004, by, 0.54)]), 0.0125, segs=5, res=0.006, seed=293, up=(0, 1, 0)))

    def bstaves(aa, ll, P):
        fr = (aa / 0.05) % 1.0
        return -0.003 * np.exp(-((np.minimum(fr, 1 - fr) * 0.05) / 0.0025) ** 2)

    bz = 0.2
    parts.append(lathe("oak_old", [(0, 0), (0.105, 0), (0.135, 0.24), (0.118, 0.24), (0.095, 0.03), (0, 0.03)], segs=10, res=0.006, seed=294, disp=bstaves).move(bx, by, bz))
    for zz, rr in ((0.05, 0.1125), (0.2, 0.131)):
        parts.append(lathe("iron_rust", [(rr - 0.004, zz - 0.012), (rr + 0.005, zz - 0.012), (rr + 0.007, zz + 0.012), (rr - 0.002, zz + 0.012), (rr - 0.004, zz - 0.012)],
                           segs=10, res=0.004, seed=295).move(bx, by, bz).high_only())
    bail = np.array([(bx + 0.13 * math.cos(t), by, bz + 0.225 + 0.115 * math.sin(t)) for t in np.linspace(0, math.pi, 9)])
    parts.append(tube_path("iron_rust", bail, 0.007, segs=4, res=0.005, seed=296, up=(0, 1, 0)))
    return parts
