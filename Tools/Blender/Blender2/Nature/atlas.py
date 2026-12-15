"""Nature set: the shared foliage atlas `nature_foliage` (2048 x 2048, alpha-cut cards).

    blender.exe --background --factory-startup --python Nature/atlas.py

Painted in numpy (Blender's Python), 2x supersampled. Every cell is a card picture whose stem or root sits at the
middle of the cell's bottom edge, growing up the cell (+V). Maps:
  T_nature_foliage_BaseColor.png  RGB colour (sRGB), A = coverage (alpha clip at 0.5 in Unity)
  T_nature_foliage_Normal.png     tangent-space normal, OpenGL (+Y up the image): each leaf domed, midrib creased
  T_nature_foliage_Mask.png       R metal (0), G AO (leaves under other leaves darker), B curvature (0.5 flat), A smoothness
Colour bleeds outward into the transparent area so mipmaps don't get dark fringes.
Cell layout (4 x 4 cells of 512 px; row 0 = bottom of the image, v = 0): see CELLS and Nature/NOTES.md.
"""
import os, sys, math, json
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "materials"))
import texgen as tg  # noqa: E402

NAME = "nature_foliage"
N = 2048
CELL = 512
SS = 2
# name: (col, row, cols, rows); row 0 is the bottom of the image (v = 0)
CELLS = {
    "oak_rust": (0, 3, 1, 1), "oak_gold": (1, 3, 1, 1), "oak_green": (2, 3, 1, 1), "birch_gold": (3, 3, 1, 1),
    "birch_lime": (0, 2, 1, 1), "bush_red": (1, 2, 1, 1), "bush_brown": (2, 2, 1, 1), "pine_a": (3, 2, 1, 1),
    "pine_b": (0, 1, 1, 1), "grass_dry": (1, 1, 1, 1), "grass_olive": (2, 1, 1, 1), "reed": (3, 0, 1, 2),
    "fern_rust": (0, 0, 1, 1), "fern_olive": (1, 0, 1, 1), "flowers": (2, 0, 1, 1),
}
INSET = 2 / N


def cell_uv(name):
    """(u0, v0, u1, v1) of a cell in UV space, inset by 2 px."""
    c, r, w, h = CELLS[name]
    return (c * CELL / N + INSET, r * CELL / N + INSET, (c + w) * CELL / N - INSET, (r + h) * CELL / N - INSET)


def H(h):
    return tg.hexc(h)

# ----------------------------------------------------------------------------------------------------------------------
# Canvas: coordinates in cell units (1 = one cell width), y up, row 0 = bottom
# ----------------------------------------------------------------------------------------------------------------------


