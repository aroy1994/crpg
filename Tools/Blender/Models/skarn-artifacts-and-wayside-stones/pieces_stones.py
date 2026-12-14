"""Sheets 1, 2 and 4: wayside stones A and B on their turf collars, and the story-stone. Carved face toward -Y."""
from common import *
from surf import _hash


def _grid_normals(V):
    da = np.gradient(V, axis=0); dt = np.gradient(V, axis=1)
    n = np.cross(da, dt)
    n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-9)
    c = V.reshape(-1, 3).mean(0)
    if np.sum((V - c) * n) < 0:
        n = -n
    return n


def standing_stone(seed, hw, hd, H, z0, lean, top, rows, carving, n_lo=(44, 30), res=0.004, bed=0.26):
    """A standing slab as one closed skin. 'rows' lists (height fraction, section scale); 'top(xn)' scales the height
    across the width (xn from -1 to 1), which is how stone A gets its angled broken top. 'carving(px, pz)' returns
    (offset outward, groove mask) on the front face. Chips, facets and bed faults are in the low mesh as well."""
    tl = math.tan(math.radians(lean)); e = 2 / 3.6
    rows = np.array(rows, float)

    def skin(na, tt):
        # Even spacing round the section: the plain angle bunches points at the corners and starves the faces.
        ad = np.linspace(0, 2 * math.pi, 6001) - math.pi / 2
        cd_, sd_ = np.cos(ad), np.sin(ad)
        xd = np.sign(cd_) * np.abs(cd_) ** e; yd = np.sign(sd_) * np.abs(sd_) ** e
        arc = np.concatenate([[0], np.cumsum(np.hypot(np.diff(xd * hw), np.diff(yd * hd)))])
        s = np.linspace(0, arc[-1], na + 1)
        ux = np.interp(s, arc, xd); uy = np.interp(s, arc, yd)
        ux[-1], uy[-1] = ux[0], uy[0]
        a = s / arc[-1] * 2 * math.pi - math.pi / 2
        zf = np.interp(tt, np.linspace(0, 1, len(rows)), rows[:, 0]); sc = np.interp(tt, np.linspace(0, 1, len(rows)), rows[:, 1])
        Z = zf[None, :] * (H * top(ux))[:, None]
        X = hw * ux[:, None] * sc[None, :] + Z * tl
        Y = hd * uy[:, None] * sc[None, :]
        V = np.stack([X, Y, z0 + Z], 2)
        corner = smooth(np.minimum(np.abs(ux), np.abs(uy)), 0.7, 0.86)
        return V, np.broadcast_to(corner[:, None], Z.shape), a

    def big(P, corner):
        # Broad undulation and spall scars only: the low mesh has to follow this closely or the bake misses.
        q = (P[:, 2] * 0.9 + 0.35 * P[:, 0] + 0.05 * fbm(P / 0.5 + seed, seed, 2)) / bed
        i = np.floor(q).astype(np.int64); f = q - i; zz = np.zeros_like(i)
        o0 = _hash(i, zz, zz, seed + 1); o1 = _hash(i + 1, zz, zz, seed + 1)
        bedid = o0 + (o1 - o0) * smooth(f, 0.9, 1.0)
        d = (bedid - 0.5) * 0.014
        d = d + fbm(P / 0.55 + seed, seed + 2, 2) * 0.035
        d = d + fbm(P / 0.2 + seed, seed + 3, 2) * 0.012
        Pc = P * np.array([1.0, 1.0, 0.4]) + fbm(P / 0.12 + seed, seed + 9, 2)[:, None] * 0.05
        d = d + np.minimum(facets(Pc / 0.11 + seed, seed + 4, concave=True) - 0.02, 0.0) * 0.14 * corner
        return d, bedid
    out = {}
    for tag in ("l", "h"):
        if tag == "l":
            na, tt = n_lo[0], np.linspace(0, 1, n_lo[1])
        else:
            na = int(2 * math.pi * (hw + hd) * 0.62 / res); tt = np.linspace(0, 1, int((H + hw) / res))
        V, corner, a = skin(na, tt)
        N = _grid_normals(V)
        P = V.reshape(-1, 3); Nf = N.reshape(-1, 3)
        tf = np.broadcast_to(tt[None, :], V.shape[:2]).reshape(-1)
        d, bedid = big(P, corner.reshape(-1) * (1 - smooth(tf, 0.86, 0.96)))
        fade = smooth(tf, 0.0, 0.02) * (1 - 0.85 * smooth(tf, 0.9, 0.985))
        if tag == "h":
            d = d + fbm(P / 0.06 + seed, seed + 5, 3) * 0.004 + fbm(P / 0.015 + seed, seed + 6, 3) * 0.002
            wf = smooth(-Nf[:, 1], 0.55, 0.8)
            cd, cm = carving(P[:, 0] - (P[:, 2] - z0) * tl, P[:, 2])
            d = d * (1 - 0.7 * np.clip(cm + smooth(-cd, 0.0, 0.004), 0, 1) * wf) + cd * wf
            zr = (P[:, 2] - z0) / H
            moss = np.clip(Nf[:, 2] * 0.75 + (zr - 0.93) * 3.0 + fbm(P / 0.13 + seed, seed + 7, 3) * 0.5, 0, 1)
            moss = np.maximum(moss, smooth(0.2 - (P[:, 2] - z0) + fbm(P / 0.1 + seed, seed + 8, 2) * 0.2, 0.0, 0.2) * 0.6)
            moss = moss * (1 - np.clip(cm * wf * 3, 0, 1))
            aux = np.stack([moss, np.clip((cm + smooth(-cd, 0.002, 0.012)) * wf, 0, 1), bedid], 1)
        Pd = P + Nf * (d * fade)[:, None]
        fb = mk._orient(Pd, [mk.grid_faces(V.shape[0], V.shape[1])])
        arc = (a + math.pi / 2) * (hw + hd) * 0.62
        uv = np.stack([np.broadcast_to(arc[:, None], V.shape[:2]).ravel(), (np.broadcast_to(tt[None, :], V.shape[:2]) * (H + hw * 0.6)).ravel()], 1)
        out[tag] = (Pd, fb, uv)
    p = Part("skstone", out["l"][0], out["l"][1], out["l"][2], out["h"][0], out["h"][1], out["h"][0].copy() + rng(seed).uniform(-20, 20, 3), 180.0)
    p.aux = aux
    return p


