"""The 20 Town pieces, rebuilt in the new look with the old pieces' names, sizes, pivots and door positions.
Old layouts: Tools/Blender/build_kit.py (house(), timber_frame(), the Town section). Front (doors) faces -y."""
import math
from townlib import Rz, Rx, Ry, T, band_m
import parts as P
from parts import FH, WT, window, door, Opening

PIECES = {}


def piece(fn):
    PIECES[fn.__name__] = fn
    return fn


# =========================================================================================================== modular

def _wall_frame(g, openings=(), braces=True, ext=False):
    g.big_zcuts += [2.3]
    # old walls are 4 x 3 m, 0.3 thick, centred on y = 0: the outer face is at y = -0.15
    with g.xf(T(0, -WT / 2, 0)):
        P.frame_wall(g, -2.0, 2.0, 0.0, FH, openings, braces=braces)


@piece
def wall_timber_frame(g):
    _wall_frame(g)


@piece
def wall_timber_window(g):
    _wall_frame(g, [window(0.0, 1.05, lit=True, w=0.8, h=0.95)], braces=True)


@piece
def wall_timber_door(g):
    _wall_frame(g, [door(0.0, w=1.1, h=2.1)], braces=True)
    with g.xf(T(0, -WT / 2, 0)):
        # door casings on both faces (the old door frame stood 5 cm proud of each face)
        for y0, y1 in ((-0.05, 0.0), (WT, WT + 0.05)):
            for u in (-0.55 - 0.13, 0.55):
                g.trim_block((u, y0, 0.0), (u + 0.13, y1, 2.1), "strip_weathered")
            g.trim_block((-0.68, y0, 2.1), (0.68, y1, 2.26), "strip_weathered")


@piece
def wall_plaster_panel(g):
    """A plain plastered wall on a stone footing course (old: plaster with a dark stone base)."""
    g.big_zcuts += [0.7, 2.3]
    g.grime_streak((-2.0, -0.3, 2.1), (2.0, 0.3, 3.0), fall=0.1, k=0.25)   # the panel's head (under an eave in a building)
    with g.xf(T(0, -0.15, 0)):
        g.block((-2.0, 0.0, 0.25), (2.0, 0.30, FH), "plaster_clean", skip="-z")
        g.stone_band((-2.0, -0.02, 0.0), (2.0, 0.32, 0.25), "string_course", along="x", skip="-z")
        if g.lod0:   # a thin limewashed render edge sitting on the footing (drip line)
            g.trim_block((-2.0, -0.012, 0.25), (2.0, 0.0, 0.29), "strip_weathered", skip="+y-z")


@piece
def wall_stone(g):
    """A rubble limestone wall with a plinth course and a dressed coping strip (4 x 3 m, 0.5 thick)."""
    g.big_zcuts += [0.7, 2.2]
    g.grime_streak((-2.0, -0.4, 2.0), (2.0, 0.4, 2.84), fall=0.1, k=0.3)    # runs from the coping
    with g.xf(T(0, -0.24, 0)):
        P.stone_wall(g, -2.0, 2.0, 0.0, FH - 0.16, (), T_=0.48, top=False, ends=(True, True), plinth=False)
        g.stone_band((-2.0, -0.02, 0.0), (2.0, 0.02, 0.375), "plinth", along="x", skip="-z+y")
        g.stone_band((-2.0, -0.01, FH - 0.16), (2.0, 0.49, FH), "string_course", along="x", skip="-z")
    # the plinth sticks out 4 cm on both faces
    with g.xf(T(0, 0.24, 0) @ Rz(180)):
        g.stone_band((-2.0, -0.02, 0.0), (2.0, 0.02, 0.375), "plinth", along="x", skip="-z+y")


@piece
def roof_thatch(g):
    """A 4 m length of thatched gable roof for a 6 m deep house (old: 4 x 7 m, 3 m rise, eave slab at -0.05)."""
    g.damp_k = 0.0; g.grime = []   # sits up on a building: no damp; the walls under it carry the eave grime
    g.zcuts = []
    P.gable_roof(g, 2.0, 3.5, -0.05, 3.05, kind="thatch", x_ends=(True, True))
    g.grime = []


@piece
def roof_shingle(g):
    """A 4 m length of slate gable roof (old name kept; Old Dell roofs are slate)."""
    g.damp_k = 0.0
    g.zcuts = []
    P.gable_roof(g, 2.0, 3.5, 0.14, 2.645, kind="slate", x_ends=(True, True), barge=False)   # eave fascia reaches the ground line
    g.grime = []
    # the old piece had a ridge beam running past the ends
    # (kept as the ridge cap's 4.1 m length)


@piece
def chimney(g):
    g.big_zcuts += [3.6]
    P.chimney(g, 0.0, 0.0, 0.0)


