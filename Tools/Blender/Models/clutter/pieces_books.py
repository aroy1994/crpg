"""Sheet 2: books and writing, scrolls, and light sources. Every page is blank, every seal is a plain blob, and every
light is unlit: no flame, no glow."""
from common import *


def B(**o):
    d = dict(size=512, cage=0.002, ray=0.01); d.update(o); return d


def book(mat, w=0.15, l=0.22, h=0.04, seed=0, clasp=False):
    """A closed book lying flat, spine along -X."""
    c = 0.004
    parts = [slab(mat, w, l, c, seed=seed), slab(mat, w, l, c, seed=seed + 1).move(0, 0, h - c),
             bx(mat, c * 1.6, l, h, ch=c * 0.6, seed=seed + 2).move(-w / 2 + c * 0.3, 0, 0),
             bx("parchment", w - 0.01, l - 0.012, h - 2 * c + 0.001, ch=0.0008, seed=seed + 3).move(0.001, 0, c - 0.0005)]
    if clasp:
        parts.append(slab(BRASS, 0.03, 0.022, 0.003, seed=seed + 8).move(w / 2 - 0.02, 0, h - 0.0005))
        parts.append(bx(BRASS, 0.004, 0.022, h * 0.6, ch=0.001, seed=seed + 9).move(w / 2 + 0.001, 0, h * 0.42))
    return parts


@piece("book_clasped", **B())
def book_clasped(seed=9700):
    """Leather-bound book, 0.22 x 0.15 x 0.04, with a plain brass clasp. Blank cover."""
    return book("leather", seed=seed, clasp=True)


@piece("book_plain", **B())
def book_plain(seed=9701):
    """Tan cloth-bound book, 0.22 x 0.15 x 0.035."""
    return book("leather_tan", h=0.035, seed=seed)


@piece("book_small", **B(size=256))
def book_small(seed=9702):
    """Small red book, 0.15 x 0.10 x 0.03."""
    return book("leather_red", w=0.10, l=0.15, h=0.03, seed=seed)


@piece("book_stack", **B())
def book_stack(seed=9703):
    """Three books stacked a little askew."""
    parts = []
    z = 0.0
    for i, (m, w, l, h, r) in enumerate((("leather", 0.16, 0.23, 0.045, 4), ("leather_red", 0.15, 0.21, 0.035, -9), ("leather_tan", 0.13, 0.19, 0.04, 14))):
        for p in book(m, w, l, h, seed=seed + 20 * i):
            parts.append(p.rot(r, "Z").move(0.004 * i, 0, z))
        z += h
    return parts


@piece("book_open", **B())
def book_open(seed=9704):
    """Open book, 0.40 x 0.28, blank pages, with a leather marker ribbon."""
    parts = [bx("leather", 0.40, 0.28, 0.006, seed=seed)]
    for s in (-1, 1):
        pg = bx("parchment", 0.188, 0.262, 0.02, ch=0.004, seed=seed + 2 + s)
        parts.append(pg.rot(s * 4, "Y").move(s * 0.096, 0, 0.004 + 0.003))
    parts.append(strap("leather_red", [(0.004, 0.05, 0.03), (0.004, -0.13, 0.03), (0.006, -0.15, 0.012), (0.008, -0.19, 0.002)], 0.012, 0.0015, n_lo=5, up=(0, 0, 1), seed=seed + 5))
    return parts


@piece("slate_tablet", **B())
def slate_tablet(seed=9705):
    """Blank writing slate in a thin wooden frame, 0.25 x 0.18."""
    parts = [bx("slate", 0.17, 0.24, 0.008, seed=seed).move(0, 0, 0.002)]
    for s in (-1, 1):
        parts.append(bx(DARKW, 0.012, 0.25, 0.012, seed=seed + 2 + s).move(s * 0.084, 0, 0))
        parts.append(bx(DARKW, 0.18, 0.012, 0.012, seed=seed + 5 + s).move(0, s * 0.119, 0))
    return parts


