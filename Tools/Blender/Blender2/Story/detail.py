"""Town set: the small shared detail atlas (1K) and the chapel's whitewash plaster.

    blender.exe --background --factory-startup --python Town/detail.py -- [atlas] [whitewash]

town_detail (1024 x 1024, 4 x 4 cells of 256 px; UVs are atlas UVs, Unity tiling 1):
leaded glass (lit and dark), painted boards (green, ox-red, blue-grey, ochre, Fennimore purple), soot, two banners
(Thorne: three white thorns on green; Fennimore: gold scales on purple), two plaques (the Compact's crossed picks under
a three-peaked mountain; the Church's seven-rayed sun ring), the Lucky Strike's sign (a gold pick striking a star, no text) and St.
Wendel's carved pick-and-wheat panel. Maps: BaseColor, Normal (OpenGL), Mask (R metal, G AO, B curvature, A smoothness)
and Emission (only the lit glass). No text or letters anywhere.

plaster_whitewash: the library's plaster_clean re-coloured to an off-white limewash (Normal, Mask and Height copied),
4 m tile like the rest of the library. Re-run after the library is rebuilt.
"""
import os, sys, math, shutil
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
LIB = os.path.join(os.path.dirname(HERE), "materials")
sys.path.insert(0, LIB)
import texgen as tg  # noqa: E402

N = 1024
CELL = 256
# name: (col, row, cols, rows); row 0 is the bottom of the image (v = 0)
CELLS = {
    "glass_lit": (0, 0, 1, 1), "glass_dark": (1, 0, 1, 1), "paint_green": (2, 0, 1, 1), "paint_red": (3, 0, 1, 1),
    "paint_blue": (0, 1, 1, 1), "soot": (1, 1, 1, 1), "banner_thorne": (2, 1, 1, 2), "banner_fennimore": (3, 1, 1, 2),
    "plaque_compact": (0, 2, 1, 1), "plaque_ray": (1, 2, 1, 1),
    "sign_pick": (0, 3, 1, 1), "carving_wendel": (1, 3, 1, 1), "paint_ochre": (2, 3, 1, 1), "paint_purple": (3, 3, 1, 1),
}
INSET = 4 / N   # UVs stay 4 px inside a cell


def cell_uv(name):
    """(u0, v0, u1, v1) of a cell in UV space, already inset."""
    c, r, w, h = CELLS[name]
    return (c * CELL / N + INSET, r * CELL / N + INSET, (c + w) * CELL / N - INSET, (r + h) * CELL / N - INSET)


# ---------------------------------------------------------------------------------------------------------------- shapes

def seg(x, y, a, b):
    ax, ay = a; bx, by = b
    dx, dy = bx - ax, by - ay
    t = np.clip(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy + 1e-12), 0, 1)
    return np.hypot(x - ax - t * dx, y - ay - t * dy)


def inside(x, y, pts):
    m = np.zeros(x.shape, bool)
    n = len(pts)
    for i in range(n):
        x0, y0 = pts[i]; x1, y1 = pts[(i + 1) % n]
        c = ((y0 > y) != (y1 > y)) & (x < (x1 - x0) * (y - y0) / (y1 - y0 + 1e-12) + x0)
        m ^= c
    return m


def soft(mask, px=1.2):
    return np.clip(tg.blur(mask.astype(np.float32), px), 0, 1)


def hexc(h):
    return tg.hexc(h)


# ---------------------------------------------------------------------------------------------------------------- cells

def boards(x, y, U, V, seed, paint, boards_n=3):
    """Vertical boards with paint worn through to grey timber at the edges and the bottom."""
    b = x * boards_n
    bid = np.floor(b); fx = b - bid
    groove = tg.sstep(0.05, 0.0, np.minimum(fx, 1 - fx))
    grain = tg.fbm(U * 1 + bid * 0.37, V, 3, 40, seed, 3)
    h = -0.004 * groove + 0.0012 * grain
    wood = tg.ramp(np.clip(0.5 + 0.5 * grain, 0, 1), [(0, "#4d463d"), (0.5, "#6e655a"), (1, "#8a8072")])
    wear_n = tg.fbm(U, V, 24, 24, seed + 1, 4) + 0.6 * (0.18 - np.minimum(fx, 1 - fx)) * 4 + 0.5 * (0.25 - y) * (y < 0.25)
    worn = tg.sstep(0.35, 0.55, wear_n)
    pc = hexc(paint)[None, None, :] * (0.88 + 0.18 * tg.fbm(U, V, 10, 10, seed + 2, 3))[..., None]
    pc = tg.hue_shift(pc, 0.15 * tg.fbm(U, V, 5, 5, seed + 3, 2))
    c = tg.mix(pc, wood, worn)
    c = c * (0.82 + 0.18 * tg.sstep(0.0, 0.35, y))[..., None]       # dirt and splash at the foot
    h = h - 0.0006 * (1 - worn)
    sm = 0.32 * (1 - worn) + 0.12 * worn
    return c, h, sm, np.zeros_like(x), np.zeros(x.shape + (3,), np.float32)


