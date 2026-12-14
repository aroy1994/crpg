"""Sun shrines and guild signs. Takes on everything in ../chapel-interior/common.py (stone, plaster, slate, oak helpers)."""
import os, sys

_C = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "chapel-interior")
exec(compile(open(os.path.join(_C, "common.py")).read(), os.path.join(_C, "common.py"), "exec"))
ROOT = os.path.dirname(os.path.abspath(__file__))
PIECES.clear()
_chapel_materials = materials
OAKW, BLACK, GREY = "oakw", "blackoak", "emblem_grey"


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.03, ray=0.08, size=1024); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    _chapel_materials()
    surf.mat_masonry("stone", "#8A8578", "#5c574c", var=0.25, moss=0.45)
    surf.mat_plaster("limewash", "#E6E2D6", daub="#a1977f")
    surf.mat_plaster(GREY, "#7D7F7D", daub="#54565a")
    mk.mat_wood(OAKW, "#7A5634")
    mk.mat_wood(BLACK, "#2b2622", dark=0.6, light=1.5)
    mk.mat_iron(IRON, "#2E2B28", rust=0.06, metal=0.8, rough=0.6)


FLAG = lambda seed: coursed(seed, ch=(0.3, 0.45), lw=(0.35, 0.7), joint=0.008, depth=0.01, bulge=0.004, rough=0.006, warp=0.01)


def tier(x0, x1, y0, y1, z0, z1, seed, ch, lw=(0.3, 0.6), mat="stone"):
    """One course of squared stone blocks with a flagged top. ch must divide 20 so the bed joints fall on z0 and z1."""
    side = coursed(seed, ch=(ch, ch), lw=lw, joint=0.008, depth=0.014, bulge=0.007, rough=0.007, warp=0.003)
    return box(mat, (x0, y0, z0), (x1, y1, z1), side, faces="-x+x-y+y", res=0.008) + box(mat, (x0, y0, z0), (x1, y1, z1), FLAG(seed + 1), faces="+z", res=0.008)


def slab(x0, x1, y0, y1, z0, z1, seed, faces="-x+x-y+y+z-z", mat="stone"):
    return box(mat, (x0, y0, z0), (x1, y1, z1), BLOCK(seed), faces=faces, res=0.008)


def bar(p0, p1, w, h, up, seed, mat=None):
    return beam_between(mat or IRON, p0, p1, w, h, up=up, seed=seed, chamfer=0.003, stations=2, wander=0, facet=0.0006, chip=0.0006, res=0.004)


def timber(p0, p1, w, h, seed, up=(0, 0, 1), mat=None, bow=0.0, stations=3):
    return beam_between(mat or OAKW, p0, p1, w, h, up=up, seed=seed, chamfer=0.012, stations=stations, wander=0.003, bow=bow)


def strap(c, a, b, ha, hb, width, seed, t=0.008):
    """An iron strap round a square timber: a and b are the two directions across it, ha and hb its half sizes."""
    c, a, b = np.array(c, float), np.array(a, float), np.array(b, float)
    out = []
    for k, s in enumerate((-1, 1)):
        out.append(bar(c + b * s * (hb + t / 2) - a * (ha + t), c + b * s * (hb + t / 2) + a * (ha + t), width, t, tuple(b * s), seed + k))
        out.append(bar(c + a * s * (ha + t / 2) - b * hb, c + a * s * (ha + t / 2) + b * hb, width, t, tuple(a * s), seed + 2 + k))
    return out


def sun(rd, x, y, z, seed):
    """The Sun emblem on a wall face at height z, facing -Y: a solid domed disc of radius rd and exactly seven kite rays.
    Ray 1 points straight up. No ring, band or halo. Overall diameter 3.5 rd."""
    hr = min(0.03, 0.24 * rd)
    disc = lathe("gold", [(rd, 0.0), (rd, hr * 0.55), (rd * 0.88, hr * 0.85), (rd * 0.5, hr * 1.08), (0.0, hr * 1.15)], segs=18, res=0.004, seed=seed, rough=0.0006)
    disc.rot(90, "X").move(x, y, z)
    parts = [disc]
    flat = BLOCK(seed)
    for k in range(7):
        a = math.pi / 2 + 2 * math.pi * k / 7
        u = np.array([math.cos(a), 0.0, math.sin(a)]); w = np.array([-math.sin(a), 0.0, math.cos(a)])
        o = np.array([x, y - 0.0005, z]); out = np.array([0.0, -1.0, 0.0])
        bc = o + u * 0.8 * rd + out * hr * 0.97; tip = o + u * 1.75 * rd + out * 0.002
        for s in (1, -1):
            tri = [o + u * 0.8 * rd + w * s * 0.34 * rd, tip, bc]
            n = np.cross(tri[1] - tri[0], tri[2] - tri[0])
            if n[1] > 0:
                tri = tri[::-1]
            parts.append(poly_panel("gold", [tuple(p) for p in tri], (1, 0, 0), flat, res=0.004, uv0=(k + 0.5 * s, 3)))
    return parts


