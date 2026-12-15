"""Mine (Blender-2, 2.7): the old Mine pieces the 14 December mine kit does not replace, rebuilt with the mine kit's
methods (mk parts, high-to-low bake, per-piece maps) and its look: wet brown-grey rock in tilted beds (mk.facets for
the broken faces, never worley paving), old adzed oak, rusty forged iron, warm lantern glass.

Each piece keeps the old one's name, size (within about 5 %) and pivot (old layouts in Tools/Blender/build_kit.py,
"Mine"). Blender axes: x across, y depth (front -y), z up; pivot as the old piece (floor centre unless noted).
"""
import math
import numpy as np
from mkcommon import mk, Part, beam_between, rod_between, tube_path, lathe, lump, box_part, height_part, rng, spike, strap
import mkcommon
import bakeset

PIECES = {}


def piece(name, **opts):
    def deco(fn):
        PIECES[name] = (fn, opts)
        return fn
    return deco


def mat_cloth(name, base, rough=0.92):
    """Coarse wool or linen: a weave of two fine stretched noises, soft mottling and a darker worn fringe."""
    m, nt = mk._new_mat(name)
    g = nt.attr()
    warp = nt.noise(nt.mapping(g, (420.0, 40.0, 40.0)), 1.0, 2, 0.5)
    weft = nt.noise(nt.mapping(g, (40.0, 420.0, 40.0)), 1.0, 2, 0.5)
    weave = nt.math("MULTIPLY", nt.math("ADD", warp, weft), 0.5)
    mott = nt.noise(g, 6.0, 4, 0.6)
    c0 = mk.hexc(base)
    col = nt.ramp(mott, [(0.3, tuple(x * 0.72 for x in c0[:3]) + (1,)), (0.55, c0), (0.8, tuple(min(1, x * 1.18) for x in c0[:3]) + (1,))])
    col = nt.mix(nt.ramp(weave, [(0.35, 0.25), (0.65, 0.0)]), col, tuple(x * 0.7 for x in c0[:3]) + (1,))
    stain = nt.ramp(nt.noise(g, 2.2, 3, 0.6), [(0.6, 0.0), (0.75, 0.45)])
    col = nt.mix(stain, col, mk.hexc("#2E261E"))
    h = nt.math("ADD", nt.math("MULTIPLY", weave, 0.8), nt.math("MULTIPLY", mott, 0.2))
    return mk._finish(name, m, nt, col, rough, 0.0, h, bump_dist=0.0012)


def materials():
    mkcommon.materials()                       # oak_old, oak_new, iron_rust, iron_rail, iron_black, rock, footing, ore, mud, rope, glass
    mk.mat_wood("oak_mid", "#6E5940", dark=0.55, light=1.3)               # cooper's oak, paler than the props' oak
    mk.mat_wood("oak_tar", "#3E3026", dark=0.6, light=1.25, grain=0.8)    # powder-keg staves, tarred dark
    mk.mat_rock("rubble", ("#665B4D", "#6B6051", "#776B5B"), wet_below=0.25, scale=1.6)
    mk.mat_rock("gravel", ("#5E5446", "#665B4C", "#716655"), wet_below=0.12, footing=True, scale=3.2)
    mk.mat_rope("fuse", "#7A6040")
    mat_cloth("cloth_red", "#7A2E26")


bakeset.SLOT_OF.update({"glass": "glow"})

# ======================================================================================================== helpers


def staves(width, depth=0.004):
    """Lathe displacement: a groove between staves every `width` metres of circumference, and each stave a touch proud
    or shy of its neighbours."""
    def f(aa, ll, P):
        k = np.floor(aa / width); fr = aa / width - k
        g = -depth * np.exp(-((np.minimum(fr, 1 - fr) * width) / 0.0025) ** 2)
        g = g + (mkcommon._h1(k, 7) - 0.5) * 0.003
        return g + mk.fbm(np.stack([aa / 0.03, ll / 0.25, 0 * aa], 1), 5, 3) * 0.0012
    return f


