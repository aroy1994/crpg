"""Shared helpers for the mine kit pieces: materials, ironwork, timber frames, plank boxes, wheels and track."""
import sys, os, math
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(ROOT, "..", "_lib"))
import mk
from mk import Part, beam, beam_between, rod, rod_between, tube_path, lathe, lump, box_part, height_part, rng

PIECES = {}


def piece(name, **opts):
    def deco(fn):
        PIECES[name] = (fn, opts)
        return fn
    return deco


def materials():
    mk.mat_wood("oak_old", "#5A4B3A")
    mk.mat_wood("oak_new", "#976E3F", dark=0.7, light=1.15, grain=0.7, new=True)
    mk.mat_iron("iron_rust", "#47382F", rust=0.75, metal=0.7)
    mk.mat_iron("iron_rail", "#504740", rust=0.35, metal=0.85, rough=0.55)
    mk.mat_iron("iron_black", "#342F2D", rust=0.25, metal=0.8, rough=0.6)
    mk.mat_rock("rock", ("#63584A", "#63594D", "#6B6052"))
    mk.mat_rock("footing", ("#6B6052", "#6f6557", "#7a7061"), wet_below=0.05, footing=True, scale=2.2)
    mk.mat_rock("ore", ("#4f4840", "#5a5046", "#645343"), wet_below=0.0, footing=True, scale=3.0)
    mk.mat_mud("mud")
    mk.mat_rope("rope")
    mk.mat_glass("glass")

# ----------------------------------------------------------------------------------------------------------------------
# Ironwork and timber frames
# ----------------------------------------------------------------------------------------------------------------------

def spike(p, n, r=0.022, proud=0.012, seed=0, mat="iron_rust", real=False):
    """A forged spike or bolt head at p, facing n. Baked into the timber unless 'real'."""
    n = np.array(n, float); n /= np.linalg.norm(n)
    prof = [(0.0, -0.01), (r * 0.9, -0.01), (r, proud * 0.4), (r * 0.72, proud), (0.0, proud * 1.15)]
    part = lathe(mat, prof, segs=6, res=0.003, seed=seed, rough=0.0008)
    xd = np.cross(n, (0, 0, 1)) if abs(n[2]) < 0.9 else np.array((1.0, 0, 0))
    part.place(p, xd, n)
    return part if real else part.high_only()


def strap(p0, p1, w, t, up, seed=0, mat="iron_rust", real=False):
    """A flat iron strap from p0 to p1, lying on a surface whose normal is 'up'."""
    b = beam_between(mat, p0, p1, w, t, up=up, chamfer=0.002, seed=seed, res=0.005, facet=0.0006, chip=0.001, wander=0, stations=2)
    return b if real else b.high_only()


def door_frame(y=0.0, seed=1, top=2.8, half=1.5, post=0.24, cap=0.25, braces=True, mat="oak_old"):
    """Two posts, a cap beam and corner braces across a 3 m passage. The cap's top is the roof's seat plane."""
    r = rng(seed)
    parts = []
    cap_u = top - cap
    xs = half - post / 2 - 0.02
    for k, sx in enumerate((-1, 1)):
        lean = r.uniform(-0.012, 0.012)
        pw = post + r.uniform(-0.015, 0.015)
        parts.append(beam_between(mat, (sx * xs + lean, y, 0.0), (sx * xs, y, cap_u + 0.012), pw, post + r.uniform(-0.01, 0.02),
                                  up=(0, 1, 0), seed=seed * 10 + k, chamfer=0.024))
        if braces:
            b0 = (sx * (xs - post / 2 + 0.02), y, cap_u - 0.62); b1 = (sx * (xs - 0.66), y, cap_u + 0.03)
            parts.append(beam_between(mat, b0, b1, 0.13, 0.12, up=(0, 1, 0), seed=seed * 10 + 4 + k, chamfer=0.014, stations=2))
            for q, zz in ((sx * (xs - post / 2 + 0.11), cap_u - 0.50), (sx * (xs - 0.55), cap_u - 0.065)):
                parts.append(spike((q, y - 0.062, zz), (0, -1, 0), seed=seed + k))
                parts.append(spike((q, y + 0.062, zz), (0, 1, 0), seed=seed + k + 3))
        for zz in (cap_u - 0.30, 0.55, 1.3):
            for sy in (-1, 1):
                parts.append(spike((sx * xs + r.uniform(-0.05, 0.05), y + sy * (pw / 2 + 0.002), zz + r.uniform(-0.03, 0.03)),
                                   (0, sy, 0), seed=seed + int(zz * 10)))
        # An iron strap ties each post to the cap, front and back (sheet B7).
        for sy in (-1, 1):
            yy = y + sy * (pw / 2 + 0.004)
            parts.append(strap((sx * xs, yy, cap_u - 0.2), (sx * xs, yy + sy * 0.018, top - 0.03), 0.055, 0.007, (0, sy, 0), seed=seed + 40 + k))
            for zz in (cap_u - 0.15, cap_u - 0.04):
                parts.append(spike((sx * xs, yy + sy * 0.004, zz), (0, sy, 0), r=0.012, proud=0.007, seed=seed + k))
            parts.append(spike((sx * xs, y + sy * (post / 2 + 0.028), cap_u + cap * 0.5), (0, sy, 0), r=0.012, proud=0.007, seed=seed + k))
    cl = half * 2
    parts.append(beam_between(mat, (-cl / 2, y, cap_u + cap / 2), (cl / 2, y, cap_u + cap / 2), post + 0.04, cap,
                              seed=seed * 10 + 9, chamfer=0.026, bow=-0.012))
    for sx in (-1, 1):
        parts.append(spike((sx * xs, y, top + 0.002), (0, 0, 1), r=0.022, seed=seed + 8))
    return parts

