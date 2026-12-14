"""Shared pipeline for the hand-built models in Tools/Blender/Models (see UNITY-NOTES.md).

A piece is a list of Parts. Each Part carries a low-poly mesh (with UVs in metres) and a matching high-poly mesh
(dense, displaced, with a 'gco' coordinate the procedural materials read). The pipeline joins them, packs UVs, bakes
high to low on the GPU (normal, AO, curvature, colour, roughness, metallic, glow), paints the final textures from those
bakes, makes LODs, renders previews and exports FBX and GLB.

Run only inside Blender: blender.exe --background --factory-startup --python <build script> -- <args>
"""
import bpy, bmesh, math, os, json, time
import numpy as np
from mathutils import Matrix, Vector

# ----------------------------------------------------------------------------------------------------------------------
# Noise (numpy, vectorised). All take points (n,3) and return values per point.
# ----------------------------------------------------------------------------------------------------------------------

def _hash(ix, iy, iz, seed):
    with np.errstate(over="ignore"):
        n = (ix.astype(np.uint32) * np.uint32(374761393) + iy.astype(np.uint32) * np.uint32(668265263)
             + iz.astype(np.uint32) * np.uint32(2246822519) + np.uint32((seed * 3266489917) & 0xFFFFFFFF))
        n = (n ^ (n >> np.uint32(13))) * np.uint32(1274126177)
        n = n ^ (n >> np.uint32(16))
    return n.astype(np.float64) / 4294967295.0


def vnoise(p, seed=0):
    """Value noise in 0..1."""
    p = np.asarray(p, dtype=np.float64)
    i = np.floor(p).astype(np.int64)
    f = p - i
    f = f * f * (3 - 2 * f)
    out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1]) * (f[:, 2] if dz else 1 - f[:, 2])
                out = out + w * _hash(i[:, 0] + dx, i[:, 1] + dy, i[:, 2] + dz, seed)
    return out


def fbm(p, seed=0, octaves=4, gain=0.5, lac=2.0):
    """Fractal noise, roughly -1..1."""
    p = np.asarray(p, dtype=np.float64)
    a, s, tot = 1.0, 0.0, 0.0
    for o in range(octaves):
        s = s + a * (vnoise(p, seed + o * 17) * 2 - 1)
        tot += a
        a *= gain
        p = p * lac
    return s / tot


def worley(p, seed=0, jitter=1.0):
    """Returns (F1 distance, F2-F1, cell hash 0..1, facet): facet is a tilted-plane value per cell, so neighbouring
    cells meet in creases, like the flat cuts an adze or a pick leaves."""
    p = np.asarray(p, dtype=np.float64)
    n = len(p)
    out = [np.empty(n) for _ in range(4)]
    for a in range(0, n, 200000):
        q = p[a:a + 200000]
        i = np.floor(q).astype(np.int64)
        d1 = np.full(len(q), 1e9); d2 = np.full(len(q), 1e9)
        hid = np.zeros(len(q)); fac = np.zeros(len(q))
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                for dz in (-1, 0, 1):
                    cx, cy, cz = i[:, 0] + dx, i[:, 1] + dy, i[:, 2] + dz
                    fx = cx + 0.5 + (_hash(cx, cy, cz, seed) - 0.5) * jitter
                    fy = cy + 0.5 + (_hash(cx, cy, cz, seed + 1) - 0.5) * jitter
                    fz = cz + 0.5 + (_hash(cx, cy, cz, seed + 2) - 0.5) * jitter
                    rx, ry, rz = q[:, 0] - fx, q[:, 1] - fy, q[:, 2] - fz
                    d = np.sqrt(rx * rx + ry * ry + rz * rz)
                    h = _hash(cx, cy, cz, seed + 3)
                    tx = _hash(cx, cy, cz, seed + 4) - 0.5; ty = _hash(cx, cy, cz, seed + 5) - 0.5
                    tz = _hash(cx, cy, cz, seed + 6) - 0.5
                    fv = rx * tx + ry * ty + rz * tz + (h - 0.5) * 0.6
                    closer = d < d1
                    d2 = np.where(closer, d1, np.minimum(d2, d))
                    hid = np.where(closer, h, hid); fac = np.where(closer, fv, fac)
                    d1 = np.where(closer, d, d1)
        out[0][a:a + 200000] = d1; out[1][a:a + 200000] = d2 - d1
        out[2][a:a + 200000] = hid; out[3][a:a + 200000] = fac
    return out


def facets(p, seed=0, k=1.0, tilt=1.0, hamp=0.5, concave=False):
    """Broken-rock facets, continuous: the upper (or, concave, lower) envelope of one tilted, slightly curved plane
    per cell. Convex gives split blocks meeting in creases; concave gives the scallops a pick leaves, with sharp
    ridges between. Unlike worley()'s facet there are no steps at cell borders, so it never reads as paving."""
    p = np.asarray(p, dtype=np.float64)
    out = np.empty(len(p))
    sg = -1.0 if concave else 1.0
    for a in range(0, len(p), 200000):
        q = p[a:a + 200000]
        i = np.floor(q).astype(np.int64)
        best = np.full(len(q), -1e9)
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                for dz in (-1, 0, 1):
                    cx, cy, cz = i[:, 0] + dx, i[:, 1] + dy, i[:, 2] + dz
                    rx = q[:, 0] - (cx + 0.5 + (_hash(cx, cy, cz, seed) - 0.5))
                    ry = q[:, 1] - (cy + 0.5 + (_hash(cx, cy, cz, seed + 1) - 0.5))
                    rz = q[:, 2] - (cz + 0.5 + (_hash(cx, cy, cz, seed + 2) - 0.5))
                    v = (_hash(cx, cy, cz, seed + 3) - 0.5) * hamp + tilt * (
                        rx * (_hash(cx, cy, cz, seed + 4) - 0.5) + ry * (_hash(cx, cy, cz, seed + 5) - 0.5)
                        + rz * (_hash(cx, cy, cz, seed + 6) - 0.5))
                    best = np.maximum(best, sg * v - k * (rx * rx + ry * ry + rz * rz))
        out[a:a + 200000] = sg * best
    return out


def smooth(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def rng(seed):
    return np.random.default_rng(seed)

# ----------------------------------------------------------------------------------------------------------------------
# Parts
# ----------------------------------------------------------------------------------------------------------------------

class Part:
    """lv/lf/luv: low-poly verts (n,3), face blocks [array (k, corners)], UVs per vertex in metres.
    hv/hf/hg: high-poly verts, face blocks and the 'gco' material coordinate. Either side may be None."""

    def __init__(self, mat, lv=None, lf=None, luv=None, hv=None, hf=None, hg=None, sharp=60.0, uvscale=1.0):
        self.mat, self.lv, self.lf, self.luv, self.hv, self.hf, self.hg = mat, lv, lf, luv, hv, hf, hg
        self.sharp, self.uvscale = sharp, uvscale

    def xf(self, m):
        m = np.array(m, dtype=np.float64)
        flip = np.linalg.det(m[:3, :3]) < 0
        for attr, fattr in (("lv", "lf"), ("hv", "hf")):
            v = getattr(self, attr)
            if v is not None:
                setattr(self, attr, v @ m[:3, :3].T + m[:3, 3])
                if flip:
                    setattr(self, fattr, [f[:, ::-1] for f in getattr(self, fattr)])
        return self

    def move(self, x=0.0, y=0.0, z=0.0):
        return self.xf(Matrix.Translation((x, y, z)))

    def rot(self, deg, axis="Z"):
        return self.xf(Matrix.Rotation(math.radians(deg), 4, axis))

    def place(self, origin, xdir, up=(0, 0, 1)):
        """Local X goes along xdir, local Z as near 'up' as it can."""
        x = Vector(xdir).normalized(); u = Vector(up)
        y = u.cross(x)
        if y.length < 1e-6:
            y = Vector((0, 1, 0)).cross(x) if abs(x.y) < 0.9 else Vector((1, 0, 0)).cross(x)
        y.normalize(); z = x.cross(y)
        m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = Vector(origin)
        return self.xf(m)

    def high_only(self):
        self.lv = self.lf = self.luv = None
        return self

    def copy(self):
        c = lambda a: None if a is None else (a.copy() if isinstance(a, np.ndarray) else [b.copy() for b in a])
        return Part(self.mat, c(self.lv), c(self.lf), c(self.luv), c(self.hv), c(self.hf), c(self.hg), self.sharp, self.uvscale)


def grid_faces(n, m, off=0, flip=False):
    i, j = np.meshgrid(np.arange(n - 1), np.arange(m - 1), indexing="ij")
    a = (i * m + j).ravel() + off
    q = np.stack([a, a + 1, a + m + 1, a + m], axis=1)
    return q[:, ::-1] if flip else q


def _orient(v, fblocks):
    """Flip all faces if the closed shape is inside out (signed volume)."""
    vol = 0.0
    for f in fblocks:
        p0 = v[f[:, 0]]
        for k in range(1, f.shape[1] - 1):
            vol += np.einsum("ij,ij->", p0, np.cross(v[f[:, k]], v[f[:, k + 1]]))
    return [f[:, ::-1] for f in fblocks] if vol < 0 else fblocks


def _frames(path, up):
    path = np.asarray(path, dtype=np.float64)
    t = np.gradient(path, axis=0)
    t /= np.linalg.norm(t, axis=1, keepdims=True)
    u = np.array(up, dtype=np.float64)
    us = []
    for i in range(len(path)):
        u = u - np.dot(u, t[i]) * t[i]
        if np.linalg.norm(u) < 1e-6:
            u = np.cross(t[i], [1, 0, 0]) if abs(t[i][0]) < 0.9 else np.cross(t[i], [0, 1, 0])
        u = u / np.linalg.norm(u)
        us.append(u)
    u = np.array(us)
    return t, np.cross(u, t), u


def _plen(pts, closed=False):
    d = np.linalg.norm(np.diff(pts, axis=0), axis=1)
    return np.concatenate([[0], np.cumsum(d)])


def resample(pts, res, closed=False):
    pts = np.asarray(pts, dtype=np.float64)
    if closed:
        pts = np.vstack([pts, pts[:1]])
    s = _plen(pts)
    n = max(2, int(math.ceil(s[-1] / res)))
    t = np.linspace(0, s[-1], n + 1)
    out = np.stack([np.interp(t, s, pts[:, k]) for k in range(pts.shape[1])], axis=1)
    return out[:-1] if closed else out


def _pnormals(prof):
    """Outward 2D normals of a closed anticlockwise profile."""
    nx = np.roll(prof, -1, axis=0) - np.roll(prof, 1, axis=0)
    n = np.stack([nx[:, 1], -nx[:, 0]], axis=1)
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)