def cask(mat, R_end, R_bilge, H, seed, head_in=0.025, chime=0.012, hoop_mat="iron_rust", hoops=(), real_hoops=(), segs=16,
         head_boards=0.09):
    """A coopered cask standing on end: bulged staves, a recessed head at each end with boards, iron hoops.
    hoops / real_hoops: (z, width) bands, baked or real geometry."""
    zs = np.linspace(0, H, 13)
    rr = R_end + (R_bilge - R_end) * np.sin(np.pi * zs / H) ** 0.8
    t = chime
    prof = [(0.0, head_in), (R_end - t, head_in), (R_end - t, 0.0)] + [(r, z) for r, z in zip(rr, zs)] + \
           [(R_end - t, H), (R_end - t, H - head_in), (0.0, H - head_in)]
    prof = np.array(prof)
    # the outer staves get the stave grooves; the head (r < R_end - t, flat) gets board joints along x
    def disp(aa, ll, P):
        side = np.sqrt(P[:, 0] ** 2 + P[:, 1] ** 2) > R_end - t - 0.002
        g = staves(2 * math.pi * R_bilge / 22)(aa, ll, P) * side
        fr = (P[:, 0] / head_boards) % 1.0
        hb = -0.003 * np.exp(-((np.minimum(fr, 1 - fr) * head_boards) / 0.002) ** 2) * (~side)
        return g + hb
    parts = [lathe(mat, prof, segs=segs, res=0.006, seed=seed, disp=disp)]
    def r_at(z):
        return float(np.interp(z, zs, rr))
    for z, w in list(hoops) + list(real_hoops):
        ra, rb = r_at(z - w / 2), r_at(z + w / 2)
        p = [(ra - 0.003, z - w / 2), (ra + 0.006, z - w / 2), (rb + 0.006, z + w / 2), (rb - 0.003, z + w / 2), (ra - 0.003, z - w / 2)]
        hp = lathe(hoop_mat, p, segs=segs, res=0.004, seed=seed + int(z * 100))
        parts.append(hp if (z, w) in real_hoops else hp.high_only())
        for k in range(6):                          # rivets on the hoops
            a = k * math.pi / 3 + seed
            parts.append(spike(((r_at(z) + 0.006) * math.cos(a), (r_at(z) + 0.006) * math.sin(a), z), (math.cos(a), math.sin(a), 0),
                               r=0.006, proud=0.003, seed=k))
    return parts


def splintered(mat, p0, p1, w, h, seed, up=(0, 0, 1), ends=(False, True), n_spl=4, **kw):
    """A hewn timber snapped at one or both ends: the main beam stops short and long splinters run on past the break."""
    p0 = np.array(p0, float); p1 = np.array(p1, float)
    d = p1 - p0; L = np.linalg.norm(d); d /= L
    r = rng(seed)
    a = p0 + d * (0.16 if ends[0] else 0.0); b = p1 - d * (0.16 if ends[1] else 0.0)
    parts = [beam_between(mat, a, b, w, h, up=up, seed=seed, **kw)]
    upv = np.array(up, float); side = np.cross(d, upv); side /= np.linalg.norm(side); upv = np.cross(side, d)
    for e, (base, sg) in enumerate(((a, -1), (b, 1))):
        if not ends[e]:
            continue
        for k in range(n_spl):
            off = side * r.uniform(-w * 0.35, w * 0.35) + upv * r.uniform(-h * 0.35, h * 0.35)
            ln = r.uniform(0.07, 0.2)
            q0 = base - sg * d * 0.04 + off
            q1 = base + sg * d * ln + off * 1.15 + side * r.uniform(-0.02, 0.02) + upv * r.uniform(-0.02, 0.02)
            parts.append(beam_between(mat, q0, q1, w * r.uniform(0.16, 0.3), h * r.uniform(0.14, 0.26), up=up, seed=seed + 50 + k,
                                      chamfer=0.004, stations=2, wander=0.0, res=0.006, facet=0.002, chip=0.004, taper=0.6))
    return parts