# ----------------------------------------------------------------------------------------------------------------------
# Plank boxes
# ----------------------------------------------------------------------------------------------------------------------

def _h1(i, seed):
    i = np.asarray(i).astype(np.int64); z = np.zeros(len(i), np.int64)
    return mk._hash(i, z, z, seed)


def plank_disp(seed, spacing, along="t", groove=0.006, step=0.004, facet=0.002, offset=0.0):
    """Boards side by side: a dark gap between each pair, and every board sitting a touch proud or shy."""
    def f(s, t, P, N, L, T):
        c = (t if along == "t" else s) + offset
        k = np.floor(c / spacing); fr = c / spacing - k
        dist = np.minimum(fr, 1 - fr) * spacing
        d = -groove * np.exp(-(dist / 0.0035) ** 2)
        d = d + (_h1(k, seed) - 0.5) * step
        q = np.stack([s / 0.2, t / 0.08, np.zeros_like(s)], 1) + seed
        d = d + mk.worley(q, seed)[3] * facet
        e = np.minimum(s, L - s)
        return d - (1 - mk.smooth(e, 0, 0.02)) ** 2 * 0.004
    return f


def hopper(mat, w, d, h, taper=1.3, wall=0.035, floor=0.04, seed=0, planks=4, res=0.01, chamfer=0.012):
    """An open-topped plank box, wider at the top: outer faces, rim, inner faces and floor in one part."""
    out = {}
    base_l = mk.rect_profile(w, d, chamfer)
    base_h = mk.round_profile(mk.rect_profile(w, d, chamfer), res, 1)
    f_in = 1 + (taper - 1) * floor / h
    rows_l = [(0.0, 1.0, 0.0), (h, taper, 0.0), (h, taper, wall), (floor, f_in, wall)]
    for tag, base in (("l", base_l), ("h", base_h)):
        rows = rows_l
        if tag == "h":
            rows = []
            for (z0, s0, i0), (z1, s1, i1) in zip(rows_l[:-1], rows_l[1:]):
                n = max(2, int(max(abs(z1 - z0), abs(i1 - i0)) / res))
                for k in range(n):
                    a = k / n
                    rows.append((z0 + (z1 - z0) * a, s0 + (s1 - s0) * a, i0 + (i1 - i0) * a))
            rows.append(rows_l[-1])
        pc = np.vstack([base, base[:1]])
        pn = mk._pnormals(base); pn = np.vstack([pn, pn[:1]])
        tl = mk._plen(pc)
        m = len(pc)
        V = np.zeros((len(rows), m, 3)); dist = np.zeros(len(rows))
        for k, (z, sc, ins) in enumerate(rows):
            fx = (w * sc - 2 * ins) / w; fy = (d * sc - 2 * ins) / d
            V[k, :, 0] = pc[:, 0] * fx; V[k, :, 1] = pc[:, 1] * fy; V[k, :, 2] = z
            if tag == "h":
                side = 1.0 if ins < wall * 0.5 else -1.0
                on_face = 0.0 if (0 < ins < wall) else 1.0
                zz = np.full(m, z)
                ph = h / planks
                kz = np.floor(zz / ph); fr = zz / ph - kz
                dd = np.minimum(fr, 1 - fr) * ph
                g = -0.009 * np.exp(-(dd / 0.004) ** 2) * on_face
                face_id = (tl / (tl[-1] / 4) + 0.5).astype(np.int64)
                g = g + (_h1(kz.astype(np.int64) + face_id * 7, seed) - 0.5) * 0.007 * on_face
                q = np.stack([tl / 0.2, zz / 0.07, np.zeros(m)], 1) + seed
                g = g + mk.worley(q, seed)[3] * 0.003
                g[-1] = g[0]
                V[k, :, 0] += pn[:, 0] * g * side; V[k, :, 1] += pn[:, 1] * g * side
            if k:
                dist[k] = dist[k - 1] + max(abs(rows[k][0] - rows[k - 1][0]), abs(rows[k][2] - rows[k - 1][2]), 1e-4)
        n = len(rows)
        fb = [mk.grid_faces(n, m)]
        tt, dd2 = np.meshgrid(tl, dist, indexing="xy")
        uv = np.stack([tt.ravel(), dd2.ravel()], 1)
        zs = np.repeat(np.array([r[0] for r in rows]), m)
        gco = np.stack([tt.ravel(), zs, np.zeros(n * m)], 1)
        verts = V.reshape(-1, 3)
        off = n * m
        for ring, flipc, uoff in ((V[0, :-1], True, 0.0), (V[-1, :-1], False, w * taper + 0.05)):
            k = len(ring)
            if tag == "h":
                c = ring.mean(axis=0, keepdims=True); idx = np.arange(k)
                tri = np.stack([np.full(k, off + k), off + idx, off + (idx + 1) % k], 1)
                verts = np.vstack([verts, ring, c]); fb.append(tri[:, ::-1] if flipc else tri)
                cu = np.vstack([ring[:, :2], c[:, :2]]); off += k + 1
            else:
                ng = (off + np.arange(k))[None, :]
                verts = np.vstack([verts, ring]); fb.append(ng[:, ::-1] if flipc else ng)
                cu = ring[:, :2].copy(); off += k
            g2 = np.hstack([cu[:, ::-1], np.zeros((len(cu), 1))])
            cu = cu + np.array([uoff + w, dist[-1] + d * taper * 0.6 + 0.05])
            uv = np.vstack([uv, cu]); gco = np.vstack([gco, g2])
        fb = mk._orient(verts, fb)
        out[tag] = (verts, fb, uv, gco)
    o3 = rng(seed + 999).uniform(-50, 50, 3)
    return Part(mat, out["l"][0], out["l"][1], out["l"][2], out["h"][0], out["h"][1], out["h"][3] + o3, 60.0)