def porch_at(g, wood="weathered", roof_kind="slate", posts_raw=False):
    """A 4 m roofed porch on posts, its back against a wall at +y (old: 4.2 x 3.19 x 2.27, centred)."""
    w = "raw" if posts_raw else wood
    # deck: boards on two bearers
    g.boards((-2.0, -1.0, 0.2), (2.0, -1.0, 0.2), (2.0, 1.0, 0.2), (-2.0, 1.0, 0.2), band="boards_weathered", vertical=False, facing=(0, 0, 1))
    for y in (-0.95, 0.95):
        g.beam((-2.0, y, 0.1), (2.0, y, 0.1), 0.12, 0.2, wood=w)
    g.trim_block((-2.0, -1.0, 0.0), (2.0, -0.98, 0.2), "strip_weathered", skip="+y-z+z")
    # posts with knee braces
    for x in (-1.85, 1.85):
        g.beam((x, -0.88, 0.2), (x, -0.88, 2.62), 0.16, 0.16, up=(0, 1, 0), wood=w)
        if g.lod0:
            s = -1 if x > 0 else 1
            g.beam((x + s * 0.06, -0.88, 2.15), (x + s * 0.55, -0.88, 2.6), 0.1, 0.1, up=(0, 1, 0), wood=w)
    # front beam and rafters, slate lean-to roof falling toward the front (high side on the wall)
    g.beam((-2.05, -0.88, 2.7), (2.05, -0.88, 2.7), 0.18, 0.16, wood=w)
    zb, zt = 2.78, 3.17
    if g.lod0:
        for i in range(7):
            x = -1.8 + i * 0.6
            g.beam((x, -1.08, zb - 0.02), (x, 1.08, zt - 0.06), 0.07, 0.09, wood=w, ends=True)
    th = 0.07
    A = [(-2.1, -1.135, zb), (2.1, -1.135, zb), (2.1, 1.135, zt - th), (-2.1, 1.135, zt - th)]
    B = [(x, y, z + th) for x, y, z in A]
    sl = "slate_roof" if roof_kind == "slate" else "trim_timber"
    g.poly(B, sl, facing=(0, -0.3, 1), uvs=None)
    g.poly(A[::-1], "trim_timber", facing=(0, 0, -1))
    for i in range(4):
        j = (i + 1) % 4
        g.poly([A[i], A[j], B[j], B[i]], sl, facing=None)


@piece
def porch(g):
    porch_at(g)


# =========================================================================================================== houses

class HouseSpec:
    def __init__(self, L, D, floors=1, roof="thatch", windows=2, door_at=0.0, chimney_at=None, stone_ground=False,
                 plaster="plaster_clean", jetty=0.25, lit=True, shutters="boards", door_cell=None, wood="weathered",
                 rise=None, side_windows=0, back_lit_first=True, close_upper=False, quoins="quoin_rough",
                 gable_frame=True, extra_front=(), skip_front=(), plinth=0.35, plate_band=None, side_bars=False):
        self.__dict__.update(locals()); del self.__dict__["self"]


def house(g, s):
    """A rectangular house after the old kit's house(): walls on the footprint L x D (centre lines), a gable roof
    along x, door at door_at on the front (-y). Upper floors are jettied front and back over a carved bressummer."""
    X, Y = s.L / 2 + WT / 2, s.D / 2 + WT / 2
    H = s.floors * FH
    rise = s.rise if s.rise is not None else (s.D * 0.5 if s.roof == "thatch" else s.D * 0.42)
    ye, xe = (s.D + 1.2) / 2, (s.L + 0.8) / 2
    spacing = s.L / (s.windows + 1)
    xs = [-s.L / 2 + spacing * (i + 1) for i in range(s.windows)]

    def openings_for(face, floor):
        out = []
        if face == "front" and floor == 0:
            out.append(door(s.door_at, cell=s.door_cell))
        for i, x in enumerate(xs):
            if floor == 0 and abs(x - s.door_at) < 1.2:
                continue
            if face == "front":
                if (floor, i) in s.skip_front:
                    continue
                out.append(window(x, floor * FH + 1.05, s.lit, shutters=s.shutters))
            else:
                lit = s.lit and (i == 0 if s.back_lit_first else True)
                # the old kit mirrored the back windows: x -> -x
                out.append(window(x, floor * FH + 1.05, lit, shutters=s.shutters))
        for o in s.extra_front:
            if face == "front" and o[0] == floor:
                out.append(o[1])
        return out

    tv = None
    for f in range(s.floors):
        z0, z1 = f * FH, (f + 1) * FH
        jet = s.jetty if f > 0 else 0.0
        stone = s.stone_ground and f == 0
        for face, m in (("front", T(0, -(Y + jet), 0)), ("back", T(0, Y + jet, 0) @ Rz(180))):
            ops = openings_for(face, f)
            if face == "back":
                ops = [Opening(o.kind, -o.u1, -o.u0, o.z0, o.z1, o.lit, o.shutters, o.door_cell) for o in ops]
            with g.xf(m):
                if stone:
                    P.stone_wall(g, -X, X, z0, z1, ops, quoins=(True, True), quoin_band=s.quoins)
                else:
                    P.frame_wall(g, -X, X, z0, z1, ops, plaster=s.plaster, wood=s.wood, close=s.close_upper and f > 0, plinth_h=s.plinth if f == 0 else 0.0,
                                 sole_band="carved_rope" if (f > 0 and jet > 0) else None,
                                 plate_band=s.plate_band if f == s.floors - 1 else None)
        # side walls (between the front and back walls), with optional small windows
        for sx, m in ((1, T(X, 0, 0) @ Rz(90)), (-1, T(-X, 0, 0) @ Rz(-90))):
            ops = []
            if s.side_windows and f < s.floors:
                ops = [window(0.0, f * FH + 1.1, False, w=0.6, h=0.8, shutters=None if s.side_bars else s.shutters)]
                ops[0].bars = s.side_bars
            with g.xf(m):
                if stone:
                    P.stone_wall(g, -(Y - WT), Y - WT, z0, z1, ops, plinth=True)
                else:
                    P.frame_wall(g, -(Y + jet - WT), Y + jet - WT, z0, z1, ops, plaster=s.plaster, wood=s.wood,
                                 posts=(False, False), braces=False,
                                 plinth_h=s.plinth if f == 0 else 0.0)
        if jet > 0:
            # joists and the soffit of the jetty, front and back
            for sy in (-1, 1):
                ya, yb = sy * (Y - WT), sy * (Y + jet - 0.02)
                if g.lod0:
                    n = int((2 * X - 0.3) / 0.5)
                    for i in range(n + 1):
                        x = -X + 0.15 + i * (2 * X - 0.3) / n
                        g.beam((x, ya, z0 - 0.07), (x, yb, z0 - 0.07), 0.12, 0.14, wood=s.wood)
                lo = min(ya, yb); hi = max(ya, yb)
                g.boards((-X, lo, z0 - 0.14), (X, lo, z0 - 0.14), (X, hi, z0 - 0.14), (-X, hi, z0 - 0.14),
                         band="boards_weathered", vertical=False, facing=(0, 0, -1))
                # end blocks under the jetty corners (dragon ties)
                for sx in (-1, 1):
                    g.beam((sx * (X - 0.12), ya, z0 - 0.09), (sx * (X - 0.12), yb, z0 - 0.09), 0.24, 0.18, wood=s.wood)
    # roof and gables
    tv = P.gable_roof(g, xe, ye, H, rise, kind=s.roof)
    Yg = Y + (s.jetty if s.floors > 1 else 0.0)
    for sx, m in ((1, T(X, 0, 0) @ Rz(90)), (-1, T(-X, 0, 0) @ Rz(-90))):
        with g.xf(m):
            P.gable_wall(g, Yg, H, ye, rise, tv, frame=s.gable_frame, plaster=s.plaster, wood=s.wood)
    if s.chimney_at is not None:
        yc = s.D * 0.15
        P.chimney(g, s.chimney_at, yc, H - 1.0, roof_z=P.roof_profile_z(yc, ye, H, rise, tv) + tv)
    # cuts for the wear gradients: damp at the foot, grime under the eaves, moss across the roof slopes
    g.big_zcuts += [H - 0.45]
    return dict(X=X, Y=Y, H=H, rise=rise, ye=ye, xe=xe, tv=tv)