def glass(x, y, U, V, seed, lit):
    """Leaded diamond panes: lead cames raised, glass slightly uneven."""
    s = 7.0
    a = (x + y) * s; b = (x - y) * s
    da = np.abs(a - np.round(a)); db = np.abs(b - np.round(b))
    came = np.maximum(tg.sstep(0.10, 0.04, da), tg.sstep(0.10, 0.04, db))
    border = tg.sstep(0.05, 0.02, np.minimum.reduce([x, y, 1 - x, 1 - y]))
    came = np.maximum(came, border)
    wob = tg.fbm(U, V, 12, 12, seed, 3)
    if lit:
        g = tg.ramp(np.clip(0.55 + 0.35 * wob - 0.6 * ((x - 0.5) ** 2 + (y - 0.45) ** 2), 0, 1),
                    [(0, "#b86a22"), (0.5, "#e59a3e"), (1, "#ffcf7a")])
        em = g * (1 - came)[..., None]
    else:
        g = tg.ramp(np.clip(0.5 + 0.4 * wob + 0.35 * y, 0, 1), [(0, "#1e2423"), (0.6, "#33403f"), (1, "#56666a")])
        em = np.zeros(x.shape + (3,), np.float32)
    lead = tg.ramp(np.clip(0.5 + 0.5 * wob, 0, 1), [(0, "#2c2c2c"), (1, "#4a4844")])
    c = tg.mix(g, lead, came)
    h = 0.002 * came + 0.0004 * wob
    sm = 0.82 * (1 - came) + 0.30 * came
    return c, h, sm, 0.25 * came, em


def soot(x, y, U, V, seed):
    n = tg.fbm(U, V, 16, 16, seed, 4)
    c = tg.ramp(np.clip(0.5 + 0.5 * n, 0, 1), [(0, "#121110"), (1, "#2c2824")])
    return c, 0.002 * n, 0.08 + 0 * n, 0 * n, np.zeros(x.shape + (3,), np.float32)


def cloth_base(x, y, U, V, seed, field):
    weave = 0.5 + 0.25 * (np.sin(U * N * 1.6) + np.sin(V * N * 1.6))
    folds = np.sin(x * math.pi * 5 + 0.8 * tg.fbm(U, V, 3, 6, seed, 2)) * 0.5 + 0.5
    c = hexc(field)[None, None, :] * (0.82 + 0.16 * folds + 0.05 * weave)[..., None]
    c = c * (0.9 + 0.1 * tg.fbm(U, V, 8, 8, seed + 1, 3))[..., None]
    h = 0.006 * folds + 0.0003 * weave
    return c, h


def banner_thorne(x, y, U, V, seed):
    c, h = cloth_base(x, y, U, V, seed, "#2F5233")
    mask = np.zeros(x.shape, bool)
    for cx in (0.25, 0.5, 0.75):
        bend = 0.03 * (y - 0.3)
        mask |= inside(x - bend * 0, y, [(cx - 0.07, 0.30), (cx + 0.07, 0.30), (cx + 0.015, 0.60), (cx, 0.70), (cx - 0.015, 0.60)])
        # a small barb on each thorn
        mask |= inside(x, y, [(cx + 0.03, 0.42), (cx + 0.09, 0.50), (cx + 0.02, 0.47)])
    m = soft(mask)
    c = tg.mix(c, hexc("#E8E4D8")[None, None, :] * (0.92 + 0.08 * tg.fbm(U, V, 9, 9, seed + 2, 2))[..., None], m)
    edge = tg.sstep(0.035, 0.0, np.minimum.reduce([x, 1 - x, y, 1 - y]))   # hemmed border
    c = c * (1 - 0.25 * edge)[..., None]
    return c, h + 0.001 * m, 0.10 + 0 * x, 0 * x, np.zeros(x.shape + (3,), np.float32)


