"""Story: the old story objects (Tools/Blender/build_kit.py, "Story props"), rebuilt with their names, sizes and pivots,
and drawn from docs/world (Readables, Heraldry and Symbols, Starting Town and First Dungeon) and docs/story.
The three Story market stalls are not rebuilt here: Market (2.3) already replaces them (see NOTES.md). The tithe barn
is a building on the shared library (barn.py), not a baked prop. Front faces -Y."""
from common import *


def S(**o):
    d = dict(size=512, cage=0.006, ray=0.02); d.update(o); return d


# ---- papers ----------------------------------------------------------------------------------------------------------

def sheet(w, l, t=0.0012, curl=0.01, seed=0, mat="parchment", n=5):
    """A sheet of paper lying flat (w along X, l along Y), its ends curling up a little."""
    ys = np.linspace(-l / 2, l / 2, n); yh = np.linspace(-l / 2, l / 2, max(20, int(l / 0.006)))
    zc = lambda y: curl * ((2 * y / l) ** 4) + t / 2
    prof = lambda m: np.array([[-w / 2 + w * i / (m - 1), -t / 2] for i in range(m)] + [[w / 2 - w * i / (m - 1), t / 2] for i in range(m)])
    def disp(s, tt, P, N, L, T):
        return fbm(P / 0.06 + seed, seed, 3) * 0.0008
    p = sweep(mat, np.stack([np.zeros(n), ys, zc(ys)], 1), prof(4), np.stack([np.zeros(len(yh)), yh, zc(yh)], 1), prof(max(12, int(w / 0.006))),
              up=(0, 0, 1), disp=disp, seed=seed)
    return p


def packet(w, l, h, seed=0, mat="parchment"):
    """A folded letter: a flat paper packet with soft edges."""
    return bx(mat, w, l, h, ch=h * 0.4, seed=seed)


def wax_seal(r, mat, seed=0, emboss=None):
    """A blob of sealing wax pressed flat, lying on z = 0; 'emboss' is a list of outlines raised on its face."""
    prof = [(0.0, 0.0), (r * 0.98, 0.0), (r * 1.04, r * 0.08), (r * 0.98, r * 0.17), (r * 0.8, r * 0.2), (0.0, r * 0.2)]
    parts = [solid(mat, prof, segs=12, seed=seed, rough=r * 0.03)]
    for i, poly in enumerate(emboss or []):
        parts.append(relief(mat, poly, r * 0.05, (0, 0, r * 0.2), (1, 0, 0), (0, 1, 0), res=r * 0.03, seed=seed + 1 + i))
    return parts


def three_thorns(sc):
    """House Thorne's three thorns, points up, in a row, about 1 wide at sc = 1, centred."""
    out = []
    for x in (-0.32, 0.0, 0.32):
        out.append([(a + x, b - 0.42) for a, b in thorn_poly(0.22, 0.84, bend=0.06)])
    return [[(a * sc, b * sc) for a, b in poly] for poly in out]


@piece("sealed_order", **S())
def sealed_order(seed=8500):
    """Lady Thorne's order (R1), rolled for the road: a parchment roll tied with green ribbon, the green wax seal with
    three thorns hanging from the knot and standing against the roll's front."""
    L, r = 0.31, 0.04
    roll = solid("parchment", [(0.0, 0.0), (r * 0.95, 0.0), (r, 0.01), (r, L - 0.01), (r * 0.95, L), (0.0, L)], segs=12, seed=seed, rough=0.0008)
    parts = [roll.rot(90, "Y").move(0, 0, r)]
    for end, x in ((0, 0.0), (1, L)):
        a = np.linspace(0, 5.5 * 2 * math.pi, 140); rr = r * (0.12 + 0.86 * a / a[-1])
        parts.append(wire("parchment", np.stack([np.full(140, x + (0.0006 if end else -0.0006)), rr * np.cos(a), r + rr * np.sin(a)], 1), 0.0009, segs=4, n_lo=10, n_hi=420, seed=seed + 1 + end, up=(1, 0, 0)).high_only())
    parts.append(hoop("ribbon_green", r + 0.002, 0.0, 0.014, t=0.0015, segs=12, seed=seed + 4).rot(90, "Y").move(0.07, 0, r))
    parts.append(strap("ribbon_green", [(0.075, -r, r), (0.072, -r - 0.012, 0.055), (0.066, -r - 0.018, 0.075)], 0.012, 0.0015, n_lo=3, up=(0, -1, 0), seed=seed + 5))
    parts.append(strap("ribbon_green", [(0.065, -r, r), (0.06, -r - 0.008, 0.05), (0.05, -r - 0.016, 0.07)], 0.011, 0.0015, n_lo=3, up=(0, -1, 0), seed=seed + 6))
    seal = wax_seal(0.045, "wax_green", seed + 7, emboss=three_thorns(0.052))
    for p in seal:
        p.rot(90, "X").rot(-8, "X").move(0.058, -r - 0.022, 0.085)
    parts += seal
    return parts


