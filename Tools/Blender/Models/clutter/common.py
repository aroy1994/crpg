"""Clutter: small world dressing. Takes on everything in ../jewels-and-jewelry/common.py (and the kits under it), then
adds painted materials and helpers for turned vessels, handles and soft lumps. Nothing here is lit or emissive."""
import os, sys

_S = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "jewels-and-jewelry")
exec(compile(open(os.path.join(_S, "common.py")).read(), os.path.join(_S, "common.py"), "exec"))
ROOT = os.path.dirname(os.path.abspath(__file__))
PIECES.clear()
_jewel_materials = materials


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.006, ray=0.02, size=512, ground_ao=True, views=("34", "front")); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def mat_paint(name, base, second=None, rough=0.85, metal=0.0, scale=40.0, bump=0.3, mottle=0.25, bump_dist=0.002):
    """A plain painted surface: mottled base colour, lighter or darker by aux.x, blended toward 'second' by aux.y,
    a little grime low down."""
    m, nt = mk._new_mat(name)
    g = nt.attr(); a = nt.sep(nt.attr("aux")); hr = nt.sep(nt.attr("hrel"))
    c = mk.hexc(base); s = mk.hexc(second or base)
    k = lambda col, f: tuple(min(1.0, col[i] * f) for i in range(3)) + (1,)
    col = nt.ramp(a[0], [(0.0, k(c, 0.45)), (0.5, c), (1.0, k(c, 1.6))])
    n1 = nt.noise(g, scale * 0.25, 4, 0.6); n2 = nt.noise(g, scale, 4, 0.6)
    col = nt.mix(nt.ramp(n1, [(0.3, mottle), (0.6, 0.0)]), col, k(c, 0.62))
    col = nt.mix(nt.ramp(n1, [(0.6, 0.0), (0.9, mottle * 0.8)]), col, k(c, 1.3))
    col = nt.mix(a[1], col, nt.ramp(n2, [(0.3, k(s, 0.75)), (0.8, k(s, 1.2))]))
    col = nt.mix(nt.math("MULTIPLY", nt.ramp(hr[0], [(0.0, 0.3), (0.25, 0.0)]), n1), col, (0.45, 0.42, 0.38, 1), "MULTIPLY")
    return mk._finish(name, m, nt, col, rough, metal, nt.math("MULTIPLY", n2, bump), bump_dist=bump_dist)


OAK, DARKW, PEWTER, IRON, DIRON, CLAY, COPPER, BRASS = "coak", "cdark", "pewter", "ciron", "cdiron", "clay", "copper", "cbrass"


