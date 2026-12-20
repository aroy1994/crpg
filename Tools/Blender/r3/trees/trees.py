"""Dellwood trees (QB-13): broken, gappy crowns of clumped leaf cards on a visible branch skeleton, plus a matching conifer.

blender --background --factory-startup --python trees.py -- [tree_dell_a tree_dell_b tree_dell_pine] [--norender] [--grove]

Outputs next to this script:
  fbx/<name>.fbx         LOD0..LOD2 as sibling objects <name>_LOD0.., 1 unit = 1 m, -Z forward, Y up (Blender 2 axes)
  textures/T_*.png       leaf / needle atlas (plain green, alpha), bark per tree (tiling)
  previews/<name>.png    3/4 at the game camera (50 deg down), front, side, top (gaps), 3/4 with the ochre/russet recolour
  previews/grove.png     a small wood from the game camera at play distance
  report.json            sizes (Unity order x, y up, z), tris per LOD, materials, textures
Pivot: the trunk base at the origin. Vertex colour `sway` as Blender 2: R bend, G phase per limb, B leaf flutter.
"""
import bpy, bmesh, sys, os, math, json
import numpy as np
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
TEX = os.path.join(HERE, "textures"); FBX = os.path.join(HERE, "fbx"); PREV = os.path.join(HERE, "previews")
for d in (TEX, FBX, PREV):
    os.makedirs(d, exist_ok=True)

# ----------------------------------------------------------------------------------------------- textures (numpy)

def box_blur(a, r, wrap=False):
    if r < 1:
        return a
    mode = "wrap" if wrap else "edge"
    for ax in (0, 1):
        pad = [(0, 0)] * a.ndim; pad[ax] = (r, r)
        p = np.pad(a, pad, mode=mode)
        c = np.cumsum(p, axis=ax, dtype=np.float64)
        z = [(0, 0)] * a.ndim; z[ax] = (1, 0)
        c = np.pad(c, z)
        n = a.shape[ax]
        a = (np.take(c, np.arange(2 * r + 1, 2 * r + 1 + n), axis=ax) - np.take(c, np.arange(0, n), axis=ax)) / (2 * r + 1)
    return a.astype(np.float32)


def vnoise(h, w, cy, cx, rng, wrap=True):
    """Tiling value noise: a cy x cx lattice, bilinear-smoothstep upsampled to h x w."""
    g = rng.random((cy, cx)).astype(np.float32)
    ys = np.arange(h) * cy / h; xs = np.arange(w) * cx / w
    y0 = np.floor(ys).astype(int); x0 = np.floor(xs).astype(int)
    fy = ys - y0; fx = xs - x0
    fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
    y1 = (y0 + 1) % cy; x1 = (x0 + 1) % cx
    a = g[y0][:, x0]; b = g[y0][:, x1]; c = g[y1][:, x0]; d = g[y1][:, x1]
    top = a + (b - a) * fx[None]; bot = c + (d - c) * fx[None]
    return top + (bot - top) * fy[:, None]


def bleed(rgb, alpha):
    """Colour into the transparent texels so mips keep no dark fringe."""
    m = alpha[..., None]
    acc = box_blur(rgb * m, 6); wt = box_blur(m, 6)
    fill = acc / np.maximum(wt, 1e-4)
    acc2 = box_blur(rgb * m, 24); wt2 = box_blur(m, 24)
    fill = np.where(wt > 1e-3, fill, acc2 / np.maximum(wt2, 1e-4))
    return np.where(m > 0, rgb, fill)


def save_png(path, rgba):
    h, w = rgba.shape[:2]
    im = bpy.data.images.new(os.path.basename(path), w, h, alpha=True)
    im.pixels.foreach_set(np.ascontiguousarray(rgba).astype(np.float32).ravel())   # numpy row 0 = image bottom = v 0
    im.filepath_raw = path; im.file_format = "PNG"; im.save()
    bpy.data.images.remove(im)


def seg_mask(H, W, a, b, r0, r1):
    """Pixels within a tapered capsule a->b (radius r0 -> r1); returns (ys, xs, t, d) for those in range, by bbox."""
    x0 = int(max(0, min(a[0], b[0]) - max(r0, r1) - 2)); x1 = int(min(W, max(a[0], b[0]) + max(r0, r1) + 3))
    y0 = int(max(0, min(a[1], b[1]) - max(r0, r1) - 2)); y1 = int(min(H, max(a[1], b[1]) + max(r0, r1) + 3))
    if x1 <= x0 or y1 <= y0:
        return None
    yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
    ab = np.array(b, np.float32) - np.array(a, np.float32); L2 = max(float(ab @ ab), 1e-6)
    t = np.clip(((xx - a[0]) * ab[0] + (yy - a[1]) * ab[1]) / L2, 0, 1)
    d = np.hypot(xx - (a[0] + t * ab[0]), yy - (a[1] + t * ab[1]))
    inside = d < (r0 + (r1 - r0) * t)
    return (slice(y0, y1), slice(x0, x1), inside, t, d)


def paint_line(rgb, al, a, b, r0, r1, col):
    s = seg_mask(rgb.shape[0], rgb.shape[1], a, b, r0, r1)
    if s is None:
        return
    sy, sx, ins, t, d = s
    sh = 0.8 + 0.25 * (1 - d / max(r0, 1)).clip(0, 1)
    rgb[sy, sx][ins] = (np.array(col)[None] * sh[ins][:, None])
    al[sy, sx][ins] = 1.0


def curve_pts(p0, ang, length, bend, n, rng):
    pts = [np.array(p0, np.float32)]; a = ang
    for i in range(n):
        a += bend / n + rng.normal(0, 0.06)
        pts.append(pts[-1] + length / n * np.array([math.cos(a), math.sin(a)], np.float32))
    return pts


