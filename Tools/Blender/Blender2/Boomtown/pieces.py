"""The eight Boomtown pieces (the Diggings), rebuilt on the old layouts in Tools/Blender/build_kit.py.

Look (art direction): raw pale new timber, cream canvas, tar paper, churned mud at the feet, soot; harsher and more
makeshift than Old Dell. Signboards are blank. Each piece keeps the old name, bounding box (within ~5 %) and pivot
(middle of the footprint on the ground). Blender axes: x along the piece, -y is the front, z up.
"""
import math
from boomlib import Rz, Rx, Ry, T, Vector, band_m, ATLAS, GLOW
import detail

PIECES = {}
TAN10 = math.tan(math.radians(10))


def piece(fn):
    PIECES[fn.__name__] = fn
    return fn


# ====================================================================================================== wall helpers

def _clip_below(poly, top):
    """Clips a polygon [(x, z), ...] to z <= top(x) (top is linear in x)."""
    out = []
    n = len(poly)
    for i in range(n):
        a = poly[i]; b = poly[(i + 1) % n]
        ia = a[1] <= top(a[0]) + 1e-9; ib = b[1] <= top(b[0]) + 1e-9
        if ia:
            out.append(a)
        if ia != ib:
            # solve z(t) = top(x(t)) along a -> b
            fa = a[1] - top(a[0]); fb = b[1] - top(b[0])
            t = fa / (fa - fb)
            out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    return out


def _pieces(x0, x1, zb, openings):
    """Wall rectangles (a, b, z0, z1 or None = up to the top) around the openings."""
    xs = sorted({x0, x1} | {o[0] for o in openings} | {o[1] for o in openings})
    out = []
    for a, b in zip(xs[:-1], xs[1:]):
        if b - a < 1e-4:
            continue
        m = (a + b) / 2
        hit = [o for o in openings if o[0] < m < o[1]]
        if hit:
            o = hit[0]
            if o[2] > zb + 0.01:
                out.append((a, b, zb, o[2]))
            out.append((a, b, o[3], None))
        else:
            out.append((a, b, zb, None))
    return out


def _batten(g, x, z0, z1, w=0.05, t=0.024):
    """A batten over a board joint: front and two sides only (its back is against the boards, its ends hidden)."""
    v0, v1 = band_m("trim_timber", "strip_raw")
    uo = g.r(1.0) + 1.5
    a, b = x - w / 2, x + w / 2
    g.quad((a, -t, z0), (b, -t, z0), (b, -t, z1), (a, -t, z1), "trim_timber", facing=(0, -1, 0),
           uvs=[(uo, v0), (uo, v1), (uo + z1 - z0, v1), (uo + z1 - z0, v0)])
    vm = v0 + (v1 - v0) * t / w
    for xx, f in ((a, -1), (b, 1)):
        g.quad((xx, 0, z0), (xx, -t, z0), (xx, -t, z1), (xx, 0, z1), "trim_timber", facing=(f, 0, 0),
               uvs=[(uo, v0), (uo, vm), (uo + z1 - z0, vm), (uo + z1 - z0, v0)])


def board_wall(g, x0, x1, zb, t0, t1, openings=(), kind="vertical", band="boards_raw", battens=True):
    """A board wall in the local frame: along x from x0 to x1, outer face on y = 0 looking -y, from zb up to a top
    line running from t0 (at x0) to t1 (at x1). openings: (u0, u1, z0, z1).
    kind 'vertical': board-and-batten (boards run up; battens over the joints); 'lap': lapped boards running along,
    each course standing 1.5 cm proud at its bottom edge (shadow lines)."""
    top = lambda x: t0 + (t1 - t0) * (x - x0) / (x1 - x0)
    v0, v1 = band_m("trim_timber", band); bh = v1 - v0
    for a, b, za, zt in _pieces(x0, x1, zb, openings):
        if kind == "vertical":
            n = max(1, round((b - a) / bh))
            for i in range(n):
                xa = a + (b - a) * i / n; xb = a + (b - a) * (i + 1) / n
                zz = zt if zt is not None else max(top(xa), top(xb)) + 1
                poly = [(xa, za), (xb, za), (xb, zz), (xa, zz)]
                if zt is None:
                    poly = _clip_below(poly, top)
                if len(poly) < 3:
                    continue
                uo = g.r(1.2) + 2
                pts = [(x, 0.0, z) for x, z in poly]
                uvs = [(uo + z, v1 - (x - xa) / (xb - xa) * (v1 - v0)) for x, z in poly]
                g.poly(pts, "trim_timber", facing=(0, -1, 0), uvs=uvs)
            if battens and g.lod0:
                step = bh / 3
                k = int(math.floor((b - a) / step + 1e-6))
                for i in range(1, k + (1 if zt is not None else 0)):
                    x = a + i * step
                    if x >= b - 0.02:
                        continue
                    zz = zt if zt is not None else top(x)
                    if zz - za > 0.1:
                        _batten(g, x, za + 0.02, zz - 0.01)
        else:
            sub = bh / 3                                        # one board of the band per course
            zz_top = zt if zt is not None else max(top(a), top(b))
            z = za
            k = 0
            while z < zz_top - 1e-4:
                z1 = min(z + sub, zz_top)
                poly = [(a, z), (b, z), (b, z1), (a, z1)]
                if zt is None:
                    poly = _clip_below(poly, top)
                if len(poly) >= 3:
                    bb = k % 3
                    bv0 = v0 + bb * sub; uo = g.r(1.5) + 2
                    pts = [(x, -0.016 * (1 - (zz - z) / sub), zz) for x, zz in poly]
                    uvs = [(uo + x, bv0 + (zz - z) / sub * sub) for x, zz in poly]
                    g.poly(pts, "trim_timber", facing=(0, -1, 0.15), uvs=uvs)
                z = z1; k += 1