def _sweep_grid(path, prof, up, scale=None):
    t, s, u = _frames(path, up)
    pc = np.vstack([prof, prof[:1]])
    pn = _pnormals(prof); pn = np.vstack([pn, pn[:1]])
    sc = np.ones(len(path)) if scale is None else np.asarray(scale, float)
    if sc.ndim == 1:
        sc = np.stack([sc, sc], 1)          # one number per station scales both ways; (n, 2) scales side and up apart
    v = (path[:, None, :] + sc[:, 0, None, None] * pc[None, :, 0, None] * s[:, None, :] + sc[:, 1, None, None] * pc[None, :, 1, None] * u[:, None, :])
    nrm = pn[None, :, 0, None] * s[:, None, :] + pn[None, :, 1, None] * u[:, None, :]
    sl = _plen(path); tl = _plen(pc)
    return v, nrm, sl, tl, (t, s, u), pc


def _caps(v, pc, frames, n, m, fan, uvoff):
    """End caps from the (already displaced) end rings. Returns verts, face blocks and local (a, b) coords."""
    vs, fs, ab = [], [], []
    off = n * m
    for end, i in ((0, 0), (1, n - 1)):
        ring = v[i, :-1]
        k = len(ring)
        if fan:
            # An inner ring just inside the edge keeps the cap flat: without it the smooth edge normal smears
            # across the whole end.
            c = ring.mean(axis=0, keepdims=True)
            ring2 = c + (ring - c) * 0.93
            idx = np.arange(k)
            quad = np.stack([off + idx, off + (idx + 1) % k, off + k + (idx + 1) % k, off + k + idx], axis=1)
            tri = np.stack([np.full(k, off + 2 * k), off + k + idx, off + k + (idx + 1) % k], axis=1)
            vs.append(np.vstack([ring, ring2, c]))
            fs.append(tri if end else tri[:, ::-1]); fs.append(quad[:, ::-1] if end else quad)
            cm = pc[:-1].mean(axis=0, keepdims=True)
            ab.append(np.vstack([pc[:-1], cm + (pc[:-1] - cm) * 0.93, cm]) + uvoff * (end + 1))
            off += 2 * k + 1
        else:
            ng = (off + np.arange(k))[None, :]
            vs.append(ring); fs.append(ng if end else ng[:, ::-1])
            ab.append(pc[:-1] + uvoff * (end + 1))
            off += k
    return np.vstack(vs), fs, np.vstack(ab)


def sweep(mat, path_lo, prof_lo, path_hi, prof_hi, up=(0, 0, 1), caps=True, disp=None, scale_lo=None, scale_hi=None,
          seed=0, sharp=60.0, uvscale=1.0, cap_uvscale=1.0):
    """A profile carried along a path. 'disp(s, t, P, N, cw)' returns the high-poly offset along the normal.
    Profiles are closed, anticlockwise in (side, up)."""
    path_lo = np.asarray(path_lo, float); path_hi = np.asarray(path_hi, float)
    out = {}
    for tag, path, prof, sc in (("l", path_lo, np.asarray(prof_lo, float), scale_lo), ("h", path_hi, np.asarray(prof_hi, float), scale_hi)):
        v, nrm, sl, tl, fr, pc = _sweep_grid(path, prof, up, sc)
        n, m = v.shape[0], v.shape[1]
        if tag == "h" and disp is not None:
            ss, tt = np.meshgrid(sl, tl, indexing="ij")
            d = disp(ss.ravel(), tt.ravel(), v.reshape(-1, 3), nrm.reshape(-1, 3), sl[-1], tl[-1]).reshape(n, m)
            d[:, -1] = d[:, 0]
            v = v + nrm * d[:, :, None]
        fb = [grid_faces(n, m, flip=True)]
        ss, tt = np.meshgrid(sl, tl, indexing="ij")
        uv = np.stack([ss.ravel(), tt.ravel()], axis=1)
        gco = np.stack([ss.ravel(), np.tile(pc[:, 0], n), np.tile(pc[:, 1], n)], axis=1)
        verts = v.reshape(-1, 3)
        if caps:
            cv, cf, cab = _caps(v, pc, fr, n, m, fan=(tag == "h"), uvoff=np.array([tl[-1] * 0.0, 0.0]))
            verts = np.vstack([verts, cv]); fb += cf
            w = prof[:, 0].max() - prof[:, 0].min()
            cuv = cab.copy() * cap_uvscale
            k = len(cab) // 2
            cuv[k:, 0] += (w + 0.02) * cap_uvscale
            cuv[:, 0] += sl[-1] + 0.05
            uv = np.vstack([uv, cuv])
            ends = np.concatenate([np.full(k, 0.0), np.full(len(cab) - k, sl[-1])])
            gco = np.vstack([gco, np.stack([ends, cab[:, 0], cab[:, 1]], axis=1)])
            fb = _orient(verts, fb)
        out[tag] = (verts, fb, uv, gco)
    off = rng(seed + 999).uniform(-50, 50, 3)
    return Part(mat, out["l"][0], out["l"][1], out["l"][2] * uvscale, out["h"][0], out["h"][1], out["h"][3] + off, sharp, 1.0)


def rect_profile(w, h, c):
    """Chamfered rectangle, 8 points, anticlockwise in (side, up), centred."""
    a, b = w / 2, h / 2
    c = min(c, a * 0.45, b * 0.45)
    return np.array([[-a + c, -b], [a - c, -b], [a, -b + c], [a, b - c], [a - c, b], [-a + c, b], [-a, b - c], [-a, -b + c]])


def round_profile(prof, res, passes=2):
    p = resample(prof, res, closed=True)
    for _ in range(passes):
        p = 0.5 * p + 0.25 * (np.roll(p, 1, axis=0) + np.roll(p, -1, axis=0))
    return p


def circle_profile(r, n, ry=None):
    a = np.linspace(0, 2 * math.pi, n, endpoint=False)
    return np.stack([r * np.cos(a), (ry or r) * np.sin(a)], axis=1)