class Canvas:
    def __init__(self, wu, hu, seed):
        self.wu, self.hu = wu, hu
        self.nx, self.ny = int(CELL * SS * wu), int(CELL * SS * hu)
        self.px = 1.0 / (CELL * SS)
        self.xs = (np.arange(self.nx, dtype=np.float32) + 0.5) * self.px
        self.ys = (np.arange(self.ny, dtype=np.float32) + 0.5) * self.px
        self.C = np.zeros((self.ny, self.nx, 3), np.float32)
        self.A = np.zeros((self.ny, self.nx), np.float32)
        self.H = np.zeros((self.ny, self.nx), np.float32)
        self.SM = np.full((self.ny, self.nx), 0.3, np.float32)
        self.AO = np.ones((self.ny, self.nx), np.float32)
        U, V = np.meshgrid(self.xs / wu, self.ys / hu)
        self.mot = tg.fbm(U, V, 9 * wu, 9 * hu, seed, 4)          # broad mottling, about -1..1
        self.mot2 = tg.fbm(U, V, 34 * wu, 34 * hu, seed + 7, 3)   # fine speckle and blotches
        self.rng = np.random.default_rng(seed)

    def box(self, x0, x1, y0, y1):
        i0 = max(0, int(math.floor(x0 / self.px)) - 1); i1 = min(self.nx, int(math.ceil(x1 / self.px)) + 1)
        j0 = max(0, int(math.floor(y0 / self.px)) - 1); j1 = min(self.ny, int(math.ceil(y1 / self.px)) + 1)
        if i1 <= i0 or j1 <= j0:
            return None
        return (slice(j0, j1), slice(i0, i1))

    def grid(self, sl):
        X, Y = np.meshgrid(self.xs[sl[1]], self.ys[sl[0]])
        return X, Y

    def paint(self, sl, cov, col, h, sm, shadow=None, shadow_k=0.35):
        if shadow is not None:
            self.AO[sl] *= 1 - shadow_k * shadow * (1 - cov)
        A = self.A[sl]
        aa = cov + A * (1 - cov)
        w_new = cov / np.maximum(aa, 1e-6)
        self.C[sl] = self.C[sl] * (1 - w_new[..., None]) + col * w_new[..., None]
        self.H[sl] = self.H[sl] * (1 - cov) + h * cov
        self.SM[sl] = self.SM[sl] * (1 - cov) + sm * cov
        self.AO[sl] = self.AO[sl] * (1 - cov) + cov
        self.A[sl] = aa

    # -------------------------------------------------------------------------------------------------------- shapes
    def leaf(self, x0, y0, ang, L, shape, col, edge_col=None, alt_col=None, bend=0.0, hk=0.4, sm=0.32, vein=0.18,
             midrib=0.35, blotch=0.35, light=0.12, shadow_k=0.35):
        """A leaf (or blade, needle, petal) from its base (x0, y0) along angle `ang` (radians from +x), length L.
        shape(s) gives the half width in units of L for s in 0..1; bend pushes the tip sideways (units of L)."""
        ca, sa = math.cos(ang), math.sin(ang)
        mw = 0.5 * L + abs(bend) * L + 0.02
        xs = [x0, x0 + ca * L]; ys = [y0, y0 + sa * L]
        x_lo, x_hi = min(xs) - mw, max(xs) + mw; y_lo, y_hi = min(ys) - mw, max(ys) + mw
        sl = self.box(x_lo, x_hi, y_lo, y_hi)
        if sl is None:
            return
        X, Y = self.grid(sl)
        dx, dy = X - x0, Y - y0
        s = (dx * ca + dy * sa) / L
        t = (-dx * sa + dy * ca) / L
        sc = np.clip(s, 0, 1)
        t2 = t - bend * sc * sc
        hw = shape(sc).astype(np.float32)
        inside_s = (s >= 0) & (s <= 1)
        dpx = (hw - np.abs(t2)) * L / self.px
        cov = np.clip(dpx + 0.5, 0, 1) * inside_s
        if cov.max() <= 0:
            return
        u = np.clip(np.abs(t2) / np.maximum(hw, 1e-5), 0, 1)
        c = np.broadcast_to(np.asarray(col, np.float32), X.shape + (3,)).copy()
        mot = self.mot[sl]; mot2 = self.mot2[sl]
        if alt_col is not None:       # autumn blotches: islands of the other colour, often along the veins
            k = tg.sstep(0.05, 0.45, mot2 + 0.35 * mot) * blotch
            c = tg.mix(c, np.asarray(alt_col, np.float32), k)
        c = c * (0.86 + 0.20 * (1 - u * u))[..., None]
        c = c * (1 + 0.16 * mot)[..., None]
        c = c * (1 + light * np.sign(t2) * u)[..., None]           # one half catches more light: painted modelling
        if edge_col is not None:
            c = tg.mix(c, np.asarray(edge_col, np.float32), tg.sstep(0.78, 1.0, u) * 0.38)
        rib = np.exp(-(t2 * L / 0.0045) ** 2) * (s > 0.03)
        c = tg.mix(c, np.clip(c * 1.35 + 0.03, 0, 1), rib * midrib)
        if vein > 0:
            ph = (sc * 7.0 - u * 0.9) % 1.0
            vl = np.exp(-((np.minimum(ph, 1 - ph)) / 0.07) ** 2) * (u < 0.85) * (sc > 0.08)
            c = tg.mix(c, np.clip(c * 1.18 + 0.02, 0, 1), vl * vein)
        h = hk * hw * L * (1 - u * u) - 0.25 * hk * hw * L * rib
        shadow = np.clip(1 + dpx / 14.0, 0, 1) * inside_s
        self.paint(sl, cov, np.clip(c, 0, 1), h, sm, shadow, shadow_k)

    def stroke(self, pts, radii, col, sm=0.18, dark=0.75, shadow_k=0.25):
        """A twig or stalk: round segments along a polyline, radius per point."""
        pts = np.asarray(pts, np.float32); radii = np.asarray(radii, np.float32)
        col = np.asarray(col, np.float32)
        for i in range(len(pts) - 1):
            p, q = pts[i], pts[i + 1]; r0, r1 = radii[i], radii[i + 1]
            rm = max(r0, r1)
            sl = self.box(min(p[0], q[0]) - rm, max(p[0], q[0]) + rm, min(p[1], q[1]) - rm, max(p[1], q[1]) + rm)
            if sl is None:
                continue
            X, Y = self.grid(sl)
            d = q - p; l2 = float(d @ d)
            tt = np.clip(((X - p[0]) * d[0] + (Y - p[1]) * d[1]) / max(l2, 1e-9), 0, 1)
            cx = p[0] + d[0] * tt; cy = p[1] + d[1] * tt
            r = r0 + (r1 - r0) * tt
            dist = np.sqrt((X - cx) ** 2 + (Y - cy) ** 2)
            dpx = (r - dist) / self.px
            cov = np.clip(dpx + 0.5, 0, 1)
            if cov.max() <= 0:
                continue
            u = np.clip(dist / np.maximum(r, 1e-6), 0, 1)
            c = col[None, None, :] * (dark + (1 - dark) * np.sqrt(1 - u * u))[..., None] * (1 + 0.12 * self.mot2[sl])[..., None]
            h = r * np.sqrt(np.clip(1 - u * u, 0, 1)) * 0.8
            shadow = np.clip(1 + dpx / 8.0, 0, 1)
            self.paint(sl, cov, np.clip(c, 0, 1), h, sm, shadow, shadow_k)

    def disc(self, x, y, r, col, sm=0.25, dome=0.6):
        self.stroke([[x, y], [x + 1e-5, y]], [r, r], col, sm=sm, dark=1 - dome * 0.4, shadow_k=0.3)

    # -------------------------------------------------------------------------------------------------------- output
    def finish(self):
        k = SS
        A = tg.downsample(self.A, k)
        C = tg.downsample(self.C * self.A[..., None], k) / np.maximum(A, 1e-6)[..., None]
        # Normal from the supersampled height (in pixels), then averaged down.
        hp = self.H / self.px
        dhdx = np.gradient(hp, axis=1); dhdy = np.gradient(hp, axis=0)
        nrm = np.stack([-dhdx, -dhdy, np.ones_like(hp)], -1)
        nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
        nrm = nrm * self.A[..., None] + np.array([0, 0, 1], np.float32) * (1 - self.A[..., None])
        nrm = tg.downsample(nrm, k); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
        Hh = tg.downsample(self.H, k)
        SMd = tg.downsample(self.SM * self.A, k) / np.maximum(A, 1e-6)
        AO = tg.downsample(self.AO * self.A, k) / np.maximum(A, 1e-6)
        # Deep inside the spray is darker than its rim.
        depth = tg.blur(A, 22)
        AO = AO * (1 - 0.30 * tg.sstep(0.25, 0.75, depth))
        AO = np.clip(AO, 0, 1)
        lap = tg.blur(Hh, 1.0) - tg.blur(Hh, 4.0)
        s = float(np.percentile(np.abs(lap[A > 0.5]), 97)) + 1e-7 if (A > 0.5).any() else 1.0
        cv = 0.5 + 0.5 * np.tanh(lap / s * 1.2)
        cv = cv * A + 0.5 * (1 - A)
        # Painted occlusion in the colour, cool in the shadow, as the material library does.
        C = C * (0.80 + 0.20 * AO)[..., None]
        C = tg.hue_shift(C, -0.25 * (1 - AO))
        # Bleed colour outward into the empty area (mip-safe): weighted blurs at growing radii.
        Cf = C.copy(); filled = (A > 0.02).astype(np.float32)
        for sg in (2, 6, 18, 50):
            wgt = tg.blur(A, sg); num = tg.blur(C * A[..., None], sg)
            est = num / np.maximum(wgt, 1e-6)[..., None]
            take = (filled < 0.5) & (wgt > 1e-4)
            Cf[take] = est[take]; filled[take] = 1
        Cf[filled < 0.5] = C[A > 0.5].mean(0) if (A > 0.5).any() else 0.3
        Cout = np.where((A > 0.02)[..., None], C, Cf)
        return dict(C=np.clip(Cout, 0, 1), A=np.clip(A, 0, 1), N=nrm * 0.5 + 0.5, AO=AO, CV=cv, SM=np.clip(SMd, 0, 1))