@piece
def house_small_a(g):
    house(g, HouseSpec(6, 5, roof="thatch", windows=2, door_at=-1.0, chimney_at=2.0, shutters="paint_green"))


@piece
def house_small_b(g):
    # the old piece had no windows (its one window slot fell on the door); small dark side windows added
    house(g, HouseSpec(5, 5, roof="slate", windows=1, door_at=1.0, chimney_at=-1.5, plaster="plaster_stained",
                       lit=False, side_windows=1, shutters="boards", door_cell="paint_red"))


@piece
def house_long(g):
    house(g, HouseSpec(10, 6, floors=2, roof="slate", windows=3, door_at=0.0, chimney_at=3.5, shutters="paint_blue",
                       close_upper=False))


# =========================================================================================================== named buildings

def banner(g, x0, x1, z0, z1, y, cell, folds=3, depth=0.05):
    """A cloth banner hanging in the xz plane at y, with soft vertical folds; both faces show the cell."""
    u0, v0, u1, v1 = __import__("detail").cell_uv(cell)
    n = folds * 2
    xs = [x0 + (x1 - x0) * i / n for i in range(n + 1)]
    ys = [y + (depth if i % 2 else 0.0) for i in range(n + 1)]
    for i in range(n):
        ua = u0 + (u1 - u0) * i / n; ub = u0 + (u1 - u0) * (i + 1) / n
        a, b = (xs[i], ys[i]), (xs[i + 1], ys[i + 1])
        g.quad((a[0], a[1], z0), (b[0], b[1], z0), (b[0], b[1], z1), (a[0], a[1], z1), "town_detail",
               facing=(0, -1, 0), uvs=[(ua, v0), (ub, v0), (ub, v1), (ua, v1)])
        g.quad((b[0], b[1] + 0.004, z0), (a[0], a[1] + 0.004, z0), (a[0], a[1] + 0.004, z1), (b[0], b[1] + 0.004, z1), "town_detail",
               facing=(0, 1, 0), uvs=[(ub, v0), (ua, v0), (ua, v1), (ub, v1)])


