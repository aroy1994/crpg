"""Seamless texture generation for the material library (numpy; runs inside Blender's Python).

Every field is built on a periodic domain: noise lattices wrap with the tile, Worley points wrap, blurs are FFT-based
(circular) and slopes use np.roll. So every map tiles exactly, with no blending tricks at the borders.

Coordinates: U, V are fractions of the tile in [0, 1). Row 0 of every array is the BOTTOM of the image (Blender's pixel
order), so V grows upward and the saved PNGs need no flip. Heights are in metres.
"""
import math, os
import numpy as np

N = 2048


class Field:
    """The pixel grid of one tile: T metres wide (tu) and tall (tv)."""

    def __init__(self, tu, tv=None, n=N):
        self.n = n
        self.tu = float(tu); self.tv = float(tv if tv is not None else tu)
        c = (np.arange(n, dtype=np.float32) + 0.5) / n
        self.U, self.V = np.meshgrid(c, c)          # U varies along columns, V along rows (row 0 = bottom)
        self.px = self.tu / n                       # metres per pixel


# ----------------------------------------------------------------------------------------------------------------------
# Periodic noise
# ----------------------------------------------------------------------------------------------------------------------

def _fade(t):
    return t * t * t * (t * (t * 6 - 15) + 10)


def pnoise(U, V, pu, pv, seed):
    """Gradient noise that repeats every pu cells across U and pv cells across V (U, V in tile fractions). About -1..1."""
    pu = max(1, int(round(pu))); pv = max(1, int(round(pv)))
    rng = np.random.default_rng(seed)
    a = (rng.random((pv, pu)) * 2 * math.pi).astype(np.float32)
    gx, gy = np.cos(a), np.sin(a)
    x = U * pu; y = V * pv
    x0 = np.floor(x); y0 = np.floor(y)
    fx = (x - x0).astype(np.float32); fy = (y - y0).astype(np.float32)
    i0 = x0.astype(np.int64) % pu; j0 = y0.astype(np.int64) % pv
    i1 = (i0 + 1) % pu; j1 = (j0 + 1) % pv
    n00 = gx[j0, i0] * fx + gy[j0, i0] * fy
    n10 = gx[j0, i1] * (fx - 1) + gy[j0, i1] * fy
    n01 = gx[j1, i0] * fx + gy[j1, i0] * (fy - 1)
    n11 = gx[j1, i1] * (fx - 1) + gy[j1, i1] * (fy - 1)
    sx = _fade(fx); sy = _fade(fy)
    a0 = n00 + (n10 - n00) * sx; a1 = n01 + (n11 - n01) * sx
    return (a0 + (a1 - a0) * sy) * 1.41


def fbm(U, V, pu, pv, seed, octaves=4, gain=0.5, lac=2):
    """Fractal sum of periodic noise; pu, pv are the cell counts of the first octave. About -1..1."""
    s = 0.0; a = 1.0; tot = 0.0
    for o in range(octaves):
        s = s + a * pnoise(U, V, pu * lac ** o, pv * lac ** o, seed + 101 * o)
        tot += a; a *= gain
    return s / tot


def ridged(U, V, pu, pv, seed, octaves=3, gain=0.5):
    """Sharp creases where the noise crosses zero (1 on the crease)."""
    return 1 - np.abs(fbm(U, V, pu, pv, seed, octaves, gain))