def window_box(g, u0, u1, z0, z1, lit, depth=0.06, shutter=True):
    """A small shack window in the local wall frame (outer face y = 0): raw frame, four panes (lit or dark),
    a sill, the reveal, and one board shutter hung open to the left."""
    w = u1 - u0
    cell = "glass_lit" if lit else "glass_dark"
    slot = GLOW if lit else ATLAS
    g.atlas_quad((u0, depth, z0), (u1, depth, z0), (u1, depth, z1), (u0, depth, z1), cell, slot=slot, facing=(0, -1, 0))
    v0, v1 = band_m("trim_timber", "strip_raw")
    for (a, b, c, d) in (((u0, 0, z0), (u0, depth, z0), (u0, depth, z1), (u0, 0, z1)),
                         ((u1, depth, z0), (u1, 0, z0), (u1, 0, z1), (u1, depth, z1)),
                         ((u0, 0, z1), (u0, depth, z1), (u1, depth, z1), (u1, 0, z1))):
        g.quad(a, b, c, d, "trim_timber", uvs=[(0, v0), (0, v1), (1, v1), (1, v0)])
    fw = 0.06
    g.beam((u0 - fw / 2, -0.015, z0 - fw), (u0 - fw / 2, -0.015, z1 + fw), fw, 0.03, up=(0, -1, 0))
    g.beam((u1 + fw / 2, -0.015, z0 - fw), (u1 + fw / 2, -0.015, z1 + fw), fw, 0.03, up=(0, -1, 0))
    g.beam((u0 - fw - 0.03, -0.02, z1 + fw / 2), (u1 + fw + 0.03, -0.02, z1 + fw / 2), 0.04, fw, up=(0, 0, 1))
    g.beam((u0 - fw - 0.05, -0.04, z0 - 0.02), (u1 + fw + 0.05, -0.04, z0 - 0.02), 0.09, 0.035, up=(0, 0, 1))   # sill
    if shutter and g.lod0:
        with g.xf(T(u0 - fw, -0.03, 0)):
            g.boards((-w, -0.0, z0), (0, -0.0, z0), (0, -0.0, z1), (-w, -0.0, z1), band="boards_raw", vertical=True,
                     facing=(0, -1, 0))
            g.boards((0, 0.02, z0), (-w, 0.02, z0), (-w, 0.02, z1), (0, 0.02, z1), band="boards_raw", vertical=True,
                     facing=(0, 1, 0))
            for zz in (z0 + 0.08, z1 - 0.08):
                g.beam((-w + 0.03, -0.012, zz), (-0.03, -0.012, zz), 0.035, 0.07, up=(0, 0, 1))
                g.rod((-0.12, -0.006, zz), (0.10, -0.006, zz), 0.01, 0.03, "iron_worn")
    g.grime_box((u0 - 0.05, -0.05, z0 - 0.05), (u1 + 0.05, 0.05, z1 + 0.1), fall=0.3, k=0.5)


def door_box(g, u0, u1, z1, depth=0.05):
    """A ledged-and-braced board door, shut, in the local wall frame; jambs, head, strap hinges, a wooden pull."""
    g.boards((u0, depth, 0.02), (u1, depth, 0.02), (u1, depth, z1), (u0, depth, z1), band="boards_raw", vertical=True,
             facing=(0, -1, 0))
    v0, v1 = band_m("trim_timber", "strip_raw")
    for (a, b, c, d) in (((u0, 0, 0), (u0, depth, 0), (u0, depth, z1), (u0, 0, z1)),
                         ((u1, depth, 0), (u1, 0, 0), (u1, 0, z1), (u1, depth, z1)),
                         ((u0, 0, z1), (u0, depth, z1), (u1, depth, z1), (u1, 0, z1))):
        g.quad(a, b, c, d, "trim_timber", uvs=[(0, v0), (0, v1), (1, v1), (1, v0)])
    m = 0.07
    for zz in (0.25, z1 - 0.25):
        g.beam((u0 + m, depth - 0.02, zz), (u1 - m, depth - 0.02, zz), 0.03, 0.14, up=(0, 0, 1))
    if g.lod0:
        g.beam((u0 + m + 0.05, depth - 0.02, 0.3), (u1 - m - 0.05, depth - 0.02, z1 - 0.3), 0.03, 0.12, up=(0, -1, 0))
        for zz in (0.25, z1 - 0.25):
            g.rod((u0 + 0.02, depth - 0.04, zz), (u0 + 0.45, depth - 0.04, zz), 0.012, 0.045, "iron_worn")
        g.beam((u1 - 0.18, depth - 0.05, 1.0), (u1 - 0.18, depth - 0.05, 1.12), 0.04, 0.04, up=(0, -1, 0))
    fw = 0.07
    g.beam((u0 - fw / 2, -0.015, 0.0), (u0 - fw / 2, -0.015, z1 + fw), fw, 0.03, up=(0, -1, 0))
    g.beam((u1 + fw / 2, -0.015, 0.0), (u1 + fw / 2, -0.015, z1 + fw), fw, 0.03, up=(0, -1, 0))
    g.beam((u0 - fw - 0.04, -0.02, z1 + fw / 2), (u1 + fw + 0.04, -0.02, z1 + fw / 2), 0.04, fw, up=(0, 0, 1))
    g.grime_box((u0, -0.05, 0.0), (u1, 0.05, 1.3), fall=0.25, k=0.55)


# ====================================================================================================== small pieces

@piece
def hitching_rail(g):
    """Three posts sunk in the mud and a pegged rail (2.9 x 1.12 m); the rail polished on top where reins rub."""
    g.mud_h = 0.55; g.mud_k = 1.0
    for x in (-1.3, 0.0, 1.3):
        lean = g.r(0.015)
        g.beam((x, 0, 0), (x + lean, 0, 1.08), 0.14, 0.14, up=(0, 1, 0))
        if g.lod0:   # a peg through the rail into each post
            g.beam((x, -0.066, 1.06), (x, 0.066, 1.06), 0.025, 0.025, up=(0, 0, 1))
    g.beam((-1.45, 0, 1.06), (1.45, 0, 1.06), 0.12, 0.11, up=(0, 0, 1))
    if g.lod0:   # an iron strap where the rail was split and mended
        g.rod((-0.62, -0.061, 1.0), (-0.62, -0.061, 1.12), 0.05, 0.004, "iron_worn", up=(0, -1, 0))
        g.rod((-0.62, -0.061, 1.12), (-0.62, 0.061, 1.12), 0.05, 0.004, "iron_worn", up=(0, 0, 1))
        g.rod((-0.62, 0.061, 1.12), (-0.62, 0.061, 1.0), 0.05, 0.004, "iron_worn", up=(0, 1, 0))
    g.zcuts = [0.08, 0.2, 0.4, 0.65]


