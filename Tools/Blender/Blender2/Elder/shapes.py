"""Elder shape helpers on top of elderlib.Geo: carved reliefs (faces with real recessed or proud features, cut with
holes), lathes with per-band materials (real grooves for the ring channels), helical channels, swept mouldings,
broken rock and shards, and surface overlays (frost, cracks, inlaid lines on curved stone).

A "spec" names what a face is made of: "elder_stone" / "mine_rock" (library, metric planar UVs) or a tuple
(slot, cell), e.g. ("elder_glow", "glow"), which maps the faces onto that cell of the elder_detail atlas.
"""
import math, random
from mathutils import Vector, Matrix, noise
from mathutils.geometry import tessellate_polygon
import bmesh

STONE = "elder_stone"
ROCK = "mine_rock"
GLOW = ("elder_glow", "glow")
FROST = ("elder_frost", "frost")
DEAD = ("elder_detail", "channel")
FRACT = ("elder_detail", "fracture")
SCRAPED = ("elder_detail", "scraped")
WATER = ("elder_detail", "water")
ALLOY = ("elder_detail", "alloy")


class _Spec:
    """with _Spec(g, spec) as slot: ...  faces added inside go to `slot`; atlas specs get their UVs put on the cell."""
    def __init__(self, g, spec):
        self.g, self.spec = g, spec
        self.ctx = g.cell(spec[1], spec[0]) if isinstance(spec, tuple) else None

    def __enter__(self):
        if self.ctx:
            self.ctx.__enter__()
            return self.spec[0]
        return self.spec

    def __exit__(self, *a):
        if self.ctx:
            self.ctx.__exit__(*a)


def spec_slot(spec):
    return spec[0] if isinstance(spec, tuple) else spec


# ---------------------------------------------------------------------------------------------------------- 2D loops

def ccw(loop):
    a = sum(loop[i][0] * loop[(i + 1) % len(loop)][1] - loop[(i + 1) % len(loop)][0] * loop[i][1] for i in range(len(loop)))
    return list(loop) if a > 0 else list(reversed(loop))


def ellipse(cx, cy, a, b, n, a0=0.0):
    return [(cx + a * math.cos(a0 + 2 * math.pi * i / n), cy + b * math.sin(a0 + 2 * math.pi * i / n)) for i in range(n)]


def arc_band(cx, cy, r0, r1, t0, t1, n):
    """A curved band (part of an annulus) from angle t0 to t1 as one closed loop."""
    o = [(cx + r1 * math.cos(t0 + (t1 - t0) * i / n), cy + r1 * math.sin(t0 + (t1 - t0) * i / n)) for i in range(n + 1)]
    i_ = [(cx + r0 * math.cos(t0 + (t1 - t0) * i / n), cy + r0 * math.sin(t0 + (t1 - t0) * i / n)) for i in range(n, -1, -1)]
    return o + i_


