"""The 23 library materials as procedural recipes. Each takes a texgen.Field and returns height (m), colour (sRGB),
smoothness and metal fields plus any finishing settings. Tile sizes are real-world metres (see NOTES.md)."""
import numpy as np
import texgen as tg
from texgen import fbm, pnoise, ridged, worley, cell_rand, courses, id_rand, sstep, ramp, mix, tint, hue_shift, col

REG = {}


def material(name, tile, kind, use):
    def deco(fn):
        REG[name] = dict(fn=fn, tile=tile, kind=kind, use=use)
        return fn
    return deco


def warp(f, U, V, cells, amp_m, seed, octaves=3):
    """Periodic domain warp: returns warped (U, V); amp in metres."""
    return (U + fbm(U, V, cells, cells, seed, octaves) * amp_m / f.tu,
            V + fbm(U, V, cells, cells, seed + 1, octaves) * amp_m / f.tv)


def rand_lens(lo, hi, total):
    def gen(rng):
        out = []
        while sum(out) < total - lo:
            out.append(rng.uniform(lo, hi))
        return out
    return gen


def rand_rows(rng, lo, hi, total):
    out = []
    while sum(out) < total - lo:
        out.append(rng.uniform(lo, hi))
    return out


def stone_rows(rng, lo, hi, total, thin=0.22, after_thin=0.27):
    """Course heights for rubble walls: random, but never two thin courses together (two thin courses side by side
    read as one doubled joint line), including across the V wrap (last course next to the first)."""
    for _ in range(200):
        out = []
        while sum(out) < total - lo:
            a = after_thin if out and out[-1] < thin else lo
            out.append(rng.uniform(a, hi))
        out = [x * total / sum(out) for x in out]
        ok = all(not (out[i] < thin and out[(i + 1) % len(out)] < thin) for i in range(len(out)))
        if ok:
            return out
    return out


def area_shift(c, U, V, seed, amt=0.6, cells=2):
    """Low-frequency warm/cool drift over the tile: what keeps a big surface from reading as one flat colour."""
    return hue_shift(c, fbm(U, V, cells, cells, seed, 3) * amt)


def value_drift(c, U, V, seed, amt=0.10, cells=3):
    return np.clip(c * (1 + amt * fbm(U, V, cells, cells, seed, 3))[..., None], 0, 1)


# ======================================================================================================================
# Ground
# ======================================================================================================================

@material("cobbles", 4.0, "ground", "Streets and yards in Old Dell; the market square.")
def cobbles(f):
    U, V = f.U, f.V
    Uw, Vw = warp(f, U, V, 10, 0.014, 11)
    w = worley(f, Uw, Vw, 19, 21, 1, jitter=0.85)
    r0, r1, r2, r3 = cell_rand(w, 1)
    gap = 0.006 + 0.007 * r1 * r1
    e = tg.rounded_edge(w, 0.045)
    stone = sstep(gap, gap + 0.010, e)
    dome = np.sqrt(np.clip((e - gap) / 0.055, 0, 1))
    worn = sstep(0.6, 1.0, dome) * 0.4                     # flattened, polished tops
    h = stone * (0.034 * (0.65 + 0.35 * r2) * (dome - 0.35 * worn) + 0.0022 * fbm(U, V, 70, 70, 13, 3))
    h = h + (1 - stone) * (-0.004 + 0.0025 * fbm(U, V, 120, 120, 14, 2))
    pal = ramp(r0, [(0.0, "#6c655c"), (0.25, "#857a69"), (0.5, "#78777a"), (0.75, "#8f8170"), (1.0, "#62656a")])
    sc = np.clip(pal * (0.86 + 0.24 * r3)[..., None], 0, 1)
    sc = mix(sc, tint(sc, 1.16), dome * 0.45)
    area = fbm(U, V, 3, 3, 15, 3)
    mud = ramp(fbm(U, V, 18, 18, 16, 3) * 0.5 + 0.5, [(0.0, "#3a2f24"), (1.0, "#594935")])
    mud = mix(mud, col("#4c5431", mud.shape[:2]), sstep(0.15, 0.6, fbm(U, V, 7, 7, 17, 3)) * 0.7)
    c = mix(sc, mud, (sstep(0.0, 0.55, area) * (1 - dome) * 0.55)[..., None] * stone[..., None])
    c = mix(mud, c, stone)
    c = area_shift(c, U, V, 18)
    c = value_drift(c, U, V, 19, 0.08)
    sm = 0.14 + stone * (0.12 + 0.14 * worn * 2.5)
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.008, 0.03, 0.1), ao_k=0.8, cavity=0.3)


@material("mud_packed", 4.0, "ground", "Dry trodden earth: main streets and lanes, yard floors, the edges of paths. Dull brown-grey, calm.")
def mud_packed(f):
    U, V = f.U, f.V
    base = fbm(U, V, 4, 4, 21, 5, 0.55)
    # Trodden earth: broad soft undulation, faint pressed patches (big, low cells) and only a few shallow creases,
    # so a main street reads calm from the game camera. Dull brown-grey, not ochre.
    Uw, Vw = warp(f, U, V, 6, 0.08, 22)
    w = worley(f, Uw, Vw, 9, 9, 23)
    r = cell_rand(w, 23)
    clod = sstep(0.0, 0.2, w["e"])
    crease = sstep(0.006, 0.0, w["e"]) * sstep(0.35, 0.7, fbm(U, V, 5, 5, 24, 2))
    h = 0.008 * base + 0.0007 * clod * (0.5 + 0.5 * r[0]) - 0.0004 * crease + 0.0008 * fbm(U, V, 30, 30, 25, 3)
    t = np.clip(base * 0.25 + 0.5 + 0.02 * (r[1] - 0.5), 0, 1)
    c = ramp(t, [(0.0, "#52493f"), (0.45, "#635a4e"), (0.75, "#6f665a"), (1.0, "#7a7266")])
    # Dusty grey where it's driest, a little darker brown in the low, damper patches.
    c = mix(c, col("#858077", c.shape[:2]), sstep(0.1, 0.7, fbm(U, V, 3, 3, 26, 3)) * 0.35)
    c = mix(c, col("#54483d", c.shape[:2]), sstep(0.25, 0.7, -fbm(U, V, 3, 3, 29, 3)) * 0.30)
    c = mix(c, tint(c, 1.03), clod * 0.04)
    c = area_shift(c, U, V, 27, 0.25)
    c = value_drift(c, U, V, 28, 0.06)
    sm = 0.12 + 0.02 * clod
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.03, 0.15), ao_k=0.25, ao_paint=0.3, kuw=4, cavity=0.15,
                edge=0.2, curv_r=(0.008, 0.04))


@material("mud_wet", 4.0, "ground", "The Diggings' churned lanes, wet hollows, the mine gate after rain.")
def mud_wet(f):
    U, V = f.U, f.V
    Uw, Vw = warp(f, U, V, 4, 0.2, 31)
    base = fbm(Uw, Vw, 5, 5, 32, 4, 0.5)
    rid = ridged(*warp(f, U, V, 10, 0.05, 30), 10, 10, 33, 2)
    h = 0.022 * base + 0.003 * rid ** 3 + 0.0006 * fbm(U, V, 40, 40, 34, 2)
    lvl = np.percentile(h, 9)
    pud = sstep(lvl + 0.0008, lvl - 0.002, h)
    edge = sstep(lvl + 0.008, lvl, h) * (1 - pud)
    h = np.maximum(h, lvl)
    t = np.clip((h - lvl) / (np.percentile(h, 99) - lvl), 0, 1)
    c = ramp(t, [(0.0, "#3d3022"), (0.35, "#463725"), (0.7, "#4e3e2a"), (1.0, "#594832")])
    c = mix(c, tint(c, 0.9), edge * 0.4)
    water = ramp(fbm(U, V, 8, 8, 35, 3) * 0.5 + 0.5, [(0, "#463e32"), (1, "#554c3e")])
    c = mix(c, water, pud * 0.5)
    c = area_shift(c, U, V, 36, 0.5)
    c = value_drift(c, U, V, 37, 0.08)
    wet = sstep(-0.3, 0.5, fbm(U, V, 4, 4, 38, 3))
    sm = 0.32 + 0.18 * wet + 0.15 * edge
    sm = sm * (1 - pud) + 0.86 * pud
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.01, 0.05, 0.2), ao_k=0.4, kuw=4, cavity=0.15,
                curv_r=(0.008, 0.04), ao_paint=0.4)


