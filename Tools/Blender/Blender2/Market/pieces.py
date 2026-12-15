"""The four Market stalls, rebuilt in the new look with the old pieces' names, sizes and pivots.

Old layout: Tools/Blender/build_market_stalls.py (an open trestle counter under a sloping cloth awning on four posts,
a scalloped valance along the front, a low back shelf, goods on the counter). Same footprint: posts at x = +-1.36,
the customer side faces -y, the awning is high at the front and falls to the back, origin in the middle of the
footprint on the ground.

New construction: four squared, weathered posts standing on cross-feet (a market stall can't be dug into cobbles),
rails lapped over the post tops and lashed with rope, knee braces, a plank counter on two splayed trestles with a
stretcher, a low bench behind for stock. The awning is three sewn widths of canvas (each one atlas cell: a dyed and a
cream stripe) sagging between the rails and drooping past them, a scalloped valance, sewn-on patches.
"""
import math
from mathutils import Vector
from marketlib import Rz, Rx, Ry, T, band_m
import atlas

PIECES = {}


def piece(fn):
    PIECES[fn.__name__] = fn
    return fn


# ------------------------------------------------------------------------------------------------ dimensions
PX = 1.36            # post centres, x
PYF, PYB = -0.62, 0.58   # front and back post centres, y
POST = 0.10
FT, BT = 2.40, 2.06  # post tops (front, back); the rails sit on them
RAIL = 0.08
ZF = FT + RAIL / 2   # rail centre heights
ZB = BT + RAIL / 2
AW_X = 1.55          # awning half width
AW_F, AW_B = -0.80, 0.76   # awning front and back edges (y)
SAG = 0.09           # how far the canvas sags between the rails
COUNTER = 0.90
CX = 1.27            # counter half length
CYF, CYB = -0.58, 0.20
WIDTHS = 3           # canvas widths (atlas cells across)
TONGUES = 4          # valance tongues per width


def _flip_since(g, start):
    for k in range(start, len(g.faces)):
        pts, uvs, slot = g.faces[k]
        g.faces[k] = (list(reversed(pts)), list(reversed(uvs)), slot)


# ------------------------------------------------------------------------------------------------ the awning

def _rail_top(y):
    """Top of the rails under the canvas, falling from the front rail to the back rail."""
    return (ZF + RAIL / 2) + (y - PYF) / (PYB - PYF) * ((ZB + RAIL / 2) - (ZF + RAIL / 2))


def awning_point(g, x, y, wrinkle=0.0):
    slope = ((ZB - ZF) / (PYB - PYF))
    yf, yb = PYF - 0.07, PYB + 0.07      # the canvas starts to droop just past the rail ends
    if y < yf:
        z = _rail_top(yf) + slope * (y - yf) - 1.6 * (y - yf) ** 2
    elif y > yb:
        z = _rail_top(yb) + slope * (y - yb) - 1.8 * (y - yb) ** 2
    else:
        z = _rail_top(y)
    ax = abs(x)
    xe = PX + 0.09
    if ax > xe:
        z -= 1.6 * (ax - xe) ** 2 + 0.18 * (ax - xe)
    sx = math.sin(math.pi * min(1, max(0, (x + PX - 0.04) / (2 * PX - 0.08))))
    sy = math.sin(math.pi * min(1, max(0, (y - PYF - 0.04) / (PYB - PYF - 0.08))))
    z -= SAG * sx * sy
    # cloth that rests on a rail lies a touch above it; the thickness sits on top of this
    z += 0.017
    if wrinkle:
        z += wrinkle * math.sin(x * 9.0 + y * 3.0) * math.sin(y * 7.0 + 1.3) * sx
    return (x, y, z)


