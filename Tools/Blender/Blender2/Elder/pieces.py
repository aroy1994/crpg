"""The 19 Elder pieces (the Breach), rebuilt on the old layouts from Tools/Blender/build_kit.py ("Elder Age" section):
same names, sizes within about 5 % and pivots; walls 4 m wide with their face on y = 0 looking to -y (depth toward +y),
floors 4 x 4 m centred, the wall block 2 x 2 m centred, so the old snapping grid holds.

Look (docs/world/elder-age-look.md): seamless green-black stone, no blocks, no mortar, no tool marks; rings and arcs,
crisp geometry slightly too tall and narrow; cold blue-white ward-light only in carved channels (elder_glow), and only
on pieces whose old version had the Ward material; violet frost (elder_frost) only where the old piece had the Rune
material (where the Prisoner passed). Cartouches are scraped: nothing legible. No faces anywhere.
Blender axes: x across, y depth (front = -y), z up.
"""
import math, random
from mathutils import Vector, Matrix
import elderlib as tl
from elderlib import T, Rx, Ry, Rz
import shapes as S
from shapes import STONE, ROCK, GLOW, FROST, DEAD, FRACT, SCRAPED, WATER, ALLOY

PIECES = {}


def piece(fn):
    PIECES[fn.__name__] = fn
    return fn