@material("grass", 4.0, "ground", "Village greens, verges, the road's edge, yards (with the 3D grass clumps on top).")
def grass(f):
    U, V = f.U, f.V
    Uw, Vw = warp(f, U, V, 10, 0.06, 41)
    big = worley(f, Uw, Vw, 22, 22, 42, edge=False)
    r0, r1, r2, r3 = cell_rand(big, 42)
    clump = np.clip(1 - big["F1"] / 0.16, 0, 1) ** 0.8
    small = worley(f, *warp(f, U, V, 20, 0.02, 40), 64, 64, 39, edge=False)
    tuft = np.clip(1 - small["F1"] / 0.05, 0, 1)
    # Blades: short bent strokes. A strong low-frequency warp bends the streaks so no direction dominates.
    Ub, Vb = warp(f, U, V, 6, 0.12, 43)
    bl1 = fbm(Ub, Vb, 300, 40, 44, 2); bl2 = fbm(Ub, Vb, 40, 300, 45, 2)
    blades = mix(bl1, bl2, sstep(-0.15, 0.15, fbm(U, V, 9, 9, 46, 2)))
    soil = sstep(0.32, 0.65, fbm(U, V, 5, 5, 47, 4))
    dens = 1 - 0.8 * soil
    body = 0.6 * clump + 0.4 * tuft
    h = (0.016 * body * (0.7 + 0.3 * r2) + 0.004 * blades * (0.4 + body)) * dens + 0.0015 * fbm(U, V, 30, 30, 48, 2)
    dry = sstep(-0.1, 0.6, fbm(U, V, 3, 3, 49, 4))
    gc = ramp(r0, [(0.0, "#4c5829"), (0.35, "#57642e"), (0.7, "#646f33"), (1.0, "#717639")])
    gc = mix(gc, ramp(r3, [(0, "#83774a"), (1, "#928556")]), dry * 0.55)
    gc = mix(tint(gc, 0.72), tint(gc, 1.15), np.clip(body * 1.2, 0, 1))
    gc = mix(gc, tint(gc, 1.12), np.clip(blades * 0.7 + 0.5, 0, 1) * 0.35)
    sc = ramp(fbm(U, V, 20, 20, 50, 3) * 0.5 + 0.5, [(0, "#4d3d2b"), (1, "#6a5640")])
    c = mix(gc, sc, (soil * (1 - body * 0.5))[..., None])
    c = area_shift(c, U, V, 51, 0.5, 3)
    c = value_drift(c, U, V, 52, 0.10)
    sm = 0.10 + 0.06 * body * (1 - soil)
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.006, 0.03, 0.12), ao_k=0.5, kuw=4, edge=0.2,
                cavity=0.2, curv_r=(0.004, 0.03))


@material("gravel", 4.0, "ground", "Paths, the mine yard, the chapel walk, drainage strips.")
def gravel(f):
    U, V = f.U, f.V
    Uw, Vw = warp(f, U, V, 20, 0.006, 51)
    w1 = worley(f, Uw, Vw, 110, 110, 52, jitter=0.9)
    w2 = worley(f, Uw, Vw, 62, 62, 53, jitter=0.9)
    a = cell_rand(w1, 52); b = cell_rand(w2, 53)
    def stone(w, r, gap, size, ht):
        s = sstep(gap, gap + 0.003, w["e"]); d = np.sqrt(np.clip((w["e"] - gap) / size, 0, 1))
        return s * d * ht * (0.6 + 0.5 * r[2]), s
    h1, s1 = stone(w1, a, 0.002 + 0.002 * a[1], 0.010, 0.008)
    h2, s2 = stone(w2, b, 0.003 + 0.003 * b[1], 0.016, 0.012)
    big = (b[3] > 0.45) & (h2 + 0.001 > h1)
    h = np.where(big, h2 + 0.001, h1)
    sm_mask = np.where(big, s2, s1)
    pal = [(0.0, "#6c6862"), (0.2, "#887f70"), (0.4, "#9a8e78"), (0.6, "#7a7d80"), (0.8, "#8a7457"), (1.0, "#6f6a5f")]
    c1 = np.clip(ramp(a[0], pal) * (0.85 + 0.3 * a[3])[..., None], 0, 1)
    c2 = np.clip(ramp(b[0], pal) * (0.85 + 0.3 * b[2])[..., None], 0, 1)
    c = np.where(big[..., None], c2, c1)
    dust = ramp(fbm(U, V, 12, 12, 54, 3) * 0.5 + 0.5, [(0, "#6d604d"), (1, "#8d806a")])
    c = mix(dust, c, sm_mask)
    dusty = sstep(0.0, 0.6, fbm(U, V, 4, 4, 55, 3)) * 0.35
    c = mix(c, dust, dusty)
    c = area_shift(c, U, V, 56, 0.5)
    c = value_drift(c, U, V, 57, 0.08)
    sm = 0.12 + 0.16 * sm_mask * (1 - dusty)
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.004, 0.015, 0.06), ao_k=0.9, kuw=2,
                curv_r=(0.002, 0.01))


@material("leaf_litter", 4.0, "ground", "QB-1: fallen leaves over damp soil: under the town's trees, the Dellwood's floor, the orchard. Leaffall browns, rust and dull gold.")
def leaf_litter(f):
    U, V = f.U, f.V
    # Dark damp soil with a little moss, mostly hidden by the leaves.
    soil = ramp(fbm(U, V, 12, 12, 61, 3) * 0.5 + 0.5, [(0.0, "#2c241b"), (1.0, "#43372a")])
    soil = mix(soil, col("#3b4226", soil.shape[:2]), sstep(0.2, 0.7, fbm(U, V, 5, 5, 62, 3)) * 0.45)
    c = soil
    h = 0.002 * fbm(U, V, 30, 30, 63, 3)
    sm = np.full(U.shape, 0.16, np.float32)
    # Leaffall colours: rust, dull gold, brown, near-black rotted leaves; never bright.
    pal = [(0.0, "#7a3a1c"), (0.22, "#9a5426"), (0.42, "#a8873f"), (0.6, "#7a5832"), (0.8, "#553a24"), (1.0, "#8a7a44")]
    # Drifts big enough to read from the game camera: gold under one tree, rust under the next.
    drift = fbm(U, V, 3, 3, 65, 3) * 0.5 + 0.5
    # Four drifts of leaves, back to front: each layer's leaves lie over the ones below.
    for layer in range(4):
        n = 24 + layer * 5
        Uw, Vw = warp(f, U, V, 14, 0.012, 64 + layer)
        w = worley(f, Uw, Vw, n, n, 70 + layer, jitter=0.95, edge=False)
        r0, r1, r2, r3 = cell_rand(w, 80 + layer)
        ang = r0 * np.pi
        ca, sa = np.cos(ang), np.sin(ang)
        lx = w["dx"] * ca + w["dy"] * sa
        ly = -w["dx"] * sa + w["dy"] * ca
        cell = f.tu / n
        length = cell * (0.5 + 0.35 * r1)
        width = length * (0.36 + 0.22 * r2)
        # A leaf: an ellipse pinched toward its tip, so it reads as a leaf and not a pebble.
        pinch = 1.0 - 0.35 * np.clip(lx / length, 0, 1)
        d = (lx / length) ** 2 + (ly / (width * pinch)) ** 2
        keep = r3 < (0.72 if layer < 3 else 0.5)
        leaf = (d < 1.0) & keep
        lc = np.clip(ramp(np.clip(r1 * 0.55 + r2 * 0.15 + drift * 0.3, 0, 1), pal) * (0.82 + 0.3 * r3)[..., None], 0, 1)
        # A darker midrib, and edges curled a touch darker.
        rib = sstep(0.12, 0.0, np.abs(ly) / (width + 1e-6)) * sstep(1.0, 0.6, d)
        lc = mix(lc, tint(lc, 0.72), rib * 0.5)
        lc = mix(lc, tint(lc, 0.8), sstep(0.6, 1.0, d) * 0.6)
        # Lower layers are older: darker and browner.
        age = (3 - layer) / 3.0
        lc = mix(lc, mix(lc, col("#3a2a1c", lc.shape[:2]), 0.5), age * 0.45)
        c = np.where(leaf[..., None], lc, c)
        dome = np.sqrt(np.clip(1.0 - d, 0, 1))
        h = np.where(leaf, 0.003 * (layer + 1) + 0.002 * dome, h)
        sm = np.where(leaf, 0.12 + 0.1 * r2 * (1 - age), sm)
    c = area_shift(c, U, V, 66, 0.4, 3)
    c = value_drift(c, U, V, 67, 0.10)
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.004, 0.02, 0.08), ao_k=0.7, kuw=3, edge=0.15,
                cavity=0.25, curv_r=(0.003, 0.02))