def materials():
    _jewel_materials()
    mk.mat_wood(OAK, "#7A5634")
    mk.mat_wood(DARKW, "#4A3A2C")
    mk.mat_iron(PEWTER, "#7D7F7D", rust=0.0, metal=0.9, rough=0.5, pitting=0.35)
    mk.mat_iron(IRON, "#2E2B28", rust=0.3, metal=0.85, rough=0.62, pitting=0.6)
    mk.mat_iron(DIRON, "#4A4640", rust=0.15, metal=0.85, rough=0.55, pitting=0.4)
    mk.mat_iron(COPPER, "#B87333", rust=0.0, metal=0.95, rough=0.42, pitting=0.25)
    mk.mat_iron(BRASS, "#8C6A3A", rust=0.0, metal=0.95, rough=0.45, pitting=0.2)
    mat_paint(CLAY, "#A8583A", "#6E3A28", rough=0.8, scale=60.0)
    mat_paint("leather", "#5A3A24", "#2E1E14", rough=0.7, scale=90.0)
    mat_paint("burlap", "#C2A878", "#8A744E", rough=0.95, scale=300.0, bump=0.6)
    mat_paint("parchment", "#E8DCC0", "#B9A47A", rough=0.9, scale=50.0, bump=0.15)
    mat_paint("wax", "#9B2A22", "#5E1814", rough=0.45, scale=60.0, bump=0.1)
    mat_paint("tallow", "#E3D7B4", "#B5A57C", rough=0.5, scale=60.0, bump=0.1)
    mat_paint("bread", "#B0763A", "#E6D2A0", rough=0.9, scale=70.0, bump=0.5)
    mat_paint("cheese", "#DDB85A", "#F0DC9A", rough=0.75, scale=60.0, bump=0.25)
    mat_paint("apple", "#A83A2A", "#C9B24A", rough=0.4, scale=60.0, bump=0.05)
    mat_paint("meat", "#7A3E22", "#3E1E10", rough=0.5, scale=60.0, bump=0.4)
    mat_paint("fowl", "#B06A2A", "#6E3A14", rough=0.45, scale=60.0, bump=0.3)
    mat_paint("fish", "#9A9A8E", "#D8D4C4", rough=0.4, scale=120.0, bump=0.3)
    mat_paint("leaf", "#6E8A4A", "#C8D49A", rough=0.75, scale=60.0, bump=0.4)
    mat_paint("carrot", "#C8702A", "#8A4A1A", rough=0.75, scale=120.0, bump=0.4)
    mat_paint("stem", "#5E7A3A", "#3A4A22", rough=0.8, scale=80.0)
    mat_paint("bonew", "#D9CDB0", "#9C8D6C", rough=0.7, scale=60.0)
    mat_paint("leather_red", "#6E2A22", "#3A1612", rough=0.7, scale=90.0)
    mat_paint("leather_tan", "#8A6A42", "#4E3A22", rough=0.75, scale=90.0)
    mat_paint("slate", "#3E444C", "#6A7078", rough=0.8, scale=50.0)
    mat_paint("hornpane", "#B8A47A", "#7A6844", rough=0.35, scale=30.0, bump=0.05)
    mat_paint("feather", "#CFC8B8", "#8E8676", rough=0.8, scale=200.0, bump=0.3)
    mat_paint("ink", "#1C1A1C", "#2E2B28", rough=0.3, scale=60.0, bump=0.05)
    mat_paint("rag", "#B8A888", "#5E5038", rough=0.95, scale=200.0, bump=0.6)
    mat_paint("wicker", "#8A6A42", "#4E3A22", rough=0.85, scale=120.0, bump=0.4)
    mat_paint("straw", "#B89A52", "#7A6230", rough=0.95, scale=160.0, bump=1.0, bump_dist=0.006)
    mat_paint("blanket", "#6A6A48", "#3E3E2A", rough=0.95, scale=200.0, bump=0.5)
    mat_paint("cork", "#A8875A", "#6E5434", rough=0.9, scale=200.0, bump=0.5)
    surf.mat_masonry("brick", "#74503F", "#3A2E28", var=0.3)
    mat_paint("stone", "#7E7A72", "#56524C", rough=0.85, scale=60.0, bump=0.5)
    mat_paint("water", "#2C3836", "#1A2422", rough=0.12, scale=20.0, bump=0.03)
    mat_paint("coal", "#1C1B1C", "#3A3838", rough=0.55, scale=150.0, bump=0.8, bump_dist=0.004)
    mat_paint("herbdry", "#66743E", "#B89A3A", rough=0.9, scale=220.0, bump=0.8, bump_dist=0.004)
    mat_paint("powder", "#D98E1F", "#D8C8A0", rough=0.95, scale=300.0, bump=0.5)
    mat_paint("mushroom", "#8A6238", "#C8A878", rough=0.85, scale=120.0, bump=0.4)
    mat_paint("seed", "#B8862A", "#7A5418", rough=0.6, scale=400.0, bump=1.0, bump_dist=0.004)
    mat_paint("jarherb", "#9CAEA4", "#5E7038", rough=0.25, scale=200.0, bump=0.1)
    mat_paint("glass", "#9CAEA4", "#9CAEA4", rough=0.3, scale=40.0, bump=0.04, mottle=0.12)
    mat_paint("glass_green", "#2E4A2A", "#16240F", rough=0.18, scale=40.0, bump=0.04)
    mat_paint("stoneware", "#9A9486", "#5E584C", rough=0.7, scale=70.0, bump=0.3)
    mat_paint("glaze", "#5A3220", "#C8B078", rough=0.35, scale=50.0, bump=0.15)
    mat_paint("cloth", "#B8AE98", "#7A705C", rough=0.95, scale=250.0, bump=0.5)
    for _n, _h in (("red", "#9B1B30"), ("amber", "#D98E1F"), ("green", "#3E7A4A"), ("yellow", "#D9B02A"), ("dark", "#3A2416")):
        mat_paint("potion_" + _n, "#9CAEA4", _h, rough=0.3, scale=40.0, bump=0.04, mottle=0.12)
    mk.mat_iron("coin_silver", "#C0BCB2", rust=0.0, metal=1.0, rough=0.42, pitting=0.15)
    mk.mat_iron("coin_copper", "#B87333", rust=0.0, metal=1.0, rough=0.45, pitting=0.2)