def banner_fennimore(x, y, U, V, seed):
    c, h = cloth_base(x, y, U, V, seed, "#4B2A57")
    d = seg(x, y, (0.5, 0.28), (0.5, 0.72))                                   # the post
    d = np.minimum(d, seg(x, y, (0.24, 0.66), (0.76, 0.66)))                  # the beam
    d = np.minimum(d, seg(x, y, (0.40, 0.28), (0.60, 0.28)))                  # the foot
    for px_ in (0.27, 0.73):                                                  # hanging cords
        d = np.minimum(d, seg(x, y, (px_, 0.66), (px_ - 0.08, 0.50)))
        d = np.minimum(d, seg(x, y, (px_, 0.66), (px_ + 0.08, 0.50)))
    m = tg.sstep(0.016, 0.008, d)
    for px_ in (0.27, 0.73):                                                  # pans
        pan = inside(x, y, [(px_ - 0.11, 0.50), (px_ + 0.11, 0.50), (px_ + 0.06, 0.45), (px_ - 0.06, 0.45)])
        m = np.maximum(m, soft(pan))
    m = np.maximum(m, soft((x - 0.5) ** 2 + (y - 0.73) ** 2 < 0.03 ** 2))
    gold = tg.ramp(np.clip(0.5 + 0.5 * tg.fbm(U, V, 10, 10, seed + 3, 2), 0, 1), [(0, "#9c7a26"), (1, "#d8b448")])
    c = tg.mix(c, gold, m)
    edge = tg.sstep(0.035, 0.0, np.minimum.reduce([x, 1 - x, y, 1 - y]))
    c = c * (1 - 0.25 * edge)[..., None]
    return c, h + 0.001 * m, 0.10 + 0.25 * m, 0.3 * m, np.zeros(x.shape + (3,), np.float32)


def plaque_compact(x, y, U, V, seed):
    base = hexc("#1B1B1B")[None, None, :] * (0.9 + 0.2 * tg.fbm(U, V, 10, 10, seed, 3))[..., None]
    mountain = inside(x, y, [(0.18, 0.56), (0.32, 0.78), (0.40, 0.68), (0.50, 0.86), (0.60, 0.68), (0.68, 0.78), (0.82, 0.56)])
    d = np.minimum(seg(x, y, (0.26, 0.18), (0.72, 0.50)), seg(x, y, (0.74, 0.18), (0.28, 0.50)))   # handles
    hm = tg.sstep(0.022, 0.012, d)
    heads = np.zeros(x.shape, np.float32)
    for (cx, cy, s) in ((0.70, 0.50, 1), (0.30, 0.50, -1)):
        # a pick head: a gently curved bar across the end of the handle
        t = np.linspace(-1, 1, 9)
        pts = [(cx + 0.13 * tt * s * 0.7 - 0.02 * tt * tt * s, cy + 0.10 * tt * 0.7 + 0.03 * (1 - tt * tt)) for tt in t]
        dd = np.full(x.shape, 9.0, np.float32)
        for a, b in zip(pts[:-1], pts[1:]):
            dd = np.minimum(dd, seg(x, y, a, b))
        heads = np.maximum(heads, tg.sstep(0.03, 0.018, dd))
    m = np.maximum.reduce([soft(mountain), hm, heads])
    grey = hexc("#7D7F7D")[None, None, :] * (0.88 + 0.22 * tg.fbm(U, V, 12, 12, seed + 1, 3))[..., None]
    c = tg.mix(base, grey, m)
    rim = tg.sstep(0.06, 0.03, np.minimum.reduce([x, 1 - x, y, 1 - y]))
    c = tg.mix(c, hexc("#3a3833")[None, None, :], rim)
    h = 0.003 * m + 0.004 * rim
    return c, h, 0.25 + 0.15 * m, 0.4 * m, np.zeros(x.shape + (3,), np.float32)