@piece("letters", **S(cage=0.012, ray=0.03))
def letters(seed=8510):
    """Evidence-room papers (R8, R9): loose sheets fanned out, folded letters, two sealed in black wax, and a small
    bundle of folded letters tied with cord."""
    rg = np.random.default_rng(seed)
    parts = []
    for i in range(5):
        s = sheet(0.21, 0.29, curl=rg.uniform(0.004, 0.012), seed=seed + i, mat="parchment")
        parts.append(s.rot(-24 + 11 * i, "Z").move(-0.04 + i * 0.03, 0.02 * i - 0.04, i * 0.0016))
    for i, (x, y, a) in enumerate(((0.07, -0.06, 12), (-0.06, 0.08, -20))):
        pk = packet(0.15, 0.1, 0.008, seed + 10 + i)
        parts.append(pk.rot(a, "Z").move(x, y, 0.008))
        sl = wax_seal(0.014, "wax_black", seed + 20 + i)
        parts += [p.move(x, y, 0.016) for p in sl]
    bx_, by_ = 0.09, 0.1
    for k in range(6):
        pk = packet(0.17, 0.11, 0.0075, seed + 30 + k)
        parts.append(pk.rot(rg.uniform(-5, 5), "Z").move(bx_ + rg.uniform(-0.004, 0.004), by_ + rg.uniform(-0.004, 0.004), 0.01 + k * 0.0078))
    top = 0.01 + 6 * 0.0078
    for path in ([(bx_ - 0.09, by_, 0.008), (bx_ - 0.087, by_, top + 0.002), (bx_ + 0.087, by_, top + 0.002), (bx_ + 0.09, by_, 0.008)],
                 [(bx_, by_ - 0.06, 0.008), (bx_, by_ - 0.057, top + 0.003), (bx_, by_ + 0.057, top + 0.003), (bx_, by_ + 0.06, 0.008)]):
        parts.append(wire("cord", path, 0.0022, segs=4, n_lo=4, n_hi=60, seed=seed + 40, up=(0, 0, 1)))
    parts.append(blob("cord", (0.02, 0.016, 0.01), seed + 41, segs=6, lat=4, lumpy=0.001).move(bx_, by_, top + 0.001))
    return parts


