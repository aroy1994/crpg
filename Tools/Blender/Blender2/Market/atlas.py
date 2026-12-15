"""Market set: the small shared detail atlas `market_detail` (1K), for the awnings and the goods.

    blender.exe --background --factory-startup --python Market/atlas.py

1024 x 1024. The top half is four awning cells (256 x 512 px each): one cell is ONE width of canvas (a dyed stripe and
a cream stripe, about 1.03 m) from the back edge (v = 0) to the front edge (v = VAL) and then the scalloped valance
(VAL .. 1) with its bound hem. The awning mesh is cut into widths, and each width maps the whole cell, so the stripes
line up with real seams. Patches are separate little cloth pieces sewn on top (their own cells), so the repeat between
widths is broken by geometry, not by the texture.

The bottom half is a grid of 128 px cells for the goods and small bits: rope, wicker, sacking, straw, heaped apples
and turnips, cabbage, clay, glaze, dyed cloth for the draper, horn panes, patches, nails, single apple/turnip skins.

Maps: BaseColor (sRGB), Normal (OpenGL), Mask (R metal, G AO, B curvature, A smoothness). No Emission: nothing here
glows (the old lantern on the tool stall had no Glow slot either). No text or letters anywhere.
"""
import sys; sys.dont_write_bytecode = True  # Blender ignores PYTHONDONTWRITEBYTECODE
import os, sys, math
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
LIB = os.path.join(os.path.dirname(HERE), "materials")
sys.path.insert(0, LIB)
import texgen as tg  # noqa: E402

N = 1024
UNIT = 128
VAL = 0.84          # awning cells: v < VAL is the roof cloth, v >= VAL the valance
# name: (col, row, cols, rows) in 128 px units; row 0 is the bottom of the image (v = 0)
CELLS = {
    "awn_red": (0, 4, 2, 4), "awn_blue": (2, 4, 2, 4), "awn_plain": (4, 4, 2, 4), "awn_green": (6, 4, 2, 4),
    "rope": (0, 3, 1, 1), "wicker": (1, 3, 1, 1), "sacking": (2, 3, 1, 1), "straw": (3, 3, 1, 1),
    "apples_heap": (4, 3, 1, 1), "turnips_heap": (5, 3, 1, 1), "cabbage": (6, 3, 1, 1), "clay": (7, 3, 1, 1),
    "clay_dark": (0, 2, 1, 1), "glaze": (1, 2, 1, 1), "cloth_red": (2, 2, 1, 1), "cloth_blue": (3, 2, 1, 1),
    "cloth_green": (4, 2, 1, 1), "cloth_ochre": (5, 2, 1, 1), "cloth_cream": (6, 2, 1, 1), "horn": (7, 2, 1, 1),
    "patch_linen": (0, 1, 1, 1), "patch_brown": (1, 1, 1, 1), "patch_blue": (2, 1, 1, 1), "nails": (3, 1, 1, 1),
    "apple": (4, 1, 1, 1), "turnip": (5, 1, 1, 1), "rope_end": (6, 1, 1, 1), "soot_tar": (7, 1, 1, 1),
}
INSET = 3 / N


def cell_uv(name):
    """(u0, v0, u1, v1) of a cell in UV space, already inset."""
    c, r, w, h = CELLS[name]
    return (c * UNIT / N + INSET, r * UNIT / N + INSET, (c + w) * UNIT / N - INSET, (r + h) * UNIT / N - INSET)


def hexc(h):
    return tg.hexc(h)


def Z3(x):
    return np.zeros(x.shape + (3,), np.float32)


def _out(c, h, sm, mt=None):
    return c, h, sm, (np.zeros_like(h) if mt is None else mt)


# ---------------------------------------------------------------------------------------------------------- awnings

AWN = {   # dyed stripe, its sun-faded colour, the cream stripe, the hem binding
    "awn_red": ("#86362b", "#a86a5c", "#cdbf9f", "#4f2a22"),
    "awn_blue": ("#3c5269", "#71808c", "#cbbf9f", "#2a3340"),
    "awn_green": ("#4a5b37", "#7b835f", "#cbbf9d", "#2e3524"),
    "awn_plain": ("#8f7b58", "#a8956f", None, "#4a3d2b"),     # tool seller: one heavy oiled canvas, no stripes
}


