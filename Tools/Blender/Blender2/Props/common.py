"""Props (Blender-2 section 3): new release-1 props. Everything comes from ../_props/props.py (the 14 December clutter
kit's helpers and painted materials, copied and re-pathed by the 2.6 worker), plus this section's materials and 2D
emblem outlines. Pieces live in pieces_lore.py, pieces_story.py, pieces_night.py and pieces_town.py; the mended ward
stones are built on the Elder set's own pipeline (Breach/).

Blender: Z up, a piece's front faces -Y. These are new pieces, so nothing is fitted to an old bounding box: each piece
is built at its real size with its pivot where it is placed from (base centre; hanging signs at the hanging point)."""
import os, sys
sys.dont_write_bytecode = True
_PROPS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "_props")
exec(compile(open(os.path.join(_PROPS, "props.py")).read(), os.path.join(_PROPS, "props.py"), "exec"))
ROOT = os.path.dirname(os.path.abspath(__file__))
SET = "Props"
_props_materials = materials


def piece(name, group, **opts):
    """Registers a piece. opts: size (map px), cage, ray, ground_ao, glow, close (force close-up preview panels)."""
    def deco(fn):
        o = dict(size=512, cage=0.006, ray=0.02, ground_ao=True, glow=False, close=False, group=group); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    _props_materials()
    # a torch's flame: hotter, redder and smokier than the candle "flame" (orange core to deep red-orange tips)
    m, nt = mk._new_mat("flame_torch")
    hr = nt.sep(nt.attr("hrel"))
    col = nt.ramp(hr[0], [(0.0, mk.hexc("#FFD27A")), (0.35, mk.hexc("#FF9A3A")), (0.75, mk.hexc("#E5571C")), (1.0, mk.hexc("#A8321A"))])
    mk._finish("flame_torch", m, nt, col, 0.6, 0.0, 0.0, emis=nt.value(1.0), bump_dist=0.001)
    # sealing wax (heraldry colours from docs/world/heraldry-and-symbols.md)
    mat_paint("wax_gold", "#B8892E", "#7A5A1C", rough=0.42, scale=60.0, bump=0.1)        # the Church's seal
    mat_paint("wax_blue", "#2A3E66", "#1A2844", rough=0.42, scale=60.0, bump=0.1)        # the Collegium's seal
    mat_paint("ribbon_blue", "#2A3E66", "#1F2E4F", rough=0.55, scale=300.0, bump=0.2)
    mat_paint("wax_red", "#8B1E1E", "#5A1212", rough=0.45, scale=60.0, bump=0.1)
    # papers and cloth
    mat_paint("paper_cream", "#E9DFC6", "#C2AE84", rough=0.9, scale=50.0, bump=0.12)
    mat_paint("paper_old", "#D8C8A0", "#9C875C", rough=0.92, scale=45.0, bump=0.2)
    mat_paint("paper_grease", "#C9B488", "#6E5A38", rough=0.75, scale=35.0, bump=0.2)
    mat_paint("charcoal", "#2C2A28", "#4A4642", rough=0.95, scale=220.0, bump=0.3)
    mat_paint("cloth_old", "#B9AC8E", "#7C6E52", rough=0.96, scale=260.0, bump=0.6)
    # bindings
    mat_paint("leather_purple", "#4B2A57", "#2C1834", rough=0.68, scale=90.0)            # House Fennimore
    mat_paint("leather_greasy", "#4A3626", "#22180F", rough=0.55, scale=70.0, bump=0.4)
    mat_paint("leather_black", "#262220", "#141110", rough=0.6, scale=90.0)
    # sign paints (hand-painted boards)
    mat_paint("paint_green", "#2B4A33", "#1A2E20", rough=0.85, scale=80.0, bump=0.2)
    mat_paint("paint_gold", "#C9A227", "#8E701A", rough=0.75, scale=80.0, bump=0.15)
    mat_paint("paint_red", "#8B2A20", "#561812", rough=0.8, scale=80.0, bump=0.15)
    mat_paint("paint_blue", "#2E4766", "#1C2C42", rough=0.82, scale=80.0, bump=0.15)
    mat_paint("paint_purple", "#4B2A57", "#2C1834", rough=0.82, scale=80.0, bump=0.15)
    mat_paint("paint_white", "#EDE6D6", "#BDB29A", rough=0.82, scale=80.0, bump=0.15)
    mat_paint("paint_grey", "#6E7072", "#44464A", rough=0.8, scale=80.0, bump=0.15)
    mat_paint("paint_steel", "#9AA0A4", "#62686C", rough=0.7, scale=80.0, bump=0.12)
    mat_paint("paint_brown", "#6A4A2E", "#3E2A1A", rough=0.82, scale=80.0, bump=0.15)
    mat_paint("paint_wheat", "#D2A84A", "#8E6E2A", rough=0.82, scale=80.0, bump=0.15)
    mat_paint("paint_bottle", "#3E6A4E", "#22402E", rough=0.7, scale=80.0, bump=0.12)
    mat_paint("paint_star", "#EEE3BE", "#C2B48A", rough=0.8, scale=80.0, bump=0.12)
    # fire and its leftovers
    mat_paint("char", "#1E1A18", "#3A3430", rough=0.95, scale=120.0, bump=0.9, bump_dist=0.004)
    mat_paint("pitch", "#2A2018", "#4A3A26", rough=0.55, scale=90.0, bump=0.5)
    mat_paint("ash", "#77726A", "#4A4640", rough=0.98, scale=160.0, bump=0.4)