def leaf_cell(S, rng, dark, sparse):
    """A spray of broad leaves on a twig, stem at the bottom centre (texel y up)."""
    rgb = np.zeros((S, S, 3), np.float32); al = np.zeros((S, S), np.float32)
    twig = (0.24, 0.2, 0.15)
    main = curve_pts((S * 0.5, 4), math.pi / 2 + rng.normal(0, 0.12), S * 0.82, rng.normal(0, 0.4), 8, rng)
    for i in range(len(main) - 1):
        paint_line(rgb, al, main[i], main[i + 1], 6 - 4 * i / len(main), 6 - 4 * (i + 1) / len(main), twig)
    anchors = []
    for i, p in enumerate(main[1:], 1):
        anchors.append((p, math.atan2(*(main[min(i, len(main) - 1)] - main[i - 1])[::-1])))
    sides = []
    for k in range(5):
        i = 2 + k
        if i >= len(main):
            break
        side = 1 if k % 2 else -1
        base_ang = math.atan2(*(main[i] - main[i - 1])[::-1]) + side * rng.uniform(0.5, 0.9)
        sp = curve_pts(main[i], base_ang, S * rng.uniform(0.2, 0.32), -side * 0.4, 4, rng)
        for j in range(len(sp) - 1):
            paint_line(rgb, al, sp[j], sp[j + 1], 3, 2, twig)
        sides.append(sp)
    # leaves: along the main twig and the side twigs, pointing out and forward
    spots = []
    for i in range(2, len(main)):
        d = main[i] - main[i - 1]; ang = math.atan2(d[1], d[0])
        for side in (-1, 1):
            spots.append((main[i], ang + side * rng.uniform(0.55, 1.0)))
    spots.append((main[-1], math.atan2(*(main[-1] - main[-2])[::-1])))
    for sp in sides:
        for j in range(1, len(sp)):
            d = sp[j] - sp[j - 1]; ang = math.atan2(d[1], d[0])
            spots.append((sp[j], ang + rng.choice([-1, 1]) * rng.uniform(0.4, 0.9)))
        d = sp[-1] - sp[-2]; spots.append((sp[-1], math.atan2(d[1], d[0])))
    rng.shuffle(spots)
    if sparse:
        spots = spots[: int(len(spots) * 0.62)]
    greens = [(0.25, 0.40, 0.11), (0.30, 0.44, 0.13), (0.21, 0.35, 0.10), (0.33, 0.45, 0.16)]
    for (p, ang) in spots:
        L = S * rng.uniform(0.15, 0.21); Wd = L * rng.uniform(0.42, 0.52)
        col = np.array(greens[rng.integers(len(greens))]) * rng.uniform(0.72, 1.12) * dark
        dvec = np.array([math.cos(ang), math.sin(ang)], np.float32); perp = np.array([-dvec[1], dvec[0]])
        tip = p + dvec * L
        x0 = int(max(0, min(p[0], tip[0]) - Wd)); x1 = int(min(S, max(p[0], tip[0]) + Wd + 1))
        y0 = int(max(0, min(p[1], tip[1]) - Wd)); y1 = int(min(S, max(p[1], tip[1]) + Wd + 1))
        if x1 <= x0 or y1 <= y0:
            continue
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
        rx = xx - p[0]; ry = yy - p[1]
        t = (rx * dvec[0] + ry * dvec[1]) / L; y = (rx * perp[0] + ry * perp[1])
        half = 0.5 * Wd * np.clip(np.sin(np.pi * np.clip(t, 0, 1)), 0, 1) ** 0.75 * (1 - 0.3 * t)
        ins = (t > 0.02) & (t < 1) & (np.abs(y) < half)
        yn = np.abs(y) / np.maximum(half, 1e-3)
        sh = 0.86 + 0.18 * (1 - yn) + 0.1 * (y > 0) - 0.12 * t
        sh = np.where((np.abs(y) < 1.3) & (t < 0.92), sh * 0.78, sh)          # midrib
        sh = np.where(yn > 0.86, sh * 0.82, sh)                                 # a darker rim
        sub = rgb[y0:y1, x0:x1]; sub[ins] = col[None] * sh[ins][:, None]
        al[y0:y1, x0:x1][ins] = 1.0
    return rgb, al


def needle_cell(S, rng, dark, sparse):
    """A conifer sprig: a stem with branchlets, packed with short forward-swept needles (texel y up)."""
    rgb = np.zeros((S, S, 3), np.float32); al = np.zeros((S, S), np.float32)
    stem = (0.26, 0.18, 0.12)
    main = curve_pts((S * 0.5, 4), math.pi / 2 + rng.normal(0, 0.06), S * 0.9, rng.normal(0, 0.2), 10, rng)
    branches = [main]
    for i in range(2, len(main) - 2, 1):
        if sparse and i % 2:
            continue
        for side in (-1, 1):
            if rng.random() < 0.2:
                continue
            d = main[i] - main[i - 1]
            ang = math.atan2(d[1], d[0]) + side * rng.uniform(0.75, 1.05)
            ln = S * (0.42 - 0.26 * i / len(main)) * rng.uniform(0.85, 1.15)
            branches.append(curve_pts(main[i], ang, ln, -side * 0.25, 5, rng))
    for br in branches:
        for j in range(len(br) - 1):
            paint_line(rgb, al, br[j], br[j + 1], 3.2 if br is main else 2.2, 2.6 if br is main else 1.6, stem)
    greens = [(0.16, 0.31, 0.17), (0.19, 0.36, 0.19), (0.14, 0.28, 0.16), (0.21, 0.38, 0.21)]
    for br in branches:
        total = sum(np.linalg.norm(br[j + 1] - br[j]) for j in range(len(br) - 1))
        step = 5.0 if not sparse else 7.0
        s = 0.0
        for j in range(len(br) - 1):
            a, b = br[j], br[j + 1]; seg = b - a; ln = float(np.linalg.norm(seg))
            if ln < 1e-3:
                continue
            d = seg / ln; ang = math.atan2(d[1], d[0])
            k = 0.0
            while k < ln:
                p = a + d * k
                frac = (s + k) / max(total, 1)
                nl = S * 0.085 * (1.0 - 0.4 * frac) * rng.uniform(0.85, 1.15)
                for side in (-1, 1):
                    na = ang + side * rng.uniform(0.7, 1.0)
                    q = p + nl * np.array([math.cos(na), math.sin(na)], np.float32)
                    col = np.array(greens[rng.integers(len(greens))]) * rng.uniform(0.8, 1.2) * dark * (0.9 + 0.25 * frac)
                    paint_line(rgb, al, p, q, 1.7, 1.0, tuple(col))
                k += step
            s += ln
    return rgb, al