# ----------------------------------------------------------------------------------------------------------------------
# Wheels
# ----------------------------------------------------------------------------------------------------------------------

def iron_wheel(R=0.15, seed=0):
    """A flanged cart wheel turned about local Z (outer face +Z): solid web with raised spokes baked in."""
    lo = [(0, -0.035), (0.05, -0.035), (R + 0.022, -0.02), (R + 0.022, -0.008), (R, 0.0), (R, 0.035), (0.05, 0.045), (0, 0.045)]
    hi = [(0, -0.035), (0.045, -0.035), (0.05, -0.03), (0.055, -0.018), (R - 0.03, -0.016), (R + 0.018, -0.02), (R + 0.022, -0.017),
          (R + 0.022, -0.009), (R + 0.004, -0.004), (R, 0.0), (R, 0.032), (R - 0.004, 0.036), (R - 0.028, 0.034), (R - 0.034, 0.016),
          (0.06, 0.014), (0.052, 0.03), (0.048, 0.045), (0.02, 0.048), (0, 0.048)]
    parts = [lathe("iron_rust", lo, segs=10, res=0.004, seed=seed, rough=0.0012, prof_hi=hi)]
    for k in range(5):
        a = k * 2 * math.pi / 5 + seed
        p0 = (0.045 * math.cos(a), 0.045 * math.sin(a), 0.022); p1 = ((R - 0.03) * math.cos(a), (R - 0.03) * math.sin(a), 0.022)
        parts.append(beam_between("iron_rust", p0, p1, 0.024, 0.024, up=(0, 0, 1), chamfer=0.005, res=0.004, facet=0.001,
                                  chip=0.001, seed=seed + k, stations=2, wander=0).high_only())
    parts.append(spike((0, 0, 0.05), (0, 0, 1), r=0.014, proud=0.008, seed=seed))
    return parts