# ----------------------------------------------------------------------------------------------------------------------
# Leaf shapes (half width in units of the leaf length, s = 0 at the stalk end)
# ----------------------------------------------------------------------------------------------------------------------


def sh_oak(s):
    base = 0.30 * np.sin(np.pi * np.clip(s, 0, 1) ** 0.8) ** 0.7 * (0.55 + 0.65 * s)
    lobes = 0.60 + 0.40 * np.abs(np.cos(np.pi * 4.5 * (s - 0.12))) ** 0.7
    return np.where(s < 0.07, 0.022, base * lobes)


def sh_birch(s):
    w = 0.72 * s ** 0.45 * (1 - s) ** 0.95 * (1 - 0.07 * np.abs(np.sin(s * 48)))
    return np.where(s < 0.12, 0.018, w)


def sh_dogwood(s):
    return np.where(s < 0.06, 0.02, 0.30 * np.sin(np.pi * s) ** 0.8 * (1 - 0.2 * s))


def sh_hazel(s):
    w = 0.40 * np.sin(np.pi * np.clip(s, 0, 1) ** 0.85) ** 0.6 * (1 - 0.15 * s) * (1 - 0.06 * np.abs(np.sin(s * 40)))
    return np.where(s < 0.06, 0.02, w)


def sh_blade(w0, tip=0.8):
    return lambda s: 0.5 * w0 * (1 - s) ** tip + 0.0005


