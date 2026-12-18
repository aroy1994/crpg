"""r3 ground cover: the shared atlas `ground_cover` (2048 x 2048, alpha-cut cards), autumn.

    blender.exe --background --factory-startup --python r3/groundcover/gc_atlas.py

Painted in numpy with the Nature set's proven painter (Nature/atlas.py: Canvas, leaf, stroke, grass, fern_frond), 2x
supersampled. Every cell is a card picture whose root sits on the middle of the cell's bottom edge, growing up (+V);
the moss cell is a top-down cushion (its card lies flat). Maps, as Nature's `nature_foliage`:
  T_ground_cover_BaseColor.png  RGB (sRGB), A = coverage (alpha clip at 0.5)
  T_ground_cover_Normal.png     tangent-space, OpenGL (+Y up the image)
  T_ground_cover_Mask.png       R metal 0, G AO, B curvature (0.5 flat), A smoothness
Colour bleeds into the transparent area so mips keep no dark fringe.
Season: autumn. Meadow grass turning olive and straw with seed heads, late flowers (yarrow and a few daisies; tansy and
hawkweed; scabious and Michaelmas aster, some gone to seed), bracken going rust, dock gone to rusty seed, ripe wheat,
kale (blue-green with a purple edge), reeds with brown bulrush heads.
"""
import os, sys, math, json
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(os.path.dirname(HERE))           # CRPG-blender-out
sys.path.insert(0, os.path.join(OUT, "Nature"))
sys.path.insert(0, os.path.join(OUT, "materials"))
import texgen as tg  # noqa: E402
import atlas as na  # noqa: E402   (Nature's painter; CELL 512, SS 2)

NAME = "ground_cover"
N = 2048
CELL = 512
# name: (col, row, cols, rows); row 0 is the bottom of the image (v = 0)
CELLS = {
    "grass_meadow": (0, 3, 1, 1), "grass_short": (1, 3, 1, 1), "grass_dry": (2, 3, 1, 1), "grass_turning": (3, 3, 1, 1),
    "flowers_white": (0, 2, 1, 1), "flowers_yellow": (1, 2, 1, 1), "flowers_blue": (2, 2, 1, 1), "wheat": (3, 2, 1, 1),
    "fern_rust": (0, 1, 1, 1), "fern_olive": (1, 1, 1, 1), "dock_leaf": (2, 1, 1, 1), "reeds": (3, 0, 1, 2),
    "kale_leaf": (0, 0, 1, 1), "moss": (1, 0, 1, 1), "weed_stalks": (2, 0, 1, 1),
}
INSET = 2 / N


def cell_uv(name):
    c, r, w, h = CELLS[name]
    return (c * CELL / N + INSET, r * CELL / N + INSET, (c + w) * CELL / N - INSET, (r + h) * CELL / N - INSET)


H = na.H
MEADOW = [("#5f6a34", 3), ("#6c7038", 3), ("#4f5a2c", 2), ("#868046", 2), ("#9a8a50", 1)]
TURNING = [("#7a7640", 3), ("#8e8248", 3), ("#a8945a", 2), ("#5c6432", 2), ("#b49c62", 1)]
DRY = [("#a08c5a", 3), ("#8a7a4a", 3), ("#b09a64", 2), ("#76704a", 1)]
SHORT = [("#5a6232", 3), ("#66683a", 3), ("#4c5428", 2), ("#7c7a44", 2)]


# ---------------------------------------------------------------------------------------------------------- shapes

def sh_lance(s):
    """Dock leaf: long, broad-based lance with a slightly wavy margin."""
    w = 0.26 * np.maximum(np.sin(np.pi * np.clip(s, 0, 1) ** 0.75), 0) ** 0.8 * (1 - 0.25 * s)
    w = w * (1 + 0.05 * np.sin(s * 34))
    return np.where(s < 0.1, 0.02, w)