@piece
def signboard(g):
    """A blank board on two posts (2.2 x 2.2 m): three planks lime-washed (no lettering; Unity adds any text),
    a drip cap on top, cleats behind, the posts' tops cut on a slope."""
    g.mud_h = 0.5
    for x in (-0.9, 0.9):
        g.beam((x, 0, 0), (x, 0, 2.14), 0.12, 0.12, up=(0, 1, 0))
        # sloped top: a wedge of the post's raw end grain
        g.poly([(x - 0.06, -0.06, 2.14), (x + 0.06, -0.06, 2.14), (x + 0.06, -0.06, 2.2), (x - 0.06, -0.06, 2.2)],
               "trim_timber", facing=(0, -1, 0), uvs=[(0.3, 0.04), (0.42, 0.04), (0.42, 0.11), (0.3, 0.11)])
        g.poly([(x - 0.06, -0.06, 2.2), (x + 0.06, -0.06, 2.2), (x + 0.06, 0.06, 2.14), (x - 0.06, 0.06, 2.14)],
               "trim_timber", facing=(0, -1, 1), uvs=[(0.3, 0.04), (0.42, 0.04), (0.42, 0.11), (0.3, 0.11)])
        for s in (-1, 1):
            g.poly([(x + s * 0.06, -0.06, 2.14), (x + s * 0.06, 0.06, 2.14), (x + s * 0.06, -0.06, 2.2)], "trim_timber",
                   facing=(s, 0, 0), uvs=[(0.3, 0.04), (0.42, 0.04), (0.3, 0.11)])
    g.atlas_slab((-1.1, -0.095, 1.3), (1.1, -0.065, 2.0), "sign_blank", edge_band="strip_raw", back_cell="boards_dark")
    g.beam((-1.13, -0.07, 2.025), (1.13, -0.07, 2.025), 0.07, 0.05, up=(0, 0, 1))                 # drip cap
    g.beam((-1.13, -0.08, 1.98), (1.13, -0.08, 1.98), 0.05, 0.02, up=(0, -1, 0)) if g.lod0 else None
    if g.lod0:
        for x in (-0.55, 0.0, 0.55):                                                                 # cleats behind
            g.beam((x, -0.05, 1.33), (x, -0.05, 1.97), 0.07, 0.03, up=(0, 1, 0))
    g.zcuts = [0.08, 0.2, 0.4, 0.7, 1.3, 1.65, 2.0]
    g.grime_box((-1.1, -0.1, 1.3), (1.1, -0.06, 1.38), fall=0.15, k=0.25)


@piece
def lean_to(g):
    """A tarpaulin lean-to: two front posts and a plate, a low back rail, three pole rafters, a tarred canvas sheet
    sagging between them and lashed at the corners, firewood stacked on sleepers, a chopping block."""
    g.mud_h = 0.45
    yf, yb = -0.95, 0.85
    zf, zb_ = 2.12, 1.0
    k = (zf - zb_) / (yb - yf)
    for x in (-1.4, 1.4):
        g.beam((x, yf, 0), (x, yf, zf - 0.07), 0.12, 0.12, up=(0, 1, 0))
        g.beam((x, yb, 0), (x, yb, zb_ - 0.06), 0.1, 0.1, up=(0, 1, 0))
    g.beam((-1.55, yf, zf - 0.07), (1.55, yf, zf - 0.07), 0.12, 0.13, up=(0, 0, 1))
    g.beam((-1.5, yb, zb_ - 0.05), (1.5, yb, zb_ - 0.05), 0.1, 0.1, up=(0, 0, 1))
    zr = lambda y: zf - k * (y - yf)
    for x in (-1.35, 0.0, 1.35):
        g.beam((x, yf - 0.1, zr(yf - 0.1) - 0.045), (x, yb + 0.1, zr(yb + 0.1) - 0.045), 0.08, 0.08,
               up=(0, k, 1), ends=True)
    # The sheet: sags between the rafters, droops past the outer ones, its back edge hanging a little.
    raft = [-1.35, 0.0, 1.35]
    def sag_x(x):
        if x < raft[0]:
            return 0.06 * ((raft[0] - x) / 0.25) ** 1.5
        if x > raft[-1]:
            return 0.06 * ((x - raft[-1]) / 0.25) ** 1.5
        for a, b in zip(raft[:-1], raft[1:]):
            if a + 0.05 <= x <= b - 0.05:     # the sheet lies flat on each pole, sags between
                return 0.05 * math.sin(math.pi * (x - a - 0.05) / (b - a - 0.1))
        return 0.0
    def P(s, t):
        x = -1.6 + 3.2 * s
        y = 1.08 - 2.16 * t
        z = zr(y) + 0.012 - sag_x(x) * math.sin(math.pi * min(1, max(0, (y - yf) / (yb - yf))))
        if y > yb:      # past the back rail the sheet falls away more steeply
            z -= (y - yb) * 0.9
        return (x, y, z)
    nu = 16 if g.lod0 else 8
    g.cloth(P, nu, 8 if g.lod0 else 4, "canvas_tarred", inside=(0, 0, 0.5))
    if g.lod0:   # lashings at the front corners and the middle
        for x in (-1.4, 1.4):
            g.rope([(x - 0.15, yf - 0.1, zf + 0.06), (x, yf - 0.07, zf - 0.02), (x + 0.02, yf - 0.07, zf - 0.25)], r=0.012)
        g.rope([(0.0, yf - 0.12, zf + 0.04), (0.0, yf - 0.08, zf - 0.12), (0.04, yf - 0.07, zf - 0.2)], r=0.012)
    # Firewood on two sleepers (logs along y), and a chopping block.
    for y in (0.25, 0.95):
        g.beam((0.25, y, 0.04), (1.35, y, 0.04), 0.08, 0.08, up=(0, 0, 1))
    for row in range(3):
        for i in range(5 - row):
            x = 0.38 + i * 0.21 + row * 0.105 + g.r(0.01)
            g.log((x, 0.6 + g.r(0.04), 0.18 + row * 0.18), "y", 0.95 + g.r(0.04), 0.095 + g.r(0.01), sides=7 if g.lod0 else 5,
                  twist=g.r(1.0))
    g.log((-0.65, -0.1, 0.22), "z", 0.44, 0.23, sides=9 if g.lod0 else 6)
    if g.lod0:
        g.log((-0.25, 0.05, 0.06), "x", 0.4, 0.06, sides=6, twist=0.4)   # a split stick left on the ground
    g.grime_box((-1.6, -1.1, 1.6), (1.6, 1.1, 2.3), fall=0.4, k=0.25)
    g.under = 0.45
    g.zcuts = [0.08, 0.25, 0.5, 0.9, 1.5]


# ====================================================================================================== shacks