def rect(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def seal_arcs(r, w, halo=1.45, gap_deg=40.0):
    """The Vigil's sign (the "closed ring": a ring with one gap sealed by a short bar) as Elder carving, not an icon:
    the gap sits at the BOTTOM and is sealed by a keystone (a wedge of the ring, broader than the ring and set off
    from its ends by hairlines), and a thin concentric arc rides over the top like a brow. A gap at the top with a
    thin bar in it read as a power button; this keeps only rings and arcs.
    Returns [(radius, width, t0, t1)] arc bands about the sign's centre (angles in radians)."""
    g = math.radians(gap_deg) / 2
    bottom = -math.pi / 2
    hair = 0.38 * w / r                                        # the hairline between keystone and ring ends (angle)
    return [(r, w, bottom + g, bottom - g + 2 * math.pi),       # the ring, open at the bottom
            (r, 1.9 * w, bottom - g + hair, bottom + g - hair),  # the keystone sealing the gap
            (r * halo, 0.65 * w, math.radians(36), math.radians(144))]   # the brow arc over the top


def closed_ring(cx, cy, r, w, n=28, halo=1.45):
    """The closed ring as relief loops (see seal_arcs), none touching."""
    out = []
    for rc, wd, t0, t1 in seal_arcs(r, w, halo):
        m = max(3, int(n * (t1 - t0) / (2 * math.pi)) + 1)
        out.append(arc_band(cx, cy, rc - wd / 2, rc + wd / 2, t0, t1, m))
    return out


# ---------------------------------------------------------------------------------------------------------- planes

def plane_front(y0):
    """2D (u, v) -> local (u, y0 + d, v): a wall face looking to -y; d > 0 goes into the wall."""
    return (lambda u, v, d: (u, y0 + d, v)), (0, -1, 0)


def plane_back(y0):
    return (lambda u, v, d: (u, y0 - d, v)), (0, 1, 0)


def plane_top(z0):
    return (lambda u, v, d: (u, v, z0 - d)), (0, 0, 1)


def _tess(g, loops, P, d, spec, N):
    """Fill the region bounded by loops (first = outer, rest = holes) at depth d."""
    loops = [[tuple(p) for p in lp] for lp in loops if len(lp) >= 3]
    if not loops:
        return
    tris = tessellate_polygon([[Vector((u, v, 0)) for u, v in lp] for lp in loops])
    flat = [p for lp in loops for p in lp]
    with _Spec(g, spec) as slot:
        for t in tris:
            pts = [g.W(P(flat[i][0], flat[i][1], d)) for i in t]
            g.face(pts, slot, out=("dir", g.Wd(N)))


def _walls(g, loop, P, d0, d1, spec, inward):
    """Side faces of a loop between depths d0 and d1; normals point into the loop (inward) or out of it."""
    lp = ccw(loop)
    n = len(lp)
    acc = 0.0
    with _Spec(g, spec) as slot:
        for i in range(n):
            a = lp[i]; b = lp[(i + 1) % n]
            du, dv = b[0] - a[0], b[1] - a[1]
            L = math.hypot(du, dv)
            if L < 1e-7:
                continue
            nu, nv = dv / L, -du / L                              # outward of a CCW loop
            if inward:
                nu, nv = -nu, -nv
            m = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
            dirw = Vector(g.W(P(m[0] + nu * 0.01, m[1] + nv * 0.01, (d0 + d1) / 2))) - Vector(g.W(P(m[0], m[1], (d0 + d1) / 2)))
            pts = [g.W(P(a[0], a[1], d0)), g.W(P(b[0], b[1], d0)), g.W(P(b[0], b[1], d1)), g.W(P(a[0], a[1], d1))]
            uvs = None
            if isinstance(spec, tuple):
                uvs = [(acc, 0), (acc + L, 0), (acc + L, 1), (acc, 1)]
            g.face(pts, slot, uvs=uvs, out=("dir", dirw.normalized()))
            acc += L


def offset_loop(loop, b, seed=0, wobble=0.5):
    """The loop grown outward by b (shrunk for b < 0), each point moved along its corner bisector. `wobble` varies the
    offset along the loop with smooth noise, so a bevelled edge looks worked by hand and worn, not machined."""
    lp = ccw(loop)
    n = len(lp)
    out = []
    for i in range(n):
        a = Vector(lp[i - 1]); p = Vector(lp[i]); c = Vector(lp[(i + 1) % n])
        e1 = (p - a); e2 = (c - p)
        n1 = Vector((e1.y, -e1.x)).normalized() if e1.length > 1e-9 else Vector((0, 0))
        n2 = Vector((e2.y, -e2.x)).normalized() if e2.length > 1e-9 else Vector((0, 0))
        m = n1 + n2
        if m.length < 1e-6:
            m = n1 if n1.length else n2
        m.normalize()
        k = 1.0 / max(0.5, m.dot(n1) if n1.length else 1.0)
        w = 1.0 + wobble * noise.noise(Vector((p.x * 9.0 + seed, p.y * 9.0, seed * 0.37)))
        out.append((p.x + m.x * b * k * w, p.y + m.y * b * k * w))
    return out


def _loft(g, la, da, lb, db, P, spec, outdir):
    """Faces between two loops with the same point count (la at depth da, lb at depth db)."""
    la = ccw(la); lb = ccw(lb)
    n = len(la)
    with _Spec(g, spec) as slot:
        acc = 0.0
        for i in range(n):
            j = (i + 1) % n
            pts = [g.W(P(la[i][0], la[i][1], da)), g.W(P(la[j][0], la[j][1], da)),
                   g.W(P(lb[j][0], lb[j][1], db)), g.W(P(lb[i][0], lb[i][1], db))]
            L = math.hypot(la[j][0] - la[i][0], la[j][1] - la[i][1])
            uvs = [(acc, 0), (acc + L, 0), (acc + L, 1), (acc, 1)] if isinstance(spec, tuple) else None
            # a chamfer always faces out of the carved face (it is at most 45 degrees off it)
            g.face(pts, slot, uvs=uvs, out=("dir", g.Wd(_plane_n(P))))
            acc += L


def _plane_n(P):
    a = Vector(P(0, 0, 0)); b = Vector(P(0, 0, -1))
    return tuple((b - a).normalized())


def relief(g, plane, outer, feats=(), base=STONE, holes=()):
    """A flat face (outer loop, minus `holes` left open) carved with features. Each feature is a dict:
       loop     the feature's outline (2D)
       d        depth: > 0 recessed into the face, < 0 standing proud of it
       floor    spec of the feature's floor (or top, when proud)
       wall     spec of its side walls (default: base)
       island   optional inner loop: the feature is then a band (annulus); the island stays at the face level
       bevel    optional: recessed features get a worn chamfer this wide at the mouth (slightly irregular), so the
                channel reads carved and old rather than cut by a machine
    Features must not touch each other or the outer loop (bevels included)."""
    P, N = plane
    mouths = []
    for k, f in enumerate(feats):
        b = f.get("bevel", 0.0) if f["d"] > 0 else 0.0
        mouths.append(offset_loop(f["loop"], b, seed=k * 3.1 + len(f["loop"])) if b else f["loop"])
    _tess(g, [outer] + mouths + list(holes), P, 0.0, base, N)
    for f, mouth in zip(feats, mouths):
        d = f["d"]; wall = f.get("wall", base)
        isl = f.get("island")
        _tess(g, [f["loop"]] + ([isl] if isl else []), P, d, f["floor"], N)
        b = f.get("bevel", 0.0) if d > 0 else 0.0
        if b:
            bd = min(b * 0.8, d * 0.6)
            _loft(g, mouth, 0.0, f["loop"], bd, P, base, 1.0)
            _walls(g, f["loop"], P, bd, d, wall, inward=True)
        else:
            _walls(g, f["loop"], P, 0.0, d, wall, inward=d > 0)
        if isl:
            _tess(g, [isl], P, 0.0, base, N)
            _walls(g, isl, P, 0.0, d, wall, inward=d < 0)


def tube(g, loop, P, d0, d1, spec, inward):
    """Open sides between the same loop on two planes (intrados of an arch, outer skin of a slab)."""
    _walls(g, loop, P, d0, d1, spec, inward)


def polyface(g, pts, spec, normal):
    """Any planar polygon in local coordinates (tessellated, so it may be concave)."""
    pts = [Vector(p) for p in pts]
    n = Vector(normal).normalized()
    u = (pts[1] - pts[0]).normalized()
    v = n.cross(u).normalized()
    loop = [((p - pts[0]).dot(u), (p - pts[0]).dot(v)) for p in pts]
    tris = tessellate_polygon([[Vector((a, b, 0)) for a, b in loop]])
    with _Spec(g, spec) as slot:
        for t in tris:
            g.face([g.W(pts[i]) for i in t], slot, out=("dir", g.Wd(n)))


# ---------------------------------------------------------------------------------------------------------- lathes

def lathe(g, prof, specs, segs, a0=0.0, a1=2 * math.pi, c=(0.0, 0.0), jit=None, warp=None):
    """Surface of revolution about local z. prof: [(r, z), ...] walked with the solid on the LEFT (counter-clockwise in
    the r-z plane), so normals come out right; specs: one per profile segment. Metric specs get planar UVs (they match
    neighbouring flat faces); atlas specs map the band around the cell.
    jit: {profile index: (dr, dz, amp)}: that profile point wanders by amp * noise(angle) along (dr, dz) as it goes
    round (the worn, slightly uneven lips of carved channels). warp(r, t, z) -> (r, z): chips and dents."""
    cx, cy = c
    jit = jit or {}
    def rz(k, t):
        r, z = prof[k]
        if k in jit:
            dr, dz, amp = jit[k]
            q = noise.noise(Vector((math.cos(t) * 2.2 + k * 0.71, math.sin(t) * 2.2, k * 1.37))) \
                + 0.5 * noise.noise(Vector((math.cos(t) * 6.0, math.sin(t) * 6.0 + k, k * 0.53)))
            r += dr * amp * q; z += dz * amp * q
        if warp is not None and r > 1e-7:
            r, z = warp(r, t, z)
        return r, z
    def P(k, t):
        r, z = rz(k, t)
        return g.W((cx + r * math.cos(t), cy + r * math.sin(t), z))
    for k in range(len(prof) - 1):
        (ra, za), (rb, zb) = prof[k], prof[k + 1]
        if abs(ra - rb) < 1e-9 and abs(za - zb) < 1e-9:
            continue
        spec = specs[k]
        dr, dz = rb - ra, zb - za
        with _Spec(g, spec) as slot:
            for i in range(segs):
                t0 = a0 + (a1 - a0) * i / segs; t1 = a0 + (a1 - a0) * (i + 1) / segs
                if i == segs - 1 and abs((a1 - a0) - 2 * math.pi) < 1e-6:
                    t1 = a0 + 2 * math.pi           # (same noise either way: cos/sin are periodic)
                pts = [P(k, t0), P(k, t1), P(k + 1, t1), P(k + 1, t0)]
                uvs = [(i / segs, 0), ((i + 1) / segs, 0), ((i + 1) / segs, 1), (i / segs, 1)] if isinstance(spec, tuple) else None
                if ra < 1e-7:
                    pts = pts[1:]; uvs = uvs[1:] if uvs else None
                elif rb < 1e-7:
                    pts = pts[:3]; uvs = uvs[:3] if uvs else None
                tm = (t0 + t1) / 2
                nd = Vector((math.cos(tm) * dz, math.sin(tm) * dz, -dr))
                g.face(pts, slot, uvs=uvs, out=("dir", g.Wd(nd.normalized())))


def hgroove(ro, ri, z, d, spec, b=None):
    """A channel cut into a flat ring face at height z (profile walking inward, ro > ri), with worn chamfered lips.
    Returns (points, specs, jit): specs[0] is the segment arriving at the outer lip; jit indices are relative to the
    first returned point (add the profile index where they are appended)."""
    b = b if b is not None else min(0.6 * d, 0.22 * (ro - ri))
    pts = [(ro + b, z), (ro, z - b * 0.8), (ro, z - d), (ri, z - d), (ri, z - b * 0.8), (ri - b, z)]
    specs = [STONE, STONE, STONE, spec, STONE, STONE]
    jit = {0: (1.0, 0.0, b * 0.55), 5: (1.0, 0.0, b * 0.55)}
    return pts, specs, jit


def build_prof(*items):
    """Joins plain points and hgroove() results into one lathe profile: items are (r, z) points (the segment arriving
    at a plain point is stone, or give (r, z, spec)) or hgroove tuples. Returns (prof, specs, jit)."""
    prof, specs, jit = [], [], {}
    for it in items:
        if isinstance(it[0], list):
            pts, sp, jt = it
            base = len(prof)
            if prof:
                specs.append(sp[0])
            prof.append(pts[0])
            for p, s_ in zip(pts[1:], sp[1:]):
                prof.append(p); specs.append(s_)
            for kk, v in jt.items():
                jit[base + kk] = v
        else:
            if prof:
                specs.append(it[2] if len(it) > 2 else STONE)
            prof.append((it[0], it[1]))
    return prof, specs, jit


def lathe_cap(g, prof, angle, spec, c=(0.0, 0.0), outward=None):
    """The flat cut face of a partial lathe at `angle` (the profile polygon itself)."""
    cx, cy = c
    pts = []
    for r, z in prof:
        p = (cx + r * math.cos(angle), cy + r * math.sin(angle), z)
        if not pts or (Vector(p) - Vector(pts[-1])).length > 1e-6:
            pts.append(p)
    if (Vector(pts[0]) - Vector(pts[-1])).length < 1e-6:
        pts.pop()
    nrm = Vector((-math.sin(angle), math.cos(angle), 0)) if outward is None else Vector(outward)
    polyface(g, pts, spec, nrm)


def egg_profile(R, z0, z1, n, skew=0.16):
    """Egg outline (r, z) from the bottom pole to the top pole; widest a little below the middle."""
    out = []
    for i in range(n + 1):
        t = -math.cos(math.pi * i / n)          # cosine spacing: more rings near the poles, where the egg turns
        r = math.sqrt(max(0.0, 1 - t * t)) * (1 - skew * t)
        out.append((r, z0 + (z1 - z0) * (t + 1) / 2))
    m = max(r for r, _ in out)
    return [(R * r / m, z) for r, z in out]


def grooved(prof, grooves, dpt=0.02, bev=None, with_jit=False):
    """Cuts ring grooves into an outline: grooves = [(z_centre, width, spec)]. Returns (profile, specs) with the
    groove walls in stone and the groove floor in the groove's spec. The profile must run upward (z increasing)
    along the side where the grooves are."""
    import bisect
    def r_at(z):
        for k in range(len(prof) - 1):
            (ra, za), (rb, zb) = prof[k], prof[k + 1]
            if za <= z <= zb and zb > za:
                return ra + (rb - ra) * (z - za) / (zb - za)
        return prof[-1][0]
    marks = []
    for zc, w, sp in grooves:
        marks.append((zc - w / 2, zc + w / 2, sp))
    # profile points inside a groove band would split it (and lose the groove): drop them
    pts = [p for k, p in enumerate(prof)
           if k in (0, len(prof) - 1) or not any(m[0] + 1e-9 < p[1] < m[1] - 1e-9 for m in marks)]
    zs = sorted({p[1] for p in pts} | {m[0] for m in marks} | {m[1] for m in marks})
    out = []; specs = []; jit = {}
    base = [(r_at(z), z) for z in zs]
    # drop poles duplicates while keeping the true poles of the original profile
    base[0] = prof[0]; base[-1] = prof[-1]
    for k in range(len(base) - 1):
        (ra, za), (rb, zb) = base[k], base[k + 1]
        g = next((m for m in marks if abs(m[0] - za) < 1e-9 and abs(m[1] - zb) < 1e-9), None)
        if g:
            # worn lip (a chamfer), step in, run along the floor, step out, chamfer back to the surface
            c = bev if bev is not None else 0.0
            if c > 0:
                jit[len(out)] = (0.0, 1.0, c * 0.6)
                out += [(ra, za), (ra - c, za + c), (ra - dpt, za + c), (rb - dpt, zb - c), (rb - c, zb - c)]
                specs += [STONE, STONE, g[2], STONE, STONE]
                jit[len(out)] = (0.0, 1.0, c * 0.6)
            else:
                out += [(ra, za), (ra - dpt, za), (rb - dpt, zb)]
                specs += [STONE, g[2], STONE]
        else:
            out.append((ra, za)); specs.append(STONE)
    out.append(base[-1])
    return (out, specs, jit) if with_jit else (out, specs)


# ---------------------------------------------------------------------------------------------------------- columns

def spiral_column(g, r, z0, z1, turns, ch_w, ch_d, ch_spec, n_cols=24, row_h=0.15, top=None, top_spec=FRACT,
                  phase=0.0, cap=True, bev=0.0):
    """A round column with one helical channel cut into it (real groove). The surface is a grid that twists with the
    helix, so the channel's walls are straight grid lines. top(i_col) -> z of the column's top at that column (a jagged
    break), or None for a flat top at z1 (capped in stone)."""
    H = z1 - z0
    tw = 2 * math.pi * turns / H                                 # twist per metre
    dth = ch_w / r                                               # channel width in angle (measured round the column)
    bw = bev / r                                                 # the worn chamfer along each lip (angle)
    e0, e1 = phase + dth * 0.5, phase + 2 * math.pi - dth * 0.5      # the channel's lips (where the chamfers end)
    cols = [e0 + bw + (2 * math.pi - dth - 2 * bw) * i / n_cols for i in range(n_cols + 1)]   # stone columns
    rows = max(2, int(round(H / row_h)))
    ztop = (lambda i: top(i)) if top else (lambda i: z1)
    def Pt(th, z, rr):
        a = th + tw * (z - z0)
        return g.W((rr * math.cos(a), rr * math.sin(a), z))
    zlow = min(ztop(i) for i in range(n_cols + 1)) - 0.02 if top else z1
    def zrow(j, zt):
        # even rows up to just under the lowest point of a jagged top, then one last band up to the break
        if not top:
            return z0 + (zt - z0) * j / rows
        return z0 + (zlow - z0) * j / (rows - 1) if j < rows else zt
    # stone surface: columns between channel walls (cols[0] .. cols[-1] spans everything but the channel)
    for i in range(n_cols):
        ta, tb = cols[i], cols[i + 1]
        za_t, zb_t = ztop(i), ztop(i + 1)
        for j in range(rows):
            pts = [Pt(ta, zrow(j, za_t), r), Pt(tb, zrow(j, zb_t), r), Pt(tb, zrow(j + 1, zb_t), r), Pt(ta, zrow(j + 1, za_t), r)]
            tm = (ta + tb) / 2 + tw * (zrow(j, za_t) - z0)
            g.face(pts, STONE, out=("dir", g.Wd((math.cos(tm), math.sin(tm), 0))))
    # worn chamfers from the stone down to the channel's lips (a little uneven along the helix)
    if bev > 0:
        for th_s, th_e, zt in ((cols[0], e0, ztop(0)), (cols[-1], e1, ztop(n_cols))):
            for j in range(rows):
                za_, zb_ = zrow(j, zt), zrow(j + 1, zt)
                ka = 1 + 0.45 * noise.noise(Vector((za_ * 3.0, th_s, 0.5))); kb = 1 + 0.45 * noise.noise(Vector((zb_ * 3.0, th_s, 0.5)))
                pts = [Pt(th_s, za_, r), Pt(th_s, zb_, r), Pt(th_e, zb_, r - bev * 0.8 * kb), Pt(th_e, za_, r - bev * 0.8 * ka)]
                a = (th_s + th_e) / 2 + tw * (za_ - z0)
                g.face(pts, STONE, out=('dir', g.Wd((math.cos(a), math.sin(a), 0))))
    rl = r - bev * 0.8 if bev > 0 else r                         # the lip radius (top of the channel walls)
    # channel: floor (r - ch_d) between its lips, walls at both
    ta, tb = (e1, e0 + 2 * math.pi) if bev > 0 else (cols[-1], cols[0] + 2 * math.pi)
    za_t, zb_t = ztop(n_cols), ztop(0)
    with _Spec(g, ch_spec) as slot:
        for j in range(rows):
            pts = [Pt(ta, zrow(j, za_t), r - ch_d), Pt(tb, zrow(j, zb_t), r - ch_d), Pt(tb, zrow(j + 1, zb_t), r - ch_d), Pt(ta, zrow(j + 1, za_t), r - ch_d)]
            tm = (ta + tb) / 2 + tw * (zrow(j, za_t) - z0)
            g.face(pts, slot, uvs=[(0, j / rows), (1, j / rows), (1, (j + 1) / rows), (0, (j + 1) / rows)],
                   out=("dir", g.Wd((math.cos(tm), math.sin(tm), 0))))
    for th, zt, sgn in ((ta, za_t, 1), (tb, zb_t, -1)):
        for j in range(rows):
            za_, zb_ = zrow(j, zt), zrow(j + 1, zt)
            if bev > 0:
                ka = 1 + 0.45 * noise.noise(Vector((za_ * 3.0, cols[-1] if sgn > 0 else cols[0], 0.5)))
                kb = 1 + 0.45 * noise.noise(Vector((zb_ * 3.0, cols[-1] if sgn > 0 else cols[0], 0.5)))
                pts = [Pt(th, za_, r - bev * 0.8 * ka), Pt(th, zb_, r - bev * 0.8 * kb), Pt(th, zb_, r - ch_d), Pt(th, za_, r - ch_d)]
            else:
                pts = [Pt(th, za_, r), Pt(th, zb_, r), Pt(th, zb_, r - ch_d), Pt(th, za_, r - ch_d)]
            a = th + tw * za_
            g.face(pts, STONE, out=("dir", g.Wd((-math.sin(a) * sgn, math.cos(a) * sgn, 0))))
    if not cap:
        return
    # top: flat stone disc, or a broken surface (fan to a raised or sunken centre)
    ring = []
    for i in range(n_cols + 1):
        ring.append((cols[i], ztop(i), r))
    ring.append((cols[0] + 2 * math.pi, ztop(0), r))     # close across the channel (at full radius: the break)
    if top is None:
        polyface_pts = [Pt(th, z, rr) for th, z, rr in ring[:-1]]
        lp = [tuple(g.M.inverted() @ p) for p in polyface_pts]
        polyface(g, lp, STONE, (0, 0, 1))
    else:
        zc = sum(z for _, z, _ in ring) / len(ring) + 0.02
        cen = g.W((0, 0, zc))
        with _Spec(g, top_spec) as slot:
            for k in range(len(ring) - 1):
                a = Pt(*ring[k]); b = Pt(*ring[k + 1])
                g.face([a, b, cen], slot, out=("dir", g.Wd((0, 0, 1))))


# ---------------------------------------------------------------------------------------------------------- rocks

def _icosphere(subdiv):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    verts = [v.co.copy() for v in bm.verts]
    faces = [[v.index for v in f.verts] for f in bm.faces]
    bm.free()
    return verts, faces


def rock(g, c, radii, seed, subdiv=2, spec=ROCK, rough=0.28, floor=None, sharp=1.0):
    """A broken lump of mine rock: an icosphere pushed about by noise (big facets, sharp ridges), flattened where it
    meets the floor (floor = local z it may not go below)."""
    verts, faces = _icosphere(subdiv)
    off = Vector((seed * 1.37, seed * 0.71, seed * 2.11))
    rx, ry, rz = radii
    out = []
    for v in verts:
        n = noise.noise(v * 1.3 + off) * 0.6 + noise.noise(v * 2.9 + off * 1.7) * 0.3 * sharp + noise.noise(v * 6.0 + off) * 0.12 * sharp
        k = 1 + rough * n
        p = Vector((c[0] + v.x * rx * k, c[1] + v.y * ry * k, c[2] + v.z * rz * k))
        if floor is not None and p.z < floor:
            p.z = floor + (p.z - floor) * 0.15
        out.append(p)
    ctr = Vector(c)
    with _Spec(g, spec) as slot:
        for f in faces:
            pts = [g.W(out[i]) for i in f]
            g.face(pts, slot, out=g.W(ctr))


def shard(g, c, size, seed, skin_up=True, floor=None):
    """A crisp fragment of Elder stone: the convex hull of a few random points. The face looking most upward keeps the
    polished skin (elder_stone); the rest are fresh breaks (fracture)."""
    rng = random.Random(seed)
    sx, sy, sz = size
    pts = [Vector((c[0] + rng.uniform(-sx, sx), c[1] + rng.uniform(-sy, sy), c[2] + rng.uniform(-sz, sz))) for _ in range(11)]
    if floor is not None:
        for p in pts:
            p.z = max(p.z, floor)
    bm = bmesh.new()
    for p in pts:
        bm.verts.new(p)
    bmesh.ops.convex_hull(bm, input=bm.verts)
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(4), verts=bm.verts, edges=bm.edges)
    fs = [f for f in bm.faces]
    top = max(fs, key=lambda f: f.normal.z) if skin_up else None
    ctr = sum((v.co for v in bm.verts), Vector()) / len(bm.verts)
    for f in fs:
        loop = [v.co.copy() for v in f.verts]
        spec = STONE if f is top else FRACT
        if len(loop) > 4:
            polyface(g, loop, spec, f.normal)
        else:
            with _Spec(g, spec) as slot:
                g.face([g.W(p) for p in loop], slot, out=g.W(ctr))
    bm.free()


