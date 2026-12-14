"""Shared helpers for the guild hall kit: materials, heavy oak framing on a stone lower course, roof faces."""
import sys, os, math
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(ROOT, "..", "_lib"))
import mk, surf
from mk import Part, beam, beam_between, rod, rod_between, lathe, rng, box_part
from surf import poly_panel, box, prism, coursed, slates, planks, plaster, panes, cloth

PIECES = {}
OAK, BOARD, IRON = "oak", "oak_board", "iron"
H = 4.0          # wall height
T = 0.2          # half the wall thickness: timber faces
PL = 0.16        # plaster faces, set back from the timber
ZS = 1.0         # stone lower course
TB = dict(chamfer=0.015, stations=2, wander=0)


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.04, ray=0.1); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    mk.mat_wood(OAK, "#4E3E30")
    mk.mat_wood(BOARD, "#574535", dark=0.5, light=1.4)
    mk.mat_wood("peg", "#66553f", dark=0.6, light=1.3)
    mk.mat_iron(IRON, "#2B2721", rust=0.2, metal=0.8, rough=0.6)
    mk.mat_iron("lead", "#6a6d6e", rust=0.05, metal=0.55, rough=0.5)
    surf.mat_masonry("stone", "#766F65", "#4e483f", var=0.4, moss=0.3)
    surf.mat_masonry("soot", "#342f2a", "#1b1816", var=0.25)
    surf.mat_masonry("slate", "#6D6A62", "#24231f", var=0.5, moss=0.5, rough=0.8, bump=0.002)
    surf.mat_plaster("plaster", "#B99A67")
    surf.mat_plaster("wool", "#A59886", daub="#A59886")
    surf.mat_pane("pane")


STONE = lambda seed: coursed(seed, ch=(0.12, 0.26), lw=(0.18, 0.5), joint=0.01, depth=0.018, bulge=0.014, rough=0.009, warp=0.05)
FLAGS = lambda seed: coursed(seed, ch=(0.28, 0.5), lw=(0.3, 0.62), joint=0.011, depth=0.012, bulge=0.005, rough=0.007, warp=0.04)


def tim(p0, p1, w, seed, depth=2 * T, mat=OAK, chamfer=0.015, **kw):
    """A framing timber in the wall plane from (x, z) to (x, z); w is its face width, depth its size through the wall."""
    kw.setdefault("stations", 2); kw.setdefault("wander", 0)
    return beam_between(mat, (p0[0], 0, p0[1]), (p1[0], 0, p1[1]), w, depth, up=(0, 1, 0), seed=seed, chamfer=chamfer, **kw)


def brace(p0, p1, toward, w, seed, bow=0.15, depth=0.3, y=0.0):
    """A curved brace in an upright plane; it bows toward 'toward' (x, y, z)."""
    return beam_between(OAK, p0, p1, depth, w, up=toward, seed=seed, chamfer=0.015, stations=7, wander=0, bow=bow)


def peg(p, n, seed=0, r=0.014, mat="peg"):
    n = np.array(n, float); n /= np.linalg.norm(n)
    prof = [(0.0, -0.01), (r * 0.9, -0.01), (r, 0.002), (r * 0.7, 0.005), (0.0, 0.006)]
    part = lathe(mat, prof, segs=6, res=0.003, seed=seed, rough=0.0006)
    xd = np.cross(n, (0, 0, 1)) if abs(n[2]) < 0.9 else np.array((1.0, 0, 0))
    return part.place(p, xd, n).high_only()


def pegs(xz, seed=0, t=T):
    out = []
    for k, (x, z) in enumerate(xz):
        out.append(peg((x, -t - 0.001, z), (0, -1, 0), seed + k))
        out.append(peg((x, t + 0.001, z), (0, 1, 0), seed + k + 50))
    return out


def strap(p0, p1, w, t, up, seed=0, mat=IRON):
    return beam_between(mat, p0, p1, w, t, up=up, chamfer=0.002, seed=seed, res=0.005, facet=0.0006, chip=0.001, wander=0, stations=2)


def infill(x0, x1, z0, z1, seed):
    """Ochre plaster between the timbers, on both faces of the wall."""
    pat = plaster(seed)
    return [poly_panel("plaster", [(x0, -PL, z0), (x1, -PL, z0), (x1, -PL, z1), (x0, -PL, z1)], (1, 0, 0), pat, uv0=(x0 + seed * 3.1, z0)),
            poly_panel("plaster", [(x1, PL, z0), (x0, PL, z0), (x0, PL, z1), (x1, PL, z1)], (-1, 0, 0), pat, uv0=(x0 + seed * 3.1 + 9.0, z0))]


def course(x0, x1, seed, ends="", h=ZS, t=T + 0.04):
    return box("stone", (x0, -t, 0), (x1, t, h), STONE(seed), faces="-y+y+z" + ends, res=0.008)


def moved(parts, x=0.0, y=0.0, z=0.0, rot=0.0):
    for p in parts:
        if rot:
            p.rot(rot)
        p.move(x, y, z)
    return parts


def seg_arc(w, hs, rise, side, n=6):
    """One half of a segmental arch, from the springing up to the crown."""
    R = ((w / 2) ** 2 + rise ** 2) / (2 * rise)
    a = np.linspace(math.asin(w / 2 / R), 0, n)
    return [(side * R * math.sin(x), hs + rise - R + R * math.cos(x)) for x in a]


def roof_face(plan, h, dn, seed, under=True):
    """One flat 45 degree slope. plan: its outline from above; h(x, y): roof height; dn: the downhill direction."""
    pts = [(x, y, h(x, y)) for x, y in plan]
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(plan, plan[1:] + plan[:1]))
    if area < 0:
        pts = pts[::-1]
    u = (-dn[1], dn[0], 0)
    parts = [poly_panel("slate", pts, u, slates(seed))]
    if under:
        n = np.array([dn[0], dn[1], 1.0]); n /= np.linalg.norm(n)
        low = [tuple(np.array(p) - n * 0.06) for p in pts][::-1]
        parts.append(poly_panel(BOARD, low, (-u[0], -u[1], 0), planks(seed + 5, bw=0.18), res=0.014, uvscale=0.5))
    return parts