def wood_disp(seed, facet=0.004, chip=0.010, end=0.006, facet_len=0.16):
    """Hewn timber: flat adze cuts, bitten corners and softened ends."""
    def f(s, t, P, N, L, T):
        q = np.stack([s / facet_len, t / 0.07, np.zeros_like(s)], axis=1) + seed * 3.1
        _, edge, _, fac = worley(q, seed)
        d = fac * facet * 1.6 + fbm(np.stack([s / 0.6, t / 0.3, np.zeros_like(s)], 1) + seed, seed, 3) * facet * 0.8
        # Corners: where the normal is far from an axis the point sits on a chamfer.
        nl = np.abs(N)
        cw = 1 - (np.max(nl, axis=1) - 0.72) / 0.28
        cw = np.clip(cw, 0, 1) if np.ptp(np.max(nl, axis=1)) > 0.05 else np.zeros_like(s)
        bite = np.clip(fbm(np.stack([s / 0.09, t / 0.2, np.zeros_like(s)], 1) + seed * 2.3, seed + 5, 3) - 0.05, 0, 1)
        d = d - cw * bite * chip * 2.2
        e = np.minimum(s, L - s)
        d = d - (1 - smooth(e, 0, 0.03)) ** 2 * end
        return d
    return f


def beam(mat, L, w, h, chamfer=0.02, seed=0, res=0.012, facet=0.007, chip=0.016, stations=None, bow=0.0, uvscale=1.0,
         taper=0.0, sharp=60.0, wander=0.006):
    """A hewn timber along local X from 0 to L; w is its width (local Y), h its height (local Z). It wanders and
    swells a little along its length, in both meshes, so no two read as the same machined bar."""
    pl = rect_profile(w, h, chamfer)
    ph = round_profile(rect_profile(w, h, chamfer), res)
    if stations is None:
        stations = max(2, int(round(L / 0.7)) + 1)
    r = rng(seed + 4242)
    xs_l = np.linspace(0, L, stations)
    xs_h = np.linspace(0, L, max(3, int(L / res) + 1))
    k = min(1.0, L / 1.0) * wander
    oy = r.uniform(-k, k, stations); oz = r.uniform(-k, k, stations); sw = 1 + r.uniform(-0.035, 0.035, stations)
    oy[0] = oy[-1] = oz[0] = oz[-1] = 0.0
    bw = lambda x: bow * np.sin(np.pi * x / L)
    path_l = np.stack([xs_l, oy, oz + bw(xs_l)], 1)
    path_h = np.stack([xs_h, np.interp(xs_h, xs_l, oy), np.interp(xs_h, xs_l, oz + bw(xs_l))], 1)
    sc_l = (1 - taper * xs_l / L) * sw; sc_h = np.interp(xs_h, xs_l, sc_l)
    return sweep(mat, path_l, pl, path_h, ph, up=(0, 0, 1), disp=wood_disp(seed, facet, chip), seed=seed,
                 scale_lo=sc_l, scale_hi=sc_h, uvscale=uvscale, sharp=sharp)


def beam_between(mat, p0, p1, w, h, up=(0, 0, 1), **kw):
    p0 = Vector(p0); p1 = Vector(p1)
    return beam(mat, (p1 - p0).length, w, h, **kw).place(p0, p1 - p0, up)


def rod(mat, L, r, segs=6, seed=0, res=0.008, rough=0.0012, uvscale=1.0, caps=True, ry=None):
    """A round bar along local X."""
    def disp(s, t, P, N, Lx, T):
        return fbm(np.stack([s / 0.05, t / 0.03, np.zeros_like(s)], 1) + seed, seed, 3) * rough
    xs_h = np.linspace(0, L, max(3, int(L / res) + 1))
    nh = max(12, int(2 * math.pi * r / res))
    z = np.zeros(2); zh = np.zeros_like(xs_h)
    return sweep(mat, np.stack([[0, L], z, z], 1), circle_profile(r, segs, ry), np.stack([xs_h, zh, zh], 1),
                 circle_profile(r, nh, ry), disp=disp, seed=seed, uvscale=uvscale, caps=caps, sharp=50.0)


def rod_between(mat, p0, p1, r, up=(0, 0, 1), **kw):
    p0 = Vector(p0); p1 = Vector(p1)
    return rod(mat, (p1 - p0).length, r, **kw).place(p0, p1 - p0, up)


def tube_path(mat, pts, r, segs=5, res=0.006, seed=0, rough=0.001, up=(0, 0, 1), lo_step=None, uvscale=1.0, caps=True):
    """A round bar or rope along any path (pts is a polyline; it's resampled for both meshes)."""
    pts = np.asarray(pts, float)
    hi = resample(pts, res)
    lo = pts if lo_step is None else resample(pts, lo_step)
    def disp(s, t, P, N, Lx, T):
        return fbm(np.stack([s / 0.04, t / 0.02, np.zeros_like(s)], 1) + seed, seed, 3) * rough
    return sweep(mat, lo, circle_profile(r, segs), hi, circle_profile(r, max(10, int(2 * math.pi * r / res))), up=up,
                 disp=disp, seed=seed, uvscale=uvscale, caps=caps, sharp=50.0)


def lathe(mat, prof, segs=12, res=0.008, seed=0, rough=0.0015, uvscale=1.0, sharp=50.0, prof_hi=None, disp=None):
    """Turns a (radius, z) polyline about Z. The profile runs bottom to top; ends at radius 0 close the shape."""
    out = {}
    for tag in ("l", "h"):
        p = np.asarray(prof, float) if tag == "l" else resample(np.asarray(prof if prof_hi is None else prof_hi, float), res)
        ns = segs if tag == "l" else max(24, int(2 * math.pi * p[:, 0].max() / res))
        a = np.linspace(0, 2 * math.pi, ns + 1)
        v = np.stack([p[None, :, 0] * np.cos(a)[:, None], p[None, :, 0] * np.sin(a)[:, None],
                      np.broadcast_to(p[None, :, 1], (ns + 1, len(p)))], axis=2)
        pl = _plen(p)
        rref = max(p[:, 0].max(), 1e-4)
        if tag == "h":
            tng = np.gradient(p, axis=0); tng /= np.maximum(np.linalg.norm(tng, axis=1, keepdims=True), 1e-9)
            n2 = np.stack([tng[:, 1], -tng[:, 0]], 1)
            nrm = np.stack([n2[None, :, 0] * np.cos(a)[:, None], n2[None, :, 0] * np.sin(a)[:, None],
                            np.broadcast_to(n2[None, :, 1], (ns + 1, len(p)))], axis=2)
            aa, ll = np.meshgrid(a * rref, pl, indexing="ij")
            q = np.stack([aa.ravel(), ll.ravel(), np.zeros(aa.size)], 1)
            d = (fbm(q / 0.04 + seed, seed, 3) * rough) if disp is None else disp(aa.ravel(), ll.ravel(), v.reshape(-1, 3))
            d = d.reshape(ns + 1, len(p)); d[-1] = d[0]
            v = v + nrm * d[:, :, None]
        fb = _orient(v.reshape(-1, 3), [grid_faces(ns + 1, len(p))])
        aa, ll = np.meshgrid(a * rref, pl, indexing="ij")
        uv = np.stack([aa.ravel(), ll.ravel()], 1)
        out[tag] = (v.reshape(-1, 3), fb, uv)
    off = rng(seed + 999).uniform(-50, 50, 3)
    return Part(mat, out["l"][0], out["l"][1], out["l"][2] * uvscale, out["h"][0], out["h"][1], out["h"][0] + off, sharp)


_ICO = {}


def _ico(sub):
    if sub not in _ICO:
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
        v = np.array([x.co[:] for x in bm.verts]); f = np.array([[x.index for x in fc.verts] for fc in bm.faces])
        bm.free()
        _ICO[sub] = (v / np.linalg.norm(v, axis=1, keepdims=True), f)
    return _ICO[sub]


def lump(mat, r, seed=0, squash=(1, 1, 0.75), sub_lo=1, sub_hi=5, angular=0.3, uvscale=1.0):
    """A broken rock: an icosphere pushed in by flat facets, so it has planes and edges instead of being a blob."""
    out = {}
    sq = np.array(squash, float)
    for tag, sub in (("l", sub_lo), ("h", sub_hi)):
        d, f = _ico(sub)
        _, _, _, fac = worley(d * 1.4 + seed * 7.7, seed, 1.0)
        rr = 1 + fac * angular * 2.2 + fbm(d * 2.5 + seed, seed, 2) * angular * 0.35
        if tag == "h":
            _, _, _, fac2 = worley(d * 4.5 + seed * 3.3, seed + 9, 1.0)
            rr = rr + fac2 * angular * 0.35 + fbm(d * 14 + seed, seed + 3, 3) * 0.02
        v = d * rr[:, None] * r * sq
        out[tag] = (v, _orient(v, [f]))
    lv, lf = out["l"]
    # Per-corner verts so every face can carry its own UVs; smart_uv fills them in.
    fl = lf[0]
    sv = lv[fl.ravel()]
    sf = [np.arange(len(sv)).reshape(-1, 3)]
    off = rng(seed + 999).uniform(-50, 50, 3)
    p = Part(mat, sv, sf, None, out["h"][0], out["h"][1], out["h"][0] / max(r, 1e-6) * 0.25 + off, 180.0, uvscale)
    p._smart = True
    p._weld = lv
    return p