def frost_patch(g, c, r, seed, z=0.004, n=14, spec=FROST, plane=None):
    """A flat, ragged patch of violet frost lying on a floor (local z = c.z + z)."""
    rng = random.Random(seed)
    loop = []
    for i in range(n):
        t = 2 * math.pi * i / n
        rr = r * (0.55 + 0.45 * rng.random()) * (1 + 0.25 * math.sin(3 * t + seed))
        loop.append((c[0] + rr * math.cos(t), c[1] + rr * 0.8 * math.sin(t)))
    polyface(g, [(u, v, c[2] + z) for u, v in loop], spec, (0, 0, 1))


def surface_strip(g, path, width, spec, surf, lift=0.003):
    """A ribbon laid on a curved surface: path = [(a, b)] in the surface's parameters, surf(a, b) -> (point, normal)
    in local coordinates, width measured sideways. Used for inlaid lines and cracks on eggs and drums."""
    pts = []
    for k, (a, b) in enumerate(path):
        p, n = surf(a, b)
        pa, _ = surf(*path[max(k - 1, 0)]); pb, _ = surf(*path[min(k + 1, len(path) - 1)])
        t = (Vector(pb) - Vector(pa)).normalized()
        s = Vector(n).cross(t).normalized()
        w = width[k] if isinstance(width, (list, tuple)) else width
        P = Vector(p) + Vector(n) * lift
        pts.append((P - s * w / 2, P + s * w / 2, Vector(n)))
    acc = 0.0
    with _Spec(g, spec) as slot:
        for k in range(len(pts) - 1):
            a0, a1, n0 = pts[k]; b0, b1, n1 = pts[k + 1]
            L = (b0 - a0).length
            g.face([g.W(a0), g.W(b0), g.W(b1), g.W(a1)], slot, uvs=[(acc, 0), (acc + L, 0), (acc + L, 1), (acc, 1)],
                   out=("dir", g.Wd((n0 + n1).normalized())))
            acc += L