def awning(x, y, U, V, seed, name):
    dyed, faded, cream, hem = AWN[name]
    n_lo = tg.fbm(U, V, 4, 8, seed, 3)
    n_md = tg.fbm(U, V, 16, 32, seed + 1, 3)
    n_hi = tg.fbm(U, V, 64, 128, seed + 2, 2)
    # weave grain: threads too small to see, so a soft cross-hatched grain rather than a literal weave
    grain = 0.5 * np.sin(U * N * 2.1 + 3 * n_md) + 0.5 * np.sin(V * N * 2.1 + 3 * n_md)
    if cream is None:
        c = hexc(dyed)[None, None, :] * (0.88 + 0.14 * n_md)[..., None]
        oil = tg.sstep(0.15, 0.45, tg.fbm(U, V, 6, 10, seed + 7, 4))          # darker oiled / tarred patches
        c = tg.mix(c, hexc("#5e4f38")[None, None, :], 0.55 * oil)
        stripe = np.zeros_like(x)
    else:
        edge = 0.5 + 0.006 * tg.fbm(U, V, 2, 24, seed + 3, 2)                  # woven stripe edge, a touch uneven
        stripe = tg.sstep(edge + 0.004, edge - 0.004, x) * tg.sstep(0.0, 0.006, x)
        fade = np.clip(0.35 + 0.45 * n_lo + 0.25 * tg.sstep(0.2, VAL, y), 0, 1)   # sun on the front half
        d = tg.mix(hexc(dyed)[None, None, :], hexc(faded)[None, None, :], fade)
        cr = hexc(cream)[None, None, :] * (0.95 + 0.08 * n_md)[..., None]
        c = tg.mix(cr, d, stripe)
    c = c * (0.94 + 0.05 * grain + 0.04 * n_hi)[..., None]
    # seams where the widths are sewn together (both cell edges) and the stripe join: a doubled stitch line
    seam_d = np.minimum(np.minimum(x, 1 - x), np.abs(x - 0.5) + (0.02 if cream is None else 0.0))
    seam = tg.sstep(0.012, 0.004, seam_d)
    c = c * (1 - 0.18 * seam)[..., None]
    # water tide-marks and mildew: blotches with a slightly darker rim, more toward the back edge (rain runs off there)
    b = tg.fbm(U, V, 5, 9, seed + 4, 4) + 0.30 * tg.sstep(0.35, 0.0, y) - 0.08
    blot = tg.sstep(0.30, 0.34, b)
    rim = tg.sstep(0.03, 0.0, np.abs(b - 0.32))
    c = tg.mix(c, c * np.array([0.90, 0.88, 0.83], np.float32), 0.5 * blot)
    c = c * (1 - 0.07 * rim)[..., None]
    mild = tg.sstep(0.62, 0.72, tg.fbm(U, V, 40, 80, seed + 5, 2)) * tg.sstep(0.25, 0.0, y)
    c = tg.mix(c, hexc("#3f4234")[None, None, :], 0.45 * mild)
    # grime along the back edge where hands and rain go
    c = c * (0.80 + 0.20 * tg.sstep(0.0, 0.10, y))[..., None]
    h = 0.0006 * grain + 0.0015 * n_md + 0.0006 * seam
    # long sag creases running front to back
    crease = np.sin(x * math.pi * 6 + 2.5 * n_lo) * tg.sstep(0.05, 0.3, y) * tg.sstep(VAL, VAL - 0.15, y)
    h = h + 0.0025 * crease
    c = c * (1 + 0.05 * crease)[..., None]
    # valance: a folded-over top (stitch line at VAL) and a bound hem along the scalloped bottom (v -> 1)
    val = y >= VAL
    t = np.clip((y - VAL) / (1 - VAL), 0, 1)
    stitch = (np.abs(y - VAL - 0.012) < 0.0025) & (np.sin(x * 120) > 0)
    c = np.where(stitch[..., None], c * 0.7, c)
    bind = val & (t > 0.80)
    c = np.where(bind[..., None], hexc(hem)[None, None, :] * (0.85 + 0.2 * n_md)[..., None], c)
    c = np.where((val & (t > 0.76) & (t <= 0.80))[..., None], c * 0.75, c)
    h = h + np.where(bind, 0.0012, 0.0) - np.where(np.abs(y - VAL) < 0.004, 0.0015, 0.0)
    sm = 0.10 + 0.03 * blot
    return _out(np.clip(c, 0, 1), h, sm)


# ---------------------------------------------------------------------------------------------------------- goods

def rope(x, y, U, V, seed):
    t = (x * 6 + y * 3) % 1.0                                             # twisted strands, diagonal
    strand = np.sin(t * math.pi) ** 0.6
    fib = tg.fbm(U, V, 64, 64, seed, 2)
    c = tg.ramp(np.clip(0.3 + 0.6 * strand + 0.15 * fib, 0, 1), [(0, "#4f402a"), (0.6, "#8a7550"), (1, "#a8946a")])
    return _out(c, 0.003 * strand + 0.0004 * fib, 0.12 + 0 * x)