def plaque_ray(x, y, U, V, seed):
    base = hexc("#F2EFE6")[None, None, :] * (0.86 + 0.12 * tg.fbm(U, V, 10, 10, seed, 3))[..., None]
    r = np.hypot(x - 0.5, y - 0.5); ang = np.arctan2(y - 0.5, x - 0.5)
    ring = tg.sstep(0.035, 0.02, np.abs(r - 0.22))
    k = 7
    a0 = (ang - math.pi / 2) * k / (2 * math.pi)
    fa = np.abs(a0 - np.round(a0))                       # 0 on a ray's axis
    ray = (r > 0.25) & (r < 0.42) & (fa * 2 * math.pi / k * r < 0.035 * (0.42 - r) / 0.17 + 0.006)
    m = np.maximum(ring, soft(ray))
    gold = tg.ramp(np.clip(0.5 + 0.5 * tg.fbm(U, V, 14, 14, seed + 1, 2), 0, 1), [(0, "#a8832a"), (1, "#e1bf55")])
    c = tg.mix(base, gold, m)
    rim = tg.sstep(0.06, 0.03, np.minimum.reduce([x, 1 - x, y, 1 - y]))
    c = tg.mix(c, hexc("#8a7a5c")[None, None, :], rim)
    h = 0.0025 * m + 0.004 * rim
    return c, h, 0.2 + 0.35 * m, 0.75 * m, np.zeros(x.shape + (3,), np.float32)


def star(x, y, cx, cy, r_out, r_in, rot=math.pi / 2, k=5):
    pts = []
    for i in range(2 * k):
        a = rot + math.pi * i / k
        r = r_out if i % 2 == 0 else r_in
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return inside(x, y, pts)


def sign_pick(x, y, U, V, seed):
    """The Lucky Strike's sign (owner's lore, 2026-12-14): a gold pick striking a star. Painted on dark green boards
    in a dark frame, big simple shapes for the game camera, no text. The pick's handle runs up from the lower left,
    its head lies across the top of the handle, and the head's right point bites into a pale five-pointed star with
    three short sparks flying off it."""
    c, h, sm, mt, em = boards(y, x, V, U, seed, "#24302a", boards_n=3)      # boards run across the sign
    # handle: lower left up to the head (slightly thicker at the hand)
    hx0, hy0, hx1, hy1 = 0.14, 0.15, 0.42, 0.58
    th = seg(x, y, (hx0, hy0), (hx1, hy1))
    tt = np.clip(((x - hx0) * (hx1 - hx0) + (y - hy0) * (hy1 - hy0)) / ((hx1 - hx0) ** 2 + (hy1 - hy0) ** 2), 0, 1)
    handle = tg.sstep(0.044 - 0.010 * tt, 0.031 - 0.010 * tt, th)
    # head: a curved, tapering bar across the handle's top, points at (0.25, 0.72) and (0.69, 0.53)
    n = 13
    ts = np.linspace(-1, 1, n)
    hc = (hx1 + 0.005, hy1 + 0.01)
    ax_, ay_ = 0.21, -0.09                 # half-length vector of the head (to the right point)
    sag = (0.045, 0.10)                           # the head bows up and back, away from the strike
    head = np.zeros(x.shape, np.float32)
    for a, b in zip(ts[:-1], ts[1:]):
        pa = (hc[0] + ax_ * a + sag[0] * (1 - a * a) * 0.5, hc[1] + ay_ * a + sag[1] * (1 - a * a) * 0.5)
        pb = (hc[0] + ax_ * b + sag[0] * (1 - b * b) * 0.5, hc[1] + ay_ * b + sag[1] * (1 - b * b) * 0.5)
        w = 0.050 * (1 - 0.8 * abs((a + b) / 2) ** 1.5) + 0.008   # thick at the eye, sharp at the points
        head = np.maximum(head, tg.sstep(w, w - 0.012, seg(x, y, pa, pb)))
    eye = soft(((x - hc[0]) / 0.05) ** 2 + ((y - hc[1] - 0.025) / 0.05) ** 2 < 1)
    pick = np.maximum.reduce([handle, head, eye])
    # the star, struck by the head's right point
    tip = (hc[0] + ax_, hc[1] + ay_)
    scx, scy = tip[0] + 0.11, tip[1] - 0.04
    st = soft(star(x, y, scx, scy, 0.14, 0.062, rot=math.pi / 2 + 0.18), 1.0)
    sparks = np.zeros(x.shape, np.float32)
    for ang, r0, r1 in ((1.9, 0.175, 0.235), (0.95, 0.175, 0.225), (-1.2, 0.175, 0.225)):
        a0 = (scx + r0 * math.cos(ang), scy + r0 * math.sin(ang)); a1 = (scx + r1 * math.cos(ang), scy + r1 * math.sin(ang))
        sparks = np.maximum(sparks, tg.sstep(0.016, 0.008, seg(x, y, a0, a1)))
    gold = tg.ramp(np.clip(0.5 + 0.5 * tg.fbm(U, V, 12, 12, seed + 4, 2), 0, 1), [(0, "#9c7a26"), (1, "#dcb94e")])
    pale = tg.ramp(np.clip(0.5 + 0.5 * tg.fbm(U, V, 12, 12, seed + 6, 2), 0, 1), [(0, "#cfc3a0"), (1, "#f1e8c8")])
    worn = tg.sstep(0.3, 0.6, tg.fbm(U, V, 20, 20, seed + 5, 3))
    # a thin dark outline keeps the shapes apart at a distance (painted, as sign-painters do)
    shapes = np.maximum.reduce([pick, st, sparks])
    outline = np.clip(soft(tg.blur(shapes, 2.5) > 0.08, 1.0) - shapes, 0, 1)
    c = tg.mix(c, hexc("#16120d")[None, None, :], 0.7 * outline)
    c = tg.mix(c, pale, np.maximum(st, sparks) * (1 - 0.35 * worn))
    c = tg.mix(c, gold, pick * (1 - 0.5 * worn))
    m = np.maximum(pick, np.maximum(st, sparks) * 0.6)
    frame = tg.sstep(0.07, 0.05, np.minimum.reduce([x, 1 - x, y, 1 - y]))
    c = tg.mix(c, hexc("#4a3f33")[None, None, :], frame)
    return c, h + 0.001 * m + 0.004 * frame, sm + 0.15 * m, 0.5 * pick * (1 - worn), em