class Heap:
    """A spill of broken rock and grit: an elliptic heap (radii a, b, height H) with an uneven outline, broken by big
    split facets; its rim sinks below the floor. height(x, y) gives the low poly's surface, so stones and grit can be
    bedded on it exactly (nothing buried, nothing floating)."""

    def __init__(self, a, b, H, seed, cx=0.0, cy=0.0, sink=0.04, power=0.9, bumps=0.05, wob=0.2, flat=0.0):
        self.a, self.b, self.H, self.seed, self.cx, self.cy = a, b, H, seed, cx, cy
        self.sink, self.power, self.bumps, self.wobk, self.flat = sink, power, bumps, wob, flat

    def wob(self, th):
        q = np.stack([np.cos(th) * 1.3 + self.seed, np.sin(th) * 1.3, 0 * th], -1).reshape(-1, 3)
        return 1 + self.wobk * mk.fbm(q, self.seed, 2).reshape(np.shape(th))

    def _z(self, R, X, Y, fine):
        q = np.stack([np.ravel(X), np.ravel(Y), np.zeros(np.size(X))], 1)
        prof = np.clip(1 - R ** 2, 0, 1) ** self.power
        if self.flat:                            # a broader, flatter top, steeper sides
            prof = np.minimum(1.0, prof * (1 + self.flat))
        Z = self.H * prof - self.sink * mk.smooth(R, 0.75, 1.0)
        n = mk.facets(q / 0.55 + self.seed, self.seed, k=0.6, tilt=1.2, hamp=0.8).reshape(np.shape(R)) * self.bumps * (1 - np.clip(R, 0, 1) ** 4)
        if fine:
            n = n + mk.facets(q / 0.14 + self.seed, self.seed + 3, k=0.8, concave=True).reshape(np.shape(R)) * 0.02 * (1 - np.clip(R, 0, 1) ** 4)
            n = n + mk.fbm(q / 0.04 + self.seed, self.seed + 4, 3).reshape(np.shape(R)) * 0.004
        return Z + n

    def height(self, x, y):
        dx, dy = (x - self.cx) / self.a, (y - self.cy) / self.b
        th = math.atan2(dy, dx)
        R = math.hypot(dx, dy) / float(self.wob(np.array([th]))[0])
        if R >= 1:
            return -self.sink
        return float(self._z(np.array([R]), np.array([x]), np.array([y]), False)[0])

    def inside(self, r, frac=0.9):
        """A random point inside the outline (r: a numpy Generator)."""
        th = r.uniform(0, 2 * math.pi); rr = math.sqrt(r.uniform(0, 1)) * frac * float(self.wob(np.array([th]))[0])
        return self.cx + self.a * rr * math.cos(th), self.cy + self.b * rr * math.sin(th)

    def part(self, mat, nr=6, ns=24):
        out = {}
        a, b = self.a, self.b
        for tag in ("l", "h"):
            if tag == "l":
                rs = np.linspace(0, 1, nr + 1); us = np.linspace(0, 1, ns + 1)
            else:
                rs = np.linspace(0, 1, int(max(a, b) / 0.02) + 1); us = np.linspace(0, 1, int(2 * math.pi * max(a, b) / 0.02) + 1)
            R, U = np.meshgrid(rs, us, indexing="ij")
            th = U * 2 * math.pi
            w = self.wob(th)
            X = self.cx + a * R * np.cos(th) * w; Y = self.cy + b * R * np.sin(th) * w
            Z = self._z(R, X, Y, tag == "h")
            out[tag] = (np.stack([X, Y, Z], 2), np.stack([X, Y], 2))
        return height_part(mat, out["l"][0], out["h"][0], out["l"][1], flip=True, sharp=180.0)


def grit(mat, n, seed, heap, rmin=0.012, rmax=0.045, frac=0.92):
    """Small stones lying on a heap (baked only), each bedded a little into the surface."""
    r = rng(seed)
    out = []
    for k in range(n):
        rad = r.uniform(rmin, rmax)
        x, y = heap.inside(r, frac)
        z = heap.height(x, y)
        p = block_stone(mat, rad, seed * 7 + k, squash=(1, r.uniform(0.7, 1), 0.6), sub_lo=1, sub_hi=3)
        p.rot(r.uniform(0, 360)).move(x, y, z + rad * 0.15)
        p.hg = p.hv + np.array([seed * 0.37 % 20, k * 0.71 % 20, 0.0])
        out.append(p.high_only())
    return out