def rope_end(x, y, U, V, seed):
    c, h, sm, mt = rope(x, y, U, V, seed)
    return _out(c * 0.85, h, sm)


def wicker(x, y, U, V, seed):
    k = 10
    rx = x * k; ry = y * k * 1.6
    row = np.floor(ry); col = np.floor(rx)
    over = ((row + col) % 2 == 0)
    fy = ry - row; fx = rx - col
    weaver = np.sin(fy * math.pi) ** 0.5
    stake = np.sin(fx * math.pi) ** 0.5
    hgt = np.where(over, weaver * (0.6 + 0.4 * np.sin(fx * math.pi)), stake * 0.8)
    fib = tg.fbm(U, V, 48, 48, seed, 2)
    c = tg.ramp(np.clip(0.15 + 0.75 * hgt + 0.12 * fib, 0, 1), [(0, "#3a2c1c"), (0.5, "#8a6c42"), (1, "#b8975f")])
    return _out(c, 0.004 * hgt, 0.14 + 0 * x)


def sacking(x, y, U, V, seed):
    w = 0.5 + 0.25 * (np.sin(U * N * 1.4) + np.sin(V * N * 1.4))
    n = tg.fbm(U, V, 24, 24, seed, 3)
    c = tg.ramp(np.clip(0.4 + 0.35 * n + 0.2 * w, 0, 1), [(0, "#5f5038"), (0.5, "#8f7b58"), (1, "#ad9a74")])
    c = c * (0.85 + 0.15 * tg.sstep(0.0, 0.3, y))[..., None]
    return _out(c, 0.001 * w + 0.002 * n, 0.08 + 0 * x)


def straw(x, y, U, V, seed):
    s = tg.fbm(U * 6, V * 0.6, 48, 6, seed, 3)
    s2 = np.abs(np.sin((x + 0.15 * tg.fbm(U, V, 8, 8, seed + 1, 2)) * 70))
    c = tg.ramp(np.clip(0.4 + 0.4 * s + 0.3 * s2, 0, 1), [(0, "#6b5a2e"), (0.5, "#b89a55"), (1, "#dcc383")])
    return _out(c, 0.003 * s2 + 0.002 * s, 0.15 + 0 * x)