def turf_collar(rx, ry, h, seed, stones=5):
    """A low mound of peat and moss round the foot, sinking 0.06 below the ground, with a few loose stones."""
    prof = [(1.0, -0.06), (0.95, -0.01), (0.84, h * 0.3), (0.68, h * 0.7), (0.5, h * 0.95), (0.25, h), (0.0, h)]
    def disp(s, t, P):
        return fbm(P / 0.09 + seed, seed, 3) * 0.035 + fbm(P / 0.025 + seed, seed + 1, 3) * 0.008
    m = lathe("turf", [(r * rx, z) for r, z in prof], segs=18, res=0.008, seed=seed, disp=disp)
    for at in ("lv", "hv"):
        v = getattr(m, at); th = np.arctan2(v[:, 1], v[:, 0]); rr = np.hypot(v[:, 0], v[:, 1]) / rx
        k = 1 + (0.09 * np.sin(2 * th + seed) + 0.07 * np.sin(3 * th + seed * 1.7) + 0.04 * np.sin(5 * th + seed * 0.3)) * smooth(rr, 0.3, 0.9)
        v[:, 0] *= k; v[:, 1] *= k * ry / rx
    parts = [m]
    r = rng(seed)
    for k in range(stones):
        a = r.uniform(0, 2 * math.pi); f = r.uniform(0.72, 0.9)
        st = mk.lump("skstone", r.uniform(0.025, 0.05), seed * 3 + k, squash=(1, r.uniform(0.7, 1), 0.6), sub_lo=1, sub_hi=3)
        parts.append(st.rot(r.uniform(0, 360), "Z").move(rx * f * math.cos(a), ry * f * math.sin(a), h * 0.25))
    return parts


@piece("skarn_wayside_stone_a", size=2048, cage=0.03, ray=0.08, ground_ao=True)
def wayside_stone_a(seed=8000):
    """Stone A: tall leaning slab, 0.70 x 0.30 x 1.6, top broken at an angle; one open spiral (1.5 turns, both ends
    free) over a three-strand plait band."""
    sp = [carve.spiral(0.02, 0.086, 1.5, phase=2.2, cx=0.0, cy=1.05)]
    def carving(px, pz):
        g = carve.groove(px, pz, sp, 0.020, 0.022)
        b, fl = carve.band(px, pz, 0.0, 0.58, 0.4, 0.13, 0.024, 0.012, 3, channel=0.011)
        return b - g, fl
    rows = [(0.0, 1.04), (0.1, 1.06), (0.22, 1.05), (0.34, 1.03), (0.46, 1.01), (0.58, 0.99), (0.7, 0.96), (0.8, 0.94), (0.9, 0.91), (0.96, 0.87), (0.99, 0.74), (1.0, 0.4), (1.0, 0.0)]
    top = lambda xn: 1.0 - 0.075 * (1 - xn) + 0.012 * np.sin(xn * 5.0)
    parts = [standing_stone(seed, 0.35, 0.15, 1.68, 0.03, 3.0, top, rows, carving)]
    parts += turf_collar(0.51, 0.23, 0.11, seed + 50)
    return parts