def wood_wheel(R=0.25, seed=0):
    """A spoked wooden wheel with an iron tyre, about local Z."""
    rim = [(R - 0.05, -0.024), (R, -0.024), (R, 0.024), (R - 0.05, 0.024), (R - 0.05, -0.024)]
    parts = [lathe("oak_old", rim, segs=12, res=0.006, seed=seed, rough=0.003)]
    tyre = [(R - 0.004, -0.026), (R + 0.003, -0.026), (R + 0.003, 0.026), (R - 0.004, 0.026), (R - 0.004, -0.026)]
    parts.append(lathe("iron_rust", tyre, segs=12, res=0.004, seed=seed + 1).high_only())
    hub = [(0, -0.06), (0.04, -0.06), (0.052, -0.02), (0.052, 0.02), (0.04, 0.06), (0, 0.06)]
    parts.append(lathe("oak_old", hub, segs=8, res=0.005, seed=seed + 2, rough=0.002))
    for k in range(8):
        a = k * math.pi / 4 + 0.2
        p0 = (0.04 * math.cos(a), 0.04 * math.sin(a), 0); p1 = ((R - 0.04) * math.cos(a), (R - 0.04) * math.sin(a), 0)
        parts.append(beam_between("oak_old", p0, p1, 0.03, 0.034, up=(0, 0, 1), chamfer=0.008, res=0.005, facet=0.002,
                                  chip=0.003, seed=seed + 5 + k, stations=2, wander=0))
    return parts


def on_axis(parts, origin, axis, up=(0, 0, 1)):
    """Stands lathe-built parts (axis local Z) so their axis runs along 'axis'."""
    a = np.array(axis, float); a /= np.linalg.norm(a)
    xd = np.cross(up, a) if abs(np.dot(up, a)) < 0.9 else np.cross((1, 0, 0), a)
    for p in parts:
        p.place(origin, xd, a)
    return parts


def moved(parts, x=0, y=0, z=0, rot=0):
    for p in parts:
        p.rot(rot).move(x, y, z)
    return parts

# ----------------------------------------------------------------------------------------------------------------------
# Track
# ----------------------------------------------------------------------------------------------------------------------

RAIL_LO = [(-0.032, 0), (0.032, 0), (0.01, 0.02), (0.018, 0.05), (-0.018, 0.05), (-0.01, 0.02)]
RAIL_HI = [(-0.032, 0), (0.032, 0), (0.032, 0.006), (0.01, 0.016), (0.008, 0.034), (0.019, 0.038), (0.019, 0.047), (0.014, 0.05),
           (-0.014, 0.05), (-0.019, 0.047), (-0.019, 0.038), (-0.008, 0.034), (-0.01, 0.016), (-0.032, 0.006)]
SLEEPER_TOP = 0.07
HALF_GAUGE = 0.32   # rail centres; 0.6 m between the inner faces of the heads


def rail(pts2d, lo_step=None, seed=0):
    pts = np.asarray(pts2d, float)
    p3 = np.hstack([pts, np.full((len(pts), 1), SLEEPER_TOP)])
    lo = p3[[0, -1]] if lo_step is None else mk.resample(p3, lo_step)
    hi = mk.resample(p3, 0.01)
    def disp(s, t, P, N, L, T):
        return mk.fbm(np.stack([s / 0.06, t / 0.02, np.zeros_like(s)], 1) + seed, seed, 3) * 0.0012
    return mk.sweep("iron_rail", lo, np.array(RAIL_LO), hi, mk.resample(np.array(RAIL_HI), 0.004, closed=True), disp=disp, seed=seed, sharp=50)


