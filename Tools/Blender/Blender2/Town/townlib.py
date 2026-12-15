"""Town set geometry: low-poly building parts with UVs laid out for the shared material library.

Every face belongs to one material slot named after the library material it uses (plaster_clean, trim_timber, ...).
UV0 is in metres for every library material and trim sheet (Unity tiling = 1 / tile size, as the library says);
the town_detail / town_glow atlas uses plain atlas UVs (tiling 1). Faces are built in world space through a transform
stack, so planar UVs run continuously across neighbouring parts.

The `wear` colour attribute (per face corner, linear 0..1; copied from Boomtown/boomlib.py, Old Dell meanings):
  R = damp and splash at the wall feet (lower than the Diggings, stronger on stone),
  G = soot and grime (above chimney tops and down the stacks, under the eaves, round doors, streaks below sills),
  B = moss and weathering on faces that look up, strongest on north-facing (-y) roof slopes, plus sills and wall tops.
It is computed from each corner's position and face normal plus the piece's own grime sources (Geo.grime_*), after
the mesh is cut at a few heights (Geo.zcuts) so the gradients have vertices to live on.

Blender axes: x along a building's length, y its depth (the front, with the door, faces -y), z up; the origin is the
middle of the footprint on the ground, as the old kit had it.
"""
import math, os, sys, json, random
import bpy, bmesh
from mathutils import Vector, Matrix, noise as mnoise

HERE = os.path.dirname(os.path.abspath(__file__))
LIBDIR = os.path.join(os.path.dirname(HERE), "materials")
sys.path.insert(0, LIBDIR)
sys.path.insert(0, HERE)
import detail  # noqa: E402  (atlas cells)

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