@piece
def thorne_manor(g):
    """Lady Thorne's modest fortified house: rubble-stone ground floor with rough quoins, a jettied timber-framed
    upper floor, slate roof, a round stone tower with a conical slate roof at the east end, a porch at the door
    and the Thorne banner (three white thorns on green) on a pole by the entrance."""
    house(g, HouseSpec(14, 9, floors=2, roof="slate", windows=4, door_at=0.0, chimney_at=-4.5, stone_ground=True,
                       shutters="paint_green", door_cell="paint_green", plate_band="carved_dentil"))
    # tower: 2.2 m radius at (8, 3), walls to 9 m, string courses, slit windows, conical roof to 12.5
    cx, cy = 8.0, 3.0
    g.cyl((cx, cy), 2.2, 0.0, 9.0, 18, "limestone_rough", caps=(False, False))
    g.cyl((cx, cy), 2.28, 0.0, 0.45, 18, "limestone_rough", caps=(False, True), r1=2.22)
    for z in (3.0, 6.1):
        g.cyl((cx, cy), 2.26, z, z + 0.16, 18, "limestone_rough", caps=(True, True))
    g.cyl((cx, cy), 2.38, 8.75, 9.0, 18, "limestone_rough", caps=(True, True))     # eaves course
    # cone: slates kept at their real size up to a lead finial collar that covers the top (no shrinking rings)
    g.cone_courses((cx, cy), [(2.6, 9.0), (2.05, 10.05), (1.3, 11.15), (0.55, 12.0), (0.0, 12.42)], 18, "slate_roof")
    g.lathe((cx, cy), [(0.70, 11.86), (0.74, 11.92), (0.70, 11.99), (0.52, 12.12), (0.30, 12.25), (0.14, 12.34),
                       (0.08, 12.40), (0.04, 12.44), (0.0, 12.45)], 18 if g.lod0 else 10, "iron_worn")
    g.cyl((cx, cy), 0.035, 12.3, 12.5, 6, "iron_worn")
    if g.lod0:
        g.lathe((cx, cy), [(0.0, 12.43), (0.045, 12.445), (0.055, 12.465), (0.045, 12.485), (0.0, 12.495)], 8, "iron_worn")
    g.grime_streak((cx - 2.5, cy - 2.5, 7.9), (cx + 2.5, cy + 2.5, 8.74), fall=0.1, k=0.35)   # under the tower eaves
    g.big_zcuts += [8.15]
    for ang, z in ((-60, 4.2), (-10, 7.2), (40, 4.6), (-100, 7.0)):
        a = __import__("math").radians(ang); r = 2.205
        px, py = cx + r * __import__("math").cos(a), cy + r * __import__("math").sin(a)
        with g.xf(T(px, py, z) @ Rz(ang + 90)):
            g.atlas_quad((-0.09, -0.002, 0), (0.09, -0.002, 0), (0.09, -0.002, 0.85), (-0.09, -0.002, 0.85), "soot", facing=(0, -1, 0))
            g.stone_band((-0.24, -0.06, -0.14), (0.24, 0.05, 0.0), "sill_thin", along="x", skip="+y")
            g.stone_band((-0.24, -0.06, 0.85), (0.24, 0.05, 1.05), "lintel", along="x", skip="+y")
    # porch at the door
    with g.xf(T(0, -4.55, 0)):
        porch_at(g)
    # banner pole by the entrance
    g.beam((-6.0, -5.2, 0.0), (-6.0, -5.2, 3.6), 0.12, 0.12, up=(0, 1, 0))
    g.beam((-6.05, -5.2, 3.45), (-4.92, -5.2, 3.45), 0.06, 0.06)
    if g.lod0:
        g.beam((-6.0, -5.2, 2.95), (-5.5, -5.2, 3.42), 0.05, 0.05, up=(0, 1, 0))
    banner(g, -5.85, -4.98, 1.68, 3.42, -5.22, "banner_thorne")