# ----------------------------------------------------------------------------------------------------------------------

def solid(mat, prof, segs=12, seed=0, rough=None, sharp=60.0, sy=1.0, disp=None):
    """A solid turned shape from a full profile [(r, z)]."""
    rmax = max(r for r, z in prof)
    p = lathe(mat, prof, segs=segs, res=rmax / 36.0, seed=seed, rough=rmax * 0.01 if rough is None else rough, sharp=sharp, disp=disp)
    if sy != 1.0:
        p.xf(np.diag([1.0, sy, 1.0, 1.0]))
    return p


def arc(p0, p1, bulge, n=16):
    """Points on a bowed path from p0 to p1; 'bulge' is the vector the middle is pushed out by."""
    p0, p1, b = np.array(p0, float), np.array(p1, float), np.array(bulge, float)
    t = np.linspace(0, 1, n)[:, None]
    return p0 + (p1 - p0) * t + b * np.sin(t * math.pi) ** 0.8


def strap(mat, pts, w, t, n_lo=None, n_hi=None, up=(0, 0, 1), sc=None, seed=0, caps=True, chamfer=None, disp=None):
    """A flat bar along a path: w wide (across 'up' x tangent), t thick (along 'up'). 'sc(u)' scales (w, t) along it."""
    pts = np.asarray(pts, float)
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))])
    def rs(n):
        s = np.linspace(0, L[-1], n)
        return np.stack([np.interp(s, L, pts[:, i]) for i in range(3)], 1), s / L[-1]
    pl, ul = rs(n_lo or len(pts)); ph, uh = rs(n_hi or max(12, int(L[-1] / (min(w, t) * 0.8))))
    prof = mk.rect_profile(w, t, chamfer or min(w, t) * 0.25)
    kw = {}
    if sc is not None:
        kw = dict(scale_lo=sc(ul), scale_hi=sc(uh))
    if disp is not None:
        kw["disp"] = disp
    return sweep(mat, pl, prof, ph, mk.round_profile(prof, min(w, t) / 10.0), up=up, caps=caps, seed=seed, **kw)


