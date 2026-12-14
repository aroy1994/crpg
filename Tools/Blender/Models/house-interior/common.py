"""Shared helpers for the house interior kit: materials, timber framing, plaster and stone helpers."""
import sys, os, math
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(ROOT, "..", "_lib"))
import mk, surf
from mk import Part, beam, beam_between, rod, rod_between, lathe, rng
from surf import poly_panel, box, coursed, slates, planks, plaster, wattle, panes

PIECES = {}
T = 0.15        # half the wall thickness: timber faces
PL = 0.12       # plaster faces, set back from the timber
PLINTH = 0.5
FRAME, BOARD, IRON = "oak_frame", "oak_board", "iron"


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.04, ray=0.1); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    mk.mat_wood(FRAME, "#504233")
    mk.mat_wood(BOARD, "#5B4735", dark=0.5, light=1.4)
    mk.mat_wood("peg", "#6b5a45", dark=0.6, light=1.3)
    mk.mat_iron(IRON, "#2A2823", rust=0.2, metal=0.8, rough=0.6)
    mk.mat_iron("lead", "#6a6d6e", rust=0.05, metal=0.55, rough=0.5)
    surf.mat_masonry("stone", "#A2967E", "#7b715e", var=0.42, moss=0.4)
    surf.mat_masonry("soot", "#3d3832", "#1f1c19", var=0.25)
    surf.mat_masonry("slate", "#565a5e", "#1e2022", var=0.5, moss=0.5, rough=0.8, bump=0.002)
    surf.mat_masonry("brick", "#65442E", "#8a8172", var=0.25, rough=0.9)
    surf.mat_masonry("wattle", "#7a6648", "#6b5a45", var=0.3)
    surf.mat_plaster("plaster", "#C5A671")
    surf.mat_pane("pane")


STONE = lambda seed: coursed(seed, ch=(0.1, 0.24), lw=(0.16, 0.5), joint=0.009, depth=0.016, bulge=0.014, rough=0.009, warp=0.05)
FLAGS = lambda seed: coursed(seed, ch=(0.28, 0.5), lw=(0.3, 0.62), joint=0.011, depth=0.012, bulge=0.005, rough=0.007, warp=0.04)
BRICK = lambda seed: coursed(seed, ch=(0.062, 0.068), lw=(0.2, 0.225), joint=0.009, depth=0.008, bulge=0.003, rough=0.002, warp=0.004, rot=math.radians(45))


def tim(p0, p1, w, seed, depth=2 * T, mat=FRAME, chamfer=0.012, **kw):
    """A framing timber in the wall plane, from (x, z) to (x, z); w is its face width, depth its size through the wall."""
    kw.setdefault("stations", 2); kw.setdefault("wander", 0)
    return beam_between(mat, (p0[0], 0, p0[1]), (p1[0], 0, p1[1]), w, depth, up=(0, 1, 0), seed=seed, chamfer=chamfer, **kw)


def peg(p, n, seed=0, r=0.012, mat="peg"):
    """An oak peg end (or, in iron, a nail head), baked into the timber."""
    n = np.array(n, float); n /= np.linalg.norm(n)
    prof = [(0.0, -0.01), (r * 0.9, -0.01), (r, 0.002), (r * 0.7, 0.005), (0.0, 0.006)]
    part = lathe(mat, prof, segs=6, res=0.003, seed=seed, rough=0.0006)
    xd = np.cross(n, (0, 0, 1)) if abs(n[2]) < 0.9 else np.array((1.0, 0, 0))
    return part.place(p, xd, n).high_only()


def pegs(xz, seed=0):
    """Pegs on both wall faces at each (x, z)."""
    out = []
    for k, (x, z) in enumerate(xz):
        out.append(peg((x, -T - 0.001, z), (0, -1, 0), seed + k))
        out.append(peg((x, T + 0.001, z), (0, 1, 0), seed + k + 50))
    return out


def strap(p0, p1, w, t, up, seed=0, mat=IRON):
    return beam_between(mat, p0, p1, w, t, up=up, chamfer=0.002, seed=seed, res=0.005, facet=0.0006, chip=0.001, wander=0, stations=2)


def infill(x0, x1, z0, z1, seed, kind="plaster"):
    """The panel between timbers, on both faces of the wall."""
    pat = {"plaster": plaster, "brick": BRICK, "wattle": wattle}[kind](seed)
    return [poly_panel(kind, [(x0, -PL, z0), (x1, -PL, z0), (x1, -PL, z1), (x0, -PL, z1)], (1, 0, 0), pat, uv0=(x0 + seed * 3.1, z0)),
            poly_panel(kind, [(x1, PL, z0), (x0, PL, z0), (x0, PL, z1), (x1, PL, z1)], (-1, 0, 0), pat, uv0=(x0 + seed * 3.1 + 9.0, z0))]


def plinth(x0, x1, seed, ends="", h=PLINTH, t=0.18):
    return box("stone", (x0, -t, 0), (x1, t, h), STONE(seed), faces="-y+y+z" + ends, res=0.008)