@piece("ledger", **S())
def ledger(seed=8520):
    """A big account book lying closed: worn leather boards with brass corners, a rounded spine, a strap and buckle
    round the middle. No title (the paymaster's or Penn's ledger alike)."""
    W, L, H = 0.3, 0.4, 0.07
    parts = [bx("leather", W, L, 0.008, ch=0.002, seed=seed).move(0.005, 0, 0.0),
             bx("leather", W, L, 0.008, ch=0.002, seed=seed + 1).move(0.005, 0, H - 0.014),
             bx("parchment", W - 0.02, L - 0.016, H - 0.024, ch=0.003, seed=seed + 2).move(0.012, 0, 0.007)]
    sp = solid("leather", [(0.0, 0.0), (H / 2 - 0.004, 0.0), (H / 2 - 0.003, L), (0.0, L)], segs=12, seed=seed + 3, rough=0.0005, sy=0.55)
    parts.append(sp.rot(90, "Z").rot(-90, "X").move(-W / 2 + 0.012, -L / 2, H / 2 - 0.004))
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
        if sx < 0:
            continue
        tri = [(0.0, 0.0), (-0.045, 0.0), (0.0, -0.045)]
        tri = [(a * sx, b * sy) for a, b in tri]
        for z, up in ((H - 0.0055, 1), (-0.0005, -1)):
            parts.append(relief("cbrass", tri if up > 0 else [(a, -b) for a, b in tri][::-1], 0.0012,
                                (0.005 + sx * W / 2, sy * L / 2, z if up > 0 else z), (1, 0, 0), (0, 1 * up, 0), res=0.004, seed=seed + 5 + i, low=True))
    y = 0.03
    pts = [(W / 2 + 0.008, y, -0.001), (W / 2 + 0.009, y, H - 0.006), (-W / 2 + 0.03, y, H - 0.005)]
    parts.append(strap("leather_tan", [(-W / 2 + 0.02, y, H - 0.005), (W / 2 + 0.006, y, H - 0.005), (W / 2 + 0.009, y, H / 2), (W / 2 + 0.006, y, 0.0005), (-W / 2 + 0.02, y, 0.0005)],
                       0.035, 0.003, n_lo=5, up=(0, 0, 1), seed=seed + 12))
    parts.append(wire("cbrass", [(0.05, y - 0.022, H - 0.001), (0.09, y - 0.022, H - 0.001), (0.09, y + 0.022, H - 0.001), (0.05, y + 0.022, H - 0.001), (0.05, y - 0.022, H - 0.001)],
                      0.0025, segs=4, n_lo=5, n_hi=60, seed=seed + 13, up=(0, 0, 1), caps=False))
    return parts


# ---- tokens ----------------------------------------------------------------------------------------------------------

@piece("banner_badge", **S(size=256, cage=0.003, ray=0.01))
def banner_badge(seed=8530):
    """A Hollow Banner badge dropped in the mine (the M3 clue): a rough-cut tin square with its middle cut out, the
    ragged empty square, crumpled a little, its pin underneath."""
    rg = np.random.default_rng(seed)
    def ring(hw, hl, n, jit):
        pts = []
        for k in range(4 * n):
            s = k / n; side = int(s); f = s - side
            c = [(-hw, -hl), (hw, -hl), (hw, hl), (-hw, hl)]
            a, b = np.array(c[side]), np.array(c[(side + 1) % 4])
            p = a + (b - a) * f
            pts.append(p + rg.uniform(-jit, jit, 2))
        return np.array(pts)
    outer = ring(0.049, 0.058, 9, 0.0025); inner = ring(0.022, 0.026, 5, 0.003)[::-1]
    from mathutils.geometry import tessellate_polygon
    def solid_frame(o, i, t):
        tris = tessellate_polygon([[Vector((x, y, 0)) for x, y in o], [Vector((x, y, 0)) for x, y in i]])
        allp = np.vstack([o, i]); n = len(allp)
        v = np.vstack([np.column_stack([allp, np.zeros(n)]), np.column_stack([allp, np.full(n, t)])])
        top = np.array([[a, b, c] for a, b, c in tris]) + n
        bot = top[:, ::-1] - n
        sides = []
        for loop, off in ((o, 0), (i, len(o))):
            m = len(loop); k = np.arange(m)
            sides.append(np.stack([off + k, off + (k + 1) % m, n + off + (k + 1) % m, n + off + k], 1))
        return v, [top, bot] + sides
    v, f = solid_frame(outer, inner, 0.0022)
    def crumple(P):
        return np.stack([np.zeros(len(P)), np.zeros(len(P)), 0.004 * np.sin(P[:, 0] * 40 + 0.7) * np.cos(P[:, 1] * 33) + 0.006 * (P[:, 0] / 0.05)], 1)
    vv = v + crumple(v)
    hv = vv + np.stack([np.zeros(len(vv)), np.zeros(len(vv)), fbm(vv * 120 + seed, seed, 2) * 0.0004], 1)
    plate = Part("tin", vv, [np.asarray(x) for x in f], vv[:, :2].copy(), hv, [np.asarray(x) for x in f], hv * 9.0 + seed, 35.0)
    plate.lf = mk._orient(plate.lv, plate.lf); plate.hf = mk._orient(plate.hv, plate.hf)
    parts = [plate.move(0, 0, 0.009)]
    parts.append(wire("tin", [(-0.012, -0.045, 0.0075), (-0.012, 0.0, 0.0035), (-0.012, 0.05, 0.0016)], 0.0012, segs=4, n_lo=3, n_hi=40, seed=seed + 1, up=(1, 0, 0)))
    parts.append(bx("tin", 0.008, 0.01, 0.006, ch=0.001, seed=seed + 2).move(-0.012, -0.045, 0.004))
    parts.append(bx("tin", 0.008, 0.012, 0.004, ch=0.001, seed=seed + 3).move(-0.012, 0.045, 0.006))
    return parts


