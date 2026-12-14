"""Sun artifacts. Takes on everything in ../sun-shrine-and-guild-sign/common.py (which builds on the chapel kit)."""
import os, sys

_S = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "sun-shrine-and-guild-sign")
exec(compile(open(os.path.join(_S, "common.py")).read(), os.path.join(_S, "common.py"), "exec"))
ROOT = os.path.dirname(os.path.abspath(__file__))
PIECES.clear()
_shrine_materials = materials
DARK = "darkoak"


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.004, ray=0.012, size=512, ground_ao=False); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    _shrine_materials()
    mk.mat_wood(DARK, "#4A3A2C", dark=0.6, light=1.3, new=True)
    mk.mat_rope("cord", "#5A3A24")
    mk.mat_iron("gold", "#B9953F", rust=0.0, metal=0.9, rough=0.45, pitting=0.0)
    mk.mat_iron("sungold", "#E2C56C", rust=0.0, metal=0.9, rough=0.3, pitting=0.0)


def sun_small(rd, z, seed, y=0.0, back=False):
    """The seven-ray Sun at a small size, centred on (0, y, z), facing -Y; with 'back', a second one facing +Y."""
    hr = min(0.03, 0.24 * rd)
    res = max(0.0006, rd / 14)
    flat = BLOCK(seed)
    def one():
        disc = lathe("sungold", [(rd, 0.0), (rd, hr * 0.55), (rd * 0.88, hr * 0.85), (rd * 0.5, hr * 1.08), (0.0, hr * 1.15)], segs=14, res=res, seed=seed, rough=rd * 0.004)
        disc.rot(90, "X")
        out = [disc]
        for k in range(7):
            a = math.pi / 2 + 2 * math.pi * k / 7
            u = np.array([math.cos(a), 0.0, math.sin(a)]); w = np.array([-math.sin(a), 0.0, math.cos(a)])
            o = np.array([0.0, -rd * 0.002, 0.0]); outw = np.array([0.0, -1.0, 0.0])
            bc = o + u * 0.8 * rd + outw * hr * 0.97; tip = o + u * 1.75 * rd + outw * rd * 0.01
            v = np.array([o + u * 0.8 * rd + w * 0.34 * rd, o + u * 0.8 * rd - w * 0.34 * rd, tip, bc])
            f = np.array([[0, 2, 3], [3, 2, 1], [0, 3, 1]])
            if np.cross(v[2] - v[0], v[3] - v[0])[1] > 0:
                f = f[:, ::-1]
            out.append(Part("sungold", v, [f], np.stack([v[:, 0], v[:, 2]], 1) + k * 0.3, v.copy(), [f.copy()], v.copy() + k, 20.0))
        return out
    parts = one()
    if back:
        for p in parts:
            p.move(0, -hr * 0.35, 0)
        parts += [p.move(0, -hr * 0.35, 0).rot(180, "Z") for p in one()]
    for p in parts:
        p.move(0, y, z)
    return parts


def wrap(parts, rz):
    """Bends flat parts built on the plane y = 0 (facing -Y) round a turned shape whose radius at height z is rz(z)."""
    for p in parts:
        for attr in ("lv", "hv"):
            v = getattr(p, attr)
            if v is None:
                continue
            r = rz(v[:, 2]) - v[:, 1]
            th = v[:, 0] / rz(v[:, 2])
            setattr(p, attr, np.stack([r * np.sin(th), -r * np.cos(th), v[:, 2]], 1))
    return parts


def chain_between(p0, p1, seed, ll=0.036, b=0.0062, r=0.0021, mat="gold"):
    """Plain oval links in a straight run from p0 to p1, each a quarter turn from the last."""
    p0, p1 = np.array(p0, float), np.array(p1, float)
    L = np.linalg.norm(p1 - p0); d = (p1 - p0) / L
    s1 = np.cross(d, (0, 0, 1)); s1 = s1 / np.linalg.norm(s1) if np.linalg.norm(s1) > 1e-6 else np.array([1.0, 0, 0])
    s2 = np.cross(d, s1)
    n = max(2, int(round(L / (ll - 3 * r))))
    step = L / n; a = (step + 3 * r) / 2
    out = []
    for i in range(n):
        c = p0 + d * step * (i + 0.5); s = s1 if i % 2 == 0 else s2; o = s2 if i % 2 == 0 else s1
        pts = [tuple(c + s * b * math.cos(t) + d * a * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 9)]
        out.append(mk.tube_path(mat, pts, r, segs=3, res=0.002, seed=seed + i, rough=0.0001, up=tuple(o), caps=True))
    return out


def gbar(p0, p1, w, h, up, seed):
    return beam_between("gold", p0, p1, w, h, up=up, seed=seed, chamfer=0.0012, stations=2, wander=0, facet=0.0004, chip=0.0003, res=0.002)


def block(mat, sx, sy, sz, x, y, z, seed, chamfer=0.002):
    return box_part(mat, sx, sy, sz, chamfer=chamfer, seed=seed, res=0.003, facet=0.0006, chip=0.0006).move(x, y, z)