def awning(g, cell):
    u0, v0, u1, v1 = atlas.cell_uv(cell)
    VAL = atlas.VAL
    ns = 6 if g.lod0 else 1
    nt = 10 if g.lod0 else 2
    wr = 0.008 if g.lod0 else 0.0
    wdt = 2 * AW_X / WIDTHS
    # grid lines over every rail and where the droop starts, so no rail can poke up between two grid lines
    ys = [PYF - 0.10, PYF - 0.07, PYF, (PYF + PYB) / 2, PYB, PYB + 0.07, PYB + 0.10]
    xs = [-PX - 0.12, -PX - 0.09, -PX, PX, PX + 0.09, PX + 0.12]
    tl = [j / nt for j in range(nt + 1)]
    for y in ys:
        t = (y - AW_B) / (AW_F - AW_B)
        if all(abs(t - q) > 0.02 for q in tl):
            tl.append(t)
    for w in range(WIDTHS):
        xa = -AW_X + w * wdt
        sl = [i / ns for i in range(ns + 1)]
        for x in xs:
            sv = (x - xa) / wdt
            if 0.0 < sv < 1.0 and all(abs(sv - q) > 0.03 for q in sl):
                sl.append(sv)
        def P(s, t, xa=xa):
            return awning_point(g, xa + s * wdt, AW_B + (AW_F - AW_B) * t, wr)
        def UV(s, t):
            return (u0 + s * (u1 - u0), v0 + t * VAL * (v1 - v0))
        g.cloth(P, ns, nt, UV, thick=0.006, up=(0, 0, 1), S=sl, Tl=tl)
    # the valance: hangs from the front edge, cut into rounded tongues, swaying a little
    per = 4 if g.lod0 else 3
    for w in range(WIDTHS):
        xa = -AW_X + w * wdt
        def VP(s, t, xa=xa):
            x = xa + s * wdt
            f = (s * TONGUES) % 1.0
            drop = 0.17 + 0.10 * math.sqrt(max(0.0, math.sin(math.pi * f)))
            ex, ey, ez = awning_point(g, x, AW_F, wr)
            return (ex, ey - 0.012 * t + 0.01 * math.sin(x * 4.0) * t, ez - 0.004 - drop * t)
        def VUV(s, t):
            return (u0 + s * (u1 - u0), v0 + (VAL + (1 - VAL) * t) * (v1 - v0))
        g.cloth(VP, TONGUES * per, 2 if g.lod0 else 1, VUV, thick=0.005, up=(0, -1, 0))


def patches(g, spots):
    """Sewn-on patches lying on the canvas (top side only)."""
    if not g.lod0:
        return
    for (x, y, sx, sy, cell) in spots:
        c0, r0, c1, r1 = atlas.cell_uv(cell)
        def P(s, t):
            px, py, pz = awning_point(g, x + (s - 0.5) * sx, y + (t - 0.5) * sy, 0.008)
            return (px, py, pz + 0.011)
        g.cloth(P, 2, 2, lambda s, t: (c0 + s * (c1 - c0), r0 + t * (r1 - r0)), thick=0.0, back=False)


# ------------------------------------------------------------------------------------------------ the frame

def post(g, x, y, top, lean=(0.0, 0.0)):
    """A squared post split at 0.35 m (so the wear colours have a mud line), standing on a cross-foot."""
    lx, ly = lean
    uo = g.r(1.5) + 2
    g.beam((x, y, 0.0), (x + lx * 0.35 / top, y + ly * 0.35 / top, 0.35), POST, POST, up=(0, 1, 0), u_off=uo, ends=(True, False))
    g.beam((x + lx * 0.35 / top, y + ly * 0.35 / top, 0.35), (x + lx, y + ly, top), POST, POST, up=(0, 1, 0), u_off=uo + 0.35, ends=(False, True))
    # the foot: a sole along y with two short struts up to the post
    g.beam((x, y - 0.22, 0.04), (x, y + 0.22, 0.04), 0.09, 0.08, wood="weathered")
    if g.lod0:
        for s in (-1, 1):
            g.beam((x, y + s * 0.19, 0.07), (x, y + s * 0.04, 0.32), 0.05, 0.05)


def lashing(g, x, y, z, r=0.068, h=0.07):
    if not g.lod0:
        return
    with g.cell("rope"):
        g.cyl((x, y), r, z - h / 2, z + h / 2, 6, "x", caps=(False, False), a0=math.pi / 6)