def atlas(kind, path, seed):
    """2 x 2 cells of 512: 0 bright, 1 mid, 2 dark (inner crown), 3 sparse."""
    S = 512; rng = np.random.default_rng(seed)
    out_rgb = np.zeros((S * 2, S * 2, 3), np.float32); out_a = np.zeros((S * 2, S * 2), np.float32)
    fn = leaf_cell if kind == "leaf" else needle_cell
    for cell, (dark, sparse) in enumerate([(1.0, False), (0.84, False), (0.6, False), (0.95, True)]):
        rgb, al = fn(S, rng, dark, sparse)
        cy, cx = divmod(cell, 2)
        out_rgb[cy * S:(cy + 1) * S, cx * S:(cx + 1) * S] = rgb; out_a[cy * S:(cy + 1) * S, cx * S:(cx + 1) * S] = al
    # soften the hard pixel edges a touch, keep the cut sharp at 0.5
    a_soft = box_blur(out_a, 1)
    rgb = bleed(out_rgb, out_a)
    rgba = np.concatenate([rgb, a_soft[..., None]], -1)
    save_png(path, rgba)
    return rgba


def bark_tex(path, seed, base, crack, plates):
    S = 512; rng = np.random.default_rng(seed)
    n1 = vnoise(S, S, 6, 18, rng); n2 = vnoise(S, S, 14, 40, rng); n3 = vnoise(S, S, 48, 96, rng)
    ridge = np.abs(n1 + 0.5 * n2 - 0.75)                       # long vertical fissures
    fiss = np.clip(1 - ridge / (0.09 if not plates else 0.13), 0, 1) ** 1.6
    tone = 0.85 + 0.3 * n2 + 0.12 * (n3 - 0.5)
    col = np.array(base, np.float32)[None, None] * tone[..., None]
    col = col * (1 - fiss[..., None]) + np.array(crack, np.float32)[None, None] * fiss[..., None]
    rgba = np.concatenate([np.clip(col, 0, 1), np.ones((S, S, 1), np.float32)], -1)
    save_png(path, rgba)


def autumn_pixel(rgb, colour, shade):
    """Same as NatureAssets.AutumnPixel (the rebuild's recolour), to preview what the batch will do to the leaves."""
    luma = rgb[..., 0] * 0.3 + rgb[..., 1] * 0.59 + rgb[..., 2] * 0.11
    out = rgb.copy()
    if colour:
        light = np.clip(luma * 1.45, 0, 1)[..., None]
        dark = np.array([0.2, 0.16, 0.08] if colour == 1 else [0.17, 0.09, 0.05], np.float32)
        bright = np.array([0.56, 0.45, 0.22] if colour == 1 else [0.47, 0.27, 0.14], np.float32)
        hue = dark + (bright - dark) * light
        k = 0.22 + 0.25 * (1 - light)
        out = hue + (rgb - hue) * k
    if shade:
        g = (out[..., 0] * 0.3 + out[..., 1] * 0.59 + out[..., 2] * 0.11)[..., None]
        out = (out + (g - out) * 0.3) * 0.72
    return out

# ------------------------------------------------------------------------------------------------- geometry

class Geo:
    """Face-corner geometry for one LOD: positions, faces, and per-corner uv / normal / sway colour, per material slot."""
    def __init__(self):
        self.V = []; self.F = []; self.M = []; self.UV = []; self.N = []; self.C = []

    def add(self, verts, faces, uvs, nrms, cols, mat):
        """faces index into verts; uvs/nrms/cols are per vertex here (expanded to corners)."""
        o = len(self.V); self.V += [tuple(v) for v in verts]
        for f in faces:
            self.F.append(tuple(o + i for i in f)); self.M.append(mat)
            for i in f:
                self.UV.append(tuple(uvs[i])); self.N.append(tuple(nrms[i])); self.C.append(tuple(cols[i]))

    def tris(self):
        return sum(len(f) - 2 for f in self.F)


def frame(d):
    up = Vector((0, 0, 1)) if abs(d.z) < 0.95 else Vector((1, 0, 0))
    a = d.cross(up).normalized(); b = d.cross(a).normalized()
    return a, b


def tube(geo, pts, radii, sides, svals, phase, smax, vscale=1.0, cap=True):
    """A swept tube with parallel-transport rings; u around, v along (metres / vscale); sway R from path length."""
    n = len(pts)
    d0 = (pts[1] - pts[0]).normalized(); a, b = frame(d0)
    verts, uvs, nrms, cols = [], [], [], []
    vacc = 0.0
    for i in range(n):
        if i:
            vacc += (pts[i] - pts[i - 1]).length
        d = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
        a = (a - d * a.dot(d)).normalized(); b = d.cross(a).normalized()
        circ = 2 * math.pi * max(radii[0], 0.03)
        for j in range(sides + 1):
            t = j / sides * 2 * math.pi
            nr = a * math.cos(t) + b * math.sin(t)
            verts.append(pts[i] + nr * radii[i]); nrms.append(nr)
            uvs.append((j / sides * max(1, round(circ / 0.35)) , vacc / vscale))
            cols.append((min(1.0, (svals[i] / smax)) ** 1.3, phase, 0.0, 1.0))
    faces = []
    for i in range(n - 1):
        for j in range(sides):
            k = i * (sides + 1) + j
            faces.append((k, k + 1, k + sides + 2, k + sides + 1))
    if cap:
        tip = len(verts); last = (n - 1) * (sides + 1)
        dlast = (pts[-1] - pts[-2]).normalized()
        verts.append(pts[-1] + dlast * radii[-1] * 1.5); nrms.append(dlast); uvs.append((0.5, vacc / vscale + 0.05))
        cols.append((min(1.0, svals[-1] / smax) ** 1.3, phase, 0.0, 1.0))
        for j in range(sides):
            faces.append((last + j, last + j + 1, tip))
    geo.add(verts, faces, uvs, nrms, cols, 0)


class Branch:
    def __init__(self, pts, radii, s, level, phase):
        self.pts, self.radii, self.s, self.level, self.phase = pts, radii, s, level, phase


