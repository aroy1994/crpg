"""The two 2K trim sheets for building kits: timber (beams, boards, carved edges) and stone (sills, quoins, coping...).

Each sheet is 4 m x 4 m at 512 px per metre. Bands run the full width and repeat seamlessly along U (4 m period);
across V they do not tile: each band is one strip with its own edge profile (its long edges are the arrises of a beam
or the edges of a stone). 8 px gutters separate the bands. Band layout goes to trims.json (read by matlib.band()).

blender.exe --background --factory-startup --python materials/trims.py -- [trim_timber] [trim_stone]
"""
import sys, os, json, time
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
import texgen as tg
from texgen import fbm, pnoise, ridged, worley, cell_rand, id_rand, sstep, ramp, mix, tint, hue_shift, hexc

T = 4.0
PXM = 512
GUT = 8


def layout(bands):
    """bands: [(name, px, use)] from the top of the sheet down. Returns {name: dict(r0, r1 rows (bottom-up), v0, v1)}."""
    n = int(T * PXM)
    total = sum(b[1] for b in bands) + GUT * (len(bands) + 1)
    assert total <= n, total
    top = n - GUT; out = {}
    for name, px, use in bands:
        r1 = top; r0 = top - px
        out[name] = dict(r0=r0, r1=r1, v0=r0 / n, v1=r1 / n, height_m=px / PXM, px=px, use=use)
        top = r0 - GUT
    return out


def bevel(t, hh, r, depth):
    """Rounded arris at both long edges of a band: 0 at the edge, depth once r metres in."""
    e = np.minimum(t, hh - t)
    return depth * np.sqrt(np.clip(e / r, 0, 1))


def joints(U, lens_m, seed):
    """Positions along U split into pieces (lengths in metres, rescaled to T). Returns (id, distance to a joint in m, local u)."""
    rng = np.random.default_rng(seed)
    L = np.asarray(lens_m, float); L = L * T / L.sum()
    off = rng.random() * T
    bc = np.concatenate([[0], np.cumsum(L)])
    uu = (U * T + off) % T
    k = np.clip(np.searchsorted(bc, uu, side="right") - 1, 0, len(L) - 1)
    lu = uu - bc[k]
    return k, np.minimum(lu, L[k] - lu).astype(np.float32), lu.astype(np.float32)


def rlens(seed, lo, hi):
    rng = np.random.default_rng(seed); out = []
    while sum(out) < T - lo:
        out.append(rng.uniform(lo, hi))
    return out


# ----------------------------------------------------------------------------------------------------------------------
# Wood
# ----------------------------------------------------------------------------------------------------------------------

WOODS = {
    "weathered": dict(pal=[(0, "#6a6357"), (0.5, "#7f7668"), (1, "#938a7a")], late="#4c4034", sm=0.13, crack=1.0, brown=0.35),
    "dark": dict(pal=[(0, "#3a322b"), (0.5, "#463c33"), (1, "#54493e")], late="#2a231d", sm=0.2, crack=0.6, brown=0.0),
    "raw": dict(pal=[(0, "#b8996a"), (0.5, "#c8ab7c"), (1, "#d6bc90")], late="#a07d4e", sm=0.22, crack=0.15, brown=0.0),
    "new": dict(pal=[(0, "#7d5a36"), (0.5, "#94703f"), (1, "#a9834f")], late="#5e4128", sm=0.30, crack=0.1, brown=0.0),
}