def gable_roof(hw, y0, y1, zr, p, seed, barge=OAKW):
    """Two slate slopes with the ridge along Y at height zr, falling p per metre to eaves hw out; barge boards and a ridge cap."""
    parts = []
    for k, s in enumerate((1, -1)):
        plan = [(0, y0), (s * hw, y0), (s * hw, y1), (0, y1)]
        parts += roof_face(plan, lambda x, y: zr - p * abs(x), (s, 0), seed + 10 * k, under=True, pitch=p)
        for j, y in enumerate((y0 + 0.02, y1 - 0.02)):
            parts.append(timber((0, y, zr - 0.045), (s * hw, y, zr - p * hw - 0.045), 0.04, 0.11, seed + 3 + 2 * k + j, mat=barge, stations=2))
    parts.append(timber((0, y0 - 0.01, zr + 0.005), (0, y1 + 0.01, zr + 0.005), 0.13, 0.07, seed + 9, mat=barge, stations=3))
    return parts


def chain(x, y, z1, z0, seed, ll=0.075, b=0.017, r=0.0055):
    """A short plain chain hanging from z1 down to z0: oval links, each turned a quarter turn from the last."""
    n = max(2, int(round((z1 - z0) / (ll - 3 * r))))
    step = (z1 - z0) / n
    a = (step + 3 * r) / 2
    out = []
    for i in range(n):
        zc = z1 - step * (i + 0.5)
        pts = []
        for t in np.linspace(0, 2 * math.pi, 11):
            e = b * math.cos(t); f = a * math.sin(t)
            pts.append((x + e, y, zc + f) if i % 2 == 0 else (x, y + e, zc + f))
        out.append(mk.tube_path(IRON, pts, r, segs=4, res=0.004, seed=seed + i, rough=0.0003, up=(0, 1, 0) if i % 2 == 0 else (1, 0, 0), caps=True))
    return out


def _flat(mat, pts2, cx, cz, s, y, face, seed, lift=0.0):
    """A flat relief shape from 2D points, on the board face at y, looking toward -Y (face=-1) or +Y (face=1)."""
    yy = y + face * lift
    pts = [(cx - face * px * s, yy, cz + pz * s) for px, pz in pts2]
    a = np.array(pts)
    n = np.zeros(3)
    for i in range(len(a)):
        n += np.cross(a[i], a[(i + 1) % len(a)])
    if n[1] * face < 0:
        pts = pts[::-1]
    return poly_panel(GREY, pts, (-face, 0, 0), BLOCK(seed), res=0.004, uv0=(seed * 0.37, 5))


def emblem_picks(cx, cz, s, y, face, seed):
    """The default guild emblem: a three-peaked mountain over two crossed mining picks, as flat grey relief. No lettering."""
    out = []
    m0 = 0.06
    out.append(_flat(GREY, [(-0.13, m0), (0.13, m0), (0.0, m0 + 0.21)], cx, cz, s, y, face, seed))
    for sx in (-1, 1):
        side = [(-0.28, m0), (-0.13, m0), (-0.097, m0 + 0.056), (-0.175, m0 + 0.125)]
        out.append(_flat(GREY, [(sx * px, pz) for px, pz in side], cx, cz, s, y, face, seed + 1 + (sx > 0)))
    for k, sx in enumerate((-1, 1)):
        p0 = np.array([-0.14 * sx, -0.26]); p1 = np.array([0.11 * sx, -0.045])
        d = (p1 - p0) / np.linalg.norm(p1 - p0); nrm = np.array([-d[1], d[0]])
        hw = 0.012
        out.append(_flat(GREY, [tuple(p0 - nrm * hw), tuple(p0 + nrm * hw), tuple(p1 + nrm * hw), tuple(p1 - nrm * hw)], cx, cz, s, y, face, seed + 4 + k, lift=0.0015 * k))
        ts = [-0.1, -0.05, 0.0, 0.05, 0.1]
        cl = [p1 + nrm * t - d * (4.0 * t * t) for t in ts]
        wd = [0.006, 0.013, 0.018, 0.013, 0.006]
        for i in range(4):
            q = [cl[i] - d * wd[i], cl[i + 1] - d * wd[i + 1], cl[i + 1] + d * wd[i + 1], cl[i] + d * wd[i]]
            out.append(_flat(GREY, [tuple(v) for v in q], cx, cz, s, y, face, seed + 8 + 4 * k + i, lift=0.003 + 0.0015 * k))
    return out


def sign_board(cx, cz, w, h, seed, emblem=True, t=0.02):
    """A black-stained oak board in a frame, lying in the XZ plane, with the emblem in relief on both faces."""
    x0, x1, z0, z1 = cx - w / 2, cx + w / 2, cz - h / 2, cz + h / 2
    parts = box(BLACK, (x0 + 0.02, -t, z0 + 0.02), (x1 - 0.02, t, z1 - 0.02), planks(seed, bw=0.15, vertical=True, groove=0.004), faces="-y+y", res=0.006)
    fw, ft = 0.06, 0.056
    for k, z in enumerate((z0 + fw / 2, z1 - fw / 2)):
        parts.append(timber((x0, 0, z), (x1, 0, z), ft, fw, seed + 1 + k, mat=BLACK, stations=2))
    for k, x in enumerate((x0 + fw / 2, x1 - fw / 2)):
        parts.append(timber((x, 0, z0 + fw), (x, 0, z1 - fw), ft, fw, seed + 3 + k, up=(1, 0, 0), mat=BLACK, stations=2))
    if emblem:
        s = min((w - 2 * fw) / 0.62, (h - 2 * fw) / 0.58)
        for face in (-1, 1):
            parts += emblem_picks(cx, cz, s, face * (t + 0.005), face, seed + 20 + 30 * (face > 0))
    return parts