# ======================================================================================================================
# Walls and roofs
# ======================================================================================================================

@material("limestone_rough", 4.0, "wall", "Rough-coursed limestone walls: Old Dell plinths, the chapel, the guildhall, garden walls.")
def limestone_rough(f):
    U, V = f.U, f.V
    rng = np.random.default_rng(60)
    Uw, Vw = warp(f, U, V, 6, 0.05, 61)
    Uw, Vw = warp(f, Uw, Vw, 16, 0.02, 59)
    c_ = courses(f, Uw, Vw, stone_rows(rng, 0.14, 0.44, f.tv), rand_lens(0.22, 0.95, f.tu), 62, edge_clear=0.08)
    r0, r1, r2, r3, i0, i1, i2, i3 = id_rand(c_["id"], 63, 8)
    gap = 0.006 + 0.010 * r1 * r1
    lu, lv, bw, bh = c_["lu"], c_["lv"], c_["w"], c_["h"]
    # Uneven stones: each side pulled in by its own amount, corners knocked off.
    cx = np.minimum(lu - 0.025 * i0, bw - lu - 0.025 * i1); cy = np.minimum(lv - 0.02 * i2 * i2, bh - lv - 0.02 * i3 * i3)
    e = np.minimum(cx, cy)
    rc = 0.03 + 0.05 * r2
    qx = np.maximum(rc - cx, 0); qy = np.maximum(rc - cy, 0)
    e = np.where((cx < rc) & (cy < rc), rc - np.sqrt(qx * qx + qy * qy), e)
    e = e + 0.010 * fbm(U, V, 30, 30, 64, 3)
    stone = sstep(gap, gap + 0.008, e)
    bevel = np.sqrt(np.clip((e - gap) / 0.05, 0, 1))
    tilt = (r2 - 0.5) * 0.04 * (c_["lu"] / c_["w"] - 0.5) + (r3 - 0.5) * 0.03 * (c_["lv"] / c_["h"] - 0.5)
    pits = worley(f, U, V, 50, 50, 65, edge=False)
    pr = cell_rand(pits, 65)
    pit = sstep(0.012, 0.004, pits["F1"]) * (pr[0] > 0.85) * 0.0     # pits read as dots: off
    rough = 0.005 * fbm(U, V, 24, 24, 66, 4) + 0.0012 * fbm(U, V, 120, 120, 67, 2)
    h = stone * (0.028 * bevel + tilt + rough - 0.003 * pit) + (1 - stone) * (-0.004 + 0.002 * fbm(U, V, 90, 90, 68, 2))
    sc = ramp(r0, [(0.0, "#9d917c"), (0.3, "#b0a389"), (0.6, "#bdb196"), (1.0, "#a49a86")])
    sc = np.clip(sc * (0.9 + 0.18 * r3)[..., None], 0, 1)
    stain = sstep(0.1, 0.6, fbm(U, V, 6, 6, 69, 4))
    sc = mix(sc, col("#a98d5e", sc.shape[:2]), stain * 0.35)
    sc = mix(sc, col("#8e8f8a", sc.shape[:2]), sstep(0.2, 0.7, fbm(U, V, 5, 5, 70, 3)) * 0.3)
    sc = mix(sc, tint(sc, 0.75), pit * 0.6)
    mortar = ramp(fbm(U, V, 30, 30, 71, 3) * 0.5 + 0.5, [(0, "#a39a86"), (1, "#bcb29c")])
    c = mix(mortar, sc, stone)
    streak = sstep(0.25, 0.7, fbm(U, V, 70, 4, 72, 3)) * sstep(0.0, 0.5, fbm(U, V, 4, 2, 73, 2))
    c = mix(c, tint(c, 0.78), streak * 0.35)
    c = area_shift(c, U, V, 74, 0.5)
    c = value_drift(c, U, V, 75, 0.07)
    sm = 0.14 + 0.08 * stone * bevel - 0.04 * pit
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.008, 0.03, 0.1), ao_k=0.7, cavity=0.25)


@material("riverstone_wall", 4.0, "wall", "Field-stone and river-cobble walls: cottages' lower walls, yard walls, the mill race.")
def riverstone_wall(f):
    U, V = f.U, f.V
    Uw, Vw = warp(f, U, V, 8, 0.03, 81)
    w = worley(f, Uw, Vw, 14, 22, 82, jitter=0.8)
    r0, r1, r2, r3 = cell_rand(w, 82)
    gap = 0.008 + 0.008 * r1
    e = tg.rounded_edge(w, 0.04)
    stone = sstep(gap, gap + 0.010, e)
    # Pillow shape: the stone mask blurred, so the stones are rounded with no creases from centre to corners.
    dome = np.clip(tg.blur(stone, 0.035 / f.px) * 2 - 0.35, 0, 1) ** 0.6 * stone
    h = stone * (0.045 * dome * (0.7 + 0.3 * r2) + 0.002 * fbm(U, V, 50, 50, 83, 3))
    h = h + (1 - stone) * (0.004 + 0.003 * fbm(U, V, 70, 70, 84, 3))
    pal = [(0.0, "#696c6e"), (0.2, "#7d776c"), (0.4, "#8e8679"), (0.6, "#5f6468"), (0.8, "#94866e"), (1.0, "#7a6a5a")]
    sc = np.clip(ramp(r0, pal) * (0.85 + 0.28 * r3)[..., None], 0, 1)
    sc = mix(sc, tint(sc, 1.15), dome * 0.4)
    mortar = ramp(fbm(U, V, 25, 25, 85, 3) * 0.5 + 0.5, [(0, "#857d6e"), (1, "#a39a88")])
    moss = sstep(0.2, 0.7, fbm(U, V, 6, 6, 86, 4))
    mortar = mix(mortar, col("#4f5832", mortar.shape[:2]), moss * 0.6)
    sc = mix(sc, col("#5a6236", sc.shape[:2]), (moss * (1 - dome) * 0.5))
    c = mix(mortar, sc, stone)
    c = area_shift(c, U, V, 87, 0.5)
    c = value_drift(c, U, V, 88, 0.07)
    sm = 0.10 + stone * (0.18 + 0.1 * dome)
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.01, 0.04, 0.12), ao_k=0.7, cavity=0.25)


@material("slate_roof", 4.0, "roof", "Old Dell slate roofs. V runs up the slope; 32 courses of 0.125 m per tile.")
def slate_roof(f):
    U, V = f.U, f.V
    rows = [4.0 / 32] * 32                                  # 0.125 m courses: 64 px each, a whole number per tile
    Vw = V + fbm(U, V, 16, 4, 91, 2) * 0.002 / f.tv
    c_ = courses(f, U, Vw, rows, rand_lens(0.19, 0.32, f.tu), 92, edge_clear=0.03)
    r0, r1, r2, r3 = id_rand(c_["id"], 93)
    lu, lv, w, hh = c_["lu"], c_["lv"], c_["w"], c_["h"]
    tail = 0.006 * np.abs(fbm(U, V, 120, 6, 94, 2)) + 0.004 * r3 + 0.002 * (r1 - 0.5) * (lu / w - 0.5) * 4
    lvt = lv - tail
    under = lvt < 0                                         # chipped tail: the course below shows through
    frac = np.clip(lvt / hh, 0, 1)
    thick = 0.012
    surf = thick * (1 - 0.6 * frac) + (r2 - 0.5) * 0.004 * (lu / w - 0.5)
    lower = thick * (1 - 0.6) * np.ones_like(frac)          # top of the course below
    jt = np.minimum(lu, w - lu)
    joint = sstep(0.002, 0.005, jt)
    cleave = 0.0012 * fbm(U, V, 30, 70, 95, 3)
    h = np.where(under, lower - 0.002, surf * (0.4 + 0.6 * joint) + cleave)
    h = h + 0.003 * sstep(0.0, 0.004, lvt) - 0.003
    pal = [(0.0, "#4a525b"), (0.25, "#56606a"), (0.5, "#5f6670"), (0.75, "#58535d"), (1.0, "#535c56")]
    sc = np.clip(ramp(r0, pal) * (0.88 + 0.24 * r2)[..., None], 0, 1)
    sc = mix(sc, tint(sc, 1.15), (1 - frac) * 0.35)
    lich = sstep(0.45, 0.75, fbm(U, V, 14, 14, 96, 4)) * sstep(0.2, 0.6, fbm(U, V, 3, 3, 97, 2))
    sc = mix(sc, col("#8c8c66", sc.shape[:2]), lich * 0.45)
    moss = sstep(0.3, 0.7, fbm(U, V, 5, 5, 98, 3)) * (1 - joint)
    c = mix(sc, col("#3f4a30", sc.shape[:2]), moss * 0.5)
    c = np.where(under[..., None], tint(c, 0.6), c)
    c = area_shift(c, U, V, 99, 0.4)
    c = value_drift(c, U, V, 100, 0.08)
    sm = 0.30 + 0.12 * r1 - 0.18 * lich
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.006, 0.02, 0.08), ao_k=1.1, kuw=2)