@piece("skarn_wayside_stone_b", size=2048, cage=0.03, ray=0.08, ground_ao=True)
def wayside_stone_b(seed=8100):
    """Stone B: shorter round-topped stone, 0.60 x 0.36 x 1.1; an open three-arm triskele (hub empty, every arm end
    free, 43 mm of stone between arms) over a two-strand twist band."""
    tri = carve.triskele(0.03, 0.15, 0.65, phase=0.4, cx=0.0, cy=0.7)
    def carving(px, pz):
        g = carve.groove(px, pz, tri, 0.018, 0.024)
        b, fl = carve.band(px, pz, 0.0, 0.33, 0.4, 0.11, 0.016, 0.013, 2, channel=0.011)
        return b - g, fl
    rows = [(0.0, 1.0), (0.12, 1.04), (0.25, 1.06), (0.38, 1.06), (0.5, 1.04), (0.62, 1.0), (0.73, 0.94), (0.82, 0.86), (0.89, 0.76), (0.94, 0.63), (0.975, 0.46), (0.995, 0.24), (1.0, 0.0)]
    top = lambda xn: 1.0 - 0.03 * (1 - xn)
    parts = [standing_stone(seed, 0.30, 0.18, 1.16, 0.03, 2.0, top, rows, carving, bed=0.3)]
    parts += turf_collar(0.43, 0.27, 0.09, seed + 50)
    return parts


@piece("skarn_story_stone", size=1024, cage=0.01, ray=0.03, ground_ao=True)
def story_stone(seed=8200):
    """Story-stone: a smooth oval river slab, 0.40 x 0.30 x 0.06, with one open spiral (1.5 turns) and a three-strand
    plait band on top. No runes or pictures."""
    ky = 0.75
    sp = [carve.spiral(0.008, 0.036, 1.5, phase=2.0, cx=0.0, cy=0.045)]
    def disp(s, t, P):
        x, y = P[:, 0], P[:, 1] * ky   # carving is laid out on the finished (squashed) stone
        topw = smooth(P[:, 2], 0.036, 0.048)
        g = carve.groove(x, y, sp, 0.008, 0.006)
        b, fl = carve.band(x, y, 0.0, -0.07, 0.2, 0.05, 0.008, 0.0045, 3, channel=0.003)
        d = fbm(P / 0.12 + seed, seed, 2) * 0.006 + facets(P / 0.05 + seed, seed + 5, concave=True) * 0.0015 + fbm(P / 0.02 + seed, seed + 1, 3) * 0.001
        return d + (b - g) * topw
    prof = [(0.0, 0.0), (0.12, 0.0), (0.165, 0.008), (0.19, 0.02), (0.2, 0.031), (0.19, 0.042), (0.165, 0.05), (0.12, 0.056), (0.06, 0.06), (0.0, 0.061)]
    p = lathe("river", prof, segs=22, res=0.0025, seed=seed, disp=disp)
    x0, y0 = p.hv[:, 0].copy(), p.hv[:, 1] * ky
    for at in ("lv", "hv"):
        v = getattr(p, at); th = np.arctan2(v[:, 1], v[:, 0])
        k = 1 + 0.05 * np.sin(2 * th + 0.8) + 0.035 * np.sin(3 * th + 2.1) + 0.02 * np.sin(5 * th)
        v[:, 0] *= k; v[:, 1] *= k * ky
    hv = p.hv
    g = carve.groove(x0, y0, sp, 0.011, 1.0)
    b, fl = carve.band(x0, y0, 0.0, -0.07, 0.2, 0.05, 0.008, 0.0045, 3, channel=0.003)
    topw = smooth(hv[:, 2], 0.036, 0.048)
    edge = smooth(0.03 - hv[:, 2] + fbm(hv / 0.05 + seed, seed + 3, 2) * 0.02, 0.0, 0.02)
    p.aux = np.stack([edge * 0.55, np.clip(g + fl, 0, 1) * topw, np.full(len(hv), 0.55)], 1)
    return [p]
