"""Market set geometry (a copy of Town/townlib.py with additions for cloth, atlas groups and the `wear` colours).

Every face belongs to one material slot named after the library material it uses (trim_timber, iron_worn, ...).
UV0 is in metres for every library material and trim sheet (Unity tiling = 1 / tile size, as the library says);
the market_detail atlas uses plain atlas UVs (tiling 1). Faces are built in world space through a transform stack.

Additions over Town: `Geo.cell(name)` maps everything built inside it onto one atlas cell; `Geo.cloth()` builds a
two-sided sheet from a point function (awnings, valances, hung cloth); `to_object()` writes the vertex-colour
attribute `wear` (R damp/mud at the feet, G grime, B weathering on top faces; 0 = clean) and exports it in the FBX.

Blender axes: x along the stall, y its depth (the customer side faces -y), z up; the origin is the middle of the
footprint on the ground, as the old stalls had it.
"""
import math, os, sys, json, random
import bpy, bmesh
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
LIBDIR = os.path.join(os.path.dirname(HERE), "materials")
sys.path.insert(0, LIBDIR)
sys.path.insert(0, HERE)
import atlas as detail  # noqa: E402  (atlas cells)

with open(os.path.join(LIBDIR, "trims.json")) as _fh:
    _TRIMS = json.load(_fh)
with open(os.path.join(LIBDIR, "library.json")) as _fh:
    _LIB = json.load(_fh)

SHEET_M = 4.0
Z = Vector((0, 0, 1))


def band_m(sheet, band):
    b = _TRIMS[sheet]["bands"][band]
    return b["v0"] * SHEET_M, b["v1"] * SHEET_M


def Rz(deg):
    return Matrix.Rotation(math.radians(deg), 4, "Z")


def Rx(deg):
    return Matrix.Rotation(math.radians(deg), 4, "X")


def Ry(deg):
    return Matrix.Rotation(math.radians(deg), 4, "Y")


def T(x=0.0, y=0.0, z=0.0):
    return Matrix.Translation((x, y, z))


def _newell(pts):
    n = Vector((0, 0, 0))
    for i in range(len(pts)):
        a = pts[i]; b = pts[(i + 1) % len(pts)]
        n.x += (a.y - b.y) * (a.z + b.z); n.y += (a.z - b.z) * (a.x + b.x); n.z += (a.x - b.x) * (a.y + b.y)
    return n.normalized() if n.length > 1e-12 else Vector((0, 0, 1))


def _axes(n):
    if abs(n.z) > 0.97:
        u = Vector((1, 0, 0)); v = n.cross(u).normalized()
        if n.z < 0:
            v = -v
        return u, v
    u = Z.cross(n).normalized()
    return u, n.cross(u).normalized()


class _Ctx:
    def __init__(self, g, m):
        self.g, self.m = g, m

    def __enter__(self):
        self.g.stack.append(self.g.M); self.g.M = self.g.M @ self.m
        return self.g

    def __exit__(self, *a):
        self.g.M = self.g.stack.pop()


class _CellCtx:
    def __init__(self, g, name, slot):
        self.g, self.name, self.slot = g, name, slot

    def __enter__(self):
        self.start = len(self.g.faces)
        return self.g

    def __exit__(self, *a):
        fs = self.g.faces[self.start:]
        if not fs:
            return
        us = [uv[0] for f in fs for uv in f[1]]; vs = [uv[1] for f in fs for uv in f[1]]
        u_lo, u_hi, v_lo, v_hi = min(us), max(us), min(vs), max(vs)
        c0, r0, c1, r1 = detail.cell_uv(self.name)
        du = max(u_hi - u_lo, 1e-6); dv = max(v_hi - v_lo, 1e-6)
        for k in range(self.start, len(self.g.faces)):
            pts, uvs, _ = self.g.faces[k]
            uvs = [(c0 + (u - u_lo) / du * (c1 - c0), r0 + (v - v_lo) / dv * (r1 - r0)) for u, v in uvs]
            self.g.faces[k] = (pts, uvs, self.slot)