def sh_pinna(s):
    return 0.10 * (1 - s) ** 0.6 * (0.55 + 0.45 * np.abs(np.cos(np.pi * 7.5 * s)) ** 0.8) + 0.004


def sh_ellipse(s):
    return 0.5 * np.sqrt(np.clip(s * (1 - s), 0, 1)) * 0.9

# ----------------------------------------------------------------------------------------------------------------------
# Painters for each cell
# ----------------------------------------------------------------------------------------------------------------------


def pick(rng, pal):
    cols, w = zip(*pal)
    w = np.array(w, float); w /= w.sum()
    return H(cols[rng.choice(len(cols), p=w)])


def curve(p0, ang, L, bend, n=8, rng=None, wob=0.0):
    """A gently curving polyline from p0, starting at angle ang, turning by `bend` radians along its length."""
    pts = [np.array(p0, np.float32)]
    a = ang
    for i in range(n):
        a += bend / n + (rng.uniform(-wob, wob) if rng is not None else 0)
        pts.append(pts[-1] + L / n * np.array([math.cos(a), math.sin(a)], np.float32))
    return np.array(pts)


def point_on(pts, f):
    seg = np.linalg.norm(np.diff(pts, axis=0), axis=1); cs = np.concatenate([[0], np.cumsum(seg)])
    d = f * cs[-1]
    i = min(int(np.searchsorted(cs, d, side="right") - 1), len(seg) - 1)
    t = (d - cs[i]) / max(seg[i], 1e-9)
    p = pts[i] + (pts[i + 1] - pts[i]) * t
    dv = pts[i + 1] - pts[i]
    return p, math.atan2(dv[1], dv[0])


def fit_len(x, y, ang, L, lo=0.03, hi=0.97, top=0.97):
    """Shortens a leaf so its tip stays inside the cell."""
    for _ in range(12):
        tx, ty = x + math.cos(ang) * L, y + math.sin(ang) * L
        if lo < tx < hi and lo < ty < top:
            return L
        L *= 0.88
    return L


def broadleaf_spray(cv, shape, pal, edge, alt, n_leaves, lmin, lmax, twig="#4a3626", sides=4, spread=0.55,
                    leaf_kw=None):
    rng = cv.rng
    leaf_kw = leaf_kw or {}
    twigs = []
    main = curve((0.5, 0.0), math.pi / 2 + rng.uniform(-0.12, 0.12), 0.78, rng.uniform(-0.35, 0.35), 8, rng, 0.06)
    twigs.append((main, 0.011))
    for i in range(sides):
        f = 0.18 + 0.55 * (i + rng.uniform(0, 0.6)) / sides
        p, a = point_on(main, f)
        side = 1 if i % 2 == 0 else -1
        ang = a + side * rng.uniform(0.6, 1.05)
        L = rng.uniform(0.30, 0.44) * (1 - 0.45 * f)
        twigs.append((curve(p, ang, L, -side * rng.uniform(0.1, 0.4), 5, rng, 0.05), 0.0065))
    for pts, r0 in twigs:
        cv.stroke(pts, np.linspace(r0, r0 * 0.35, len(pts)), H(twig))
    # Leaves: alternate along the twigs, densest toward their ends, and one at every tip.
    spots = []
    for k, (pts, _) in enumerate(twigs):
        m = n_leaves // len(twigs) + (2 if k == 0 else 0)
        for j in range(m):
            f = 0.25 + 0.75 * (j + rng.uniform(0, 0.8)) / m if k == 0 else 0.2 + 0.8 * (j + rng.uniform(0, 0.8)) / m
            p, a = point_on(pts, min(f, 1.0))
            side = 1 if j % 2 == 0 else -1
            spots.append((p, a + side * rng.uniform(0.5, 1.1)))
        p, a = point_on(pts, 1.0)
        spots.append((p, a + rng.uniform(-0.2, 0.2)))
    rng.shuffle(spots)
    for p, ang in spots:
        L = fit_len(p[0], p[1], ang, rng.uniform(lmin, lmax))
        cv.leaf(p[0], p[1], ang, L, shape, pick(rng, pal), H(edge), H(alt), bend=rng.uniform(-0.12, 0.12), **leaf_kw)