def frame(g):
    lean = [(g.r(0.025), g.r(0.02)) for _ in range(4)]
    for (x, y, top), ln in zip(((-PX, PYF, FT), (PX, PYF, FT), (-PX, PYB, BT), (PX, PYB, BT)), lean):
        post(g, x, y, top, ln)
    # rails: front and back lie across the post tops; the side rails lap over them at the same height
    g.beam((-PX - 0.055, PYF, ZF), (PX + 0.055, PYF, ZF), RAIL, RAIL)
    g.beam((-PX - 0.05, PYB, ZB), (PX + 0.05, PYB, ZB), RAIL, RAIL)
    for x in (-PX, PX):
        g.beam((x, PYF - 0.035, ZF - 0.002), (x, PYB + 0.035, ZB - 0.002), RAIL * 0.85, RAIL * 0.9)
    # a light ridge pole along the middle keeps the canvas off the goods (lower than the side rails: the sag)
    ym = (PYF + PYB) / 2
    g.beam((-PX, ym, (ZF + ZB) / 2 - SAG * 0.75 - 0.03), (PX, ym, (ZF + ZB) / 2 - SAG * 0.75 - 0.03), 0.05, 0.05)
    # knee braces under the front and back rails
    for y, top in ((PYF, FT), (PYB, BT)):
        for s in (-1, 1):
            g.beam((s * PX, y, top - 0.42), (s * (PX - 0.38), y, top), 0.06, 0.06)
    # rope lashings where the rails cross the posts, and on the ridge pole ends
    for x, y, top in ((-PX, PYF, FT), (PX, PYF, FT), (-PX, PYB, BT), (PX, PYB, BT)):
        lashing(g, x, y, top - 0.06)


def counter(g):
    """Planks on two splayed trestles with a stretcher, a fascia board along the front."""
    top = COUNTER
    nb = 4
    bw = (CYB - CYF - 0.021) / nb
    for i in range(nb):
        y0 = CYF + i * (bw + 0.007)
        x0 = -CX + g.r(0.025); x1 = CX + g.r(0.025)
        dz = g.r(0.003)
        g.trim_block((x0, y0, top - 0.035 + dz), (x1, y0 + bw, top + dz), "beam_narrow_weathered")
    # trestles: a cross-beam under the planks and four splayed legs (split at 0.35 m for the mud line)
    for xt in (-0.90, 0.90):
        g.beam((xt, CYF + 0.04, top - 0.07), (xt, CYB - 0.04, top - 0.07), 0.08, 0.065)
        for ye in (CYF + 0.08, CYB - 0.08):
            for s in (-1, 1):
                a = Vector((xt + s * 0.04, ye, top - 0.10)); b = Vector((xt + s * 0.21, ye + (0.03 if ye > 0 else -0.03), 0.006))
                m = a.lerp(b, (top - 0.10 - 0.35) / (top - 0.10))
                uo = g.r(1) + 2
                g.beam(b, m, 0.055, 0.055, u_off=uo, ends=(True, False))
                g.beam(m, a, 0.055, 0.055, u_off=uo + 0.35, ends=(False, True))
        # a low cross-bar between each trestle's leg pairs, on both sides
        for s in (-1, 1):
            g.beam((xt + s * 0.155, CYF + 0.06, 0.26), (xt + s * 0.155, CYB - 0.06, 0.26), 0.045, 0.05)
    g.beam((-1.08, (CYF + CYB) / 2, 0.31), (1.08, (CYF + CYB) / 2, 0.31), 0.06, 0.055)     # the stretcher
    # fascia along the front under the plank ends
    g.trim_block((-CX + 0.02, CYF - 0.022, top - 0.14), (CX - 0.02, CYF, top - 0.035), "strip_weathered")


def bench(g, y0=0.66, y1=0.98, z=0.46, x=1.22):
    """Low stock bench behind the back posts: two planks on three little horses."""
    bw = (y1 - y0 - 0.01) / 2
    for i in range(2):
        g.trim_block((-x + g.r(0.02), y0 + i * (bw + 0.01), z - 0.03), (x + g.r(0.02), y0 + i * (bw + 0.01) + bw, z), "strip_weathered")
    xs = x - 0.27
    for xh in ((-xs, 0.0, xs) if g.lod0 else (-xs, xs)):
        g.beam((xh, y0 + 0.02, z - 0.06), (xh, y1 - 0.02, z - 0.06), 0.06, 0.05)
        for ye, s in ((y0 + 0.05, -1), (y1 - 0.05, 1)):
            g.beam((xh, ye, z - 0.08), (xh, ye + s * 0.06, 0.004), 0.045, 0.045)