class Geo:
    def __init__(self, lod=0, seed=1):
        self.faces = []          # (points, uvs, slot)
        self.M = Matrix.Identity(4); self.stack = []
        self.lod = lod
        self.rng = random.Random(seed)

    # ------------------------------------------------------------------ transforms
    def xf(self, m):
        return _Ctx(self, m)

    def W(self, p):
        return self.M @ Vector(p)

    def Wd(self, d):
        return (self.M.to_3x3() @ Vector(d)).normalized()

    @property
    def lod0(self):
        return self.lod == 0

    def r(self, a=1.0):
        return (self.rng.random() * 2 - 1) * a

    # ------------------------------------------------------------------ raw faces (world space)
    def face(self, pts, slot, uvs=None, out=None, uvmode="planar", off=(0.0, 0.0), vorigin=None):
        """pts in world space. out: a point inside the solid (face is flipped to point away) or a direction vector
        given as ('dir', v). uvs: explicit, or computed planar in metres."""
        pts = [Vector(p) for p in pts]
        n = _newell(pts)
        if out is not None:
            c = sum(pts, Vector()) / len(pts)
            want = out[1] if isinstance(out, tuple) else (c - Vector(out))
            if n.dot(want) < 0:
                pts.reverse(); n = -n
                if uvs is not None:
                    uvs = list(reversed(uvs))
        if uvs is None:
            u, v = _axes(n)
            o = Vector(vorigin) if vorigin is not None else Vector((0, 0, 0))
            uvs = [((p - o).dot(u) + off[0], (p - o).dot(v) + off[1]) for p in pts]
        self.faces.append((pts, list(uvs), slot))

    # ------------------------------------------------------------------ boxes
    def block(self, lo, hi, slot, skip="", off=None, uvfn=None):
        """Axis-aligned (in the local frame) box, planar metric UVs. skip: faces to leave out, e.g. '-z+z'."""
        x0, y0, z0 = lo; x1, y1, z1 = hi
        P = [self.W(p) for p in [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                                 (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]]
        c = sum(P, Vector()) / 8
        if off is None:
            off = (self.r(2.0), 0.0)
        F = {"-z": (0, 3, 2, 1), "+z": (4, 5, 6, 7), "-y": (0, 1, 5, 4), "+y": (2, 3, 7, 6), "-x": (3, 0, 4, 7), "+x": (1, 2, 6, 5)}
        for k, idx in F.items():
            if k in skip:
                continue
            pts = [P[i] for i in idx]
            if uvfn:
                self.face(pts, slot, uvs=uvfn(k, pts), out=c)
            else:
                self.face(pts, slot, out=c, off=off)

    def quad(self, a, b, c, d, slot, facing=None, uvs=None, off=(0, 0), vorigin=None):
        pts = [self.W(a), self.W(b), self.W(c), self.W(d)]
        out = ("dir", self.Wd(facing)) if facing is not None else None
        self.face(pts, slot, uvs=uvs, out=out, off=off, vorigin=vorigin)

    def poly(self, pts, slot, facing=None, uvs=None, off=(0, 0)):
        P = [self.W(p) for p in pts]
        out = ("dir", self.Wd(facing)) if facing is not None else None
        self.face(P, slot, uvs=uvs, out=out, off=off)

    def atlas_quad(self, a, b, c, d, cell, slot="market_detail", facing=None, flipu=False):
        """A quad mapped onto one atlas cell: a -> (u0, v0), b -> (u1, v0), c -> (u1, v1), d -> (u0, v1)."""
        u0, v0, u1, v1 = detail.cell_uv(cell)
        if flipu:
            u0, u1 = u1, u0
        self.quad(a, b, c, d, slot, facing=facing, uvs=[(u0, v0), (u1, v0), (u1, v1), (u0, v1)])

    def atlas_slab(self, lo, hi, cell, edge_slot="trim_timber", edge_band="strip_weathered", slot="market_detail",
                   front="-y", back_cell=None):
        """A thin board (x by z face, thickness in y) showing an atlas cell on its front (and back) face."""
        x0, y0, z0 = lo; x1, y1, z1 = hi
        if front == "-y":
            self.atlas_quad((x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1), cell, slot, facing=(0, -1, 0))
        self.atlas_quad((x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1), back_cell or cell, slot, facing=(0, 1, 0))
        self.trim_block(lo, hi, edge_band, skip="-y+y", slot=edge_slot)

    def cell(self, name, slot="market_detail"):
        """Everything built inside `with g.cell(name):` is moved to the atlas slot, its UVs stretched onto that cell."""
        return _CellCtx(self, name, slot)

    def cloth(self, P, ns, nt, uvf, thick=0.006, up=(0, 0, 1), slot="market_detail", s_range=(0.0, 1.0),
              t_range=(0.0, 1.0), back=True, S=None, Tl=None):
        """A two-sided sheet: P(s, t) -> local point, uvf(s, t) -> atlas uv. `up` is roughly the side the front face
        looks to (the back face is offset by `thick` the other way). ns x nt quads over s_range x t_range."""
        s0, s1 = s_range; t0, t1 = t_range
        # explicit sample lists (S, Tl) let a sheet put grid lines exactly over the rails it lies on
        S = sorted(S) if S else [s0 + (s1 - s0) * i / ns for i in range(ns + 1)]
        Tt = sorted(Tl) if Tl else [t0 + (t1 - t0) * j / nt for j in range(nt + 1)]
        ns, nt = len(S) - 1, len(Tt) - 1
        G = [[Vector(P(s, t)) for s in S] for t in Tt]
        U = [[uvf(s, t) for s in S] for t in Tt]
        upv = Vector(up)
        def nrm(j, i):
            a = G[j][min(i + 1, ns)] - G[j][max(i - 1, 0)]
            b = G[min(j + 1, nt)][i] - G[max(j - 1, 0)][i]
            n = a.cross(b)
            if n.length < 1e-9:
                return upv.normalized()
            n.normalize()
            return n if n.dot(upv) >= 0 else -n
        N_ = [[nrm(j, i) for i in range(ns + 1)] for j in range(nt + 1)]
        for j in range(nt):
            for i in range(ns):
                idx = [(j, i), (j, i + 1), (j + 1, i + 1), (j + 1, i)]
                nf = sum((N_[a][b] for a, b in idx), Vector()).normalized()
                top = [self.W(G[a][b] + N_[a][b] * thick * 0.5) for a, b in idx]
                self.face(top, slot, uvs=[U[a][b] for a, b in idx], out=("dir", self.Wd(nf)))
                if back:
                    bot = [self.W(G[a][b] - N_[a][b] * thick * 0.5) for a, b in idx]
                    self.face(bot, slot, uvs=[U[a][b] for a, b in idx], out=("dir", self.Wd(-nf)))

    def trim_block(self, lo, hi, band, skip="", slot="trim_timber", sheet="trim_timber"):
        """A box whose every face runs along its longer side in metres and across into one trim band."""
        e0, e1 = band_m(sheet, band)
        def euv(k, pts):
            n = _newell(pts)
            u, v = _axes(n)
            us = [p.dot(u) for p in pts]; vs = [p.dot(v) for p in pts]
            du = max(us) - min(us); dv = max(vs) - min(vs)
            if du >= dv:
                return [(uu, e0 + (vv - min(vs)) / max(dv, 1e-6) * (e1 - e0)) for uu, vv in zip(us, vs)]
            return [(vv, e0 + (uu - min(us)) / max(du, 1e-6) * (e1 - e0)) for uu, vv in zip(us, vs)]
        self.block(lo, hi, slot, skip=skip, uvfn=euv)

    # ------------------------------------------------------------------ timber on the trim sheet
    def beam(self, p0, p1, w, h, up=(0, 0, 1), wood="weathered", front=None, ends=True, u_off=None):
        """A squared timber from p0 to p1 (local), w wide (across, horizontal-ish) and h high (along `up`).
        Each long face is mapped into the trim band that fits its width; `front` = (direction, band) puts a carved
        band on the face that looks most along that direction."""
        P0, P1 = self.W(p0), self.W(p1)
        d = P1 - P0; L = d.length
        if L < 1e-5:
            return
        d.normalize()
        upw = self.Wd(up)
        side = d.cross(upw)
        if side.length < 1e-6:
            side = d.cross(Vector((1, 0, 0)) if abs(d.x) < 0.9 else Vector((0, 1, 0)))
        side.normalize(); upv = side.cross(d).normalized()
        hw, hh = w / 2, h / 2
        def C(p, s, t):
            return p + side * (s * hw) + upv * (t * hh)
        corners = {(s, t): (C(P0, s, t), C(P1, s, t)) for s in (-1, 1) for t in (-1, 1)}
        mid = (P0 + P1) / 2
        uo = self.r(1.6) + 2.0 if u_off is None else u_off
        faces = [((-1, -1), (1, -1), -upv, w), ((1, -1), (1, 1), side, h), ((1, 1), (-1, 1), upv, w), ((-1, 1), (-1, -1), -side, h)]
        fdir = self.Wd(front[0]) if front else None
        best = max(range(4), key=lambda i: faces[i][2].dot(fdir)) if front else -1
        for i, (ka, kb, nrm, fw) in enumerate(faces):
            band = front[1] if i == best else _band_for(fw, wood)
            v0, v1 = band_m("trim_timber", band)
            a0, a1 = corners[ka]; b0, b1 = corners[kb]
            pts = [a0, a1, b1, b0]
            uvs = [(uo, v0), (uo + L, v0), (uo + L, v1), (uo, v1)]
            self.face(pts, "trim_timber", uvs=uvs, out=mid)
        ends_t = ends if isinstance(ends, tuple) else (ends, ends)
        if any(ends_t):
            v0, v1 = band_m("trim_timber", _band_for(max(w, h), wood))
            for (P, sgn), e in zip(((P0, -1), (P1, 1)), ends_t):
                if not e:
                    continue
                pts = [C(P, -1, -1), C(P, 1, -1), C(P, 1, 1), C(P, -1, 1)]
                uvs = [(0.1, v0), (0.1 + w, v0), (0.1 + w, v1), (0.1, v1)]
                self.face(pts, "trim_timber", uvs=uvs, out=mid)

    def stone_band(self, lo, hi, band, along="x", skip="", slot="trim_stone"):
        """A dressed-stone box (sill, lintel, coping, plinth, quoin strip) mapped on the stone trim sheet. The band's
        top (v1) goes to the top of vertical faces; `along` is the long axis in the local frame ('x', 'y' or 'z')."""
        v0, v1 = band_m("trim_stone", band)
        Minv = self.M.inverted()
        def uvfn(k, pts):
            lp = [Minv @ p for p in pts]                  # back in the local frame, where `along` is meant
            n = _newell(lp)
            ax = {"x": 0, "y": 1, "z": 2}[along]
            if abs(n[ax]) > 0.5:                          # an end face: run U along the other horizontal axis
                ax = 1 if ax == 0 else 0
            ci = [i for i in range(3) if i != ax and abs(n[i]) < 0.5][0]
            if along != "z" and ci != 2 and abs(n.z) < 0.5:
                ci = 2
            us = [p[ax] for p in lp]; cs = [p[ci] for p in lp]
            lo_c, hi_c = min(cs), max(cs)
            off = self.rng.random() * 3
            return [(u + off, v0 + (cc - lo_c) / max(hi_c - lo_c, 1e-6) * (v1 - v0)) for u, cc in zip(us, cs)]
        self.block(lo, hi, slot, skip=skip, uvfn=uvfn)

    def boards(self, a, b, c, d, band="boards_weathered", vertical=True, facing=None, slot="trim_timber"):
        """A boarded face (a b c d anticlockwise from bottom-left, local): split into strips of the band's height,
        boards running up (vertical) or along."""
        A, B, C, D = (self.W(p) for p in (a, b, c, d))
        v0, v1 = band_m("trim_timber", band); bh = v1 - v0
        if vertical:
            run = (D - A).length; span = (B - A).length
            n = max(1, round(span / bh))
            uo = self.r(1.5) + 2
            for i in range(n):
                t0, t1 = i / n, (i + 1) / n
                p0 = A.lerp(B, t0); p1 = A.lerp(B, t1); p2 = D.lerp(C, t1); p3 = D.lerp(C, t0)
                uvs = [(uo, v1), (uo, v0), (uo + run, v0), (uo + run, v1)]
                self.face([p0, p1, p2, p3], slot, uvs=uvs, out=("dir", self.Wd(facing)) if facing else None)
        else:
            run = (B - A).length; span = (D - A).length
            n = max(1, round(span / bh))
            uo = self.r(1.5) + 2
            for i in range(n):
                t0, t1 = i / n, (i + 1) / n
                p0 = A.lerp(D, t0); p1 = B.lerp(C, t0); p2 = B.lerp(C, t1); p3 = A.lerp(D, t1)
                uvs = [(uo, v0), (uo + run, v0), (uo + run, v1), (uo, v1)]
                self.face([p0, p1, p2, p3], slot, uvs=uvs, out=("dir", self.Wd(facing)) if facing else None)

    # ------------------------------------------------------------------ round things
    def cyl(self, c, r, z0, z1, segs, slot, caps=(True, True), r1=None, a0=0.0, uv_scale=1.0):
        """Vertical (local z) cylinder or frustum; side U = arc length, V = height (metres)."""
        r1 = r if r1 is None else r1
        cx, cy = c
        ring0 = [self.W((cx + r * math.cos(a0 + 2 * math.pi * i / segs), cy + r * math.sin(a0 + 2 * math.pi * i / segs), z0)) for i in range(segs)]
        ring1 = [self.W((cx + r1 * math.cos(a0 + 2 * math.pi * i / segs), cy + r1 * math.sin(a0 + 2 * math.pi * i / segs), z1)) for i in range(segs)]
        mid = self.W((cx, cy, (z0 + z1) / 2))
        arc0 = 2 * math.pi * r / segs; arc1 = 2 * math.pi * r1 / segs
        slant = math.hypot(z1 - z0, r - r1)
        uo = self.r(1.0) + 1
        for i in range(segs):
            j = (i + 1) % segs
            pts = [ring0[i], ring0[j], ring1[j], ring1[i]]
            if r1 < 1e-6:
                pts = [ring0[i], ring0[j], ring1[i]]
                uvs = [(uo + i * arc0 * uv_scale, 0), (uo + (i + 1) * arc0 * uv_scale, 0), (uo + (i + 0.5) * arc0 * uv_scale, slant)]
            else:
                uvs = [(uo + i * arc0 * uv_scale, 0), (uo + (i + 1) * arc0 * uv_scale, 0),
                       (uo + (i + 0.5) * arc0 * uv_scale + 0.5 * arc1 * uv_scale, slant),
                       (uo + (i + 0.5) * arc0 * uv_scale - 0.5 * arc1 * uv_scale, slant)]
            self.face(pts, slot, uvs=uvs, out=mid)
        if caps[0] and r > 1e-6:
            self.face(list(ring0), slot, out=("dir", self.Wd((0, 0, -1))))
        if caps[1] and r1 > 1e-6:
            self.face(list(ring1), slot, out=("dir", self.Wd((0, 0, 1))))

    def cone_rings(self, c, radii_z, segs, slot, vorigin_eave=True, a0=0.0):
        """A conical roof as a stack of frusta: radii_z = [(r, z), ...] from the eave up to the tip (r = 0).
        U = arc length at each ring (slates get narrower toward the tip, as they do), V = slant from the eave."""
        cx, cy = c
        s = 0.0
        rings = []
        for k, (r, z) in enumerate(radii_z):
            if k:
                s += math.hypot(r - radii_z[k - 1][0], z - radii_z[k - 1][1])
            rings.append((r, z, s))
        for k in range(len(rings) - 1):
            ra, za, sa = rings[k]; rb, zb, sb = rings[k + 1]
            mid = self.W((cx, cy, (za + zb) / 2 - 1.0))
            for i in range(segs):
                t0 = a0 + 2 * math.pi * i / segs; t1 = a0 + 2 * math.pi * (i + 1) / segs
                pa0 = self.W((cx + ra * math.cos(t0), cy + ra * math.sin(t0), za))
                pa1 = self.W((cx + ra * math.cos(t1), cy + ra * math.sin(t1), za))
                pb0 = self.W((cx + rb * math.cos(t0), cy + rb * math.sin(t0), zb))
                pb1 = self.W((cx + rb * math.cos(t1), cy + rb * math.sin(t1), zb))
                if rb < 1e-6:
                    self.face([pa0, pa1, pb0], slot, uvs=[(t0 * ra, sa), (t1 * ra, sa), ((t0 + t1) / 2 * ra, sb)], out=mid)
                else:
                    self.face([pa0, pa1, pb1, pb0], slot, uvs=[(t0 * ra, sa), (t1 * ra, sa), (t1 * rb, sb), (t0 * rb, sb)], out=mid)

    def lathe(self, c, prof, segs, slot, z0=0.0):
        """Surface of revolution about local z through c: prof = [(r, z), ...] bottom to top."""
        cx, cy = c
        s = 0.0; acc = [0.0]
        for k in range(1, len(prof)):
            s += math.hypot(prof[k][0] - prof[k - 1][0], prof[k][1] - prof[k - 1][1]); acc.append(s)
        for k in range(len(prof) - 1):
            (ra, za), (rb, zb) = prof[k], prof[k + 1]
            mid = self.W((cx, cy, (za + zb) / 2))
            for i in range(segs):
                t0 = 2 * math.pi * i / segs; t1 = 2 * math.pi * (i + 1) / segs
                P = lambda r, t, z: self.W((cx + r * math.cos(t), cy + r * math.sin(t), z))
                pts = [P(ra, t0, za), P(ra, t1, za), P(rb, t1, zb), P(rb, t0, zb)]
                uvs = [(t0 * max(ra, rb), acc[k]), (t1 * max(ra, rb), acc[k]), (t1 * max(ra, rb), acc[k + 1]), (t0 * max(ra, rb), acc[k + 1])]
                if ra < 1e-6:
                    pts = pts[1:]; uvs = uvs[1:]
                elif rb < 1e-6:
                    pts = pts[:3]; uvs = uvs[:3]
                # outward: away from the axis
                outd = Vector((math.cos((t0 + t1) / 2), math.sin((t0 + t1) / 2), 0))
                self.face(pts, slot, uvs=uvs, out=("dir", self.Wd(outd) if (ra + rb) > 1e-6 else self.Wd((0, 0, 1))))

    def extrude(self, poly2d, depth, slot, plane="xz", y0=0.0, cap_slot=None, side_slot=None):
        """A flat polygon (in the local xz plane) given thickness along +y from y0. Planar UVs on every face."""
        A = [self.W((x, y0, z)) for x, z in poly2d]
        B = [self.W((x, y0 + depth, z)) for x, z in poly2d]
        c = sum(A + B, Vector()) / (2 * len(A))
        self.face(list(A), cap_slot or slot, out=c)
        self.face(list(B), cap_slot or slot, out=c)
        n = len(A)
        for i in range(n):
            j = (i + 1) % n
            self.face([A[i], A[j], B[j], B[i]], side_slot or slot, out=c)


def _band_for(width, wood):
    if wood == "raw":
        return "beam_wide_raw" if width > 0.22 else ("beam_narrow_raw" if width > 0.12 else "strip_raw")
    if wood == "dark":
        return "beam_wide_dark" if width > 0.22 else ("beam_narrow_weathered" if width > 0.12 else "strip_weathered")
    return "beam_wide_weathered" if width > 0.22 else ("beam_narrow_weathered" if width > 0.12 else "strip_weathered")


# ====================================================================================== mesh, materials, export

SLOT_ORDER = ["plaster_clean", "plaster_stained", "plaster_whitewash", "limestone_rough", "riverstone_wall",
              "slate_roof", "thatch", "trim_timber", "trim_stone", "oak_weathered", "oak_new", "iron_worn", "brass",
              "linen", "market_detail"]


def to_object(g, name):
    """Turns the face list into one triangulated mesh object with UV0 and material slots named after the library."""
    slots = [s for s in SLOT_ORDER if any(f[2] == s for f in g.faces)]
    slots += sorted({f[2] for f in g.faces} - set(slots))
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    for pts, uvs, slot in g.faces:
        vs = [bm.verts.new(p) for p in pts]
        try:
            f = bm.faces.new(vs)
        except ValueError:
            continue
        f.material_index = slots.index(slot)
        for lp, uv in zip(f.loops, uvs):
            lp[uvl].uv = uv
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
    bmesh.ops.triangulate(bm, faces=bm.faces, quad_method="BEAUTY", ngon_method="BEAUTY")
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    for s in slots:
        m = bpy.data.materials.get(s) or bpy.data.materials.new(s)
        me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    # Smooth across shallow angles only (round towers, wheel rims, thatch rolls); boxes keep hard edges.
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.view_layer.objects:
        o.select_set(o == ob)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))
    add_wear(ob, seed=sum(map(ord, name.split("_LOD")[0])))
    return ob