@piece("candle_cluster", **S(size=512, cage=0.006, ray=0.02, glow=True))
def candle_cluster(seed=8540):
    """Chapel candles on an iron tray: five tallow candles of different heights, drips and a pooled skin of wax,
    lit (warm flames, the only emissive part)."""
    rg = np.random.default_rng(seed)
    tray = vessel("ironw", [(0.15, 0.012), (0.165, 0.014), (0.172, 0.036), (0.176, 0.042)], wall=0.004, floor=0.006, segs=18, seed=seed, rough=0.0005)
    parts = [tray]
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.4
        parts.append(solid("ironw", [(0.0, 0.0), (0.012, 0.0), (0.009, 0.014), (0.0, 0.016)], segs=6, seed=seed + 1 + k).move(0.12 * math.cos(a), 0.12 * math.sin(a), 0.0))
    parts.append(blob("tallow2", (0.24, 0.22, 0.012), seed + 5, segs=12, lat=4, lumpy=0.001).move(0.01, 0.0, 0.016))
    cand = [(0.0, 0.0, 0.3, 0.03), (0.075, 0.05, 0.22, 0.026), (-0.07, 0.04, 0.25, 0.027), (0.03, -0.08, 0.17, 0.024), (-0.06, -0.06, 0.11, 0.028)]
    for i, (x, y, h, r) in enumerate(cand):
        z0 = 0.02
        top = h - 0.005
        c = solid("tallow2", [(0.0, 0.0), (r * 1.08, 0.0), (r * 1.02, 0.02), (r, top * 0.6), (r * 1.01, top - 0.006), (r * 0.9, top), (r * 0.45, top - 0.004), (0.0, top - 0.005)],
                  segs=10, seed=seed + 10 + i, rough=0.0006)
        parts.append(c.move(x, y, z0))
        for d in range(3):
            a = rg.uniform(0, 2 * math.pi); ln = rg.uniform(0.02, 0.06)
            parts.append(wire("tallow2", [(x + r * math.cos(a), y + r * math.sin(a), z0 + top - 0.002), (x + (r + 0.003) * math.cos(a), y + (r + 0.003) * math.sin(a), z0 + top - ln)],
                              0.004, segs=5, n_lo=2, n_hi=12, seed=seed + 20 + 3 * i + d, taper=lambda t: 1 - 0.3 * t + 0.4 * t ** 6, up=(0, 0, 1)))
        parts.append(wire("ink", [(x, y, z0 + top - 0.006), (x + 0.001, y, z0 + top + 0.008)], 0.0013, segs=3, n_lo=2, n_hi=6, seed=seed + 40 + i, up=(1, 0, 0)))
        fl = solid("flame", [(0.0, 0.0), (0.006, 0.004), (0.0085, 0.013), (0.0065, 0.026), (0.003, 0.038), (0.0, 0.046)], segs=8, seed=seed + 50 + i, rough=0.0)
        parts.append(fl.move(x + 0.001, y, z0 + top + 0.007))
    return parts


# ---- furniture and chests --------------------------------------------------------------------------------------------

def cushion(mat, w, l, h, seed=0, end=0.94, lump_=0.006):
    """A stuffed tick or folded blanket along Y: a rounded slab, softly lumpy."""
    prof = mk.rect_profile(w, h, h * 0.42)
    n = 7; ys = np.linspace(-l / 2, l / 2, n); yh = np.linspace(-l / 2, l / 2, max(30, int(l / 0.012)))
    sc = lambda y: 1 - (1 - end) * smooth(np.abs(y), l / 2 - 0.08, l / 2)
    def disp(s, t, P, N, L, T):
        return fbm(P / 0.15 + seed, seed, 3) * lump_ + fbm(P / 0.03 + seed, seed + 1, 2) * lump_ * 0.2
    return sweep(mat, np.stack([np.zeros(n), ys, np.full(n, h / 2)], 1), prof,
                 np.stack([np.zeros(len(yh)), yh, np.full(len(yh), h / 2)], 1), mk.round_profile(prof, 0.008),
                 up=(0, 0, 1), disp=disp, seed=seed, scale_lo=sc(ys), scale_hi=sc(yh))