def wood(U, V, seed, kind, across=False):
    """Colour, height and smoothness of a wood surface. Grain runs along U (or along V if across)."""
    w = WOODS[kind]
    if across:
        a, b = V, U
        f = lambda cu, cv, s, o=3: fbm(U, V, cv, cu, s, o)
    else:
        a, b = U, V
        f = lambda cu, cv, s, o=3: fbm(U, V, cu, cv, s, o)
    G = b + f(3, 6, seed) * 0.006
    ring = 0.5 + 0.5 * np.sin(2 * np.pi * (340 * G + 2.0 * f(2, 8, seed + 1)))
    late = sstep(0.55, 0.95, ring)
    fib = f(6, 400, seed + 2)
    streak = f(3, 50, seed + 3, 4)
    c = ramp(np.clip(streak * 0.5 + 0.5, 0, 1), w["pal"])
    if w["brown"]:
        c = mix(c, tg.col("#6e5a43", c.shape[:2]), sstep(-0.2, 0.5, f(3, 10, seed + 4)) * w["brown"])
    c = mix(c, tg.col(w["late"], c.shape[:2]), late * 0.45)
    if kind == "raw":   # sap and resin streaks in fresh softwood
        c = mix(c, tg.col("#a8803f", c.shape[:2]), sstep(0.45, 0.8, f(4, 30, seed + 5)) * 0.4)
    ck = np.abs(f(2, 160, seed + 6, 1))
    crack = sstep(0.025, 0.004, ck) * sstep(0.25, 0.5, f(8, 6, seed + 7, 2)) * w["crack"]
    c = mix(c, tg.col("#2b241d", c.shape[:2]), crack * 0.85)
    h = 0.0012 * fib - (0.002 if kind in ("weathered", "dark") else 0.0006) * late - 0.005 * crack
    sm = w["sm"] + 0.04 * (1 - late)
    return c, h, sm