def pine_spray(cv, needle_pal, tip_col, twig="#5a3a26"):
    rng = cv.rng
    main = curve((0.5, 0.0), math.pi / 2 + rng.uniform(-0.1, 0.1), 0.86, rng.uniform(-0.25, 0.25), 9, rng, 0.04)
    twigs = [(main, 0.012)]
    for i in range(8):
        f = 0.08 + 0.78 * (i + rng.uniform(0, 0.5)) / 8
        p, a = point_on(main, f)
        side = 1 if i % 2 == 0 else -1
        L = rng.uniform(0.3, 0.42) * (1.05 - 0.55 * f)
        twigs.append((curve(p, a + side * rng.uniform(0.8, 1.15), L, -side * 0.25, 5, rng, 0.04), 0.006))
    for pts, r0 in twigs:
        cv.stroke(pts, np.linspace(r0, r0 * 0.4, len(pts)), H(twig))
    needles = []
    for pts, _ in twigs:
        seg = np.linalg.norm(np.diff(pts, axis=0), axis=1).sum()
        n = int(seg / 0.0075)
        for j in range(n):
            f = (j + rng.uniform(0, 1)) / n
            p, a = point_on(pts, f)
            for side in (1, -1):
                for _ in range(2):
                    ang = a + side * rng.uniform(0.55, 1.15)
                    L = rng.uniform(0.07, 0.12) * (0.75 + 0.25 * (1 - f))
                    tipc = f > 0.8
                    needles.append((p, ang, L, tipc))
    rng.shuffle(needles)
    for p, ang, L, tipc in needles:
        L = fit_len(p[0], p[1], ang, L)
        c = H(tip_col) if (tipc and rng.random() < 0.6) else pick(rng, needle_pal)
        cv.leaf(p[0], p[1], ang, L, sh_blade(0.085, 0.6), c, None, None, bend=rng.uniform(-0.08, 0.08), hk=0.5,
                sm=0.38, vein=0.0, midrib=0.15, light=0.18, shadow_k=0.18)


def grass(cv, pal, tip, n, h_lo, h_hi, w_lo=0.009, w_hi=0.014, seeds=0, seed_col="#9a8456", base_w=0.28, cx=0.5, top=0.97):
    rng = cv.rng
    blades = []
    for i in range(n):
        x = cx + rng.uniform(-base_w, base_w) * rng.uniform(0.3, 1.0)
        lean = (x - cx) / base_w * 0.45 + rng.uniform(-0.18, 0.18)
        ang = math.pi / 2 - lean
        L = rng.uniform(h_lo, h_hi)
        blades.append((x, ang, L, rng.uniform(w_lo, w_hi), -np.sign(lean + 1e-3) * rng.uniform(0.02, 0.22)))
    rng.shuffle(blades)
    for x, ang, L, w, bend in blades:
        L = fit_len(x, 0.0, ang, L, top=top)
        c = pick(rng, pal)
        cv.leaf(x, 0.0, ang, L, sh_blade(w / L), c, H(tip), None, bend=bend, hk=0.6, sm=0.2, vein=0.0, midrib=0.25,
                light=0.15, shadow_k=0.22)
        # Dry tips: the top of the blade fades to straw.
        if tip:
            pass
    for i in range(seeds):
        x = cx + rng.uniform(-base_w, base_w) * 0.7
        ang = math.pi / 2 + rng.uniform(-0.3, 0.3)
        L = fit_len(x, 0.0, ang, rng.uniform(h_hi * 0.9, h_hi * 1.08), top=top)
        stalk = curve((x, 0.0), ang, L, rng.uniform(-0.3, 0.3), 6)
        cv.stroke(stalk, np.linspace(0.0035, 0.002, len(stalk)), H(seed_col) * 0.85)
        for f in np.linspace(0.72, 1.0, 7):
            p, a = point_on(stalk, f)
            for side in (1, -1):
                cv.leaf(p[0], p[1], a + side * 0.35, 0.02, sh_ellipse, H(seed_col), None, None, hk=0.5, sm=0.2,
                        vein=0.0, midrib=0.0, shadow_k=0.15)


