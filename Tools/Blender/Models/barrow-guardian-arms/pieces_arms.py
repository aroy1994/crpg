"""Sheets 1 and 2: the guardian's notched sword and round shield. No carving of any kind on either."""
from common import *


def pitted(seed, amp=0.0012):
    def f(s, t, P, N, Lx, T):
        q = P / 0.03 + seed
        return mk.facets(q, seed) * amp + fbm(q * 2.5, seed + 1, 3) * amp * 0.6
    return f


@piece("guardian_sword", views=("34", "top", "scale"))
def guardian_sword(seed=3000):
    """Notched bronze sword, 1.15 m: a broad leaf blade with a flat midrib, chipped along both edges.
    Pivot at the grip centre, tip toward +Y, flats toward +Z and -Z."""
    r = rng(seed)
    g, bl, w, t = 0.2, 0.85, 0.14, 0.02
    y0 = g / 2 + 0.035
    # chips: (edge, height up the blade, half length, depth as a fraction of the half width)
    chips = [(sg, r.uniform(0.08, 0.8) * bl, r.uniform(0.006, 0.02), r.uniform(0.08, 0.3)) for sg in (-1, 1) for _ in range(9)]
    ys = set(np.round(np.linspace(0, bl, 13), 4))
    for _, c, h, _d in chips:
        ys.update((round(c - h, 4), round(c, 4), round(c + h, 4)))
    ys = np.array(sorted(y for y in ys if 0 <= y <= bl))
    u = ys / bl
    wid = w * np.interp(u, [0, 0.1, 0.45, 0.8, 0.94, 1.0], [0.72, 0.8, 1.0, 0.8, 0.45, 0.03])
    thick = t * np.interp(u, [0, 0.8, 1.0], [1.0, 0.75, 0.15])
    b = W.swept("bronze", y0 + ys, np.zeros(len(ys)), wid, thick, W.DIAMOND, seed, pitted(seed), n_hi=260)
    def notch(v):
        # a chip pulls only the edge in; the midrib and the rest of the flat stay put
        v = v.copy()
        hw = np.interp(v[:, 1], y0 + ys, wid) / 2
        for sg, c, h, d in chips:
            k = np.clip(1 - np.abs(v[:, 1] - (y0 + c)) / h, 0, 1) * d
            side = (v[:, 0] * sg) > 0
            v[side, 0] = sg * np.minimum(np.abs(v[side, 0]), (hw * (1 - k))[side])
        return v
    b.hg = b.hv * 1.0 + 3.3          # even, unstretched pitting instead of grinding streaks
    b.lv = notch(b.lv); b.hv = notch(b.hv)
    parts = [b]
    kw = dict(stations=3, wander=0.002, facet=0.003, chip=0.004, res=0.004)
    parts.append(beam_between("bronze_dark", (-0.095, g / 2 + 0.018, 0), (0.095, g / 2 + 0.018, 0), 0.04, 0.036, seed=seed + 1, chamfer=0.007, **kw))
    parts.append(W.grip("cord", "cord", -g / 2, g / 2, 0.026, seed + 2, swell=1.06))
    # a plain flat button pommel: solid, no hole
    prof = [(0.0, -0.055), (0.05, -0.052), (0.062, -0.035), (0.06, -0.012), (0.03, 0.0), (0.0, 0.0)]
    parts.append(W.along_y(lathe("bronze_dark", prof, segs=10, res=0.003, seed=seed + 3, rough=0.0015), -g / 2 + 0.002))
    return parts


@piece("guardian_shield", size=2048, views=("34", "yfront", "yback", "scale"))
def guardian_shield(seed=3100):
    """Round plank shield, 0.95 m, chipped bronze rim, one plain rusted-iron dome. Faces +Y; pivot at the grip centre on the back."""
    ol = S.round_outline(0.475)
    PT = 0.03
    parts = S.boards(ol, "plank", seed, 0.0, n=9, step=0.004, pat=lambda sd: S.wood_pat(sd, 0.0016))
    parts += S.boards(ol, "plank_back", seed + 20, -PT, front=False, n=9, step=0.002, pat=lambda sd: S.wood_pat(sd, 0.0012))
    parts.append(S.rim(ol, "bronze", seed + 40, r=0.024, y=-PT / 2, rough=0.003, n=26))
    parts += S.boss("rust", 0.1, 0.08, 0.0, seed + 50, sharp=85.0)
    yb = -PT
    parts.append(rod_between("iron", (-0.16, yb - 0.035, 0), (0.16, yb - 0.035, 0), 0.011, segs=6, seed=seed + 60, rough=0.0008))
    for k, sg in enumerate((-1, 1)):
        parts.append(rod_between("iron", (sg * 0.16, yb + 0.002, 0), (sg * 0.16, yb - 0.037, 0), 0.01, segs=5, seed=seed + 61 + k, rough=0.0008))
    parts += S.strap("strap", (-0.33, yb, 0.2), (0.06, yb, 0.03), seed + 70, lift=0.05, w=0.05, rivets="iron")
    parts += S.strap("strap", (-0.24, yb, -0.24), (0.14, yb, -0.19), seed + 80, lift=0.03, w=0.045, rivets="iron")
    return S.bend(parts, ol, PT + 0.035)
