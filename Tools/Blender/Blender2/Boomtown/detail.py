"""Boomtown set: the small shared detail atlas (1K), `boomtown_detail` (and `boomtown_glow`, the same maps + Emission).

    blender.exe --background --factory-startup --python Boomtown/detail.py

1024 x 1024, 4 x 4 cells of 256 px; atlas UVs, Unity tiling 1. Cells: a shack window of four small panes in a raw
frame (lit and dark), the blank signboard (lime-washed boards, no text), log bark and sawn end grain (firewood),
hemp rope (twist runs along U, so long ropes are cut into short lengths each mapped onto the cell), soot, and a plain
iron sheave face (spokes are modelled; this is the rim's tread). Maps: BaseColor, Normal (OpenGL), Mask (R metal,
G AO, B curvature, A smoothness) and Emission (only the lit window). No text or letters anywhere.
Copied in pattern from Town/detail.py (glass, boards); nothing in Town is edited.
"""
import os, sys, math
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
LIB = os.path.join(os.path.dirname(HERE), "materials")
sys.path.insert(0, LIB)
import texgen as tg  # noqa: E402

N = 1024
CELL = 256
# name: (col, row, cols, rows); row 0 is the bottom of the image (v = 0)
CELLS = {
    "glass_lit": (0, 0, 1, 1), "glass_dark": (1, 0, 1, 1), "sign_blank": (2, 0, 2, 1),
    "bark": (0, 1, 1, 1), "end_grain": (1, 1, 1, 1), "rope": (2, 1, 1, 1), "soot": (3, 1, 1, 1),
    "boards_dark": (0, 2, 1, 1), "sack": (1, 2, 1, 1),
}
INSET = 4 / N


def cell_uv(name):
    """(u0, v0, u1, v1) of a cell in UV space, already inset."""
    c, r, w, h = CELLS[name]
    return (c * CELL / N + INSET, r * CELL / N + INSET, (c + w) * CELL / N - INSET, (r + h) * CELL / N - INSET)


def _z(x):
    return np.zeros(x.shape + (3,), np.float32)


def window(x, y, U, V, seed, lit):
    """Four small panes in a raw pine sash: thin cheap glass, a bit uneven, dusty at the corners."""
    bar = 0.06
    frame = np.minimum.reduce([x, y, 1 - x, 1 - y])
    sash = np.maximum(tg.sstep(bar * 1.4, bar * 1.1, frame),
                      np.maximum(tg.sstep(bar * 0.6, bar * 0.35, np.abs(x - 0.5)), tg.sstep(bar * 0.6, bar * 0.35, np.abs(y - 0.5))))
    wob = tg.fbm(U, V, 12, 12, seed, 3)
    px = np.minimum(np.abs(x - 0.5), np.minimum(x, 1 - x)); py = np.minimum(np.abs(y - 0.5), np.minimum(y, 1 - y))
    corner = tg.sstep(0.12, 0.0, np.minimum(px, py) + 0.4 * np.maximum(px, py))       # dust in the pane corners
    if lit:
        g = tg.ramp(np.clip(0.55 + 0.3 * wob - 0.5 * ((x - 0.5) ** 2 + (y - 0.4) ** 2), 0, 1),
                    [(0, "#a85e1e"), (0.5, "#dd923a"), (1, "#ffc874")])
        g = g * (1 - 0.35 * corner)[..., None]
        em = g * (1 - sash)[..., None] * (1 - 0.5 * corner)[..., None]
    else:
        g = tg.ramp(np.clip(0.45 + 0.35 * wob + 0.3 * y, 0, 1), [(0, "#1b201f"), (0.6, "#2d3735"), (1, "#4c5a5c")])
        g = tg.mix(g, tg.hexc("#6d6658")[None, None, :], corner * 0.5)
        em = _z(x)
    grain = tg.fbm(U * 0.3, V * 3, 4, 40, seed + 1, 3)
    wood = tg.ramp(np.clip(0.5 + 0.5 * grain, 0, 1), [(0, "#a88a5c"), (0.5, "#bfa173"), (1, "#d2b88a")])
    c = tg.mix(g, wood, sash)
    h = 0.006 * sash + 0.0005 * wob
    sm = 0.80 * (1 - sash) * (1 - 0.5 * corner) + 0.2 * sash
    return c, h, sm, 0 * x, em