@piece
def chapel_st_wendel(g):
    """The Chapel of St. Wendel: a whitewashed rubble nave with dressed quoins, tall lit windows, the door in the
    west gable under St. Wendel's carved pick-and-wheat panel (the Church's seven-rayed sun on the door), a stone
    bell tower rising through the roof at the east end with an open belfry, bell and a slate spire, topped by a
    gilt seven-rayed sun."""
    import math
    L, D, Hn = 11.0, 6.0, 5.0
    X, Y, Tw = L / 2 + 0.3, D / 2 + 0.3, 0.6
    g.big_zcuts += [Hn - 0.45]; g.grid = 2.0
    WW = "plaster_whitewash"
    xs = (-2.5, 0.5, 3.5)
    def lancets(face):
        out = []
        for x in xs:
            u = x if face == "front" else -x
            o = Opening("window", u - 0.3, u + 0.3, 1.6, 3.6, lit=True)
            out.append(o)
        return out
    for face, m in (("front", T(0, -Y, 0)), ("back", T(0, Y, 0) @ Rz(180))):
        with g.xf(m):
            P.stone_wall(g, -X, X, 0.0, Hn, lancets(face), T_=Tw, slot=WW, quoins=(True, True), quoin_band="quoin")
            for o in lancets(face):   # pointed hood over each lancet
                c = (o.u0 + o.u1) / 2
                if g.lod0:
                    for s in (-1, 1):
                        g.beam((c + s * 0.42, -0.05, 3.88), (c, -0.05, 4.32), 0.14, 0.12, up=(0, 1, 0))
            # buttresses between the windows
            for x in (-4.0, -1.0, 2.0):
                u = x if face == "front" else -x
                g.block((u - 0.25, -0.2, 0.0), (u + 0.25, 0.0, 3.2), "limestone_rough", skip="-z+y")
                g.stone_band((u - 0.28, -0.2, 3.2), (u + 0.28, 0.02, 3.42), "coping", along="x", skip="+y")
    # gable ends (stone, whitewashed); the door is in the west gable (-x)
    rise = 3.2; ye, xe = (D + 1.0) / 2, (L + 0.8) / 2
    dr = Opening("door", -0.65, 0.65, 0.0, 2.6, door_cell=None)
    for sx, m, ops in ((1, T(X, 0, 0) @ Rz(90), []), (-1, T(-X, 0, 0) @ Rz(-90), [dr])):
        with g.xf(m):
            P.stone_wall(g, -(Y - Tw), Y - Tw, 0.0, Hn, ops, T_=Tw, slot=WW, plinth=True, surrounds=False)
            if ops:
                # moulded door surround, St. Wendel's carving above, the Church's sun on the door
                g.stone_band((-0.85, -0.06, 0.0), (-0.65, 0.04, 2.6), "moulding", along="z", skip="+y-z")
                g.stone_band((0.65, -0.06, 0.0), (0.85, 0.04, 2.6), "moulding", along="z", skip="+y-z")
                g.stone_band((-0.95, -0.07, 2.6), (0.95, 0.04, 2.92), "lintel", along="x", skip="+y")
                g.stone_band((-0.75, -0.03, 2.92), (0.75, 0.02, 3.05), "string_course", along="x", skip="+y")
                g.atlas_quad((-0.6, -0.035, 3.05), (0.6, -0.035, 3.05), (0.6, -0.035, 4.25), (-0.6, -0.035, 4.25), "carving_wendel", facing=(0, -1, 0))
                g.stone_band((-0.72, -0.06, 4.25), (0.72, 0.03, 4.42), "coping", along="x", skip="+y")
                for s in (-1, 1):
                    g.stone_band((s * 0.66 - 0.06, -0.05, 3.05), (s * 0.66 + 0.06, 0.02, 4.25), "lintel", along="z", skip="+y-z+z")
                g.atlas_quad((-0.22, Tw * 0.3 - 0.008, 1.35), (0.22, Tw * 0.3 - 0.008, 1.35), (0.22, Tw * 0.3 - 0.008, 1.79), (-0.22, Tw * 0.3 - 0.008, 1.79), "plaque_ray", facing=(0, -1, 0))
                g.stone_band((-0.9, -0.3, 0.0), (0.9, 0.0, 0.12), "step", along="x", skip="-z+y")
    tv = P.gable_roof(g, xe, ye, Hn, rise, kind="slate")
    for sx, m in ((1, T(X, 0, 0) @ Rz(90)), (-1, T(-X, 0, 0) @ Rz(-90))):
        with g.xf(m):
            P.gable_wall(g, Y, Hn, ye, rise, tv, frame=False, stone_slot=WW, T_=Tw)
    # bell tower at the east end: rubble with quoins to 8.6, open belfry to 10.2, pyramid spire
    tx = L / 2 - 1.2; hw = 1.3
    g.block((tx - hw, -hw, 0.0), (tx + hw, hw, 8.6), "limestone_rough", skip="-z+z")
    for sx_ in (-1, 1):
        for sy_ in (-1, 1):
            g.stone_band((tx + sx_ * hw - (0.4 if sx_ > 0 else -0.02) - 0.0, sy_ * hw - (0.4 if sy_ > 0 else -0.02), Hn),
                         (tx + sx_ * hw + (0.02 if sx_ > 0 else 0.4), sy_ * hw + (0.02 if sy_ > 0 else 0.4), 8.6),
                         "quoin", along="z", skip="-z+z")
    g.stone_band((tx - hw - 0.06, -hw - 0.06, 8.45), (tx + hw + 0.06, hw + 0.06, 8.7), "string_course", along="x")
    for sx_ in (-1, 1):
        for sy_ in (-1, 1):
            g.block((tx + sx_ * (hw - 0.22) - 0.22, sy_ * (hw - 0.22) - 0.22, 8.7), (tx + sx_ * (hw - 0.22) + 0.22, sy_ * (hw - 0.22) + 0.22, 9.95), "limestone_rough", skip="-z+z")
    g.stone_band((tx - hw - 0.04, -hw - 0.04, 9.95), (tx + hw + 0.04, hw + 0.04, 10.2), "lintel", along="x")
    g.atlas_quad((tx - hw + 0.4, -hw + 0.4, 8.72), (tx + hw - 0.4, -hw + 0.4, 8.72), (tx + hw - 0.4, hw - 0.4, 8.72), (tx - hw + 0.4, hw - 0.4, 8.72), "soot", facing=(0, 0, 1))
    g.atlas_quad((tx - hw + 0.4, hw - 0.4, 9.94), (tx + hw - 0.4, hw - 0.4, 9.94), (tx + hw - 0.4, -hw + 0.4, 9.94), (tx - hw + 0.4, -hw + 0.4, 9.94), "soot", facing=(0, 0, -1))
    # bell and its headstock
    g.lathe((tx, 0.0), [(0.0, 9.0), (0.5, 9.02), (0.47, 9.12), (0.36, 9.35), (0.27, 9.7), (0.24, 9.82), (0.0, 9.86)], 14 if g.lod0 else 8, "brass")
    g.beam((tx - hw + 0.3, 0.0, 9.9), (tx + hw - 0.3, 0.0, 9.9), 0.14, 0.12)
    # pyramid spire
    g.cone_rings((tx, 0.0), [(2.1, 10.2), (1.45, 11.2), (0.7, 12.4), (0.0, 13.4)], 4, "slate_roof", a0=math.pi / 4)
    # finial: iron rod and the gilt seven-rayed sun ring
    g.cyl((tx, 0.0), 0.03, 13.3, 14.32, 6, "iron_worn")
    with g.xf(T(tx, 0.0, 14.05)):
        n = 14 if g.lod0 else 8; r = 0.2
        for i in range(n):
            a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
            p0 = (r * math.cos(a0), 0, r * math.sin(a0)); p1 = (r * math.cos(a1), 0, r * math.sin(a1))
            _bar(g, p0, p1, 0.035, "brass")
        for k in range(7):
            a = math.pi / 2 + 2 * math.pi * k / 7
            _bar(g, (0.23 * math.cos(a), 0, 0.23 * math.sin(a)), (0.4 * math.cos(a), 0, 0.4 * math.sin(a)), 0.045, "brass", taper=True)


