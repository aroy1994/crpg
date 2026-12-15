"""Elder set: the small shared detail atlas `elder_detail` (1K), used by the slots elder_detail, elder_glow and
elder_frost.

    blender.exe --background --factory-startup --python Elder/atlas.py

Cells (no text, no letters, no symbols anywhere; the scraped cartouches are ground away, not carved):
  scraped   an oval ground flat in a hurry: paler, matte stone with crossing grinder strokes and gouges, a few
            half-ground arc ridges where the scraping stopped (shapes only, nothing legible)
  fracture  the inside of broken Elder stone: dark green-black, glassy conchoidal breaks, granular
  channel   the floor of a dead (unlit) ward channel: near-black, smooth
  glow      ward-light inlay: pale blue-white (#BFD8FF), brighter along the middle; Emission
  frost     the Prisoner's trace: violet (#7A4FB0) frost crystals, white at the tips; faint Emission
  water     still black water: near-black, mirror-smooth
  alloy     dull pale alloy (#A9ACA6) that never rusts: masks, stands

Maps: BaseColor (sRGB), Normal (OpenGL), Mask (R metal, G AO, B curvature, A smoothness), Emission (sRGB; only the glow
and frost cells are not black).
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
# name: (col, row, cols, rows) in 128 px units; row 0 is the bottom of the image (v = 0)
CELLS = {
    "scraped": (0, 4, 4, 4), "fracture": (4, 4, 4, 2), "frost": (4, 6, 2, 2),
    "glow": (6, 6, 2, 1), "channel": (6, 7, 1, 1), "water": (7, 7, 1, 1),
    "alloy": (0, 3, 2, 1), "scraped_b": (2, 2, 2, 2),
}
INSET = 4 / N


def cell_uv(name):
    """(u0, v0, u1, v1) of a cell in UV space, already inset."""
    c, r, w, h = CELLS[name]
    return (c * UNIT / N + INSET, r * UNIT / N + INSET, (c + w) * UNIT / N - INSET, (r + h) * UNIT / N - INSET)


hexc = tg.hexc


def _out(c, h, sm, mt=None, em=None):
    z = np.zeros_like(h)
    return c, h, sm, (z if mt is None else mt), (np.zeros(h.shape + (3,), np.float32) if em is None else em)


def _rot(x, y, a):
    return x * math.cos(a) - y * math.sin(a), x * math.sin(a) + y * math.cos(a)


def _streaks(x, y, seed, angle, along, across):
    """Grinder strokes: noise stretched along one direction (x, y in 0..1 cell space)."""
    u, v = _rot(x - 0.5, y - 0.5, angle)
    return tg.pnoise(u + 3.0, v + 3.0, along, across, seed)


def scraped(x, y, U, V, seed, half_ridges=True):
    """A cartouche ground flat in a hurry. Edges of the cell are the oval's rim (rougher, deeper gouges)."""
    n_lo = tg.fbm(U, V, 6, 6, seed, 3)
    n_md = tg.fbm(U, V, 24, 24, seed + 1, 3)
    # three passes of the grinder at different angles, each covering part of the oval
    h = 0.0 * x
    cov = 0.0 * x
    for k, (ang, w) in enumerate(((0.35, 1.0), (-0.9, 0.8), (1.4, 0.6))):
        m = tg.sstep(-0.2, 0.25, tg.fbm(U, V, 3, 3, seed + 10 + k, 2) + 0.15 * k)
        s = _streaks(x, y, seed + 20 + k, ang, 2.5, 90) * 0.6 + _streaks(x, y, seed + 30 + k, ang, 6, 220) * 0.4
        h = h + w * m * s * 0.003
        cov = np.maximum(cov, m)
    # gouges: a few deeper strokes where the tool skipped
    g = np.abs(_streaks(x, y, seed + 40, 0.2, 1.5, 28))
    gouge = tg.sstep(0.05, 0.0, g) * tg.sstep(0.1, 0.5, tg.fbm(U, V, 4, 4, seed + 41, 2))
    h = h - 0.006 * gouge
    # pitting: chips knocked out
    pits = tg.sstep(0.55, 0.75, tg.fbm(U, V, 40, 40, seed + 42, 2))
    h = h - 0.003 * pits
    # half-ground arcs where the scraping stopped: concentric arc ridges, broken, never closed, nothing legible
    if half_ridges:
        ridge = 0.0 * x
        for cx, cy, r, a0, a1 in ((0.28, 0.30, 0.16, 2.2, 4.1), (0.70, 0.66, 0.11, -0.6, 1.2), (0.30, 0.32, 0.10, 2.8, 4.6)):
            dx, dy = x - cx, y - cy
            d = np.abs(np.sqrt(dx * dx + dy * dy) - r)
            a = np.arctan2(dy, dx) % (2 * math.pi)
            on = ((a > a0 % (2 * math.pi)) & (a < a1 % (2 * math.pi))) if a0 % (2 * math.pi) < a1 % (2 * math.pi) else ((a > a0 % (2 * math.pi)) | (a < a1 % (2 * math.pi)))
            ridge = np.maximum(ridge, tg.sstep(0.012, 0.0, d) * on)
        ridge = ridge * tg.sstep(0.0, 0.4, tg.fbm(U, V, 8, 8, seed + 43, 2) + 0.2)
        h = h + 0.0012 * ridge
    else:
        ridge = 0.0 * x
    # the rim: gouged deeper toward the edge of the oval
    e = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y))
    rim = tg.sstep(0.10, 0.0, e)
    h = h - 0.002 * rim * (0.6 + 0.4 * n_md)
    t = np.clip(0.45 + 0.5 * n_lo + 0.25 * n_md + 120 * h, 0, 1)
    c = tg.ramp(t, [(0.0, "#26302c"), (0.45, "#3b4743"), (0.8, "#4e5a55"), (1.0, "#5f6a63")])
    c = tg.mix(c, hexc("#1f2723")[None, None, :], 0.6 * gouge)            # gouges stay dark
    c = tg.mix(c, hexc("#2a3430")[None, None, :], 0.5 * ridge)            # unground ridges keep the polished dark
    c = tg.mix(c, hexc("#222b27")[None, None, :], 0.45 * rim)
    # stone dust settled in the strokes, a pale cool grey
    dust = tg.sstep(0.2, 0.6, tg.fbm(U, V, 12, 12, seed + 44, 3)) * (1 - rim)
    c = tg.mix(c, hexc("#6d7772")[None, None, :], 0.18 * dust)
    sm = 0.20 + 0.25 * ridge + 0.05 * n_md
    return _out(np.clip(c, 0, 1), h, sm)