def build_timber():
    bands = [
        ("beam_wide_weathered", 160, "Old Dell framing: posts, sills, wall plates, tie beams (faces up to ~0.3 m)."),
        ("beam_wide_dark", 160, "Sooted or tarred beams: smithy, inn taproom, chimney breasts, old interiors."),
        ("beam_wide_raw", 160, "The Diggings: raw pale sawn timber, still sappy."),
        ("beam_narrow_weathered", 96, "Studs, braces, rafters, door frames (faces ~0.19 m)."),
        ("beam_narrow_raw", 96, "Diggings studs, props, scaffold, fence rails."),
        ("boards_weathered", 288, "Three weathered boards (0.19 m each) with butt joints and nails: cladding, floors, shutters, gables."),
        ("boards_raw", 288, "Three raw boards: Diggings shack walls, plank walks, crates at building scale."),
        ("boards_oak_new", 160, "Two new oak boards (0.16 m): new doors, the guildhall floor, furniture tops."),
        ("door_strap", 128, "Boards running ACROSS the band with an iron strap and rivets along it: map across a door at hinge height."),
        ("carved_rope", 96, "Rope-twist moulding (rounded): bressummers, jetty fascia, porch beams on better houses."),
        ("carved_dentil", 96, "Dentil course over a bead: eaves boards, the guildhall cornice."),
        ("carved_chip", 96, "Chip-carved zigzag of triangles: Old Dell folk carving on lintels and gable boards."),
        ("strip_weathered", 48, "Thin strips (~0.09 m): window frames, mullions, laths, trims."),
        ("strip_raw", 48, "Raw thin strips: Diggings battens and frames."),
    ]
    lay = layout(bands)
    n = int(T * PXM)
    f = tg.Field(T, n=n)
    U, V = f.U, f.V
    H = np.zeros((n, n), np.float32); C = np.tile(hexc("#2e2822"), (n, n, 1)).astype(np.float32)
    S = np.full((n, n), 0.15, np.float32); M = np.zeros((n, n), np.float32)
    for i, (name, px, use) in enumerate(bands):
        b = lay[name]; sl = slice(b["r0"], b["r1"])
        u = U[sl]; v = V[sl]
        hh = px / PXM
        t = (np.arange(px, dtype=np.float32)[:, None] + 0.5) / PXM * np.ones((1, n), np.float32)
        seed = 1000 + 37 * i
        kind = "weathered" if "weathered" in name or name.startswith("carved") else ("raw" if "raw" in name else ("dark" if "dark" in name else "new"))
        if name == "door_strap":
            kind = "weathered"
        c, h, sm = wood(u, v, seed, kind, across=(name == "door_strap"))
        m = np.zeros_like(h)
        if name.startswith("beam") or name.startswith("strip"):
            br = 0.02 if name.startswith("beam") else 0.008
            prof = bevel(t, hh, br, 0.012 if name.startswith("beam") else 0.005)
            adze = 0.0
            if name.startswith("beam") and kind != "raw":   # hewn: shallow adze scallops along the length
                adze = -0.0009 * (0.5 + 0.5 * np.cos(2 * np.pi * (44 * u + 0.8 * fbm(u, v, 6, 6, seed + 9, 2)))) \
                       * sstep(-0.3, 0.3, fbm(u, v, 5, 3, seed + 10, 2))
            h = h + prof + adze
            c = mix(c, tint(c, 1.18), sstep(0.004, 0.0, np.minimum(t, hh - t)) * 0.5)   # worn, lighter arrises
        elif name.startswith("boards"):
            nb = 3 if px == 288 else 2
            bh = hh / nb
            k = np.minimum((t / bh).astype(int), nb - 1)
            tb = t - k * bh
            prof = bevel(tb, bh, 0.006, 0.006)
            jid = np.zeros_like(t, dtype=np.int64); jd = np.full_like(t, 9.0)
            for kb in range(nb):
                ji, jdist, _ = joints(u, rlens(seed + kb, 1.3, 2.6), seed + kb)
                sel = k == kb
                jd[sel] = jdist[sel]; jid[sel] = ji[sel] + 100 * kb
            r = id_rand(jid, seed, 3)
            c = np.clip(c * (0.86 + 0.26 * r[0])[..., None], 0, 1)
            gap = sstep(0.0015, 0.004, jd)
            prof = prof * gap
            # Nails: two heads near every butt joint.
            nail = np.zeros_like(t)
            for side in (0.035,):
                for tt in (0.28, 0.72):
                    dd = np.sqrt((jd - side) ** 2 + (tb - tt * bh) ** 2)
                    nail = np.maximum(nail, sstep(0.007, 0.004, dd))
            h = h + prof + 0.0012 * nail
            c = mix(c, tg.col("#3c3a38", c.shape[:2]), nail * 0.9)
            m = np.maximum(m, nail * 0.6)
            sm = sm + 0.15 * nail
        elif name == "door_strap":
            ji, jd, _ = joints(u, rlens(seed, 0.15, 0.24), seed)
            r = id_rand(ji, seed, 2)
            c = np.clip(c * (0.86 + 0.26 * r[0])[..., None], 0, 1)
            gap = sstep(0.0015, 0.004, jd)
            prof = bevel(t, hh, 0.004, 0.004) * gap
            s0, s1 = hh * 0.32, hh * 0.68
            strap = sstep(s0 - 0.002, s0 + 0.002, t) * sstep(s1 + 0.002, s1 - 0.002, t)
            _, rd, rl = joints(u, [0.16] * 25, seed + 3)
            rv = sstep(0.009, 0.006, np.sqrt((rd) ** 2 + (t - hh * 0.5) ** 2) + 0.0 * rl)
            iron = ramp(np.clip(fbm(u, v, 30, 4, seed + 4, 3) * 0.5 + 0.5, 0, 1), [(0, "#3d3c3a"), (0.6, "#55524d"), (1, "#6b4a33")])
            c = mix(c, iron, strap); c = mix(c, tint(iron, 1.25), rv * strap)
            h = h + prof + strap * (0.004 + 0.0004 * fbm(u, v, 80, 8, seed + 5, 2)) + rv * strap * 0.003
            m = strap * 0.7
            sm = sm * (1 - strap) + strap * 0.35
        elif name == "carved_rope":
            y = t / hh * 2 - 1
            dome = np.sqrt(np.clip(1 - y * y, 0, 1))
            tw = 0.5 + 0.5 * np.sin(2 * np.pi * (57 * u + t / hh * 1.2))
            groove = sstep(0.25, 0.0, tw)
            h = h * 0.5 + dome * 0.022 + dome * 0.006 * tw
            c = mix(c, tint(c, 0.6), groove * 0.6)
            c = mix(c, tint(c, 1.15), sstep(0.7, 1.0, tw) * dome * 0.4)
        elif name == "carved_dentil":
            x = (u * 40) % 1.0
            up = t > hh * 0.4
            block = sstep(0.0, 0.06, x) * sstep(0.62, 0.56, x) * up
            yb = t / hh
            bead = np.sqrt(np.clip(1 - ((yb - 0.2) / 0.13) ** 2, 0, 1)) * (yb < 0.36)
            h = h * 0.5 + block * 0.02 * sstep(0.4, 0.46, yb) * sstep(1.0, 0.94, yb) + bead * 0.008 + bevel(t, hh, 0.004, 0.003)
            c = mix(c, tint(c, 0.62), (up & (block < 0.5)) * 0.55)
        elif name == "carved_chip":
            x = (u * 50) % 1.0
            y = t / hh
            tri = 1 - np.abs(2 * x - 1)
            lo = y < 0.5; yy = np.where(lo, y * 2, (1 - y) * 2)   # two rows, mirrored
            tri2 = np.where(lo, tri, 1 - tri)
            inside = (yy < tri2 * 0.92) & (yy > 0.06)
            d = np.minimum(yy - 0.06, (tri2 * 0.92 - yy) * 0.5)
            pocket = -np.clip(d * 6, 0, 1) * 0.006 * inside
            h = h * 0.6 + pocket + bevel(t, hh, 0.004, 0.003)
            c = mix(c, tint(c, 0.62), np.clip(-pocket / 0.006, 0, 1) * 0.6)
        H[sl] = h; C[sl] = c; S[sl] = sm; M[sl] = m
    U0, V0 = f.U, f.V
    C = hue_shift(C, fbm(U0, V0, 2, 2, 77, 3) * 0.3)
    return f, H, C, S, M, lay