def shack(g, L, D, roof_w, roof_d, top_front, roof="tar_paper", siding="vertical", door_u=0.8, win_u=-1.0, pipe=False):
    """A one-room shack: board walls on a sill, corner boards, a shed roof falling to the back (the old 8 degree
    pitch), a shut ledged door and a lit four-pane window on the front (-y), and either tar paper on boards with lath
    strips over the laps, or a tarpaulin lashed over pole rafters."""
    g.mud_h = 0.6
    hx, hy = L / 2, D / 2
    pitch = math.tan(math.radians(8))
    ry = roof_d / 2
    z_top = lambda y: top_front - (y + ry) * pitch            # top of the roof surface
    thick = 0.17                                               # covering + boards + rafters
    wall_top = lambda y: z_top(y) - thick
    tf, tb = wall_top(-hy), wall_top(hy)
    # sill on the ground
    for y in (-hy + 0.08, hy - 0.08):
        g.beam((-hx, y, 0.07), (hx, y, 0.07), 0.15, 0.14, up=(0, 0, 1))
    for x in (-hx + 0.08, hx - 0.08):
        g.beam((x, -hy, 0.07), (x, hy, 0.07), 0.15, 0.14, up=(0, 0, 1))
    # walls (outer faces on the footprint)
    dw, dh = 0.9, 2.0
    ww, wz0, wh = 0.55, 1.05, 0.5
    door = (door_u - dw / 2, door_u + dw / 2, 0.0, dh)
    win = (win_u - ww / 2, win_u + ww / 2, wz0, wz0 + wh)
    with g.xf(T(0, -hy, 0)):                                          # front
        board_wall(g, -hx, hx, 0.0, tf, tf, openings=[door, win], kind=siding)
        door_box(g, *door[:2], dh)
        window_box(g, *win, lit=True)
        g.grime_box((-hx, -0.1, tf - 0.25), (hx, 0.1, tf), fall=0.3, k=0.45)
    with g.xf(T(0, hy, 0) @ Rz(180)):                                 # back
        board_wall(g, -hx, hx, 0.0, tb, tb, kind=siding)
        g.grime_box((-hx, -0.1, tb - 0.3), (hx, 0.1, tb), fall=0.25, k=0.35)
    with g.xf(T(hx, 0, 0) @ Rz(90)):                                  # right (+x): local x runs -y..+y world
        board_wall(g, -hy, hy, 0.0, tf, tb, kind=siding)
    with g.xf(T(-hx, 0, 0) @ Rz(-90)):                                # left (-x): local x runs +y..-y world
        board_wall(g, -hy, hy, 0.0, tb, tf, kind=siding)
    # corner boards
    for sx in (-1, 1):
        for sy in (-1, 1):
            zt = tf if sy < 0 else tb
            g.beam((sx * (hx + 0.012), sy * (hy - 0.05), 0.0), (sx * (hx + 0.012), sy * (hy - 0.05), zt), 0.1, 0.025,
                   up=(sx, 0, 0))
            g.beam((sx * (hx - 0.05), sy * (hy + 0.012), 0.0), (sx * (hx - 0.05), sy * (hy + 0.012), zt), 0.1, 0.025,
                   up=(0, sy, 0))
    # wall plates under the eaves (seen in the overhang)
    for y, zt in ((-hy + 0.07, tf), (hy - 0.07, tb)):
        g.beam((-hx, y, zt - 0.06), (hx, y, zt - 0.06), 0.14, 0.12, up=(0, 0, 1))
    # roof
    rx = roof_w / 2
    xs = [-rx + 0.08 + i * (roof_w - 0.16) / 6 for i in range(7)]
    for x in xs:
        g.beam((x, -ry + 0.03, z_top(-ry + 0.03) - 0.11), (x, ry - 0.03, z_top(ry - 0.03) - 0.11), 0.07, 0.12,
               up=(0, pitch, 1))
    if roof == "tar_paper":
        # boards on the rafters (seen from below at the overhang), fascia, tar paper on top with lath strips
        zb = lambda y: z_top(y) - 0.045
        g.boards((-rx, -ry, zb(-ry)), (rx, -ry, zb(-ry)), (rx, ry, zb(ry)), (-rx, ry, zb(ry)), band="boards_raw",
                 vertical=False, facing=(0, 0, -1))
        for y in (-ry, ry):
            s = -1 if y < 0 else 1
            g.trim_block((-rx, y - 0.012 if s > 0 else y - 0.012, z_top(y) - 0.2), (rx, y + 0.012, z_top(y) - 0.005),
                         "strip_raw")
        for x in (-rx, rx):
            g.poly([(x, -ry, z_top(-ry) - 0.2), (x, ry, z_top(ry) - 0.2), (x, ry, z_top(ry) - 0.005), (x, -ry, z_top(-ry) - 0.005)],
                   "trim_timber", facing=(1 if x > 0 else -1, 0, 0),
                   uvs=[(0, band_m("trim_timber", "strip_raw")[0]), (roof_d, band_m("trim_timber", "strip_raw")[0]),
                        (roof_d, band_m("trim_timber", "strip_raw")[1]), (0, band_m("trim_timber", "strip_raw")[1])])
        sl = roof_d / math.cos(math.radians(8))
        # tar paper: U along x, V up the slope from the low (back) eave
        a, b = (-rx - 0.02, ry + 0.02, z_top(ry + 0.02)), (rx + 0.02, ry + 0.02, z_top(ry + 0.02))
        c, d = (rx + 0.02, -ry - 0.02, z_top(-ry - 0.02)), (-rx - 0.02, -ry - 0.02, z_top(-ry - 0.02))
        uo = g.r(1.0) + 1.0
        g.quad(a, b, c, d, "tar_paper", facing=(0, 0, 1), uvs=[(uo, 0), (uo + roof_w, 0), (uo + roof_w, sl), (uo, sl)])
        for (p, q, fc) in ((a, b, (0, 1, 0)), (c, d, (0, -1, 0))):          # paper turned down over the fascia
            g.quad((p[0], p[1], p[2] - 0.06), (q[0], q[1], q[2] - 0.06), q, p, "tar_paper", facing=fc,
                   uvs=[(uo, 0), (uo + roof_w, 0), (uo + roof_w, 0.06), (uo, 0.06)])
        for x in (-rx - 0.02, rx + 0.02):
            s = 1 if x > 0 else -1
            g.quad((x, ry + 0.02, z_top(ry + 0.02) - 0.06), (x, -ry - 0.02, z_top(-ry - 0.02) - 0.06),
                   (x, -ry - 0.02, z_top(-ry - 0.02)), (x, ry + 0.02, z_top(ry + 0.02)), "tar_paper", facing=(s, 0, 0))
        if g.lod0:   # makeshift patches of newer paper, a little proud of the roof
            for (px, py, pw, pd) in ((-1.3, 0.4, 0.9, 0.7), (0.9, -0.9, 0.6, 0.5)):
                zz = lambda y: z_top(y) + 0.006
                uo2 = g.r(1.0) + 2.0
                g.quad((px, py + pd / 2, zz(py + pd / 2)), (px + pw, py + pd / 2, zz(py + pd / 2)),
                       (px + pw, py - pd / 2, zz(py - pd / 2)), (px, py - pd / 2, zz(py - pd / 2)), "tar_paper", facing=(0, 0, 1),
                       uvs=[(uo2, 1.1), (uo2 + pw, 1.1), (uo2 + pw, 1.1 + pd), (uo2, 1.1 + pd)])
        if g.lod0:   # lath strips nailed along the laps (every 0.8 m up the slope)
            n = int(sl / 0.8)
            for i in range(1, n + 1):
                y = ry - i * 0.8 * math.cos(math.radians(8)) + 0.02
                if y < -ry + 0.1:
                    continue
                g.rod((-rx, y, z_top(y) + 0.008), (rx, y, z_top(y) + 0.008), 0.045, 0.016, "tar_paper", up=(0, pitch, 1))
    else:
        # a tarpaulin over the pole rafters: sags between them, hangs over the front and back as a short valance
        def sag(x):
            for p, q in zip(xs[:-1], xs[1:]):
                if p <= x <= q:
                    return 0.02 * math.sin(math.pi * (x - p) / (q - p))
            return 0.05 * min(1.0, (abs(x) - (rx - 0.08)) / 0.1) if abs(x) > rx - 0.08 else 0.0
        def P(s, t):
            x = -rx - 0.02 + (roof_w + 0.04) * s
            y = ry + 0.02 - (roof_d + 0.04) * t
            return (x, y, z_top(y) - 0.02 - sag(x) * math.sin(math.pi * t) ** 0.5)
        g.cloth(P, 18 if g.lod0 else 9, 6 if g.lod0 else 3, "canvas_tarred", inside=(0, 0, 1.0), double=False)
        for ye, s in ((ry + 0.02, 1), (-ry - 0.02, -1)):              # valance hanging over the eaves
            def V(si, ti, ye=ye, s=s):
                x = -rx - 0.02 + (roof_w + 0.04) * si
                z0 = z_top(ye) - 0.03
                return (x, ye + s * 0.03 * ti, z0 - 0.2 * ti - 0.03 * math.sin(math.pi * si * 6) ** 2 * ti)
            g.cloth(V, 18 if g.lod0 else 9, 1, "canvas_tarred", inside=(0, 0, 1.0), double=True)
        if g.lod0:   # two ropes over the roof, pegged to the walls
            for x in (-0.7, 0.75):
                pts = [(x, -hy - 0.02, tf - 0.55), (x, -ry - 0.05, z_top(-ry) - 0.12), (x, -ry + 0.1, z_top(-ry + 0.1) + 0.0),
                       (x, ry - 0.1, z_top(ry - 0.1) + 0.0), (x, ry + 0.05, z_top(ry) - 0.12), (x, hy + 0.02, tb - 0.55)]
                g.rope(pts, r=0.013)
                for y, zt in ((-hy - 0.03, tf - 0.58), (hy + 0.03, tb - 0.58)):
                    g.beam((x, y * 0.995, zt), (x, y * 1.03, zt), 0.04, 0.04, up=(0, 0, 1))
    if pipe:
        px, py = hx - 0.6, hy - 0.55
        z0 = z_top(py) - 0.1
        g.cyl((px, py), 0.065, z0, z_top(py) + 0.3, 8, "iron_worn", caps=(False, False))
        g.cyl((px, py), 0.14, z_top(py) - 0.002, z_top(py) + 0.03, 8, "iron_worn", caps=(False, True))     # flashing
        g.cyl((px, py), 0.12, z_top(py) + 0.3, z_top(py) + 0.38, 8, "iron_worn", caps=(True, False), r1=0.0)
        g.grime_sphere((px, py, z_top(py) + 0.4), 0.7, k=1.0)
        g.grime_sphere((px - 0.3, py - 0.5, z_top(py - 0.5)), 0.8, k=0.4)
    # doorstep: a split log
    g.log((door_u, -hy - 0.13, 0.1), "x", 1.05, 0.11, sides=7 if g.lod0 else 5, twist=0.3)
    g.under = 0.4
    g.zcuts = [0.1, 0.3, 0.6, 1.5, tf - 0.4]