def carving_wendel(x, y, U, V, seed):
    """St. Wendel's emblem cut in limestone: a pick crossed with a wheat stalk, in a sunken rounded panel."""
    n = tg.fbm(U, V, 14, 14, seed, 4)
    stone = tg.ramp(np.clip(0.5 + 0.5 * n, 0, 1), [(0, "#9d9380"), (0.6, "#b8ad97"), (1, "#cdc3ad")])
    pr = np.maximum(np.abs(x - 0.5), np.abs(y - 0.5))
    panel = tg.sstep(0.44, 0.40, pr)                               # sunken field
    d_pick = seg(x, y, (0.24, 0.22), (0.74, 0.74))
    t = np.linspace(-1, 1, 9)
    pts = [(0.74 + 0.19 * tt * 0.7 + 0.03 * (1 - tt * tt), 0.74 - 0.19 * tt * 0.7 + 0.03 * (1 - tt * tt)) for tt in t]
    dd = np.full(x.shape, 9.0, np.float32)
    for a, b in zip(pts[:-1], pts[1:]):
        dd = np.minimum(dd, seg(x, y, a, b))
    pick = np.maximum(tg.sstep(0.03, 0.018, d_pick), tg.sstep(0.035, 0.02, dd))
    stalk = tg.sstep(0.018, 0.010, seg(x, y, (0.76, 0.20), (0.32, 0.70)))
    grains = np.zeros(x.shape, np.float32)
    ax, ay, bx, by = 0.76, 0.20, 0.32, 0.70                        # the stalk runs from (ax, ay) up to the ear
    L = math.hypot(bx - ax, by - ay); tx, ty = (bx - ax) / L, (by - ay) / L; nx, ny = -ty, tx
    for i in range(7):                                             # the ear: paired grains, leaning up the stalk
        t = 0.60 + i * 0.065
        cx = ax + (bx - ax) * t; cy = ay + (by - ay) * t
        for s in (-1, 1):
            gx = cx + s * 0.032 * nx; gy = cy + s * 0.032 * ny
            lx_ = (x - gx) * tx + (y - gy) * ty; ly_ = (x - gx) * nx + (y - gy) * ny
            # each grain is an ellipse tilted 30 degrees off the stalk
            ca, sa = math.cos(0.5 * s), math.sin(0.5 * s)
            ex = lx_ * ca + ly_ * sa; ey = -lx_ * sa + ly_ * ca
            grains = np.maximum(grains, soft((ex / 0.034) ** 2 + (ey / 0.017) ** 2 < 1))
    grains = np.maximum(grains, tg.sstep(0.012, 0.006, seg(x, y, (bx, by), (bx + 0.07 * tx, by + 0.07 * ty))))
    relief = np.maximum.reduce([pick, stalk, grains])
    h = -0.008 * panel + 0.010 * relief * panel + 0.0015 * n
    c = stone * (1 - 0.08 * panel + 0.06 * relief)[..., None]
    return c, h, 0.18 + 0 * x, 0 * x, np.zeros(x.shape + (3,), np.float32)