def path(start, d, length, nseg, rng, gravit, wobble, s0):
    pts = [start.copy()]; s = [s0]; dd = d.normalized()
    for i in range(nseg):
        dd = (dd + Vector((0, 0, gravit)) + Vector(rng.normal(0, wobble, 3))).normalized()
        pts.append(pts[-1] + dd * (length / nseg)); s.append(s[-1] + length / nseg)
    return pts, s


def at(br, t):
    """Point and direction on a branch at fraction t of its length."""
    f = t * (len(br.pts) - 1); i = min(int(f), len(br.pts) - 2); u = f - i
    p = br.pts[i].lerp(br.pts[i + 1], u)
    return p, (br.pts[i + 1] - br.pts[i]).normalized(), br.s[i] + (br.s[i + 1] - br.s[i]) * u, br.radii[i] + (br.radii[i + 1] - br.radii[i]) * u


def rot_about(v, axis, ang):
    return (Matrix.Rotation(ang, 3, axis) @ v)


def deviate(d, ang, rng):
    a, b = frame(d)
    az = rng.uniform(0, 2 * math.pi)
    side = a * math.cos(az) + b * math.sin(az)
    return (d * math.cos(ang) + side * math.sin(ang)).normalized()


class Clump:
    def __init__(self, c, r, attach, s, phase, cell_bias):
        self.c, self.r, self.attach, self.s, self.phase, self.cell_bias = c, r, attach, s, phase, cell_bias


def broadleaf(seed, H, W, sxy=1.0, sz=1.0):
    """An open broadleaf: a short bole forking into 3-5 leaning limbs, each with side branches and twigs; leaf clumps
    only on the outer twigs, so the crown is a loose cloud of masses with sky and limbs between them."""
    rng = np.random.default_rng(seed)
    S = Vector((sxy, sxy, sz))
    branches, clumps = [], []
    trunk_len = H * 0.36
    lean = Vector((rng.normal(0, 0.06), rng.normal(0, 0.06), 1)).normalized()
    pts, s = path(Vector((0, 0, 0)), lean, trunk_len, 6, rng, 0.0, 0.03, 0.0)
    r0 = 0.032 * H
    radii = [r0 * (1.0 - 0.35 * i / 6) for i in range(7)]
    radii[0] *= 1.45; radii[1] *= 1.12                                       # flared foot
    branches.append(Branch(pts, radii, s, 0, rng.random()))
    top = pts[-1]; ts = s[-1]
    nlimb = int(rng.integers(3, 5)) + 1
    az0 = rng.uniform(0, 2 * math.pi)
    for k in range(nlimb):
        leader = k == nlimb - 1
        az = az0 + k * 2 * math.pi / (nlimb - 1) + rng.normal(0, 0.35) if not leader else rng.uniform(0, 6.28)
        tilt = rng.uniform(0.55, 0.95) if not leader else rng.uniform(0.1, 0.25)
        d = Vector((math.cos(az) * math.sin(tilt), math.sin(az) * math.sin(tilt), math.cos(tilt)))
        L = H * (rng.uniform(0.38, 0.55) if not leader else rng.uniform(0.5, 0.6))
        p, sv = path(top - lean * 0.15, d, L, 6, rng, 0.07, 0.05, ts)
        rr = [r0 * 0.62 * (1 - 0.7 * i / 6) for i in range(7)]
        limb = Branch(p, rr, sv, 1, rng.random()); branches.append(limb)
        nsub = int(rng.integers(3, 5))
        for m in range(nsub):
            t = rng.uniform(0.3, 0.92)
            q, qd, qs, qr = at(limb, t)
            d2 = deviate(qd, rng.uniform(0.6, 1.0), rng)
            d2 = (d2 + Vector((0, 0, 0.15))).normalized()
            L2 = L * rng.uniform(0.38, 0.62) * (1.15 - 0.4 * t)
            p2, s2 = path(q, d2, L2, 4, rng, 0.05, 0.08, qs)
            r2 = [qr * 0.6 * (1 - 0.75 * i / 4) for i in range(5)]
            sub = Branch(p2, r2, s2, 2, limb.phase * 0.5 + rng.random() * 0.5); branches.append(sub)
            ntw = int(rng.integers(1, 4))
            for _ in range(ntw):
                t3 = rng.uniform(0.45, 0.95)
                q3, qd3, qs3, qr3 = at(sub, t3)
                d3 = deviate(qd3, rng.uniform(0.5, 0.9), rng)
                L3 = rng.uniform(0.55, 0.95) * H / 7.0
                p3, s3 = path(q3, d3, L3, 2, rng, 0.02, 0.1, qs3)
                tw = Branch(p3, [qr3 * 0.55, qr3 * 0.35, 0.008], s3, 3, sub.phase)
                branches.append(tw)
                clumps.append(Clump(p3[-1] + d3 * 0.25, rng.uniform(0.42, 0.62), p3[0], s3[-1], sub.phase, 0))
            # a clump at the sub-branch tip as well
            clumps.append(Clump(p2[-1], rng.uniform(0.5, 0.7), p2[-2], s2[-1], sub.phase, 0))
        clumps.append(Clump(p[-1], rng.uniform(0.55, 0.75), p[-2], sv[-1], limb.phase, 0))
    # break the crown: drop some clumps on one random side and some at random, so it never closes into a ball
    gap_az = rng.uniform(0, 2 * math.pi); gap_dir = Vector((math.cos(gap_az), math.sin(gap_az), 0))
    keep = []
    for c in clumps:
        side = Vector((c.c.x, c.c.y, 0))
        on_gap = side.length > 0.3 and side.normalized().dot(gap_dir) > 0.75
        if (on_gap and rng.random() < 0.75) or rng.random() < 0.2:
            continue
        keep.append(c)
    clumps = keep
    for b in branches:
        b.pts = [Vector((p.x * S.x, p.y * S.y, p.z * S.z)) for p in b.pts]
    for c in clumps:
        c.c = Vector((c.c.x * S.x, c.c.y * S.y, c.c.z * S.z)); c.attach = Vector((c.attach.x * S.x, c.attach.y * S.y, c.attach.z * S.z))
    return branches, clumps