# ----------------------------------------------------------------------------------------------------------------------
# Stone
# ----------------------------------------------------------------------------------------------------------------------

def stone_face(u, v, seed, rough=1.0, pal=None):
    pal = pal or [(0, "#a99d87"), (0.4, "#b9ad95"), (0.7, "#c4b9a0"), (1, "#cfc4ab")]
    t = np.clip(fbm(u, v, 6, 6, seed, 4) * 0.5 + 0.5, 0, 1)
    c = ramp(t, pal)
    c = mix(c, tg.col("#a88f62", c.shape[:2]), sstep(0.1, 0.6, fbm(u, v, 5, 5, seed + 1, 3)) * 0.3)
    c = mix(c, tg.col("#8f908b", c.shape[:2]), sstep(0.2, 0.7, fbm(u, v, 4, 4, seed + 2, 3)) * 0.25)
    tool = 0.5 + 0.5 * np.sin(2 * np.pi * (333 * u + 333 * v))
    h = 0.0025 * rough * fbm(u, v, 30, 30, seed + 3, 4) + 0.0004 * tool
    return c, h


def build_stone():
    bands = [
        ("sill", 128, "Window sills and thresholds (0.25 m face): dressed limestone, rounded top arris."),
        ("sill_thin", 80, "Thin sills, door steps' faces, shelf stones (0.16 m)."),
        ("quoin", 256, "Dressed corner stones, alternating long and short (0.5 m): map vertically up a corner."),
        ("quoin_rough", 256, "Rock-faced quoins with a smooth margin: the guildhall, the counting house, the mill."),
        ("coping", 160, "Wall coping (0.31 m): weathered rounded top and a drip groove near the bottom."),
        ("coping_mossy", 160, "Coping with moss and damp on top: garden walls, the mill race, the churchyard."),
        ("lintel", 192, "Long lintel and jamb stones (0.375 m) with a chamfer."),
        ("plinth", 192, "Base course: big rough blocks, damp and splash dirt at the bottom of the band."),
        ("moulding", 96, "Roll moulding with fillets: chapel doors and windows, the guildhall."),
        ("string_course", 64, "Plain string course with a chamfered lower edge (0.125 m)."),
        ("step", 160, "Step treads (0.31 m): dished and polished in the middle by feet."),
        ("kerb", 128, "Kerb and edging stones (0.25 m): rounded top, for cobble edges and gutters."),
    ]
    lay = layout(bands)
    n = int(T * PXM)
    f = tg.Field(T, n=n)
    U, V = f.U, f.V
    H = np.zeros((n, n), np.float32); C = np.tile(hexc("#5f5a52"), (n, n, 1)).astype(np.float32)
    S = np.full((n, n), 0.15, np.float32); M = np.zeros((n, n), np.float32)
    for i, (name, px, use) in enumerate(bands):
        b = lay[name]; sl = slice(b["r0"], b["r1"])
        u = U[sl]; v = V[sl]
        hh = px / PXM
        t = (np.arange(px, dtype=np.float32)[:, None] + 0.5) / PXM * np.ones((1, n), np.float32)
        y = t / hh
        seed = 2000 + 41 * i
        lens = {"quoin": None, "quoin_rough": None, "lintel": (1.0, 1.6), "plinth": (0.6, 1.1), "step": (0.8, 1.3),
                "kerb": (0.7, 1.2), "coping": (0.6, 0.95), "coping_mossy": (0.6, 0.95), "sill": (0.9, 1.4),
                "sill_thin": (0.7, 1.2), "moulding": (0.7, 1.1), "string_course": (0.8, 1.3)}[name]
        if lens is None:
            rng = np.random.default_rng(seed); L = []
            while sum(L) < T - 0.3:
                L += [rng.uniform(0.55, 0.65), rng.uniform(0.32, 0.4)]
            jl = L
        else:
            jl = rlens(seed, *lens)
        ji, jd, lu = joints(u, jl, seed)
        r = id_rand(ji, seed, 4)
        c, h = stone_face(u, v, seed, rough=1.6 if name in ("quoin_rough", "plinth") else 1.0)
        c = np.clip(c * (0.9 + 0.18 * r[1])[..., None], 0, 1)
        jw = 0.005 + 0.003 * r[2]
        e = np.minimum(jd - jw, np.minimum(t, hh - t))
        edge_noise = 0.006 * fbm(u, v, 40, 40, seed + 5, 3)
        e = e + edge_noise
        prof = 0.010 * np.sqrt(np.clip(e / 0.02, 0, 1))
        sm = 0.16 + 0.04 * r[3]
        if name in ("sill", "sill_thin"):
            prof = prof + 0.008 * np.sqrt(np.clip((hh - t) / 0.04, 0, 1)) - 0.008
        if name == "quoin_rough":
            # Pitched (rock) face: broad lumps, blurred so they read as tooled stone, not paving.
            facet = 0.016 * fbm(u, v, 14, 14, seed + 6, 4) + 0.006 * ridged(u, v, 10, 10, seed + 7, 2)
            margin = sstep(0.035, 0.06, e)
            h = h + facet * margin
            c = mix(c, tint(c, 0.88), margin * 0.3)
        if name in ("coping", "coping_mossy"):
            prof = prof + 0.012 * np.sqrt(np.clip((hh - t) / 0.08, 0, 1)) - 0.012
            prof = prof - 0.006 * np.exp(-((t - hh * 0.14) / 0.008) ** 2)
            c = mix(c, tint(c, 0.82), sstep(0.5, 1.0, y) * 0.25)
        if name == "coping_mossy":
            moss = sstep(0.45, 0.95, y + 0.3 * fbm(u, v, 20, 4, seed + 7, 3)) * sstep(-0.3, 0.3, fbm(u, v, 8, 2, seed + 8, 3))
            c = mix(c, ramp(np.clip(fbm(u, v, 40, 6, seed + 9, 2) * 0.5 + 0.5, 0, 1), [(0, "#46512c"), (1, "#66703a")]), moss * 0.85)
            h = h + 0.003 * moss * (0.5 + 0.5 * fbm(u, v, 90, 12, seed + 10, 2))
            c = mix(c, tint(c, 0.75), sstep(0.5, 0.0, y) * 0.35 * sstep(-0.2, 0.4, fbm(u, v, 30, 2, seed + 11, 2)))
            sm = sm - 0.06 * moss
        if name == "lintel":
            prof = prof - 0.012 * sstep(0.025, 0.0, np.minimum(t, hh - t))
        if name == "plinth":
            damp = sstep(0.55, 0.0, y + 0.15 * fbm(u, v, 12, 3, seed + 12, 3))
            c = mix(c, c * np.array([0.62, 0.62, 0.58], np.float32), damp * 0.8)
            c = mix(c, tg.col("#5e4a35", c.shape[:2]), sstep(0.25, 0.0, y) * sstep(-0.2, 0.5, fbm(u, v, 60, 6, seed + 13, 2)) * 0.6)
            sm = sm + 0.12 * damp
        if name == "moulding":
            roll = np.sqrt(np.clip(1 - ((y - 0.5) / 0.32) ** 2, 0, 1))
            fil = ((y > 0.1) & (y < 0.16)) | ((y > 0.84) & (y < 0.9))
            prof = prof * 0.4 + roll * 0.02 + fil * 0.006
            c = mix(c, tint(c, 0.72), ((y < 0.18) | (y > 0.82)) * (1 - fil) * 0.4)
        if name == "string_course":
            prof = prof - 0.012 * sstep(0.35, 0.0, y)
        if name == "step":
            dish = (1 - (2 * y - 1) ** 2) * (0.6 + 0.4 * np.sin(np.pi * np.clip(lu / np.maximum(lu + jd, 1e-3), 0, 1)))
            prof = prof - 0.006 * dish
            c = mix(c, tint(c, 1.12), dish * 0.4)
            sm = sm + 0.14 * dish
        if name == "kerb":
            prof = prof + 0.016 * np.sqrt(np.clip((hh - t) / 0.06, 0, 1)) - 0.016
            c = mix(c, tint(c, 0.8), sstep(0.3, 0.0, y) * 0.4)
        joint = sstep(0.0, 0.002, e)
        c = mix(tg.col("#837a6a", c.shape[:2]), c, joint)
        H[sl] = h + prof; C[sl] = c; S[sl] = sm
    C = hue_shift(C, fbm(U, V, 2, 2, 78, 3) * 0.3)
    return f, H, C, S, M, lay