@piece
def shack_a(g):
    """A board-and-batten shack, 4.0 x 3.2 m, tar-paper roof with lath strips, a stovepipe at the back."""
    shack(g, 4.0, 3.2, 4.5, 3.78, 2.93, roof="tar_paper", siding="vertical", door_u=0.8, win_u=-1.0, pipe=True)


@piece
def shack_b(g):
    """A lap-boarded shack, 3.4 x 3.0 m, tarpaulin roof lashed over pole rafters."""
    shack(g, 3.4, 3.0, 3.9, 3.58, 2.92, roof="canvas", siding="lap", door_u=0.68, win_u=-0.85, pipe=False)


# ====================================================================================================== tents

@piece
def tent_canvas(g):
    """A ridge tent (3.0 x 2.6 m, 2.1 m to the pole tops): canvas slopes sagging between the poles, the front (-x)
    door flap pulled out and pegged, the back closed, a groundsheet inside, pegs and loops along the hems."""
    g.mud_h = 0.5; g.weather = 0.8
    hx, hy, zr = 1.45, 1.3, 1.98
    # poles and ridge
    for x in (-1.42, 1.42):
        g.beam((x, 0, 0), (x, 0, zr - 0.04), 0.06, 0.06, up=(0, 1, 0))
        g.cyl((x, 0), 0.012, zr, 2.1, 5, "iron_worn", caps=(False, True))
    g.beam((-1.46, 0, zr - 0.04), (1.46, 0, zr - 0.04), 0.06, 0.06, up=(0, 0, 1))
    def slope(side):
        def P(s, t):
            x = -hx + 2 * hx * s
            y = side * (hy * (1 - t))
            z = zr * t
            sag = 0.06 * math.sin(math.pi * s) * math.sin(math.pi * t) ** 0.8
            z -= sag * 0.7; y -= side * sag * 0.7
            y += side * 0.03 * (1 - t) ** 4                          # the hem flares out at the pegs
            return (x, y, z + 0.002)
        return P
    nu, nv = (10, 6) if g.lod0 else (5, 3)
    for side in (-1, 1):
        g.cloth(slope(side), nu, nv, "canvas", inside=(0, 0, 0.6))
    # back end (+x): a closed triangle, a seam up the middle
    for s in (-1, 1):
        pts = [(hx + 0.004, 0, 0.0), (hx + 0.004, s * (hy + 0.03), 0.0), (hx + 0.004, 0, zr)]
        g.poly(pts, "canvas", facing=(1, 0, 0), uvs=[(0, 0), (s * hy, 0), (0, zr)])
        g.poly([(p[0] - 0.006, p[1], p[2]) for p in pts], "canvas", facing=(-1, 0, 0), uvs=[(0, 0), (s * hy, 0), (0, zr)])
    # front end (-x): the +y half closed, the -y half is the door flap pulled out to a peg
    pts = [(-hx - 0.004, 0, 0.0), (-hx - 0.004, hy + 0.03, 0.0), (-hx - 0.004, 0, zr)]
    g.poly(pts, "canvas", facing=(-1, 0, 0), uvs=[(0, 0), (hy, 0), (0, zr)])
    g.poly([(p[0] + 0.006, p[1], p[2]) for p in pts], "canvas", facing=(1, 0, 0), uvs=[(0, 0), (hy, 0), (0, zr)])
    apex = Vector((-hx - 0.004, 0, zr)); hem = Vector((-hx - 0.004, -hy - 0.03, 0.0)); free = Vector((-1.76, -0.62, 0.0))
    n = 6 if g.lod0 else 3
    for i in range(n):
        a = hem.lerp(free, i / n); b = hem.lerp(free, (i + 1) / n)
        bulge = lambda p, t: p + Vector((-0.05, -0.03, 0.0)) * math.sin(math.pi * t)
        a2 = bulge(a, i / n); b2 = bulge(b, (i + 1) / n)
        pts = [a2, b2, apex]
        g.face(pts, "canvas", out=("dir", Vector((-0.5, -0.8, 0.2))))
        g.face([p + Vector((0.004, 0.006, 0)) for p in pts], "canvas", out=("dir", Vector((0.5, 0.8, -0.2))))
    # groundsheet inside, pegs and loops along the hems, the flap's peg and tie
    g.poly([(-hx + 0.05, -hy + 0.12, 0.012), (hx - 0.05, -hy + 0.12, 0.012), (hx - 0.05, hy - 0.12, 0.012),
            (-hx + 0.05, hy - 0.12, 0.012)], "canvas_tarred", facing=(0, 0, 1))
    if g.lod0:
        for side in (-1, 1):
            for x in (-1.3, -0.45, 0.45, 1.3):
                y = side * (hy + 0.015)
                g.beam((x, y, -0.02), (x + 0.02, y + side * 0.02, 0.16), 0.035, 0.035, up=(0, side, 0))
                g.rope([(x - 0.05, side * hy * 0.94, 0.12), (x, y, 0.13), (x + 0.05, side * hy * 0.94, 0.12)], r=0.008)
        g.beam((free.x, free.y, -0.02), (free.x - 0.02, free.y, 0.15), 0.035, 0.035, up=(0, 1, 0))
        g.rope([(-hx - 0.02, -0.02, 1.0), (-hx - 0.12, -0.3, 0.95), (-hx - 0.04, -0.5, 1.02)], r=0.01)
    g.grime_box((-hx - 0.3, -0.7, 0.0), (-hx + 0.3, 0.0, 1.5), fall=0.4, k=0.35)
    g.zcuts = [0.06, 0.18, 0.4]