def sh_kale(s):
    """Kale leaf: long stalk, then a broad blade with a deeply ruffled edge."""
    w = 0.34 * np.maximum(np.sin(np.pi * np.clip((s - 0.18) / 0.82, 0, 1) ** 0.7), 0) ** 0.6
    w = w * (0.92 + 0.08 * np.sin(s * 15))   # a few soft lobes: a fine ruffle bands the baked height into stripes
    return np.where(s < 0.2, 0.026, w)


def sh_nettle(s):
    w = 0.32 * np.maximum(np.sin(np.pi * np.clip(s, 0, 1) ** 0.6), 0) * (1 - 0.1 * s) * (0.82 + 0.18 * np.abs(np.sin(s * 40)))
    return np.where(s < 0.08, 0.02, w)


# --------------------------------------------------------------------------------------------------------- painters

def flowers(cv, kind):
    """Late flowers among meadow grass. kind: white (yarrow, a few daisies), yellow (tansy, hawkweed),
    blue (devil's-bit scabious, Michaelmas aster). About a quarter of the heads have gone to brown seed."""
    rng = cv.rng
    na.grass(cv, TURNING if kind != "blue" else MEADOW, "#a8945c", 30, 0.35, 0.72, base_w=0.36)
    heads = []
    for i in range(8):
        x = 0.5 + rng.uniform(-0.32, 0.32)
        ang = math.pi / 2 + (0.5 - x) * 0.5 + rng.uniform(-0.1, 0.1)
        L = na.fit_len(x, 0.0, ang, rng.uniform(0.6, 0.9), top=0.9)
        st = na.curve((x, 0.0), ang, L, rng.uniform(-0.25, 0.25), 7)
        cv.stroke(st, np.linspace(0.0055, 0.0035, len(st)), H("#5a5e32"))
        for f in (0.25, 0.5):
            p, a = na.point_on(st, f)
            for side in (1, -1):
                cv.leaf(p[0], p[1], a + side * 0.75, 0.08, na.sh_dogwood, H("#56602e"), H("#7a6a3a"), None, hk=0.4,
                        sm=0.25, vein=0.1, midrib=0.3, shadow_k=0.2)
        heads.append((na.point_on(st, 1.0)[0], i))
    for p, i in heads:
        seedy = i % 4 == 3
        if kind == "white":
            if i % 3 == 2 and not seedy:      # ox-eye daisy, late: white rays round a yellow eye
                for k in range(13):
                    a = k / 13 * 2 * math.pi + rng.uniform(-0.08, 0.08)
                    cv.leaf(p[0], p[1], a, 0.042, na.sh_ellipse, H(["#e8e2d0", "#d8d2bc", "#efe9d8"][k % 3]), None, None,
                            hk=0.35, sm=0.25, vein=0.0, midrib=0.0, shadow_k=0.15)
                cv.disc(p[0], p[1], 0.014, H("#c8a030"))
            else:                              # yarrow: a flat head of tiny florets, browning
                cols = ["#9a7a52", "#7e6444", "#a8906a"] if seedy else ["#e2dac4", "#d4cab0", "#c4b494"]
                for k in range(22):
                    cv.disc(p[0] + rng.uniform(-0.055, 0.055), p[1] + rng.uniform(-0.012, 0.018), 0.009, H(cols[k % 3]))
        elif kind == "yellow":
            if i % 2 == 0:                     # tansy: flat-topped cluster of gold buttons
                cols = ["#8a6a34", "#7a5a2c", "#9a7a40"] if seedy else ["#c89a22", "#b88a1e", "#d4aa34"]
                for k in range(11):
                    cv.disc(p[0] + rng.uniform(-0.045, 0.045), p[1] + rng.uniform(-0.012, 0.02), rng.uniform(0.011, 0.015), H(cols[k % 3]))
            else:                              # hawkweed: small yellow ray flowers, or a grey-brown clock
                if seedy:
                    [cv.disc(p[0] + rng.uniform(-0.018, 0.018), p[1] + 0.02 + rng.uniform(-0.018, 0.018), 0.006, H("#c4b89c")) for _ in range(14)]
                else:
                    for k in range(16):
                        a = k / 16 * 2 * math.pi
                        cv.leaf(p[0], p[1], a, 0.034, na.sh_ellipse, H(["#d8a828", "#c89820", "#e2b83a"][k % 3]), None,
                                None, hk=0.35, sm=0.25, vein=0.0, midrib=0.0, shadow_k=0.15)
                    cv.disc(p[0], p[1], 0.01, H("#b07a1a"))
        else:
            if i % 2 == 0:                     # devil's-bit scabious: round blue-violet pompoms
                cols = ["#6e5a48", "#5e4a3a", "#7e6a54"] if seedy else ["#6a6aa8", "#5a5a98", "#7a78b4"]
                for k in range(14):
                    a = rng.uniform(0, 2 * math.pi); r = rng.uniform(0, 0.024)
                    cv.disc(p[0] + math.cos(a) * r, p[1] + 0.012 + math.sin(a) * r, 0.011, H(cols[k % 3]))
            else:                              # Michaelmas aster: lilac-blue rays, a gold eye
                for k in range(14):
                    a = k / 14 * 2 * math.pi + rng.uniform(-0.1, 0.1)
                    cv.leaf(p[0], p[1], a, 0.038, na.sh_ellipse, H(["#8a88c0", "#7a78b0", "#9a96c8"][k % 3]), None, None,
                            hk=0.4, sm=0.25, vein=0.0, midrib=0.0, shadow_k=0.15)
                cv.disc(p[0], p[1], 0.012, H("#c09a30"))