SHEETS = {
    "trim_timber": (build_timber, "Timber trim sheet: beams, boards, carved edges (Old Dell weathered oak, Diggings raw timber)."),
    "trim_stone": (build_stone, "Stone trim sheet: dressed limestone sills, quoins, coping, lintels, mouldings, steps, kerbs."),
}

if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    which = [a for a in args if a in SHEETS] or list(SHEETS)
    jp = os.path.join(HERE, "trims.json")
    lib = json.load(open(jp)) if os.path.exists(jp) else {}
    for name in which:
        t0 = time.time()
        fn, use = SHEETS[name]
        f, H, C, S, M, lay = fn()
        files, base, nrm, stats = tg.finish(name, f, H, C, S, M, os.path.join(HERE, "maps", name),
                                            ao_radii=(0.006, 0.02, 0.06), ao_k=0.6, kuw=2, curv_r=(0.003, 0.015),
                                            edge=0.35, cavity=0.2, ao_paint=0.4)
        tg.flat_preview(os.path.join(HERE, "previews", "%s_flat.png" % name), base, nrm, reps=1)
        lib[name] = dict(tile_m=T, px_per_m=PXM, kind="trim", use=use,
                         files={k: os.path.relpath(v, HERE).replace("\\", "/") for k, v in files.items()},
                         gutter_px=GUT, bands={k: {kk: (round(vv, 6) if isinstance(vv, float) else vv) for kk, vv in b.items()}
                                               for k, b in lay.items()}, **stats)
        json.dump(lib, open(jp, "w"), indent=1)
        print("BUILT %s %.1f s" % (name, time.time() - t0))
    print("DONE")