def _bar(g, p0, p1, w, slot, taper=False):
    """A small square bar (in the xz plane) for metalwork, planar-mapped with a library material."""
    import math
    dx, dz = p1[0] - p0[0], p1[2] - p0[2]
    L = math.hypot(dx, dz); nx, nz = -dz / L * w / 2, dx / L * w / 2
    t = 0.25 if taper else 1.0
    q = [(p0[0] + nx, p0[2] + nz), (p1[0] + nx * t, p1[2] + nz * t), (p1[0] - nx * t, p1[2] - nz * t), (p0[0] - nx, p0[2] - nz)]
    with g.xf(T(0, p0[1] - w / 2, 0)):
        g.extrude(q, w, slot)


@piece
def mill(g):
    """The mill: rubble-stone ground floor on the race, jettied timber upper floor, thatch, and the wheel's
    bearing block on the -y side at (-1.5, 2.5 m) as the old piece had it."""
    house(g, HouseSpec(7, 6, floors=2, roof="thatch", windows=1, door_at=2.0, stone_ground=True, shutters="boards",
                       plaster="plaster_stained"))
    g.damp_h = 0.5                    # on the mill race: wetter
    g.grime_box((-2.1, -4.0, 1.4), (-0.9, -3.0, 2.3), fall=0.4, k=0.3)    # grease and wet below the bearing
    g.block((-2.0, -3.9, 2.35), (-1.0, -3.15, 3.5), "limestone_rough", skip="+y")
    g.stone_band((-2.08, -3.96, 2.25), (-0.92, -3.15, 2.42), "sill", along="x", skip="+y")
    g.beam((-2.0, -3.62, 3.3), (-1.0, -3.62, 3.3), 0.5, 0.25, wood="dark")
    with g.xf(T(-1.5, -3.9, 2.85) @ Rx(90)):
        g.cyl((0, 0), 0.16, -0.02, 0.0, 10, "iron_worn", caps=(False, True))


@piece
def mill_wheel(g):
    """An undershot wheel, 5.8 m across the paddle tips, turning about its local x axis (centre 2.5 m up).
    Two rims of jointed felloes, eight spokes a rim, sixteen paddles, an iron-banded hub and the axle stub (+x)."""
    import math
    g.damp_h = 1.1; g.moss = 0.5          # the lower paddles run in the race
    g.zcuts = [0.3, 0.8, 1.4]; g.grid = 0
    g.grime_sphere((0.3, 0, 2.5), 0.7, k=0.45)   # grease at the hub
    with g.xf(T(0, 0, 2.5) @ Ry(90)):      # local z = world x
        for zr in (-0.45, 0.45):
            n = 16; r = 2.3
            for i in range(n):
                a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
                p0 = (r * math.cos(a0), r * math.sin(a0), zr); p1 = (r * math.cos(a1), r * math.sin(a1), zr)
                am = (a0 + a1) / 2
                g.beam(p0, p1, 0.12, 0.2, up=(math.cos(am), math.sin(am), 0), wood="weathered")
            for k in range(8):
                a = 2 * math.pi * (k + 0.5 * (zr > 0)) / 8 + 0.2
                g.beam((0.33 * math.cos(a), 0.33 * math.sin(a), zr), (2.22 * math.cos(a), 2.22 * math.sin(a), zr), 0.11, 0.11,
                       up=(0, 0, 1), wood="weathered")
        for i in range(16):
            a = 2 * math.pi * i / 16 + 0.1
            rc = 2.6
            c = (rc * math.cos(a), rc * math.sin(a))
            g.beam((c[0], c[1], -0.55), (c[0], c[1], 0.55), 0.05, 0.6, up=(math.cos(a), math.sin(a), 0), wood="weathered")
            if g.lod0:   # a starting bracket from the rim to each paddle
                g.beam((2.3 * math.cos(a - 0.05), 2.3 * math.sin(a - 0.05), 0.0), (2.42 * math.cos(a), 2.42 * math.sin(a), 0.0), 0.06, 0.05, up=(0, 0, 1))
        g.cyl((0, 0), 0.36, -0.55, 0.55, 12, "oak_weathered")
        for zb in (-0.5, 0.42):
            g.cyl((0, 0), 0.38, zb, zb + 0.08, 12, "iron_worn")
        g.cyl((0, 0), 0.12, 0.55, 1.2, 10, "iron_worn", caps=(False, True))
        g.cyl((0, 0), 0.12, -0.55, -0.5, 10, "iron_worn", caps=(True, False))