def block_stone(mat, rad, seed, squash=(1, 1, 0.75), sub_lo=2, sub_hi=5, split=0.55, scallop=0.05):
    """A broken stone: an icosphere cut back to the upper envelope of a few split planes (mk.facets, convex), so it
    has flat broken faces meeting in edges, its faces then scalloped by pick and fracture (concave facets)."""
    out = {}
    sq = np.array(squash, float)
    for tag, sub in (("l", sub_lo), ("h", sub_hi)):
        d, f = mk._ico(sub)
        q = d * 1.25 + seed * 7.7
        rr = 1 + mk.facets(q, seed, k=0.35, tilt=1.6, hamp=0.6) * split
        if tag == "h":
            rr = rr + mk.facets(d * 4.0 + seed * 3.3, seed + 9, k=0.8, tilt=1.0, hamp=0.6, concave=True) * scallop
            rr = rr + mk.fbm(d * 16 + seed, seed + 3, 3) * 0.012
        v = d * rr[:, None] * rad * sq
        out[tag] = (v, mk._orient(v, [f]))
    # the split planes push the stone out unevenly: scale it back so its low poly spans exactly rad * squash
    ext = (out["l"][0].max(0) - out["l"][0].min(0)) / 2
    k = rad * sq / np.maximum(ext, 1e-6)
    out = {t: (v * k, f) for t, (v, f) in out.items()}
    lv, lf = out["l"]
    fl = lf[0]
    sv = lv[fl.ravel()]
    sf = [np.arange(len(sv)).reshape(-1, 3)]
    p = Part(mat, sv, sf, None, out["h"][0], out["h"][1], out["h"][0].copy(), 180.0)
    p._smart = True
    return p


def stones(mat, specs, seed, heap=None):
    """Real broken stones: specs = [(x, y, z, radius, squash_z)], each bedded a quarter of its height into what lies
    under it (the heap's surface when given, else z). gco is world space, so beds and colour run on across stones."""
    r = rng(seed)
    out = []
    for k, (x, y, z, rad, sz) in enumerate(specs):
        p = block_stone(mat, rad, seed * 13 + k, squash=(1, r.uniform(0.72, 1.0), sz), sub_lo=2 if rad > 0.15 else 1,
                        sub_hi=6 if rad > 0.18 else 5)
        p.rot(r.uniform(0, 360), "Z").rot(r.uniform(-15, 15), "X")
        if heap is not None:
            z = heap.height(x, y)
        p.move(x, y, z - float(p.lv[:, 2].min()) - 0.25 * rad * sz)
        p.hg = p.hv + np.array([seed * 0.37 % 20, k * 0.71 % 20, 0.0])
        out.append(p)
    return out


def rock_mass(mat, rx, ry, h, seed, z0=-0.25, sq=3.2, foot=1.1, shoulder=0.84, lean=(0.0, 0.0), amp=0.5, cx=0.0, cy=0.0,
              nu=44, nv=22):
    """A standing chunk of hewn mine rock: a squared, broad-footed mass whose sides are big split facets (mk.facets)
    scalloped by pick work, with a broken, uneven top. Smart UVs on the low poly, world-space gco on the high."""
    # profile (radius scale, z), foot to crown
    prof = np.array([(foot, z0), (foot * 0.99, z0 + 0.25), (1.0, z0 + 0.6), (0.97, z0 + h * shoulder), (0.84, z0 + h * 0.9),
                     (0.55, z0 + h * 0.98), (0.0, z0 + h)])
    out = {}
    for tag in ("l", "h"):
        if tag == "l":
            pr = mk.resample(prof * np.array([max(rx, ry), 1.0]), (h + max(rx, ry)) / nv) / np.array([max(rx, ry), 1.0])
            us = np.linspace(0, 1, nu + 1)
        else:
            pr = mk.resample(prof * np.array([max(rx, ry), 1.0]), 0.022) / np.array([max(rx, ry), 1.0])
            us = np.linspace(0, 1, int(2 * math.pi * max(rx, ry) * 1.1 / 0.022) + 1)
        pr[-1] = prof[-1]
        Uu, Vi = np.meshgrid(us, np.arange(len(pr)), indexing="ij")
        th = Uu * 2 * math.pi
        s = pr[Vi, 0]; Z = pr[Vi, 1]
        c, sn = np.cos(th), np.sin(th)
        ce = np.sign(c) * np.abs(c) ** (2 / sq); se = np.sign(sn) * np.abs(sn) ** (2 / sq)
        hz = np.clip((Z - z0) / h, 0, 1)
        X = cx + rx * s * ce + lean[0] * hz; Y = cy + ry * s * se + lean[1] * hz
        P = np.stack([X, Y, Z], -1).reshape(-1, 3)
        N = np.stack([(X - cx - lean[0] * hz) / rx ** 2, (Y - cy - lean[1] * hz) / ry ** 2,
                      np.clip(Z - (z0 + h * 0.6), 0, None) / (h * 0.3) ** 2 * 0.6], -1).reshape(-1, 3)
        N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
        o = seed * 3.7
        w = P + 0.3 * np.stack([mk.fbm(P / 1.6 + o, seed, 2), mk.fbm(P / 1.6 + o + 9.1, seed + 1, 2), mk.fbm(P / 1.6 + o + 4.4, seed + 2, 2)], 1)
        sc = np.array([1.0, 1.0, 0.7])           # beds: the big facets are wider than tall
        d = mk.facets(w / sc + o, seed + 2, k=0.5, tilt=1.45, hamp=0.9) * amp + mk.fbm(w / 2.4 + o, seed + 3, 2) * amp * 0.2
        if tag == "h":
            d = d + mk.facets(w / np.array([0.42, 0.42, 0.3]) + o, seed + 4, k=0.8, tilt=1.0, hamp=0.7, concave=True) * amp * 0.2
            d = d + mk.fbm(w / 0.35 + o, seed + 5, 3) * 0.02
            d = d + mk.fbm(w / 0.05 + o, seed + 9, 3) * 0.005
        else:
            d = d + mk.facets(w / np.array([0.42, 0.42, 0.3]) + o, seed + 4, k=0.8, tilt=1.0, hamp=0.7, concave=True) * amp * 0.2 - 0.004
        d = d * mk.smooth(P[:, 2], z0, z0 + 0.15)     # no displacement right at the buried foot ring
        V = P + N * d[:, None]
        n, m = Uu.shape
        f = [mk.grid_faces(n, m)]
        f = mk._orient(V, f)
        out[tag] = (V, f)
    off = rng(seed + 999).uniform(-20, 20, 3); off[2] = 0
    # per-corner low verts, so smart UV can cut seams (with shared verts the whole mass came out as one smeared
    # island); build_low welds them again by position, keeping the UV seams
    lv, lf = out["l"]
    fl = lf[0]
    sv = lv[fl.ravel()]
    sf = [np.arange(len(sv)).reshape(-1, fl.shape[1])]
    p = Part(mat, sv, sf, None, out["h"][0], out["h"][1], out["h"][0] + off, sharp=180.0)
    p._smart = True
    return p