# ------------------------------------------------------------------------------------------------ goods

def _planar_since(g, start, k=1.0):
    for i in range(start, len(g.faces)):
        pts, uvs, slot = g.faces[i]
        g.faces[i] = (pts, [(p.x * k, p.y * k) for p in pts], slot)


def lathe_in(g, cell, c, prof, segs, inside=None, planar=False):
    with g.cell(cell):
        st = len(g.faces)
        g.lathe(c, prof, segs, "x")
        if planar:
            _planar_since(g, st)
        if inside:
            st = len(g.faces)
            g.lathe(c, inside, segs, "x")
            _flip_since(g, st)


def fruit(g, cell, x, y, z, r, segs=6, squash=1.0):
    prof = [(0.0, 0.0)] + [(r * math.sin(math.pi * k / 4), r * squash * (1 - math.cos(math.pi * k / 4))) for k in (1, 2, 3)] + [(0.0, 2 * r * squash)]
    with g.xf(T(x, y, z) @ Rz(g.r(90))):
        lathe_in(g, cell, (0, 0), prof, segs)


def basket(g, x, y, z, r, h, heap, single, n_single=4):
    segs = 10 if g.lod0 else 7
    with g.xf(T(x, y, z)):
        lathe_in(g, "wicker", (0, 0), [(0.0, 0.0), (r * 0.78, 0.0), (r * 0.96, h * 0.7), (r, h), (r - 0.018, h + 0.012)], segs)
        lathe_in(g, heap, (0, 0), [(r - 0.012, h), (r * 0.72, h + 0.05), (r * 0.32, h + 0.075), (0.0, h + 0.08)], segs, planar=True)
        if g.lod0:
            for k in range(n_single):
                a = k * 2.3 + g.r(0.4); rr = r * (0.25 + 0.3 * (k % 2))
                fruit(g, single, rr * math.cos(a), rr * math.sin(a), h + 0.035 + 0.01 * (k % 2), 0.038, segs=6)


def cabbage(g, x, y, z, r):
    segs = 8 if g.lod0 else 6
    rs = [g.r(0.12) for _ in range(5)]
    prof = [(0.0, 0.0), (r * 0.7, 0.01), (r * (1.0 + rs[0] * 0.3), r * 0.55), (r * (0.92 + rs[1] * 0.2), r * 1.15),
            (r * 0.55, r * 1.55), (0.0, r * 1.65)]
    with g.xf(T(x, y, z) @ Rz(g.r(90)) @ Rx(g.r(8))):
        lathe_in(g, "cabbage", (0, 0), prof, segs, planar=True)


def sack(g, x, y, z, r, h, lean=6):
    segs = 9 if g.lod0 else 6
    prof = [(0.0, 0.0), (r * 0.85, 0.0), (r, h * 0.25), (r * 0.97, h * 0.6), (r * 0.6, h * 0.86), (r * 0.18, h * 0.93),
            (r * 0.22, h), (0.0, h + 0.01)]
    with g.xf(T(x, y, z + r * math.sin(math.radians(abs(lean)))) @ Rz(g.r(180)) @ Rx(lean)):
        lathe_in(g, "sacking", (0, 0), prof, segs)


def crate(g, x, y, z, sx, sy, sz, top_cell, rot=0.0, fill=0.03):
    with g.xf(T(x, y, z) @ Rz(rot)):
        t = 0.018
        for (a, b) in (((-sx / 2, -sy / 2, 0), (sx / 2, -sy / 2 + t, sz)), ((-sx / 2, sy / 2 - t, 0), (sx / 2, sy / 2, sz)),
                       ((-sx / 2, -sy / 2 + t, 0), (-sx / 2 + t, sy / 2 - t, sz)), ((sx / 2 - t, -sy / 2 + t, 0), (sx / 2, sy / 2 - t, sz))):
            g.trim_block(a, b, "boards_weathered")
        with g.cell(top_cell):
            g.quad((-sx / 2 + t, -sy / 2 + t, sz - fill), (sx / 2 - t, -sy / 2 + t, sz - fill),
                   (sx / 2 - t, sy / 2 - t, sz - fill), (-sx / 2 + t, sy / 2 - t, sz - fill), "x", facing=(0, 0, 1))