@material("thatch", 4.0, "roof", "Old Dell thatch (cottages, the mill). V runs up the slope; straws run down it; 16 courses of 0.25 m per tile.")
def thatch(f):
    U, V = f.U, f.V
    rows = [4.0 / 16] * 16
    Vc = V + fbm(U, V, 4, 2, 110, 3) * 0.06 / f.tv
    c_ = courses(f, U, Vc, rows, rand_lens(0.3, 0.6, f.tu), 111, edge_clear=0.05)
    r0, r1, r2, r3 = id_rand(c_["id"], 112)
    lv, hh = c_["lv"], c_["h"]
    rag = 0.05 * np.abs(pnoise(U, V, 200, 5, 113)) + 0.06 * np.abs(pnoise(U, V, 30, 5, 109)) + 0.02 * r1
    lvt = lv - rag
    under = lvt < 0
    frac = np.clip(lvt / hh, 0, 1)
    Us = U + fbm(U, V, 8, 3, 108, 3) * 0.03 / f.tu        # straws bend a little; never ruler-straight
    s1 = fbm(Us, V, 300, 8, 114, 3); s2 = fbm(Us, V, 120, 5, 115, 2)
    course = 0.012 * (1 - 0.75 * frac) + 0.005 * r2
    h = np.where(under, 0.012 * 0.25 - 0.001, course) + 0.003 * s1 + 0.004 * s2 + 0.008 * fbm(U, V, 5, 5, 107, 3)
    h = h + 0.002 * sstep(0.0, 0.03, lvt) - 0.002
    t = np.clip(s2 * 0.5 + 0.5 + 0.25 * fbm(U, V, 8, 8, 116, 3), 0, 1)
    c = ramp(t, [(0.0, "#55483a"), (0.4, "#6f604a"), (0.75, "#85745a"), (1.0, "#958264")])
    fresh = sstep(0.15, 0.6, fbm(U, V, 4, 4, 117, 3)) * 0.5
    c = mix(c, ramp(t, [(0, "#7d6a45"), (1, "#a58e5e")]), fresh)
    grey = sstep(0.0, 0.6, fbm(U, V, 5, 5, 118, 3)) * 0.35
    c = mix(c, col("#857f74", c.shape[:2]), grey)
    moss = sstep(0.35, 0.7, fbm(U, V, 6, 6, 119, 4)) * 0.55
    c = mix(c, col("#555c34", c.shape[:2]), moss)
    c = mix(c, tint(c, 1.10), (1 - frac) * 0.2 * (1 - under))
    c = area_shift(c, U, V, 120, 0.4)
    c = value_drift(c, U, V, 121, 0.08)
    sm = 0.07 + 0.04 * fresh
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.006, 0.03, 0.12), ao_k=0.4, kuw=3, cavity=0.1, ao_paint=0.35)


# ======================================================================================================================
# Timber
# ======================================================================================================================

def _oak(f, seed, weathered):
    U, V = f.U, f.V
    G = V + fbm(U, V, 3, 6, seed, 3) * 0.030 / f.tv + fbm(U, V, 8, 20, seed + 1, 2) * 0.004 / f.tv
    phase = 170 * G + 4.0 * fbm(U, V, 2, 6, seed + 2, 3) + 1.5 * fbm(U, V, 5, 14, seed + 12, 2)
    ring = 0.5 + 0.5 * np.sin(2 * np.pi * phase)
    late = sstep(0.55, 0.95, ring)                        # latewood lines
    fib = fbm(U, V, 6, 320, seed + 3, 3)
    streak = fbm(U, V, 3, 40, seed + 4, 4)
    ray = sstep(0.55, 0.9, fbm(U, V, 30, 160, seed + 5, 2)) * 0.5     # oak's flecks
    if not weathered:
        c = ramp(np.clip(streak * 0.5 + 0.5, 0, 1), [(0, "#7d5a36"), (0.5, "#94703f"), (1, "#a9834f")])
        c = mix(c, tint(c, 0.78), late * 0.35)
        c = mix(c, tint(c, 1.12), ray * 0.4)
        c = mix(c, tint(c, 0.88), np.clip(fib * 0.5 + 0.5, 0, 1) * 0.3)
        h = 0.0010 * fib - 0.0007 * late
        sm = 0.30 + 0.06 * late
    else:
        c = ramp(np.clip(streak * 0.5 + 0.5, 0, 1), [(0, "#6d665b"), (0.5, "#82796b"), (1, "#958c7c")])
        brown = sstep(-0.2, 0.5, fbm(U, V, 3, 10, seed + 6, 3))
        c = mix(c, col("#6e5a43", c.shape[:2]), brown * 0.35)
        c = mix(c, col("#5a4c3d", c.shape[:2]), late * 0.35)
        ck = np.abs(pnoise(U, V, 3, 26, seed + 7)) + 0.4 * np.abs(pnoise(U, V, 5, 60, seed + 8)) * 0.1
        crack = sstep(0.025, 0.004, ck) * sstep(0.1, 0.4, fbm(U, V, 4, 6, seed + 9, 2))
        c = mix(c, col("#2f2820", c.shape[:2]), crack * 0.85)
        h = 0.0018 * fib - 0.0018 * late - 0.006 * crack + 0.002 * streak
        sm = 0.12 + 0.05 * (1 - late)
    c = area_shift(c, U, V, seed + 10, 0.4)
    c = value_drift(c, U, V, seed + 11, 0.10)
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.002, 0.008, 0.03), ao_k=0.8, kuw=2,
                curv_r=(0.0015, 0.008), edge=0.2)


@material("oak_new", 2.0, "timber", "Fresh-cut oak: new doors, furniture, the mill's new work. Grain runs along U.")
def oak_new(f):
    return _oak(f, 131, False)


@material("oak_weathered", 2.0, "timber", "Old Dell's silvered framing, posts, fences, old doors. Grain runs along U.")
def oak_weathered(f):
    return _oak(f, 141, True)


# ======================================================================================================================
# Plaster
# ======================================================================================================================

def _plaster(f, seed):
    U, V = f.U, f.V
    trowel = fbm(U, V, 6, 6, seed, 5, 0.5)
    h = 0.004 * trowel + 0.0008 * fbm(U, V, 20, 20, seed + 1, 2)
    b1 = fbm(U, V, 28, 6, seed + 2, 3); b2 = fbm(U, V, 6, 28, seed + 3, 3)
    brush = mix(b1, b2, sstep(-0.2, 0.2, fbm(U, V, 4, 4, seed + 4, 2)))
    h = h + 0.0003 * brush
    broad = fbm(U, V, 6, 6, seed, 2, 0.5)
    t = np.clip(broad * 0.5 + 0.5 + 0.06 * brush, 0, 1)
    c = ramp(t, [(0.0, "#b39059"), (0.35, "#c5a46d"), (0.7, "#d2b582"), (1.0, "#dcc396")])
    c = mix(c, col("#b8ad98", c.shape[:2]), sstep(0.1, 0.7, fbm(U, V, 4, 4, seed + 5, 3)) * 0.3)
    return U, V, h, c


def _plaster_done(c, h, U, V, seed, sm=None):
    c = area_shift(c, U, V, seed + 20, 0.4)
    c = value_drift(c, U, V, seed + 21, 0.06)
    return dict(h=h, col=c, smooth=(0.14 if sm is None else sm), metal=0.0, ao_radii=(0.03, 0.12), ao_k=0.25, ao_paint=0.35, kuw=0,
                edge=0.2, cavity=0.25, curv_r=(0.01, 0.05))