@piece("chapel_cot", **S(size=1024, cage=0.02, ray=0.05))
def chapel_cot(seed=8550):
    """An infirmary cot from the chapel: an oak frame on four legs, a straw tick in undyed linen, a pillow at the head
    (+Y) and a grey wool blanket folded at the foot."""
    parts = []
    for i, x in enumerate((-0.36, 0.36)):
        parts.append(beam_between(OAK, (x, -1.0, 0.41), (x, 1.0, 0.41), 0.06, 0.1, seed=seed + i, chamfer=0.012, chip=0.008, facet=0.004))
    for i, y in enumerate((-0.95, 0.95)):
        parts.append(beam_between(OAK, (-0.4, y, 0.41), (0.4, y, 0.41), 0.06, 0.08, seed=seed + 2 + i, chamfer=0.01, chip=0.008, facet=0.004))
    for i, (x, y) in enumerate(((-0.36, -0.95), (0.36, -0.95), (-0.36, 0.95), (0.36, 0.95))):
        parts.append(post(OAK, x, y, 0.0, 0.47 if y > 0 else 0.45, 0.07, seed=seed + 4 + i, chip=0.008))
    for i, y in enumerate(np.linspace(-0.75, 0.75, 6)):
        parts.append(beam_between(OAK, (-0.33, y, 0.44), (0.33, y, 0.44), 0.07, 0.025, seed=seed + 10 + i, chamfer=0.005, chip=0.004, facet=0.002))
    parts.append(cushion("linen", 0.72, 1.86, 0.12, seed + 20).move(0, 0.0, 0.455))
    parts.append(cushion("linen", 0.52, 0.3, 0.12, seed + 21, end=0.8, lump_=0.008).rot(90, "Z").move(0, 0.74, 0.565))
    parts.append(cushion("wool_grey", 0.74, 0.42, 0.07, seed + 22, end=0.97).move(0, -0.68, 0.565))
    return parts


def rounded(pts, r=0.012, n=4, closed=False):
    """A polyline with its corners rounded (quadratic arcs of about radius r), so swept straps turn smoothly."""
    P = [np.asarray(p, float) for p in pts]
    if closed:
        P = P[:-1]
    out = []
    m = len(P)
    for i in range(m):
        if not closed and (i == 0 or i == m - 1):
            out.append(P[i]); continue
        a, b, c = P[i - 1], P[i], P[(i + 1) % m]
        da = (a - b) / np.linalg.norm(a - b); dc = (c - b) / np.linalg.norm(c - b)
        p0, p2 = b + da * r, b + dc * r
        for t in np.linspace(0, 1, n):
            out.append((1 - t) ** 2 * p0 + 2 * (1 - t) * t * b + t ** 2 * p2)
    if closed:
        out.append(out[0])
    return np.array(out)