# ====================================================================================== the `wear` vertex colours

WEAR = dict(mud_h=0.42, grime_h=1.3)


def add_wear(ob, seed=0):
    """Point-domain colour attribute `wear` (linear floats, 0 = clean):
    R damp and mud splashed up from the ground (strong at z = 0, gone by about 0.4 m, broken by noise);
    G grime: more low down, under overhangs and on down-facing faces, plus broken patches everywhere;
    B weathering: faces turned up to the sky that nothing shelters (an upward ray from the vertex hits nothing);
    sheltered tops (the counter under the awning, goods) get only a little."""
    from mathutils.bvhtree import BVHTree
    from mathutils import noise
    me = ob.data
    verts = [ob.matrix_world @ v.co for v in me.vertices]
    bvh = BVHTree.FromPolygons(verts, [tuple(p.vertices) for p in me.polygons])
    off = Vector((seed * 0.37 % 13, seed * 0.71 % 17, 0.0))
    if "wear" in me.color_attributes:
        me.color_attributes.remove(me.color_attributes["wear"])
    attr = me.color_attributes.new("wear", "FLOAT_COLOR", "POINT")
    cols = []
    for v, co in zip(me.vertices, verts):
        n = (ob.matrix_world.to_3x3() @ v.normal).normalized()
        z = co.z
        n1 = noise.noise(co * 3.1 + off); n2 = noise.noise(co * 1.7 + off + Vector((5, 1, 2)))
        n3 = noise.noise(co * 2.3 + off + Vector((9, 3, 7)))
        hit = bvh.ray_cast(co + n * 0.004 + Vector((0, 0, 0.004)), Vector((0, 0, 1)), 6.0)[0]
        sheltered = hit is not None
        mud = max(0.0, min(1.0, (WEAR["mud_h"] - z) / WEAR["mud_h"])) ** 1.4
        r = max(0.0, min(1.0, mud * (0.75 + 0.35 * n1)))
        low = max(0.0, min(1.0, (WEAR["grime_h"] - z) / WEAR["grime_h"]))
        g = 0.04 + 0.22 * low + 0.25 * max(0.0, -n.z) + 0.10 * (1 if sheltered else 0) + 0.25 * max(0.0, n2)
        g = max(0.0, min(1.0, g))
        top = max(0.0, n.z) ** 1.5
        b = top * (1.0 if not sheltered else 0.15) * (0.6 + 0.4 * (0.5 + 0.5 * n3))
        b = max(0.0, min(1.0, b + (0.12 * (1 - abs(n.z)) if not sheltered else 0.0)))
        cols.extend((r, g, b, 1.0))
    attr.data.foreach_set("color", cols)
    me.color_attributes.active_color = attr
    me.color_attributes.render_color_index = me.color_attributes.find("wear")


