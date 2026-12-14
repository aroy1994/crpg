"""Egg sacs on cave rock: one loose sac, and clusters of 5, 12 and 30. Front toward -Y."""
from common import *


def sac(w, h, seed, segs=12, lat=8, tilt=10.0):
    """One smooth taut ovoid, blunt end down, standing on z = 0, tipped a little."""
    r = rng(seed)
    p = blob("sac", (w, w, h), seed, segs=segs, lat=lat, lumpy=0.0)
    for at in ("lv", "hv"):
        v = getattr(p, at); t = v[:, 2] / h
        v[:, :2] *= (1.07 - 0.14 * t)[:, None]
    t = p.hv[:, 2] / h; th = np.arctan2(p.hv[:, 1], p.hv[:, 0])
    a = np.tile([0.5, 0.0, 0.0], (len(p.hv), 1))
    a[:, 0] = 0.42 + 0.22 * t + 0.03 * np.sin(th * 2 + seed)
    a[:, 1] = 0.75 * (1 - smooth(t, 0.05, 0.55))
    p.aux = a
    p.rot(r.uniform(-tilt, tilt), "X"); p.rot(r.uniform(-tilt, tilt), "Y"); p.rot(r.uniform(0, 360), "Z")
    return p


def pad(w, seed):
    return solid("pad", [(0.0, 0.0), (w * 0.5, 0.0), (w * 0.52, 0.008), (w * 0.4, 0.028), (0.0, 0.034)], segs=8, seed=seed, rough=0.0004)


def rock(R, h, seed, sy=0.85, segs=24):
    """A low cave-rock ledge with broken, planar sides. The big facets come from one grid of offsets that the low and
    high meshes both read, so they stay the same shape; the high mesh adds only fine grain."""
    def disp(a, l, P):
        return 0.004 * fbm(P / 0.1 + seed, seed, 3) + 0.003 * fbm(P / 0.03 + seed, seed + 1, 2)
    zs = np.array([0.0, 0.2, 0.55, 0.86, 1.0])
    prof = [(0.0, 0.0), (R * 0.93, 0.0), (R, h * zs[1]), (R * 0.97, h * zs[2]), (R * 0.9, h * zs[3]), (R * 0.78, h), (0.0, h * 1.02)]
    p = solid("cave", prof, segs=segs, seed=seed, rough=0.0, disp=disp, sharp=30.0)
    r = rng(seed)
    G = r.uniform(-1, 1, (len(zs), segs)) * np.array([0.1, 0.12, 0.12, 0.09, 0.05])[:, None]
    G += (0.08 * np.sin(2 * np.arange(segs) * 2 * math.pi / segs + r.uniform(0, 6)) + 0.06 * np.sin(3 * np.arange(segs) * 2 * math.pi / segs + r.uniform(0, 6)))[None, :]
    for at in ("lv", "hv"):
        v = getattr(p, at); th = np.mod(np.arctan2(v[:, 1], v[:, 0]), 2 * math.pi) / (2 * math.pi) * segs
        c0 = np.floor(th).astype(int) % segs; c1 = (c0 + 1) % segs; fc = th - np.floor(th)
        t = np.clip(v[:, 2] / h, 0, 1); k = np.clip(np.searchsorted(zs, t, side="right") - 1, 0, len(zs) - 2); fz = (t - zs[k]) / (zs[k + 1] - zs[k])
        s = 1 + (G[k, c0] * (1 - fc) + G[k, c1] * fc) * (1 - fz) + (G[k + 1, c0] * (1 - fc) + G[k + 1, c1] * fc) * fz
        v[:, 0] *= s; v[:, 1] *= s * sy
    p.hg = p.hv + seed * 0.61
    return p


def cluster(spots, R, h, seed, w, hh, sy=0.85, segs=12, lat=7, rsegs=24):
    """spots = [(x, y, level, scale)]: level 0 sits on the rock, each level above rests in the gaps of the one below."""
    parts = [rock(R, h, seed, sy=sy, segs=rsegs)]
    for i, (x, y, lev, sc) in enumerate(spots):
        z = h - 0.02 + lev * hh * 0.62
        if lev == 0:
            parts.append(pad(w * sc * 1.05, seed + 100 + i).move(x, y * sy, h - 0.012))
            z += 0.012
        parts.append(sac(w * sc, hh * sc, seed + 200 + i, segs=segs, lat=lat).move(x, y * sy, z))
    return parts


def ring(n, rad, a0=0.0, lev=0, r=None, jit=0.012):
    return [(rad * math.cos(a0 + k * 2 * math.pi / n) + r.uniform(-jit, jit), rad * math.sin(a0 + k * 2 * math.pi / n) + r.uniform(-jit, jit), lev, r.uniform(0.8, 1.05)) for k in range(n)]


@piece("egg_sac", cage=0.008, ray=0.03, size=512)
def egg_sac(seed=11000):
    """One sac, 0.30 tall and 0.24 wide, on its ochre pad. Pivot at the centre of the pad."""
    return [pad(0.24, seed), sac(0.24, 0.30, seed + 1, tilt=5.0).move(0, 0, 0.012)]


@piece("egg_cluster_small", size=512)
def egg_cluster_small(seed=11001):
    """Five sacs on a small rock, 0.60 wide and about 0.47 tall."""
    r = rng(seed)
    return cluster(ring(4, 0.135, 0.5, 0, r) + [(0.0, 0.0, 0.9, 1.08)], 0.27, 0.14, seed, 0.2, 0.26, lat=6, rsegs=18)


@piece("egg_cluster_medium")
def egg_cluster_medium(seed=11002):
    """The default: twelve sacs on a rock ledge, 0.95 wide and about 0.60 tall."""
    r = rng(seed)
    return cluster(ring(3, 0.118, 0.3, 0, r) + ring(9, 0.305, 0.1, 0, r), 0.475, 0.32, seed, 0.185, 0.25)


@piece("egg_cluster_large", size=2048)
def egg_cluster_large(seed=11003):
    """Thirty sacs of mixed sizes heaped on a rock outcrop, 1.5 wide and about 1.05 tall."""
    r = rng(seed)
    spots = [(0.0, 0.0, 0, 1.0)] + ring(6, 0.24, 0.2, 0, r) + ring(12, 0.47, 0.05, 0, r) + ring(7, 0.3, 0.55, 1, r) + [(0.0, 0.02, 1, 1.05)] + ring(3, 0.135, 0.9, 2, r)
    return cluster(spots, 0.68, 0.36, seed, 0.235, 0.3, segs=10, lat=6)