@piece("strongbox", **S(size=512, cage=0.015, ray=0.04))
def strongbox(seed=8560):
    """An oak strongbox: plank body, a lid with a lip, iron corner brackets and two straps over the top, a hasp and a
    padlock at the front, drop handles at the ends."""
    W, D, H, HL = 0.68, 0.44, 0.4, 0.12
    parts = [bx(WOODD, W, D, H, ch=0.01, seed=seed), bx(WOODD, W + 0.02, D + 0.02, HL, ch=0.012, seed=seed + 1).move(0, 0, H)]
    # the ends are boarded too (a bare block end reads as end grain)
    for k, sx in enumerate((-1, 1)):
        for j, (zc, hh, off) in enumerate(((0.1, 0.19, 0.006), (0.3, 0.19, 0.006), (H + HL / 2, HL - 0.01, 0.016))):
            parts.append(plank(WOODD, (sx * (W / 2 + off), -D / 2 + 0.008, zc), (sx * (W / 2 + off), D / 2 - 0.008, zc), hh, 0.012, up=(1, 0, 0), seed=seed + 60 + 3 * k + j, chip=0.004, facet=0.002))
    for i, x in enumerate((-0.23, 0.23)):
        pts = [(x, -D / 2 - 0.012, 0.03), (x, -D / 2 - 0.012, H + HL + 0.006), (x, D / 2 + 0.012, H + HL + 0.006), (x, D / 2 + 0.012, 0.03)]
        pts = [(x, -D / 2 - 0.004, 0.03), (x, -D / 2 - 0.004, H - 0.012), (x, -D / 2 - 0.014, H + 0.006), (x, -D / 2 - 0.014, H + HL + 0.01), (x, D / 2 + 0.014, H + HL + 0.01), (x, D / 2 + 0.014, H + 0.006), (x, D / 2 + 0.004, H - 0.012), (x, D / 2 + 0.004, 0.03)]
        parts.append(strap("ironw", rounded(pts, 0.01), 0.055, 0.006, n_lo=40, up=(0, -1, 0), seed=seed + 2 + i))
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
        for z0, z1 in ((0.0, 0.12), (H + HL - 0.08, H + HL + 0.004)):
            parts.append(bx("ironw", 0.012, 0.09, z1 - z0, ch=0.002, seed=seed + 10 + i).move(sx * (W / 2 + 0.005 + (0.01 if z0 > 0.1 else 0.0)), sy * (D / 2 - 0.045), z0))
            parts.append(bx("ironw", 0.09, 0.012, z1 - z0, ch=0.002, seed=seed + 14 + i).move(sx * (W / 2 - 0.045), sy * (D / 2 + 0.005 + (0.01 if z0 > 0.1 else 0.0)), z0))
    parts.append(bx("ironw", 0.07, 0.012, 0.13, ch=0.003, seed=seed + 20).move(0, -D / 2 - 0.016, H - 0.06))
    parts.append(bx("ironw", 0.06, 0.03, 0.06, ch=0.008, seed=seed + 21).move(0, -D / 2 - 0.035, H - 0.13))
    parts.append(wire("ironw", [(-0.018, -D / 2 - 0.035, H - 0.075), (-0.018, -D / 2 - 0.035, H - 0.05), (0.018, -D / 2 - 0.035, H - 0.05), (0.018, -D / 2 - 0.035, H - 0.075)],
                      0.005, segs=4, n_lo=4, n_hi=20, seed=seed + 22, up=(0, 1, 0)))
    for i, sx in enumerate((-1, 1)):
        parts.append(wire("ironw", [(sx * (W / 2 + 0.016), -0.07, H - 0.06), (sx * (W / 2 + 0.022), -0.06, H - 0.14), (sx * (W / 2 + 0.022), 0.06, H - 0.14), (sx * (W / 2 + 0.016), 0.07, H - 0.06)],
                          0.007, segs=5, n_lo=4, n_hi=30, seed=seed + 23 + i, up=(1, 0, 0)))
    return parts


