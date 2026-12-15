"""Shared shapes and materials for the Figures set (Blender-2, 2.7), on mk.py's parts and bake.

Materials are mk-style high-poly shaders (baked to each piece's 1K maps). The Elder ones follow
docs/world/elder-age-look.md: seamless green-black stone (#1E2622, sheen #6E8A86), a dull pale alloy that does not rust
(#A9ACA6), ward-light #BFD8FF, the Prisoner's violet #7A4FB0. Alloy and stone are matte-satin and a little worn, never
glossy. `ward` parts go to the `<piece>_glow` slot and `frost` parts to `<piece>_frost` (bakeset.SLOT_OF).
"""
import math
import numpy as np
import mk
from mk import Part, rng, lathe, tube_path, sweep, circle_profile, resample, grid_faces, _orient
import bakeset

bakeset.SLOT_OF.update({"ward": "glow", "ward_dim": "glow", "frost": "frost"})

# ======================================================================================================== materials


def mat_cloth(name, base, rough=0.93, fray=0.35, stain="#2E261E"):
    """Wool or linen: a fine weave, soft mottling, darker stains and a faded lighter bloom."""
    m, nt = mk._new_mat(name)
    g = nt.attr()
    warp = nt.noise(nt.mapping(g, (380.0, 38.0, 38.0)), 1.0, 2, 0.5)
    weft = nt.noise(nt.mapping(g, (38.0, 380.0, 38.0)), 1.0, 2, 0.5)
    weave = nt.math("MULTIPLY", nt.math("ADD", warp, weft), 0.5)
    mott = nt.noise(g, 5.0, 4, 0.6)
    c0 = mk.hexc(base)
    col = nt.ramp(mott, [(0.3, tuple(x * 0.74 for x in c0[:3]) + (1,)), (0.55, c0), (0.8, tuple(min(1, x * 1.2) for x in c0[:3]) + (1,))])
    col = nt.mix(nt.ramp(weave, [(0.35, 0.22), (0.65, 0.0)]), col, tuple(x * 0.72 for x in c0[:3]) + (1,))
    st = nt.ramp(nt.noise(g, 1.8, 3, 0.6), [(0.62, 0.0), (0.76, fray)])
    col = nt.mix(st, col, mk.hexc(stain))
    h = nt.math("ADD", nt.math("MULTIPLY", weave, 0.8), nt.math("MULTIPLY", mott, 0.2))
    return mk._finish(name, m, nt, col, rough, 0.0, h, bump_dist=0.0012)


def mat_alloy(name, base="#A9ACA6", metal=0.6, rough=0.62):
    """The Elder alloy: dull, pale, cloudy, never rusts; fine wiping scratches and soft tarnish, satin not mirror."""
    m, nt = mk._new_mat(name)
    g = nt.attr()
    cloud = nt.noise(g, 4.0, 4, 0.55)
    scr = nt.noise(nt.mapping(g, (2.0, 140.0, 2.0), rot=(0.3, 0.2, 0.7)), 1.0, 2, 0.5, 0.4)
    scratch = nt.ramp(nt.math("ABSOLUTE", nt.math("SUBTRACT", scr, 0.5)), [(0.0, 1.0), (0.02, 0.0)])
    scratch = nt.math("MULTIPLY", scratch, nt.ramp(nt.noise(g, 3.0, 2, 0.5), [(0.5, 0.0), (0.62, 1.0)]))
    tarn = nt.ramp(nt.noise(g, 1.6, 3, 0.6), [(0.55, 0.0), (0.75, 1.0)])
    c0 = mk.hexc(base)
    col = nt.ramp(cloud, [(0.25, tuple(x * 0.8 for x in c0[:3]) + (1,)), (0.55, c0), (0.8, tuple(min(1, x * 1.1) for x in c0[:3]) + (1,))])
    col = nt.mix(nt.math("MULTIPLY", tarn, 0.45), col, tuple(x * 0.6 for x in c0[:3]) + (1,))
    col = nt.mix(nt.math("MULTIPLY", scratch, 0.5), col, tuple(min(1, x * 1.25) for x in c0[:3]) + (1,))
    r = nt.math("ADD", rough, nt.math("MULTIPLY", tarn, 0.15))
    r = nt.math("SUBTRACT", r, nt.math("MULTIPLY", scratch, 0.08))
    h = nt.math("SUBTRACT", nt.math("MULTIPLY", cloud, 0.15), nt.math("MULTIPLY", scratch, 0.4))
    return mk._finish(name, m, nt, col, r, metal, h, bump_dist=0.0008)