def scraped_b(x, y, U, V, seed):
    """A second scraped cell (finished more thoroughly, no ridges), so neighbouring cartouches differ."""
    return scraped(x, y, U, V, seed, half_ridges=False)


def fracture(x, y, U, V, seed):
    """Broken Elder stone: conchoidal (shell-like) breaks, a little lighter and rougher than the polished skin."""
    n_lo = tg.fbm(U, V, 4, 2, seed, 3)
    n_md = tg.fbm(U, V, 20, 10, seed + 1, 3)
    n_hi = tg.fbm(U, V, 80, 40, seed + 2, 2)
    shell = np.sin(n_lo * 38 + n_md * 4) * 0.5 + 0.5                       # ripple bands of a glassy break
    step = tg.sstep(0.0, 0.08, np.abs(np.sin(n_lo * 19)))                    # the odd sharp step between ripples
    h = 0.004 * n_lo + 0.0008 * shell + 0.0012 * step + 0.0005 * n_hi
    t = np.clip(0.45 + 0.35 * n_md + 0.12 * shell + 0.15 * n_hi, 0, 1)
    c = tg.ramp(t, [(0.0, "#141a18"), (0.5, "#26302c"), (1.0, "#3a4541")])
    c = tg.mix(c, hexc("#0e1311")[None, None, :], 0.35 * (1 - step))
    sm = 0.28 + 0.30 * shell + 0.05 * n_hi
    return _out(np.clip(c, 0, 1), h, sm)


class _F:
    """worley() wants the tile size in metres; the atlas cells are treated as 1 m."""
    tu = 1.0; tv = 1.0


def channel(x, y, U, V, seed):
    n = tg.fbm(U, V, 16, 16, seed, 3)
    c = tg.ramp(np.clip(0.5 + 0.5 * n, 0, 1), [(0, "#0b0f0e"), (1, "#18201d")])
    return _out(c, 0.0003 * n, 0.34 + 0.05 * n)


def glow(x, y, U, V, seed):
    """Ward-light inlay. Base colour pale blue-white; Emission the same, a touch brighter along the middle of the
    channel (v = 0.5) and pooling softly along it."""
    n = tg.fbm(U, V, 12, 6, seed, 3)
    # Softer than a neon line: the light sits in the bottom of the groove and fades toward its lips (v = 0 and 1),
    # and it swells and ebbs along the channel (u), a little whiter where strong, a little bluer where weak.
    mid = 1 - np.abs(y - 0.5) * 2
    core = 0.30 + 0.70 * tg.sstep(0.0, 0.85, mid)
    along = np.clip(0.5 + 0.6 * tg.fbm(U, V, 16, 2, seed + 5, 3), 0, 1)
    level = np.clip(0.42 + 0.50 * along + 0.06 * n, 0, 1)
    hue = tg.mix(hexc("#9dbcef")[None, None, :] * np.ones_like(x)[..., None], hexc("#d2e3ff")[None, None, :] * np.ones_like(x)[..., None], along)
    em = hue * (core * level)[..., None]
    base = hue * (0.45 + 0.4 * core)[..., None]
    return _out(np.clip(base, 0, 1), -0.0004 * (1 - mid), 0.5 + 0.08 * n, em=np.clip(em, 0, 1))