@piece("letter_sealed", **B(size=256))
def letter_sealed(seed=9706):
    """Folded letter, 0.14 x 0.10, closed with a plain red wax blob. Nothing is pressed into the wax."""
    parts = [slab("parchment", 0.14, 0.10, 0.004, seed=seed)]
    parts.append(solid("wax", [(0.0, 0.0), (0.013, 0.0), (0.0145, 0.0015), (0.011, 0.0034), (0.0, 0.004)], segs=10, seed=seed + 1, rough=0.0006).move(0, 0, 0.0035))
    return parts


@piece("inkpot_quill", **B())
def inkpot_quill(seed=9707):
    """Small dark ink pot, 0.06 tall, with a quill standing in it (0.25 long)."""
    parts = [vessel("ink", [(0.022, 0.0), (0.03, 0.006), (0.032, 0.03), (0.022, 0.046), (0.017, 0.05), (0.02, 0.058), (0.02, 0.06)], wall=0.004, segs=10, seed=seed, rough=0.0004)]
    p0, p1 = np.array([0.0, 0.0, 0.012]), np.array([0.105, 0.02, 0.24])
    pts = [p0 + (p1 - p0) * t + np.array([0, 0.012 * math.sin(t * 2.2), 0]) for t in np.linspace(0, 1, 9)]
    parts.append(strap("feather", pts, 0.03, 0.002, n_lo=9, up=(0, 1, 0), sc=lambda u: np.stack([0.1 + 0.9 * smooth(u, 0.22, 0.45) * (1 - 0.75 * smooth(u, 0.8, 1.0)), np.ones(len(u))], 1), seed=seed + 1, chamfer=0.0006))
    return parts


def roll(mat, L, r, seed, ends=None, axis_y=True):
    """A rolled sheet lying along Y: a cylinder with a turned-in end; 'ends' adds wooden roller knobs."""
    prof = [(0.0, 0.004), (r * 0.45, 0.004), (r * 0.5, 0.0), (r, 0.0), (r, L), (r * 0.5, L), (r * 0.45, L - 0.004), (0.0, L - 0.004)]
    p = solid(mat, prof, segs=8, seed=seed, rough=r * 0.03)
    a = np.tile([0.5, 0.0, 0.0], (len(p.hv), 1)); rr = np.hypot(p.hv[:, 0], p.hv[:, 1]); a[:, 0] = 0.2 + 0.3 * smooth(rr, r * 0.4, r * 0.9); p.aux = a
    parts = [p]
    if ends:
        for z, s in ((0.0, -1), (L, 1)):
            k = solid(ends, [(0.0, 0.0), (r * 0.55, 0.0), (r * 1.15, 0.004), (r * 1.15, 0.014), (r * 0.6, 0.02), (0.0, 0.02)], segs=8, seed=seed + 3 + s)
            if s < 0:
                k.rot(180, "X")
            parts.append(k.move(0, 0, z))
    return [q.rot(90, "X").move(0, L / 2, r) for q in parts]


@piece("scroll_roll", **B())
def scroll_roll(seed=9710):
    """Rolled scroll on a wooden roller, 0.35 long. Lies along Y."""
    return roll("parchment", 0.33, 0.02, seed, ends=DARKW)


@piece("scroll_tied", **B())
def scroll_tied(seed=9711):
    """Rolled parchment tied with a leather strip, 0.30 long."""
    parts = roll("parchment", 0.30, 0.021, seed)
    parts.append(solid("leather", [(0.0, 0.0), (0.0225, 0.0), (0.0235, 0.004), (0.0235, 0.012), (0.0225, 0.016), (0.0, 0.016)], segs=8, seed=seed + 5).rot(90, "X").move(0, 0.02, 0.021))
    parts.append(strap("leather", [(0.02, 0.012, 0.018), (0.04, 0.016, 0.004), (0.075, 0.03, 0.001)], 0.012, 0.002, n_lo=4, up=(0, 0, 1), seed=seed + 6))
    return parts