def box_part(mat, sx, sy, sz, chamfer=0.01, seed=0, res=0.012, facet=0.002, chip=0.004, uvscale=1.0):
    """A plank or block centred on X/Y, standing on Z=0: a beam along its longest axis."""
    dims = [sx, sy, sz]
    k = int(np.argmax(dims))
    if k == 0:
        return beam(mat, sx, sy, sz, chamfer, seed, res, facet, chip, uvscale=uvscale).move(-sx / 2, 0, sz / 2)
    if k == 1:
        return beam(mat, sy, sx, sz, chamfer, seed, res, facet, chip, uvscale=uvscale).rot(90, "Z").move(0, -sy / 2, sz / 2)
    return beam(mat, sz, sy, sx, chamfer, seed, res, facet, chip, uvscale=uvscale).place((0, 0, 0), (0, 0, 1), (1, 0, 0))


def height_part(mat, lo, hi, uv_lo, gco_hi=None, flip=False, sharp=180.0, uvscale=1.0, seed=0):
    """A surface from two grids of points (low and high resolution of the same shape)."""
    n, m = lo.shape[:2]; N, M = hi.shape[:2]
    hv = hi.reshape(-1, 3)
    return Part(mat, lo.reshape(-1, 3), [grid_faces(n, m, flip=flip)], uv_lo.reshape(-1, 2) * uvscale, hv,
                [grid_faces(N, M, flip=flip)], hv.copy() if gco_hi is None else gco_hi.reshape(-1, 3), sharp)

# ----------------------------------------------------------------------------------------------------------------------
# Materials for the high poly. Each returns sockets: color, rough, metal, height, emis.
# ----------------------------------------------------------------------------------------------------------------------

def srgb_to_lin(c):
    c = np.asarray(c, dtype=np.float64)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def lin_to_srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def hexc(h, mul=1.0):
    h = h.lstrip("#")
    c = srgb_to_lin(np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])) * mul
    return (float(c[0]), float(c[1]), float(c[2]), 1.0)