def conifer(seed, H, W, sxy=1.0, sz=1.0):
    """A spruce/fir: a straight trunk, whorls of drooping branches that shorten toward the top, some branches and whole
    whorls missing so light shows between the tiers; a bare lower trunk with dead stubs."""
    rng = np.random.default_rng(seed)
    branches, clumps = [], []
    lean = Vector((rng.normal(0, 0.025), rng.normal(0, 0.025), 1)).normalized()
    n = 10
    pts, s = path(Vector((0, 0, 0)), lean, H * 0.97, n, rng, 0.0, 0.01, 0.0)
    r0 = 0.028 * H
    radii = [r0 * (1 - 0.92 * i / n) for i in range(n + 1)]
    radii[0] *= 1.5; radii[1] *= 1.12
    trunk = Branch(pts, radii, s, 0, rng.random()); branches.append(trunk)
    z0 = H * 0.2; R = W * 0.5 - 0.35
    z = z0; whorl = 0; gold = 2.39996
    az = rng.uniform(0, 6.28)
    # dead stubs low on the bole
    for k in range(4):
        q, qd, qs, qr = at(trunk, rng.uniform(0.06, 0.18))
        d = Vector((math.cos(az + k * 1.7), math.sin(az + k * 1.7), rng.uniform(-0.3, 0.1))).normalized()
        p2, s2 = path(q, d, rng.uniform(0.3, 0.6), 2, rng, -0.05, 0.05, qs)
        branches.append(Branch(p2, [qr * 0.25, qr * 0.15, 0.01], s2, 2, rng.random()))
    while z < H * 0.93:
        t = (z - z0) / (H * 0.93 - z0)
        nb = int(rng.integers(4, 7)) if t < 0.8 else 3
        sparse_whorl = rng.random() < 0.22
        for k in range(nb):
            if rng.random() < (0.5 if sparse_whorl else 0.14):
                continue
            a = az + k * 2 * math.pi / nb + rng.normal(0, 0.25)
            L = R * (1 - t) ** 0.85 * rng.uniform(0.7, 1.12) + 0.25
            q, qd, qs, qr = at(trunk, z / (H * 0.97))
            up = 0.25 - 0.35 * (1 - t)
            d = Vector((math.cos(a), math.sin(a), up)).normalized()
            p2, s2 = path(q, d, L, 4, rng, -0.09 * (1 - t) - 0.02, 0.05, qs)
            rr = [max(0.012, qr * 0.32) * (1 - 0.75 * i / 4) for i in range(5)]
            br = Branch(p2, rr, s2, 1, rng.random()); branches.append(br)
            # sprays along the branch's outer two-thirds
            m = max(2, int(L / 0.42))
            for i in range(m):
                tt = 0.3 + 0.7 * (i + 0.5) / m
                cp, cd, cs, cr = at(br, tt)
                clumps.append(Clump(cp, 0.35 + 0.25 * (1 - t), cp - cd * 0.2, cs, br.phase, 1))
        az += gold
        z += rng.uniform(0.5, 0.7) * (1 - 0.3 * t)
        whorl += 1
    tip, td, ts, tr = at(trunk, 1.0)
    clumps.append(Clump(tip - td * 0.25, 0.3, tip - td * 0.6, ts, trunk.phase, 2))
    for b in branches:
        b.pts = [Vector((p.x * sxy, p.y * sxy, p.z * sz)) for p in b.pts]
    for c in clumps:
        c.c = Vector((c.c.x * sxy, c.c.y * sxy, c.c.z * sz)); c.attach = Vector((c.attach.x * sxy, c.attach.y * sxy, c.attach.z * sz))
    return branches, clumps