def mat_elder(name, base="#1E2622", sheen="#6E8A86", rough=0.44):
    """Seamless green-black Elder stone: no blocks or tool marks, a faint pearly cloud in the colour, satin finish."""
    m, nt = mk._new_mat(name)
    g = nt.attr()
    cloud = nt.noise(g, 1.4, 4, 0.55)
    fine = nt.noise(g, 22.0, 3, 0.5)
    c0 = mk.hexc(base); s0 = mk.hexc(sheen)
    col = nt.ramp(cloud, [(0.3, tuple(x * 0.8 for x in c0[:3]) + (1,)), (0.6, c0), (0.85, tuple(min(1, x * 1.3) for x in c0[:3]) + (1,))])
    col = nt.mix(nt.ramp(nt.noise(g, 3.0, 3, 0.6, 0.6), [(0.62, 0.0), (0.8, 0.22)]), col, s0)
    r = nt.math("ADD", rough, nt.math("MULTIPLY", fine, 0.08))
    h = nt.math("MULTIPLY", fine, 0.06)
    return mk._finish(name, m, nt, col, r, 0.0, h, bump_dist=0.0006)


def mat_glow(name, base="#BFD8FF", strength=1.0):
    """Ward-light: pale blue-white, brightest along the middle; the only thing (with frost) in the Emission map."""
    m, nt = mk._new_mat(name)
    g = nt.attr()
    n = nt.noise(g, 18.0, 3, 0.5)
    c0 = mk.hexc(base)
    col = nt.ramp(n, [(0.3, tuple(x * 0.85 for x in c0[:3]) + (1,)), (0.7, tuple(min(1, x * 1.05) for x in c0[:3]) + (1,))])
    emis = nt.ramp(n, [(0.2, 0.8 * strength), (0.8, 1.0 * strength)])
    return mk._finish(name, m, nt, col, 0.5, 0.0, nt.math("MULTIPLY", n, 0.1), emis=emis, bump_dist=0.0005)


def mat_frost(name, base="#8E78B8", tip="#ECE6F7", strength=0.4):
    """Violet frost: feathery crystal growth, violet in the body, near white on its ridges, a faint shimmer."""
    m, nt = mk._new_mat(name)
    g = nt.attr()
    feather = nt.noise(nt.mapping(g, (60.0, 60.0, 14.0)), 1.0, 4, 0.65, 0.8)
    spark = nt.noise(g, 90.0, 2, 0.5)
    c0 = mk.hexc(base)
    col = nt.ramp(feather, [(0.3, tuple(x * 0.7 for x in c0[:3]) + (1,)), (0.55, c0), (0.8, mk.hexc(tip))])
    emis = nt.ramp(spark, [(0.3, 0.6 * strength), (0.8, 1.0 * strength)])
    h = nt.math("ADD", nt.math("MULTIPLY", feather, 0.6), nt.math("MULTIPLY", spark, 0.2))
    return mk._finish(name, m, nt, col, 0.62, 0.0, h, emis=emis, bump_dist=0.0012)