# ----------------------------------------------------------------------------------------------------------------------
# 2D emblem outlines (a, b) for relief(): all anticlockwise, about 1 unit across at s = 1, centred on (0, 0).
# ----------------------------------------------------------------------------------------------------------------------

def scale_poly(poly, s, dx=0.0, dy=0.0):
    return [(a * s + dx, b * s + dy) for a, b in poly]


def ccw(poly):
    P = np.asarray(poly, float)
    area = 0.5 * np.sum(P[:, 0] * np.roll(P[:, 1], -1) - np.roll(P[:, 0], -1) * P[:, 1])
    return [tuple(p) for p in (P if area > 0 else P[::-1])]


def bar_poly(a, b, w):
    a = np.array(a, float); b = np.array(b, float); d = (b - a) / np.linalg.norm(b - a); n = np.array([-d[1], d[0]]) * w / 2
    return ccw([tuple(a - n), tuple(b - n), tuple(b + n), tuple(a + n)])


def disc_poly(r, n=24, cx=0.0, cy=0.0, ry=None):
    a = np.linspace(0, 2 * math.pi, n, endpoint=False)
    return [(cx + r * math.cos(t), cy + (ry or r) * math.sin(t)) for t in a]


def annulus_polys(r0, r1, n=28, a0=0.0, a1=2 * math.pi):
    """A ring as n short arc quads (relief() has no holes); neighbours overlap a hair so no seam shows."""
    out = []
    da = (a1 - a0) / n
    for k in range(n):
        t0 = a0 + k * da - da * 0.04; t1 = a0 + (k + 1) * da + da * 0.04
        out.append(ccw([(r0 * math.cos(t0), r0 * math.sin(t0)), (r1 * math.cos(t0), r1 * math.sin(t0)),
                        (r1 * math.cos(t1), r1 * math.sin(t1)), (r0 * math.cos(t1), r0 * math.sin(t1))]))
    return out


def sevenfold_ray(s=1.0):
    """The Church's Sevenfold Ray: a ring with seven short rays (heraldry doc). Ring r 0.24-0.36, rays to 0.5."""
    polys = annulus_polys(0.24 * s, 0.36 * s, 28)
    for k in range(7):
        a = math.pi / 2 + 2 * math.pi * k / 7
        u = np.array([math.cos(a), math.sin(a)]); w = np.array([-u[1], u[0]])
        polys.append(ccw([tuple((u * 0.34 - w * 0.075) * s), tuple(u * 0.52 * s), tuple((u * 0.34 + w * 0.075) * s)]))
    return polys


def book_and_key(s=1.0):
    """The Collegium: an open book with a key laid across it (heraldry doc). Returns (book polys, key polys)."""
    book = []
    for side in (-1, 1):
        # one open page: a slightly curved quad from the spine outward
        xs = np.linspace(0.035, 0.44, 6)
        top = [(side * x, 0.22 + 0.05 * math.sin(math.pi * x / 0.42) - 0.02 * x) for x in xs]
        bot = [(side * x, -0.2 + 0.04 * math.sin(math.pi * x / 0.42) - 0.02 * x) for x in xs[::-1]]
        book.append(ccw(scale_poly(top + bot, s)))
    key = []
    a, b = np.array([-0.38, -0.3]), np.array([0.3, 0.26])
    key.append(bar_poly(a * s, b * s, 0.085 * s))
    # bow: a small lozenge (no ring: rings belong to the Elder Age)
    d = (b - a) / np.linalg.norm(b - a); n = np.array([-d[1], d[0]])
    c = b + d * 0.06
    key.append(ccw([tuple((c - d * 0.1) * s), tuple((c + n * 0.13) * s), tuple((c + d * 0.14) * s), tuple((c - n * 0.13) * s)]))
    # bit: two teeth off the shaft's far end
    for k, t in enumerate((0.0, 0.1)):
        p = a + d * (0.04 + t)
        key.append(ccw([tuple(p * s), tuple((p + d * 0.06) * s), tuple((p + d * 0.06 - n * 0.12) * s), tuple((p - n * 0.12) * s)]))
    return book, key