def fern_frond(cv, pal, rachis="#5a3a20", edge="#4e2c16", alt="#7a7034", cx=0.5, L=0.92, lean=0.0, wmax=0.36):
    rng = cv.rng
    main = curve((cx, 0.0), math.pi / 2 + lean, L, rng.uniform(-0.45, 0.45), 10, rng, 0.03)
    cv.stroke(main, np.linspace(0.008, 0.003, len(main)), H(rachis))
    pin = []
    for f in np.linspace(0.18, 0.97, 17):
        p, a = point_on(main, f)
        for side in (1, -1):
            pl = (wmax * (1 - f) ** 0.7 + 0.03) * rng.uniform(0.85, 1.05)
            ang = a + side * rng.uniform(0.95, 1.2) * (1 - 0.25 * f)
            pin.append((p, ang, pl, side))
    for p, ang, pl, side in pin:
        pl = fit_len(p[0], p[1], ang, pl)
        c = pick(rng, pal)
        cv.leaf(p[0], p[1], ang, pl, sh_pinna, c, H(edge), H(alt), bend=-side * 0.12, hk=0.45, sm=0.25, vein=0.0,
                midrib=0.3, blotch=0.4, shadow_k=0.3)


def paint_reed(cv):
    rng = cv.rng
    stalk_c = "#8b7a4e"
    leaf_pal = [("#9c8b58", 3), ("#86804a", 2), ("#a89464", 2), ("#6e6c3c", 1)]
    plume_pal = [("#6e5248", 3), ("#86685a", 2), ("#9a8268", 2), ("#5a4440", 1)]
    stalks = []
    for i in range(9):
        x = 0.5 + rng.uniform(-0.2, 0.2)
        ang = math.pi / 2 + (0.5 - x) * 0.25 + rng.uniform(-0.05, 0.05)
        L = rng.uniform(1.45, 1.9)
        stalks.append(curve((x, 0.0), ang, L, rng.uniform(-0.12, 0.12), 10))
    # Leaves first (behind the stalks' upper parts), from nodes low on each stalk.
    for st in stalks:
        for f in (0.08, 0.2, 0.33, 0.47):
            p, a = point_on(st, f)
            side = rng.choice([-1, 1])
            ang = a + side * rng.uniform(0.18, 0.45)
            L = rng.uniform(0.45, 0.75)
            bend = -side * rng.uniform(0.15, 0.4)
            tx = p[0] + math.cos(ang) * L
            if tx < 0.04 or tx > 0.96:
                ang = a - side * 0.1
            cv.leaf(p[0], p[1], ang, L, sh_blade(0.028 / L * 1.0 * 1.0, 0.9), pick(rng, leaf_pal), H("#7a6a40"), None,
                    bend=bend * 0.5, hk=0.6, sm=0.22, vein=0.0, midrib=0.3, shadow_k=0.25)
    for st in stalks:
        cv.stroke(st, np.linspace(0.0065, 0.004, len(st)), H(stalk_c))
        # The plume: a loose drooping head of fine strands at the top.
        tip, a = point_on(st, 1.0)
        droop = rng.choice([-1, 1])
        for k in range(46):
            f = rng.uniform(0.0, 1.0)
            base = tip - np.array([math.cos(a), math.sin(a)]) * 0.22 * f
            ang = a + droop * rng.uniform(0.2, 0.9) + rng.uniform(-0.25, 0.25) + math.pi * (0.0 if rng.random() < 0.8 else 1.0) * 0
            L = rng.uniform(0.05, 0.13) * (1.1 - 0.5 * f)
            bx = base[0] + math.cos(ang) * L
            if not (0.03 < bx < 0.97):
                ang = a
            cv.leaf(base[0], base[1], ang, L, sh_blade(0.16, 0.5), pick(rng, plume_pal), None, None,
                    bend=droop * rng.uniform(0.1, 0.4), hk=0.5, sm=0.15, vein=0.0, midrib=0.0, light=0.2, shadow_k=0.2)