def mat_plain(name, base, rough=0.8, var=0.25, scale=6.0, metal=0.0, bump=0.002):
    """A soft mottled colour (shadow masses, chitin, slime)."""
    m, nt = mk._new_mat(name)
    g = nt.attr()
    n = nt.noise(g, scale, 4, 0.6)
    f = nt.noise(g, scale * 8, 3, 0.55)
    c0 = mk.hexc(base)
    col = nt.ramp(n, [(0.25, tuple(x * (1 - var) for x in c0[:3]) + (1,)), (0.55, c0), (0.85, tuple(min(1, x * (1 + var)) for x in c0[:3]) + (1,))])
    h = nt.math("ADD", nt.math("MULTIPLY", n, 0.5), nt.math("MULTIPLY", f, 0.3))
    return mk._finish(name, m, nt, col, nt.math("ADD", rough - 0.05, nt.math("MULTIPLY", f, 0.1)), metal, h, bump_dist=bump)


def vigil_materials():
    mat_cloth("robe", "#7C8AA0", fray=0.25, stain="#3A4250")
    mat_cloth("robe_dark", "#4A5262", fray=0.2, stain="#2A303A")
    mat_alloy("mask", "#C9CCC4", metal=0.25, rough=0.55)
    mat_alloy("alloy")
    mat_alloy("alloy_dark", "#7E827E", metal=0.65, rough=0.55)
    mat_elder("elder")
    mat_glow("ward")
    mat_glow("ward_dim", strength=0.55)
    mk.mat_iron("iron_rust", "#47382F", rust=0.75, metal=0.7)
    mat_frost("frost")
    mk.mat_wood("oak_wet", "#4A3B2C", dark=0.5, light=1.25)
    mk.mat_rope("rope", "#6E5C40")
    mat_cloth("coat", "#463C33", rough=0.85, fray=0.45, stain="#1E1A16")
    mat_cloth("banner", "#7A2E25", fray=0.4, stain="#3A1A14")
    mat_plain("shadow", "#16141B", rough=0.85, var=0.3, scale=3.0)
    mat_plain("chitin", "#8A8276", rough=0.62, var=0.22, scale=5.0, bump=0.003)
    mat_plain("leather", "#3B3029", rough=0.72, var=0.2, scale=8.0)
    mat_plain("slime", "#55574F", rough=0.5, var=0.3, scale=3.5, bump=0.004)

# ======================================================================================================== shapes


def revolve(mat, prof, segs, res, seed, fold=None, fine=None, ecc=None, c=(0.0, 0.0), sharp=50.0, a0=0.0, ex=2.0):
    """A surface of revolution about z with folds: prof is (r, z) bottom to top (r = 0 closes an end);
    fold(A, Z, R) -> radial offset on both meshes, fine(A, Z) -> high poly only, ecc(Z) -> y scale.
    UVs and gco: x round the circumference (metres at the widest radius), y along the profile."""
    prof = np.asarray(prof, float)
    out = {}
    rref = max(prof[:, 0].max(), 1e-3)
    for tag in ("l", "h"):
        p = prof if tag == "l" else resample(prof, res)
        ns = segs if tag == "l" else max(24, int(2 * math.pi * rref * 1.15 / res))
        a = np.linspace(0, 2 * math.pi, ns + 1) + a0
        A, I = np.meshgrid(a, np.arange(len(p)), indexing="ij")
        R = p[I, 0].copy(); Z = p[I, 1].copy()
        live = R > 1e-4
        if fold is not None:
            R = R + fold(A, Z, R) * live
        if tag == "h" and fine is not None:
            R = R + fine(A, Z) * live
        ey = ecc(Z) if ecc is not None else 1.0
        sp = lambda x: np.sign(x) * np.abs(x) ** (2.0 / ex)      # ex > 2 squares the section off
        X = c[0] + R * sp(np.cos(A)); Y = c[1] + R * sp(np.sin(A)) * ey
        V = np.stack([X, Y, Z], -1).reshape(-1, 3)
        f = _orient(V, [grid_faces(ns + 1, len(p))])
        s = mk._plen(p)
        U = np.stack([(A - a0) * rref, np.broadcast_to(s[None, :], A.shape)], -1).reshape(-1, 2)
        out[tag] = (V, f, U)
    off = rng(seed + 999).uniform(-30, 30, 3); off[2] = 0
    g = np.hstack([out["h"][2], np.zeros((len(out["h"][2]), 1))]) + off
    return Part(mat, out["l"][0], out["l"][1], out["l"][2], out["h"][0], out["h"][1], g, sharp)