def star_poly(r1, r0, n=5, rot=math.pi / 2, cx=0.0, cy=0.0):
    pts = []
    for k in range(2 * n):
        r = r1 if k % 2 == 0 else r0
        a = rot + math.pi * k / n
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def grow(poly, d):
    """Offsets a closed outline outward by d (a rough miter offset; good enough for a painted outline under a shape)."""
    P = np.asarray(ccw(poly), float)
    n = len(P)
    out = []
    for i in range(n):
        a, b, c = P[i - 1], P[i], P[(i + 1) % n]
        e0 = b - a; e1 = c - b
        n0 = np.array([e0[1], -e0[0]]) / (np.linalg.norm(e0) + 1e-12)
        n1 = np.array([e1[1], -e1[0]]) / (np.linalg.norm(e1) + 1e-12)
        m = n0 + n1; ml = np.linalg.norm(m)
        m = n0 if ml < 1e-6 else m / ml
        k = d / max(0.35, np.dot(m, n0))
        out.append(tuple(b + m * k))
    return out


def slab(mat, poly, t, seed=0, res=0.01, rough=0.0003, smooth_deg=35.0):
    """A closed flat prism (top, bottom, walls) on z = 0..t from a 2D outline, its edges split by angle. Use instead of
    relief(low=True) for a low-poly flat piece: that one smooths its top into its walls, streaking long top triangles."""
    from mathutils.geometry import tessellate_polygon
    o = np.asarray(ccw(poly), float)
    if res:
        o = mk.resample(o, res, closed=True)
    n = len(o)
    v = np.vstack([np.column_stack([o, np.zeros(n)]), np.column_stack([o, np.full(n, t)])])
    top = np.array([list(tr) for tr in tessellate_polygon([[Vector((x, y, 0)) for x, y in o]])]) + n
    # tessellate_polygon's winding is not fixed: make every cap triangle face +z here (bottom = reversed), so caps and
    # walls agree (mk._orient only flips a whole shape; mixed caps baked the top from below)
    a_, b_, c_ = v[top[:, 0]], v[top[:, 1]], v[top[:, 2]]
    down = np.cross(b_ - a_, c_ - a_)[:, 2] < 0
    top[down] = top[down][:, ::-1]
    k = np.arange(n)
    f = [top, top[:, ::-1] - n, np.stack([k, (k + 1) % n, n + (k + 1) % n, n + k], 1)]
    hv = v + fbm(v / 0.03 + seed, seed, 3)[:, None] * rough * np.array([[0.3, 0.3, 1.0]])
    # low mesh with its own UV islands: top cap, mirrored bottom cap, and the wall as one unrolled strip (separate
    # vertices per island; build_low merges positions but keeps the loop UVs). smart_uv made slivers of the caps.
    lo_, hi_ = o.min(0), o.max(0); W = hi_[0] - lo_[0]; m = 0.1 * W + 0.005
    ring = np.vstack([o, o[:1]]); arc = np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(ring, axis=0), axis=1))])
    lv = np.vstack([np.column_stack([o, np.full(n, t)]), np.column_stack([o, np.zeros(n)]),
                    np.column_stack([ring, np.zeros(n + 1)]), np.column_stack([ring, np.full(n + 1, t)])])
    luv = np.vstack([o - lo_, np.column_stack([hi_[0] - o[:, 0] + W + m, o[:, 1] - lo_[1]]),
                     np.column_stack([arc, np.full(n + 1, -m - t)]), np.column_stack([arc, np.full(n + 1, -m)])])
    j = np.arange(n); b0 = 2 * n; b1 = 3 * n + 1
    lf = [top - n, top[:, ::-1], np.stack([b0 + j, b0 + j + 1, b1 + j + 1, b1 + j], 1)]
    p = Part(mat, lv, [np.asarray(x) for x in lf], luv, hv, [np.asarray(x) for x in f], hv * 9.0 + seed, smooth_deg)
    p.lf = mk._orient(p.lv, p.lf); p.hf = mk._orient(p.hv, p.hf)
    return p


def rounded(pts, r=0.012, n=4, closed=False):
    """A polyline with its corners rounded (as Story's), so swept straps and ribbons turn smoothly."""
    P_ = [np.asarray(p, float) for p in pts]
    if closed:
        P_ = P_[:-1]
    out = []
    m = len(P_)
    for i in range(m):
        if not closed and (i == 0 or i == m - 1):
            out.append(P_[i]); continue
        a, b, c = P_[i - 1], P_[i], P_[(i + 1) % m]
        da = (a - b) / np.linalg.norm(a - b); dc = (c - b) / np.linalg.norm(c - b)
        p0, p2 = b + da * r, b + dc * r
        for t in np.linspace(0, 1, n):
            out.append((1 - t) ** 2 * p0 + 2 * (1 - t) * t * b + t ** 2 * p2)
    if closed:
        out.append(out[0])
    return np.array(out)