def boards(x, y, U, V, seed, wash, n=3, dark=False):
    """Boards running across (along x), raw or lime-washed; nail heads at the ends; washed paint thin at edges."""
    b = y * n
    bid = np.floor(b); fy = b - bid
    groove = tg.sstep(0.06, 0.0, np.minimum(fy, 1 - fy))
    grain = tg.fbm(U * 0.25, V * 1.0 + bid * 0.37, 3, 50, seed, 3)
    h = -0.004 * groove + 0.0012 * grain
    if dark:
        wood = tg.ramp(np.clip(0.5 + 0.5 * grain, 0, 1), [(0, "#3b3127"), (0.5, "#4d4033"), (1, "#5e5040")])
    else:
        wood = tg.ramp(np.clip(0.5 + 0.5 * grain, 0, 1), [(0, "#9c7f55"), (0.5, "#b4976a"), (1, "#c8ad80")])
    c = wood
    if wash:
        wn = tg.fbm(U, V, 20, 20, seed + 1, 4) + 0.7 * (0.12 - np.minimum(fy, 1 - fy)) * 4
        worn = tg.sstep(0.3, 0.6, wn)
        lime = tg.hexc("#e4dfd2")[None, None, :] * (0.88 + 0.12 * tg.fbm(U, V, 8, 8, seed + 2, 3))[..., None]
        c = tg.mix(lime, wood, worn * 0.8)
        # The washed panel stops short of the board ends: a raw margin all round (blank: no lettering).
        edge = tg.sstep(0.05, 0.035, np.minimum(x, 1 - x))
        c = tg.mix(c, wood, edge)
        c = c * (0.85 + 0.15 * tg.sstep(0.0, 0.3, y))[..., None]          # rain splash at the bottom board
    for nxp in (0.025, 0.975):
        for k in range(n):
            nail = (((x - nxp) * 2.0) ** 2 + (y - (k + 0.5) / n) ** 2) < 0.012 ** 2
            c = tg.mix(c, tg.hexc("#3a3632")[None, None, :], nail.astype(np.float32))
            h = h + 0.0008 * nail
    sm = 0.18 + 0.06 * (1 - groove) * (0.0 if dark else 1.0)
    return c, h, sm, 0 * x, _z(x)


def bark(x, y, U, V, seed):
    """Rough pine bark: plates split by fissures running along V (the log's length)."""
    Uw = U + tg.fbm(U, V, 16, 8, seed, 3) * 0.006
    fis = tg.ridged(Uw, V, 48, 10, seed + 1, 3)
    plates = tg.sstep(0.75, 0.95, fis)
    h = 0.006 * (1 - plates) + 0.002 * tg.fbm(U, V, 30, 30, seed + 2, 3)
    t = np.clip(0.5 + 0.5 * tg.fbm(U, V, 6, 6, seed + 3, 3), 0, 1)
    c = tg.ramp(t, [(0, "#4a3d30"), (0.5, "#5d4c3b"), (1, "#716049")])
    c = tg.mix(c, tg.hexc("#241d16")[None, None, :], plates * 0.7)
    return c, h, 0.08 + 0 * x, 0 * x, _z(x)