def folds(k=8, amp_lo=0.03, amp_hi=0.004, z_lo=0.0, z_hi=1.6, seed=0):
    """Hanging folds: k ridges round the body, deeper toward the hem, each a little irregular."""
    r = rng(seed)
    ph = r.uniform(0, 6.28, 3)
    def f(A, Z, R):
        t = np.clip((Z - z_lo) / (z_hi - z_lo), 0, 1)
        amp = amp_lo + (amp_hi - amp_lo) * t ** 0.7
        w = np.sin(k * A + ph[0] + 0.6 * np.sin(2 * A + ph[1])) + 0.45 * np.sin((k + 3) * A + ph[2] + Z * 1.3)
        return amp * w
    return f


def cloth_fine(seed, amp=0.004):
    def f(A, Z):
        q = np.stack([A * 0.5 / 0.05, Z / 0.12, np.zeros_like(A)], -1).reshape(-1, 3) + seed
        return (mk.fbm(q, seed, 3) * amp).reshape(A.shape)
    return f


def tapered(mat, pts, r0, r1, segs=6, res=0.006, seed=0, round_end=True, round_start=False, ry=None, bulge=None,
            up=(0, 0, 1), fine=0.0, lo_step=None):
    """A tube along a path, radius r0 -> r1, ends rounded to a point (fingers, crystals, sleeves, limbs).
    bulge(t) -> extra radius factor along the length (knuckles)."""
    pts = np.asarray(pts, float)
    hi = resample(pts, res)
    lo = pts if lo_step is None else resample(pts, lo_step)
    def scale(path):
        s = mk._plen(path); t = s / s[-1]
        sc = (r0 + (r1 - r0) * t) / r0
        if bulge is not None:
            sc = sc * bulge(t)
        if round_end:
            sc = sc * np.sqrt(np.clip(1 - mk.smooth(t, 0.82, 1.0) ** 2, 0.0004, 1))
        if round_start:
            sc = sc * np.sqrt(np.clip(1 - mk.smooth(1 - t, 0.82, 1.0) ** 2, 0.0004, 1))
        return sc
    disp = None
    if fine:
        def disp(s, t, P, N, L, T):
            return mk.fbm(np.stack([s / 0.05, t / 0.03, np.zeros_like(s)], 1) + seed, seed, 3) * fine
    prof_l = circle_profile(r0, segs, ry and ry * r0)
    prof_h = circle_profile(r0, max(10, int(2 * math.pi * r0 / res)), ry and ry * r0)
    return sweep(mat, lo, prof_l, hi, prof_h, up=up, caps=True, disp=disp, scale_lo=scale(lo), scale_hi=scale(hi),
                 seed=seed, sharp=55.0)


def crystal(mat, base, direction, length, r, seed=0, sides=4):
    """A frost crystal: a thin pointed prism."""
    d = np.array(direction, float); d /= np.linalg.norm(d)
    return tapered(mat, [np.array(base), np.array(base) + d * length], r, r * 0.35, segs=sides, res=0.004, seed=seed,
                   round_end=True)