@material("plaster_clean", 4.0, "wall", "Ochre limewashed plaster between timbers, freshly kept houses, the guildhall.")
def plaster_clean(f):
    U, V, h, c = _plaster(f, 151)
    return _plaster_done(c, h, U, V, 151)


def _stains(c, U, V, seed):
    s = fbm(U, V, 50, 3, seed, 4)
    streak = sstep(0.15, 0.6, s) * sstep(-0.2, 0.5, fbm(U, V, 4, 2, seed + 1, 2))
    c = mix(c, col("#867358", c.shape[:2]), streak * 0.5)
    alg = sstep(0.25, 0.7, fbm(U, V, 7, 5, seed + 2, 4))
    c = mix(c, col("#7f7f62", c.shape[:2]), alg * 0.35)
    soot = sstep(0.2, 0.75, fbm(U, V, 3, 3, seed + 3, 3))
    c = mix(c, col("#625b52", c.shape[:2]), soot * 0.30)
    return c, streak


@material("plaster_stained", 4.0, "wall", "Weathered plaster: rain streaks, damp and smoke; the Diggings side of town, backs of houses.")
def plaster_stained(f):
    U, V, h, c = _plaster(f, 161)
    c, streak = _stains(c, U, V, 165)
    return _plaster_done(c, h, U, V, 161, sm=0.13 + 0.03 * streak)


@material("plaster_cracked", 4.0, "wall", "Neglected plaster: crack lines and fallen patches showing the daub; ruins, sheds, Lowmere later.")
def plaster_cracked(f):
    U, V, h, c = _plaster(f, 171)
    c, _ = _stains(c, U, V, 175)
    c = mix(c, tint(c, 0.92), 0.5)
    Uw, Vw = warp(f, U, V, 14, 0.04, 176)
    w = worley(f, Uw, Vw, 9, 9, 177)
    gate = sstep(-0.1, 0.25, fbm(U, V, 5, 5, 178, 3))
    hair = sstep(0.0022, 0.0, w["e"] + 0.0008 * fbm(U, V, 80, 80, 179, 2)) * gate
    w2 = worley(f, Uw, Vw, 23, 23, 180)
    gate2 = sstep(0.15, 0.4, fbm(U, V, 7, 7, 185, 3))
    hair = np.maximum(hair, sstep(0.0016, 0.0, w2["e"]) * gate2 * 0.7)
    spall_n = fbm(U, V, 6, 6, 181, 5, 0.55) + 0.3 * fbm(U, V, 2, 2, 184, 2)
    spall = sstep(0.34, 0.37, spall_n)
    rim = sstep(0.29, 0.34, spall_n) * (1 - spall)
    straw = fbm(U, V, 90, 18, 182, 2)
    daub = ramp(np.clip(fbm(U, V, 20, 20, 183, 3) * 0.5 + 0.5 + 0.2 * straw, 0, 1),
                [(0, "#6e5840"), (0.6, "#86704f"), (1, "#a08660")])
    h = h - 0.0015 * hair + rim * 0.0012 - spall * (0.005 - 0.0015 * straw)
    c = mix(c, col("#5a4c3c", c.shape[:2]), hair * 0.75)
    c = mix(c, tint(c, 1.08), rim * 0.5)
    c = mix(c, daub, spall)
    return _plaster_done(c, h, U, V, 171, sm=0.13 - 0.04 * spall)


def _wrap_band(v, peak, fade_up, top_ramp, base):
    """Periodic weight over V (0..1, V = 0 at the ground): `base` at V = 0, full at `peak`, gone by `fade_up`; over the top
    `top_ramp` of the tile it climbs back to `base`, so the value matches across the V wrap (no seam)."""
    up = np.where(v < peak, base + (1 - base) * sstep(0.0, peak, v), sstep(fade_up, peak, v))
    top = base * sstep(1 - top_ramp, 1.0, v)
    return np.maximum(up, top)


@material("plaster_whitewash", 4.0, "wall", "Lime-white whitewash: the chapel, its outbuildings, a few kept houses. Damp and splash at the bottom (V = 0 at the ground).")
def plaster_whitewash(f):
    U, V, h, _ = _plaster(f, 191)
    broad = fbm(U, V, 6, 6, 191, 2, 0.5)
    coat = fbm(U, V, 5, 5, 192, 2)                       # thin and thick coats of wash (broad, not blotchy)
    t = np.clip(broad * 0.5 + 0.5 + 0.08 * coat, 0, 1)
    c = ramp(t, [(0.0, "#cfc7b6"), (0.35, "#dad3c3"), (0.7, "#e3ddcf"), (1.0, "#e9e4d8")])
    # Where the wash is thin the warmer render shows through, faintly.
    c = mix(c, col("#cdc0a4", c.shape[:2]), sstep(0.2, 0.8, coat) * 0.25)
    # Rain streaks from above, soft and sparse.
    streak = sstep(0.3, 0.7, fbm(U, V, 50, 3, 193, 4)) * sstep(0.0, 0.6, fbm(U, V, 4, 2, 194, 2))
    c = mix(c, col("#b9b3a5", c.shape[:2]), streak * 0.25)
    # Rising damp and splash at the foot: a ragged tide line ~0.5-0.8 m up, greenish-grey damp, darker at the ground.
    vn = (V + fbm(U, V, 12, 3, 195, 3) * 0.025 + fbm(U, V, 3, 2, 196, 2) * 0.03) % 1.0
    damp = _wrap_band(vn, 0.08, 0.20, 0.10, 0.45) * (0.75 + 0.25 * sstep(-0.4, 0.4, fbm(U, V, 8, 4, 197, 3)))
    tide = np.clip(damp * (1 - damp) * 4, 0, 1) * sstep(0.2, 0.6, damp)      # faint darker rim where the damp stops
    c = mix(c, col("#a9a594", c.shape[:2]), damp * 0.45)
    c = mix(c, col("#8f8c7b", c.shape[:2]), (sstep(0.75, 1.0, damp) * 0.35 + tide * 0.12))
    h = h - 0.0004 * damp
    c = area_shift(c, U, V, 198, 0.2)
    c = value_drift(c, U, V, 199, 0.04)
    d = dict(h=h, col=c, smooth=0.12 + 0.03 * damp, metal=0.0, ao_radii=(0.03, 0.12), ao_k=0.25, ao_paint=0.25, kuw=0,
             edge=0.1, cavity=0.08, curv_r=(0.01, 0.05))
    return d


# ======================================================================================================================
# Mine and Elder
# ======================================================================================================================

def _rock(f, seed):
    U, V = f.U, f.V
    Uw, Vw = warp(f, U, V, 6, 0.08, seed)
    # Broad lumps, stepped into ledges, plus diagonal pick strokes; no cell pattern (it read as crazy paving).
    n0 = fbm(Uw, Vw, 4, 4, seed + 3, 5, 0.55)
    terr = n0 * 6; terr = (np.floor(terr) + sstep(0.7, 1.0, terr - np.floor(terr))) / 6
    pick = fbm(U, V, 40, 40, seed + 15, 2) * sstep(0.0, 0.5, np.sin(2 * np.pi * (30 * U + 30 * V + 2 * n0)) * 0.5 + 0.5)
    out = 0.05 * n0 + 0.03 * terr + 0.012 * ridged(Uw, Vw, 7, 7, seed + 4, 3) + 0.003 * pick
    out = out + 0.008 * fbm(Uw, Vw, 14, 14, seed + 16, 3)
    strata = np.sin(2 * np.pi * (9 * V + U + 0.25 * fbm(U, V, 3, 3, seed + 5, 3)))
    strata2 = np.sin(2 * np.pi * (23 * V + 2 * U + 0.4 * fbm(U, V, 4, 4, seed + 6, 3)))
    sg = sstep(-0.4, 0.4, fbm(U, V, 3, 3, seed + 14, 3))        # strata show only in places
    h = out + (0.003 * strata + 0.0015 * strata2) * sg + 0.004 * fbm(U, V, 50, 50, seed + 7, 3)
    t = np.clip(0.5 + (0.15 * strata + 0.08 * strata2) * sg + 0.35 * fbm(U, V, 4, 4, seed + 8, 3), 0, 1)
    c = ramp(t, [(0.0, "#463f37"), (0.35, "#575047"), (0.65, "#665d51"), (1.0, "#7a7062")])
    Uv, Vv = warp(f, U, V, 5, 0.3, seed + 9)
    vein = sstep(0.020, 0.0, np.abs(pnoise(Uv, Vv, 6, 6, seed + 10))) * sstep(0.1, 0.4, fbm(U, V, 3, 3, seed + 11, 2))
    c = mix(c, col("#7a4f31", c.shape[:2]), vein * 0.75)
    c = area_shift(c, U, V, seed + 12, 0.4)
    c = value_drift(c, U, V, seed + 13, 0.10)
    return U, V, h, c, vein


