"""Shared helpers for the bridge kit."""
import sys, os, math
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(ROOT, "..", "_lib"))
import mk, surf
from mk import Part, beam, beam_between, rod, rod_between, lathe, rng, box_part, fbm, facets, smooth
from surf import poly_panel, box, prism, coursed

PIECES = {}
DECK, WET, IRON = "oak_deck", "oak_wet", "iron"
TB = dict(chamfer=0.014, stations=2, wander=0)


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.04, ray=0.1, size=2048); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    mk.mat_wood(DECK, "#4D4536", dark=0.5, light=1.4)
    mk.mat_wood(WET, "#312C21")
    mk.mat_iron(IRON, "#29261F", rust=0.3, metal=0.8, rough=0.65)
    surf.mat_masonry("stone", "#776F60", "#463f33", var=0.4, moss=0.6, moss_col="#3D3C1E")
    surf.mat_masonry("dressed", "#857c6c", "#463f33", var=0.15, moss=0.4, moss_col="#3D3C1E")


RUBBLE = lambda seed: coursed(seed, ch=(0.12, 0.26), lw=(0.18, 0.5), joint=0.012, depth=0.02, bulge=0.016, rough=0.01, warp=0.06)
COBBLE = lambda seed: coursed(seed, ch=(0.11, 0.17), lw=(0.12, 0.2), joint=0.012, depth=0.018, bulge=0.02, rough=0.006, warp=0.07)
COPING = lambda seed: coursed(seed, ch=(0.5, 0.6), lw=(0.4, 0.75), joint=0.01, depth=0.014, bulge=0.008, rough=0.008, warp=0.02)


def nail(p, n, seed=0, r=0.011):
    n = np.array(n, float); n /= np.linalg.norm(n)
    prof = [(0.0, -0.01), (r * 0.9, -0.01), (r, 0.002), (r * 0.7, 0.004), (0.0, 0.005)]
    part = lathe(IRON, prof, segs=6, res=0.003, seed=seed, rough=0.0006)
    xd = np.cross(n, (0, 0, 1)) if abs(n[2]) < 0.9 else np.array((1.0, 0, 0))
    return part.place(p, xd, n).high_only()


def planking(x0, x1, hw, seed, pw=0.165, t=0.06, top=0.0, nails=(), mat=DECK):
    """Cross planks laid side by side along X, each a little different in length and level."""
    parts = []
    r = rng(seed)
    n = int(round((x1 - x0) / pw))
    w = (x1 - x0) / n
    for k in range(n):
        x = x0 + w * (k + 0.5)
        a, b = -hw - r.uniform(0, 0.05), hw + r.uniform(0, 0.05)
        dz = r.uniform(-0.006, 0.004)
        parts.append(beam_between(mat, (x, a, top - t / 2 + dz), (x, b, top - t / 2 + dz), w - 0.012, t, seed=seed + k, chamfer=0.01, stations=2, wander=0))
        for y in nails:
            parts.append(nail((x, y, top + dz), (0, 0, 1), seed + k))
    return parts


def rail_run(x0, x1, y, posts, seed, h=1.0, base=-0.3, post=0.12, mid=True):
    """Handrail along X at y: square posts, a top rail and a mid rail."""
    parts = []
    for k, x in enumerate(posts):
        parts.append(beam_between(WET, (x, y, base), (x, y, h + 0.04), post, post, up=(0, 1, 0), seed=seed + k, chamfer=0.014, stations=3, wander=0.003))
    parts.append(beam_between(DECK, (x0, y, h - 0.06), (x1, y, h - 0.06), 0.07, 0.1, seed=seed + 20, chamfer=0.012, stations=3, wander=0.004))
    if mid:
        parts.append(beam_between(DECK, (x0, y, h * 0.5), (x1, y, h * 0.5), 0.05, 0.09, seed=seed + 21, chamfer=0.012, stations=3, wander=0.004))
    return parts


def moved(parts, x=0.0, y=0.0, z=0.0, rot=0.0):
    for p in parts:
        if rot:
            p.rot(rot)
        p.move(x, y, z)
    return parts


def stone_disp(seed, every=0.3):
    def f(s, t, P, N, L, TT):
        j = s / every
        e = np.abs(j - np.round(j)) * every
        g = 1 - smooth(e, 0.004, 0.012)
        q = np.stack([s / 0.08, t / 0.08, np.zeros_like(s)], 1) + seed
        return -0.01 * g + facets(q, seed, concave=True) * 0.004 + fbm(q * 4, seed + 1, 2) * 0.0015
    return f