@piece
def tent_large(g):
    """A wall tent (a store or mess tent, 5.0 x 3.6 m walls 1.6 m high under a 5.3 x 4.0 m fly): canvas walls
    bellied between the corners and pegged at the foot, the roof sagging between ridge and eaves, the door (-y)
    with its flaps rolled and tied back, a stovepipe through a tin collar near the ridge, eave stakes."""
    g.mud_h = 0.5; g.weather = 0.8
    hx, hy, hw = 2.5, 1.8, 1.6
    rx, ry, zr = 2.65, 2.0, 3.0
    slope = (zr - hw) / hy
    zroof = lambda y: zr - slope * abs(y)
    lod0 = g.lod0
    # frame: two uprights inside the ends, the ridge pole, spikes through the canvas
    for x in (-2.42, 2.42):
        g.beam((x, 0, 0), (x, 0, zr - 0.05), 0.08, 0.08, up=(0, 1, 0))
        g.cyl((x, 0), 0.014, zr - 0.01, 3.1, 5, "iron_worn", caps=(False, True))
    g.beam((-2.5, 0, zr - 0.05), (2.5, 0, zr - 0.05), 0.08, 0.08, up=(0, 0, 1))
    # walls
    def wall(y0, side, xa, xb, z0=0.0, z1=hw, belly=0.035):
        def P(s, t):
            x = xa + (xb - xa) * s
            sxn = (x + hx) / (2 * hx)
            b = belly * math.sin(math.pi * sxn) * math.sin(math.pi * min(1.0, (t * (z1 - z0) + z0) / hw)) ** 0.7
            return (x, side * (y0 - b), z0 + (z1 - z0) * t)
        return P
    nz = 4 if lod0 else 2
    dx0, dx1, dz = -0.6, 0.6, 1.5
    g.cloth(wall(hy, 1, -hx, hx), 12 if lod0 else 6, nz, "canvas", inside=(0, 0, 1))                    # back
    g.cloth(wall(hy, -1, -hx, dx0), 5 if lod0 else 3, nz, "canvas", inside=(0, 0, 1))                    # front left
    g.cloth(wall(hy, -1, dx1, hx), 5 if lod0 else 3, nz, "canvas", inside=(0, 0, 1))                     # front right
    g.cloth(wall(hy, -1, dx0, dx1, z0=dz), 3 if lod0 else 1, 1, "canvas", inside=(0, 0, 1))              # over the door
    for sx in (-1, 1):                                                                                   # ends
        def E(s, t, sx=sx):
            y = -hy + 2 * hy * s
            b = 0.03 * math.sin(math.pi * s) * math.sin(math.pi * t) ** 0.7
            return (sx * (hx - b), y, hw * t)
        g.cloth(E, 8 if lod0 else 4, nz, "canvas", inside=(0, 0, 1))
        # gable triangle above the wall
        n = 6 if lod0 else 4          # even, so a strip edge meets the ridge
        for i in range(n):
            ya = -hy + 2 * hy * i / n; yb = -hy + 2 * hy * (i + 1) / n
            pts = [(sx * hx, ya, hw), (sx * hx, yb, hw), (sx * hx, yb, zroof(yb) - 0.01), (sx * hx, ya, zroof(ya) - 0.01)]
            pts = [p for p in pts if not (p[2] < hw + 0.002 and pts.index(p) >= 2)]
            g.poly(pts, "canvas", facing=(sx, 0, 0))
            g.poly([(p[0] - sx * 0.006, p[1], p[2]) for p in pts], "canvas", facing=(-sx, 0, 0))
    # the fly: two slopes from the ridge to the eave line, sagging mid-panel, a short valance at the eaves
    for side in (-1, 1):
        def R(s, t, side=side):
            x = -rx + 2 * rx * s
            y = side * ry * (1 - t)
            z = zroof(y)
            inner = min(1.0, abs(x) / hx) < 1.0
            sag = 0.06 * math.sin(math.pi * min(1, (x + hx) / (2 * hx))) * math.sin(math.pi * min(1.0, (1 - t) * ry / hy)) if inner else 0.0
            return (x, y, z - sag + 0.004)
        g.cloth(R, 14 if lod0 else 7, 6 if lod0 else 3, "canvas", inside=(0, 0, 1.0))
        def Vl(s, t, side=side):
            x = -rx + 2 * rx * s
            return (x, side * (ry + 0.01), zroof(ry) - 0.16 * t - 0.02 * math.sin(math.pi * s * 10) ** 2 * t)
        g.cloth(Vl, 14 if lod0 else 7, 1, "canvas", inside=(0, 0, 1.0))
    # the door: lintel batten, rolled flaps tied back, a dark groundsheet floor inside
    for x in (dx0 - 0.07, dx1 + 0.07):
        g.cyl((x, -hy - 0.06), 0.075, 0.25, 1.48, 8 if lod0 else 5, "canvas", caps=(True, True))
        if lod0:
            for zt in (0.55, 1.2):
                g.cyl((x, -hy - 0.06), 0.083, zt, zt + 0.03, 6, "linen", caps=(False, False))
    g.poly([(-hx + 0.05, -hy + 0.05, 0.012), (hx - 0.05, -hy + 0.05, 0.012), (hx - 0.05, hy - 0.05, 0.012),
            (-hx + 0.05, hy - 0.05, 0.012)], "canvas_tarred", facing=(0, 0, 1))
    # inside: a stove, a crate (seen through the door)
    sx_, sy_ = 1.5, 0.6
    g.block((sx_ - 0.3, sy_ - 0.22, 0.0), (sx_ + 0.3, sy_ + 0.22, 0.55), "iron_worn", off=(0.2, 0.0))
    zc = zroof(sy_)
    g.cyl((sx_, sy_), 0.065, 0.55, zc + 0.48, 8, "iron_worn", caps=(False, True))
    g.cyl((sx_, sy_), 0.2, zc - 0.03, zc + 0.03, 10 if lod0 else 6, "iron_worn", caps=(True, True))            # tin collar
    g.grime_sphere((sx_, sy_, zc + 0.5), 0.9, k=1.0)
    g.grime_sphere((sx_ - 0.6, sy_ + 0.4, zc), 1.0, k=0.35)
    g.trim_block((-1.6, 0.8, 0.0), (-0.9, 1.4, 0.55), "boards_raw")
    # eave stakes and tie lines down from the valance, pegs along the wall foot
    if lod0:
        for side in (-1, 1):
            for x in (-2.3, -0.8, 0.8, 2.3):
                y = side * (ry - 0.03)
                g.beam((x, y, -0.02), (x, y, 0.35), 0.035, 0.035, up=(0, side, 0))
                g.rope([(x, side * (ry + 0.012), zroof(ry) - 0.12), (x, y, 0.3)], r=0.009)
            for x in (-1.9, -0.95, 0.95, 1.9):
                g.rope([(x - 0.04, side * (hy + 0.02), 0.1), (x, side * (hy + 0.07), 0.02)], r=0.008)
    g.grime_box((dx0, -hy - 0.1, 0.0), (dx1, -hy + 0.1, dz), fall=0.45, k=0.4)
    g.zcuts = [0.06, 0.18, 0.4]


