"""Building parts for the Town set: timber-framed and stone walls with windows and doors, gable roofs (slate and
thatch), gables, chimneys, porches, jetties. Everything is built in a local frame and placed with Geo.xf().

Wall frame convention: local x runs along the wall (u), the outer face is the plane y = 0 and the wall goes inward to
y = T; z is up. A wall facing -y in the building uses the identity frame moved to (0, -Y, 0).
"""
import math
from townlib import Rz, Rx, Ry, T, band_m, Vector

FH = 3.0            # storey height (old kit)
WT = 0.30           # wall thickness (old kit)


class Opening:
    def __init__(self, kind, u0, u1, z0, z1, lit=False, shutters=None, door_cell=None, glow=True):
        self.kind, self.u0, self.u1, self.z0, self.z1 = kind, u0, u1, z0, z1
        self.lit = lit                  # glass glows (town_glow) or is dark (town_detail glass_dark)
        self.shutters = shutters        # atlas cell for painted shutters, 'boards' for bare boards, None for none
        self.door_cell = door_cell      # atlas cell for a painted door, None for bare boards


def window(u, z0, lit, w=0.75, h=0.95, shutters="boards"):
    return Opening("window", u - w / 2, u + w / 2, z0, z0 + h, lit=lit, shutters=shutters)


def door(u, w=1.05, h=2.05, cell=None, z0=0.0):
    return Opening("door", u - w / 2, u + w / 2, z0, z0 + h, door_cell=cell)


# =========================================================================================================== infill

def _cells(u0, u1, z0, z1, openings):
    """Rectangles covering u0..u1 x z0..z1 minus the openings (grid cut at the openings' edges)."""
    us = sorted({u0, u1} | {o.u0 for o in openings} | {o.u1 for o in openings})
    zs = sorted({z0, z1} | {o.z0 for o in openings} | {o.z1 for o in openings})
    us = [u for u in us if u0 <= u <= u1]; zs = [z for z in zs if z0 <= z <= z1]
    out = []
    for i in range(len(us) - 1):
        for j in range(len(zs) - 1):
            cu = (us[i] + us[i + 1]) / 2; cz = (zs[j] + zs[j + 1]) / 2
            if any(o.u0 < cu < o.u1 and o.z0 < cz < o.z1 for o in openings):
                continue
            out.append((us[i], us[i + 1], zs[j], zs[j + 1]))
    return out


def infill(g, u0, u1, z0, z1, openings, slot, y_front, y_back, off=None):
    """Front and back faces of a wall's infill (plaster or stone) with holes for the openings."""
    off = off or (g.r(2), 0.0)   # V stays at the ground: whitewash has its damp band at V = 0
    for a, b, c, d in _cells(u0, u1, z0, z1, openings):
        g.quad((a, y_front, c), (b, y_front, c), (b, y_front, d), (a, y_front, d), slot, facing=(0, -1, 0), off=off)
        if y_back is not None:
            g.quad((a, y_back, c), (b, y_back, c), (b, y_back, d), (a, y_back, d), slot, facing=(0, 1, 0), off=off)


# =========================================================================================================== fills

def opening_wear(g, o, sill_top):
    """Grime round a door (hands, boots, drips off the head) and dirt washed down the wall from a window sill.
    Local wall frame: outer face at y ~ 0, the wall going in to +y."""
    if o.kind == "door":
        g.grime_box((o.u0 - 0.12, -0.15, o.z0), (o.u1 + 0.12, 0.06, o.z1 + 0.12), fall=0.3, k=0.4)
    else:
        g.grime_streak((o.u0 - 0.04, -0.15, sill_top - 0.95), (o.u1 + 0.04, 0.06, sill_top), fall=0.1, k=0.7)