def wheat(cv):
    """Ripe wheat: gold stalks with heavy ears (two rows of grains and fine awns), dry drooping leaves."""
    rng = cv.rng
    stalks = []
    for i in range(13):
        x = 0.5 + rng.uniform(-0.26, 0.26)
        ang = math.pi / 2 + (0.5 - x) * 0.35 + rng.uniform(-0.08, 0.08)
        L = na.fit_len(x, 0.0, ang, rng.uniform(0.72, 0.9), top=0.84)
        stalks.append(na.curve((x, 0.0), ang, L, rng.uniform(-0.3, 0.3), 8))
    for st in stalks:
        for f in (0.15, 0.35):
            p, a = na.point_on(st, f)
            side = rng.choice([-1, 1])
            cv.leaf(p[0], p[1], a + side * rng.uniform(0.25, 0.6), rng.uniform(0.18, 0.28), na.sh_blade(0.12, 0.8),
                    H(rng.choice(["#b09654", "#a08648", "#9a8a5a"])), H("#7a6a3a"), None, bend=-side * 0.25, hk=0.5,
                    sm=0.2, vein=0.0, midrib=0.25, shadow_k=0.2)
    for st in stalks:
        cv.stroke(st, np.linspace(0.006, 0.004, len(st)), H("#b89a52"))
        tip, a = na.point_on(st, 1.0)
        d = np.array([math.cos(a), math.sin(a)])
        for k in range(9):                         # the ear: grains in two rows up the top of the stalk
            f = k / 8.0
            c = tip - d * 0.14 * (1 - f)
            for side in (1, -1):
                ga = a + side * 0.45
                cv.leaf(c[0], c[1], ga, 0.032 * (1 - 0.35 * f), na.sh_ellipse, H(rng.choice(["#d2b060", "#c4a050", "#dcbc6c"])),
                        H("#9a7a3a"), None, hk=0.55, sm=0.25, vein=0.0, midrib=0.0, shadow_k=0.25)
                aw = ga + side * 0.1 - side * 0.35
                cv.stroke([c + np.array([math.cos(ga), math.sin(ga)]) * 0.028,
                           c + np.array([math.cos(aw), math.sin(aw)]) * 0.09], [0.0016, 0.0008], H("#d8c084"), shadow_k=0.05)