def vessel(mat, outer, wall=0.006, floor=0.008, segs=14, seed=0, rough=None, sharp=60.0, res=None, disp=None):
    """A hollow turned vessel. 'outer' is the outside profile [(r, z)] from the edge of the base up to the rim; the
    inside runs 'wall' in from it (measured square to the surface, so shallow dishes keep their thickness) down to a
    floor 'floor' above the base."""
    o = np.array(outer, float); z0 = o[0, 1]; rmax = o[:, 0].max(); zf = z0 + floor
    t = np.gradient(o, axis=0); t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9)
    inn = o + np.stack([-t[:, 1], t[:, 0]], 1) * wall
    inn[:, 0] = np.maximum(inn[:, 0], 0.003)
    keep = [tuple(p) for p in inn if p[1] > zf + 1e-4]
    k = int(np.argmax(inn[:, 1] > zf + 1e-4))
    if k > 0:
        a, b = inn[k - 1], inn[k]; f = (zf - a[1]) / max(b[1] - a[1], 1e-9)
        rf = a[0] + (b[0] - a[0]) * np.clip(f, 0, 1)
    else:
        rf = inn[0, 0]
    rim = o[-1]
    prof = [(0.0, z0)] + [tuple(p) for p in o] + [(rim[0] - wall * 0.5, rim[1] + wall * 0.3)] + keep[::-1] + [(max(rf, 0.003), zf), (0.0, zf)]
    return lathe(mat, prof, segs=segs, res=res or rmax / 36.0, seed=seed, rough=rmax * 0.012 if rough is None else rough, sharp=sharp, disp=disp)


def blob(mat, size, seed=0, segs=12, lat=7, lumpy=0.016, tone=None, second=None, sub_lo=None, angular=None):
    """A soft rounded lump, 'size' = (x, y, z) full extents, sitting on z = 0. Low and high meshes are the same
    egg shape; only the high one carries the small lumps. 'tone(P)' and 'second(P)' paint the high mesh."""
    r = 0.5
    q = np.linspace(-math.pi / 2, math.pi / 2, lat + 1)
    prof = [(r * math.cos(a) if 0 < i < lat else 0.0, r * math.sin(a) + r) for i, a in enumerate(q)]
    qh = np.linspace(-math.pi / 2, math.pi / 2, 40)
    prof_hi = [(max(r * math.cos(a), 0.0) if 0 < i < 39 else 0.0, r * math.sin(a) + r) for i, a in enumerate(qh)]
    p = lathe(mat, prof, segs=segs, res=0.02, seed=seed, rough=0.0, sharp=180.0, prof_hi=prof_hi,
              disp=lambda a, l, P: fbm(P / 0.3 + seed * 1.7, seed, 3) * lumpy)
    p.xf(np.diag([size[0], size[1], size[2], 1.0]))
    p.hg = p.hv + seed * 0.37
    a = np.tile([0.5, 0.0, 0.0], (len(p.hv), 1))
    if tone is not None:
        a[:, 0] = np.clip(tone(p.hv), 0, 1)
    if second is not None:
        a[:, 1] = np.clip(second(p.hv), 0, 1)
    p.aux = a
    return p


def bx(mat, sx, sy, sz, ch=None, seed=0):
    """A small clean block centred on X/Y, standing on z = 0 (mk.box_part with wear scaled down to the piece)."""
    m = min(sx, sy, sz)
    return mk.box_part(mat, sx, sy, sz, chamfer=ch if ch is not None else m * 0.12, seed=seed, res=max(m / 5.0, 0.002), facet=m * 0.01, chip=m * 0.02)


def candle(h=0.12, r=0.011, seed=0, mat="tallow"):
    """An unlit candle standing on z = 0: a plain stick with a slightly sunk top and a short dark wick."""
    c = solid(mat, [(0.0, 0.0), (r, 0.0), (r * 1.02, h * 0.5), (r, h - r * 0.2), (r * 0.7, h), (r * 0.3, h - r * 0.3), (0.0, h - r * 0.3)], segs=8, seed=seed, rough=r * 0.02)
    w = wire("ink", [(0, 0, h - r * 0.3), (0.0005, 0, h + 0.004), (0.002, 0, h + 0.009)], 0.001, segs=3, n_lo=3, n_hi=8, seed=seed + 1, up=(0, 1, 0))
    return [c, w]