class NT:
    """Small helper for building node trees in a few lines."""

    def __init__(self, mat):
        self.t = mat.node_tree
        self.n = self.t.nodes
        self.l = self.t.links

    def _set(self, sock, v):
        if isinstance(v, bpy.types.NodeSocket):
            self.l.new(v, sock)
        elif v is not None:
            if isinstance(v, (int, float)) and hasattr(sock.default_value, "__len__"):
                v = (v,) * len(sock.default_value)
            sock.default_value = v

    def attr(self, name="gco"):
        a = self.n.new("ShaderNodeAttribute"); a.attribute_name = name
        return a.outputs[1]

    def mapping(self, vec, scale=(1, 1, 1), loc=(0, 0, 0), rot=(0, 0, 0)):
        m = self.n.new("ShaderNodeMapping")
        self.l.new(vec, m.inputs[0]); m.inputs[1].default_value = loc; m.inputs[2].default_value = rot
        m.inputs[3].default_value = scale
        return m.outputs[0]

    def noise(self, vec, scale, detail=4.0, rough=0.55, dist=0.0, color=False):
        n = self.n.new("ShaderNodeTexNoise")
        self.l.new(vec, n.inputs["Vector"])
        n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = detail
        n.inputs["Roughness"].default_value = rough; n.inputs["Distortion"].default_value = dist
        return n.outputs[1 if color else 0]

    def voronoi(self, vec, scale, feature="F1", out=0, rand=1.0):
        n = self.n.new("ShaderNodeTexVoronoi"); n.feature = feature
        self.l.new(vec, n.inputs["Vector"]); n.inputs["Scale"].default_value = scale
        n.inputs["Randomness"].default_value = rand
        return n.outputs[out]

    def math(self, op, a, b=None, c=None, clamp=False):
        n = self.n.new("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
        self._set(n.inputs[0], a); self._set(n.inputs[1], b)
        if c is not None:
            self._set(n.inputs[2], c)
        return n.outputs[0]

    def ramp(self, fac, stops, interp="LINEAR"):
        n = self.n.new("ShaderNodeValToRGB"); self.l.new(fac, n.inputs[0])
        cr = n.color_ramp; cr.interpolation = interp
        while len(cr.elements) < len(stops):
            cr.elements.new(0.5)
        for e, (p, c) in zip(cr.elements, stops):
            e.position = p
            e.color = c if hasattr(c, "__len__") else (c, c, c, 1)
        return n.outputs[0]

    def mix(self, fac, a, b, blend="MIX"):
        n = self.n.new("ShaderNodeMix"); n.data_type = "RGBA"; n.blend_type = blend
        self._set(n.inputs[0], fac); self._set(n.inputs[6], a); self._set(n.inputs[7], b)
        return n.outputs[2]

    def sep(self, vec):
        n = self.n.new("ShaderNodeSeparateXYZ"); self.l.new(vec, n.inputs[0])
        return n.outputs

    def comb(self, x, y, z):
        n = self.n.new("ShaderNodeCombineXYZ")
        self._set(n.inputs[0], x); self._set(n.inputs[1], y); self._set(n.inputs[2], z)
        return n.outputs[0]

    def pos(self):
        return self.n.new("ShaderNodeNewGeometry").outputs["Position"]

    def value(self, v):
        n = self.n.new("ShaderNodeValue"); n.outputs[0].default_value = v
        return n.outputs[0]

    def rgb(self, c):
        n = self.n.new("ShaderNodeRGB"); n.outputs[0].default_value = c
        return n.outputs[0]


MATS = {}


def _new_mat(name):
    m = bpy.data.materials.new("HP_" + name)
    m.use_nodes = True
    m.node_tree.nodes.clear()
    return m, NT(m)


def _finish(name, m, nt, color, rough, metal, height, emis=None, bump_dist=0.004):
    n = nt.n
    out = n.new("ShaderNodeOutputMaterial")
    bsdf = n.new("ShaderNodeBsdfPrincipled")
    bump = n.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 1.0; bump.inputs["Distance"].default_value = bump_dist
    nt._set(bump.inputs["Height"], height)
    nt.l.new(bump.outputs[0], bsdf.inputs["Normal"])
    nt._set(bsdf.inputs["Base Color"], color); nt._set(bsdf.inputs["Roughness"], rough)
    em = n.new("ShaderNodeEmission")
    geo = n.new("ShaderNodeNewGeometry")
    curv = nt.ramp(geo.outputs["Pointiness"], [(0.465, 0.0), (0.535, 1.0)])
    black = nt.rgb((0, 0, 0, 1))
    MATS[name] = dict(mat=m, out=out, bsdf=bsdf, em=em, color=color, rough=rough, metal=metal,
                      emis=emis if emis is not None else black, curv=curv, nt=nt)
    nt.l.new(bsdf.outputs[0], out.inputs[0])
    return m


def set_pass(p):
    """Rewire every high-poly material: 'shade' (Principled, for normal and AO bakes) or one data channel as light."""
    for d in MATS.values():
        nt = d["nt"]
        for l in list(d["out"].inputs[0].links):
            nt.l.remove(l)
        if p == "shade":
            nt.l.new(d["bsdf"].outputs[0], d["out"].inputs[0])
        else:
            for l in list(d["em"].inputs[0].links):
                nt.l.remove(l)
            nt._set(d["em"].inputs[0], d[p] if isinstance(d[p], bpy.types.NodeSocket) else nt.rgb((d[p],) * 3 + (1,)))
            nt.l.new(d["em"].outputs[0], d["out"].inputs[0])


def mat_wood(name, base, dark=0.42, light=1.5, grain=1.0, rough=0.82, new=False):
    """Hewn oak. gco.x runs along the grain."""
    m, nt = _new_mat(name)
    g = nt.attr()
    big = nt.noise(nt.mapping(g, (1.1, 3.0, 3.0)), 1.6, 3, 0.5)
    fibre = nt.noise(nt.mapping(g, (1.0, 46.0, 46.0)), 2.2, 5, 0.6, 0.6)
    fine = nt.noise(nt.mapping(g, (3.0, 160.0, 160.0)), 3.0, 3, 0.6)
    streak = nt.noise(nt.mapping(g, (0.5, 16.0, 16.0)), 1.5, 3, 0.5, 1.2)
    # Checks: long thin splits along the grain.
    cn = nt.noise(nt.mapping(g, (0.9, 24.0, 24.0)), 1.6, 2, 0.5, 0.8)
    crack = nt.ramp(nt.math("ABSOLUTE", nt.math("SUBTRACT", cn, 0.5)), [(0.0, 1.0), (0.022 if not new else 0.01, 0.0)])
    gate = nt.ramp(nt.noise(nt.mapping(g, (0.35, 5.0, 5.0)), 1.3, 2, 0.5), [(0.46, 0.0), (0.60, 1.0)])
    crack = nt.math("MULTIPLY", crack, gate)
    # Knots: a few dark ovals.
    kn = nt.voronoi(nt.mapping(g, (1.6, 5.5, 5.5)), 1.0, "F1", 0, 1.0)
    knot = nt.ramp(kn, [(0.045, 1.0), (0.11, 0.0)])
    c0 = hexc(base)
    col = nt.ramp(big, [(0.25, tuple(x * dark for x in c0[:3]) + (1,)), (0.55, c0), (0.8, tuple(x * light for x in c0[:3]) + (1,))])
    col = nt.mix(nt.ramp(fibre, [(0.3, 0.0), (0.7, 0.75 * grain)]), col, tuple(x * 0.52 for x in c0[:3]) + (1,))
    col = nt.mix(nt.ramp(streak, [(0.55, 0.0), (0.85, 0.35)]), col, tuple(min(1, x * 1.5 + 0.02) for x in c0[:3]) + (1,))
    col = nt.mix(nt.math("MULTIPLY", knot, 0.7), col, tuple(x * 0.35 for x in c0[:3]) + (1,))
    col = nt.mix(crack, col, tuple(x * 0.22 for x in c0[:3]) + (1,))
    h = nt.math("ADD", nt.math("MULTIPLY", fibre, 0.6 * grain), nt.math("MULTIPLY", fine, 0.15))
    h = nt.math("SUBTRACT", h, nt.math("MULTIPLY", crack, 1.6))
    h = nt.math("ADD", h, nt.math("MULTIPLY", knot, 0.25))
    r = nt.math("ADD", rough - 0.08, nt.math("MULTIPLY", big, 0.16))
    return _finish(name, m, nt, col, r, 0.0, h, bump_dist=0.007)


def mat_iron(name, base, rust=0.5, rough=0.62, metal=0.85):
    """Forged iron with rust patches and pitting; never shiny."""
    m, nt = _new_mat(name)
    g = nt.attr()
    patch = nt.noise(g, 9.0, 5, 0.62, 0.4)
    pits = nt.voronoi(g, 170.0, "F1", 0)
    pit = nt.ramp(pits, [(0.0, 1.0), (0.25, 0.0)])
    ham = nt.noise(g, 38.0, 2, 0.5)
    rmask = nt.ramp(patch, [(0.56 - rust * 0.22, 0.0), (0.80 - rust * 0.22, 0.85)])
    c0 = hexc(base)
    col = nt.ramp(nt.noise(g, 3.0, 3, 0.5), [(0.3, tuple(x * 0.75 for x in c0[:3]) + (1,)), (0.7, tuple(x * 1.2 for x in c0[:3]) + (1,))])
    col = nt.mix(rmask, col, nt.ramp(nt.noise(g, 30.0, 4, 0.6), [(0.3, hexc("#4a3226")), (0.7, hexc("#6a4630"))]))
    col = nt.mix(nt.math("MULTIPLY", pit, 0.5), col, tuple(x * 0.4 for x in c0[:3]) + (1,))
    h = nt.math("ADD", nt.math("MULTIPLY", ham, 0.5), nt.math("MULTIPLY", rmask, 0.25))
    h = nt.math("SUBTRACT", h, nt.math("MULTIPLY", pit, 0.5))
    r = nt.math("ADD", rough, nt.math("MULTIPLY", rmask, 0.25))
    mt = nt.math("SUBTRACT", metal, nt.math("MULTIPLY", rmask, metal * 0.75))
    return _finish(name, m, nt, col, r, mt, h, bump_dist=0.0018)


def mat_rock(name, cols, wet="#51493D", vein="#645343", wet_below=0.5, footing=False, scale=1.0):
    """Chisel-cut mine rock: tilted beds in three tones, damp near the floor, thin rusty ore veins, pick strokes."""
    m, nt = _new_mat(name)
    g = nt.attr()
    gs = nt.mapping(g, (scale, scale, scale))
    warp = nt.noise(gs, 0.9, 3, 0.5)
    xyz = nt.sep(gs)
    bed = nt.math("ADD", nt.math("ADD", xyz[2], nt.math("MULTIPLY", warp, 0.55)), nt.math("MULTIPLY", xyz[0], 0.07))
    bands = nt.noise(nt.comb(0.0, 0.0, bed), 3.3, 2, 0.5)
    ca, cb, cc = [hexc(c) for c in cols]
    col = nt.ramp(bands, [(0.30, tuple(x * 0.78 for x in ca[:3]) + (1,)), (0.45, ca), (0.55, cb), (0.72, tuple(min(1, x * 1.22) for x in cc[:3]) + (1,))])
    mott = nt.noise(gs, 7.0, 5, 0.65)
    col = nt.mix(nt.ramp(mott, [(0.3, 0.35), (0.7, 0.0)]), col, tuple(x * 0.6 for x in ca[:3]) + (1,))
    col = nt.mix(nt.ramp(mott, [(0.6, 0.0), (0.85, 0.3)]), col, tuple(min(1, x * 1.45) for x in cc[:3]) + (1,))
    # Ore veins: thin, wandering, sparse.
    vn = nt.noise(nt.mapping(gs, (1.0, 1.0, 2.6), rot=(0.5, 0.3, 0.0)), 1.7, 3, 0.55, 1.4)
    veinm = nt.ramp(nt.math("ABSOLUTE", nt.math("SUBTRACT", vn, 0.5)), [(0.0, 1.0), (0.02, 0.0)])
    veinm = nt.math("MULTIPLY", veinm, nt.ramp(nt.noise(gs, 0.8, 2, 0.5), [(0.5, 0.0), (0.62, 1.0)]))
    vc = hexc(vein)
    col = nt.mix(veinm, col, nt.ramp(nt.noise(gs, 60.0, 2, 0.5), [(0.3, tuple(x * 0.9 for x in vc[:3]) + (1,)), (0.8, hexc("#8a5a34"))]))
    # Damp rock low on the wall and in patches.
    px = nt.sep(nt.pos())
    wetm = nt.math("MULTIPLY", nt.ramp(px[2], [(0.0, 1.0), (max(0.05, wet_below), 0.0)]),
                   nt.ramp(nt.noise(gs, 1.6, 4, 0.6), [(0.35, 0.2), (0.6, 1.0)]))
    wetm = nt.math("MAXIMUM", wetm, nt.ramp(nt.noise(gs, 0.7, 3, 0.6), [(0.68, 0.0), (0.78, 0.8)]))
    if footing:
        wetm = nt.math("MULTIPLY", wetm, 0.3)
    col = nt.mix(wetm, col, nt.mix(0.55, col, hexc(wet), "MULTIPLY"))
    col = nt.mix(nt.math("MULTIPLY", wetm, 0.45), col, hexc(wet))
    # Pick strokes: short diagonal gouges; plus grit and hairline cracks.
    st = nt.noise(nt.mapping(gs, (26.0, 26.0, 5.0), rot=(0.0, 0.55, 0.4)), 1.0, 3, 0.55, 0.3)
    grit = nt.noise(gs, 90.0, 4, 0.65)
    ck = nt.math("ABSOLUTE", nt.math("SUBTRACT", nt.noise(nt.mapping(gs, (1.0, 1.0, 1.9), rot=(0.2, 0.9, 0.3)), 1.5, 4, 0.6, 1.2), 0.5))
    crack = nt.ramp(ck, [(0.0, 1.0), (0.007, 0.0)])
    crack = nt.math("MULTIPLY", crack, nt.ramp(nt.noise(gs, 1.6, 2, 0.5), [(0.6, 0.0), (0.68, 1.0)]))
    col = nt.mix(nt.math("MULTIPLY", crack, 0.8), col, tuple(x * 0.3 for x in ca[:3]) + (1,))
    col = nt.mix(nt.ramp(st, [(0.6, 0.0), (0.85, 0.22)]), col, tuple(min(1, x * 1.5) for x in cc[:3]) + (1,))
    h = nt.math("ADD", nt.math("MULTIPLY", st, 0.9), nt.math("MULTIPLY", grit, 0.25))
    h = nt.math("SUBTRACT", h, nt.math("MULTIPLY", crack, 1.5))
    r = nt.math("SUBTRACT", 0.9, nt.math("MULTIPLY", wetm, 0.38))
    return _finish(name, m, nt, col, r, 0.0, h, bump_dist=0.006)


def mat_mud(name, dry="#624C35", wetc="#3C2F21"):
    """Trodden mine floor: dry earth with darker wet hollows, stones pressed in."""
    m, nt = _new_mat(name)
    g = nt.attr()
    px = nt.sep(nt.attr("hrel"))
    low = nt.ramp(px[0], [(0.08, 1.0), (0.3, 0.0)])
    wetm = nt.math("MAXIMUM", nt.math("MULTIPLY", low, 0.6), nt.ramp(nt.noise(g, 1.1, 4, 0.6), [(0.62, 0.0), (0.72, 0.9)]))
    c0 = hexc(dry)
    col = nt.ramp(nt.noise(g, 2.2, 5, 0.65), [(0.25, tuple(x * 0.72 for x in c0[:3]) + (1,)), (0.5, c0), (0.8, tuple(min(1, x * 1.3) for x in c0[:3]) + (1,))])
    peb = nt.voronoi(g, 34.0, "F1", 0)
    pebm = nt.math("MULTIPLY", nt.ramp(peb, [(0.12, 1.0), (0.3, 0.0)]), nt.ramp(nt.voronoi(g, 34.0, "F1", 1), [(0.55, 0.0), (0.6, 1.0)]))
    col = nt.mix(nt.math("MULTIPLY", pebm, 0.75), col, nt.ramp(nt.noise(g, 20.0, 2, 0.5), [(0.3, hexc("#5a5348")), (0.7, hexc("#7a7163"))]))
    col = nt.mix(wetm, col, hexc(wetc))
    grit = nt.noise(g, 55.0, 4, 0.7)
    clod = nt.noise(g, 9.0, 4, 0.6)
    h = nt.math("ADD", nt.math("MULTIPLY", pebm, 1.3), nt.math("ADD", nt.math("MULTIPLY", grit, 0.3), nt.math("MULTIPLY", clod, 0.7)))
    h = nt.math("MULTIPLY", h, nt.math("SUBTRACT", 1.0, nt.math("MULTIPLY", wetm, 0.6)))
    r = nt.math("SUBTRACT", 0.92, nt.math("MULTIPLY", wetm, 0.5))
    return _finish(name, m, nt, col, r, 0.0, h, bump_dist=0.007)


def mat_rope(name, base="#8A7049"):
    """Laid hemp rope: gco.x along the rope, gco.yz across."""
    m, nt = _new_mat(name)
    g = nt.attr()
    s = nt.sep(g)
    ang = nt.math("ARCTAN2", s[2], s[1])
    tw = nt.math("SINE", nt.math("ADD", nt.math("MULTIPLY", s[0], 520.0), nt.math("MULTIPLY", ang, 3.0)))
    tw = nt.math("ADD", nt.math("MULTIPLY", tw, 0.5), 0.5)
    fib = nt.noise(nt.mapping(g, (40.0, 300.0, 300.0)), 1.0, 3, 0.6)
    c0 = hexc(base)
    c0 = tuple(x * 0.8 for x in c0[:3]) + (1,)
    col = nt.ramp(tw, [(0.0, tuple(x * 0.62 for x in c0[:3]) + (1,)), (0.6, c0), (1.0, tuple(min(1, x * 1.15) for x in c0[:3]) + (1,))])
    col = nt.mix(nt.ramp(fib, [(0.3, 0.3), (0.7, 0.0)]), col, tuple(x * 0.6 for x in c0[:3]) + (1,))
    h = nt.math("ADD", nt.math("MULTIPLY", tw, 0.6), nt.math("MULTIPLY", fib, 0.3))
    return _finish(name, m, nt, col, 0.9, 0.0, h, bump_dist=0.002)


def mat_glass(name, base="#B97122"):
    """Horn or glass lantern pane: warm amber, and the only thing in the glow mask."""
    m, nt = _new_mat(name)
    g = nt.attr()
    n = nt.noise(g, 14.0, 3, 0.5)
    c0 = hexc(base)
    col = nt.ramp(n, [(0.2, tuple(x * 0.6 for x in c0[:3]) + (1,)), (0.8, tuple(min(1, x * 1.35) for x in c0[:3]) + (1,))])
    emis = nt.ramp(n, [(0.2, 0.55), (0.8, 1.0)])
    return _finish(name, m, nt, col, 0.35, 0.0, nt.math("MULTIPLY", n, 0.2), emis=emis, bump_dist=0.001)

# ----------------------------------------------------------------------------------------------------------------------
# Scene, meshes, UVs
# ----------------------------------------------------------------------------------------------------------------------

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear()
    sc = bpy.context.scene
    sc.unit_settings.system = "METRIC"; sc.unit_settings.scale_length = 1.0
    sc.render.engine = "CYCLES"
    prefs = bpy.context.preferences.addons["cycles"].preferences
    try:
        prefs.compute_device_type = "OPTIX"; prefs.get_devices()
        for d in prefs.devices:
            d.use = d.type == "OPTIX"
        sc.cycles.device = "GPU"
    except Exception as e:
        print("GPU not available, baking on CPU:", e)
    return sc


def _mesh(name, v, fblocks):
    faces = []
    for f in fblocks:
        faces.extend(f.tolist())
    me = bpy.data.meshes.new(name)
    me.from_pydata(v.tolist(), [], faces)
    me.update()
    return me


def smart_uv(v, fblocks):
    """Blender's smart UV project on a throwaway object; returns per-vertex UVs scaled to metres."""
    me = _mesh("tmp", v, fblocks)
    ob = bpy.data.objects.new("tmp", me); bpy.context.scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")
    uv = np.empty(len(me.loops) * 2); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    vi = np.empty(len(me.loops), dtype=np.int32); me.loops.foreach_get("vertex_index", vi)
    out = np.zeros((len(v), 2)); out[vi] = uv
    # Scale so UV area equals surface area.
    a3 = sum(p.area for p in me.polygons)
    a2 = 0.0
    for p in me.polygons:
        q = uv[p.loop_start:p.loop_start + p.loop_total]
        a2 += 0.5 * abs(np.sum(q[:, 0] * np.roll(q[:, 1], -1) - np.roll(q[:, 0], -1) * q[:, 1]))
    out *= math.sqrt(a3 / max(a2, 1e-9))
    bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
    return out


def build_low(name, parts, margin=0.004):
    vs, fs, uvs, pid, sharp = [], [], [], [], []
    off = 0
    for k, p in enumerate(parts):
        if p.lv is None:
            continue
        if p.luv is None:
            p.luv = smart_uv(p.lv, p.lf) * p.uvscale
        vs.append(p.lv); uvs.append(p.luv)
        for f in p.lf:
            fs.append(f + off); pid.extend([k] * len(f))
        sharp.append(p.sharp)
        off += len(p.lv)
    v = np.vstack(vs); uv = np.vstack(uvs)
    me = _mesh("SM_" + name + "_LOD0", v, fs)
    ul = me.uv_layers.new(name="UVMap")
    vi = np.empty(len(me.loops), dtype=np.int32); me.loops.foreach_get("vertex_index", vi)
    ul.data.foreach_set("uv", uv[vi].ravel())
    bm = bmesh.new(); bm.from_mesh(me)
    lay = bm.faces.layers.int.new("pid")
    for f, k in zip(bm.faces, pid):
        f[lay] = k
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=2e-5)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.normal_update()
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        if len(e.link_faces) == 2:
            lim = min(parts[e.link_faces[0][lay]].sharp, parts[e.link_faces[1][lay]].sharp)
            if e.link_faces[0][lay] != e.link_faces[1][lay]:
                lim = min(lim, 45.0)
            e.smooth = math.degrees(e.calc_face_angle(0.0)) < lim
        else:
            e.smooth = False
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(ob)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    try:
        bpy.ops.uv.pack_islands(rotate=True, margin_method="FRACTION", margin=margin, shape_method="CONCAVE")
    except TypeError:
        bpy.ops.uv.pack_islands(rotate=True, margin=margin)
    bpy.ops.object.mode_set(mode="OBJECT")
    return ob