@piece("silver_chest", **S(size=1024, cage=0.015, ray=0.04))
def silver_chest(seed=8570):
    """Blackwood silver in the evidence room: a black-stained, iron-bound chest with its lid thrown back, heaped with
    silver coin and a few bars, coins spilled on the floor to its right; a small silver raven on the lock plate
    (House Blackwood's)."""
    rg = np.random.default_rng(seed)
    W, D, H = 1.0, 0.66, 0.48
    parts = []
    # body: walls and floor so the hoard sits inside it
    parts.append(bx("blackpaint", W, D, 0.05, ch=0.008, seed=seed).move(0, 0, 0.02))
    for i, y in enumerate((-D / 2 + 0.025, D / 2 - 0.025)):
        parts.append(plank("blackpaint", (-W / 2, y, H / 2), (W / 2, y, H / 2), 0.05, H, up=(0, 0, 1), seed=seed + 1 + i, chip=0.006, facet=0.003))
    for i, x in enumerate((-W / 2 + 0.025, W / 2 - 0.025)):
        parts.append(plank("blackpaint", (x, -D / 2 + 0.05, H / 2), (x, D / 2 - 0.05, H / 2), 0.05, H, up=(0, 0, 1), seed=seed + 3 + i, chip=0.006, facet=0.003))
    for i, x in enumerate((-0.32, 0.32)):
        for sy in (-1, 1):
            parts.append(strap("ironw", [(x, sy * (D / 2 + 0.004), 0.02), (x, sy * (D / 2 + 0.004), H - 0.004)], 0.06, 0.007, n_lo=2, up=(0, sy, 0), seed=seed + 5 + i + sy))
    for i, z in enumerate((0.04, H - 0.02)):
        parts.append(strap("ironw", rounded([(0.0, -D / 2 - 0.004, z), (W / 2 + 0.004, -D / 2 - 0.004, z), (W / 2 + 0.004, D / 2 + 0.004, z), (-W / 2 - 0.004, D / 2 + 0.004, z), (-W / 2 - 0.004, -D / 2 - 0.004, z), (0.0, -D / 2 - 0.004, z)], 0.012),
                           0.035, 0.006, n_lo=40, up=(0, -1, 0), seed=seed + 7 + i, caps=False))
    # lock plate with the raven
    parts.append(bx("ironw", 0.16, 0.012, 0.15, ch=0.004, seed=seed + 10).move(0, -D / 2 - 0.012, H - 0.2))
    parts.append(relief("rsilver", raven_poly(0.12), 0.003, (0, -D / 2 - 0.0185, H - 0.12), (1, 0, 0), (0, 0, 1), res=0.003, seed=seed + 11, low=True))
    # lid thrown back on its hinges, resting open
    lid = []
    lid.append(plank("blackpaint", (-W / 2 - 0.01, 0.0, 0.03), (W / 2 + 0.01, 0.0, 0.03), D + 0.02, 0.06, up=(0, 0, 1), seed=seed + 12, chip=0.006, facet=0.003))
    for i, x in enumerate((-0.32, 0.32)):
        lid.append(bx("ironw", 0.06, D + 0.02, 0.008, ch=0.002, seed=seed + 13 + i).move(x, 0, 0.06))
    ang = 158
    for p in lid:
        p.move(0, -(D / 2 + 0.01), 0).rot(-ang, "X").move(0, D / 2, H + 0.005)
    parts += lid
    # the hoard
    heap = blob("coin_silver", (W - 0.07, D - 0.07, 0.24), seed + 20, segs=14, lat=6, lumpy=0.01)
    parts.append(heap.move(0, 0, 0.3))
    def coin(x, y, z, tilt, s, hi_only=False):
        # a cheap coin: the turned-solid helper samples its profile at r/36, which is millions of vertices for a hoard
        c = lathe("coin_silver", [(0.0, 0.0), (0.018, 0.0), (0.018, 0.0032), (0.0, 0.0032)], segs=8, res=0.004, seed=s, rough=0.0, sharp=60.0)
        c.rot(tilt[0], "X").rot(tilt[1], "Y").rot(rg.uniform(0, 360), "Z").move(x, y, z)
        return c.high_only() if hi_only else c
    for k in range(340):
        u, v = rg.uniform(-1, 1, 2)
        if u * u + v * v > 1:
            continue
        x, y = u * (W - 0.09) / 2, v * (D - 0.09) / 2
        z = 0.3 + 0.12 * (1 + math.sqrt(max(0.0, 1 - u * u - v * v))) - 0.003
        parts.append(coin(x, y, z, (rg.uniform(-40, 40), rg.uniform(-40, 40)), seed + 100 + k, hi_only=True))
    for k in range(4):
        bar = bx("rsilver", 0.16, 0.06, 0.035, ch=0.008, seed=seed + 30 + k)
        parts.append(bar.rot(rg.uniform(-40, 40), "Z").rot(rg.uniform(-12, 12), "Y").move(-0.25 + k * 0.17, rg.uniform(-0.12, 0.1), 0.52 + rg.uniform(-0.015, 0.01)))
    for k in range(22):
        r_ = rg.uniform(0.08, 0.42) ** 1.3
        a = rg.uniform(-1.2, 1.2)
        x = W / 2 + 0.02 + r_ * math.cos(a) * 0.9; y = -0.1 + r_ * math.sin(a)
        parts.append(coin(x, y, 0.0, (rg.uniform(-4, 4), rg.uniform(-4, 4)), seed + 400 + k))
    return parts