class Geo:
    def __init__(self, lod=0, seed=1):
        self.faces = []          # (points, uvs, slot)
        self.M = Matrix.Identity(4); self.stack = []
        self.lod = lod
        self.rng = random.Random(seed)
        self.seed = seed
        # wear settings (see the module docstring); pieces change them
        self.damp_h = 0.4        # how high damp and splash reach on average (m): Old Dell is paved and drained
        self.damp_k = 1.0        # strength of the damp (0 on pieces that sit up on a roof)
        self.moss = 0.75         # strength of B
        self.under = 0.35        # G on faces that look down (soffits, the underside of eaves and jetties)
        self.grime = []          # ("sphere", c, r, k) | ("box", lo, hi, fall, k) | ("streak", lo, hi, fall, k)
        self.zcuts = [0.2]         # cut through everything (the damp at the very foot: door leaves, posts, plinths)
        self.grid = 1.5            # roof tops are also cut on a grid of this size (moss patches, soot round stacks)
        self.big_zcuts = [0.6]     # extra heights cut through the walls only (top of the damp; the grime under the eaves)

    # ------------------------------------------------------------------ wear sources (world space)
    def grime_sphere(self, c, r, k=1.0):
        self.grime.append(("sphere", self.W(c), r, k))

    def _wbox(self, lo, hi):
        a, b = self.W(lo), self.W(hi)
        return (Vector((min(a.x, b.x), min(a.y, b.y), min(a.z, b.z))), Vector((max(a.x, b.x), max(a.y, b.y), max(a.z, b.z))))

    def grime_box(self, lo, hi, fall=0.3, k=1.0):
        self.grime.append(("box",) + self._wbox(lo, hi) + (fall, k))

    def grime_streak(self, lo, hi, fall=0.08, k=1.0):
        """Dirt washed down a wall from a ledge: full at the box's top, fading to nothing at its bottom, broken into
        vertical runs by noise across the wall; soft at the sides (fall)."""
        self.grime.append(("streak",) + self._wbox(lo, hi) + (fall, k))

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

    def atlas_quad(self, a, b, c, d, cell, slot="town_detail", facing=None, flipu=False):
        """A quad mapped onto one atlas cell: a -> (u0, v0), b -> (u1, v0), c -> (u1, v1), d -> (u0, v1)."""
        u0, v0, u1, v1 = detail.cell_uv(cell)
        if flipu:
            u0, u1 = u1, u0
        self.quad(a, b, c, d, slot, facing=facing, uvs=[(u0, v0), (u1, v0), (u1, v1), (u0, v1)])

    def atlas_slab(self, lo, hi, cell, edge_slot="trim_timber", edge_band="strip_weathered", slot="town_detail",
                   front="-y", back_cell=None):
        """A thin board (x by z face, thickness in y) showing an atlas cell on its front (and back) face."""
        x0, y0, z0 = lo; x1, y1, z1 = hi
        if front == "-y":
            self.atlas_quad((x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1), cell, slot, facing=(0, -1, 0))
        self.atlas_quad((x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1), back_cell or cell, slot, facing=(0, 1, 0))
        self.trim_block(lo, hi, edge_band, skip="-y+y", slot=edge_slot)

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
        if ends:
            v0, v1 = band_m("trim_timber", _band_for(max(w, h), wood))
            for P, sgn in ((P0, -1), (P1, 1)):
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

    def cone_courses(self, c, radii_z, segs, slot, step=0.375, a0=0.0):
        """A conical slate roof whose slates keep their real size up to the top: the profile radii_z (eave to tip) is
        cut into bands every `step` m of slant (a whole number of the library's 0.125 m courses, so band edges fall on
        course lines), and inside each band U is the arc length at the band's middle radius, with a fresh offset per
        band (the joints break bond, as real courses do). cone_rings instead lets U shrink to nothing at the tip, so
        the joints vanish and only the courses show, as rings."""
        cx, cy = c
        # the profile as a polyline in (r, z) with slant distance
        acc = [0.0]
        for k in range(1, len(radii_z)):
            acc.append(acc[-1] + math.hypot(radii_z[k][0] - radii_z[k - 1][0], radii_z[k][1] - radii_z[k - 1][1]))
        def at(sl):
            for k in range(1, len(acc)):
                if sl <= acc[k] + 1e-9:
                    t = (sl - acc[k - 1]) / max(acc[k] - acc[k - 1], 1e-9)
                    (ra, za), (rb, zb) = radii_z[k - 1], radii_z[k]
                    return ra + (rb - ra) * t, za + (zb - za) * t
            return radii_z[-1]
        cuts = [0.0]
        while cuts[-1] + step < acc[-1] - 0.05:
            cuts.append(cuts[-1] + step)
        cuts = sorted(set(cuts + [a for a in acc[1:-1]] + [acc[-1]]))   # keep the profile's own corners too
        for k in range(len(cuts) - 1):
            sa, sb = cuts[k], cuts[k + 1]
            (ra, za), (rb, zb) = at(sa), at(sb)
            rm = max((ra + rb) / 2, 0.15)
            uo = self.rng.random() * 3.0
            mid = self.W((cx, cy, (za + zb) / 2 - 1.0))
            for i in range(segs):
                t0 = a0 + 2 * math.pi * i / segs; t1 = a0 + 2 * math.pi * (i + 1) / segs
                pa0 = self.W((cx + ra * math.cos(t0), cy + ra * math.sin(t0), za))
                pa1 = self.W((cx + ra * math.cos(t1), cy + ra * math.sin(t1), za))
                pb0 = self.W((cx + rb * math.cos(t0), cy + rb * math.sin(t0), zb))
                pb1 = self.W((cx + rb * math.cos(t1), cy + rb * math.sin(t1), zb))
                if rb < 1e-6:
                    self.face([pa0, pa1, pb0], slot, uvs=[(uo + t0 * rm, sa), (uo + t1 * rm, sa), (uo + (t0 + t1) / 2 * rm, sb)], out=mid)
                else:
                    self.face([pa0, pa1, pb1, pb0], slot, uvs=[(uo + t0 * rm, sa), (uo + t1 * rm, sa), (uo + t1 * rm, sb), (uo + t0 * rm, sb)], out=mid)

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


# ====================================================================================== mesh, wear, materials, export

SLOT_ORDER = ["plaster_clean", "plaster_stained", "plaster_whitewash", "limestone_rough", "riverstone_wall",
              "slate_roof", "thatch", "trim_timber", "trim_stone", "oak_weathered", "oak_new", "iron_worn", "brass",
              "linen", "town_detail", "town_glow"]


STONE_SLOTS = ("limestone_rough", "riverstone_wall", "trim_stone", "plaster_whitewash")
WALL_SLOTS = {"plaster_clean", "plaster_stained", "plaster_whitewash", "limestone_rough", "riverstone_wall"}
ROOF_SLOTS = ("slate_roof", "thatch")