def ring_strip(g, plane, cx, cy, r, w, t0, t1, n, spec, d):
    """An inlaid line along a circle arc lying on a plane at depth d (d < 0 sits in front of the face): script
    glyphs and signs laid over a face rather than cut into it."""
    P, N = plane
    with _Spec(g, spec) as slot:
        for i in range(n):
            a = t0 + (t1 - t0) * i / n; b = t0 + (t1 - t0) * (i + 1) / n
            pts = [P(cx + (r - w / 2) * math.cos(a), cy + (r - w / 2) * math.sin(a), d),
                   P(cx + (r + w / 2) * math.cos(a), cy + (r + w / 2) * math.sin(a), d),
                   P(cx + (r + w / 2) * math.cos(b), cy + (r + w / 2) * math.sin(b), d),
                   P(cx + (r - w / 2) * math.cos(b), cy + (r - w / 2) * math.sin(b), d)]
            g.face([g.W(p) for p in pts], slot, out=("dir", g.Wd(N)))


def flat_poly(g, plane, loop, spec, d):
    P, N = plane
    polyface(g, [P(u, v, d) for u, v in loop], spec, N)


def crystal(g, c, h, w, seed, lean=(0.0, 0.0), spec=FROST):
    """A thin violet frost crystal: the hull of points strung along a leaning spike."""
    rng = random.Random(seed)
    pts = []
    for k in range(9):
        t = k / 8
        rr = w * (1 - t) ** 0.7 + 0.004
        a = rng.uniform(0, 2 * math.pi)
        pts.append(Vector((c[0] + lean[0] * t * h + rr * math.cos(a), c[1] + lean[1] * t * h + rr * math.sin(a), c[2] + t * h)))
    bm = bmesh.new()
    for p in pts:
        bm.verts.new(p)
    bmesh.ops.convex_hull(bm, input=bm.verts)
    ctr = sum(pts, Vector()) / len(pts)
    with _Spec(g, spec) as slot:
        for f in bm.faces:
            g.face([g.W(v.co.copy()) for v in f.verts], slot, out=g.W(ctr))
    bm.free()