@piece
def lucky_strike(g):
    """The Lucky Strike: a two-storey tavern whose taproom opens to the street (-y) between four posts, the upper
    floor jettied over it; slate roof, chimney, a bar and barrels inside, and a hanging sign with a gold pick
    (no text) at the front-left corner. Newer, rawer timber at the front: the Diggings' money."""
    L, D = 10.0, 8.0
    X, Y = L / 2 + 0.15, D / 2 + 0.15
    pl = "plaster_stained"
    g.big_zcuts += [2 * FH - 0.45]
    g.grime_box((-X, -Y - 0.3, FH - 0.5), (X, -Y + 0.4, FH), fall=0.5, k=0.3)   # smoke and lamp soot under the jetty
    for f in range(2):
        z0, z1 = f * FH, (f + 1) * FH
        with g.xf(T(0, Y, 0) @ Rz(180)):
            ops = [window(-2.5, z0 + 1.05, f == 1, shutters="paint_red")]
            P.frame_wall(g, -X, X, z0, z1, ops, plaster=pl, plinth_h=0.35 if f == 0 else 0.0)
        for m in (T(X, 0, 0) @ Rz(90), T(-X, 0, 0) @ Rz(-90)):
            with g.xf(m):
                P.frame_wall(g, -(Y - WT) - (0.0 if f == 0 else 0.0), Y - WT, z0, z1, [window(-1.0, z0 + 1.1, f == 1, w=0.6, h=0.8, shutters="paint_red")] if f == 1 else [],
                             plaster=pl, posts=(False, False), braces=False, plinth_h=0.35 if f == 0 else 0.0)
    # upper front wall, jettied 0.3 m over the open taproom, on a carved bressummer
    with g.xf(T(0, -(Y + 0.3), 0)):
        P.frame_wall(g, -X, X, FH, 2 * FH, [window(x, FH + 1.0, True, shutters="paint_red") for x in (-3.0, 0.0, 3.0)],
                     plaster=pl, sole_band="carved_rope", close=True)
    g.beam((-X + 0.12, -(Y + 0.3), FH - 0.1), (-X + 0.12, -(Y - WT), FH - 0.1), 0.24, 0.2)
    g.beam((X - 0.12, -(Y + 0.3), FH - 0.1), (X - 0.12, -(Y - WT), FH - 0.1), 0.24, 0.2)
    # side walls of the upper floor reach the jetty: fill the short return
    for sx in (-1, 1):
        with g.xf(T(sx * X, 0, 0) @ Rz(90 * sx)):
            u0, u1 = (-(Y + 0.3) + WT, -(Y - WT)) if sx > 0 else ((Y - WT), (Y + 0.3) - WT)
            P.frame_wall(g, min(u0, u1), max(u0, u1), FH, 2 * FH, (), plaster=pl, posts=(False, False), braces=False, rail=True)
    # posts of the open front, on stone pads, and the beam they carry
    for x in (-4.6, -1.6, 1.6, 4.6):
        g.stone_band((x - 0.25, -Y - 0.1, 0.0), (x + 0.25, -Y + 0.4, 0.18), "sill_thin", along="x", skip="-z")
        g.beam((x, -Y + 0.15, 0.18), (x, -Y + 0.15, FH - 0.25), 0.3, 0.3, up=(0, 1, 0), wood="raw")
        if g.lod0:
            for s in (-1, 1):
                if abs(x + s * 0.6) < 5.0:
                    g.beam((x + s * 0.12, -Y + 0.15, 2.25), (x + s * 0.65, -Y + 0.15, FH - 0.27), 0.12, 0.14, up=(0, 1, 0), wood="raw")
    g.beam((-X, -Y + 0.15, FH - 0.13), (X, -Y + 0.15, FH - 0.13), 0.3, 0.26, wood="raw")
    # rails across the outer bays, the entrance between the middle posts
    for a, b in ((-4.45, -1.75), (1.75, 4.45)):
        g.beam((a, -Y + 0.15, 0.95), (b, -Y + 0.15, 0.95), 0.1, 0.12, wood="raw")
        if g.lod0:
            for k in range(1, 6):
                x = a + (b - a) * k / 6
                g.beam((x, -Y + 0.15, 0.18), (x, -Y + 0.15, 0.89), 0.06, 0.06, up=(0, 1, 0), wood="raw")
    # floor and ceiling of the taproom
    g.boards((-X + WT, -Y, 0.06), (X - WT, -Y, 0.06), (X - WT, Y - WT, 0.06), (-X + WT, Y - WT, 0.06), band="boards_weathered", vertical=False, facing=(0, 0, 1))
    g.boards((-X + WT, -Y, FH - 0.26), (X - WT, -Y, FH - 0.26), (X - WT, Y - WT, FH - 0.26), (-X + WT, Y - WT, FH - 0.26), band="boards_weathered", vertical=False, facing=(0, 0, -1))
    if g.lod0:
        for x in (-3.0, 0.0, 3.0):
            g.beam((x, -Y + 0.3, FH - 0.36), (x, Y - WT, FH - 0.36), 0.2, 0.2, wood="dark")
    # bar, shelf and barrels
    g.boards((-3.0, 3.3, 0.06), (3.0, 3.3, 0.06), (3.0, 3.3, 0.95), (-3.0, 3.3, 0.95), band="boards_oak_new", vertical=False, facing=(0, -1, 0))
    g.trim_block((-3.2, 3.0, 0.95), (3.2, 3.6, 1.03), "boards_oak_new")
    for i in range(3):
        bx = -3.5 + i * 2.3 + 0.55
        g.lathe((bx, 3.75), [(0.0, 0.06), (0.27, 0.06), (0.32, 0.3), (0.34, 0.45), (0.32, 0.6), (0.27, 0.84), (0.0, 0.84)], 12, "oak_weathered")
        if g.lod0:
            for zb in (0.18, 0.7):
                g.cyl((bx, 3.75), 0.335 if zb < 0.4 else 0.31, zb, zb + 0.04, 12, "iron_worn", caps=(False, False))
    # roof and gables
    ye, xe = (D + 1.2) / 2, (L + 0.8) / 2
    tv = P.gable_roof(g, xe, ye, 2 * FH, 3.6, kind="slate")
    for m in (T(X, 0, 0) @ Rz(90), T(-X, 0, 0) @ Rz(-90)):
        with g.xf(m):
            P.gable_wall(g, Y, 2 * FH, ye, 3.6, tv, plaster=pl)
    P.chimney(g, 3.0, 2.0, 5.0, roof_z=P.roof_profile_z(2.0, ye, 2 * FH, 3.6, tv) + tv)
    # hanging sign: wrought-iron bracket out past the front-left corner, board with the gold pick
    g.block((-X - 1.15, -4.04, 3.27), (-X + 0.05, -3.98, 3.33), "iron_worn")
    g.block((-X - 0.05, -4.04, 2.75), (-X + 0.05, -3.98, 3.33), "iron_worn")
    if g.lod0:
        _bar(g, (-X - 0.05, -4.01, 2.8), (-X - 0.75, -4.01, 3.28), 0.04, "iron_worn")
        for x in (-6.2, -5.4):
            g.block((x - 0.01, -4.02, 3.12), (x + 0.01, -4.0, 3.27), "iron_worn")
    g.atlas_slab((-6.25, -4.04, 2.42), (-5.35, -3.98, 3.12), "sign_pick", edge_band="strip_weathered")