def worley(f, U, V, nu, nv, seed, jitter=0.9, edge=True):
    """Periodic jittered-grid Voronoi. nu x nv cells across the tile; distances in metres.
    Returns dict: F1, F2, e (distance to the cell's border), id (int), dx, dy (pixel minus cell centre, metres),
    r (per-cell random numbers, shape (k, ny, nx) indexed by id)."""
    rng = np.random.default_rng(seed)
    jx = (rng.random((nv, nu)) * jitter + (1 - jitter) / 2).astype(np.float32)
    jy = (rng.random((nv, nu)) * jitter + (1 - jitter) / 2).astype(np.float32)
    cu = f.tu / nu; cv = f.tv / nv
    x = U * nu; y = V * nv
    ci = np.floor(x).astype(np.int64); cj = np.floor(y).astype(np.int64)
    best = np.full(x.shape, np.inf, np.float32); second = best.copy()
    bi = np.zeros(x.shape, np.int64); bj = bi.copy()
    for dj in (-1, 0, 1):
        for di in (-1, 0, 1):
            ii = ci + di; jj = cj + dj
            im = ii % nu; jm = jj % nv
            dx = (x - (ii + jx[jm, im])) * cu; dy = (y - (jj + jy[jm, im])) * cv
            d2 = dx * dx + dy * dy
            closer = d2 < best
            second = np.where(closer, best, np.minimum(second, d2))
            best = np.where(closer, d2, best)
            bi = np.where(closer, ii, bi); bj = np.where(closer, jj, bj)
    out = dict(F1=np.sqrt(best), F2=np.sqrt(second))
    bim = bi % nu; bjm = bj % nv
    ax = (bi + jx[bjm, bim]); ay = (bj + jy[bjm, bim])
    out["dx"] = (x - ax) * cu; out["dy"] = (y - ay) * cv
    out["id"] = bjm * nu + bim
    if edge:
        e = np.full(x.shape, np.inf, np.float32)
        for dj in (-2, -1, 0, 1, 2):
            for di in (-2, -1, 0, 1, 2):
                ii = bi + di; jj = bj + dj
                if di == 0 and dj == 0:
                    continue
                im = ii % nu; jm = jj % nv
                bx = (ii + jx[jm, im] - ax) * cu; by = (jj + jy[jm, im] - ay) * cv     # neighbour minus own centre
                ln = np.sqrt(bx * bx + by * by) + 1e-9
                # Distance from the pixel to the bisector between the two centres.
                d = (ln / 2) - (out["dx"] * bx + out["dy"] * by) / ln
                e2 = np.where(d < e, e, np.minimum(e2, d)) if (di, dj) != (-2, -2) else np.full(x.shape, np.inf, np.float32)
                e = np.minimum(e, d)
        out["e"] = e; out["e2"] = e2
    out["nu"], out["nv"] = nu, nv
    return out


def rounded_edge(w, r):
    """Edge distance with the cell's corners rounded off (radius r, metres): pebbles rather than polygons."""
    d1, d2 = w["e"], w["e2"]
    q1 = np.maximum(r - d1, 0); q2 = np.maximum(r - d2, 0)
    return np.where(d1 >= r, d1, r - np.sqrt(q1 * q1 + q2 * q2)).astype(np.float32)


def cell_rand(w, seed, k=4):
    """k random numbers per Worley cell, looked up per pixel: list of arrays."""
    rng = np.random.default_rng(seed + 7777)
    t = rng.random((k, w["nu"] * w["nv"])).astype(np.float32)
    return [t[i][w["id"]] for i in range(k)]


def courses(f, U, V, row_h, block_len, seed, stagger=True, mid_wrap=True, edge_clear=0.0):
    """Coursed blocks (masonry, slates, boards). row_h: list of row heights in metres summing to f.tv (a whole number of
    courses per tile, so the layout repeats exactly). block_len(rng) -> list of block lengths in metres summing to f.tu,
    one call per row; each row keeps its own offset, so the offsets repeat with the tile.
    mid_wrap: the V wrap falls through the middle of the first course instead of on a joint (a joint on the edge is
    either cut or doubled by the warps and reads as a line through the 2 x 2 repeat).
    edge_clear: metres; each row's offset is re-drawn until no vertical joint lies that close to the U wrap.
    Returns dict: row, id (unique per block), e (distance to block edge, m), lu, lv (position inside block, m),
    w, h (block size, m)."""
    rng = np.random.default_rng(seed)
    row_h = np.asarray(row_h, np.float64)
    row_h = row_h * f.tv / row_h.sum()
    cum = np.concatenate([[0.0], np.cumsum(row_h)])
    phase = row_h[0] / 2 if mid_wrap else 0.0
    vm = ((V % 1.0) * f.tv + phase) % f.tv; um = (U % 1.0) * f.tu
    row = np.clip(np.searchsorted(cum, vm, side="right") - 1, 0, len(row_h) - 1)
    lv = vm - cum[row]; h = row_h[row]
    lu = np.zeros_like(um); w = np.zeros_like(um); bid = np.zeros(um.shape, np.int64)
    for r in range(len(row_h)):
        lens = np.asarray(block_len(rng), np.float64); lens = lens * f.tu / lens.sum()
        bc = np.concatenate([[0.0], np.cumsum(lens)])
        off = rng.random() * f.tu if stagger else 0.0
        for _ in range(64):
            # Joints sit at u = bc - off (mod tu); keep them clear of the wrap column.
            ju = (bc[:-1] - off) % f.tu
            if edge_clear <= 0 or np.min(np.minimum(ju, f.tu - ju)) >= edge_clear:
                break
            off = rng.random() * f.tu
        m = row == r
        uu = (um[m] + off) % f.tu
        k = np.clip(np.searchsorted(bc, uu, side="right") - 1, 0, len(lens) - 1)
        lu[m] = uu - bc[k]; w[m] = lens[k]; bid[m] = r * 1000 + k
    e = np.minimum(np.minimum(lu, w - lu), np.minimum(lv, h - lv))
    return dict(row=row, id=bid, e=e.astype(np.float32), lu=lu.astype(np.float32), lv=lv.astype(np.float32),
                w=w.astype(np.float32), h=h.astype(np.float32))