def rock_mass(g, c, radii, seed, subdiv=4, spec=ROCK, amp=0.22, floor=None):
    """A big mass of broken rock: an ellipsoid pushed in and out by noise measured in metres (so a tall mass gets
    ledges and bulges of rock size, not stretched streaks), with flattened facets where the noise is ridged."""
    verts, faces = _icosphere(subdiv)
    off = Vector((seed * 1.37, seed * 0.71, seed * 2.11))
    rx, ry, rz = radii
    out = []
    for v in verts:
        p = Vector((v.x * rx, v.y * ry, v.z * rz))
        n = Vector((v.x / rx, v.y / ry, v.z / rz)).normalized()
        d = noise.noise(p * 0.9 + off) * 0.55 + noise.noise(p * 2.2 + off * 1.3) * 0.3 + noise.noise(p * 5.0 + off) * 0.15
        d = math.copysign(abs(d) ** 0.8, d)                     # sharpen into ledges
        q = Vector(c) + p + n * amp * d * 2.0
        if floor is not None and q.z < floor:
            q.z = floor + (q.z - floor) * 0.1
        out.append(q)
    ctr = Vector(c)
    with _Spec(g, spec) as slot:
        for f in faces:
            g.face([g.W(out[i]) for i in f], slot, out=g.W(ctr))