# ====================================================================================================== headframe

def _leg_x(z):
    return 2.2 - z * TAN10


def _sheave(g, lod0):
    """The iron sheave: grooved rim, six spokes, hub, axle (wheel in the y-z plane, turning about x)."""
    segs = 24 if lod0 else 14
    R, Ri, wt = 1.1, 0.96, 0.12
    with g.xf(T(0, 0, 8.6) @ Ry(90)):            # local z = world -x; local x, y span the wheel plane
        for i in range(segs):
            a0 = 2 * math.pi * i / segs; a1 = 2 * math.pi * (i + 1) / segs
            ca0, sa0, ca1, sa1 = math.cos(a0), math.sin(a0), math.cos(a1), math.sin(a1)
            # outer tread with a groove: three strips across the width
            prof = [(R, -wt), (R - 0.05, -0.02), (R - 0.05, 0.02), (R, wt)]
            for (ra, za), (rb, zb) in zip(prof[:-1], prof[1:]):
                pts = [(ra * ca0, ra * sa0, za), (ra * ca1, ra * sa1, za), (rb * ca1, rb * sa1, zb), (rb * ca0, rb * sa0, zb)]
                am = (a0 + a1) / 2
                g.quad(*pts, "iron_worn", facing=(math.cos(am), math.sin(am), 0))
            pts = [(Ri * ca0, Ri * sa0, -wt), (Ri * ca1, Ri * sa1, -wt), (Ri * ca1, Ri * sa1, wt), (Ri * ca0, Ri * sa0, wt)]
            g.quad(*pts, "iron_worn", facing=(-math.cos((a0 + a1) / 2), -math.sin((a0 + a1) / 2), 0))
            for z, f in ((-wt, -1), (wt, 1)):
                g.quad((Ri * ca0, Ri * sa0, z), (R * ca0, R * sa0, z), (R * ca1, R * sa1, z), (Ri * ca1, Ri * sa1, z),
                       "iron_worn", facing=(0, 0, f))
        for k in range(6):
            a = 2 * math.pi * k / 6 + 0.25
            g.rod((0.16 * math.cos(a), 0.16 * math.sin(a), 0), (0.97 * math.cos(a), 0.97 * math.sin(a), 0), 0.11, 0.05,
                  "iron_worn", up=(0, 0, 1))
        g.cyl((0, 0), 0.2, -0.14, 0.14, 12 if lod0 else 8, "iron_worn")
        g.cyl((0, 0), 0.06, -0.5, 0.5, 8, "iron_worn")


def _kibble(g, x, y, z, lod0):
    """An iron ore bucket (kibble) with its bail, hanging from the rope at (x, y), its rim at z + 0.62."""
    prof = [(0.20, 0.0), (0.27, 0.08), (0.30, 0.55), (0.32, 0.62)]
    with g.xf(T(x, y, z)):
        nseg = 10 if lod0 else 6
        g.lathe((0, 0), prof, nseg, "iron_worn")
        u0, v0, u1, v1 = detail.cell_uv("soot")
        ring = [(0.295 * math.cos(2 * math.pi * k / nseg), 0.295 * math.sin(2 * math.pi * k / nseg), 0.5) for k in range(nseg)]
        g.poly(ring, ATLAS, facing=(0, 0, 1), uvs=[(u0 + (u1 - u0) * (0.5 + p[0]), v0 + (v1 - v0) * (0.5 + p[1])) for p in ring])
        if lod0:
            g.rod((-0.33, 0, 0.55), (-0.05, 0, 1.0), 0.025, 0.025, "iron_worn", up=(0, 1, 0))
            g.rod((0.33, 0, 0.55), (0.05, 0, 1.0), 0.025, 0.025, "iron_worn", up=(0, 1, 0))
            g.cyl((0, 0), 0.06, 0.98, 1.04, 6, "iron_worn")