@piece("scrolls_bundle", **B())
def scrolls_bundle(seed=9712):
    """Three scrolls tied together with cord."""
    parts = []
    for i, (x, z, L) in enumerate(((-0.021, 0.0, 0.33), (0.021, 0.0, 0.31), (0.0, 0.036, 0.34))):
        parts += [q.move(x, 0, z) for q in roll("parchment", L, 0.02, seed + 10 * i, ends=DARKW if i != 1 else None)]
    a = np.linspace(0, 2 * math.pi, 19)
    parts.append(wire("cord", np.stack([0.046 * np.cos(a), np.zeros(19), 0.036 + 0.043 * np.sin(a)], 1), 0.003, segs=4, n_lo=13, n_hi=60, seed=seed + 40, caps=False, up=(0, 1, 0)))
    return parts


@piece("parchment_sheet", **B())
def parchment_sheet(seed=9713):
    """A loose blank sheet with worn edges, 0.30 x 0.22, lying nearly flat with one corner lifted."""
    def disp(s, t, P, N, L, T):
        return 0.0
    n = 9
    pts = [(x, 0, 0.002 + 0.012 * max(0.0, (x - 0.07) / 0.08) ** 2) for x in np.linspace(-0.15, 0.15, n)]
    p = strap("parchment", pts, 0.22, 0.0016, n_lo=n, up=(0, 0, 1), sc=lambda u: np.stack([1 - 0.05 * np.sin(u * 9) ** 2, np.ones(len(u))], 1), seed=seed, chamfer=0.0005)
    return [p]


@piece("scroll_case", **B())
def scroll_case(seed=9714):
    """Leather scroll case, 0.40 long, with a cap, two straps and a plain buckle."""
    body = solid("leather", [(0.0, 0.0), (0.04, 0.0), (0.045, 0.006), (0.045, 0.3), (0.048, 0.302), (0.048, 0.39), (0.042, 0.4), (0.0, 0.4)], segs=10, seed=seed, rough=0.0012)
    parts = [body]
    for z in (0.08, 0.24):
        parts.append(solid("leather_tan", [(0.0, 0.0), (0.0465, 0.0), (0.0475, 0.004), (0.0475, 0.02), (0.0465, 0.024), (0.0, 0.024)], segs=10, seed=seed + 2).move(0, 0, z))
    parts.append(bx(BRASS, 0.022, 0.006, 0.028, seed=seed + 5).rot(0, "Z").move(0, -0.049, 0.238))
    return [q.rot(90, "X").move(0, 0.2, 0.048) for q in parts]


@piece("satchel", **B())
def satchel(seed=9715):
    """Leather satchel, 0.30 wide, with a flap, a strap-and-buckle closure and a shoulder strap."""
    parts = [bx("leather", 0.30, 0.10, 0.22, ch=0.025, seed=seed)]
    parts.append(bx("leather", 0.31, 0.012, 0.13, ch=0.005, seed=seed + 1).move(0, -0.054, 0.1))
    parts.append(bx("leather", 0.31, 0.112, 0.012, ch=0.005, seed=seed + 2).move(0, -0.004, 0.214))
    parts.append(bx("leather_tan", 0.03, 0.006, 0.12, seed=seed + 3).move(0, -0.062, 0.05))
    parts.append(bx(BRASS, 0.04, 0.006, 0.03, seed=seed + 4).move(0, -0.066, 0.09))
    a = np.linspace(0, math.pi, 13)
    parts.append(strap("leather_tan", np.stack([0.155 * np.cos(a), np.full(13, 0.01), 0.16 + 0.13 * np.sin(a)], 1) * np.array([1, 1, 1]), 0.025, 0.004, n_lo=9, up=(0, 1, 0), seed=seed + 5))
    return parts


# ---- lights (all unlit) ----------------------------------------------------------------------------------------------