def make_cards(clumps, rng, kind, centre, radii_e, smax):
    """Each clump becomes a few folded alpha cards. Returns a list of cards: (corners(6), uvs(6), normals(6), cols(6))."""
    cards = []
    for ci, c in enumerate(clumps):
        if kind == "leaf":
            n = int(rng.integers(5, 8))
        else:
            n = 3 if (c.cell_bias != 1 or rng.random() < 0.45) else 2      # the hanging spray on under half the sprays
        rel = Vector(((c.c.x - centre.x) / radii_e.x, (c.c.y - centre.y) / radii_e.y, (c.c.z - centre.z) / radii_e.z))
        outer = min(1.0, rel.length)
        for k in range(n):
            if kind == "leaf":
                cp = c.c + Vector(rng.normal(0, c.r * 0.45, 3))
                out = (cp - centre); out = Vector((out.x / radii_e.x, out.y / radii_e.y, out.z / radii_e.z)).normalized()
                nrm = (out * 0.6 + Vector(rng.normal(0, 1, 3)).normalized()).normalized()
                spine = (cp - c.attach); spine = (spine - nrm * spine.dot(nrm))
                if spine.length < 1e-3:
                    spine = frame(nrm)[0]
                spine = rot_about(spine.normalized(), nrm, rng.normal(0, 0.6))
                spine = (spine + Vector((0, 0, -0.25))); spine = (spine - nrm * spine.dot(nrm)).normalized()
                w = rng.uniform(1.0, 1.3); h = w * rng.uniform(0.95, 1.15)
                base = cp - spine * h * 0.5
                if outer < 0.55 or cp.z < centre.z - radii_e.z * 0.45:
                    cell = 2
                else:
                    cell = int(rng.choice([0, 0, 1, 3]))
            else:
                # conifer: sprays laid along the branch, near-flat, tilted, drooping toward the tip
                axis = (c.c - c.attach).normalized()
                side = axis.cross(Vector((0, 0, 1)))
                side = side.normalized() if side.length > 1e-3 else Vector((1, 0, 0))
                if c.cell_bias == 2:      # the leader: crossed upright cards
                    nrm = rot_about(Vector((1, 0, 0)), Vector((0, 0, 1)), k * math.pi / 3)
                    spine = Vector((0, 0, 1)); w = 0.38; h = 0.8; base = c.c - spine * 0.3
                else:
                    if k == 0:
                        spine = axis
                    elif k == 1:
                        spine = (axis + side * rng.choice([-1, 1]) * rng.uniform(0.5, 0.9)).normalized()
                    else:
                        spine = (axis * 0.6 + Vector((0, 0, -0.8))).normalized()          # a spray hanging below the branch
                    spine = (spine + Vector((0, 0, -0.22))).normalized()
                    nrm = spine.cross(spine.cross(Vector((0, 0, 1)))).normalized() * -1
                    nrm = rot_about(nrm, spine, rng.normal(0, 0.35))
                    if nrm.z < 0:
                        nrm = -nrm
                    w = rng.uniform(0.85, 1.1); h = w * rng.uniform(1.2, 1.5)
                    base = c.c - spine * h * 0.25
                cell = 2 if (Vector((c.c.x, c.c.y, 0)).length < radii_e.x * 0.35 or rng.random() < 0.2) else int(rng.choice([0, 1, 1, 3]))
            side = nrm.cross(spine).normalized()
            fold = 0.12 * w
            rows = [base, base + spine * h]
            corners, uvs, cols = [], [], []
            cx, cy = (cell % 2) * 0.5, (cell // 2) * 0.5
            # texel rows: cell row 0 is the top half of the image in numpy, i.e. v 0.5..1 in UV
            v0 = cy * 0.5; v1 = v0 + 0.5
            for r, row in enumerate(rows):
                for col in (-1, 0, 1):
                    p = row + side * (w * 0.5 * col) + nrm * (fold if col == 0 else 0)
                    corners.append(p)
                    uvs.append((cx + 0.25 + 0.25 * col * 0.98, v0 + (v1 - v0) * (0.01 + 0.98 * r)))
                    bend = min(1.0, (c.s + 0.3 * r) / smax) ** 1.3
                    cols.append((bend, c.phase, float(r) * (0.6 + 0.4 * abs(col)), 1.0))
            nrms = []
            for p in corners:
                o = (p - centre); o = Vector((o.x / radii_e.x, o.y / radii_e.y, o.z / radii_e.z))
                if kind != "leaf":
                    o = Vector((o.x, o.y, max(0.25, o.z + 0.4)))
                nrms.append((nrm * 0.3 + o.normalized() * 0.7).normalized())
            cards.append((ci, corners, uvs, nrms, cols))
    return cards


def card_faces():
    return [(0, 3, 4, 1), (1, 4, 5, 2)]          # face normal = nrm, the side the bent normals lean to


def build_lods(name, kind, seed, H, W):
    gen = broadleaf if kind == "leaf" else conifer
    # first pass to measure, second pass scaled to the target height and spread (cards keep their size)
    sxy, sz = 1.0, 1.0
    for it in range(3):
        branches, clumps = gen(seed, H, W, sxy, sz)
        pts = [p for b in branches for p in b.pts] + [c.c + Vector((c.r, c.r, c.r)) for c in clumps] + [c.c - Vector((c.r, c.r, c.r)) for c in clumps]
        xs = [p.x for p in pts]; ys = [p.y for p in pts]; zs = [p.z for p in pts]
        span = max(max(xs) - min(xs), max(ys) - min(ys)) + 0.6; top = max(zs) + 0.4
        sxy *= W / span; sz *= H / top
    smax = max(b.s[-1] for b in branches)
    lo = Vector((min(xs), min(ys), 0)); hi = Vector((max(xs), max(ys), max(zs)))
    cc = [c.c for c in clumps]
    centre = Vector((sum(p.x for p in cc) / len(cc), sum(p.y for p in cc) / len(cc), sum(p.z for p in cc) / len(cc)))
    if kind != "leaf":
        centre = Vector((0, 0, H * 0.45))
    radii_e = Vector((max(0.5, (hi.x - lo.x) / 2), max(0.5, (hi.y - lo.y) / 2), max(0.8, (hi.z - min(c.c.z for c in clumps)) / 2)))
    rng = np.random.default_rng(seed + 1)
    cards = make_cards(clumps, rng, kind, centre, radii_e, smax)
    lods = []
    order = np.random.default_rng(seed + 2).permutation(len(cards))
    for lvl in range(3):
        g = Geo()
        for b in branches:
            if lvl == 0:
                sides = {0: 7, 1: 5, 2: 4, 3: 3}[b.level]
            elif lvl == 1:
                if b.level >= 3:
                    continue
                sides = {0: 6, 1: 4, 2: 3}[b.level]
            else:
                if b.level >= (2 if kind == "leaf" else 2):
                    continue
                if kind != "leaf" and b.level == 1 and (b.s[-1] - b.s[0]) < 1.0:
                    continue
                sides = {0: 5, 1: 3}[b.level]
            pts, radii, sv = b.pts, b.radii, b.s
            if lvl and len(pts) > 3:
                idx = list(range(0, len(pts), 2)); idx[-1] = len(pts) - 1
                if idx[-2] == idx[-1]:
                    idx.pop(-2)
                pts = [pts[i] for i in idx]; radii = [radii[i] for i in idx]; sv = [sv[i] for i in idx]
            tube(g, pts, radii, sides, sv, b.phase, smax, vscale=1.2, cap=b.level >= 1)
        frac, grow = (1.0, 1.0) if lvl == 0 else ((0.55, 1.3) if lvl == 1 else (0.3, 1.75))
        chosen = sorted(order[: int(len(cards) * frac)])
        for i in chosen:
            ci, corners, uvs, nrms, cols = cards[i]
            mid = sum(corners, Vector()) / 6
            cs = [mid + (p - mid) * grow for p in corners]
            g.add(cs, card_faces(), uvs, nrms, cols, 1)
        lods.append(g)
    return lods, dict(cards=len(cards), clumps=len(clumps), branches=len(branches))

# ------------------------------------------------------------------------------------------------- Blender objects

def image(path):
    for im in bpy.data.images:
        if im.filepath == path:
            return im
    return bpy.data.images.load(path)


def material(mname, tex, alpha):
    m = bpy.data.materials.get(mname) or bpy.data.materials.new(mname)
    m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
    ti = nt.nodes.new("ShaderNodeTexImage"); ti.image = image(tex)
    nt.links.new(ti.outputs["Color"], bs.inputs["Base Color"])
    bs.inputs["Roughness"].default_value = 0.85 if alpha else 0.9
    if alpha:
        cmp = nt.nodes.new("ShaderNodeMath"); cmp.operation = "GREATER_THAN"; cmp.inputs[1].default_value = 0.5
        nt.links.new(ti.outputs["Alpha"], cmp.inputs[0]); nt.links.new(cmp.outputs[0], bs.inputs["Alpha"])
        # thin leaves let light through: a little translucence reads as a lit crown rather than a dark shell
        tr = nt.nodes.new("ShaderNodeBsdfTranslucent"); nt.links.new(ti.outputs["Color"], tr.inputs["Color"])
        mix = nt.nodes.new("ShaderNodeMixShader"); mix.inputs[0].default_value = 0.35
        nt.links.new(bs.outputs["BSDF"], mix.inputs[1]); nt.links.new(tr.outputs["BSDF"], mix.inputs[2])
        tp = nt.nodes.new("ShaderNodeBsdfTransparent"); m2 = nt.nodes.new("ShaderNodeMixShader")
        nt.links.new(cmp.outputs[0], m2.inputs[0]); nt.links.new(tp.outputs["BSDF"], m2.inputs[1]); nt.links.new(mix.outputs[0], m2.inputs[2])
        nt.links.new(m2.outputs[0], out.inputs["Surface"])
        return m
    nt.links.new(bs.outputs["BSDF"], out.inputs["Surface"])
    return m


def to_object(oname, g, mats):
    me = bpy.data.meshes.new(oname)
    me.from_pydata(g.V, [], g.F)
    me.update()
    me.polygons.foreach_set("material_index", g.M)
    me.polygons.foreach_set("use_smooth", [True] * len(g.F))
    uv = me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv", [c for t in g.UV for c in t])
    ca = me.color_attributes.new("sway", "FLOAT_COLOR", "CORNER"); ca.data.foreach_set("color", [c for t in g.C for c in t])
    me.normals_split_custom_set(g.N)
    for m in mats:
        me.materials.append(m)
    ob = bpy.data.objects.new(oname, me); bpy.context.scene.collection.objects.link(ob)
    return ob


def export(objs, path):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_tspace=True, add_leaf_bones=False,
                             bake_anim=False, path_mode="STRIP", embed_textures=False, colors_type="LINEAR",
                             prioritize_active_color=True)