def jug(g, x, y, z, h, cell="clay", handle=True):
    segs = 10 if g.lod0 else 7
    r = h * 0.36
    prof = [(0.0, 0.0), (r * 0.7, 0.0), (r, h * 0.35), (r * 0.92, h * 0.6), (r * 0.42, h * 0.8), (r * 0.36, h * 0.95),
            (r * 0.44, h), (r * 0.3, h * 0.98), (0.0, h * 0.9)]
    with g.xf(T(x, y, z) @ Rz(g.r(180))):
        lathe_in(g, cell, (0, 0), prof, segs)
        if handle and g.lod0:
            with g.cell(cell):
                g.block((r * 0.85, -0.012, h * 0.45), (r * 1.15, 0.012, h * 0.82), "x")


def bowl(g, x, y, z, r, h, cell):
    segs = 12 if g.lod0 else 8
    with g.xf(T(x, y, z)):
        lathe_in(g, cell, (0, 0), [(0.0, 0.0), (r * 0.55, 0.0), (r * 0.9, h * 0.6), (r, h)], segs,
                 inside=[(r - 0.008, h), (r * 0.85, h * 0.6), (r * 0.5, 0.012), (0.0, 0.012)])


def jar(g, x, y, z, r, h, cell):
    segs = 10 if g.lod0 else 7
    prof = [(0.0, 0.0), (r * 0.7, 0.0), (r * 1.0, h * 0.45), (r * 0.9, h * 0.75), (r * 0.5, h * 0.9), (r * 0.52, h),
            (r * 0.42, h), (0.0, h * 0.94)]
    with g.xf(T(x, y, z) @ Rz(g.r(180))):
        lathe_in(g, cell, (0, 0), prof, segs)


def hung_cloth(g, x, y, ztop, w, drop, cell):
    c0, r0, c1, r1 = atlas.cell_uv(cell)
    def P(s, t):
        xx = x + (s - 0.5) * w
        return (xx, y + 0.012 * math.sin(s * 9 + x * 3) + 0.01 * t, ztop - drop * t * (1 + 0.025 * math.sin(s * 5 + x * 7)))
    g.cloth(P, 4 if g.lod0 else 2, 2 if g.lod0 else 1, lambda s, t: (c0 + s * (c1 - c0), r1 - t * (r1 - r0)), thick=0.004, up=(0, -1, 0))
    with g.cell(cell):                         # the cloth is folded over the rail
        g.block((x - w / 2, y - 0.045, ztop - 0.01), (x + w / 2, y + 0.045, ztop + 0.05), "x", skip="-z")


def pick(g, x, y, z, rot, length=0.85):
    with g.xf(T(x, y, z) @ Rz(rot)):
        g.beam((0, 0, 0.022), (length, 0, 0.022), 0.04, 0.04)
        # the head: two tapering arms of iron, the point dipping to the counter
        g.block((length - 0.03, -0.03, 0.0), (length + 0.03, 0.03, 0.05), "iron_worn")
        for s in (-1, 1):
            with g.xf(T(length, s * 0.03, 0.025) @ Rz(s * 90) @ Ry(8)):
                g.block((0.0, -0.016, -0.016), (0.24, 0.016, 0.016), "iron_worn")


def hammer(g, x, y, z, rot):
    with g.xf(T(x, y, z) @ Rz(rot)):
        g.beam((0, 0, 0.018), (0.36, 0, 0.018), 0.032, 0.032)
        g.block((0.34, -0.06, 0.0), (0.40, 0.06, 0.06), "iron_worn")