@material("mine_rock", 4.0, "rock", "Dry mine walls and cut faces in the Upper Workings; the Breach edge's rough side.")
def mine_rock(f):
    U, V, h, c, vein = _rock(f, 191)
    return dict(h=h, col=c, smooth=0.12 + 0.06 * vein, metal=0.0, ao_radii=(0.01, 0.05, 0.2), ao_k=0.6, kuw=3, cavity=0.25)


@material("mine_rock_wet", 4.0, "rock", "Damp rock in the Deep Works: water film running down, wet sheen, pale lime traces.")
def mine_rock_wet(f):
    U, V, h, c, vein = _rock(f, 191)
    Ur, Vr = warp(f, U, V, 4, 0.15, 205)
    wet = np.clip(sstep(-0.35, 0.35, fbm(U, V, 3, 3, 201, 3)) + sstep(0.15, 0.55, fbm(Ur, Vr, 30, 3, 202, 3)) * 0.6, 0, 1)
    c = mix(c, np.clip(c * np.array([0.58, 0.56, 0.52], np.float32), 0, 1), wet * 0.85)
    lime = sstep(0.55, 0.8, fbm(U, V, 30, 2, 203, 3)) * sstep(0.0, 0.5, fbm(U, V, 3, 2, 204, 2))
    c = mix(c, col("#9a978a", c.shape[:2]), lime * 0.5)
    h = h + 0.0006 * lime
    sm = 0.14 + 0.52 * wet - 0.15 * lime
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.01, 0.05, 0.2), ao_k=0.6, kuw=3, cavity=0.25)


@material("elder_stone", 4.0, "elder", "ELDER AGE ONLY (the Breach, the Vigil, the Touched): seamless green-black stone, faint pearl sheen, very old.")
def elder_stone(f):
    """Seamless green-black stone, polished once and now very old: matte to satin (not glossy), broad clouds of
    value, a dull greenish age bloom in patches, the pale pearl veil only faintly in the colour, and fine pitting
    (scattered small pits, thicker in places) that breaks up the shine. Polish where hands and feet wore it is left
    to the models (the Mask's curvature and the wear colours), since a tiling map can't know where people touched."""
    U, V = f.U, f.V
    m = fbm(U, V, 2, 2, 211, 5, 0.55)
    c = ramp(np.clip(m * 0.5 + 0.5, 0, 1), [(0.0, "#141b18"), (0.4, "#1b231f"), (0.7, "#1f2823"), (1.0, "#283430")])
    Uw, Vw = warp(f, U, V, 3, 0.5, 212, 4)
    veil = ridged(Uw, Vw, 3, 3, 213, 4) ** 7
    broad = sstep(0.1, 0.7, fbm(Uw, Vw, 2, 2, 214, 3))
    sheen = np.clip(veil * 0.6 + broad * 0.25, 0, 1)
    c = mix(c, col("#6e8a86", c.shape[:2]), sheen * 0.12)
    c = hue_shift(c, -0.06 * sheen)
    # age: a dull green bloom lying in broad patches, and a paler mineral film where the stone has dried and dulled
    age = sstep(-0.15, 0.45, fbm(U, V, 3, 3, 217, 4))
    c = mix(c, col("#22342a", c.shape[:2]), age * 0.5)
    Ub, Vb = warp(f, U, V, 4, 0.3, 218, 3)
    bloom = sstep(0.2, 0.75, fbm(Ub, Vb, 5, 5, 219, 4))
    c = mix(c, col("#3d4943", c.shape[:2]), bloom * 0.28)
    c = value_drift(c, U, V, 220, 0.20, cells=2)
    c = value_drift(c, U, V, 221, 0.08, cells=6)
    # pitting: small pits (3-7 mm) scattered thinly, thicker in some patches; finer pin-pricks everywhere
    w1 = worley(f, U, V, 150, 150, 222, edge=False)
    r1 = cell_rand(w1, 222, 2)
    pr = 0.0025 + 0.0045 * r1[1]
    dens = sstep(-0.3, 0.35, fbm(U, V, 6, 6, 223, 3))
    pit = sstep(pr, pr * 0.35, w1["F1"]) * (r1[0] > 0.72 - 0.35 * dens)
    w2 = worley(f, U, V, 420, 420, 224, edge=False)
    r2 = cell_rand(w2, 224, 1)
    pin = sstep(0.0016, 0.0005, w2["F1"]) * (r2[0] > 0.6)
    wear = fbm(U, V, 30, 30, 215, 3)
    soft = fbm(U, V, 10, 10, 225, 3)                         # gentle undulation: hand-finished, softened by age
    h = 0.0015 * m + 0.0003 * wear + 0.0005 * soft - 0.0010 * pit - 0.0004 * pin
    c = mix(c, col("#0c110f", c.shape[:2]), np.clip(pit * 0.55 + pin * 0.3, 0, 1))
    sm = 0.33 + 0.10 * sheen - 0.04 * np.abs(wear) - 0.10 * bloom - 0.04 * age - 0.18 * pit - 0.08 * pin
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.004, 0.02, 0.2), ao_k=0.35, ao_paint=0.25, cavity=0.2,
                edge=0.12, kuw=0)


# ======================================================================================================================
# Metals, cloth, leather (1 m tiles, for props and fittings)
# ======================================================================================================================

@material("iron_worn", 1.0, "metal", "Wrought iron fittings: straps, hinges, bands, tools, grilles. Rust in patches, polish where handled.")
def iron_worn(f):
    U, V = f.U, f.V
    w = worley(f, U, V, 14, 14, 221, edge=False)
    dent = -(np.clip(1 - w["F1"] / 0.06, 0, 1) ** 2) * 0.0010
    rust = sstep(0.15, 0.5, fbm(U, V, 6, 6, 222, 5))
    scale_ = sstep(-0.1, 0.4, fbm(U, V, 4, 4, 223, 3)) * (1 - rust)
    p = worley(f, U, V, 150, 150, 224, edge=False)
    pr = cell_rand(p, 224)
    pit = sstep(0.0022, 0.0004, p["F1"]) * (pr[0] > 0.45) * rust
    h = dent + 0.0005 * fbm(U, V, 40, 40, 225, 3) + rust * 0.0007 * fbm(U, V, 90, 90, 226, 2) - pit * 0.0007
    bare = ramp(np.clip(fbm(U, V, 4, 4, 227, 3) * 0.5 + 0.5, 0, 1), [(0, "#5a5a59"), (0.5, "#6c6b68"), (1, "#7d7a74")])
    bare = mix(bare, col("#3b3b3c", bare.shape[:2]), scale_ * 0.7)
    rc = ramp(np.clip(fbm(U, V, 30, 30, 228, 3) * 0.5 + 0.5, 0, 1), [(0, "#4b2f22"), (0.5, "#6b4129"), (1, "#86552f")])
    c = mix(bare, rc, rust * 0.9)
    c = mix(c, tint(c, 0.55), pit)
    c = value_drift(c, U, V, 229, 0.08)
    metal = 0.85 * (1 - rust * 0.95) - 0.2 * scale_
    sm = 0.42 - 0.12 * scale_ - 0.28 * rust
    return dict(h=h, col=c, smooth=sm, metal=metal, ao_radii=(0.002, 0.006, 0.02), ao_k=0.6, ao_paint=0.35,
                curv_r=(0.001, 0.005), kuw=2, edge=0.35)