# ------------------------------------------------------------------------------------------------- previews

def scene_setup():
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.use_denoising = True
    sc.cycles.transparent_max_bounces = 64; sc.cycles.max_bounces = 6
    sc.view_settings.view_transform = "Standard"
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.62, 0.66, 0.72, 1); bg.inputs[1].default_value = 1.3
    sun = bpy.data.lights.new("sun", "SUN"); sun.energy = 3.2; sun.angle = math.radians(3)
    so = bpy.data.objects.new("sun", sun); sc.collection.objects.link(so)
    so.rotation_euler = (math.radians(48), math.radians(12), math.radians(-35))
    gm = bpy.data.materials.new("ground"); gm.use_nodes = True
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.32, 0.3, 0.22, 1)
    bpy.ops.mesh.primitive_plane_add(size=80); gr = bpy.context.active_object; gr.name = "ground"; gr.data.materials.append(gm)
    fm = bpy.data.materials.new("figure"); fm.use_nodes = True
    fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.75, 0.72, 0.66, 1)
    bpy.ops.mesh.primitive_cube_add(size=1); fig = bpy.context.active_object; fig.name = "figure_1.8m"
    fig.scale = (0.45, 0.28, 1.8); fig.location = (0, 0, 0.9); fig.data.materials.append(fm)
    cam_d = bpy.data.cameras.new("cam"); cam = bpy.data.objects.new("cam", cam_d); sc.collection.objects.link(cam); sc.camera = cam
    return sc, cam, fig


def shoot(sc, cam, target, size, pitch, yaw, res, out, ortho=True, dist=60):
    cam.data.type = "ORTHO" if ortho else "PERSP"
    pr, yr = math.radians(pitch), math.radians(yaw)
    d = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))

    cam.location = target + d * dist
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = max(size, 0.1); cam.data.clip_end = 400
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.filepath = out
    bpy.ops.render.render(write_still=True)
    return out


def load_px(p):
    im = bpy.data.images.load(p); w, h = im.size
    a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im)
    return a.reshape(h, w, 4)


def preview(name, lod0, H, W, leaf_png, kind):
    sc, cam, fig = scene_setup_cached()
    fig.location = (W * 0.5 + 0.8, -0.5, 0.9)
    for o in bpy.data.objects:
        if o.type == "MESH" and o.name not in ("ground", "figure_1.8m"):
            o.hide_render = o is not lod0
    tgt = Vector((W * 0.12, 0, H * 0.48)); size = max(H, W + 1.6) * 1.12
    res = (560, 560); shots = []
    tmp = os.path.join(PREV, "_tmp_%d.png")
    shots.append(shoot(sc, cam, tgt, size, 50, 35, res, tmp % 0))
    shots.append(shoot(sc, cam, tgt, size, 0.01, 0, res, tmp % 1))
    shots.append(shoot(sc, cam, tgt, size, 0.01, 90, res, tmp % 2))
    fig.hide_render = True
    shots.append(shoot(sc, cam, Vector((0, 0, H * 0.5)), max(W, 3) * 1.25, 89.9, 0, res, tmp % 3))
    fig.hide_render = False
    if kind == "leaf":
        fm = lod0.data.materials[1]; ti = [n for n in fm.node_tree.nodes if n.type == "TEX_IMAGE"][0]; orig = ti.image
        ti.image = image(autumn_png(leaf_png, 2, False))
        shots.append(shoot(sc, cam, tgt, size, 50, 35, res, tmp % 4))
        ti.image = image(autumn_png(leaf_png, 1, True))
        shots.append(shoot(sc, cam, tgt, size, 50, 215, res, tmp % 5))
        ti.image = orig
    else:
        shots.append(shoot(sc, cam, tgt, size, 50, 215, res, tmp % 4))
    imgs = [load_px(p) for p in shots]
    sheet = np.concatenate(imgs, 1)
    o = bpy.data.images.new("sheet", sheet.shape[1], sheet.shape[0], alpha=False)
    o.pixels.foreach_set(sheet.ravel()); o.filepath_raw = os.path.join(PREV, name + ".png"); o.file_format = "PNG"; o.save()
    bpy.data.images.remove(o)
    for p in shots:
        os.remove(p)


