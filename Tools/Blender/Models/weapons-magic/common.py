"""Magic weapons: the mundane weapons of ../weapons-by-tier plus an inlay-and-gem pack.
This module takes on everything in that kit's common.py, then loads its piece modules to reuse their builders."""
import os, sys

_W = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "weapons-by-tier")
exec(compile(open(os.path.join(_W, "common.py")).read(), os.path.join(_W, "common.py"), "exec"))
sys.path.insert(1, _W)
import pieces_blades as B, pieces_hafted as Hh, pieces_ranged as R      # noqa: E402  (they register the mundane pieces)
PIECES.clear()                                                           # this kit builds only the magic ones
mk.GLOW_TINT = "color"       # the emission map keeps each inlay's colour
mk.GLOW_STRENGTH = 1.0       # the NOTES cap emissive strength at 1.0
GLOW = {"gold": "#C9A227", "ember": "#E8742A", "green": "#2E8B57", "amber": "#E0A030", "red": "#B8352A"}
_base_materials = materials


def materials():
    _base_materials()
    for k, v in GLOW.items():
        mk.mat_glass("glow_" + k, v)


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.012, ray=0.03, size=1024, ground_ao=False, views=("34", "top", "scale"), has_glow=True); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def _perp(n):
    n = np.array(n, float)
    a = np.array((0.0, 1.0, 0.0)) if abs(n[1]) < 0.9 else np.array((1.0, 0.0, 0.0))
    x = a - n * np.dot(a, n)
    return tuple(x / np.linalg.norm(x))


def gem(colour, r, at, normal, h=None, bezel="gold"):
    """A cut gem in a plain bezel, sitting on a surface at 'at' and facing along 'normal'."""
    h = h or r * 0.7
    g = lathe("glow_" + colour, [(r, 0.0), (r * 0.72, h * 0.55), (r * 0.3, h), (0.0, h)], segs=6, res=0.001, seed=7, rough=0.0, sharp=20.0)
    b = lathe(bezel, [(r * 0.98, -0.002), (r * 1.3, -0.002), (r * 1.24, h * 0.4), (r * 1.02, h * 0.5)], segs=8, res=0.001, seed=8, rough=0.0002)
    x = _perp(normal)
    return [g.place(at, x, normal), b.place(at, x, normal)]


def gems(colour, r, at, axis="z", **kw):
    """The same gem on both faces: 'at' is the centre, mirrored across the axis' plane."""
    i = "xyz".index(axis)
    out = []
    for sg in (-1, 1):
        p = list(at); p[i] = sg * abs(p[i])
        n = [0, 0, 0]; n[i] = sg
        out += gem(colour, r, tuple(p), tuple(n), **kw)
    return out


def inlay(mat, p0, p1, w, normal, both="z", t=0.0016):
    """A flush inlaid line (baked into the texture), on both faces when 'both' names the mirror axis."""
    out = []
    i = "xyz".index(both) if both else None
    for sg in ((-1, 1) if both else (1,)):
        a, b, n = list(p0), list(p1), list(normal)
        if both:
            a[i] = sg * abs(a[i]); b[i] = sg * abs(b[i]); n[i] = sg * abs(n[i])
        out.append(beam_between(mat, tuple(a), tuple(b), w, t, up=tuple(n), seed=3, chamfer=0.0004, stations=2, wander=0, facet=0.0001, chip=0.0001, res=0.0015).high_only())
    return out


def diamond(mat, r, at, normal, along=(0, 1, 0), both="z"):
    """A small flat lozenge plate (baked), its long points along 'along'."""
    out = []
    i = "xyz".index(both) if both else None
    for sg in ((-1, 1) if both else (1,)):
        a, n = list(at), list(normal)
        if both:
            a[i] = sg * abs(a[i]); n[i] = sg * abs(n[i])
        d = lathe(mat, [(r, 0.0), (r * 0.8, 0.0012), (0.0, 0.0016)], segs=4, res=0.001, seed=5, rough=0.0001, sharp=20.0)
        out.append(d.place(tuple(a), along, tuple(n)).high_only())
    return out