def build_high(name, parts):
    obs = []
    for mat in sorted({p.mat for p in parts if p.hv is not None}):
        vs, fs, gs, xs = [], [], [], []
        off = 0
        for p in parts:
            if p.mat != mat or p.hv is None:
                continue
            vs.append(p.hv); gs.append(p.hg)
            xs.append(getattr(p, 'aux', None) if getattr(p, 'aux', None) is not None else np.tile([0.5, 0.0, 0.0], (len(p.hv), 1)))
            for f in p.hf:
                fs.append(f + off)
            off += len(p.hv)
        v = np.vstack(vs); g = np.vstack(gs)
        me = _mesh("HP_" + name + "_" + mat, v, fs)
        a = me.attributes.new("gco", "FLOAT_VECTOR", "POINT"); a.data.foreach_set("vector", g.ravel().astype(np.float32))
        zmin, zmax = v[:, 2].min(), v[:, 2].max()
        hr = np.zeros_like(v); hr[:, 0] = (v[:, 2] - zmin) / max(zmax - zmin, 1e-6)
        a = me.attributes.new("aux", "FLOAT_VECTOR", "POINT"); a.data.foreach_set("vector", np.vstack(xs).ravel().astype(np.float32))
        a = me.attributes.new("hrel", "FLOAT_VECTOR", "POINT"); a.data.foreach_set("vector", hr.ravel().astype(np.float32))
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        me.materials.append(MATS[mat]["mat"])
        ob = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(ob)
        obs.append(ob)
    return obs