@piece("candle_dish_clay", **B(size=256))
def candle_dish_clay(seed=9730):
    """Clay dish with a raised socket and a stub of candle. Unlit."""
    parts = [vessel(CLAY, [(0.04, 0.0), (0.06, 0.006), (0.078, 0.03), (0.08, 0.04)], wall=0.007, segs=12, seed=seed)]
    parts.append(vessel(CLAY, [(0.03, 0.006), (0.03, 0.04), (0.027, 0.048)], wall=0.009, floor=0.006, segs=10, seed=seed + 1))
    return parts + [q.move(0, 0, 0.012) for q in candle(0.085, 0.015, seed + 2)]


def stick(mat, seed, h=0.14):
    return solid(mat, [(0.0, 0.0), (0.045, 0.0), (0.048, 0.005), (0.03, 0.014), (0.012, 0.03), (0.009, h * 0.5), (0.015, h * 0.55), (0.009, h * 0.62), (0.01, h - 0.035), (0.03, h - 0.022), (0.034, h - 0.006),
                      (0.03, h), (0.017, h), (0.016, h - 0.014), (0.0, h - 0.014)], segs=10, seed=seed, rough=0.0005)


@piece("candlestick_iron", **B())
def candlestick_iron(seed=9731):
    """Iron candlestick with a candle, 0.20 tall together. Unlit."""
    return [stick(DIRON, seed)] + [q.move(0, 0, 0.126) for q in candle(0.075, 0.014, seed + 1)]


@piece("candlestick_brass", **B())
def candlestick_brass(seed=9732):
    """Brass candlestick with a candle, 0.22 tall together. Unlit."""
    return [stick(BRASS, seed, h=0.15)] + [q.move(0, 0, 0.136) for q in candle(0.085, 0.013, seed + 1, mat="tallow")]


@piece("candelabra_iron", **B())
def candelabra_iron(seed=9733):
    """Three-armed iron candelabra, 0.28 tall, with empty cups and spikes. Unlit."""
    parts = [solid(DIRON, [(0.0, 0.0), (0.06, 0.0), (0.064, 0.006), (0.03, 0.02), (0.011, 0.04), (0.009, 0.12), (0.014, 0.126), (0.009, 0.133), (0.009, 0.23), (0.0, 0.23)], segs=10, seed=seed, rough=0.0006)]
    cup = lambda s: vessel(DIRON, [(0.01, 0.0), (0.02, 0.008), (0.024, 0.026), (0.025, 0.03)], wall=0.004, floor=0.006, segs=8, seed=s, rough=0.0004)
    for i, x in enumerate((-0.1, 0.0, 0.1)):
        zc = 0.23 if x == 0 else 0.215
        parts.append(cup(seed + 2 + i).move(x, 0, zc))
        parts.append(wire(DIRON, [(x, 0, zc + 0.006), (x, 0, zc + 0.05)], 0.0015, segs=3, n_lo=2, n_hi=6, seed=seed + 6 + i, taper=lambda t: 1 - 0.7 * t, up=(0, 1, 0)))
        if x != 0:
            s = 1 if x > 0 else -1
            parts.append(wire(DIRON, [(s * 0.008, 0, 0.15), (s * 0.05, 0, 0.14), (s * 0.09, 0, 0.16), (s * 0.1, 0, 0.215)], 0.006, segs=5, n_lo=7, n_hi=40, seed=seed + 10 + i, up=(0, 1, 0)))
    return parts


@piece("oil_lamp_clay", **B(size=256))
def oil_lamp_clay(seed=9734):
    """Open clay oil lamp, 0.12 across, pinched to a spout. Unlit, no wick flame."""
    p = vessel(CLAY, [(0.03, 0.0), (0.045, 0.006), (0.058, 0.03), (0.06, 0.042)], wall=0.006, segs=14, seed=seed)
    for at in ("lv", "hv"):
        v = getattr(p, at); th = np.arctan2(v[:, 1], v[:, 0]); k = 1 + 0.35 * np.exp(-(th / 0.35) ** 2) * smooth(v[:, 2], 0.01, 0.04)
        v[:, 0] *= k; v[:, 1] *= 1 - 0.25 * np.exp(-(th / 0.5) ** 2) * smooth(v[:, 2], 0.01, 0.04) * (np.abs(th) < 1.0)
    return [p]