def _ss(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def _n(p, f, s):
    """mathutils Perlin noise, about -1..1, at frequency f (1/m), offset by the piece's seed."""
    return mnoise.noise(Vector((p.x * f + s * 1.37, p.y * f - s * 0.71, p.z * f + s * 0.29)))


def wear_at(g, p, n, slot):
    """The wear colour (R damp, G soot/grime, B moss; 0 = clean) at world point p on a face with normal n."""
    s = g.seed % 97
    # R: rising damp and rain splash at the wall feet, ragged along the wall; stronger and higher on stone (timber and
    # plaster only get the splash, under 0.2 m, so tall parts with no vertex in between do not smear it upward).
    stone = slot in STONE_SLOTS
    hgt = g.damp_h * (1.0 if stone else 0.45) * (1.0 + 0.25 * _n(p, 1.1, s) + 0.1 * _n(p, 4.5, s + 3))
    hgt = max(0.12, hgt)
    r = 1.0 - _ss(0.55 * hgt, hgt, p.z)
    r *= (0.85 if stone else 0.6) + 0.15 * _n(p, 6.0, s + 5)
    if stone and n.z > 0.6 and p.z < 0.25:                      # stone steps and post pads at the ground stay damp
        r = max(r, 0.6 * (1.0 - _ss(0.05, 0.25, p.z)))
    r = max(0.0, min(1.0, r * g.damp_k))
    # G: soot and grime sources, plus faces that look down (under eaves, soffits, jetties).
    gr = 0.0
    for e in g.grime:
        if e[0] == "sphere":
            _, c, rad, k = e
            d = (p - c).length / rad
            gr += k * (1.0 - _ss(0.0, 1.0, d * (0.85 + 0.3 * _n(p, 3.0, s + 7))))
        else:
            _, lo, hi, fall, k = e
            q = Vector((max(lo.x - p.x, 0, p.x - hi.x), max(lo.y - p.y, 0, p.y - hi.y), max(lo.z - p.z, 0, p.z - hi.z)))
            if e[0] == "box":
                gr += k * (1.0 - _ss(0.0, fall, q.length * (0.8 + 0.4 * _n(p, 2.5, s + 9))))
            else:   # streak: strongest just under the top, fading downward, in vertical runs
                if p.z > hi.z + 0.15 or p.z < lo.z:      # the ledge itself (up to 15 cm over the top) is dirty too
                    continue
                side = 1.0 - _ss(0.0, fall, Vector((q.x, q.y, 0)).length)
                down = 1.0 - _ss(0.0, 1.0, max(0.0, hi.z - p.z) / max(hi.z - lo.z, 1e-3))
                runs = 0.55 + 0.45 * _n(Vector((p.x * 9.0, p.y * 9.0, p.z * 0.6)), 1.0, s + 15)
                gr += k * side * down * runs
    if n.z < -0.4:
        gr += g.under * (0.7 + 0.3 * _n(p, 4.0, s + 11))
    gr = max(0.0, min(1.0, gr))
    # B: moss and weathering where the face looks up: north-facing (-y) roof slopes most, flat sills, copings and
    # wall tops next, south slopes little; less where it is damp at the foot (that reads as R).
    up = _ss(0.15, 0.8, n.z)
    north = _ss(-0.15, 0.65, -n.y)
    flat = 0.6 * _ss(0.88, 0.98, n.z)
    patch = _ss(-0.35, 0.45, _n(p, 0.7, s + 13) + 0.5 * _n(p, 2.2, s + 17))          # moss grows in patches
    b = up * max(flat, 0.1 + 0.9 * north) * g.moss * (0.15 + 0.85 * patch)
    if slot in ("iron_worn", "brass", "town_glow", "town_detail"):
        b *= 0.25
    elif slot in ROOF_SLOTS or stone:
        b *= 1.0
    else:
        b *= 0.7                                                # timber and plaster ledges hold less moss
    b = max(0.0, min(1.0, b * (1.0 - 0.6 * r)))
    return r, gr, b


def to_object(g, name):
    """Turns the face list into one triangulated mesh object with UV0, material slots named after the library, and
    the `wear` colour attribute (face corners, linear)."""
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
    # Cut every face that spans one of the low heights (the damp at the foot), the walls at the piece's eave heights
    # and the roof tops on a grid, so the wear gradients and the moss and soot patches have vertices to live on.
    # Timbers, ironwork and the backs of roofs are not gridded, which keeps the triangle count down.
    for z in g.zcuts:
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=geom, dist=0.004, plane_co=(0, 0, z), plane_no=(0, 0, 1))
    def cut(faces_fn, ax, c):
        fs = [f for f in faces_fn() if min(v.co[ax] for v in f.verts) < c - 0.02 and max(v.co[ax] for v in f.verts) > c + 0.02]
        if fs:
            es = list({e for f in fs for e in f.edges}); vs = list({v for f in fs for v in f.verts})
            pc = [0.0, 0.0, 0.0]; pc[ax] = c; pn = [0.0, 0.0, 0.0]; pn[ax] = 1.0
            bmesh.ops.bisect_plane(bm, geom=vs + es + fs, dist=0.004, plane_co=pc, plane_no=pn)
    walls = lambda: [f for f in bm.faces if slots[f.material_index] in WALL_SLOTS]
    for z in g.big_zcuts:
        cut(walls, 2, z)
    if g.grid:
        def roofs():
            bm.normal_update()
            return [f for f in bm.faces if slots[f.material_index] in ROOF_SLOTS and f.normal.z > 0.2]
        co = [v.co for f in roofs() for v in f.verts]
        if co:
            for ax in (0, 1):
                lo = min(c[ax] for c in co); hi = max(c[ax] for c in co)
                gs = g.grid * (2 if g.lod else 1)          # LOD1 is seen from further off: a coarser grid
                for k in range(math.floor(lo / gs), math.ceil(hi / gs) + 1):
                    cut(roofs, ax, (k + 0.5) * gs)
    bmesh.ops.triangulate(bm, faces=bm.faces, quad_method="BEAUTY", ngon_method="BEAUTY")
    # Drop slivers the cuts may leave.
    bmesh.ops.dissolve_degenerate(bm, dist=0.0002, edges=bm.edges[:])
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    bm.normal_update()
    cl = bm.loops.layers.float_color.new("wear")
    # Moss needs rain: an up-facing face with anything above it (a porch deck, the taproom floor, a sill under a
    # jetty) is sheltered and keeps only a trace of B.
    from mathutils.bvhtree import BVHTree
    bvh = BVHTree.FromBMesh(bm)
    for f in bm.faces:
        n = f.normal
        slot = slots[f.material_index]
        shelter = 1.0
        if n.z > 0.15:
            hit = bvh.ray_cast(f.calc_center_median() + n * 0.01, Vector((0, 0, 1)), 40.0)
            if hit[0] is not None:
                shelter = 0.1
        for lp in f.loops:
            r, gr, b = wear_at(g, lp.vert.co, n, slot)
            lp[cl] = (r, gr, b * shelter, 1.0)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    me.color_attributes.active_color = me.color_attributes["wear"]
    me.color_attributes.render_color_index = me.color_attributes.active_color_index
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
    return ob