# ======================================================================================================== pieces


@piece("barrel", size=1024)
def barrel():
    """A cooper's oak barrel, 0.95 m: 22 staves bulged at the bilge, four iron hoops, a boarded head."""
    return cask("oak_mid", 0.305, 0.352, 0.95, 31, hoops=((0.07, 0.045), (0.88, 0.045)), real_hoops=((0.3, 0.05), (0.65, 0.05)), segs=18)


def keg(seed, rot=0.0, x=0.0, y=0.0, z=0.0):
    parts = cask("oak_tar", 0.215, 0.248, 0.6, seed, head_in=0.02, hoops=((0.05, 0.035), (0.55, 0.035)), real_hoops=((0.3, 0.05),),
                 segs=14, head_boards=0.08)
    # a wooden bung in the head, a red cloth tag tied on with cord (army stores' marking; no lettering)
    parts.append(lathe("oak_old", [(0, 0), (0.028, 0), (0.026, 0.02), (0.0, 0.022)], segs=6, res=0.003, seed=seed + 1).move(0.07, 0.04, 0.58))
    cord = np.array([(0.25 * math.cos(a), 0.25 * math.sin(a), 0.34 + 0.004 * math.sin(3 * a)) for a in np.linspace(0, 2 * math.pi, 41)])
    parts.append(tube_path("rope", cord, 0.004, segs=3, res=0.004, seed=seed + 2, caps=False).high_only())
    tag = box_part("cloth_red", 0.17, 0.012, 0.11, chamfer=0.003, seed=seed + 3, facet=0.0015, chip=0.002)
    tag.rot(4).move(0.0, -0.257, 0.2)
    parts.append(tag)
    for p in parts:
        p.rot(rot).move(x, y, z)
    return parts


@piece("powder_keg", size=1024)
def powder_keg():
    """A small tarred keg of blasting powder (war-surplus army stores): three hoops, a bung, a red cloth tag."""
    return keg(41)