def pot(g, x, y, z, r, h):
    segs = 10 if g.lod0 else 7
    with g.xf(T(x, y, z)):
        g.lathe((0, 0), [(0.0, 0.0), (r * 0.75, 0.0), (r, h * 0.45), (r * 0.92, h * 0.9), (r * 0.98, h)], segs, "iron_worn")
        st = len(g.faces)
        g.lathe((0, 0), [(r * 0.93, h), (r * 0.86, h * 0.85), (0.0, h * 0.75)], segs, "iron_worn")
        _flip_since(g, st)


def lantern(g, x, y, z):
    with g.xf(T(x, y, z)):
        g.block((-0.08, -0.08, 0.0), (0.08, 0.08, 0.03), "iron_worn")
        with g.cell("horn"):
            g.block((-0.065, -0.065, 0.03), (0.065, 0.065, 0.19), "x", skip="-z+z")
        for sx in (-1, 1):
            for sy in (-1, 1):
                g.block((sx * 0.07 - 0.008, sy * 0.07 - 0.008, 0.03), (sx * 0.07 + 0.008, sy * 0.07 + 0.008, 0.19), "iron_worn")
        g.cyl((0, 0), 0.085, 0.19, 0.27, 4, "iron_worn", r1=0.02, a0=math.pi / 4)
        if g.lod0:
            g.block((-0.04, -0.005, 0.27), (0.04, 0.005, 0.33), "iron_worn", skip="-z")


# ------------------------------------------------------------------------------------------------ the four stalls

def stall_base(g, cell, spots, bench_x=1.22):
    frame(g)
    counter(g)
    bench(g, x=bench_x)
    awning(g, cell)
    patches(g, spots)


@piece
def stall_produce(g):
    stall_base(g, "awn_red", [(-0.85, -0.15, 0.34, 0.26, "patch_linen"), (0.62, 0.35, 0.26, 0.22, "patch_brown")], bench_x=0.85)
    z = COUNTER
    basket(g, -0.82, -0.22, z, 0.23, 0.17, "apples_heap", "apple")
    basket(g, -0.18, -0.30, z, 0.21, 0.15, "turnips_heap", "turnip")
    for dx, dy in ((0.0, 0.0), (0.26, 0.05), (0.12, 0.24), (0.42, -0.12), (0.30, 0.30) if g.lod0 else (0.42, -0.12)):
        cabbage(g, 0.50 + dx, -0.30 + dy, z, 0.105)
    basket(g, 0.98, 0.02, z, 0.16, 0.13, "apples_heap", "apple", n_single=3)
    # stock behind: a sack on the ground, a basket and a second sack on the bench
    sack(g, -1.12, 0.86, 0.0, 0.21, 0.60, lean=-7)
    sack(g, -0.45, 0.82, 0.46, 0.15, 0.38, lean=-5)
    basket(g, 0.52, 0.82, 0.46, 0.15, 0.15, "turnips_heap", "turnip", n_single=2)
    basket(g, 0.08, 0.82, 0.46, 0.14, 0.13, "apples_heap", "apple", n_single=2)


@piece
def stall_cloth(g):
    stall_base(g, "awn_blue", [(0.75, -0.25, 0.30, 0.24, "patch_linen"), (-0.40, 0.40, 0.24, 0.20, "patch_blue")])
    z = COUNTER
    cols = ("cloth_blue", "cloth_green", "cloth_cream", "cloth_red")
    for i, c in enumerate(cols):
        n = (5 if i % 2 == 0 else 4) if g.lod0 else 1
        zz = z
        for j in range(n):
            th = (0.045 + 0.012 * ((j * 7 + i) % 3)) if g.lod0 else 0.22
            cc = c if (j % 3 != 2) else ("cloth_ochre" if i == 1 else "cloth_cream" if c != "cloth_cream" else "cloth_blue")
            sx_ = 0.17 + g.r(0.012); sy_ = 0.14 + g.r(0.01)
            with g.xf(T(-1.0 + i * 0.40 + g.r(0.012), -0.27 + g.r(0.012), zz) @ Rz(g.r(4))):
                with g.cell(cc):
                    g.block((-sx_, -sy_, 0.0), (sx_, sy_, th), "x", skip="-z")
            zz += th
    # bolts lying on the counter
    for i, c in enumerate(("cloth_ochre", "cloth_blue")):
        with g.xf(T(0.72, -0.02 + i * 0.17, z + 0.075) @ Ry(90) @ Rz(g.r(4))):
            with g.cell(c):
                g.cyl((0, 0), 0.075, -0.38, 0.38, 8 if g.lod0 else 6, "x")
    # lengths hung over the back rail, so it reads as a draper's from a distance
    for i, c in enumerate(("cloth_red", "cloth_green", "cloth_ochre", "cloth_blue")):
        hung_cloth(g, -0.92 + i * 0.61, PYB, ZB - RAIL / 2 - 0.005, 0.46, 0.95 + g.r(0.1), c)
    # spare bolts standing on the bench behind
    for i, c in enumerate(("cloth_cream", "cloth_red", "cloth_green")):
        with g.cell(c):
            g.cyl((-0.85 + i * 0.22, 0.83), 0.07, 0.46, 1.08 - 0.08 * i, 8 if g.lod0 else 6, "x")