def segs(g, n):
    return n if g.lod0 else max(8, n // 2)


# ======================================================================================================== walls

def slab(g, x0, x1, y0, y1, z0, z1, feats=(), front=True):
    """A seamless slab whose front face (y = y0) is carved with features; UVs metric and continuous across slabs."""
    if front:
        S.relief(g, S.plane_front(y0), S.rect(x0, z0, x1, z1), feats)
    g.block((x0, y0, z0), (x1, y1, z1), STONE, skip="-z" + ("-y" if front else ""), off=(0.0, 0.0))


def tall_field(cx, z0, z1, hw, head, n):
    """A tall narrow round-headed outline: straight sides from z0, a half-ellipse head of height `head` up to z1."""
    zs = z1 - head
    pts = [(cx + hw, z0), (cx + hw, zs)]
    for i in range(1, n):
        t = math.pi * i / n
        pts.append((cx + hw * math.cos(t), zs + head * math.sin(t)))
    pts += [(cx - hw, zs), (cx - hw, z0)]
    return pts


@piece
def elder_wall_panel(g):
    """Plain 4 m panel of seamless stone with one tall, shallow, round-headed field: the walls' rhythm is a little
    too tall and narrow for people."""
    field = tall_field(0.0, 0.5, 4.1, 0.9, 0.9, segs(g, 24))
    slab(g, -2, 2, 0, 0.8, 0, 4.5, [dict(loop=field, d=0.035, floor=STONE, bevel=0.014)])


def _cartouche(g, cz, a, b, seed):
    """A raised oval frame (proud of the wall) whose field was ground flat in a hurry: the inner edge chipped and
    uneven, the field dished and rough. Returns the hole loop in the wall face."""
    rng = random.Random(seed)
    n = segs(g, 48)
    P, N = S.plane_front(0.0)
    # chips: a few angles where the grinder bit into the frame
    chips = [(rng.uniform(0, 2 * math.pi), rng.uniform(0.2, 0.5), rng.uniform(0.07, 0.16)) for _ in range(8)]
    jit = [rng.uniform(-1, 1) for _ in range(n)]
    def loop(s, d, rough=0.0):
        out = []
        for i in range(n):
            t = 2 * math.pi * i / n
            k = s
            if rough:
                k -= rough * (0.5 + 0.5 * jit[i]) * 0.03 / max(a, b)
                for ca, cw, cd in chips:
                    dd = abs((t - ca + math.pi) % (2 * math.pi) - math.pi)
                    if dd < cw:
                        k += cd * (1 - dd / cw) / max(a, b) * 1.0
            out.append((a * k * math.cos(t), cz + b * k * math.sin(t), d))
        return out
    # moulding: from the wall face out to the crown and back down to the chipped inner lip, then the field
    rings = [loop(1.0, 0.0), loop(0.985, -0.08), loop(0.95, -0.15), loop(0.91, -0.17), loop(0.87, -0.15),
             loop(0.845, -0.09, 1), loop(0.84, -0.055, 1.6)]
    for k in range(len(rings) - 1):
        A, B = rings[k], rings[k + 1]
        for i in range(n):
            j = (i + 1) % n
            pts = [g.W(P(A[i][0], A[i][1], A[i][2])), g.W(P(A[j][0], A[j][1], A[j][2])),
                   g.W(P(B[j][0], B[j][1], B[j][2])), g.W(P(B[i][0], B[i][1], B[i][2]))]
            m = (A[i][0] + A[j][0]) / 2, (A[i][1] + A[j][1]) / 2
            outd = Vector((m[0], 0, (m[1] - cz))).normalized() * (1 if k < 3 else -1) + Vector((0, -1.2, 0))
            spec = STONE if k < 5 else FRACT
            with S._Spec(g, spec) as slot:
                g.face(pts, slot, out=("dir", g.Wd(outd.normalized())))
    # the field: dished a little (ground deeper in the middle), stretched over the scraped cell
    lip = rings[-1]
    mid = [(x * 0.55, cz + (z - cz) * 0.55, -0.035 + 0.008 * math.sin(i * 1.7 + 0.5) * rng.random()) for i, (x, z, _) in enumerate(lip)]
    with S._Spec(g, SCRAPED) as slot:
        for i in range(n):
            j = (i + 1) % n
            for A, B in ((lip, mid),):
                pts = [g.W(P(*A[i])), g.W(P(*A[j])), g.W(P(*B[j])), g.W(P(*B[i]))]
                g.face(pts, slot, out=("dir", g.Wd((0, -1, 0))))
            g.face([g.W(P(*mid[i])), g.W(P(*mid[j])), g.W(P(0, cz, -0.03))], slot, out=("dir", g.Wd((0, -1, 0))))
    return [(x, z) for x, z, _ in rings[0]]


@piece
def elder_wall_cartouche(g):
    """The plain panel with an oval cartouche whose name and likeness were scraped away in a hurry."""
    hole = _cartouche(g, 2.35, 0.98, 1.42, 7)
    S.relief(g, S.plane_front(0.0), S.rect(-2, 0, 2, 4.5), holes=[hole])
    g.block((-2, 0, 0), (2, 0.8, 4.5), STONE, skip="-z-y", off=(0.0, 0.0))


def _script_band(g, x0, x1, z0, z1, seed):
    """Circle-and-arc writing (never letters) inlaid in ward-light on a band standing 4 cm proud of the wall."""
    rng = random.Random(seed)
    band = S.rect(x0, z0, x1, z1)
    slab(g, -2, 2, 0, 0.8, 0, 4.5, [dict(loop=band, d=-0.04, floor=STONE)])
    pl = S.plane_front(0.0)
    zc = (z0 + z1) / 2
    w = 0.022
    n = segs(g, 20)
    strokes = []                       # (kind, args): drawn twice, a dark carved bed first, then the light in it
    def RS(*a):
        strokes.append(("ring", a))
    def FP(x0_, z0_, x1_, z1_):
        strokes.append(("rect", (x0_, z0_, x1_, z1_)))
    # guide lines above and below the writing
    for zz in (z0 + 0.07, z1 - 0.07):
        FP(x0 + 0.06, zz - 0.011, x1 - 0.06, zz + 0.011)
    slots = 8
    step = (x1 - x0 - 0.2) / slots
    for k in range(slots):
        cx = x0 + 0.1 + step * (k + 0.5)
        kind = rng.choice("ABCDE") if k else "A"
        if kind == "A":       # two interlocking rings
            RS(cx - 0.06, zc, 0.11, w, 0, 2 * math.pi, n)
            RS(cx + 0.06, zc, 0.11, w, 0, 2 * math.pi, n)
        elif kind == "B":     # a ring holding a small ring off-centre
            RS(cx, zc, 0.13, w, 0, 2 * math.pi, n)
            RS(cx + 0.04, zc + 0.03, 0.035, w * 0.8, 0, 2 * math.pi, max(8, n // 2))
        elif kind == "C":     # two arcs turned toward each other
            RS(cx - 0.05, zc, 0.12, w, -1.1, 1.1, n // 2)
            RS(cx + 0.05, zc, 0.12, w, math.pi - 1.1, math.pi + 1.1, n // 2)
        elif kind == "D":     # a crescent opening to the right, a small ring at its mouth
            RS(cx - 0.02, zc, 0.13, w, math.pi * 0.3, math.pi * 1.7, n)
            RS(cx + 0.09, zc, 0.04, w * 0.8, 0, 2 * math.pi, max(8, n // 2))
        else:                 # two rings one inside the other, an arc outside them
            RS(cx, zc, 0.12, w, 0, 2 * math.pi, n)
            RS(cx, zc, 0.055, w * 0.8, 0, 2 * math.pi, max(8, n // 2))
            RS(cx, zc, 0.175, w * 0.8, -0.5, 0.9, max(6, n // 3))
        if k < slots - 1 and rng.random() < 0.45:     # a short joining stroke
            xa = cx + step * 0.5 - 0.05
            FP(xa, zc - 0.009, xa + 0.10, zc + 0.009)
    lift = -0.0405
    for spec, grow in ((DEAD, 0.016), (GLOW, 0.0)):
        for kind, a in strokes:
            lift -= 0.00015
            if kind == "ring":
                cx_, cz_, r_, w_, t0, t1, nn = a
                S.ring_strip(g, pl, cx_, cz_, r_, w_ + grow, t0, t1, nn, spec, lift)
            else:
                x0_, z0_, x1_, z1_ = a
                S.flat_poly(g, pl, S.rect(x0_ - grow / 2, z0_ - grow / 2, x1_ + grow / 2, z1_ + grow / 2), spec, lift)


@piece
def elder_wall_script(g):
    """The plain panel with a band of the Elder script in ward-light."""
    _script_band(g, -1.85, 1.85, 2.2, 3.0, 11)


@piece
def elder_wall_block(g):
    """A 2 x 2 x 4.2 m block of seamless stone, with one dead channel running round it at 2.6 m (it lines up with the
    next block)."""
    zg0, zg1, d = 2.585, 2.615, 0.015
    for k in range(4):
        with g.xf(Rz(90 * k)):
            y = -1.0
            g.quad((-1, y, 0), (1, y, 0), (1, y, zg0), (-1, y, zg0), STONE, facing=(0, -1, 0))
            g.quad((-1, y, zg1), (1, y, zg1), (1, y, 4.2), (-1, y, 4.2), STONE, facing=(0, -1, 0))
            a, b = -1 + d, 1 - d
            g.quad((a, y + d, zg0), (b, y + d, zg0), (b, y + d, zg1), (a, y + d, zg1), DEAD[0], facing=(0, -1, 0),
                   uvs=[(0.1, 0.1), (0.9, 0.1), (0.9, 0.9), (0.1, 0.9)])
            g.quad((-1, y, zg0), (1, y, zg0), (b, y + d, zg0), (a, y + d, zg0), STONE, facing=(0, 0, 1))
            g.quad((-1, y, zg1), (1, y, zg1), (b, y + d, zg1), (a, y + d, zg1), STONE, facing=(0, 0, -1))
    g.quad((-1, -1, 4.2), (1, -1, 4.2), (1, 1, 4.2), (-1, 1, 4.2), STONE, facing=(0, 0, 1))
    _fix_cell(g, "channel")


def _fix_cell(g, cell):
    """Faces put on an atlas slot with 0..1 UVs outside a cell context: move them onto the cell."""
    import atlas
    u0, v0, u1, v1 = atlas.cell_uv(cell)
    for k, (pts, uvs, slot) in enumerate(g.faces):
        if slot == "elder_detail" and all(0.0 <= u <= 1.0 and 0.0 <= v <= 1.0 for u, v in uvs) and max(u for u, _ in uvs) <= 0.9 + 1e-6 and min(u for u, _ in uvs) >= 0.1 - 1e-6:
            g.faces[k] = (pts, [(u0 + u * (u1 - u0), v0 + v * (v1 - v0)) for u, v in uvs], slot)


# ======================================================================================================== floors

def _floor_top(g, z, grooves, R=1.85, H=2.0, n=64):
    """The 4 x 4 m ring floor's top: concentric grooves (r_centre, width, spec) inside R, then out to the square."""
    n = segs(g, n)
    a0 = math.pi / 4
    items = [(R, z)] + [S.hgroove(rc + w / 2, rc - w / 2, z, 0.02, sp) for rc, w, sp in sorted(grooves, reverse=True)]
    prof, specs, jit = S.build_prof(*(items + [(0.0, z)]))
    S.lathe(g, prof, specs, n, a0, a0 + 2 * math.pi, jit=jit)
    for i in range(n):
        t0 = a0 + 2 * math.pi * i / n; t1 = a0 + 2 * math.pi * (i + 1) / n
        def sq(t):
            k = H / max(abs(math.cos(t)), abs(math.sin(t)))
            return (k * math.cos(t), k * math.sin(t), z)
        c0 = (R * math.cos(t0), R * math.sin(t0), z); c1 = (R * math.cos(t1), R * math.sin(t1), z)
        g.quad(c0, c1, sq(t1), sq(t0), STONE, facing=(0, 0, 1))


FLOOR_GROOVES = [(0.25, 0.05, GLOW), (0.6, 0.04, DEAD), (1.1, 0.04, DEAD), (1.6, 0.05, GLOW)]


@piece
def elder_floor_rings(g):
    """A 4 m floor tile carved with concentric rings: the inner and outer channels carry ward-light, the middle two
    are dead."""
    _floor_top(g, 0.14, FLOOR_GROOVES)
    for k in range(4):
        with g.xf(Rz(90 * k)):
            g.quad((-2, -2, 0), (2, -2, 0), (2, -2, 0.14), (-2, -2, 0.14), STONE, facing=(0, -1, 0))


def _clip(poly, inside, inter):
    out = []
    for i in range(len(poly)):
        a = poly[i]; b = poly[(i + 1) % len(poly)]
        ia, ib = inside(a), inside(b)
        if ia:
            out.append(a)
        if ia != ib:
            out.append(inter(a, b))
    return out


def _clip_faces(faces, cells):
    """Sutherland-Hodgman clip of (pts, uvs, slot) faces against convex 2D cells given as lists of half-planes
    f(x, y) <= 0 (linear in x, y). Points carry their UVs."""
    res = []
    for pts, uvs, slot in faces:
        P = [(Vector(p), Vector((u, v, 0))) for p, (u, v) in zip(pts, uvs)]
        for cell in cells:
            Q = P
            for f in cell:
                if len(Q) < 3:
                    break
                def inside(q, f=f):
                    return f(q[0].x, q[0].y) <= 1e-9
                def inter(a, b, f=f):
                    fa, fb = f(a[0].x, a[0].y), f(b[0].x, b[0].y)
                    t = fa / (fa - fb)
                    return (a[0].lerp(b[0], t), a[1].lerp(b[1], t))
                Q = _clip(Q, inside, inter)
            if len(Q) >= 3:
                res.append(([q[0] for q in Q], [(q[1].x, q[1].y) for q in Q], slot))
    return res


@piece
def elder_floor_rings_cracked(g):
    """The ring tile split by the blast along a jagged line: the back half heaved up on its far edge, the gap under
    it dark, violet frost creeping out of the crack."""
    xs = [-2.0, -1.25, -0.55, 0.2, 0.95, 1.5, 2.0]
    ys = [0.06, -0.09, 0.07, -0.06, 0.08, -0.03, 0.04]
    def line(k):
        return lambda x, y, k=k: y - (ys[k] + (ys[k + 1] - ys[k]) * (x - xs[k]) / (xs[k + 1] - xs[k]))
    def zig(x):
        for k in range(len(xs) - 1):
            if xs[k] <= x <= xs[k + 1]:
                return ys[k] + (ys[k + 1] - ys[k]) * (x - xs[k]) / (xs[k + 1] - xs[k])
        return ys[-1]
    tmp = tl.Geo(lod=g.lod, seed=3)
    _floor_top(tmp, 0.14, [(0.25, 0.05, DEAD), (0.6, 0.04, DEAD), (1.1, 0.04, DEAD), (1.6, 0.05, DEAD)])
    cellsA = [[(lambda x, y, a=xs[k]: a - x), (lambda x, y, b=xs[k + 1]: x - b), line(k)] for k in range(len(xs) - 1)]
    cellsB = [[(lambda x, y, a=xs[k]: a - x), (lambda x, y, b=xs[k + 1]: x - b), (lambda x, y, f=line(k): -f(x, y))] for k in range(len(xs) - 1)]
    th = -math.degrees(math.asin(0.235))
    MB = T(0, 2, 0) @ Rx(th) @ T(0, -2, 0)
    for half, cells, M in (("A", cellsA, Matrix.Identity(4)), ("B", cellsB, MB)):
        with g.xf(M):
            for pts, uvs, slot in _clip_faces(tmp.faces, cells):
                g.face([g.W(p) for p in pts], slot, uvs=uvs, out=("dir", g.Wd((0, 0, 1))))
            # the broken edge along the crack, and the tile's outer sides
            for k in range(len(xs) - 1):
                a = (xs[k], ys[k]); b = (xs[k + 1], ys[k + 1])
                sgn = 1 if half == "A" else -1
                nrm = Vector((-(b[1] - a[1]), b[0] - a[0], 0)).normalized() * sgn
                with S._Spec(g, FRACT) as slot:
                    g.quad((a[0], a[1], 0), (b[0], b[1], 0), (b[0], b[1], 0.14), (a[0], a[1], 0.14), slot, facing=tuple(nrm))
            y_lo, y_hi = (-2, None) if half == "A" else (None, 2)
            for x in (-2, 2):
                ya, yb = (-2, zig(x)) if half == "A" else (zig(x), 2)
                g.quad((x, ya, 0), (x, yb, 0), (x, yb, 0.14), (x, ya, 0.14), STONE, facing=(x / 2, 0, 0))
            yy = -2 if half == "A" else 2
            g.quad((-2, yy, 0), (2, yy, 0), (2, yy, 0.14), (-2, yy, 0.14), STONE, facing=(0, yy / 2, 0))
    # under the heaved half: the dark gap (broken bedding) down to the floor
    with S._Spec(g, FRACT) as slot:
        for k in range(len(xs) - 1):
            a = MB @ Vector((xs[k], ys[k], 0)); b = MB @ Vector((xs[k + 1], ys[k + 1], 0))
            a0 = Vector((a.x, a.y, 0)); b0 = Vector((b.x, b.y, 0))
            g.face([a0, b0, b, a], slot, out=("dir", Vector((0, -1, 0))))
        for x in (-2, 2):
            c0 = MB @ Vector((x, zig(x), 0)); c1 = MB @ Vector((x, 2, 0))
            g.face([Vector((x, c0.y, 0)), Vector((x, c1.y, 0)), c1, c0], slot, out=("dir", Vector((x, 0, 0))))
    # violet frost creeping out of the crack over the front half
    rng = random.Random(5)
    n = 40 if g.lod0 else 20
    top = []; bot = []
    for i in range(n + 1):
        x = -1.95 + 3.9 * i / n
        y = zig(x) - 0.004
        top.append((x, y, 0.1435))
        bot.append((x, y - (0.03 + 0.12 * rng.random() ** 2), 0.1435))
    S.polyface(g, bot + list(reversed(top)), FROST, (0, 0, 1))
    if g.lod0:
        for k in range(6):
            x = -1.6 + 0.62 * k + rng.uniform(-0.1, 0.1)
            S.crystal(g, (x, zig(x) + 0.01, 0.0), 0.16 + 0.1 * rng.random(), 0.025, 40 + k, lean=(0.0, -0.4))


# ======================================================================================================== pillars

@piece
def elder_pillar(g):
    """A smooth round pillar with no capital and no base; a thin spiral channel of ward-light winds twice up it."""
    S.spiral_column(g, 0.515, 0.0, 5.4, 2.0, 0.12, 0.018, GLOW, n_cols=segs(g, 24), row_h=0.15 if g.lod0 else 0.3,
                    bev=0.012)


@piece
def elder_pillar_broken(g):
    """A pillar snapped by the blast: the stump with a jagged break, its channel crusted with violet frost; a fallen
    drum of it lying on the back side; shards and a little mine rock in front."""
    rng = random.Random(21)
    nc = segs(g, 24)
    tops = [1.79 + 0.19 * math.sin(2 * math.pi * i / nc * 2 + 0.7) + 0.03 * rng.uniform(-1, 1) for i in range(nc + 1)]
    tops[-1] = tops[0]
    S.spiral_column(g, 0.5, 0.0, 2.0, 0.75, 0.12, 0.018, FROST, n_cols=nc, row_h=0.15 if g.lod0 else 0.3,
                    top=lambda i: tops[i], bev=0.012)
    # the fallen drum: lying along y behind the stump, its broken face toward it
    dt = [0.9 + 0.08 * math.sin(2 * math.pi * i / nc * 3) + 0.02 * rng.uniform(-1, 1) for i in range(nc + 1)]
    dt[-1] = dt[0]
    with g.xf(T(0.2, 1.55, 0.5) @ Rx(90)):
        S.spiral_column(g, 0.5, 0.0, 1.0, 0.4, 0.12, 0.018, DEAD, n_cols=nc, row_h=0.2 if g.lod0 else 0.5,
                        top=lambda i: dt[i], phase=1.0, bev=0.012)
        S.polyface(g, [(0.5 * math.cos(-2 * math.pi * i / nc), 0.5 * math.sin(-2 * math.pi * i / nc), 0.0) for i in range(nc)],
                   FRACT, (0, 0, -1))
    # shards of the pillar and a little mine rock spilled in front
    for k, (x, y, s) in enumerate([(-0.2, -0.75, 0.16), (0.25, -0.95, 0.11), (0.45, -0.62, 0.09), (-0.4, -1.0, 0.08),
                                   (0.05, -1.05, 0.07)]):
        S.shard(g, (x, y, s * 0.6), (s, s * 0.8, s * 0.6), 60 + k, floor=-0.04)
    if g.lod0:
        S.rock(g, (-0.38, -0.6, 0.06), (0.14, 0.12, 0.09), 3, subdiv=1, floor=-0.03)
        S.rock(g, (0.5, -0.9, 0.05), (0.1, 0.09, 0.07), 4, subdiv=1, floor=-0.03)
    S.frost_patch(g, (0.15, -0.62, 0.0), 0.28, 9)


# ======================================================================================================== arch and doors

def _arch_outline(n):
    """The ring arch's silhouette: a full circle (r 2.475 about z 2.4) standing on two straight flanks below 1 m."""
    R, cz, zf = 2.475, 2.4, 1.0
    tr = math.asin((zf - cz) / R)
    pts = [(R * math.cos(tr + (math.pi - 2 * tr) * i / n), cz + R * math.sin(tr + (math.pi - 2 * tr) * i / n)) for i in range(n + 1)]
    xf = R * math.cos(tr)
    return pts + [(-xf, -0.075), (xf, -0.075)]


@piece
def elder_arch(g):
    """A doorway made of one stone ring: the opening tall and narrow, a ward-light channel tracing the ring on both
    faces, the Vigil's closed ring over the opening."""
    n = segs(g, 64)
    outer = _arch_outline(n)
    opening = tall_field(0.0, 0.0, 4.15, 1.15, 1.55, n // 2)
    rc, w = 2.22, 0.06
    t_end = math.acos((1.15 + 0.07) / rc)
    chan = S.arc_band(0.0, 2.4, rc - w / 2, rc + w / 2, -t_end, math.pi + t_end, n)
    sign = S.closed_ring(0.0, 4.37, 0.125, 0.05, n=segs(g, 32), halo=1.35)
    D = 0.52
    front = [dict(loop=chan, d=0.024, floor=GLOW, bevel=0.009)] + [dict(loop=l, d=0.02, floor=GLOW, bevel=0.004) for l in sign]
    S.relief(g, S.plane_front(-D), outer, front, holes=[opening])
    S.relief(g, S.plane_back(D), outer, [dict(loop=chan, d=0.024, floor=GLOW, bevel=0.009)], holes=[opening])
    S.tube(g, opening, S.plane_front(-D)[0], 0.0, 2 * D, STONE, inward=True)
    S.tube(g, outer, S.plane_front(-D)[0], 0.0, 2 * D, STONE, inward=False)


def _frame(g, n):
    """The round door's frame: a stepped ring (r 2.0 to 2.5, 1 m deep) with a dead channel on its face."""
    prof, specs, jit = S.build_prof((2.0, -0.5), (2.5, -0.5), (2.5, 0.47), (2.47, 0.5), S.hgroove(2.40, 2.36, 0.5, 0.022, DEAD),
                                    (2.265, 0.5), (2.25, 0.485), (2.25, 0.42), (2.0, 0.42), (2.0, -0.5))
    with g.xf(T(0, 0, 2.3) @ Rx(90)):
        S.lathe(g, prof, specs, n, math.pi / 2, math.pi / 2 + 2 * math.pi, jit=jit)


def _door_disc(g, n, sign_spec):
    """The one-piece round door, 0.4 m thick: concentric dead grooves round a plain middle carved with the closed
    ring (lit when sealed, frosted where the Prisoner went through)."""
    a0 = math.pi / 2
    S.lathe(g, [(0.0, -0.2), (1.97, -0.2), (1.97, 0.17), (1.94, 0.2)], [STONE, STONE, STONE], n, a0, a0 + 2 * math.pi)
    prof, specs, jit = S.build_prof((1.94, 0.2), S.hgroove(1.72, 1.68, 0.2, 0.018, DEAD), S.hgroove(1.42, 1.38, 0.2, 0.018, DEAD),
                                    (1.3, 0.2))
    S.lathe(g, prof, specs, n, a0, a0 + 2 * math.pi, jit=jit)
    inner = S.ellipse(0, 0, 1.3, 1.3, n, a0)
    sign = S.closed_ring(0.0, 0.0, 1.02, 0.12, n=n, halo=1.18)
    S.relief(g, S.plane_top(0.2), inner, [dict(loop=l, d=0.03, floor=sign_spec, bevel=0.012) for l in sign])


@piece
def elder_sealed_door(g):
    """A round one-piece stone door in a stepped ring frame, carved with the closed ring in ward-light: sealed."""
    n = segs(g, 56)
    _frame(g, n)
    with g.xf(T(0, 0, 2.3) @ Rx(90)):
        _door_disc(g, n, GLOW)


@piece
def elder_door_open(g):
    """The round door cracked open and shoved aside, its closed ring gone dark under violet frost; frost on the
    frame's left reveal and on the floor behind, where something went through."""
    n = segs(g, 56)
    _frame(g, n)
    with g.xf(T(0.9, 0.9, 0) @ Rz(-28) @ T(0, 0, 1.975) @ Rx(90)):     # shoved aside, it rests on the floor
        _door_disc(g, n, FROST)
    # frost on the frame's reveal (inner face, r 2.0), left side
    rng = random.Random(4)
    m = 36 if g.lod0 else 12
    with g.xf(T(0, 0, 2.3) @ Rx(90)):
        with S._Spec(g, FROST) as slot:
            ja = [0.05 * rng.random() for _ in range(m + 1)]; jb = [0.05 * rng.random() for _ in range(m + 1)]
            za = lambda i: -0.42 + 0.12 * (1 + math.sin(i * 0.9)) + ja[i]
            zb = lambda i: 0.36 - 0.2 * (1 + math.sin(i * 0.55 + 1)) * (abs(i - m / 2) / m + 0.2) - jb[i]
            for i in range(m):
                t0 = math.radians(150 + 85 * i / m); t1 = math.radians(150 + 85 * (i + 1) / m)
                r = 1.995
                pts = [(r * math.cos(t0), r * math.sin(t0), za(i)), (r * math.cos(t1), r * math.sin(t1), za(i + 1)),
                       (r * math.cos(t1), r * math.sin(t1), zb(i + 1)), (r * math.cos(t0), r * math.sin(t0), zb(i))]
                tm = (t0 + t1) / 2
                g.face([g.W(p) for p in pts], slot, out=("dir", g.Wd((-math.cos(tm), -math.sin(tm), 0))))
    S.frost_patch(g, (-1.0, 1.1, 0.0), 0.55, 12)
    S.frost_patch(g, (-0.3, 1.5, 0.0), 0.32, 13)


# ======================================================================================================== alcove, well

@piece
def warden_alcove(g):
    """A tall narrow round-headed niche (ward-light tracing its mouth, the closed ring on its back wall) holding a
    smooth, eyeless mask of pale alloy on a stand. Never shows what is behind a mask."""
    n = segs(g, 32)
    outer = tall_field(0.0, 0.0, 5.125, 0.975, 0.975, n)
    opening = tall_field(0.0, 0.12, 4.5, 0.6, 0.6, n)
    # the lit channel round the niche's mouth (a U from floor to floor)
    def offs(o):
        return tall_field(0.0, 0.3, 4.5 + o, 0.6 + o, 0.6 + o, n)
    a = offs(0.10); b = offs(0.14)
    chan = list(reversed(a)) + b
    yF, yB = -0.45, 0.9
    S.relief(g, S.plane_front(yF), outer, [dict(loop=chan, d=0.02, floor=GLOW, bevel=0.007)], holes=[opening])
    S.tube(g, opening, S.plane_front(yF)[0], 0.0, 0.45, STONE, inward=True)
    S.relief(g, S.plane_front(0.0), opening, [dict(loop=l, d=0.02, floor=GLOW, bevel=0.005)
                                              for l in S.closed_ring(0.0, 3.3, 0.2, 0.05, n=segs(g, 32))])
    S.tube(g, outer, S.plane_front(yF)[0], 0.0, yB - yF, STONE, inward=False)
    S.relief(g, S.plane_back(yB), outer)
    g.block((-0.7, -0.52, 0.0), (0.7, yF, 0.12), STONE, skip="-z+y", off=(0.0, 0.0))
    # the stand and the mask
    m = segs(g, 16)
    with g.xf(T(0, -0.2, 0.12)):
        S.lathe(g, [(0.0, 0.0), (0.16, 0.0), (0.16, 0.025), (0.06, 0.05), (0.03, 0.07), (0.03, 1.62), (0.05, 1.66),
                    (0.0, 1.68)], [ALLOY] * 7, m)
    with g.xf(T(0, -0.24, 1.95) @ Rx(90) @ Matrix.Diagonal((0.19, 0.27, 1.0, 1.0))):
        prof = [(0.0, -0.01), (1.0, -0.01), (1.0, 0.0)] + [(math.cos(t), 0.075 * math.sin(t)) for t in [math.pi / 2 * k / 6 for k in range(1, 7)]]
        S.lathe(g, prof, [ALLOY] * (len(prof) - 1), segs(g, 24))


@piece
def dark_well(g):
    """A round shaft of still black water inside a low parapet with a rounded lip; a ward-light channel runs round
    the top of the lip."""
    n = segs(g, 56)
    prof, specs, jit = S.build_prof((1.2, 0.0), (1.575, 0.0), (1.575, 0.36), (1.55, 0.42), (1.5, 0.46),
                                    S.hgroove(1.43, 1.37, 0.46, 0.02, GLOW), (1.27, 0.46), (1.22, 0.43), (1.2, 0.37), (1.2, 0.0))
    S.lathe(g, prof, specs, n, jit=jit, warp=_chips([(0.6, 0.44, 0.16, 0.05, 0.02), (2.9, 0.45, 0.12, 0.04, 0.015),
                                                     (4.6, 0.40, 0.2, 0.07, 0.018)], 1.0, rmin=1.45))
    S.relief(g, S.plane_top(0.06), S.ellipse(0, 0, 1.2, 1.2, n), base=WATER)


# ======================================================================================================== ward stones

def _chips(chips, s, rmin=0.0):
    """warp() for S.lathe: chips knocked out of worn edges. chips = [(angle, z, half-width angle, half-height, depth)]
    (z, half-height and depth in metres at scale 1, multiplied by s). Only points at r >= rmin * s move."""
    def warp(r, t, z):
        if r < rmin * s:
            return r, z
        for ta, zc, wt, wz, dp in chips:
            dt = (t - ta + math.pi) % (2 * math.pi) - math.pi
            f = 1 - (dt / wt) ** 2 - ((z - zc * s) / (wz * s)) ** 2
            if f > 0:
                r -= dp * s * f * f
        return r, z
    return warp


def _egg(s):
    """The ward stone's body (r, z) from where it rises out of its foot to the crown: a worked standing stone, not an
    egg. It swells to its widest a little below the middle, narrows as a long cone to a crisp shoulder at 1.56 m, and is
    closed by a low domed cap (the crown); a slight flare where it leaves the foot. Same height (1.83 m) and widest
    radius (0.575 m) as the old egg, so the bounds and pivot hold."""
    body = [(0.43, 0.10), (0.415, 0.12), (0.43, 0.16), (0.47, 0.24), (0.515, 0.35), (0.548, 0.48), (0.568, 0.62),
            (0.575, 0.76), (0.571, 0.90), (0.556, 1.04), (0.53, 1.17), (0.495, 1.29), (0.458, 1.40), (0.425, 1.48),
            (0.408, 1.515),
            (0.422, 1.53), (0.425, 1.555), (0.412, 1.582), (0.385, 1.596),   # the shoulder: a proud turned bead
            ] + [(rr, 1.4174 + math.sqrt(max(0.0, 0.4126 ** 2 - rr * rr)))     # the crown: a low spherical cap
                 for rr in (0.37, 0.33, 0.28, 0.22, 0.155, 0.08, 0.0)]
    return [(r * s, z * s) for r, z in body]


# chips on the foot's rim, the shoulder and the body (none on the front, where the sign is: t = -90 deg)
WARD_CHIPS = [(math.radians(20), 0.09, 0.16, 0.045, 0.022), (math.radians(140), 0.085, 0.12, 0.04, 0.018),
              (math.radians(250), 0.09, 0.2, 0.05, 0.02),
              (math.radians(75), 1.56, 0.18, 0.05, 0.018), (math.radians(200), 1.55, 0.14, 0.045, 0.016),
              (math.radians(315), 1.57, 0.12, 0.04, 0.014),
              (math.radians(110), 0.7, 0.14, 0.09, 0.008), (math.radians(345), 1.1, 0.1, 0.07, 0.006)]


def _ward_profile(s, groove_spec, cut=None):
    """cut: z above which the stone is sheared off (the broken stone loses its top as a flat fracture).
    Returns (profile, specs, jit) for S.lathe."""
    egg = _egg(s)
    grooves = [(0.42 * s, 0.048 * s, groove_spec), (1.22 * s, 0.048 * s, groove_spec), (1.44 * s, 0.04 * s, groove_spec)]
    if cut is not None:
        grooves = [g_ for g_ in grooves if g_[0] + g_[1] < cut]
    gp, gs, gj = S.grooved(egg, grooves, dpt=0.018 * s, bev=0.006 * s, with_jit=True)
    if cut is not None:
        rc = _r_of(egg, cut)
        keep = [k for k, (r, z) in enumerate(gp) if z < cut]
        gp = [gp[k] for k in keep] + [(rc, cut), (0.0, cut)]
        gs = gs[:len(keep) - 1] + [STONE, FRACT]
        gj = {k: v for k, v in gj.items() if k < len(keep)}
    # the foot: a low round plinth, its top edge chamfered and worn, the body rising out of it
    plinth = [(0.0, 0.0), (0.55 * s, 0.0), (0.55 * s, 0.07 * s), (0.53 * s, 0.09 * s), (0.47 * s, 0.095 * s)]
    jit = {k + len(plinth): v for k, v in gj.items()}
    return plinth + gp, [STONE] * len(plinth) + gs, jit


def ward_body(g, s, groove_spec, n, a0=0.0, a1=2 * math.pi, cut=None):
    """The ward stone's foot and body, lathed, with its worn channel lips and chipped edges."""
    prof, specs, jit = _ward_profile(s, groove_spec, cut)
    S.lathe(g, prof, specs, n, a0, a1, jit=jit, warp=_chips(WARD_CHIPS, s))
    return prof, specs


def _r_of(prof, z):
    best = None
    for k in range(len(prof) - 1):
        (ra, za), (rb, zb) = prof[k], prof[k + 1]
        if za <= z <= zb and zb > za:
            best = ra + (rb - ra) * (z - za) / (zb - za)
    return best if best is not None else 0.0


def _egg_surf(s):
    egg = _egg(s)
    def surf(phi, z):
        r = _r_of(egg, z)
        dz = 0.01
        drdz = (_r_of(egg, z + dz) - _r_of(egg, z - dz)) / (2 * dz)
        p = (r * math.cos(phi), r * math.sin(phi), z)
        n = Vector((math.cos(phi), math.sin(phi), -drdz)).normalized()
        return p, n
    return surf


def _sign_on_egg(g, s, spec):
    """The closed ring (S.seal_arcs: keystone at the bottom, brow arc over the top) laid into the stone's front (-y)
    between the channels: each stroke a dark carved bed with the light (or frost) lying in it."""
    surf = _egg_surf(s)
    cz, r, w = 0.84 * s, 0.17 * s, 0.035 * s
    egg = _egg(s)
    def at(x, z):
        rr = _r_of(egg, z)
        phi = -math.pi / 2 + math.asin(max(-1, min(1, x / rr)))
        return (phi, z)
    for rc, wd, t0, t1 in S.seal_arcs(r, w):
        m = max(4, int(32 * (t1 - t0) / (2 * math.pi)) + 2)
        ts = [t0 + (t1 - t0) * i / (m - 1) for i in range(m)]
        path = [at(rc * math.cos(t), cz + rc * math.sin(t)) for t in ts]
        S.surface_strip(g, path, wd + 0.55 * w, DEAD, surf, lift=0.0025 * s)
        S.surface_strip(g, path, wd, spec, surf, lift=0.004 * s)


def ward_stone(g, state, s=1.0, floor_z=0.0):
    """Egg-shaped, waist-to-shoulder high, on a round foot, carved with ring channels lit from inside.
    intact: steady ward-light; cracked: a frosted fissure down one side (the light flickers in Unity);
    broken: split in two halves fallen apart, channels dead, violet frost on the breaks and the floor."""
    n = segs(g, 32)
    if state != "broken":
        ward_body(g, s, GLOW, n)
        _sign_on_egg(g, s, GLOW)
        if state == "cracked":
            surf = _egg_surf(s)
            rng = random.Random(8)
            path = []; wid = []
            for i in range(16):
                z = (1.63 - 1.28 * i / 15) * s
                path.append((math.radians(-28 + 7 * math.sin(i * 1.9) + rng.uniform(-3, 3)), z))
                wid.append((0.02 + 0.04 * math.sin(math.pi * i / 15)) * s)
            S.surface_strip(g, path, wid, FRACT, surf, lift=0.003)
            S.surface_strip(g, path, [w_ * 0.45 for w_ in wid], FROST, surf, lift=0.0045)
        return
    # broken: two halves, each a half lathe with its cut face, leaning outward
    prof, specs, jit = _ward_profile(s, DEAD, cut=1.6 * s)
    specs[-1] = FRACT
    rng = random.Random(int(s * 10) + 3)
    for side, ang, dx in ((-1, -14, -0.06 * s), (1, 18, 0.06 * s)):
        a0 = math.pi / 2 if side < 0 else -math.pi / 2
        xo = 0.55 * s * side                                 # rotate about the outer bottom edge
        M = T(dx + xo, 0, -0.1 * s) @ Ry(ang if side > 0 else ang) @ T(-xo, 0, 0)
        with g.xf(M):
            S.lathe(g, prof, specs, n // 2, a0, a0 + math.pi, jit=jit, warp=_chips(WARD_CHIPS, s))
            for cap_a in (a0, a0 + math.pi):
                S.lathe_cap(g, prof, cap_a, FRACT, outward=(-side, 0, 0))
            # frost crust on the lower part of the break
            pts = []
            m = 12
            for i in range(m + 1):
                z = (0.18 + 0.8 * i / m) * s
                pts.append((-side * 0.006, -(_r_of(prof, z) * (0.55 + 0.3 * rng.random())), z))
            for i in range(m, -1, -1):
                z = (0.18 + 0.8 * i / m) * s
                pts.append((-side * 0.006, _r_of(prof, z) * (0.45 + 0.35 * rng.random()), z))
            S.polyface(g, pts, FROST, (-side, 0, 0))
    for k in range(7):
        t = k * 2 * math.pi / 7 + 0.4
        S.frost_patch(g, (0.86 * s * math.cos(t), 0.86 * s * math.sin(t), floor_z), 0.22 * s, 30 + k)
    for k in range(5 if g.lod0 else 2):
        S.crystal(g, (rng.uniform(-0.12, 0.12) * s, rng.uniform(-0.3, 0.3) * s, floor_z), (0.45 + 0.4 * rng.random()) * s,
                  0.05 * s, 50 + k, lean=(rng.uniform(-0.25, 0.25), rng.uniform(-0.2, 0.2)))


@piece
def ward_stone_whole(g):
    ward_stone(g, "intact")


@piece
def ward_stone_cracked(g):
    ward_stone(g, "cracked")


@piece
def ward_stone_shattered(g):
    ward_stone(g, "broken")


def _dais(g, spec):
    n = segs(g, 64)
    prof, specs, jit = S.build_prof((0.0, 0.0), (1.7, 0.0), (1.7, 0.095), (1.675, 0.12), S.hgroove(1.58, 1.52, 0.12, 0.02, spec),
                                    S.hgroove(1.275, 1.225, 0.12, 0.02, spec), (0.0, 0.12))
    S.lathe(g, prof, specs, n, jit=jit, warp=_chips([(0.3, 0.11, 0.09, 0.04, 0.025), (2.2, 0.1, 0.06, 0.05, 0.02),
                                                     (3.6, 0.11, 0.12, 0.04, 0.022), (5.3, 0.09, 0.07, 0.05, 0.018)], 1.0, rmin=1.62))


@piece
def ward_stone_hero(g):
    """The M6 ward stone, mended: larger, intact, on a round dais with two lit rings."""
    _dais(g, GLOW)
    ward_stone(g, "intact", 1.5)


@piece
def ward_stone_hero_broken(g):
    """The M6 ward stone where the final fight happens: split and fallen apart on its dais, the dais rings dead, violet
    frost spreading across it."""
    _dais(g, DEAD)
    with g.xf(T(0, 0, 0.0)):
        ward_stone(g, "broken", 1.5, floor_z=0.12)


# ======================================================================================================== the breach

@piece
def breach_edge(g):
    """Where the blast broke through: rough mine rock meeting perfectly smooth Elder stone along a jagged break, cracks
    running a little way into the polished face, rubble of both spilling in."""
    rng = random.Random(77)
    # the Elder wall: x from the jagged break to 2, y -0.6..0.6, z 0..4.2
    jag = []
    m = 14
    for i in range(m + 1):
        z = 4.2 - 4.2 * i / m
        x = 0.45 + 0.22 * math.sin(i * 1.7) + rng.uniform(-0.12, 0.12)
        jag.append((max(0.08, x), z))
    jag[0] = (0.75, 4.2); jag[-1] = (0.25, 0.0)
    outline = [(2.0, 0.0), (2.0, 4.2)] + jag
    cracks = []
    for k, (zc, L, ang) in enumerate([(3.4, 0.8, -0.25), (2.1, 1.1, 0.15), (0.9, 0.6, -0.1), (2.75, 0.45, 0.4)]):
        xj = max(x for x, z in jag if abs(z - zc) < 0.31) + 0.05
        pts = [(xj, zc + 0.012), (xj + L * 0.5, zc + 0.5 * L * math.sin(ang) + 0.006),
               (xj + L, zc + L * math.sin(ang)), (xj + L * 0.5, zc + 0.5 * L * math.sin(ang) - 0.006), (xj, zc - 0.012)]
        cracks.append(dict(loop=pts, d=0.012, floor=FRACT))
    S.relief(g, S.plane_front(-0.6), outline, cracks)
    S.relief(g, S.plane_back(0.6), outline)
    g.quad((2, -0.6, 0), (2, 0.6, 0), (2, 0.6, 4.2), (2, -0.6, 4.2), STONE, facing=(1, 0, 0))
    g.quad((jag[0][0], -0.6, 4.2), (2, -0.6, 4.2), (2, 0.6, 4.2), (jag[0][0], 0.6, 4.2), STONE, facing=(0, 0, 1))
    # the break itself: uneven, bulging in and out through the wall's depth
    with S._Spec(g, FRACT) as slot:
        for i in range(m):
            (xa, za), (xb, zb) = jag[i], jag[i + 1]
            ma = rng.uniform(-0.1, 0.06); mb = rng.uniform(-0.1, 0.06) if i < m - 1 else 0.0
            A0, A1, A2 = Vector((xa, -0.6, za)), Vector((xa + ma, 0.0, za)), Vector((xa, 0.6, za))
            B0, B1, B2 = Vector((xb, -0.6, zb)), Vector((xb + mb, 0.0, zb)), Vector((xb, 0.6, zb))
            for P_, Q_ in (((A0, A1), (B0, B1)), ((A1, A2), (B1, B2))):
                g.face([g.W(P_[0]), g.W(P_[1]), g.W(Q_[1]), g.W(Q_[0])], slot, out=("dir", g.Wd((-1, 0, 0.2))))
    # the mine rock it broke out of, piled against and over the break
    sub = 4 if g.lod0 else 3
    S.rock_mass(g, (-0.32, 0.2, 2.45), (0.62, 0.72, 2.55), 100, subdiv=sub, floor=-0.03)
    for k, (x, y, z, r) in enumerate([(0.0, -0.25, 3.3, 0.42), (-0.1, -0.3, 1.2, 0.45), (-0.55, 0.45, 0.45, 0.5)]):
        S.rock_mass(g, (x, y, z), (r, r * 0.8, r * 1.2), 110 + k, subdiv=sub - 1, amp=0.12, floor=-0.03)
    # rubble spilling forward onto the Elder floor
    for k in range(9 if g.lod0 else 5):
        x = rng.uniform(-0.7, 1.4); y = rng.uniform(-1.45, -0.7); s = rng.uniform(0.08, 0.22)
        S.rock(g, (x, y, s * 0.5), (s, s * 0.8, s * 0.7), 200 + k, subdiv=1 if s < 0.15 else 2, floor=-0.03)
    for k in range(6 if g.lod0 else 3):
        x = rng.uniform(0.2, 1.6); y = rng.uniform(-1.3, -0.68); s = rng.uniform(0.07, 0.16)
        S.shard(g, (x, y, s * 0.5), (s, s * 0.8, s * 0.5), 300 + k, floor=-0.03)