def tri_count(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def _files(name):
    if name in _LIB:
        d = _LIB[name]
        return {k: os.path.join(LIBDIR, v) for k, v in d["files"].items()}, float(d["tile_m"])
    if name in _TRIMS:
        d = _TRIMS[name]
        return {k: os.path.join(LIBDIR, v) for k, v in d["files"].items()}, SHEET_M
    if name == "market_detail":
        p = os.path.join(HERE, "maps", "market_detail", "T_market_detail_%s.png")
        return {k: p % k for k in ("BaseColor", "Normal", "Mask")}, 1.0
    raise KeyError(name)


def render_material(name, glow=6.0):
    """Principled material for previews, reading the maps the way Unity's Lit shader will."""
    key = "R_" + name
    if key in bpy.data.materials:
        return bpy.data.materials[key]
    files, tile = _files(name)
    m = bpy.data.materials.new(key); m.use_nodes = True
    nt = m.node_tree; n = nt.nodes; L = nt.links
    n.clear()
    out = n.new("ShaderNodeOutputMaterial"); b = n.new("ShaderNodeBsdfPrincipled"); L.new(b.outputs[0], out.inputs[0])
    tc = n.new("ShaderNodeTexCoord"); mp = n.new("ShaderNodeMapping"); L.new(tc.outputs["UV"], mp.inputs[0])
    mp.inputs["Scale"].default_value = (1 / tile, 1 / tile, 1)
    def tex(k, cs):
        t = n.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(files[k], check_existing=True)
        t.image.colorspace_settings.name = cs
        if cs == "Non-Color":
            t.image.alpha_mode = "CHANNEL_PACKED"
        L.new(mp.outputs[0], t.inputs[0]); return t
    c = tex("BaseColor", "sRGB")
    # How the `wear` colours are meant to be used in Unity (see NOTES.md): mud tint by R, grime darken by G,
    # sun-bleach by B. The previews do the same so the renders show the wear.
    at = n.new("ShaderNodeAttribute"); at.attribute_name = "wear"
    sw = n.new("ShaderNodeSeparateColor"); L.new(at.outputs["Color"], sw.inputs[0])
    def mix(a_sock, col, fac_sock, k, blend="MIX"):
        mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = blend
        mm = n.new("ShaderNodeMath"); mm.operation = "MULTIPLY"; mm.inputs[1].default_value = k
        L.new(fac_sock, mm.inputs[0]); L.new(mm.outputs[0], mx.inputs["Factor"])
        L.new(a_sock, mx.inputs[6]); mx.inputs[7].default_value = col
        return mx.outputs[2]
    c1 = mix(c.outputs[0], (0.075, 0.055, 0.035, 1), sw.outputs[0], 0.80)             # mud
    c2 = mix(c1, (0.55, 0.50, 0.44, 1), sw.outputs[1], 0.85, "MULTIPLY")              # grime
    c3 = mix(c2, (0.42, 0.41, 0.38, 1), sw.outputs[2], 0.40)                          # sun and rain bleach
    L.new(c3, b.inputs["Base Color"])
    k = tex("Mask", "Non-Color"); sp = n.new("ShaderNodeSeparateColor"); L.new(k.outputs["Color"], sp.inputs[0])
    L.new(sp.outputs[0], b.inputs["Metallic"])
    inv = n.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1.0
    L.new(k.outputs["Alpha"], inv.inputs[1]); L.new(inv.outputs[0], b.inputs["Roughness"])
    nm_t = tex("Normal", "Non-Color"); nm = n.new("ShaderNodeNormalMap"); L.new(nm_t.outputs[0], nm.inputs["Color"])
    L.new(nm.outputs[0], b.inputs["Normal"])
    if "Emission" in files:
        e = tex("Emission", "sRGB"); L.new(e.outputs[0], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = glow
    return m


def swap_render_materials(ob, on):
    me = ob.data
    for i, m in enumerate(me.materials):
        base = m.name[2:] if m.name.startswith("R_") else m.name
        me.materials[i] = render_material(base) if on else (bpy.data.materials.get(base) or bpy.data.materials.new(base))


def export_fbx(objs, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_tspace=True, add_leaf_bones=False,
                             bake_anim=False, path_mode="STRIP", embed_textures=False,
                             colors_type="LINEAR", prioritize_active_color=True)


# ====================================================================================== renders

def _gpu(sc):
    try:
        prefs = bpy.context.preferences.addons["cycles"].preferences
        prefs.compute_device_type = "OPTIX"; prefs.get_devices()
        for d in prefs.devices:
            d.use = d.type == "OPTIX"
        sc.cycles.device = "GPU"
    except Exception as e:
        print("GPU not available:", e)


def _figure():
    m = bpy.data.materials.new("scale_figure"); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (0.30, 0.31, 0.34, 1)
    b.inputs["Roughness"].default_value = 0.9
    obs = []
    def add(op, **kw):
        op(**kw); o = bpy.context.active_object; o.data.materials.append(m); obs.append(o); return o
    add(bpy.ops.mesh.primitive_cube_add, size=1, location=(-0.09, 0, 0.43)).scale = (0.15, 0.17, 0.86)
    add(bpy.ops.mesh.primitive_cube_add, size=1, location=(0.09, 0, 0.43)).scale = (0.15, 0.17, 0.86)
    add(bpy.ops.mesh.primitive_cube_add, size=1, location=(0, 0, 1.17)).scale = (0.42, 0.22, 0.62)
    add(bpy.ops.mesh.primitive_cube_add, size=1, location=(-0.27, 0, 1.12)).scale = (0.11, 0.13, 0.70)
    add(bpy.ops.mesh.primitive_cube_add, size=1, location=(0.27, 0, 1.12)).scale = (0.11, 0.13, 0.70)
    add(bpy.ops.mesh.primitive_uv_sphere_add, radius=0.115, location=(0, 0, 1.685), segments=16, ring_count=10)
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.join()
    f = bpy.context.active_object; f.name = "scale_figure_1p8m"
    return f


def bounds(obs):
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi


def render_preview(name, ob, out_png, res=640, samples=40, side_yaw=90, tmp_dir=None):
    """Four views side by side: three-quarter from the game camera (50 deg down), front, side (the 1.8 m figure stands
    at the front-right corner), then the three-quarter view again showing the raw `wear` colours (R mud, G grime,
    B weathering; black = clean)."""
    import numpy as np
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; _gpu(sc)
    sc.cycles.samples = samples; sc.cycles.use_denoising = True
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.image_settings.file_format = "PNG"
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    w = bpy.data.worlds.new("w"); w.use_nodes = True; sc.world = w
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.42, 0.44, 0.48, 1); bg.inputs[1].default_value = 0.6
    lo, hi = bounds([ob])
    size = (hi - lo).length
    bpy.ops.mesh.primitive_plane_add(size=max(60, size * 12), location=(0, 0, min(0.0, lo.z) - 0.002))
    ground = bpy.context.active_object
    gm = bpy.data.materials.new("ground"); gm.use_nodes = True
    gb = gm.node_tree.nodes["Principled BSDF"]; gb.inputs["Base Color"].default_value = (0.36, 0.34, 0.31, 1)
    gb.inputs["Roughness"].default_value = 1.0
    ground.data.materials.append(gm)
    extra = [ground]
    def sun(rot, energy, color, angle):
        d = bpy.data.lights.new("sun", "SUN"); d.energy = energy; d.color = color; d.angle = math.radians(angle)
        o = bpy.data.objects.new("sun", d); sc.collection.objects.link(o)
        o.rotation_euler = [math.radians(a) for a in rot]; return o
    extra += [sun((50, 0, 130), 3.6, (1.0, 0.92, 0.80), 4), sun((65, 0, -60), 0.8, (0.75, 0.85, 1.0), 25)]
    fig = _figure(); extra.append(fig)
    fig.location = (hi.x + 0.6, lo.y - 0.2, 0); bpy.context.view_layer.update()
    cam_d = bpy.data.cameras.new("cam"); cam_d.lens = 50
    cam = bpy.data.objects.new("cam", cam_d); sc.collection.objects.link(cam); sc.camera = cam; extra.append(cam)
    tmp_dir = tmp_dir or os.path.dirname(out_png)
    shots = []
    wear_m = bpy.data.materials.get("wear_view")
    if wear_m is None:
        wear_m = bpy.data.materials.new("wear_view"); wear_m.use_nodes = True
        nt = wear_m.node_tree; nt.nodes.clear()
        o_ = nt.nodes.new("ShaderNodeOutputMaterial"); e_ = nt.nodes.new("ShaderNodeEmission")
        a_ = nt.nodes.new("ShaderNodeAttribute"); a_.attribute_name = "wear"
        nt.links.new(a_.outputs["Color"], e_.inputs["Color"]); nt.links.new(e_.outputs[0], o_.inputs[0])
    keep = list(ob.data.materials)
    for tag, pitch, yaw in (("34", 50, 45), ("front", 6, 0), ("side", 6, side_yaw), ("wear", 50, 45)):
        if tag == "wear":
            for i in range(len(ob.data.materials)):
                ob.data.materials[i] = wear_m
            fig.hide_render = True
        blo, bhi = bounds([ob, fig])
        c = (blo + bhi) / 2; r = (bhi - blo).length / 2
        dist = r / math.sin(cam_d.angle / 2) * 1.02
        pr, yr = math.radians(pitch), math.radians(yaw)
        d = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))
        cam.location = c + d * dist
        cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
        cam_d.clip_end = dist * 4 + 100; cam_d.clip_start = 0.05
        p = os.path.join(tmp_dir, "_%s_%s.png" % (name, tag)); sc.render.filepath = p
        bpy.ops.render.render(write_still=True); shots.append(p)
    for i, m in enumerate(keep):
        ob.data.materials[i] = m
    imgs = []
    for p in shots:
        im = bpy.data.images.load(p); a = np.empty(res * res * 4, np.float32); im.pixels.foreach_get(a)
        imgs.append(a.reshape(res, res, 4)); bpy.data.images.remove(im); os.remove(p)
    sheet = np.concatenate(imgs, 1)
    o = bpy.data.images.new("sheet", res * len(imgs), res, alpha=False)
    o.pixels.foreach_set(sheet.ravel()); o.filepath_raw = out_png; o.file_format = "PNG"; o.save()
    bpy.data.images.remove(o)
    for x in extra:
        bpy.data.objects.remove(x, do_unlink=True)
    return out_png