_SC = []
def scene_setup_cached():
    if not _SC:
        _SC.extend(scene_setup())
    return _SC


def autumn_png(src, colour, shade):
    out = os.path.join(TEX, "_preview_%s_%d%d.png" % (os.path.splitext(os.path.basename(src))[0], colour, int(shade)))
    if not os.path.exists(out):
        px = load_px(src)
        px[..., :3] = np.flipud(autumn_pixel(np.flipud(px[..., :3]), colour, shade))
        o = bpy.data.images.new("au", px.shape[1], px.shape[0], alpha=True)
        o.pixels.foreach_set(px.ravel()); o.filepath_raw = out; o.file_format = "PNG"; o.save(); bpy.data.images.remove(o)
    return out


def grove(objs_by_name, leaf_png):
    """A few of each from the game camera at play distance, mixed colours, to judge the read at game distance."""
    sc, cam, fig = scene_setup_cached()
    for o in bpy.data.objects:
        if o.type == "MESH" and o.name not in ("ground", "figure_1.8m"):
            o.hide_render = True
    rng = np.random.default_rng(3)
    layout = [("tree_dell_b", (0, 0), 0), ("tree_dell_a", (5.5, 3), 1), ("tree_dell_pine", (-5, 4), 0), ("tree_dell_a", (-3, -5), 2),
              ("tree_dell_b", (7, -5), 2), ("tree_dell_pine", (1, 9), 0), ("tree_dell_a", (11, 6), 1), ("tree_dell_pine", (-10, -2), 0),
              ("tree_dell_b", (-9, 9), 1)]
    mats = {}
    made = []
    for nm, (x, y), col in layout:
        src = objs_by_name.get(nm)
        if src is None:
            continue
        o = src.copy(); o.data = src.data.copy(); sc.collection.objects.link(o); o.hide_render = False
        o.location = (x, y, 0); o.rotation_euler = (0, 0, rng.uniform(0, 6.28)); s = rng.uniform(0.9, 1.1); o.scale = (s, s, s)
        if nm != "tree_dell_pine" and col:
            key = (src.data.materials[1].name, col)
            if key not in mats:
                m = src.data.materials[1].copy(); ti = [n for n in m.node_tree.nodes if n.type == "TEX_IMAGE"][0]
                ti.image = image(autumn_png(leaf_png, col, False)); mats[key] = m
            o.data.materials[1] = mats[key]
        made.append(o)
    fig.location = (2.5, -7, 0.9)
    cam.data.lens = 35
    shoot(sc, cam, Vector((1, 1, 2.5)), 0, 50, 35, (1280, 720), os.path.join(PREV, "grove.png"), ortho=False, dist=34)
    # bring the camera to play distance: about 30 m from the target
    for o in made:
        bpy.data.objects.remove(o, do_unlink=True)


TREES = {
    # name: kind, seed, height, crown width — sizes from the Blender 2 trees they stand in for (tree_a 5.9 m, tree_b 8.0 m, tree_c 6.9 m)
    "tree_dell_a": ("leaf", 11, 6.2, 4.4),
    "tree_dell_b": ("leaf", 23, 8.0, 5.8),
    "tree_dell_pine": ("needle", 37, 7.6, 3.7),
}


def main():
    names = [a for a in ARGS if a in TREES] or list(TREES)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    leaf_png = os.path.join(TEX, "T_tree_dell_leaves.png"); needle_png = os.path.join(TEX, "T_tree_dell_pine_needles.png")
    if not os.path.exists(leaf_png) or "--tex" in ARGS:
        atlas("leaf", leaf_png, 5)
    if not os.path.exists(needle_png) or "--tex" in ARGS:
        atlas("needle", needle_png, 6)
    bark = {"tree_dell_a": ((0.36, 0.33, 0.28), (0.12, 0.1, 0.08), False),
            "tree_dell_b": ((0.33, 0.29, 0.24), (0.1, 0.08, 0.06), False),
            "tree_dell_pine": ((0.34, 0.25, 0.19), (0.12, 0.08, 0.06), True)}
    report_path = os.path.join(HERE, "report.json")
    report = json.load(open(report_path)) if os.path.exists(report_path) else {}
    lod0s = {}
    for nm in names:
        kind, seed, H, W = TREES[nm]
        bark_png = os.path.join(TEX, "T_%s_bark.png" % nm)
        bark_tex(bark_png, seed, *bark[nm])
        lods, info = build_lods(nm, kind, seed, H, W)
        fol_name = nm + ("_needles" if kind == "needle" else "_foliage")
        mats = [material(nm + "_bark", bark_png, False), material(fol_name, leaf_png if kind == "leaf" else needle_png, True)]
        objs = [to_object("%s_LOD%d" % (nm, i), g, mats) for i, g in enumerate(lods)]
        export(objs, os.path.join(FBX, nm + ".fbx"))
        o = objs[0]
        xs = [v.co.x for v in o.data.vertices]; ys = [v.co.y for v in o.data.vertices]; zs = [v.co.z for v in o.data.vertices]
        report[nm] = dict(kind="broadleaf" if kind == "leaf" else "conifer",
                          size_unity_xyz=[round(max(xs) - min(xs), 2), round(max(zs), 2), round(max(ys) - min(ys), 2)],
                          tris=[g.tris() for g in lods], materials=[m.name for m in mats],
                          textures=[os.path.basename(bark_png), os.path.basename(leaf_png if kind == "leaf" else needle_png)], **info)
        print("TREE", nm, report[nm])
        for x in objs[1:]:
            x.hide_render = True
        lod0s[nm] = o
        if "--norender" not in ARGS:
            preview(nm, o, H, W, leaf_png if kind == "leaf" else needle_png, kind)
        for x in objs:
            x.hide_render = True
    json.dump(report, open(report_path, "w"), indent=1)
    if "--grove" in ARGS:
        grove(lod0s, leaf_png)


if "--lib" not in ARGS:
    main()