def id_rand(ids, seed, k=4):
    """k stable random numbers (0..1) per integer id."""
    out = []
    for i in range(k):
        # splitmix64: well mixed, so neighbouring ids (blocks in a row) get unrelated values.
        with np.errstate(over="ignore"):
            z = ids.astype(np.uint64) + np.uint64(0x9E3779B97F4A7C15) * np.uint64(seed * 31 + i + 1)
            z = (z ^ (z >> np.uint64(30))) * np.uint64(0xBF58476D1CE4E5B9)
            z = (z ^ (z >> np.uint64(27))) * np.uint64(0x94D049BB133111EB)
            z = z ^ (z >> np.uint64(31))
        out.append(((z >> np.uint64(11)).astype(np.float64) / float(1 << 53)).astype(np.float32))
    return out


# ----------------------------------------------------------------------------------------------------------------------
# Small maths
# ----------------------------------------------------------------------------------------------------------------------

def sstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def hexc(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)


def ramp(t, stops):
    """Colour ramp (sRGB): stops = [(pos, '#hex'), ...]. Returns (..., 3)."""
    ps = [p for p, _ in stops]; cs = np.array([hexc(c) for _, c in stops])
    return np.stack([np.interp(t, ps, cs[:, i]).astype(np.float32) for i in range(3)], -1)


def mix(a, b, t):
    """Blend colours (or scalars); t broadcasts over channels."""
    t = np.asarray(t, np.float32)
    if np.ndim(a) == 3 or np.ndim(b) == 3:
        if t.ndim == 2:
            t = t[..., None]
    return a + (b - a) * t


def col(h, shape):
    return np.broadcast_to(hexc(h), shape + (3,)).astype(np.float32)


def tint(c, k):
    return np.clip(c * k, 0, 1)


def lum(c):
    return c[..., 0] * 0.3 + c[..., 1] * 0.59 + c[..., 2] * 0.11


def hue_shift(c, warm):
    """Painter's warm/cool push: warm > 0 pushes toward orange, < 0 toward blue, keeping value."""
    w = np.asarray(warm, np.float32)[..., None]
    return np.clip(c + w * np.array([0.06, 0.015, -0.05], np.float32), 0, 1)


# ----------------------------------------------------------------------------------------------------------------------
# Filters (all circular, so they keep the tile seamless)
# ----------------------------------------------------------------------------------------------------------------------

_GK = {}


def blur(a, sigma):
    """Gaussian blur, sigma in pixels, wrapping at the borders."""
    if sigma <= 0:
        return a
    n0, n1 = a.shape[:2]
    key = (n0, n1, round(sigma, 3))
    if key not in _GK:
        fy = np.fft.fftfreq(n0)[:, None]; fx = np.fft.rfftfreq(n1)[None, :]
        _GK[key] = np.exp(-2 * (math.pi ** 2) * sigma * sigma * (fx * fx + fy * fy))
    g = _GK[key]
    if a.ndim == 3:
        return np.stack([blur(a[..., i], sigma) for i in range(a.shape[2])], -1)
    return np.fft.irfft2(np.fft.rfft2(a) * g, s=a.shape).astype(np.float32)