def closed_ring(mat, centre, radius, tube, normal=(0, -1, 0), up=(0, 0, 1), gap_deg=28.0, bar=True, segs=5, n=40, seed=0,
                bar_mat=None):
    """The Vigil's closed ring: a ring with one gap (at the bottom) and a short bar laid across the gap outside it."""
    c = np.array(centre, float); nn = np.array(normal, float); nn /= np.linalg.norm(nn)
    u = np.array(up, float); u = u - nn * np.dot(u, nn); u /= np.linalg.norm(u)
    s = np.cross(u, nn)
    g = math.radians(gap_deg) / 2
    a = np.linspace(-math.pi / 2 + g, 3 * math.pi / 2 - g, n)
    pts = c + radius * (np.cos(a)[:, None] * s + np.sin(a)[:, None] * u)
    parts = [tube_path(mat, pts, tube, segs=segs, res=max(0.003, tube / 3), seed=seed, up=tuple(nn), lo_step=2 * math.pi * radius / n * 1.5)]
    if bar:
        half = radius * math.sin(g) + tube * 2.2
        bc = c - u * (radius + tube * 0.6) + nn * tube * 0.4
        parts.append(tube_path(bar_mat or mat, np.array([bc - s * half, bc + s * half]), tube * 1.05, segs=segs, res=max(0.003, tube / 3),
                               seed=seed + 1, up=tuple(nn)))
    return parts


def disc(mat, centre, normal, r, seed=0, segs=8):
    """A flat round plate (the dark inside of a cuff or hood)."""
    p = lathe(mat, [(0.0, 0.0), (r, 0.0)], segs=segs, res=0.006, seed=seed, rough=0.0005)
    n = np.array(normal, float); n /= np.linalg.norm(n)
    xd = np.cross(n, (0, 0, 1)) if abs(n[2]) < 0.9 else np.array((1.0, 0, 0))
    return facing(p.place(centre, xd, n), n)


def blob(mat, centre, radii, seed, ex=2.6, nu=16, nv=10, res=0.012, amp=0.0, fine=0.0, rot=None):
    """A smooth rounded block (superellipsoid): palms, plinth blocks, shell plates. Smart UVs on the low poly."""
    out = {}
    for tag in ("l", "h"):
        if tag == "l":
            nu_, nv_ = nu, nv
        else:
            nu_ = max(24, int(2 * math.pi * max(radii) / res)); nv_ = max(12, int(math.pi * max(radii) / res))
        u = np.linspace(0, 2 * math.pi, nu_ + 1); v = np.linspace(-math.pi / 2, math.pi / 2, nv_ + 1)
        U, Vv = np.meshgrid(u, v, indexing="ij")
        e = 2.0 / ex
        sp = lambda x: np.sign(x) * np.abs(x) ** e
        X = radii[0] * sp(np.cos(Vv)) * sp(np.cos(U)); Y = radii[1] * sp(np.cos(Vv)) * sp(np.sin(U)); Z = radii[2] * sp(np.sin(Vv))
        P = np.stack([X, Y, Z], -1).reshape(-1, 3)
        if amp or (fine and tag == "h"):
            N = P / np.maximum(np.linalg.norm(P, axis=1, keepdims=True), 1e-9)
            d = mk.fbm(P / 0.3 + seed, seed, 3) * amp
            if tag == "h" and fine:
                d = d + mk.fbm(P / 0.04 + seed, seed + 1, 3) * fine
            P = P + N * d[:, None]
        if rot is not None:
            P = P @ np.asarray(rot).T
        P = P + np.array(centre)
        f = _orient(P, [grid_faces(nu_ + 1, nv_ + 1)])
        out[tag] = (P, f)
    off = rng(seed + 999).uniform(-30, 30, 3)
    # per-corner low verts so smart UV can cut seams (shared verts get one UV each and smear across the seams);
    # build_low welds them again by position
    lv, lf = out["l"]
    sv = lv[lf[0].ravel()]
    sf = [np.arange(len(sv)).reshape(-1, lf[0].shape[1])]
    return Part(mat, sv, sf, None, out["h"][0], out["h"][1], out["h"][0] + off, 180.0)