def tri_count(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def surface_area(ob):
    return sum(p.area for p in ob.data.polygons)

# ----------------------------------------------------------------------------------------------------------------------
# Bake and texture painting
# ----------------------------------------------------------------------------------------------------------------------

def _bake(low, highs, img, kind, samples, cage, ray, margin):
    sc = bpy.context.scene
    sc.cycles.samples = samples
    sc.cycles.use_denoising = False
    bpy.ops.object.select_all(action="DESELECT")
    for h in highs:
        h.select_set(True)
    low.select_set(True); bpy.context.view_layer.objects.active = low
    kw = dict(type=kind, use_selected_to_active=True, cage_extrusion=cage, max_ray_distance=ray, margin=margin,
              use_clear=True, target="IMAGE_TEXTURES")
    if kind == "NORMAL":
        kw.update(normal_space="TANGENT")
    bpy.ops.object.bake(**kw)
    a = np.empty(img.size[0] * img.size[1] * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    return a.reshape(img.size[1], img.size[0], 4).astype(np.float64)


def _blur(a, r=1):
    out = a.copy()
    for _ in range(r):
        out = (out + np.roll(out, 1, 0) + np.roll(out, -1, 0) + np.roll(out, 1, 1) + np.roll(out, -1, 1)) / 5
    return out


def save_png(path, rgba, name):
    h, w = rgba.shape[:2]
    img = bpy.data.images.new(name, w, h, alpha=True, float_buffer=False, is_data=True)
    img.colorspace_settings.name = "Non-Color"
    img.alpha_mode = "STRAIGHT"
    img.pixels.foreach_set(np.clip(rgba, 0, 1).astype(np.float32).ravel())
    img.filepath_raw = path; img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def bake_textures(name, low, highs, tex_dir, size, cage=0.03, ray=0.08, ao_samples=64, ground=None, has_glow=False,
                  ao_strength=0.6, edge=0.55, cavity=0.55):
    """Bakes every map from the high poly, then paints BaseColor / Normal / Mask / ORM (and Emission) PNGs."""
    os.makedirs(tex_dir, exist_ok=True)
    margin = 16 if size >= 2048 else 8
    img = bpy.data.images.new("bake", size, size, alpha=False, float_buffer=True, is_data=True)
    bm = bpy.data.materials.new("bake_target"); bm.use_nodes = True
    tn = bm.node_tree.nodes.new("ShaderNodeTexImage"); tn.image = img
    bm.node_tree.nodes.active = tn
    low.data.materials.clear(); low.data.materials.append(bm)
    t0 = time.time()
    set_pass("shade")
    nrm = _bake(low, highs, img, "NORMAL", 8, cage, ray, margin)
    if ground is not None:
        ground.hide_render = False
    ao = _bake(low, highs + ([ground] if ground is not None else []), img, "AO", ao_samples, cage, ray, margin)[:, :, 0]
    if ground is not None:
        ground.hide_render = True
    res = {}
    for p in ("color", "rough", "metal", "curv") + (("emis",) if has_glow else ()):
        set_pass(p)
        res[p] = _bake(low, highs, img, "EMIT", 6 if p != "curv" else 4, cage, ray, margin)
    set_pass("shade")
    print("  bakes: %.0f s" % (time.time() - t0))
    ao = _blur(ao, 1)
    curv = _blur(res["curv"][:, :, 0], 2)
    col = res["color"][:, :, :3]
    rough = res["rough"][:, :, 0]; metal = res["metal"][:, :, 0]
    # Hand-painted read: darker crevices, a soft occlusion wash and lighter worn edges painted into the colour.
    occ = (1 - ao) ** 1.1
    cav = np.clip((0.5 - curv) * 2, 0, 1); edg = np.clip((curv - 0.5) * 2, 0, 1)
    shade = (1 - ao_strength * occ) * (1 - cavity * cav)
    warm = np.array([1.0, 0.93, 0.84])
    c = col * (shade[:, :, None] * (1 - occ[:, :, None] * 0.15 * (1 - warm)))
    lift = edge * edg
    c = c * (1 + 0.9 * lift[:, :, None]) + lift[:, :, None] * np.array([0.035, 0.03, 0.022])
    rough = np.clip(rough + 0.08 * occ - 0.10 * edg * (metal > 0.3), 0.05, 1)
    one = np.ones_like(ao)
    files = {}
    def out(suffix, arr):
        p = os.path.join(tex_dir, "T_%s_%s.png" % (name, suffix)); save_png(p, arr, suffix); files[suffix] = p
    out("BaseColor", np.dstack([lin_to_srgb(c), one]))
    out("Normal", np.dstack([nrm[:, :, :3], one]))
    out("Mask", np.dstack([metal, ao, curv, 1 - rough]))
    out("ORM", np.dstack([ao, rough, metal, one]))
    if has_glow:
        e = res["emis"][:, :, 0]
        if GLOW_TINT == "color":      # each glowing part keeps its own colour (magic inlays and gems)
            out("Emission", np.dstack([lin_to_srgb(np.clip(e[:, :, None] * col * 1.6, 0, 1)), one]))
        else:
            amber = np.array(hexc("#B97122")[:3])
            out("Emission", np.dstack([lin_to_srgb(e[:, :, None] * amber * 1.6), one]))
    bake_dir = os.path.join(tex_dir, "bake"); os.makedirs(bake_dir, exist_ok=True)
    save_png(os.path.join(bake_dir, "T_%s_bake_AO.png" % name), np.dstack([ao, ao, ao, one]), "ao")
    save_png(os.path.join(bake_dir, "T_%s_bake_Curvature.png" % name), np.dstack([curv, curv, curv, one]), "cv")
    bpy.data.images.remove(img); low.data.materials.clear(); bpy.data.materials.remove(bm)
    return files


GLOW_TINT = "amber"
GLOW_STRENGTH = 3.0


def final_material(name, files, glow_strength=None):
    """The low poly's material: Principled, reading the PNGs (ORM layout, which the GLB also uses)."""
    m = bpy.data.materials.new("M_" + name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(b.outputs[0], out.inputs[0])
    def tex(key, cs):
        n = nt.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(files[key], check_existing=True)
        n.image.colorspace_settings.name = cs
        return n
    c = tex("BaseColor", "sRGB"); nt.links.new(c.outputs[0], b.inputs["Base Color"])
    n = tex("Normal", "Non-Color"); nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(n.outputs[0], nm.inputs["Color"]); nt.links.new(nm.outputs[0], b.inputs["Normal"])
    o = tex("ORM", "Non-Color"); sp = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(o.outputs[0], sp.inputs[0])
    nt.links.new(sp.outputs[1], b.inputs["Roughness"]); nt.links.new(sp.outputs[2], b.inputs["Metallic"])
    # The glTF exporter reads occlusion from a group with this name.
    grp = bpy.data.node_groups.get("glTF Material Output")
    if grp is None:
        grp = bpy.data.node_groups.new("glTF Material Output", "ShaderNodeTree")
        grp.interface.new_socket("Occlusion", in_out="INPUT", socket_type="NodeSocketFloat")
    gn = nt.nodes.new("ShaderNodeGroup"); gn.node_tree = grp
    nt.links.new(sp.outputs[0], gn.inputs[0])
    if "Emission" in files:
        e = tex("Emission", "sRGB"); nt.links.new(e.outputs[0], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = GLOW_STRENGTH if glow_strength is None else glow_strength
    return m

# ----------------------------------------------------------------------------------------------------------------------
# LODs, renders, export
# ----------------------------------------------------------------------------------------------------------------------

def make_lod(low, level, ratio):
    ob = low.copy(); ob.data = low.data.copy()
    ob.name = ob.data.name = low.name.replace("_LOD0", "_LOD%d" % level)
    bpy.context.scene.collection.objects.link(ob)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    md = ob.modifiers.new("dec", "DECIMATE"); md.ratio = ratio; md.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="dec")
    return ob


def figure():
    """The 1.8 m scale figure: a plain grey block person, never exported."""
    m = bpy.data.materials.new("scale_figure"); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (0.32, 0.33, 0.35, 1)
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


def _bounds(obs):
    pts = np.array([o.matrix_world @ Vector(c) for o in obs for c in o.bound_box])
    return pts.min(axis=0), pts.max(axis=0)


def render_views(name, low, out_dir, res=1024, samples=48, dark=False, views=("34", "front", "scale"), interior=False):
    """3/4 from the game camera's angle (50 degrees down, 45 degrees round), front, and one beside the 1.8 m figure."""
    os.makedirs(out_dir, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; sc.cycles.samples = samples; sc.cycles.use_denoising = True
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.image_settings.file_format = "PNG"; sc.render.film_transparent = False
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"
    w = bpy.data.worlds.new("w"); w.use_nodes = True; sc.world = w
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.42, 0.44, 0.48, 1); bg.inputs[1].default_value = 0.55
    lo, hi = _bounds([low])
    size = float(np.linalg.norm(hi - lo))
    bpy.ops.mesh.primitive_plane_add(size=max(60, size * 12), location=(0, 0, min(0.0, lo[2]) - 0.001))
    ground = bpy.context.active_object
    gm = bpy.data.materials.new("ground"); gm.use_nodes = True
    gb = gm.node_tree.nodes["Principled BSDF"]; gb.inputs["Base Color"].default_value = (0.50, 0.50, 0.50, 1)
    gb.inputs["Roughness"].default_value = 1.0
    ground.data.materials.append(gm)
    def sun(rot, energy, color, angle):
        d = bpy.data.lights.new("sun", "SUN"); d.energy = energy; d.color = color; d.angle = math.radians(angle)
        o = bpy.data.objects.new("sun", d); sc.collection.objects.link(o)
        o.rotation_euler = [math.radians(a) for a in rot]
        return o
    extra = [ground, sun((52, 0, 118), 3.4, (1.0, 0.93, 0.82), 6), sun((62, 0, -70), 0.9, (0.75, 0.85, 1.0), 20)]
    cam_d = bpy.data.cameras.new("cam"); cam_d.lens = 50
    cam = bpy.data.objects.new("cam", cam_d); sc.collection.objects.link(cam); sc.camera = cam
    extra.append(cam)
    paths = []
    def shoot(tag, pitch, yaw, targets, fill=1.12):
        lo, hi = _bounds(targets)
        c = (lo + hi) / 2; r = float(np.linalg.norm(hi - lo)) / 2
        fov = cam_d.angle
        dist = r / math.sin(fov / 2) * fill
        pr, yr = math.radians(pitch), math.radians(yaw)
        d = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))
        cam.location = Vector(c) + d * dist
        cam.rotation_euler = (Vector(c) - cam.location).to_track_quat("-Z", "Y").to_euler()
        cam_d.clip_end = dist * 4 + 100
        p = os.path.join(out_dir, "%s_%s.png" % (name, tag))
        sc.render.filepath = p
        bpy.ops.render.render(write_still=True)
        paths.append(p)
    if "34" in views:
        shoot("34", 50, 45, [low])
    if "top" in views:
        shoot("top", 84, 90, [low])
    if "front" in views:
        shoot("front", 8, 0, [low])
    if "scale" in views:
        fig = figure(); extra.append(fig)
        lo, hi = _bounds([low])
        if interior:
            fig.location = (0.0, -0.6, max(0.0, lo[2]))
        else:
            fig.location = (hi[0] + 0.55, lo[1] + 0.2, 0)
        bpy.context.view_layer.update()
        shoot("scale", 28, 28, [low, fig], fill=1.05)
    if "xside" in views:
        shoot("side", 10, 90, [low])
    if "yfront" in views:
        shoot("front", 8, 180, [low])
    if "yback" in views:
        shoot("back", 8, 0, [low])
    if "under" in views:
        ground.hide_render = True
        shoot("under", -38, 35, [low])
    for o in extra:
        bpy.data.objects.remove(o, do_unlink=True)
    return paths


def export(objs, fbx_path, glb_path):
    os.makedirs(os.path.dirname(fbx_path), exist_ok=True); os.makedirs(os.path.dirname(glb_path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=fbx_path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_tspace=True, add_leaf_bones=False,
                             bake_anim=False, path_mode="RELATIVE", embed_textures=False)
    bpy.ops.object.select_all(action="DESELECT")
    objs[0].select_set(True)
    bpy.ops.export_scene.gltf(filepath=glb_path, export_format="GLB", use_selection=True, export_yup=True,
                              export_apply=True, export_tangents=True, export_animations=False)


def build_piece(name, parts, root, size=2048, cage=0.03, ray=0.08, ground_ao=True, has_glow=False, lods=(0.5,),
                interior=False, renders=True, keep_high=False, report_extra=None, bake_kw=None,
                views=("34", "front", "scale")):
    """The whole run for one piece. Scene must be fresh (mk.reset()) and the materials already made."""
    t0 = time.time()
    low = build_low(name, parts)
    highs = build_high(name, parts)
    ground = None
    if ground_ao:
        lo, hi = _bounds([low])
        bpy.ops.mesh.primitive_plane_add(size=float(max(hi[0] - lo[0], hi[1] - lo[1])) * 3 + 2, location=(0, 0, float(lo[2]) - 0.002))
        ground = bpy.context.active_object; ground.name = "ao_ground"; ground.hide_render = True
    area = surface_area(low)
    files = bake_textures(name, low, highs, os.path.join(root, "textures"), size, cage, ray, ground=ground,
                          has_glow=has_glow, **(bake_kw or {}))
    hp_tris = sum(tri_count(h) for h in highs)
    if ground is not None:
        bpy.data.objects.remove(ground, do_unlink=True)
    if not keep_high:
        for h in highs:
            me = h.data; bpy.data.objects.remove(h, do_unlink=True); bpy.data.meshes.remove(me)
    low.data.materials.append(final_material(name, files))
    objs = [low]
    for i, r in enumerate(lods):
        objs.append(make_lod(low, i + 1, r))
    for o in objs[1:]:
        o.hide_render = True
    rp = render_views(name, low, os.path.join(root, "renders"), interior=interior, views=views) if renders else []
    for o in objs[1:]:
        o.hide_render = False
    blend = os.path.join(root, "blend", name + ".blend"); os.makedirs(os.path.dirname(blend), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=blend, relative_remap=True)
    try:
        bpy.ops.file.make_paths_relative()
        bpy.ops.wm.save_mainfile()
    except Exception as e:
        print("relative paths:", e)
    export(objs, os.path.join(root, "fbx", name + ".fbx"), os.path.join(root, "glb", name + ".glb"))
    lo, hi = _bounds([low])
    rep = dict(name=name, tris=[tri_count(o) for o in objs], verts=len(low.data.vertices), texture=size,
               size_m=[round(float(x), 3) for x in (hi - lo)], min_m=[round(float(x), 3) for x in lo],
               area_m2=round(area, 2), texel_px_per_m=round(math.sqrt(size * size * 0.62 / max(area, 1e-6))),
               high_tris=hp_tris, textures=sorted(os.path.basename(p) for p in files.values()),
               seconds=round(time.time() - t0))
    rep.update(report_extra or {})
    os.makedirs(os.path.join(root, "report"), exist_ok=True)
    with open(os.path.join(root, "report", name + ".json"), "w") as f:
        json.dump(rep, f, indent=1)
    print("DONE", json.dumps(rep))
    return rep