@piece
def headframe(g):
    """The mine-gate headframe (4.7 x 9.7 m): four raw timber legs battered 10 degrees on mudsills, girts at three
    levels on all four faces with diagonal braces, caps and bearing beams carrying the iron sheave (turning about x),
    a deck and a ladder, two hoist ropes down to a timber shaft collar (one kibble at the bottom, one hauled up),
    and a blank board across the front."""
    g.mud_h = 0.7; g.mud_k = 1.0; g.weather = 0.7
    lod0 = g.lod0
    ztop = 8.05
    # mudsills
    for x in (-2.2, 2.2):
        g.beam((x, -1.58, 0.12), (x, 1.58, 0.12), 0.34, 0.24, up=(0, 0, 1))
    # legs
    for sx in (-1, 1):
        for y in (-1.4, 1.4):
            g.beam((sx * 2.2, y, 0.2), (sx * _leg_x(ztop), y, ztop), 0.35, 0.35, up=(0, 1, 0))
    # girts and braces
    levels = [0.25, 2.5, 5.0, 7.6]
    for z in levels[1:]:
        xl = _leg_x(z)
        for y in (-1.4, 1.4):
            g.beam((-xl - 0.12, y, z), (xl + 0.12, y, z), 0.25, 0.25, up=(0, 0, 1))
        for sx in (-1, 1):
            g.beam((sx * xl, -1.55, z - 0.0), (sx * xl, 1.55, z - 0.0), 0.22, 0.22, up=(0, 0, 1))
    for i, (za, zb) in enumerate(zip(levels[:-1], levels[1:])):
        xa, xb = _leg_x(za + 0.15), _leg_x(zb - 0.15)
        s = 1 if i % 2 == 0 else -1
        for y in (-1.4, 1.4):
            yy = y + (0.06 if y > 0 else -0.06)
            g.beam((-s * xa, yy, za + 0.15), (s * xb, yy, zb - 0.15), 0.18, 0.12, up=(0, -1 if y < 0 else 1, 0))
        for sx in (-1, 1):
            g.beam((sx * (_leg_x(za + 0.15) + 0.04), -s * 1.3, za + 0.15), (sx * (_leg_x(zb - 0.15) + 0.04), s * 1.3, zb - 0.15),
                   0.18, 0.12, up=(sx, 0, 0))
    # caps along x on the leg tops, bearing beams along y on the caps, bearing blocks
    for y in (-1.4, 1.4):
        g.beam((-_leg_x(ztop) - 0.25, y, ztop + 0.13), (_leg_x(ztop) + 0.25, y, ztop + 0.13), 0.36, 0.26, up=(0, 0, 1))
    zbb = ztop + 0.26
    for x in (-0.36, 0.36):
        g.beam((x, -1.6, zbb + 0.13), (x, 1.6, zbb + 0.13), 0.24, 0.26, up=(0, 0, 1))
        g.trim_block((x - 0.12, -0.18, zbb + 0.26), (x + 0.12, 0.18, 8.72), "beam_narrow_raw")
        g.grime_sphere((x, 0, 8.6), 0.45, k=0.9)
    _sheave(g, lod0)
    # deck either side of the sheave
    if lod0:
        for x0, x1 in ((-0.95, -0.5), (0.5, 0.95)):
            g.trim_block((x0, -1.3, zbb), (x1, 1.3, zbb + 0.04), "boards_raw")
    # ladder (inside the frame, up to the deck)
    for y in (0.62, 1.02):
        g.beam((0.62, y, 0.0), (0.62, y, zbb + 0.9), 0.07, 0.09, up=(0, 1, 0))
    if lod0:
        z = 0.35
        while z < zbb + 0.6:
            g.beam((0.62, 0.6, z), (0.62, 1.04, z), 0.045, 0.045, up=(0, 0, 1))
            z += 0.32
    # ropes and kibbles: rope comes off the sheave at y = +-1.08
    for y, zk in ((-1.06, 0.45), (1.06, 5.6)):
        g.rope([(0.0, y, 8.6), (0.0, y, zk + 1.0)], r=0.022, sides=5 if lod0 else 4, seg=0.6)
        _kibble(g, 0.0, y, zk, lod0)
    # shaft collar and the dark shaft
    for y in (-1.45, 1.45):
        g.beam((-0.85, y, 0.1), (0.85, y, 0.1), 0.25, 0.2, up=(0, 0, 1))
    for x in (-0.72, 0.72):
        g.beam((x, -1.33, 0.1), (x, 1.33, 0.1), 0.25, 0.2, up=(0, 0, 1))
    g.atlas_quad((-0.6, -1.32, -0.03), (0.6, -1.32, -0.03), (0.6, 1.32, -0.03), (-0.6, 1.32, -0.03), "soot", facing=(0, 0, 1))
    for (a, b) in (((-0.6, -1.32), (0.6, -1.32)), ((0.6, 1.32), (-0.6, 1.32)), ((0.6, -1.32), (0.6, 1.32)), ((-0.6, 1.32), (-0.6, -1.32))):
        g.atlas_quad((a[0], a[1], -0.03), (b[0], b[1], -0.03), (b[0], b[1], 0.0), (a[0], a[1], 0.0), "soot")
    # the front board (blank)
    zl = 6.2
    g.atlas_slab((-1.4, -1.66, 5.8), (1.4, -1.58, 6.6), "sign_blank", edge_band="strip_raw", back_cell="boards_dark")
    if lod0:   # iron straps at the girt ends on the front and back faces
        for z in levels[1:]:
            xl = _leg_x(z)
            for sx in (-1, 1):
                for y, f in ((-1.4 - 0.18, -1), (1.4 + 0.18, 1)):
                    g.rod((sx * (xl - 0.35), y, z), (sx * (xl + 0.12), y, z), 0.008, 0.09, "iron_worn", up=(0, 0, 1))
    g.grime_box((-1.0, -1.6, zbb - 0.2), (1.0, 1.6, zbb + 0.05), fall=0.6, k=0.25)
    g.under = 0.3
    g.zcuts = [0.08, 0.3, 0.6, 1.0, 1.6, 3.0, 6.0, 7.7]