@piece
def assay_house(g):
    """The assay house: a squat rubble-stone strongroom with dressed quoins, a slate roof, small barred side
    windows (no front windows, as before), a strapped oak door and a brass balance hung over it."""
    info = house(g, HouseSpec(6, 6, floors=1, roof="slate", windows=1, door_at=0.0, stone_ground=True, lit=False,
                              side_windows=1, side_bars=True, gable_frame=False, quoins="quoin"))
    # the balance over the door: iron bracket, brass beam and pans on chains
    y = -3.42
    g.block((-0.04, y - 0.04, 2.6), (0.04, -3.15, 3.55), "iron_worn")
    g.block((-0.55, y - 0.03, 3.18), (0.55, y + 0.03, 3.24), "brass")
    g.block((-0.03, y - 0.03, 3.24), (0.03, y + 0.03, 3.45), "brass")
    for x in (-0.48, 0.48):
        if g.lod0:
            g.block((x - 0.008, y - 0.008, 2.98), (x + 0.008, y + 0.008, 3.18), "iron_worn")
        g.cyl((x, y), 0.12, 2.9, 2.98, 10, "brass", r1=0.2)


@piece
def counting_house(g):
    """House Fennimore's counting-house: a prosperous rubble ground floor with rough quoins, a close-studded jettied
    upper floor, slate roof, purple-painted door and shutters, a porch, and Fennimore's banner (gold scales on
    purple) hung from an iron rod on the upper front."""
    house(g, HouseSpec(9, 7, floors=2, roof="slate", windows=3, door_at=0.0, chimney_at=-3.0, stone_ground=True,
                       shutters="paint_purple", door_cell="paint_purple", close_upper=True, plate_band="carved_dentil"))
    with g.xf(T(0, -4.55, 0)):
        porch_at(g)
    yb = -3.97
    g.block((3.08, yb - 0.25, 5.55), (4.12, yb - 0.21, 5.59), "iron_worn")
    for x in (3.12, 4.08):
        g.block((x - 0.02, yb - 0.25, 5.5), (x + 0.02, -3.9, 5.6), "iron_worn")
    banner(g, 3.15, 4.05, 3.7, 5.55, yb - 0.23, "banner_fennimore", folds=2, depth=0.04)


@piece
def guildhall(g):
    """The Deepdelve Compact's guildhall: a broad hall with a rubble ground floor and rough quoins, a jettied
    timber-framed upper floor under a dentil cornice, slate roof, chimney, a porch, and the Compact's plaque
    (crossed picks under a three-peaked mountain, grey on black) over the door."""
    house(g, HouseSpec(11, 8, floors=2, roof="slate", windows=4, door_at=0.0, chimney_at=4.0, stone_ground=True,
                       shutters="boards", plate_band="carved_dentil"))
    with g.xf(T(0, -5.0, 0)):
        porch_at(g)
    y = -4.43
    g.atlas_slab((-0.55, y - 0.06, 3.3), (0.55, y, 4.4), "plaque_compact", edge_band="strip_weathered")