@material("brass", 1.0, "metal", "Brass: Compact tags, lamp fittings, scales, buckles, the counting house. Tarnished, bright where rubbed.")
def brass(f):
    U, V = f.U, f.V
    w = worley(f, U, V, 10, 10, 231, edge=False)
    dent = -(np.clip(1 - w["F1"] / 0.08, 0, 1) ** 2) * 0.0008
    tarn = sstep(-0.7, 0.7, fbm(U, V, 3, 3, 232, 3)) * 0.85
    verd = sstep(0.6, 0.8, fbm(U, V, 8, 8, 233, 3)) * tarn
    h = dent + 0.0003 * fbm(U, V, 60, 60, 234, 3) + 0.0003 * verd
    bright = ramp(np.clip(fbm(U, V, 5, 5, 235, 3) * 0.5 + 0.5, 0, 1), [(0, "#9c7738"), (0.5, "#b38b46"), (1, "#c39d58")])
    c = mix(bright, col("#6b5432", bright.shape[:2]), tarn * 0.65)
    c = mix(c, col("#5f7563", c.shape[:2]), verd * 0.4)
    c = value_drift(c, U, V, 236, 0.06)
    metal = 1.0 - 0.3 * tarn - 0.7 * verd
    sm = 0.62 - 0.25 * tarn - 0.25 * verd
    return dict(h=h, col=c, smooth=sm, metal=metal, ao_radii=(0.002, 0.006, 0.02), ao_k=0.6, ao_paint=0.35,
                curv_r=(0.001, 0.005), kuw=2, edge=0.35)


def _weave(f, n, twill, seed, amp, thick_var=0.0):
    """Woven cloth height: threads n per tile each way. twill=True gives a 2/2 twill, else plain weave."""
    U, V = f.U, f.V
    x = U * n; y = V * n
    i = np.floor(x).astype(np.int64); j = np.floor(y).astype(np.int64)
    fx = x - i; fy = y - j
    top = ((i + j) % 4 < 2) if twill else ((i + j) % 2 == 0)
    ti = id_rand(i % n, seed, 2); tj = id_rand(j % n + 100000, seed, 2)
    wid_u = 0.85 + thick_var * (ti[0] > 0.85) * 0.5        # warp thread (runs along V) width factor
    wid_v = 0.85 + thick_var * (tj[0] > 0.85) * 0.5
    pu = np.clip(1 - np.abs(fx - 0.5) * 2 / wid_u, 0, 1) ** 0.5
    pv = np.clip(1 - np.abs(fy - 0.5) * 2 / wid_v, 0, 1) ** 0.5
    arc_u = np.sin(np.pi * fy) ** 0.5; arc_v = np.sin(np.pi * fx) ** 0.5
    h = np.where(top, pu * (0.6 + 0.4 * arc_u), pv * (0.6 + 0.4 * arc_v)) * amp
    shade = np.where(top, ti[1], tj[1])
    return h, shade, top


@material("wool", 1.0, "cloth", "Undyed woollen cloth (2/2 twill): cloaks, blankets, coats, sacks of better quality. Tint in Unity.")
def wool(f):
    U, V = f.U, f.V
    h, shade, top = _weave(f, 256, True, 241, 0.0008)
    h = tg.blur(h, 0.9) + 0.0003 * fbm(U, V, 120, 120, 242, 3)
    pill = sstep(0.2, 0.7, fbm(U, V, 10, 10, 243, 4))
    h = h * (1 - 0.4 * pill) + 0.0002 * pill
    c = ramp(np.clip(fbm(U, V, 6, 6, 244, 4) * 0.5 + 0.5 + (shade - 0.5) * 0.15, 0, 1),
             [(0, "#7c7264"), (0.5, "#8f8473"), (1, "#a09583")])
    c = mix(c, tint(c, 0.85), pill * 0.3)
    c = value_drift(c, U, V, 245, 0.06)
    return dict(h=h, col=c, smooth=0.06, metal=0.0, ao_radii=(0.001, 0.004, 0.015), ao_k=0.4, ao_paint=0.4,
                cavity=0.25, curv_r=(0.0006, 0.003), kuw=1, edge=0.15)


@material("linen", 1.0, "cloth", "Undyed linen (plain weave, slubby): shirts, aprons, bed sheets, awnings, sacking. Tint in Unity.")
def linen(f):
    U, V = f.U, f.V
    h, shade, top = _weave(f, 340, False, 251, 0.0005, thick_var=0.9)
    h = tg.blur(h, 0.6) + 0.00015 * fbm(U, V, 100, 100, 252, 3)
    crease = ridged(*warp(f, U, V, 4, 0.05, 253), 3, 3, 254, 3)
    h = h + 0.0003 * sstep(0.9, 1.0, crease)
    c = ramp(np.clip(fbm(U, V, 5, 5, 255, 4) * 0.5 + 0.5 + (shade - 0.5) * 0.12, 0, 1),
             [(0, "#a69878"), (0.5, "#b6a98b"), (1, "#c3b79b")])
    c = value_drift(c, U, V, 256, 0.05)
    return dict(h=h, col=c, smooth=0.10, metal=0.0, ao_radii=(0.001, 0.004, 0.02), ao_k=0.4, ao_paint=0.4,
                cavity=0.25, curv_r=(0.0005, 0.003), kuw=1, edge=0.15)


@material("leather", 1.0, "cloth", "Brown vegetable-tanned leather: belts, straps, aprons (the Compact), saddlery, book covers, boots.")
def leather(f):
    U, V = f.U, f.V
    w = worley(f, U, V, 260, 260, 261)
    grain = sstep(0.0, 0.0012, w["e"])
    Uw, Vw = warp(f, U, V, 6, 0.04, 262)
    cr = ridged(Uw, Vw, 8, 8, 263, 4)
    crease = sstep(0.90, 0.99, cr) * sstep(-0.2, 0.4, fbm(U, V, 4, 4, 264, 2))
    base = fbm(U, V, 4, 4, 265, 4)
    h = 0.0002 * grain - 0.00025 * crease + 0.0008 * base
    scuff = sstep(0.25, 0.7, fbm(U, V, 9, 9, 266, 4))
    oil = sstep(0.0, 0.6, fbm(U, V, 3, 3, 267, 3))
    c = ramp(np.clip(base * 0.5 + 0.5, 0, 1), [(0, "#4e3322"), (0.5, "#64432b"), (1, "#7a5638")])
    c = mix(c, tint(c, 0.7), oil * 0.4)
    c = mix(c, col("#957457", c.shape[:2]), scuff * 0.35)
    c = mix(c, tint(c, 0.85), crease * 0.25)
    c = value_drift(c, U, V, 268, 0.06)
    sm = 0.32 + 0.12 * oil - 0.15 * scuff
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.001, 0.004, 0.015), ao_k=0.5, ao_paint=0.4,
                cavity=0.3, curv_r=(0.0006, 0.003), kuw=2, edge=0.2)


# ======================================================================================================================
# The Diggings (added by section 2.2, Boomtown): canvas, tarred canvas, tar paper. Building-scale 4 m tiles.
# ======================================================================================================================

def _canvas_base(f, seed):
    """Heavy duck canvas sewn from 0.8 m widths: seams run along V (ridge to eave on a tent), so U crosses them.
    Returns U, V, h, seam mask, panel random number, crease field."""
    U, V = f.U, f.V
    widths = 5                                                  # 5 widths of 0.8 m per 4 m tile
    x = U * widths + 0.5                                         # the U wrap runs mid-width, not along a seam
    pid = np.floor(x).astype(np.int64) % widths
    fx = (x - np.floor(x)) * (f.tu / widths)                     # metres across the width
    d = np.minimum(fx, f.tu / widths - fx)                       # distance to the nearest seam (m)
    wob = 0.004 * fbm(U, V, 3, 12, seed, 2)
    seam = sstep(0.022, 0.016, d + wob)                          # 3 cm flat-felled seam
    stitch = seam * sstep(0.35, 0.8, np.sin(2 * np.pi * V * f.tv / 0.006) * 0.5 + 0.5) * \
        (sstep(0.003, 0.0, np.abs(d - 0.006)) + sstep(0.003, 0.0, np.abs(d - 0.017)))
    pr = id_rand(pid, seed + 1)
    weave = 0.00012 * (np.sin(2 * np.pi * U * f.tu / 0.0035) + np.sin(2 * np.pi * V * f.tv / 0.0035))
    Uw, Vw = warp(f, U, V, 3, 0.25, seed + 2)
    crease = ridged(Uw, Vw, 3, 4, seed + 3, 3)                   # soft wrinkles where the cloth was pulled
    h = 0.0015 * seam - 0.0004 * stitch + 0.0025 * fbm(U, V, 4, 4, seed + 4, 3) + 0.0012 * sstep(0.7, 1.0, crease)
    h = h + weave + 0.0003 * fbm(U, V, 40, 40, seed + 5, 2)
    return U, V, h, seam, stitch, pr, crease