def lay(parts, L, r):
    """Lays parts built upright (along +Z from 0 to L) down along Y, centred, resting r above z = 0."""
    return [p.rot(90, "X").move(0, L / 2, r) for p in parts]


def shaft(L, r, mat=None, seed=0, swell=0.0):
    """A wooden handle standing on z = 0."""
    return solid(mat or OAK, [(0.0, 0.0), (r * 0.9, 0.0), (r * (1.05 + swell), L * 0.06), (r * 0.92, L * 0.5), (r, L - r), (r * 0.8, L), (0.0, L)], segs=7, seed=seed, rough=r * 0.03)


def hoop(mat, r, z, h, t=0.004, segs=12, seed=0):
    """A plain flat band round a turned shape."""
    return lathe(mat, [(r - t, z), (r + t, z), (r + t, z + h), (r - t, z + h)], segs=segs, res=max(h / 3, 0.004), seed=seed, rough=0.0005, sharp=50.0)


def weave(pitch=0.014, strands=14, amp=0.003):
    """Basket weave relief for a lathed shape: rows of over-and-under bumps, each row offset from the next."""
    def d(a, l, P):
        th = np.arctan2(P[:, 1], P[:, 0]); row = np.floor(P[:, 2] / pitch)
        return amp * np.sin(strands * th + row * math.pi) * np.abs(np.sin(math.pi * P[:, 2] / pitch)) ** 0.6
    return d


def dprof(w, h, n):
    a = np.linspace(0, math.pi, n)
    return np.stack([w / 2 * np.cos(a), h * np.sin(a)], 1)


def outward(p):
    """Turns every face of a convex part to face away from its middle (mk.box_part can leave end faces inside out,
    which bakes them black)."""
    for vat, fat in (("lv", "lf"), ("hv", "hf")):
        v = getattr(p, vat); mid = v.mean(0); fixed = []
        for f in getattr(p, fat):
            f = np.array(f)
            n = np.zeros((len(f), 3))
            for k in range(1, f.shape[1] - 1):
                n += np.cross(v[f[:, k]] - v[f[:, 0]], v[f[:, k + 1]] - v[f[:, 0]])
            d = (v[f].mean(1) - mid) / ((v.max(0) - v.min(0)) / 2 + 1e-9); ad = np.abs(d)
            bad = (n * np.sign(d) * (ad >= 0.6 * ad.max(1, keepdims=True))).sum(1) < 0
            f[bad] = f[bad][:, ::-1]
            fixed.append(f)
        setattr(p, fat, fixed)
    return p


def obox(mat, sx, sy, sz, **kw):
    return outward(mk.box_part(mat, sx, sy, sz, **kw))


def bx(mat, sx, sy, sz, ch=None, seed=0):
    """A small clean block centred on X/Y, standing on z = 0 (mk.box_part with wear scaled down to the piece)."""
    m = min(sx, sy, sz)
    return obox(mat, sx, sy, sz, chamfer=ch if ch is not None else m * 0.12, seed=seed, res=max(m / 5.0, 0.002), facet=m * 0.01, chip=m * 0.02)


def slab(mat, sx, sy, sz, seed=0, ch=None):
    """A thin flat plate centred on X/Y, standing on z = 0, swept along Y (reliable ends for millimetre-thin parts)."""
    return strap(mat, [(0, -sy / 2, sz / 2), (0, 0, sz / 2), (0, sy / 2, sz / 2)], sx, sz, n_lo=2, n_hi=max(8, int(sy / 0.01)), up=(0, 0, 1), seed=seed, chamfer=ch or sz * 0.25)


def staves(n, depth=0.003, width=0.004):
    def d(a, l, P):
        th = np.arctan2(P[:, 1], P[:, 0]); r = np.hypot(P[:, 0], P[:, 1])
        s = np.abs(((th / (2 * math.pi) * n) % 1.0) - 0.5) * 2 * math.pi / n * r
        return -depth * (1 - smooth(s, 0.0, width))
    return d