def sheet(mat, P, ns, nt, keep=None, sub=4, thick=0.006, seed=0, wave=None):
    """A two-sided cloth sheet from P(s, t) -> (x, y, z) on a grid of ns x nt cells; keep(i, j) drops cells (holes,
    ragged edges). The high poly is the same cells subdivided (sub x sub), so its outline matches the low poly's
    exactly and the bake never misses at a cut edge. UVs and gco are (s, t) in metres."""
    keep = keep or (lambda i, j: True)
    out = {}
    for tag, k in (("l", 1), ("h", sub)):
        S = np.linspace(0, 1, ns * k + 1); T = np.linspace(0, 1, nt * k + 1)
        SS, TT = np.meshgrid(S, T, indexing="ij")
        G = np.array(P(SS, TT))                       # (3, n, m)
        G = np.moveaxis(G, 0, -1)
        # normals by finite differences
        ds = np.gradient(G, axis=0); dt = np.gradient(G, axis=1)
        N = np.cross(ds, dt); N /= np.maximum(np.linalg.norm(N, axis=-1, keepdims=True), 1e-9)
        if tag == "h" and wave is not None:
            G = G + N * wave(SS, TT)[..., None]
        n, m = SS.shape
        idx = np.arange(n * m).reshape(n, m)
        quads = []
        for i in range(ns * k):
            for j in range(nt * k):
                if keep(i // k, j // k):
                    quads.append((idx[i, j], idx[i + 1, j], idx[i + 1, j + 1], idx[i, j + 1]))
        q = np.array(quads)
        F = G.reshape(-1, 3); Nf = N.reshape(-1, 3)
        front = F + Nf * thick / 2; back = F - Nf * thick / 2
        V = np.vstack([front, back])
        faces = [q, q[:, ::-1] + len(F)]
        # metric (s, t): lengths along the sheet
        ls = np.linalg.norm(np.diff(G, axis=0), axis=-1).mean(axis=1).sum(); lt = np.linalg.norm(np.diff(G, axis=1), axis=-1).mean(axis=0).sum()
        uv = np.stack([SS.ravel() * ls, TT.ravel() * lt], 1)
        uvb = uv + np.array([ls + 0.05, 0.0])
        out[tag] = (V, faces, np.vstack([uv, uvb]))
    g = np.hstack([out["h"][2], np.zeros((len(out["h"][2]), 1))]) + rng(seed).uniform(-20, 20, 3) * np.array([1, 1, 0])
    return Part(mat, out["l"][0], out["l"][1], out["l"][2], out["h"][0], out["h"][1], g, 70.0)


def rime(mat, pts, seed, r=(0.01, 0.03), squash=0.3):
    """Patches of hoarfrost on a surface (baked only): flat little lumps at the given points."""
    rr = rng(seed)
    out = []
    for k, p in enumerate(pts):
        rad = rr.uniform(*r)
        out.append(mk.lump(mat, rad, seed * 7 + k, squash=(1, rr.uniform(0.6, 1.0), squash), sub_hi=3).rot(rr.uniform(0, 360)).move(*p).high_only())
    return out


def ring_at(parts, origin, axis_x, axis_z):
    """Place parts built about the origin (z up) into a frame (x along axis_x, z along axis_z)."""
    for p in parts:
        p.place(origin, axis_x, axis_z)
    return parts


def facing(part, direction):
    """Flip an open surface's faces (both meshes) so its mean normal points along `direction` (Unity culls back faces)."""
    d = np.array(direction, float)
    for va, fa in (("lv", "lf"), ("hv", "hf")):
        v = getattr(part, va); fb = getattr(part, fa)
        if v is None:
            continue
        tot = np.zeros(3)
        for f in fb:
            for k in range(1, f.shape[1] - 1):
                tot += np.cross(v[f[:, k]] - v[f[:, 0]], v[f[:, k + 1]] - v[f[:, 0]]).sum(axis=0)
        if np.dot(tot, d) < 0:
            setattr(part, fa, [f[:, ::-1] for f in fb])
    return part