def _boxk(a, k):
    """Mean over the k x k window starting at each pixel (wrapping)."""
    p = np.concatenate([a, a[:k]], 0); c = np.cumsum(p, 0, dtype=np.float64)
    c = np.concatenate([np.zeros((1,) + c.shape[1:]), c], 0)
    r = (c[k:k + a.shape[0]] - c[:a.shape[0]])
    p = np.concatenate([r, r[:, :k]], 1); c = np.cumsum(p, 1)
    c = np.concatenate([np.zeros((c.shape[0], 1) + c.shape[2:]), c], 1)
    return ((c[:, k:k + a.shape[1]] - c[:, :a.shape[1]]) / (k * k)).astype(np.float32)


def kuwahara(rgb, r=3, q=6.0):
    """Generalised (soft) Kuwahara: flattens colour into painted patches while keeping edges. Wraps."""
    k = r + 1
    L = lum(rgb)
    mc = _boxk(rgb, k); ml = _boxk(L, k); ml2 = _boxk(L * L, k)
    num = 0; den = 0
    for sy in (0, r):
        for sx in (0, r):
            m = np.roll(np.roll(mc, sy, 0), sx, 1)
            v = np.roll(np.roll(ml2 - ml * ml, sy, 0), sx, 1)
            wgt = 1.0 / (1e-4 + np.maximum(v, 0) * 400) ** q
            num = num + m * wgt[..., None]; den = den + wgt
    return (num / den[..., None]).astype(np.float32)


def slopes(h, px):
    dhdu = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * px)
    dhdv = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * px)
    return dhdu, dhdv


def normal_map(h, px, strength=1.0):
    """Tangent-space normal (OpenGL, +Y = up the image), encoded 0..1."""
    du, dv = slopes(h, px)
    nx = -du * strength; ny = -dv * strength; nz = np.ones_like(nx)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.stack([nx / ln, ny / ln, nz / ln], -1) * 0.5 + 0.5


def ao_map(h, px, radii=(0.01, 0.04, 0.15), k=1.0):
    """Ambient occlusion from height: how far each pixel sits below its surroundings, at a few radii (metres)."""
    occ = 0
    for r in radii:
        s = max(0.75, r / px)
        b = blur(h, s)
        occ = occ + np.maximum(b - h, 0) / r
    return np.exp(-k * 6.0 * occ / len(radii)).astype(np.float32)


def curvature(h, px, small=0.004, large=0.02, floor=0.001):
    """0.5 = flat, above = convex (edges), below = concave (crevices). Normalised per material, but never by less than
    `floor` metres, so a nearly smooth surface (plaster, Elder stone) does not get its faint ripples blown up into speckle."""
    lap = blur(h, max(0.75, small / px)) - blur(h, max(1.5, large / px))
    p = float(np.percentile(np.abs(lap), 97))
    print("  curvature p97 %.5f m, floor %.5f" % (p, floor))
    s = max(p, floor) + 1e-9
    return (0.5 + 0.5 * np.tanh(lap / s * 1.2)).astype(np.float32)


# ----------------------------------------------------------------------------------------------------------------------
# Output
# ----------------------------------------------------------------------------------------------------------------------