def dock_leaf(cv):
    rng = cv.rng
    cv.stroke(na.curve((0.5, 0.0), math.pi / 2, 0.12, 0.0, 3), [0.016, 0.014, 0.013, 0.012], H("#6a3a24"))
    cv.leaf(0.5, 0.08, math.pi / 2 + rng.uniform(-0.05, 0.05), 0.86, sh_lance, H("#5a6430"), H("#6a3a22"), H("#9a4a26"),
            bend=0.06, hk=0.45, sm=0.3, vein=0.35, midrib=0.55, blotch=0.55, light=0.14, shadow_k=0.3)


def kale_leaf(cv):
    rng = cv.rng
    cv.leaf(0.5, 0.0, math.pi / 2 + rng.uniform(-0.04, 0.04), 0.96, sh_kale, H("#5e7052"), H("#5c3c4c"), H("#7e8656"),
            bend=0.05, hk=0.3, sm=0.35, vein=0.12, midrib=0.6, blotch=0.35, light=0.12, shadow_k=0.3)


def weed_stalks(cv):
    """Dock and nettle gone over: rusty seed spikes on tall stalks, a few dark serrated nettle leaves low down."""
    rng = cv.rng
    for i in range(4):
        x = 0.5 + rng.uniform(-0.18, 0.18)
        ang = math.pi / 2 + (0.5 - x) * 0.4 + rng.uniform(-0.05, 0.05)
        L = na.fit_len(x, 0.0, ang, rng.uniform(0.75, 0.94), top=0.95)
        st = na.curve((x, 0.0), ang, L, rng.uniform(-0.2, 0.2), 8)
        if i % 2 == 0:       # nettle
            cv.stroke(st, np.linspace(0.006, 0.0035, len(st)), H("#4a4a2a"))
            for f in np.linspace(0.12, 0.82, 6):
                p, a = na.point_on(st, f)
                for side in (1, -1):
                    cv.leaf(p[0], p[1], a + side * 1.0, 0.11 * (1.1 - 0.5 * f), sh_nettle, H(rng.choice(["#3e4a2a", "#4a5430", "#54582e"])),
                            H("#2e3a20"), H("#7a6a34"), hk=0.4, sm=0.25, vein=0.3, midrib=0.4, blotch=0.25, shadow_k=0.25)
        else:                # dock: branching rusty seed spikes
            cv.stroke(st, np.linspace(0.0075, 0.004, len(st)), H("#6a3a22"))
            for f in np.linspace(0.45, 1.0, 9):
                p, a = na.point_on(st, f)
                for side in (1, -1):
                    ba = a + side * 0.55
                    bl = 0.12 * (1.15 - f)
                    br = na.curve(p, ba, bl, -side * 0.4, 3)
                    cv.stroke(br, [0.0035, 0.003, 0.0025, 0.002], H("#6e3a20"))
                    for g in np.linspace(0.2, 1.0, 5):
                        q, _ = na.point_on(br, g)
                        cv.disc(q[0], q[1], 0.0085, H(rng.choice(["#8a3a1e", "#a04a24", "#6e2e18", "#9a5a2a"])))
            for f in (0.08, 0.2):
                p, a = na.point_on(st, f)
                side = rng.choice([-1, 1])
                cv.leaf(p[0], p[1], a + side * 0.5, 0.3, sh_lance, H("#5a5a2c"), H("#6a3a22"), H("#9a4a26"), bend=-side * 0.2,
                        hk=0.4, sm=0.3, vein=0.3, midrib=0.5, blotch=0.6, shadow_k=0.25)