@piece("powder_kegs_stack", size=1024)
def powder_kegs_stack():
    """Two kegs on the floor, a board across them and a third keg on the board."""
    parts = keg(51) + keg(61, rot=40, x=0.5, y=0.1)
    parts.append(beam_between("oak_old", (-0.14, 0.03, 0.615), (0.66, 0.08, 0.615), 0.2, 0.03, seed=70, chamfer=0.006, stations=2,
                              facet=0.002, chip=0.006))
    parts += keg(71, rot=-25, x=0.25, y=0.06, z=0.63)
    return parts


@piece("fuse_coil", size=1024, cage=0.015, ray=0.04, bake_kw=dict(ao_strength=0.35, cavity=0.3))
def fuse_coil():
    """A coil of tarred fuse cord on the floor, its free end run out across the ground (the low poly is the coil's
    outline; the turns are baked)."""
    parts = []
    lo = [(0.12, 0.0), (0.22, 0.0), (0.225, 0.03), (0.215, 0.1), (0.18, 0.118), (0.14, 0.11), (0.12, 0.08), (0.12, 0.0)]
    ring = lathe("fuse", lo, segs=14, res=0.01, seed=81)
    ring.hv = ring.hf = ring.hg = None
    parts.append(ring)
    r = rng(82)
    for layer in range(4):
        z = 0.012 + layer * 0.024
        rad0, rad1 = 0.205 - layer * 0.006, 0.135 + layer * 0.006
        turns = 3.2
        a = np.linspace(0, 2 * math.pi * turns, int(turns * 60))
        rr = rad0 + (rad1 - rad0) * a / a[-1]
        pts = np.stack([rr * np.cos(a + layer), rr * np.sin(a + layer), z + 0.004 * np.sin(a * 2.3 + layer)], 1)
        parts.append(tube_path("fuse", pts, 0.0115, segs=5, res=0.005, seed=83 + layer, caps=False).high_only())
    # the tail: off the outer turn and across the floor in a lazy curve, the cut end frayed a little
    tail = np.array([(0.2, 0.06, 0.012), (0.32, 0.12, 0.011), (0.5, 0.13, 0.011), (0.68, 0.06, 0.011), (0.85, 0.08, 0.011), (0.99, 0.13, 0.011)])
    tail = mk.resample(tail, 0.02)
    tail[:, 1] += 0.012 * np.sin(np.linspace(0, 9, len(tail)))
    parts.append(tube_path("fuse", tail, 0.011, segs=5, res=0.005, seed=88, lo_step=0.08))
    return parts


@piece("lantern_hanging", size=1024, has_glow=True)
def lantern_hanging():
    """A miner's lantern on a short chain and hook: horn-and-iron box, pyramid hood, amber glass (the glow slot).
    The pivot is the floor point under it, as the old one: body 0.05-0.43 m, the hook's top at 0.9 m."""
    parts = []
    gw = 0.15
    parts.append(box_part("glass", gw, gw, 0.22, chamfer=0.004, seed=91, facet=0.0005, chip=0.0).move(0, 0, 0.09))
    parts.append(box_part("iron_black", 0.2, 0.2, 0.03, chamfer=0.005, seed=92, facet=0.001, chip=0.001).move(0, 0, 0.06))
    parts.append(lathe("iron_black", [(0, 0.05), (0.06, 0.05), (0.085, 0.06), (0.0, 0.06)], segs=4, res=0.004, seed=93).rot(45))
    parts.append(box_part("iron_black", 0.19, 0.19, 0.02, chamfer=0.004, seed=94, facet=0.001, chip=0.001).move(0, 0, 0.31))
    hood = lathe("iron_black", [(0, 0), (0.155, 0), (0.15, 0.012), (0.04, 0.09), (0.03, 0.1), (0, 0.1)], segs=4, res=0.004, seed=95)
    parts.append(hood.rot(45).move(0, 0, 0.33))
    parts.append(lathe("iron_black", [(0, 0), (0.03, 0), (0.03, 0.02), (0.0, 0.02)], segs=6, res=0.003, seed=96).move(0, 0, 0.43))
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(rod_between("iron_black", (sx * 0.08, sy * 0.08, 0.075), (sx * 0.08, sy * 0.08, 0.32), 0.008, segs=4, seed=97))
        parts.append(rod_between("iron_black", (sx * 0.081, -0.081, 0.2), (sx * 0.081, 0.081, 0.2), 0.005, seed=98).high_only())
        parts.append(rod_between("iron_black", (-0.081, sx * 0.081, 0.2), (0.081, sx * 0.081, 0.2), 0.005, seed=99).high_only())
    # bail ring, chain and hook
    z = 0.45
    for k in range(6):
        h = 0.065
        ang = 0 if k % 2 == 0 else math.pi / 2
        link = np.array([(0.018 * math.cos(a) * math.cos(ang), 0.018 * math.cos(a) * math.sin(ang), z + h / 2 + (h / 2 - 0.006) * math.sin(a))
                         for a in np.linspace(0, 2 * math.pi, 13)])
        parts.append(tube_path("iron_black", link, 0.0055, segs=4, res=0.003, seed=100 + k, caps=False, lo_step=0.02))
        z += h - 0.014
    hook = np.array([(0.0, 0, z), (0.0, 0, z + 0.06), (0.0, 0, z + 0.1), (0.015, 0, z + 0.125), (0.04, 0, z + 0.12), (0.05, 0, z + 0.095)])
    parts.append(tube_path("iron_black", mk.resample(hook, 0.01), 0.007, segs=4, res=0.003, seed=110, lo_step=0.03))
    return parts