def sleeper(p, direction, length=0.92, seed=0):
    d = np.array(direction, float); d /= np.linalg.norm(d)
    r = rng(seed)
    L = length + r.uniform(-0.04, 0.05)
    c = np.array([p[0], p[1], SLEEPER_TOP - 0.045]) + d * r.uniform(-0.02, 0.02)
    return [beam_between("oak_old", c - d * L / 2, c + d * L / 2, 0.15 + r.uniform(-0.015, 0.02), 0.09,
                         chamfer=0.016, seed=seed, stations=2, wander=0, facet=0.006, chip=0.014)]


def bed(path2d, hw=0.6, seed=0, lo_step=0.5, crown=0.03, ends=True):
    """A low strip of packed earth and stone under the track; its edges sink below the tunnel floor."""
    out = {}
    path2d = np.asarray(path2d, float)
    for tag, step, na in (("l", lo_step, 5), ("h", 0.02, int(2 * hw / 0.02))):
        p = mk.resample(path2d, step)
        t = np.gradient(p, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True)
        nrm = np.stack([-t[:, 1], t[:, 0]], 1)
        s = mk._plen(p)
        a = np.linspace(-hw, hw, na)
        X = p[:, None, 0] + nrm[:, None, 0] * a[None, :]; Y = p[:, None, 1] + nrm[:, None, 1] * a[None, :]
        prof = crown * (1 - (a / hw) ** 2) - 0.035 * mk.smooth(np.abs(a), hw * 0.75, hw)
        Z = np.broadcast_to(prof[None, :], X.shape).copy()
        q = np.stack([X.ravel(), Y.ravel(), np.zeros(X.size)], 1)
        w = (mk.smooth(np.minimum(s, s[-1] - s), 0, 0.25)[:, None] * np.ones_like(X)) if ends else np.ones_like(X)
        nz = mk.fbm(q / 0.35 + seed, seed, 3) * 0.018
        if tag == "h":
            nz = nz + mk.fbm(q / 0.06 + seed, seed + 1, 3) * 0.006
        Z += nz.reshape(X.shape) * w * (1 - mk.smooth(np.abs(a), hw * 0.7, hw))[None, :]
        ss, aa = np.meshgrid(s, a, indexing="ij")
        out[tag] = (np.stack([X, Y, Z], 2), np.stack([ss, aa], 2))
    return height_part("mud", out["l"][0], out["h"][0], out["l"][1], flip=True, uvscale=0.6)


def arc(c, r, a0, a1, n=40):
    a = np.radians(np.linspace(a0, a1, n))
    return np.stack([c[0] + r * np.cos(a), c[1] + r * np.sin(a)], 1)


def line(p0, p1, n=2):
    return np.stack([np.linspace(p0[0], p1[0], n), np.linspace(p0[1], p1[1], n)], 1)


def offset_path(p, d):
    t = np.gradient(p, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True)
    return p + np.stack([-t[:, 1], t[:, 0]], 1) * d


def track(center, sleepers_at, seed=0, lo_step=None, hw=0.6, with_bed=True, sleeper_len=0.92, ends=True):
    """Two rails, sleepers at the given distances along the centre line, dog spikes and an earth bed."""
    center = np.asarray(center, float)
    if len(center) == 2:
        center = line(center[0], center[1], 12)
    parts = [rail(offset_path(center, HALF_GAUGE), lo_step, seed), rail(offset_path(center, -HALF_GAUGE), lo_step, seed + 1)]
    s = mk._plen(center)
    t = np.gradient(center, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True)
    for k, d in enumerate(sleepers_at):
        x = np.interp(d, s, center[:, 0]); y = np.interp(d, s, center[:, 1])
        n = np.array([-np.interp(d, s, t[:, 1]), np.interp(d, s, t[:, 0]), 0.0])
        parts += sleeper((x, y), n, sleeper_len, seed * 31 + k)
        for sg in (-1, 1):
            for side in (-1, 1):
                q = np.array([x, y, 0]) + n * (sg * HALF_GAUGE + side * 0.04)
                parts.append(spike((q[0], q[1], SLEEPER_TOP + 0.002), (0, 0, 1), r=0.012, proud=0.012, seed=seed + k))
    if with_bed:
        parts.append(bed(center, hw, seed, ends=ends))
    return parts