def moss(cv):
    """A cushion of moss seen from above: soft rounded clumps of tiny fronds, darker in the hollows, some gone gold."""
    rng = cv.rng
    pal = [("#4a5a26", 4), ("#5a6a2c", 3), ("#3a4a20", 3), ("#7a7a36", 1), ("#8a7a3a", 1)]
    for k in range(9):            # cushions: centres inside a ragged round patch
        a = rng.uniform(0, 2 * math.pi); r = rng.uniform(0, 0.2)
        cx, cy = 0.5 + math.cos(a) * r, 0.5 + math.sin(a) * r
        R = rng.uniform(0.1, 0.17)
        base = na.pick(rng, pal)
        for j in range(int(520 * R / 0.15)):
            aa = rng.uniform(0, 2 * math.pi); rr = R * math.sqrt(rng.uniform(0, 1))
            x, y = cx + math.cos(aa) * rr, cy + math.sin(aa) * rr
            if not (0.03 < x < 0.97 and 0.03 < y < 0.97):
                continue
            edge = rr / R
            c = base * (1.12 - 0.35 * edge) * rng.uniform(0.85, 1.15)
            if rng.random() < 0.5:
                cv.disc(x, y, rng.uniform(0.006, 0.012), np.clip(c, 0, 1))
            else:
                cv.leaf(x, y, rng.uniform(0, 2 * math.pi), rng.uniform(0.018, 0.03), na.sh_blade(0.35, 0.6), np.clip(c, 0, 1),
                        None, None, hk=0.6, sm=0.15, vein=0.0, midrib=0.0, light=0.2, shadow_k=0.2)
    for k in range(18):           # a few gold spore stalks poking up
        x, y = 0.5 + rng.uniform(-0.25, 0.25), 0.5 + rng.uniform(-0.25, 0.25)
        cv.disc(x, y, 0.005, H("#b08a3a"))


def reeds(cv):
    """Reeds at the water's edge (1 x 2 cells): long grey-olive blades going straw, two or three brown bulrush heads."""
    rng = cv.rng
    pal = [("#7a7a48", 3), ("#8a8250", 2), ("#9c8e5c", 2), ("#626a3a", 2)]
    for i in range(22):
        x = 0.5 + rng.uniform(-0.3, 0.3) * rng.uniform(0.3, 1.0)
        lean = (x - 0.5) / 0.3 * 0.3 + rng.uniform(-0.12, 0.12)
        L = rng.uniform(1.1, 1.85)
        ang = math.pi / 2 - lean
        tx = x + math.cos(ang) * L
        if not 0.05 < tx < 0.95:
            ang = math.pi / 2 - lean * 0.3
        cv.leaf(x, 0.0, ang, min(L, 1.92), na.sh_blade(0.03 / L * 1.0, 0.8), na.pick(rng, pal), H("#a8945c"), None,
                bend=-np.sign(lean + 1e-3) * rng.uniform(0.02, 0.12), hk=0.6, sm=0.22, vein=0.0, midrib=0.3, light=0.15, shadow_k=0.22)
    for i in range(3):
        x = 0.5 + (i - 1) * 0.12 + rng.uniform(-0.03, 0.03)
        ang = math.pi / 2 + rng.uniform(-0.06, 0.06)
        L = rng.uniform(1.55, 1.8)
        st = na.curve((x, 0.0), ang, L, rng.uniform(-0.05, 0.05), 10)
        cv.stroke(st, np.linspace(0.008, 0.006, len(st)), H("#7a7246"))
        p, a = na.point_on(st, 0.9)
        d = np.array([math.cos(a), math.sin(a)])
        head = [p - d * 0.11, p - d * 0.06, p, p + d * 0.06, p + d * 0.1]
        cv.stroke(head, [0.022, 0.03, 0.031, 0.029, 0.02], H(rng.choice(["#5a3a24", "#4e3220", "#62422a"])), dark=0.6, shadow_k=0.35)
        tip, _ = na.point_on(st, 1.0)
        cv.stroke([p + d * 0.1, tip], [0.004, 0.002], H("#8a7a4a"))