@piece("lantern_iron", **B(cage=0.004))
def lantern_iron(seed=9735):
    """Iron lantern with horn panes, 0.28 tall, with a ring to hang it by. Pivot at the base. Unlit."""
    w, h0, h1 = 0.11, 0.02, 0.17
    parts = [bx(IRON, w + 0.02, w + 0.02, h0, seed=seed), bx(IRON, w + 0.02, w + 0.02, 0.014, seed=seed + 1).move(0, 0, h1)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(bx(IRON, 0.012, 0.012, h1 - h0 + 0.004, seed=seed + 3 + sx + 2 * sy).move(sx * w / 2, sy * w / 2, h0 - 0.002))
    parts.append(bx("hornpane", w - 0.006, w - 0.006, h1 - h0, ch=0.001, seed=seed + 8).move(0, 0, h0))
    roof = solid(IRON, [(0.0, 0.0), (0.085, 0.0), (0.085, 0.006), (0.03, 0.05), (0.03, 0.062), (0.0, 0.066)], segs=4, seed=seed + 9, sharp=30.0)
    parts.append(roof.rot(45, "Z").move(0, 0, h1 + 0.012))
    a = np.linspace(-0.4, 2 * math.pi - 2.2, 12)
    parts.append(wire(IRON, np.stack([0.016 * np.cos(a + 1.3), np.zeros(12), h1 + 0.092 + 0.016 * np.sin(a + 1.3)], 1), 0.0035, segs=4, n_lo=9, n_hi=30, seed=seed + 10, up=(0, 1, 0)))
    return parts


@piece("torch_unlit", **B(cage=0.006, ray=0.02))
def torch_unlit(seed=9736):
    """Unlit torch, 0.55 long: a wooden shaft with a rag-bound head tied with cord. Lies along Y."""
    parts = [solid(DARKW, [(0.0, 0.0), (0.015, 0.0), (0.017, 0.01), (0.014, 0.2), (0.02, 0.4), (0.0, 0.4)], segs=8, seed=seed, rough=0.001)]
    parts.append(blob("rag", (0.1, 0.1, 0.18), seed + 1, lumpy=0.02, tone=lambda P: 0.25 + 0.3 * fbm(P / 0.03, seed, 2)).move(0, 0, 0.375))
    for i in range(4):
        z = np.linspace(0.39, 0.53, 30); th = (i * math.pi / 2) + (1 if i % 2 else -1) * 2.4 * (z - 0.39) / 0.14
        rr = 0.05 * np.sin(np.clip((z - 0.38) / 0.17, 0.02, 0.98) * math.pi) ** 0.5 * 1.04 + 0.002
        parts.append(wire("cord", np.stack([rr * np.cos(th), rr * np.sin(th), z], 1), 0.0045, segs=3, n_lo=10, n_hi=50, seed=seed + 3 + i, up=(0, 0, 1)))
    return [q.rot(90, "X").move(0, 0.275, 0.043) for q in parts]


@piece("chamberstick_pewter", **B())
def chamberstick_pewter(seed=9737):
    """Pewter chamberstick: a saucer with a socket, an open hooked finger handle and a candle. Unlit."""
    parts = [vessel(PEWTER, [(0.045, 0.0), (0.06, 0.004), (0.078, 0.018), (0.08, 0.022)], wall=0.004, floor=0.004, segs=14, seed=seed, rough=0.0005)]
    parts.append(vessel(PEWTER, [(0.02, 0.004), (0.018, 0.03), (0.022, 0.04)], wall=0.004, floor=0.004, segs=8, seed=seed + 1, rough=0.0004))
    a = np.linspace(-2.4, 2.0, 12)
    parts.append(strap(PEWTER, np.stack([0.1 + 0.022 * np.cos(a), np.zeros(12), 0.034 + 0.022 * np.sin(a)], 1), 0.01, 0.004, n_lo=10, up=(0, 1, 0), seed=seed + 2))
    return parts + [q.move(0, 0, 0.01) for q in candle(0.1, 0.0135, seed + 3)]