def tri_count(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def _files(name):
    if name in _LIB:
        d = _LIB[name]
        return {k: os.path.join(LIBDIR, v) for k, v in d["files"].items()}, float(d["tile_m"])
    if name in _TRIMS:
        d = _TRIMS[name]
        return {k: os.path.join(LIBDIR, v) for k, v in d["files"].items()}, SHEET_M
    if name in ("town_detail", "town_glow"):
        p = os.path.join(HERE, "maps", "town_detail", "T_town_detail_%s.png")
        f = {k: p % k for k in ("BaseColor", "Normal", "Mask")}
        if name == "town_glow":
            f["Emission"] = p % "Emission"
        return f, 1.0
    raise KeyError(name)


# The preview's version of the wear blend (Batch 11's shader should do the same; see NOTES.md). Linear colours.
WEAR_DAMP = (0.050, 0.044, 0.036)     # damp darkening and splash, a dark earthy grey-brown
WEAR_SOOT = (0.020, 0.018, 0.016)     # soot and grime (as Boomtown)
WEAR_MOSS = (0.085, 0.10, 0.030)      # moss and lichen, olive (lighter than wet slate, darker than limestone)
WEAR_K = (0.6, 0.85, 0.75)            # how far each channel pulls the colour at full strength (R, G, B)


def render_material(name, glow=6.0, wear=True):
    """Principled material for previews, reading the maps the way Unity's Lit shader will, with the wear blend."""
    key = "R_" + name + ("" if wear else "_nowear")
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
    k = tex("Mask", "Non-Color"); sp = n.new("ShaderNodeSeparateColor"); L.new(k.outputs["Color"], sp.inputs[0])
    L.new(sp.outputs[0], b.inputs["Metallic"])
    inv = n.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1.0
    L.new(k.outputs["Alpha"], inv.inputs[1])
    col_out = c.outputs[0]; rough_out = inv.outputs[0]
    if wear:
        va = n.new("ShaderNodeVertexColor"); va.layer_name = "wear"
        ws = n.new("ShaderNodeSeparateColor"); L.new(va.outputs["Color"], ws.inputs[0])
        # B first (moss under the dirt), then G (soot and grime), then R (damp on top).
        for ch, colr, kk in ((2, WEAR_MOSS, WEAR_K[2]), (1, WEAR_SOOT, WEAR_K[1]), (0, WEAR_DAMP, WEAR_K[0])):
            f = n.new("ShaderNodeMath"); f.operation = "MULTIPLY"; f.inputs[1].default_value = kk
            L.new(ws.outputs[ch], f.inputs[0])
            mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MIX"
            L.new(f.outputs[0], mx.inputs[0]); L.new(col_out, mx.inputs[6]); mx.inputs[7].default_value = colr + (1,)
            col_out = mx.outputs[2]
        # Damp stone is a little shinier than dry.
        rm = n.new("ShaderNodeMix"); rm.data_type = "FLOAT"
        f2 = n.new("ShaderNodeMath"); f2.operation = "MULTIPLY"; f2.inputs[1].default_value = 0.4
        L.new(ws.outputs[0], f2.inputs[0]); L.new(f2.outputs[0], rm.inputs[0])
        L.new(rough_out, rm.inputs[2]); rm.inputs[3].default_value = 0.5
        rough_out = rm.outputs[0]
    L.new(col_out, b.inputs["Base Color"]); L.new(rough_out, b.inputs["Roughness"])
    nm_t = tex("Normal", "Non-Color"); nm = n.new("ShaderNodeNormalMap"); L.new(nm_t.outputs[0], nm.inputs["Color"])
    L.new(nm.outputs[0], b.inputs["Normal"])
    if "Emission" in files:
        e = tex("Emission", "sRGB"); L.new(e.outputs[0], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = glow
    return m


def wear_debug_material():
    """Shows the raw wear attribute as flat colour (R damp, G soot/grime, B moss) for the fourth preview panel."""
    if "R_wear_debug" in bpy.data.materials:
        return bpy.data.materials["R_wear_debug"]
    m = bpy.data.materials.new("R_wear_debug"); m.use_nodes = True
    n = m.node_tree.nodes; L = m.node_tree.links; n.clear()
    out = n.new("ShaderNodeOutputMaterial"); d = n.new("ShaderNodeBsdfDiffuse"); L.new(d.outputs[0], out.inputs[0])
    va = n.new("ShaderNodeVertexColor"); va.layer_name = "wear"
    add = n.new("ShaderNodeMix"); add.data_type = "RGBA"; add.blend_type = "ADD"; add.inputs[0].default_value = 1.0
    add.inputs[6].default_value = (0.06, 0.06, 0.06, 1); L.new(va.outputs["Color"], add.inputs[7])
    L.new(add.outputs[2], d.inputs["Color"])
    return m


def swap_render_materials(ob, on, debug=False):
    me = ob.data
    for i, m in enumerate(me.materials):
        base = m.name[2:] if m.name.startswith("R_") else m.name
        base = base.replace("_nowear", "")
        if not on:
            me.materials[i] = bpy.data.materials.get(base) or bpy.data.materials.new(base)
        elif debug:
            me.materials[i] = wear_debug_material()
        else:
            me.materials[i] = render_material(base)


def export_fbx(objs, path):
    """Same axes as the old kit; the wear attribute goes out as the FBX vertex colour (linear)."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_tspace=True, add_leaf_bones=False,
                             bake_anim=False, path_mode="STRIP", embed_textures=False, colors_type="LINEAR",
                             prioritize_active_color=True)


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
    """Four views side by side: three-quarter from the game camera (50 deg down), front, side (all with the wear
    blended into the materials), and the three-quarter view again showing the raw wear attribute (R damp, G soot and
    grime, B moss). The 1.8 m figure stands at the front-right corner in all of them."""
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
    for tag, pitch, yaw in (("34", 50, 45), ("front", 6, 0), ("side", 6, side_yaw), ("wear", 50, 45)):
        if tag == "wear":
            swap_render_materials(ob, True, debug=True)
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
    swap_render_materials(ob, True)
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