@piece
def stall_tools(g):
    stall_base(g, "awn_plain", [(-0.70, 0.05, 0.36, 0.30, "patch_brown"), (0.55, -0.35, 0.28, 0.24, "patch_linen"),
                                (0.95, 0.45, 0.22, 0.20, "patch_brown")])
    z = COUNTER
    for i in range(2):
        pick(g, -1.12, -0.42 + i * 0.22, z, g.r(4), 0.82)
    for i in range(3):
        hammer(g, 0.02 + i * 0.15, -0.46, z, 90 + g.r(6))
    lantern(g, 0.95, -0.36, z)
    crate(g, 0.72, 0.02, z, 0.38, 0.28, 0.16, "nails", rot=g.r(5))
    crate(g, -0.10, 0.04, z, 0.30, 0.24, 0.12, "nails", rot=8 + g.r(4))
    # iron pots on the bench, tools hung from the back rail
    for i, x in enumerate((-0.92, -0.45, 0.10, 0.70)):
        pot(g, x, 0.82, 0.46, 0.15 - i * 0.015, 0.18 - i * 0.01)
    for i in range(4):
        x = -0.95 + i * 0.62
        hz = ZB - RAIL / 2
        with g.xf(T(x, PYB - 0.06, hz - 0.03)):
            if g.lod0:
                g.block((-0.006, -0.006, -0.08), (0.006, 0.006, 0.0), "iron_worn")            # the hook
            g.beam((0, 0, -0.08), (0, 0, -0.74), 0.035, 0.035)
            g.block((-0.11 if i % 2 else -0.06, -0.02, -0.80), (0.11 if i % 2 else 0.06, 0.02, -0.72), "iron_worn")


@piece
def stall_pottery(g):
    stall_base(g, "awn_green", [(-0.55, -0.32, 0.30, 0.24, "patch_linen"), (0.85, 0.30, 0.26, 0.22, "patch_brown")])
    z = COUNTER
    for i, x in enumerate((-1.02, -0.76, -0.50)):
        jug(g, x, -0.30 + 0.05 * (i % 2), z, 0.34 - i * 0.05, "clay" if i != 1 else "clay_dark")
    for j in range(3):
        bowl(g, 0.05, -0.22, z + j * 0.045, 0.16 + j * 0.008, 0.075, "glaze" if j % 2 else "clay")
    for j in range(2):
        bowl(g, 0.42, 0.02, z + j * 0.045, 0.14, 0.07, "clay")
    bowl(g, 0.40, -0.36, z, 0.12, 0.06, "glaze")
    crate(g, 0.92, -0.14, z, 0.42, 0.34, 0.22, "straw", rot=g.r(4))
    for dx in (-0.09, 0.09):
        jug(g, 0.92 + dx, -0.14, z + 0.10, 0.19, "clay_dark", handle=False)
    # big storage jars on the ground behind
    for i, x in enumerate((-0.52, 0.00, 0.52)):
        jar(g, x, 0.82, 0.0 if i != 1 else 0.46, 0.15 if i != 1 else 0.12, 0.38 if i != 1 else 0.30, "clay_dark" if i % 2 == 0 else "clay")
    jar(g, -0.95 + 0.27, 0.82, 0.46, 0.10, 0.24, "clay")