def frost(x, y, U, V, seed):
    """Violet frost: feathery crystal growth, violet in the body, nearly white at the tips; a faint violet Emission
    (the shimmer), strongest on the bright crystals."""
    veins = tg.ridged(U, V, 14, 14, seed, 4) ** 7                          # branching crystal lines
    fine = tg.ridged(U, V, 40, 40, seed + 3, 3) ** 9
    n = tg.fbm(U, V, 24, 24, seed + 1, 3)
    cover = tg.sstep(-0.25, 0.35, tg.fbm(U, V, 5, 5, seed + 2, 3))         # frost lies in patches, thick and thin
    sparkle = tg.sstep(0.82, 0.95, tg.fbm(U, V, 90, 90, seed + 4, 2) * 0.5 + 0.5)
    cryst = np.clip((0.55 * veins + 0.45 * fine + 0.3 * tg.sstep(0.0, 0.8, n)) * (0.4 + 0.6 * cover) + 0.6 * sparkle * cover, 0, 1)
    c = tg.ramp(cryst, [(0.0, "#2a2236"), (0.45, "#7a4fb0"), (0.85, "#b9a4dc"), (1.0, "#e4ddf2")])
    h = 0.0012 * cryst + 0.0004 * n
    em = hexc("#7a4fb0")[None, None, :] * (0.25 + 0.75 * cryst)[..., None]
    return _out(np.clip(c, 0, 1), h, 0.55 + 0.3 * cryst, em=np.clip(em, 0, 1))


def water(x, y, U, V, seed):
    n = tg.fbm(U, V, 6, 6, seed, 2)
    c = tg.ramp(np.clip(0.5 + 0.5 * n, 0, 1), [(0, "#030505"), (1, "#0a0f10")])
    return _out(c, 0.00005 * n, 0.96 + 0 * x)


def alloy(x, y, U, V, seed):
    """Dull pale alloy: soft cloudy tone, no rust, faint polishing swirls."""
    n = tg.fbm(U, V, 8, 4, seed, 3)
    sw = tg.fbm(U, V, 30, 15, seed + 1, 2)
    c = hexc("#a9aca6")[None, None, :] * (0.88 + 0.08 * n + 0.04 * sw)[..., None]
    return _out(np.clip(c, 0, 1), 0.0002 * sw, 0.42 + 0.06 * n, mt=0.75 + 0 * x)


def build_atlas(out_dir):
    c = (np.arange(N, dtype=np.float32) + 0.5) / N
    U, V = np.meshgrid(c, c)
    base = np.tile(hexc("#1e2622"), (N, N, 1)).astype(np.float32); hgt = np.zeros((N, N), np.float32)
    sm = np.full((N, N), 0.55, np.float32); mt = np.zeros((N, N), np.float32); em = np.zeros((N, N, 3), np.float32)
    g = globals()
    for i, (name, (cc, rr, w, h)) in enumerate(CELLS.items()):
        y0, y1, x0, x1 = rr * UNIT, (rr + h) * UNIT, cc * UNIT, (cc + w) * UNIT
        uu = U[y0:y1, x0:x1]; vv = V[y0:y1, x0:x1]
        lx = (uu - x0 / N) / (w * UNIT / N); ly = (vv - y0 / N) / (h * UNIT / N)
        col, hh, s, m, e = g[name](lx, ly, uu, vv, 700 + 31 * i)
        base[y0:y1, x0:x1] = col; hgt[y0:y1, x0:x1] = hh; sm[y0:y1, x0:x1] = s; mt[y0:y1, x0:x1] = m
        em[y0:y1, x0:x1] = e
        print("  cell", name)
    px = 1.0 / 400
    nrm = tg.normal_map(hgt, px, 1.0)
    ao = tg.ao_map(hgt, px, (0.004, 0.012), 0.5)
    cv = tg.curvature(hgt, px, 0.003, 0.012, floor=0.0005)
    glowmask = (em.sum(-1) > 0)
    base = np.where(glowmask[..., None], base, np.clip(base * (0.82 + 0.18 * ao)[..., None], 0, 1))
    base = np.where(glowmask[..., None], base, tg.kuwahara(base, 2))
    os.makedirs(out_dir, exist_ok=True)
    def out(tag, arr):
        tg.save_png(os.path.join(out_dir, "T_elder_detail_%s.png" % tag), np.clip(arr, 0, 1))
    out("BaseColor", base); out("Normal", nrm); out("Mask", np.dstack([mt, ao, cv, np.clip(sm, 0, 1)]))
    out("Emission", em)
    print("BUILT elder_detail")


if __name__ == "__main__":
    build_atlas(os.path.join(HERE, "maps", "elder_detail"))