@material("canvas", 4.0, "cloth", "The Diggings: heavy cream duck canvas for tents, wall tents, awnings, wagon covers. Seams every 0.8 m along V (ridge to eave); U across them.")
def canvas(f):
    U, V, h, seam, stitch, pr, crease = _canvas_base(f, 301)
    t = np.clip(fbm(U, V, 5, 5, 310, 4) * 0.5 + 0.5, 0, 1)
    c = ramp(t, [(0, "#b8ab8a"), (0.45, "#c9bd9c"), (1, "#d8cdb0")])
    c = c * (0.95 + 0.08 * pr[0])[..., None]                     # each width from a different bolt
    c = mix(c, tint(c, 0.86), seam * 0.5)
    c = mix(c, tint(c, 0.6), stitch * 0.6)
    # Water marks: soft blotches with a slightly darker tide line.
    wm = fbm(U, V, 4, 4, 311, 4)
    tide = sstep(0.05, 0.0, np.abs(wm - 0.32)) * sstep(0.0, 0.4, fbm(U, V, 3, 3, 312, 2))
    blot = sstep(0.32, 0.5, wm)
    c = mix(c, col("#a89a7b", c.shape[:2]), blot * 0.35)
    c = mix(c, col("#8e8064", c.shape[:2]), tide * 0.35)
    # Faint mildew specks, very sparse.
    mil = sstep(0.55, 0.75, fbm(U, V, 60, 60, 313, 2)) * sstep(0.3, 0.6, fbm(U, V, 3, 3, 314, 2))
    c = mix(c, col("#6f6d5c", c.shape[:2]), mil * 0.35)
    c = mix(c, tint(c, 1.06), sstep(0.75, 1.0, crease) * 0.4)
    c = area_shift(c, U, V, 315, 0.3)
    c = value_drift(c, U, V, 316, 0.05)
    return dict(h=h, col=c, smooth=0.08 + 0.02 * blot, metal=0.0, ao_radii=(0.003, 0.02, 0.08), ao_k=0.4, ao_paint=0.3,
                cavity=0.2, curv_r=(0.002, 0.012), kuw=2, edge=0.12)


@material("canvas_tarred", 4.0, "cloth", "Tarpaulin: canvas dressed with tar and oil, dark brown; lean-to sheets, shack roofs, cart covers. Seams like canvas.")
def canvas_tarred(f):
    U, V, h, seam, stitch, pr, crease = _canvas_base(f, 321)
    t = np.clip(fbm(U, V, 5, 5, 330, 4) * 0.5 + 0.5, 0, 1)
    c = ramp(t, [(0, "#2f2820"), (0.5, "#3d3428"), (1, "#4c4232")])
    c = c * (0.94 + 0.1 * pr[0])[..., None]
    # The dressing has worn thin on the folds and along the seams: the canvas shows through, brown-ochre.
    thin = np.clip(sstep(0.6, 0.95, crease) * 0.8 + seam * 0.4 + sstep(0.25, 0.6, fbm(U, V, 8, 8, 331, 4)) * 0.5, 0, 1)
    c = mix(c, col("#6b5a3f", c.shape[:2]), thin * 0.55)
    c = mix(c, tint(c, 0.7), stitch * 0.5)
    # Glossy pools of fresh dressing and a few drips running down V.
    gloss = sstep(0.1, 0.5, fbm(U, V, 4, 4, 332, 3))
    drip = sstep(0.55, 0.8, fbm(U, V, 30, 2, 333, 3)) * sstep(0.0, 0.5, fbm(U, V, 4, 2, 334, 2))
    c = mix(c, col("#221c16", c.shape[:2]), np.clip(gloss * 0.3 + drip * 0.4, 0, 1))
    h = h + 0.0004 * gloss + 0.0006 * drip
    c = area_shift(c, U, V, 335, 0.3)
    c = value_drift(c, U, V, 336, 0.06)
    sm = 0.16 + 0.22 * gloss + 0.12 * drip - 0.08 * thin
    return dict(h=h, col=c, smooth=sm, metal=0.0, ao_radii=(0.003, 0.02, 0.08), ao_k=0.4, ao_paint=0.3,
                cavity=0.2, curv_r=(0.002, 0.012), kuw=2, edge=0.2)


@material("tar_paper", 4.0, "roof", "The Diggings: tarred roofing felt in 0.8 m courses, nailed along the laps; shack roofs. V runs up the slope; 5 courses per tile.")
def tar_paper(f):
    U, V = f.U, f.V
    rows = [0.8] * 5
    Vw = V + fbm(U, V, 6, 3, 341, 2) * 0.004 / f.tv
    c_ = courses(f, U, Vw, rows, rand_lens(1.6, 2.6, f.tu), 342, edge_clear=0.1)
    r0, r1, r2, r3 = id_rand(c_["id"], 343)
    lu, lv, w, hh = c_["lu"], c_["lv"], c_["w"], c_["h"]
    # Each sheet laps over the one below: a raised step at its bottom edge (lv = 0) and an end lap where two rolls meet.
    lap = sstep(0.0, 0.012, lv)
    endlap = sstep(0.04, 0.0, np.minimum(lu, w - lu))
    # Nail heads 3 cm above the bottom edge, every 10 cm, and along the end laps.
    nx = (U * f.tu) % 0.1; ny = lv - 0.03
    nail = sstep(0.006, 0.003, np.hypot(np.minimum(nx, 0.1 - nx), ny))
    ex = np.minimum(lu, w - lu) - 0.025; ey = (lv % 0.12) - 0.06
    nail = np.maximum(nail, sstep(0.006, 0.003, np.hypot(ex, ey)))
    blister = sstep(0.55, 0.8, fbm(U, V, 30, 30, 344, 3)) * sstep(0.1, 0.5, fbm(U, V, 4, 4, 345, 2))
    wrinkle = ridged(*warp(f, U, V, 6, 0.05, 346), 8, 6, 347, 3)
    Uc, Vc = warp(f, U, V, 10, 0.03, 348)
    crack = sstep(0.025, 0.0, np.abs(pnoise(Uc, Vc, 14, 9, 349))) * sstep(0.2, 0.55, fbm(U, V, 4, 4, 350, 3))
    tear = sstep(0.62, 0.7, fbm(U, V, 6, 6, 351, 4)) * sstep(0.05, 0.25, lv / hh)
    h = 0.0025 * (1 - np.clip(lv / hh, 0, 1)) + 0.0006 * lap + 0.0015 * endlap + 0.0012 * nail + 0.0015 * blister + 0.0008 * sstep(0.85, 1.0, wrinkle)
    h = h - 0.001 * crack - 0.0015 * tear + 0.0003 * fbm(U, V, 80, 80, 352, 2)
    t = np.clip(fbm(U, V, 6, 6, 353, 4) * 0.5 + 0.5, 0, 1)
    c = ramp(t, [(0, "#1d1b19"), (0.5, "#272421"), (1, "#312d28")])
    c = c * (0.92 + 0.14 * r0)[..., None]                       # each roll a slightly different batch
    # Grey mineral bloom where the sun has dried the tar; strongest toward the top of each course.
    bloom = sstep(-0.2, 0.6, fbm(U, V, 5, 5, 354, 4)) * (0.5 + 0.5 * np.clip(lv / hh, 0, 1))
    c = mix(c, col("#5d5850", c.shape[:2]), bloom * 0.45)
    c = mix(c, col("#6b5b45", c.shape[:2]), np.maximum(crack, tear) * 0.6)     # felt shows in the cracks
    c = mix(c, tint(c, 0.6), sstep(hh - 0.02, hh, lv) * 0.6)    # shadow under the lip of the sheet above
    c = mix(c, col("#4d4a45", c.shape[:2]), nail * 0.8)
    c = area_shift(c, U, V, 355, 0.25)
    c = value_drift(c, U, V, 356, 0.06)
    sm = 0.30 - 0.18 * bloom + 0.1 * blister - 0.15 * np.maximum(crack, tear)
    return dict(h=h, col=c, smooth=sm, metal=0.15 * nail, ao_radii=(0.003, 0.015, 0.06), ao_k=0.6, ao_paint=0.35,
                cavity=0.25, curv_r=(0.002, 0.01), kuw=2, edge=0.15)