def save_png(path, arr, depth=8):
    """arr: (n, n, 1|3|4) floats 0..1, row 0 = bottom. Written raw (no colour transform)."""
    import bpy
    a = np.asarray(arr, np.float32)
    if a.ndim == 2:
        a = a[..., None]
    mode = {1: "BW", 3: "RGB", 4: "RGBA"}[a.shape[2]]
    if a.shape[2] == 1:
        a = np.concatenate([a, a, a], 2)
    if a.shape[2] == 3:
        a = np.concatenate([a, np.ones(a.shape[:2] + (1,), np.float32)], 2)
    h, w = a.shape[:2]
    img = bpy.data.images.new(os.path.basename(path), w, h, alpha=True, float_buffer=(depth == 16), is_data=True)
    img.colorspace_settings.name = "Non-Color"
    img.alpha_mode = "STRAIGHT"
    img.pixels.foreach_set(np.clip(a, 0, 1).ravel())
    img.filepath_raw = path; img.file_format = "PNG"
    if mode == "RGBA" and depth == 8:
        img.save()                       # keeps the straight alpha (the Mask's smoothness) untouched
    else:
        # RGB / grey files (no wasted alpha). The image is Non-Color, so no view transform is applied.
        sc = bpy.context.scene
        s = sc.render.image_settings
        s.file_format = "PNG"; s.color_mode = mode; s.color_depth = str(depth); s.compression = 90
        img.save_render(path, scene=sc)
    bpy.data.images.remove(img)


def downsample(a, k):
    h, w = a.shape[:2]
    return a.reshape(h // k, k, w // k, k, *a.shape[2:]).mean(axis=(1, 3))


def flat_preview(path, base, nrm, size=1024, reps=2):
    """The tile repeated 2 x 2 and lit from the upper left, so seams and repeats show at a glance."""
    n = (nrm * 2 - 1)
    L = np.array([-0.55, 0.55, 0.63], np.float32); L /= np.linalg.norm(L)
    shade = 0.30 + 0.85 * np.clip((n * L).sum(-1), 0, 1)
    lit = np.clip(base * shade[..., None], 0, 1)
    tiled = np.tile(lit, (reps, reps, 1))
    k = tiled.shape[0] // size
    save_png(path, downsample(tiled, k) if k > 1 else tiled)


def finish(name, f, h, colr, smooth, metal, out_dir, nstrength=1.0, ao_k=1.0, ao_radii=(0.01, 0.04, 0.15),
           ao_paint=0.55, cavity=0.35, edge=0.30, kuw=3, curv_r=(0.004, 0.02), curv_floor=None, extra=None):
    """Paints occlusion, crevices and worn edges into the colour, softens it into painted patches, writes the maps.
    BaseColor (sRGB), Normal (OpenGL), Mask (R metal, G AO, B curvature, A smoothness), Height (16-bit, 0..1)."""
    os.makedirs(out_dir, exist_ok=True)
    h = h.astype(np.float32)
    nrm = normal_map(h, f.px, nstrength)
    ao = ao_map(h, f.px, ao_radii, ao_k)
    cv = curvature(h, f.px, *curv_r, floor=(curv_floor if curv_floor is not None else 0.25 * f.tu / 1000))
    cav = np.clip((0.5 - cv) * 2, 0, 1); edg = np.clip((cv - 0.5) * 2, 0, 1)
    c = colr * ((1 - ao_paint * (1 - ao)) * (1 - cavity * cav))[..., None]
    # Occluded paint drifts slightly cool, lit edges slightly warm: a painter's habit.
    c = hue_shift(c, 0.25 * edg - 0.25 * (1 - ao))
    c = c + edge * edg[..., None] * (1.02 - c) * 0.45
    if kuw:
        c = kuwahara(np.clip(c, 0, 1), kuw)
    c = np.clip(c, 0, 1)
    sm = np.clip(smooth - 0.10 * (1 - ao), 0, 1)
    mt = np.clip(metal, 0, 1) * np.ones_like(h)
    files = {}
    def out(tag, arr, depth=8):
        p = os.path.join(out_dir, "T_%s_%s.png" % (name, tag)); save_png(p, arr, depth); files[tag] = p
    out("BaseColor", c)
    out("Normal", nrm)
    out("Mask", np.dstack([mt, ao, cv, sm]))
    hn = (h - h.min()) / (h.max() - h.min() + 1e-9)
    out("Height", hn, 16)
    stats = dict(
        smooth=[float(np.percentile(sm, 2)), float(np.percentile(sm, 50)), float(np.percentile(sm, 98))],
        metal=[float(np.percentile(mt, 2)), float(np.percentile(mt, 50)), float(np.percentile(mt, 98))],
        height_m=float(h.max() - h.min()),
        base_mean=[float(x) for x in c.reshape(-1, 3).mean(0)],
    )
    return files, c, nrm, stats