def _heap(x, y, U, V, seed, cols, k=5):
    """Packed round fruit seen from above: Worley cells shaded as domes, gaps dark."""
    rng = np.random.default_rng(seed)
    pts = np.stack([(np.arange(k * k) % k + 0.5 + rng.uniform(-0.25, 0.25, k * k)) / k,
                    (np.arange(k * k) // k + 0.5 + rng.uniform(-0.25, 0.25, k * k)) / k], -1)
    d1 = np.full(x.shape, 9.0, np.float32); d2 = np.full(x.shape, 9.0, np.float32); idx = np.zeros(x.shape, int)
    cx = np.zeros(x.shape, np.float32); cy = np.zeros(x.shape, np.float32)
    for i, (px_, py_) in enumerate(pts):
        d = np.hypot(x - px_, y - py_)
        closer = d < d1
        d2 = np.where(closer, d1, np.minimum(d2, d)); idx = np.where(closer, i, idx)
        cx = np.where(closer, x - px_, cx); cy = np.where(closer, y - py_, cy); d1 = np.where(closer, d, d1)
    r = 0.5 / k
    dome = np.sqrt(np.clip(1 - (d1 / r) ** 2, 0, 1))
    gap = tg.sstep(0.0, 0.02, d2 - d1)
    pal = np.array([hexc(c) for c in cols])
    base = pal[idx % len(pal)] * (0.9 + 0.2 * rng.random(k * k))[idx][..., None]
    mott = tg.fbm(U, V, 40, 40, seed + 1, 3)
    c = base * (0.75 + 0.25 * dome + 0.08 * mott)[..., None]
    hl = tg.sstep(0.55, 0.95, dome) * tg.sstep(0.0, -0.4 * r, cx + cy)      # soft highlight to the upper left
    c = c + 0.12 * hl[..., None]
    c = c * (0.35 + 0.65 * gap)[..., None]
    return _out(np.clip(c, 0, 1), 0.03 * dome * gap, 0.25 + 0.2 * dome)


def apples_heap(x, y, U, V, seed):
    return _heap(x, y, U, V, seed, ("#8f2f24", "#a63c26", "#b0782e", "#7a2a22", "#9a5a2a"))


def turnips_heap(x, y, U, V, seed):
    return _heap(x, y, U, V, seed, ("#d6c9a8", "#8a5a7a", "#cfc09c", "#9a6a86"), k=4)


def cabbage(x, y, U, V, seed):
    n = tg.fbm(U, V, 12, 12, seed, 3)
    ang = np.arctan2(y - 0.5, x - 0.5); r = np.hypot(x - 0.5, y - 0.5)
    veins = tg.sstep(0.06, 0.0, np.abs(np.sin(ang * 7 + 4 * r + 0.6 * n)))
    leaf = np.sin(r * 26 + 2 * n) * 0.5 + 0.5
    c = tg.ramp(np.clip(0.35 + 0.35 * leaf + 0.2 * n, 0, 1), [(0, "#3c5226"), (0.5, "#6f8a3c"), (1, "#a6b86a")])
    c = tg.mix(c, hexc("#c4cf98")[None, None, :], 0.5 * veins)
    return _out(c, 0.004 * leaf + 0.001 * veins, 0.30 + 0 * x)


def _clay(x, y, U, V, seed, a, b):
    rings = np.sin(y * 90 + 2 * tg.fbm(U, V, 4, 16, seed, 2)) * 0.5 + 0.5     # throwing rings around the pot
    n = tg.fbm(U, V, 16, 16, seed + 1, 3)
    c = tg.ramp(np.clip(0.4 + 0.3 * n + 0.15 * rings, 0, 1), [(0, a), (1, b)])
    c = c * (0.85 + 0.15 * tg.sstep(0.0, 0.25, y))[..., None]                   # darker, handled foot
    return _out(c, 0.0008 * rings + 0.001 * n, 0.18 + 0 * x)


def clay(x, y, U, V, seed):
    return _clay(x, y, U, V, seed, "#8a4a2c", "#b57048")


def clay_dark(x, y, U, V, seed):
    return _clay(x, y, U, V, seed, "#5e3a28", "#86553a")


def glaze(x, y, U, V, seed):
    n = tg.fbm(U, V, 10, 10, seed, 3)
    drip = tg.sstep(0.45, 0.35, y + 0.08 * np.sin(x * 40) * tg.fbm(U, V, 8, 8, seed + 1, 2))   # glaze stops short of the foot
    g = tg.ramp(np.clip(0.5 + 0.4 * n, 0, 1), [(0, "#33473f"), (0.6, "#557064"), (1, "#7a9384")])
    raw = tg.ramp(np.clip(0.5 + 0.4 * n, 0, 1), [(0, "#7a4a30"), (1, "#a06a48")])
    c = tg.mix(g, raw, drip)
    return _out(c, 0.0006 * n, 0.62 * (1 - drip) + 0.18 * drip)


def _cloth(x, y, U, V, seed, colr):
    n = tg.fbm(U, V, 12, 12, seed, 3)
    folds = np.abs(np.sin(y * math.pi * 3 + 0.5 * n))                          # folded edges of a stacked bolt
    weave = 0.5 + 0.25 * (np.sin(U * N * 1.9) + np.sin(V * N * 1.9))
    c = hexc(colr)[None, None, :] * (0.78 + 0.2 * folds + 0.04 * weave + 0.06 * n)[..., None]
    c = tg.hue_shift(c, 0.12 * n)
    return _out(np.clip(c, 0, 1), 0.002 * folds + 0.0003 * weave, 0.10 + 0 * x)


def cloth_red(*a):
    return _cloth(*a, "#7c2f27")


def cloth_blue(*a):
    return _cloth(*a, "#33475d")


def cloth_green(*a):
    return _cloth(*a, "#4a5a35")


def cloth_ochre(*a):
    return _cloth(*a, "#a8803a")


def cloth_cream(*a):
    return _cloth(*a, "#c2b391")


def horn(x, y, U, V, seed):
    n = tg.fbm(U, V, 8, 8, seed, 3)
    c = tg.ramp(np.clip(0.5 + 0.5 * n, 0, 1), [(0, "#5a3f1e"), (1, "#a27a40")])
    return _out(c, 0.0005 * n, 0.55 + 0 * x)


def _patch(x, y, U, V, seed, colr):
    c, h, sm, mt = _cloth(x, y * 0.3, U, V, seed, colr)
    e = np.minimum.reduce([x, 1 - x, y, 1 - y])
    stitch = (np.abs(e - 0.06) < 0.012) & (np.sin((x + y) * 90) > 0.1)
    c = np.where(stitch[..., None], c * 0.6, c)
    c = c * (0.85 + 0.15 * tg.sstep(0.0, 0.05, e))[..., None]                   # frayed, grubby edge
    return _out(c, h + 0.0008 * stitch, sm)


def patch_linen(*a):
    return _patch(*a, "#bfb08c")


def patch_brown(*a):
    return _patch(*a, "#6e5a40")


def patch_blue(*a):
    return _patch(*a, "#56677a")


def nails(x, y, U, V, seed):
    rng = np.random.default_rng(seed)
    hgt = np.zeros(x.shape, np.float32)
    for _ in range(140):
        ax, ay = rng.random(2); a = rng.random() * math.pi; L = rng.uniform(0.08, 0.16)
        bx, by = ax + L * math.cos(a), ay + L * math.sin(a)
        dx, dy = bx - ax, by - ay
        t = np.clip(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1)
        d = np.hypot(x - ax - t * dx, y - ay - t * dy)
        hgt = np.maximum(hgt, tg.sstep(0.012, 0.004, d) * (0.5 + 0.5 * rng.random()))
    n = tg.fbm(U, V, 20, 20, seed + 1, 2)
    c = tg.ramp(np.clip(0.2 + 0.6 * hgt + 0.15 * n, 0, 1), [(0, "#1a1816"), (0.6, "#4a4540"), (1, "#6e6258")])
    return _out(c, 0.003 * hgt, 0.25 + 0.15 * hgt, 0.6 * hgt)


def apple(x, y, U, V, seed):
    n = tg.fbm(U, V, 10, 10, seed, 3)
    streak = np.sin(x * 60 + 3 * n) * 0.5 + 0.5
    c = tg.ramp(np.clip(0.3 + 0.35 * streak + 0.3 * n + 0.2 * y, 0, 1), [(0, "#7a241e"), (0.6, "#a8402a"), (1, "#c09038")])
    return _out(c, 0.0004 * n, 0.40 + 0 * x)


def turnip(x, y, U, V, seed):
    n = tg.fbm(U, V, 10, 10, seed, 3)
    top = tg.sstep(0.45, 0.65, y + 0.06 * n)
    c = tg.mix(hexc("#d8ccad")[None, None, :] * (0.9 + 0.1 * n)[..., None], hexc("#8a4f78")[None, None, :], top)
    return _out(c, 0.0004 * n, 0.30 + 0 * x)


def soot_tar(x, y, U, V, seed):
    n = tg.fbm(U, V, 16, 16, seed, 3)
    c = tg.ramp(np.clip(0.5 + 0.5 * n, 0, 1), [(0, "#151311"), (1, "#3a332c")])
    return _out(c, 0.001 * n, 0.3 + 0 * x)


def build_atlas(out_dir):
    c = (np.arange(N, dtype=np.float32) + 0.5) / N
    U, V = np.meshgrid(c, c)
    base = np.full((N, N, 3), 0.5, np.float32); hgt = np.zeros((N, N), np.float32)
    sm = np.full((N, N), 0.1, np.float32); mt = np.zeros((N, N), np.float32)
    g = globals()
    for i, (name, (cc, rr, w, h)) in enumerate(CELLS.items()):
        y0, y1, x0, x1 = rr * UNIT, (rr + h) * UNIT, cc * UNIT, (cc + w) * UNIT
        uu = U[y0:y1, x0:x1]; vv = V[y0:y1, x0:x1]
        lx = (uu - x0 / N) / (w * UNIT / N); ly = (vv - y0 / N) / (h * UNIT / N)
        fn = (lambda *a, _n=name: awning(*a, _n)) if name.startswith("awn_") else g[name]
        col, hh, s, m = fn(lx, ly, uu, vv, 500 + 23 * i)
        base[y0:y1, x0:x1] = col; hgt[y0:y1, x0:x1] = hh; sm[y0:y1, x0:x1] = s; mt[y0:y1, x0:x1] = m
        print("  cell", name)
    px = 1.0 / 256          # about 256 px per metre on the awnings; the goods are smaller but read the same
    nrm = tg.normal_map(hgt, px, 1.0)
    ao = tg.ao_map(hgt, px, (0.006, 0.02), 0.6)
    cv = tg.curvature(hgt, px, 0.004, 0.016, floor=0.0006)
    base = np.clip(base * (0.78 + 0.22 * ao)[..., None], 0, 1)
    base = tg.kuwahara(base, 2)
    os.makedirs(out_dir, exist_ok=True)
    def out(tag, arr):
        tg.save_png(os.path.join(out_dir, "T_market_detail_%s.png" % tag), np.clip(arr, 0, 1))
    out("BaseColor", base); out("Normal", nrm); out("Mask", np.dstack([mt, ao, cv, sm]))
    print("BUILT market_detail")


if __name__ == "__main__":
    build_atlas(os.path.join(HERE, "maps", "market_detail"))