@piece("mine_beam", size=1024)
def mine_beam():
    """A loose 3 m roof timber, adzed square, an old spike and a strap still on it."""
    parts = [beam_between("oak_old", (-1.5, 0, 0.14), (1.5, 0, 0.14), 0.28, 0.272, seed=120, chamfer=0.026, bow=-0.008)]
    for x in (-1.32, 1.3):
        parts.append(spike((x, 0, 0.278), (0, 0, 1), r=0.022, seed=121))
    parts.append(strap((-1.36, -0.142, 0.03), (-1.36, -0.142, 0.25), 0.055, 0.007, (0, -1, 0), seed=122))
    for zz in (0.07, 0.21):
        parts.append(spike((-1.36, -0.148, zz), (0, -1, 0), r=0.012, proud=0.007, seed=123))
    parts.append(spike((0.42, -0.141, 0.13), (0, -1, 0), r=0.02, seed=124))
    return parts


@piece("collapse_beams", size=1024, cage=0.04, ray=0.1)
def collapse_beams():
    """The timbers of a frame that gave way: a cap beam on the floor, a snapped brace propped across it, a post lying
    broken, and the rock and grit that came down with them."""
    parts = []
    parts += splintered("oak_old", (-1.31, -0.34, 0.13), (1.24, 0.22, 0.13), 0.26, 0.25, 130, ends=(False, True), up=(0, 0, 1), chamfer=0.024)
    parts += splintered("oak_old", (0.8, 0.97, 0.12), (-0.38, 0.02, 0.91), 0.24, 0.24, 140, ends=(True, True), up=(0, 0, 1), chamfer=0.022)
    parts += splintered("oak_old", (-0.92, -0.05, 0.13), (-0.64, -1.62, 0.13), 0.25, 0.25, 150, ends=(False, True), up=(0, 0, 1), chamfer=0.024)
    for p in ((-1.05, -0.37, 0.26), (0.6, -0.19, 0.258)):
        parts.append(spike(p, (0, 0, 1), r=0.022, seed=131))
    heap = Heap(1.1, 1.0, 0.05, 161, cx=0.0, cy=-0.3, sink=0.03, bumps=0.03, wob=0.25)
    parts.append(heap.part("gravel", nr=3, ns=20))
    parts += stones("rubble", [(0.3, -0.75, 0.0, 0.2, 0.62), (0.62, -0.5, 0.0, 0.13, 0.7), (-0.15, 0.55, 0.0, 0.16, 0.66),
                               (-1.0, 0.55, 0.0, 0.12, 0.7), (0.05, -1.25, 0.0, 0.11, 0.7), (1.05, 0.55, 0.0, 0.1, 0.7)], 160, heap)
    parts += grit("gravel", 70, 162, heap)
    return parts