def build_atlas(out_dir):
    c = np.arange(N, dtype=np.float32) + 0.5
    U, V = np.meshgrid(c / N, c / N)
    base = np.zeros((N, N, 3), np.float32); hgt = np.zeros((N, N), np.float32)
    sm = np.zeros((N, N), np.float32); mt = np.zeros((N, N), np.float32); em = np.zeros((N, N, 3), np.float32)
    makers = {
        "glass_lit": lambda *a: glass(*a, lit=True), "glass_dark": lambda *a: glass(*a, lit=False),
        "paint_green": lambda *a: boards(*a, "#3d5a3a"), "paint_red": lambda *a: boards(*a, "#6e2f26"),
        "paint_blue": lambda *a: boards(*a, "#3c5263"), "paint_ochre": lambda *a: boards(*a, "#a7843f"),
        "paint_purple": lambda *a: boards(*a, "#4B2A57"), "soot": soot,
        "banner_thorne": banner_thorne, "banner_fennimore": banner_fennimore,
        "plaque_compact": plaque_compact, "plaque_ray": plaque_ray, "sign_pick": sign_pick,
        "carving_wendel": carving_wendel,
    }
    for i, (name, (cc, rr, w, h)) in enumerate(CELLS.items()):
        y0, y1, x0, x1 = rr * CELL, (rr + h) * CELL, cc * CELL, (cc + w) * CELL
        uu = U[y0:y1, x0:x1]; vv = V[y0:y1, x0:x1]
        lx = (uu - x0 / N) / (w * CELL / N); ly = (vv - y0 / N) / (h * CELL / N)
        col, hh, s, m, e = makers[name](lx, ly, uu, vv, 300 + 17 * i)
        base[y0:y1, x0:x1] = col; hgt[y0:y1, x0:x1] = hh; sm[y0:y1, x0:x1] = s; mt[y0:y1, x0:x1] = m
        em[y0:y1, x0:x1] = e
    px = 0.8 / CELL
    nrm = tg.normal_map(hgt, px, 1.0)
    ao = tg.ao_map(hgt, px, (0.006, 0.02), 0.6)
    cv = tg.curvature(hgt, px, 0.003, 0.012, floor=0.0005)
    base = np.clip(base * (0.75 + 0.25 * ao)[..., None], 0, 1)
    base = tg.kuwahara(base, 2)
    os.makedirs(out_dir, exist_ok=True)
    def out(tag, arr):
        tg.save_png(os.path.join(out_dir, "T_town_detail_%s.png" % tag), np.clip(arr, 0, 1))
    out("BaseColor", base); out("Normal", nrm); out("Mask", np.dstack([mt, ao, cv, sm])); out("Emission", em)
    print("BUILT town_detail")


def build_whitewash(out_dir):
    import bpy
    src = os.path.join(LIB, "maps", "plaster_clean")
    os.makedirs(out_dir, exist_ok=True)
    im = bpy.data.images.load(os.path.join(src, "T_plaster_clean_BaseColor.png"))
    im.colorspace_settings.name = "Non-Color"         # read the raw sRGB numbers
    w, h = im.size
    px = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(h, w, 4)[..., :3]
    L = tg.lum(px)
    t = np.clip((L - np.percentile(L, 2)) / (np.percentile(L, 98) - np.percentile(L, 2) + 1e-6), 0, 1)
    white = tg.ramp(t, [(0, "#bdb6a6"), (0.35, "#d6d0c2"), (0.75, "#e6e1d5"), (1, "#efebe1")])
    c = tg.mix(white, px, 0.10)                       # a trace of the ochre undercoat
    tg.save_png(os.path.join(out_dir, "T_plaster_whitewash_BaseColor.png"), np.clip(c, 0, 1))
    for tag in ("Normal", "Mask", "Height"):
        shutil.copyfile(os.path.join(src, "T_plaster_clean_%s.png" % tag), os.path.join(out_dir, "T_plaster_whitewash_%s.png" % tag))
    print("BUILT plaster_whitewash")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    args = args or ["atlas"]
    if "atlas" in args:
        build_atlas(os.path.join(HERE, "maps", "town_detail"))
    if "whitewash" in args:
        build_whitewash(os.path.join(HERE, "maps", "plaster_whitewash"))