def paint(name):
    c, r, w, h = CELLS[name]
    cv = na.Canvas(w, h, seed=sum(map(ord, name)) * 17 + 3)
    if name == "grass_meadow":
        na.grass(cv, MEADOW, "#a49a5c", 60, 0.55, 0.95, seeds=4, seed_col="#8a7a50")
    elif name == "grass_turning":
        na.grass(cv, TURNING, "#c0aa74", 60, 0.5, 0.95, seeds=6)
    elif name == "grass_dry":
        na.grass(cv, DRY, "#c4ae78", 56, 0.5, 0.92, seeds=12, seed_col="#9a8456")
    elif name == "grass_short":
        na.grass(cv, SHORT, "#9a9058", 80, 0.55, 0.95, w_lo=0.006, w_hi=0.009, base_w=0.42, seeds=0)
    elif name in ("flowers_white", "flowers_yellow", "flowers_blue"):
        flowers(cv, name.split("_")[1])
    elif name == "wheat":
        wheat(cv)
    elif name == "fern_rust":
        na.fern_frond(cv, [("#8a4e24", 3), ("#9c6030", 3), ("#74401e", 2), ("#a8783a", 1)])
    elif name == "fern_olive":
        na.fern_frond(cv, [("#6a6a30", 3), ("#7a6a34", 2), ("#5a5e2c", 2), ("#8a5a2a", 1)], alt="#9c6030")
    elif name == "dock_leaf":
        dock_leaf(cv)
    elif name == "kale_leaf":
        kale_leaf(cv)
    elif name == "weed_stalks":
        weed_stalks(cv)
    elif name == "moss":
        moss(cv)
    elif name == "reeds":
        reeds(cv)
    res = cv.finish()
    if name != "moss":
        # blades that run off a cell's side are cut square there, and a straight cut edge shows on the card: fade
        # coverage out over a ragged band (2-7 % of the width) at both sides so they end as soft, uneven tips
        A = res["A"]; ny, nx = A.shape
        x = (np.arange(nx) + 0.5) / nx
        rng = np.random.default_rng(len(name))
        y = np.arange(ny)
        band = 0.02 + 0.05 * (0.5 + 0.5 * np.sin(y / ny * 37.0 + rng.uniform(0, 6)) * np.sin(y / ny * 11.0 + rng.uniform(0, 6)))
        d = np.minimum(x[None, :], 1 - x[None, :])
        res["A"] = A * tg.sstep(0.0, 1.0, d / band[:, None])
    return res


def main():
    out_dir = os.path.join(HERE, "maps", NAME)
    os.makedirs(out_dir, exist_ok=True)
    C = np.zeros((N, N, 3), np.float32); A = np.zeros((N, N), np.float32)
    Nm = np.zeros((N, N, 3), np.float32); Nm[..., 2] = 1; Nm = Nm * 0.5 + 0.5
    AO = np.ones((N, N), np.float32); CV = np.full((N, N), 0.5, np.float32); SM = np.full((N, N), 0.3, np.float32)
    C[:] = tg.hexc("#6a6038")
    for name, (c, r, w, h) in CELLS.items():
        print("cell", name, flush=True)
        res = paint(name)
        sl = (slice(r * CELL, (r + h) * CELL), slice(c * CELL, (c + w) * CELL))
        C[sl] = res["C"]; A[sl] = res["A"]; Nm[sl] = res["N"]; AO[sl] = res["AO"]; CV[sl] = res["CV"]; SM[sl] = res["SM"]
    p = lambda tag: os.path.join(out_dir, "T_%s_%s.png" % (NAME, tag))
    tg.save_png(p("BaseColor"), np.dstack([C, A]))
    tg.save_png(p("Normal"), Nm)
    tg.save_png(p("Mask"), np.dstack([np.zeros_like(A), AO, CV, SM]))
    g = np.array([0.42, 0.44, 0.46], np.float32)
    rv = C * A[..., None] + g * (1 - A[..., None])
    rv[::CELL, :] = 0.15; rv[:, ::CELL] = 0.15
    os.makedirs(os.path.join(os.path.dirname(HERE), "previews"), exist_ok=True)
    tg.save_png(os.path.join(os.path.dirname(HERE), "previews", "ground_cover_atlas.png"), rv)
    lay = {k: dict(cell=list(v), uv=[round(x, 6) for x in cell_uv(k)]) for k, v in CELLS.items()}
    json.dump(dict(name=NAME, size=N, cell_px=CELL, cells=lay), open(os.path.join(out_dir, NAME + ".json"), "w"), indent=1)
    print("BUILT", NAME)


if __name__ == "__main__":
    main()