@piece("collapse_pile", size=2048, cage=0.1, ray=0.25)
def collapse_pile():
    """A fall of roof rock choking a 3 m passage: a heap of broken rock and grit, covered in split blocks, a snapped cap
    beam across it and a post driven askew."""
    heap = Heap(2.0, 2.1, 1.85, 171, cx=0.42, cy=0.0, sink=0.1, power=0.7, bumps=0.3, wob=0.22, flat=0.25)
    parts = [heap.part("rubble", nr=8, ns=28)]
    r = rng(172)
    specs = []
    for k in range(30):
        base = r.uniform(0.2, 0.5)
        for tries in range(60):                  # apart enough not to grow into each other
            x, y = heap.inside(r, 0.92)
            rr = math.hypot((x - heap.cx) / heap.a, (y - heap.cy) / heap.b)
            rad = base * (1.1 - 0.45 * rr)
            if all(math.hypot(x - s[0], y - s[1]) > 0.8 * (rad + s[3]) for s in specs):
                break
        specs.append((x, y, 0.0, rad, r.uniform(0.55, 0.85)))
    parts += stones("rubble", specs, 173, heap)
    parts += splintered("oak_old", (-1.55, -1.0, 0.35), (1.95, 0.85, 1.3), 0.28, 0.28, 174, ends=(False, True), up=(0, 0, 1), chamfer=0.026)
    parts += splintered("oak_old", (1.75, -0.6, 0.0), (0.95, 0.22, 2.42), 0.26, 0.26, 175, ends=(False, True), up=(0, 0, 1), chamfer=0.024)
    parts += grit("gravel", 260, 176, heap, rmin=0.02, rmax=0.07)
    return parts


def rubble_set(seed, a, b, H, cx, cy, n_big, rbig, n_small, rsmall, n_grit, szbig=(0.75, 0.95)):
    r = rng(seed)
    heap = Heap(a, b, H, seed + 1, cx=cx, cy=cy, sink=0.03, power=1.2, bumps=0.04, wob=0.25)
    parts = [heap.part("gravel", nr=4, ns=22)]
    specs = []
    for k in range(n_big + n_small):
        big = k < n_big
        rad = r.uniform(*(rbig if big else rsmall))
        for tries in range(60):                  # keep stones apart, so they don't grow into each other
            x, y = heap.inside(r, (0.6 if big else 0.88) + tries * 0.004)
            if all(math.hypot(x - s[0], y - s[1]) > 0.85 * (rad + s[3]) for s in specs):
                break
        specs.append((x, y, 0.0, rad, r.uniform(*szbig) if big else r.uniform(0.55, 0.8)))
    parts += stones("rubble", specs, seed + 2, heap)
    parts += grit("gravel", n_grit, seed + 3, heap)
    return parts


@piece("rubble_small", size=1024, cage=0.04, ray=0.1)
def rubble_small():
    return rubble_set(181, 0.37, 0.54, 0.06, -0.11, -0.15, 2, (0.155, 0.19), 4, (0.05, 0.09), 30)


@piece("rubble_medium", size=1024, cage=0.06, ray=0.16)
def rubble_medium():
    return rubble_set(191, 1.0, 1.02, 0.14, 0.08, -0.23, 4, (0.24, 0.33), 9, (0.07, 0.14), 90)


@piece("rubble_large", size=2048, cage=0.1, ray=0.25)
def rubble_large():
    return rubble_set(201, 1.9, 1.88, 0.32, 0.36, -0.38, 5, (0.45, 0.6), 14, (0.1, 0.22), 200)


WALL = dict(size=2048, cage=0.15, ray=0.4, bake_kw=dict(ao_strength=0.45, edge=0.15, cavity=0.2))


@piece("rock_wall_a", **WALL)
def rock_wall_a():
    """A standing chunk of tunnel rock for a 2 m grid, 4 m tall (its foot sunk 0.24 m), as the old one."""
    return [rock_mass("rubble", 1.0, 0.99, 3.92, 211, z0=-0.24, cx=0.08, cy=0.01)] + \
        stones("rubble", [(1.1, -0.95, 0.0, 0.2, 0.7), (-0.9, -1.05, 0.0, 0.14, 0.7)], 212)


@piece("rock_wall_b", **WALL)
def rock_wall_b():
    return [rock_mass("rubble", 1.05, 1.14, 4.45, 221, z0=-0.27, cx=-0.15, cy=0.08, lean=(0.08, -0.05))] + \
        stones("rubble", [(-1.15, -0.95, 0.0, 0.18, 0.7)], 222)


@piece("rock_wall_c", **WALL)
def rock_wall_c():
    return [rock_mass("rubble", 1.14, 1.12, 5.05, 231, z0=-0.30, cx=-0.07, cy=-0.03, lean=(-0.06, 0.05), shoulder=0.72)] + \
        stones("rubble", [(1.05, -1.0, 0.0, 0.16, 0.7), (-0.6, -1.25, 0.0, 0.12, 0.7)], 232)