def glass(g, o, y):
    if getattr(o, "bars", False):   # iron bars in front of the glass
        n = max(2, int((o.u1 - o.u0) / 0.14))
        for i in range(1, n):
            u = o.u0 + (o.u1 - o.u0) * i / n
            g.block((u - 0.012, y - 0.07, o.z0), (u + 0.012, y - 0.045, o.z1), "iron_worn")
        g.block((o.u0, y - 0.075, (o.z0 + o.z1) / 2 - 0.02), (o.u1, y - 0.04, (o.z0 + o.z1) / 2 + 0.02), "iron_worn")
    if o.lit:
        g.atlas_quad((o.u0, y, o.z0), (o.u1, y, o.z0), (o.u1, y, o.z1), (o.u0, y, o.z1), "glass_lit", "town_glow", facing=(0, -1, 0))
    else:
        g.atlas_quad((o.u0, y, o.z0), (o.u1, y, o.z0), (o.u1, y, o.z1), (o.u0, y, o.z1), "glass_dark", facing=(0, -1, 0))
    g.atlas_quad((o.u1, y + 0.01, o.z0), (o.u0, y + 0.01, o.z0), (o.u0, y + 0.01, o.z1), (o.u1, y + 0.01, o.z1), "glass_dark", facing=(0, 1, 0))


def shutters(g, o, angle=42.0, thick=0.035):
    lw = (o.u1 - o.u0) / 2 + 0.02
    zb, zt = o.z0 - 0.01, o.z1 + 0.01
    for side in (-1, 1):
        hinge = o.u0 - 0.01 if side < 0 else o.u1 + 0.01
        with g.xf(T(hinge, -0.005, 0) @ Rz(-side * angle)):
            x0, x1 = (-lw, 0) if side < 0 else (0, lw)
            if o.shutters == "boards":
                g.boards((x0, -thick, zb), (x1, -thick, zb), (x1, -thick, zt), (x0, -thick, zt), facing=(0, -1, 0))
                g.boards((x1, 0, zb), (x0, 0, zb), (x0, 0, zt), (x1, 0, zt), facing=(0, 1, 0))
                g.trim_block((x0, -thick, zb), (x1, 0, zt), "strip_weathered", skip="-y+y")
            else:
                g.atlas_slab((x0, -thick, zb), (x1, 0, zt), o.shutters)
            if g.lod0:   # two ledges across the back of each leaf
                for zz in (zb + 0.18, zt - 0.18):
                    g.beam((x0 + 0.03, -thick - 0.02, zz), (x1 - 0.03, -thick - 0.02, zz), 0.02, 0.07, wood="weathered", ends=False)


def door_leaf(g, o, y, thick=0.06):
    """Boarded door (or a painted one) with strap hinges and a ring pull; hinged on the u0 side."""
    lo = (o.u0, y, o.z0); hi = (o.u1, y + thick, o.z1)
    if o.door_cell:
        g.atlas_slab(lo, hi, o.door_cell)
    else:
        g.boards((o.u0, y, o.z0), (o.u1, y, o.z0), (o.u1, y, o.z1), (o.u0, y, o.z1), band="boards_weathered", facing=(0, -1, 0))
        g.boards((o.u1, y + thick, o.z0), (o.u0, y + thick, o.z0), (o.u0, y + thick, o.z1), (o.u1, y + thick, o.z1), band="boards_weathered", facing=(0, 1, 0))
    if g.lod0:
        w = o.u1 - o.u0
        for zz in (o.z0 + 0.35, o.z1 - 0.40):
            g.block((o.u0 + 0.03, y - 0.012, zz), (o.u0 + 0.72 * w, y, zz + 0.055), "iron_worn", skip="+y")
            g.block((o.u0 + 0.72 * w - 0.05, y - 0.014, zz - 0.02), (o.u0 + 0.72 * w + 0.02, y, zz + 0.075), "iron_worn", skip="+y")
        cx = o.u1 - 0.16; cz = o.z0 + 1.0
        with g.xf(T(cx, y - 0.005, cz) @ Rx(90)):
            g.cyl((0, 0), 0.07, 0.0, 0.012, 8, "iron_worn", caps=(False, True))
            g.cyl((0, 0), 0.05, 0.0, 0.018, 8, "iron_worn", caps=(False, True))


# =========================================================================================================== walls