def paint_flowers(cv):
    rng = cv.rng
    grass(cv, [("#6a6c3a", 3), ("#8a8248", 2), ("#a49062", 2), ("#565a30", 2)], "#a8945c", 34, 0.45, 0.8,
          base_w=0.36)
    heads = []
    for i in range(9):
        x = 0.5 + rng.uniform(-0.33, 0.33)
        ang = math.pi / 2 + (0.5 - x) * 0.5 + rng.uniform(-0.1, 0.1)
        L = rng.uniform(0.55, 0.9)
        L = fit_len(x, 0.0, ang, L, top=0.9)
        st = curve((x, 0.0), ang, L, rng.uniform(-0.25, 0.25), 7)
        cv.stroke(st, np.linspace(0.0045, 0.003, len(st)), H("#5e6234"))
        for f in (0.3, 0.55):
            p, a = point_on(st, f)
            for side in (1, -1):
                cv.leaf(p[0], p[1], a + side * 0.7, 0.09, sh_dogwood, H("#5a6030"), H("#7a6a3a"), None, hk=0.4,
                        sm=0.25, vein=0.1, midrib=0.3, shadow_k=0.2)
        heads.append((point_on(st, 1.0)[0], i % 3))
    for p, kind in heads:
        if kind == 0:     # tansy: a flat-topped cluster of dull-gold buttons
            for k in range(9):
                cv.disc(p[0] + rng.uniform(-0.04, 0.04), p[1] + rng.uniform(-0.012, 0.02), rng.uniform(0.010, 0.014),
                        H(["#b8962c", "#a8862a", "#c4a23a"][k % 3]))
        elif kind == 1:   # aster: muted lilac rays round a yellow eye
            for k in range(12):
                a = k / 12 * 2 * math.pi + rng.uniform(-0.1, 0.1)
                cv.leaf(p[0], p[1], a, 0.036, sh_ellipse, H(["#9a8cb0", "#8c7ea4", "#a89ab8"][k % 3]), None, None,
                        hk=0.4, sm=0.25, vein=0.0, midrib=0.0, shadow_k=0.15)
            cv.disc(p[0], p[1], 0.011, H("#b8902c"))
        else:             # yarrow: a flat head of tiny off-white florets, gone a little brown
            for k in range(16):
                cv.disc(p[0] + rng.uniform(-0.045, 0.045), p[1] + rng.uniform(-0.01, 0.015), 0.0075,
                        H(["#d6ccb0", "#c8bca0", "#b8a888"][k % 3]))


OAK_EDGE, OAK_ALT = "#4a2a16", "#8a7a36"