def end_grain(x, y, U, V, seed):
    """Sawn log end: pale wood, growth rings, a darker heart, bark rim, a radial check (split)."""
    r = np.hypot(x - 0.5, y - 0.5) * 2
    a = np.arctan2(y - 0.5, x - 0.5)
    rr = r * (1 + 0.04 * np.sin(3 * a + seed) + 0.03 * tg.fbm(U, V, 6, 6, seed, 2))
    rings = 0.5 + 0.5 * np.sin(rr * 2 * math.pi * 9)
    c = tg.ramp(np.clip(rings * 0.6 + 0.2 * tg.fbm(U, V, 8, 8, seed + 1, 2) + 0.2, 0, 1),
                [(0, "#a07c4f"), (0.6, "#c3a170"), (1, "#d6b98a")])
    c = tg.mix(c, tg.hexc("#8a6440")[None, None, :], tg.sstep(0.45, 0.1, rr) * 0.5)
    c = tg.mix(c, tg.hexc("#4a3d30")[None, None, :], tg.sstep(0.88, 0.94, rr))
    check = tg.sstep(0.03, 0.0, np.abs(np.sin(a - 0.7))) * tg.sstep(0.2, 0.5, rr) * tg.sstep(0.9, 0.7, rr)
    c = tg.mix(c, tg.hexc("#2c2218")[None, None, :], check)
    h = -0.002 * check + 0.0006 * rings + 0.003 * tg.sstep(0.88, 0.94, rr)
    c = c * (0.85 + 0.15 * tg.sstep(1.05, 0.8, r))[..., None]
    return c, h, 0.12 + 0 * x, 0 * x, _z(x)


def rope(x, y, U, V, seed):
    """Hemp rope seen from the side: three strands twisting along U."""
    ph = (x * 4 + y * 1.2) % 1.0
    strand = np.sin(ph * math.pi) ** 0.7
    fib = tg.fbm(U * 3, V, 40, 60, seed, 2)
    h = 0.004 * strand + 0.0006 * fib
    c = tg.ramp(np.clip(strand * 0.7 + 0.15 * fib + 0.15, 0, 1), [(0, "#4e4333"), (0.5, "#8a7756"), (1, "#a89371")])
    return c, h, 0.08 + 0 * x, 0 * x, _z(x)


def soot(x, y, U, V, seed):
    n = tg.fbm(U, V, 16, 16, seed, 4)
    c = tg.ramp(np.clip(0.5 + 0.5 * n, 0, 1), [(0, "#121110"), (1, "#2c2824")])
    return c, 0.002 * n, 0.08 + 0 * x, 0 * x, _z(x)


def sack(x, y, U, V, seed):
    """Coarse hessian: loose weave, undyed, a little dusty."""
    w = 0.5 + 0.25 * (np.sin(U * N * 0.9) + np.sin(V * N * 0.9))
    c = tg.hexc("#8c7a5a")[None, None, :] * (0.85 + 0.2 * w + 0.1 * tg.fbm(U, V, 8, 8, seed, 3))[..., None]
    return c, 0.0008 * w, 0.06 + 0 * x, 0 * x, _z(x)


def build_atlas(out_dir):
    c = np.arange(N, dtype=np.float32) + 0.5
    U, V = np.meshgrid(c / N, c / N)
    base = np.zeros((N, N, 3), np.float32); hgt = np.zeros((N, N), np.float32)
    sm = np.zeros((N, N), np.float32); mt = np.zeros((N, N), np.float32); em = np.zeros((N, N, 3), np.float32)
    makers = {
        "glass_lit": lambda *a: window(*a, lit=True), "glass_dark": lambda *a: window(*a, lit=False),
        "sign_blank": lambda *a: boards(*a, wash=True), "boards_dark": lambda *a: boards(*a, wash=False, dark=True),
        "bark": bark, "end_grain": end_grain, "rope": rope, "soot": soot, "sack": sack,
    }
    for i, (name, (cc, rr, w, h)) in enumerate(CELLS.items()):
        y0, y1, x0, x1 = rr * CELL, (rr + h) * CELL, cc * CELL, (cc + w) * CELL
        uu = U[y0:y1, x0:x1]; vv = V[y0:y1, x0:x1]
        lx = (uu - x0 / N) / (w * CELL / N); ly = (vv - y0 / N) / (h * CELL / N)
        col, hh, s, m, e = makers[name](lx, ly, uu, vv, 500 + 17 * i)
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
        tg.save_png(os.path.join(out_dir, "T_boomtown_detail_%s.png" % tag), np.clip(arr, 0, 1))
    out("BaseColor", base); out("Normal", nrm); out("Mask", np.dstack([mt, ao, cv, sm])); out("Emission", em)
    print("BUILT boomtown_detail")


if __name__ == "__main__":
    build_atlas(os.path.join(HERE, "maps", "boomtown_detail"))