def frame_wall(g, u0, u1, z0, z1, openings=(), T_=WT, posts=(True, True), plaster="plaster_clean", wood="weathered",
               braces=True, rail=True, sole_band=None, plate_band=None, stud_gap=1.15, back=True, close=False,
               sole=True, plate=True, plinth_h=0.0):
    """A timber-framed wall: sole plate, wall plate, end posts, jambs around openings, studs, a mid rail and down
    braces in the end panels; plaster infill recessed 3.5 cm behind the timbers. close=True: close studding."""
    pw, jw, sw = 0.22, 0.16, 0.15        # post, jamb and stud widths (on the face)
    sh, ph = 0.18, 0.20                  # sole and plate heights
    zb = z0 + plinth_h                   # a stone sill wall under the frame
    zs, zp = zb + (sh if sole else 0), z1 - (ph if plate else 0)
    rail_z = zb + (z1 - zb) * 0.56
    rh = 0.15
    doors = [o for o in openings if o.kind == "door"]
    wins = [o for o in openings if o.kind == "window"]

    # --- sole plate (cut at doors) and wall plate
    def hrun(a, b, z, h, band=None):
        if b - a > 0.02:
            g.beam((a, T_ / 2, z + h / 2), (b, T_ / 2, z + h / 2), T_, h, wood=wood,
                   front=((0, -1, 0), band) if band else None)
    if sole:
        cuts = sorted((o.u0 - jw, o.u1 + jw) for o in doors)
        a = u0
        for c0, c1 in cuts:
            hrun(a, c0, zb, sh, sole_band); a = c1
        hrun(a, u1, zb, sh, sole_band)
    if plinth_h > 0:
        a = u0 - (0.03 if posts[0] else 0)
        for c0, c1 in sorted((o.u0 - jw, o.u1 + jw) for o in doors) + [(u1 + (0.03 if posts[1] else 0), None)]:
            if c0 - a > 0.02:
                g.stone_band((a, -0.03, z0), (c0, T_ - 0.01, zb), "plinth", along="x", skip="-z")
            if c1 is not None:
                a = c1
    if plate:
        hrun(u0, u1, z1 - ph, ph, plate_band)

    # --- vertical members: (left, right, bottom, top)
    verts = []
    if posts[0]:
        verts.append((u0, u0 + pw, zs, zp))
    if posts[1]:
        verts.append((u1 - pw, u1, zs, zp))
    for o in openings:
        bot = z0 if o.kind == "door" else zs
        verts.append((o.u0 - jw, o.u0, bot, zp)); verts.append((o.u1, o.u1 + jw, bot, zp))
    verts.sort()
    # studs in the gaps
    edges = [u0] + [v for m in verts for v in (m[0], m[1])] + [u1]
    filled = list(verts)
    occupied = sorted([(m[0], m[1]) for m in verts])
    gaps = []
    a = u0 if not posts[0] else u0 + pw
    for m0, m1 in occupied:
        if m0 > a + 0.01:
            gaps.append((a, m0))
        a = max(a, m1)
    end = u1 if not posts[1] else u1 - pw
    if end > a + 0.01:
        gaps.append((a, end))
    gap_max = 0.55 if close else stud_gap
    studs = []
    for a, b in gaps:
        if any(o.u0 - 0.01 <= (a + b) / 2 <= o.u1 + 0.01 for o in openings):
            continue
        n = int((b - a) // (gap_max + sw))
        for i in range(n):
            c = a + (b - a) * (i + 1) / (n + 1)
            studs.append((c - sw / 2, c + sw / 2))
    # rail segments: between every pair of neighbouring vertical members, except across windows/doors
    allv = sorted([(m[0], m[1]) for m in verts] + studs)
    if rail:
        bounds = [u0 if not posts[0] else None] + [None]
        segs = []
        prev = u0
        for m0, m1 in sorted((m[0], m[1]) for m in verts):   # rails run through studs (studs are cut)
            if m0 > prev + 0.02:
                segs.append((prev, m0))
            prev = max(prev, m1)
        if u1 > prev + 0.02:
            segs.append((prev, u1))
        for a, b in segs:
            c = (a + b) / 2
            if any(o.u0 - 0.2 < c < o.u1 + 0.2 and o.z0 - 0.2 < rail_z < o.z1 + 0.25 for o in openings):
                continue
            g.beam((a, T_ / 2, rail_z), (b, T_ / 2, rail_z), T_ - 0.01, rh, wood=wood)
    # posts and jambs: full height
    for m0, m1, bot, top in verts:
        g.beam(((m0 + m1) / 2, T_ / 2, bot), ((m0 + m1) / 2, T_ / 2, top), m1 - m0, T_, up=(0, 1, 0), wood=wood)
    # studs: split at the rail
    for m0, m1 in (studs if g.lod0 else []):   # LOD1 keeps posts, jambs and rails only
        c = (m0 + m1) / 2
        if rail:
            g.beam((c, T_ / 2 + 0.005, zs), (c, T_ / 2 + 0.005, rail_z - rh / 2), sw, T_ - 0.01, up=(0, 1, 0), wood=wood)
            g.beam((c, T_ / 2 + 0.005, rail_z + rh / 2), (c, T_ / 2 + 0.005, zp), sw, T_ - 0.01, up=(0, 1, 0), wood=wood)
        else:
            g.beam((c, T_ / 2 + 0.005, zs), (c, T_ / 2 + 0.005, zp), sw, T_ - 0.01, up=(0, 1, 0), wood=wood)
    # window heads and sills, door heads
    for o in openings:
        if o.z1 < zp - 0.05:
            g.beam((o.u0, T_ / 2 + 0.004, o.z1 + 0.08), (o.u1, T_ / 2 + 0.004, o.z1 + 0.08), T_ - 0.008, 0.16, wood=wood)
        if o.kind == "window" and o.z0 > zs + 0.05:
            g.beam((o.u0, T_ / 2 + 0.004, o.z0 - 0.08), (o.u1, T_ / 2 + 0.004, o.z0 - 0.08), T_ - 0.008, 0.16, wood=wood)
            if g.lod0:   # a projecting drip sill
                g.beam((o.u0 - 0.08, -0.03, o.z0 - 0.02), (o.u1 + 0.08, -0.03, o.z0 - 0.02), 0.09, 0.05, wood=wood)
        # short studs above and below wide openings keep the panels honest
    # braces in the end panels (upper tier, down from the post head)
    if braces:
        for side in (0, 1):
            if not posts[side]:
                continue
            if side == 0:
                p_in = u0 + pw
                nxt = min([m0 for m0, m1 in allv if m0 > p_in + 0.05] + [u1])
            else:
                p_in = u1 - pw
                nxt = max([m1 for m0, m1 in allv if m1 < p_in - 0.05] + [u0])
            span = abs(nxt - p_in)
            if span < 0.7:
                continue
            ztop = zp; zbot = rail_z + rh / 2 if rail else zs
            if any(min(p_in, nxt) < o.u1 and max(p_in, nxt) > o.u0 and o.z1 > zbot for o in openings):
                continue
            g.beam((p_in, T_ / 2 + 0.008, ztop - 0.05), (nxt, T_ / 2 + 0.008, zbot + 0.05), 0.14, T_ - 0.016, up=(0, 1, 0), wood=wood)
    # infill and fills
    infill(g, u0, u1, zb, z1, list(openings), plaster, 0.035, (T_ - 0.02) if back else None)
    for o in openings:
        opening_wear(g, o, o.z0 - 0.1)
    for o in openings:
        if o.kind == "window":
            glass(g, o, T_ * 0.45)
            if o.u1 - o.u0 > 0.65 and g.lod0:
                g.beam(((o.u0 + o.u1) / 2, T_ * 0.45 - 0.04, o.z0), ((o.u0 + o.u1) / 2, T_ * 0.45 - 0.04, o.z1), 0.06, 0.08, up=(0, 1, 0), wood=wood)
            if o.shutters:
                shutters(g, o)
        else:
            door_leaf(g, o, T_ * 0.35)


def stone_wall(g, u0, u1, z0, z1, openings=(), T_=WT, slot="limestone_rough", quoins=(False, False), plinth=True,
               top=False, ends=(False, False), surrounds=True, back=True, quoin_band="quoin_rough"):
    """A rubble wall with dressed-stone quoins, plinth, lintels, sills and jambs."""
    for o in openings:
        opening_wear(g, o, o.z0 - 0.13)
    infill(g, u0, u1, z0, z1, list(openings), slot, 0.0, T_ if back else None)
    off = (g.r(2), 0.0)
    for o in openings:   # reveals
        g.quad((o.u0, 0, o.z0), (o.u0, T_, o.z0), (o.u0, T_, o.z1), (o.u0, 0, o.z1), slot, facing=(1, 0, 0), off=off)
        g.quad((o.u1, T_, o.z0), (o.u1, 0, o.z0), (o.u1, 0, o.z1), (o.u1, T_, o.z1), slot, facing=(-1, 0, 0), off=off)
        g.quad((o.u0, 0, o.z1), (o.u1, 0, o.z1), (o.u1, T_, o.z1), (o.u0, T_, o.z1), slot, facing=(0, 0, -1), off=off)
        if o.kind == "window":
            g.quad((o.u0, T_, o.z0), (o.u1, T_, o.z0), (o.u1, 0, o.z0), (o.u0, 0, o.z0), slot, facing=(0, 0, 1), off=off)
    if top:
        g.quad((u0, 0, z1), (u1, 0, z1), (u1, T_, z1), (u0, T_, z1), slot, facing=(0, 0, 1), off=off)
    for i, e in enumerate(ends):
        if e:
            u = u0 if i == 0 else u1
            g.quad((u, 0, z0), (u, T_, z0), (u, T_, z1), (u, 0, z1), slot, facing=(-1 if i == 0 else 1, 0, 0), off=off)
    pz = z0
    if plinth:
        cuts = sorted((o.u0, o.u1) for o in openings if o.kind == "door")
        a = u0 - (0.04 if quoins[0] else 0)
        for c0, c1 in cuts + [(u1 + (0.04 if quoins[1] else 0), None)]:
            if c0 - a > 0.05:
                g.stone_band((a, -0.04, z0), (c0, T_, z0 + 0.375), "plinth", along="x", skip="-z+y")
            if c1 is not None:
                a = c1
        pz = z0 + 0.375
    for i, q in enumerate(quoins):
        if q:
            if i == 0:
                g.stone_band((u0 - 0.025, -0.025, pz), (u0 + 0.42, max(0.42, T_), z1), quoin_band, along="z", skip="-z+z+y+x")
            else:
                g.stone_band((u1 - 0.42, -0.025, pz), (u1 + 0.025, max(0.42, T_), z1), quoin_band, along="z", skip="-z+z+y-x")
    if surrounds:
        for o in openings:
            g.stone_band((o.u0 - 0.18, -0.03, o.z1), (o.u1 + 0.18, 0.02, o.z1 + 0.3), "lintel", along="x", skip="+y")
            if o.kind == "window":
                g.stone_band((o.u0 - 0.1, -0.07, o.z0 - 0.12), (o.u1 + 0.1, 0.06, o.z0), "sill", along="x", skip="+y")
            if g.lod0:
                for u in ((o.u0 - 0.16, o.u0), (o.u1, o.u1 + 0.16)):
                    g.stone_band((u[0], -0.02, o.z0 if o.kind == "window" else pz), (u[1], 0.02, o.z1), "lintel", along="z", skip="+y-z+z")
    for o in openings:
        if o.kind == "window":
            glass(g, o, T_ * 0.4)
            g.beam(((o.u0 + o.u1) / 2, T_ * 0.4 - 0.04, o.z0), ((o.u0 + o.u1) / 2, T_ * 0.4 - 0.04, o.z1), 0.06, 0.08, up=(0, 1, 0))
            if o.shutters:
                shutters(g, o)
        else:
            door_leaf(g, o, T_ * 0.3)
            # timber door frame in the stone reveal
            g.beam((o.u0 + 0.05, T_ * 0.3 - 0.03, o.z0), (o.u0 + 0.05, T_ * 0.3 - 0.03, o.z1), 0.1, 0.14, up=(0, 1, 0))
            g.beam((o.u1 - 0.05, T_ * 0.3 - 0.03, o.z0), (o.u1 - 0.05, T_ * 0.3 - 0.03, o.z1), 0.1, 0.14, up=(0, 1, 0))
            g.beam((o.u0, T_ * 0.3 - 0.03, o.z1 - 0.05), (o.u1, T_ * 0.3 - 0.03, o.z1 - 0.05), 0.14, 0.1)


# =========================================================================================================== roofs

def roof_profile_z(y, ye, H, rise, tv):
    """Underside height of a gable roof at distance |y| from the ridge."""
    return H + (rise - tv) * (1 - abs(y) / ye)


def gable_roof(g, xe, ye, H, rise, kind="slate", t=None, verge=True, barge=True, ridge=True, eave_fascia=True,
               x_ends=(True, True)):
    """A gable roof along x: eave bottom at z = H, ridge top at H + rise, x from -xe to xe, eaves at y = +-ye."""
    t = t if t is not None else (0.10 if kind == "slate" else 0.46)
    if kind == "thatch":
        rise = rise - 0.26          # the ridge layer and roll sit on top: keep the overall height
    alpha = math.atan2(rise, ye)
    tv = t / math.cos(alpha)
    Zr = H + rise
    for s in (-1, 1):   # dirt and drips on the wall tops under the eaves
        g.grime_streak((-xe, s * (ye - 1.4), H - 1.0), (xe, s * ye, H - 0.12), fall=0.1, k=0.45)
    slot = "slate_roof" if kind == "slate" else "thatch"
    for s in (-1, 1):
        # profile in (y, z): top from eave to ridge, then the underside back to the eave
        if kind == "slate":
            prof = [(s * ye, H + tv, 0.0), (0.0, Zr, 0.0), (0.0, Zr - tv, 0.0), (s * ye, H, 0.0)]
        else:
            # thatch: the eave is cut back underneath and rounded; the verge slopes in toward the bottom
            prof = [(s * ye, H + tv, 0.0), (0.0, Zr, 0.0), (0.0, Zr - tv, 0.32),
                    (s * (ye - 0.28), H + 0.02 + 0.28 * math.tan(alpha), 0.32), (s * (ye - 0.05), H, 0.22),
                    (s * (ye + 0.01), H + tv * 0.45, 0.08)]
        n = len(prof)
        A = [g.W((-xe + p[2], p[0], p[1])) for p in prof]
        B = [g.W((xe - p[2], p[0], p[1])) for p in prof]
        cen = g.W((0, s * ye * 0.5, H + rise * 0.4))
        eave_top = g.W((0, s * ye, H + tv))
        for i in range(n):
            j = (i + 1) % n
            if i == 1 and j == 2:
                continue            # the ridge plane (hidden, the two slopes meet there)
            if i == 0:   # top surface: V from the eave up the slope
                g.face([A[0], B[0], B[1], A[1]], slot, out=cen, vorigin=eave_top)
            elif kind == "slate" and i == 2:
                g.face([A[i], B[i], B[j], A[j]], "trim_timber", out=cen)     # soffit, rafters' underside
            else:
                g.face([A[i], B[i], B[j], A[j]], slot, out=cen, vorigin=eave_top)
        if x_ends[0]:
            g.face(list(A), slot, out=("dir", g.Wd((-1, 0, 0))))
        if x_ends[1]:
            g.face(list(B), slot, out=("dir", g.Wd((1, 0, 0))))
        if kind == "slate":
            if barge:
                for xs in (-1, 1):
                    if not x_ends[0 if xs < 0 else 1]:
                        continue
                    x = xs * (xe - 0.03)
                    g.beam((x, s * ye, H - 0.11), (x, 0, Zr - tv - 0.11), 0.05, 0.24, up=(0, 0, 1), wood="weathered",
                           front=((xs, 0, 0), "carved_chip") if g.lod0 else None)
            if eave_fascia:
                g.beam((-xe, s * (ye - 0.02), H - 0.06), (xe, s * (ye - 0.02), H - 0.06), 0.04, 0.16, wood="weathered")
    if ridge:
        if kind == "slate":
            # ridge cap: a shallow inverted V of dressed stone along the ridge
            w, hcap = 0.22, 0.09
            for s in (-1, 1):
                pts = [(-xe, 0.0, Zr + 0.015), (xe, 0.0, Zr + 0.015), (xe, s * w, Zr - w * math.tan(alpha) + 0.015), (-xe, s * w, Zr - w * math.tan(alpha) + 0.015)]
                v0, v1 = band_m("trim_stone", "coping")
                P = [g.W(p) for p in pts]
                g.face(P, "trim_stone", uvs=[(0, v1), (2 * xe, v1), (2 * xe, v0 + 0.1), (0, v0 + 0.1)], out=("dir", g.Wd((0, s, 1))))
            for xs in (-1, 1):
                P = [g.W((xs * xe, -w, Zr - w * math.tan(alpha) + 0.015)), g.W((xs * xe, w, Zr - w * math.tan(alpha) + 0.015)), g.W((xs * xe, 0, Zr + 0.015))]
                g.face(P, "trim_stone", out=("dir", g.Wd((xs, 0, 0))))
        else:
            # block-cut ridge: a thicker layer over the top of each slope, a rounded roll, two liggers
            dw = 0.95; th = 0.12
            for s in (-1, 1):
                y1 = s * dw; z1 = Zr - dw * math.tan(alpha)
                top0 = (0, Zr + th); top1 = (y1, z1 + th)
                pts = [(-xe + 0.05, 0, Zr + th), (xe - 0.05, 0, Zr + th), (xe - 0.05, y1, z1 + th), (-xe + 0.05, y1, z1 + th)]
                g.face([g.W(p) for p in pts], "thatch", out=("dir", g.Wd((0, s, 1))), vorigin=g.W((0, y1, z1)))
                # the cut lower edge
                e = [(-xe + 0.05, y1, z1 + th), (xe - 0.05, y1, z1 + th), (xe - 0.05, y1 * 1.03, z1 - 0.01), (-xe + 0.05, y1 * 1.03, z1 - 0.01)]
                g.face([g.W(p) for p in e], "thatch", out=("dir", g.Wd((0, s, -0.3))))
                for xs in (-1, 1):
                    P = [g.W((xs * (xe - 0.05), 0, Zr + th)), g.W((xs * (xe - 0.05), y1, z1 + th)), g.W((xs * (xe - 0.05), y1 * 1.03, z1 - 0.01)), g.W((xs * (xe - 0.05), 0, Zr - 0.05))]
                    g.face(P, "thatch", out=("dir", g.Wd((xs, 0, 0))))
                if g.lod0:
                    for k in (0.45, 0.8):
                        yy = y1 * k; zz = Zr - abs(yy) * math.tan(alpha) + th + 0.015
                        g.beam((-xe + 0.1, yy, zz), (xe - 0.1, yy, zz), 0.03, 0.03, wood="weathered", ends=False)
            # roll
            r = 0.2; segs = 7
            ring = [(r * math.cos(math.pi * i / (segs - 1)), Zr + th - 0.06 + r * math.sin(math.pi * i / (segs - 1))) for i in range(segs)]
            for i in range(segs - 1):
                (ya, za), (yb, zb) = ring[i], ring[i + 1]
                P = [g.W((-xe + 0.08, ya, za)), g.W((xe - 0.08, ya, za)), g.W((xe - 0.08, yb, zb)), g.W((-xe + 0.08, yb, zb))]
                g.face(P, "thatch", out=g.W((0, 0, Zr + th - 0.06)))
            for xs in (-1, 1):
                g.face([g.W((xs * (xe - 0.08), y, z)) for y, z in ring], "thatch", out=("dir", g.Wd((xs, 0, 0))))
    return tv


def gable_wall(g, Yh, H, ye, rise, tv, frame=True, plaster="plaster_clean", T_=WT, stone_slot="limestone_rough",
               wood="weathered"):
    """The triangle (pentagon) above a side wall, in the side wall's local frame (u along the building's y).
    Its top follows the roof's underside."""
    zt = roof_profile_z(Yh, ye, H, rise, tv) - 0.02
    zap = roof_profile_z(0, ye, H, rise, tv) - 0.02
    poly = [(-Yh, H), (Yh, H), (Yh, zt), (0, zap), (-Yh, zt)]
    if frame:
        g.poly([(x, 0.035, z) for x, z in poly], plaster, facing=(0, -1, 0))
        g.poly([(x, T_ - 0.02, z) for x, z in poly], plaster, facing=(0, 1, 0))
        # collar, king post, rafters, and two struts
        zc = H + (zap - H) * 0.45
        uc = Yh * (1 - (zc - zt) / (zap - zt)) if zc > zt else Yh
        g.beam((-uc + 0.05, T_ / 2, zc), (uc - 0.05, T_ / 2, zc), T_, 0.18, wood=wood)
        g.beam((0, T_ / 2, H), (0, T_ / 2, zap - 0.05), 0.18, T_, up=(0, 1, 0), wood=wood)
        for s in (-1, 1):
            g.beam((s * Yh, T_ / 2, zt - 0.08), (0, T_ / 2, zap - 0.08), 0.2, T_, up=(0, 1, 0), wood=wood)
            if g.lod0:
                g.beam((s * 0.09, T_ / 2 + 0.006, zc - 0.09), (s * uc * 0.55, T_ / 2 + 0.006, H + 0.03), 0.12, T_ - 0.012, up=(0, 1, 0), wood=wood)
                g.beam((s * 0.09, T_ / 2 + 0.006, zc + 0.09), (s * uc * 0.5, T_ / 2 + 0.006, zc + (zap - zc) * 0.45), 0.12, T_ - 0.012, up=(0, 1, 0), wood=wood)
    else:
        g.poly([(x, 0.0, z) for x, z in poly], stone_slot, facing=(0, -1, 0))
        g.poly([(x, T_, z) for x, z in poly], stone_slot, facing=(0, 1, 0))


def chimney(g, x, y, z0, top=4.7, w=0.9, roof_z=None):
    """A rubble stack with a dressed coping and a small flue block, top at z0 + top (old kit: 4.7).
    Wear: soot over the top and washed down the stack's sides; roof_z (the roof's surface at the stack) adds soot
    settled on the slates round its foot."""
    zc = z0 + top - 0.35
    g.grime_sphere((x, y, z0 + top), 0.85, k=1.3)
    g.grime_streak((x - w / 2 - 0.12, y - w / 2 - 0.12, zc - 1.8), (x + w / 2 + 0.12, y + w / 2 + 0.12, zc - 0.01), fall=0.08, k=0.8)
    if roof_z is not None:
        g.grime_sphere((x, y, roof_z), 1.1, k=0.4)
    g.block((x - w / 2, y - w / 2, z0), (x + w / 2, y + w / 2, zc), "limestone_rough", skip="-z")
    g.stone_band((x - 0.525, y - 0.525, zc), (x + 0.525, y + 0.525, zc + 0.15), "coping", along="x", skip="")
    g.stone_band((x - 0.27, y - 0.27, zc + 0.15), (x + 0.27, y + 0.27, z0 + top), "sill_thin", along="x", skip="-z+z")
    g.atlas_quad((x - 0.27, y - 0.27, z0 + top - 0.002), (x + 0.27, y - 0.27, z0 + top - 0.002), (x + 0.27, y + 0.27, z0 + top - 0.002), (x - 0.27, y + 0.27, z0 + top - 0.002), "soot", facing=(0, 0, 1))