def paint(name):
    c, r, w, h = CELLS[name]
    cv = Canvas(w, h, seed=sum(map(ord, name)) * 13)
    if name == "oak_rust":
        broadleaf_spray(cv, sh_oak, [("#8a4a22", 3), ("#9c5a2a", 3), ("#7a3e1e", 2), ("#a87a35", 1), ("#5e5a2a", 1)],
                        OAK_EDGE, OAK_ALT, 56, 0.13, 0.18, sides=6)
    elif name == "oak_gold":
        broadleaf_spray(cv, sh_oak, [("#a8823a", 3), ("#b08c40", 2), ("#8f6a2c", 2), ("#9c5a2a", 1), ("#6a6a30", 1)],
                        "#5a3a1a", "#9c5a2a", 56, 0.13, 0.18, sides=6)
    elif name == "oak_green":
        broadleaf_spray(cv, sh_oak, [("#3e4a26", 3), ("#4a5530", 3), ("#56602f", 2), ("#7a7a35", 1), ("#8a5a2a", 1)],
                        "#3a3a1c", "#8a7a36", 56, 0.13, 0.18, sides=6)
    elif name == "birch_gold":
        broadleaf_spray(cv, sh_birch, [("#c39a3a", 3), ("#b88c30", 3), ("#cca648", 2), ("#9a9a40", 1)],
                        "#7a5a22", "#a0a044", 48, 0.1, 0.14, twig="#3a2a24", sides=6)
    elif name == "birch_lime":
        broadleaf_spray(cv, sh_birch, [("#8e9a3e", 3), ("#a8a048", 2), ("#6e7a34", 2), ("#c09a3a", 1)],
                        "#5a5a22", "#c09a3a", 48, 0.1, 0.14, twig="#3a2a24", sides=6)
    elif name == "bush_red":
        broadleaf_spray(cv, sh_dogwood, [("#8c3322", 3), ("#a0462a", 3), ("#6e2a20", 2), ("#5e2c2c", 1), ("#8a6a30", 1)],
                        "#4a1a14", "#7a5a2a", 44, 0.11, 0.16, twig="#5a2a22", sides=6)
    elif name == "bush_brown":
        broadleaf_spray(cv, sh_hazel, [("#7a5a2e", 3), ("#8a6a34", 3), ("#6a4a26", 2), ("#9a7a3a", 2), ("#5a5a2c", 1)],
                        "#4a3018", "#9a8a40", 40, 0.12, 0.18, twig="#4e3a2a", sides=6)
    elif name == "pine_a":
        pine_spray(cv, [("#2a3a26", 3), ("#33442c", 3), ("#243020", 2), ("#3a4a30", 1)], "#4e5e38")
    elif name == "pine_b":
        pine_spray(cv, [("#263424", 3), ("#2e3e2a", 3), ("#1f2a1c", 2), ("#3a462c", 1)], "#46563a")
    elif name == "grass_dry":
        grass(cv, [("#a08c5a", 3), ("#8a7a4a", 3), ("#b09a64", 2), ("#6a6a3a", 1)], "#c0aa74", 56, 0.5, 0.95, seeds=6)
    elif name == "grass_olive":
        grass(cv, [("#5a6232", 3), ("#6a6e3a", 3), ("#4a5228", 2), ("#8a8048", 2)], "#9a8a54", 56, 0.45, 0.9, seeds=3,
              seed_col="#8a7a50")
    elif name == "fern_rust":
        fern_frond(cv, [("#8a4e24", 3), ("#9c6030", 3), ("#74401e", 2), ("#a8783a", 1)])
    elif name == "fern_olive":
        fern_frond(cv, [("#6a6a30", 3), ("#7a6a34", 2), ("#5a5e2c", 2), ("#8a5a2a", 1)], alt="#9c6030")
    elif name == "flowers":
        paint_flowers(cv)
    elif name == "reed":
        paint_reed(cv)
    return cv.finish()


def main():
    out_dir = os.path.join(HERE, "maps", NAME)
    os.makedirs(out_dir, exist_ok=True)
    C = np.zeros((N, N, 3), np.float32); A = np.zeros((N, N), np.float32)
    Nm = np.zeros((N, N, 3), np.float32); Nm[..., 2] = 1; Nm = Nm * 0.5 + 0.5
    AO = np.ones((N, N), np.float32); CV = np.full((N, N), 0.5, np.float32); SM = np.full((N, N), 0.3, np.float32)
    C[:] = tg.hexc("#5a5030")
    only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for name, (c, r, w, h) in CELLS.items():
        print("cell", name, flush=True)
        res = paint(name)
        sl = (slice(r * CELL, (r + h) * CELL), slice(c * CELL, (c + w) * CELL))
        C[sl] = res["C"]; A[sl] = res["A"]; Nm[sl] = res["N"]; AO[sl] = res["AO"]; CV[sl] = res["CV"]; SM[sl] = res["SM"]
    p = lambda tag: os.path.join(out_dir, "T_%s_%s.png" % (NAME, tag))
    tg.save_png(p("BaseColor"), np.dstack([C, A]))
    tg.save_png(p("Normal"), Nm)
    tg.save_png(p("Mask"), np.dstack([np.zeros_like(A), AO, CV, SM]))
    # Review image: the atlas over a mid grey, with cell borders.
    g = np.array([0.42, 0.44, 0.46], np.float32)
    rv = C * A[..., None] + g * (1 - A[..., None])
    rv[::CELL, :] = 0.15; rv[:, ::CELL] = 0.15
    tg.save_png(os.path.join(HERE, "previews", "nature_foliage_atlas.png"), rv)
    lay = {k: dict(cell=list(v), uv=[round(x, 6) for x in cell_uv(k)]) for k, v in CELLS.items()}
    json.dump(dict(name=NAME, size=N, cell_px=CELL, cells=lay), open(os.path.join(out_dir, NAME + ".json"), "w"), indent=1)
    print("BUILT", NAME)


if __name__ == "__main__":
    main()
