"""Shared helpers for the fence kit."""
import sys, os, math
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(ROOT, "..", "_lib"))
import mk, surf
from mk import Part, beam, beam_between, rod, rod_between, lathe, rng, box_part, fbm, smooth
from surf import poly_panel, box, prism, coursed, planks

PIECES = {}
PALE, DARK, IRON = "oak_pale", "oak_dark", "iron"
TB = dict(chamfer=0.012, stations=2, wander=0)
DEEP = 0.3       # how far posts go into the ground


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.04, ray=0.1, size=1024); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    mk.mat_wood(PALE, "#6D6450", dark=0.5, light=1.35)
    mk.mat_wood(DARK, "#453E2B")
    mk.mat_iron(IRON, "#29261F", rust=0.3, metal=0.8, rough=0.65)
    surf.mat_masonry("wattle", "#65533E", "#2b2318", var=0.45, moss=0.25)
    surf.mat_masonry("stone", "#9E968A", "#5f594f", var=0.3, moss=0.5)


def board(seed):
    """One board's worth of surface: grain comes from the wood material, this only adds a slight cup and wear."""
    def pat(u, v):
        q = np.stack([u / 0.3, v / 0.05, np.zeros_like(u)], 1) + seed * 1.7
        return dict(d=fbm(q, seed, 3) * 0.0015, id=np.full_like(u, (seed * 0.37) % 1.0), joint=np.zeros_like(u))
    return pat


def hurdle(seed, row=0.05, r=0.022, stake=0.3, rs=0.024):
    """Hazel rods woven level, in and out of upright stakes 'stake' apart. u runs along the fence.
    On alternate rows the rod passes behind the stake, so the stake shows in front of it."""
    def pat(u, v):
        t = v / row
        j = np.floor(t); fa = (t - j - 0.5) * row
        ji = j.astype(np.int64); z = np.zeros(len(u), np.int64)
        rr = r * (0.75 + 0.5 * surf._hash(ji, z, z, seed))
        fa = fa + 0.008 * np.sin(u * 3.0 + j * 1.7)
        wave = np.cos(math.pi * u / stake + math.pi * j)
        body = np.sqrt(np.maximum(rr * rr - fa * fa, 0))
        h = body + 0.02 * wave * (np.abs(fa) < rr)
        idh = 0.25 + 0.75 * surf._hash(ji, z + 1, z, seed + 5)
        k = np.round(u / stake); du = u - k * stake
        front = (np.cos(math.pi * (k + j)) < 0) & (np.abs(du) < rs)
        sh = np.sqrt(np.maximum(rs * rs - du * du, 0)) + 0.004
        h = np.where(front, np.maximum(h, sh), h)
        idh = np.where(front & (sh >= h - 1e-6), 0.05, idh)
        solid = smooth(np.maximum(body, np.where(front, sh, 0)), 0.002, 0.007)
        return dict(d=h - 0.02, id=idh, joint=1 - solid, gco=np.stack([u, v * 6, idh * 13.0], 1))
    return pat


def slab(mat, outline, y0, y1, seed, vertical=True, res=0.008):
    """A flat board cut to an (x, z) outline (anticlockwise seen from -Y), from y0 (front) to y1 (back)."""
    pat = board(seed)
    u = (0, 0, 1) if vertical else (1, 0, 0)
    parts = [poly_panel(mat, [(x, y0, z) for x, z in outline], u, pat, res=res, uv0=(seed * 0.7, 0)),
             poly_panel(mat, [(x, y1, z) for x, z in outline[::-1]], u, pat, res=res, uv0=(seed * 0.7 + 3, 0))]
    for a, b in zip(outline, outline[1:] + outline[:1]):
        parts.append(poly_panel(mat, [(a[0], y1, a[1]), (a[0], y0, a[1]), (b[0], y0, b[1]), (b[0], y1, b[1])], (0, 1, 0), pat, res=res, uv0=(seed * 0.7 + 6, 0)))
    return parts


def picket(x, w, z0, h, seed, y0=-0.047, t=0.022, mat=PALE, point=True):
    hw = w / 2
    o = [(x - hw, z0), (x + hw, z0), (x + hw, h - w * 0.6), (x, h), (x - hw, h - w * 0.6)] if point else [(x - hw, z0), (x + hw, z0), (x + hw, h), (x - hw, h)]
    return slab(mat, o, y0, y0 + t, seed)


def nail(p, n, seed=0, r=0.009):
    n = np.array(n, float); n /= np.linalg.norm(n)
    prof = [(0.0, -0.01), (r * 0.9, -0.01), (r, 0.002), (r * 0.7, 0.004), (0.0, 0.005)]
    part = lathe(IRON, prof, segs=6, res=0.003, seed=seed, rough=0.0006)
    xd = np.cross(n, (0, 0, 1)) if abs(n[2]) < 0.9 else np.array((1.0, 0, 0))
    return part.place(p, xd, n).high_only()


def strap(p0, p1, w, t, up, seed=0):
    return beam_between(IRON, p0, p1, w, t, up=up, chamfer=0.002, seed=seed, res=0.005, facet=0.0006, chip=0.001, wander=0, stations=2)


def post(h, w, seed, cap=True, x=0.0, y=0.0):
    """A square post from DEEP below the ground to h, with a four-sided weathered cap."""
    top = h - (0.07 if cap else 0)
    parts = [beam_between(DARK, (x, y, -DEEP), (x, y, top), w, w, up=(0, 1, 0), seed=seed, chamfer=0.014, stations=3, wander=0.004)]
    if cap:
        r = (w / 2 + 0.02) * math.sqrt(2)
        cp = prism(DARK, [(r, top), (r, top + 0.025), (0.0, top + 0.085)], 4, board(seed + 1), a0=math.pi / 4, a1=math.pi / 4 + 2 * math.pi, res=0.006)
        cp += prism(DARK, [(0.0, top), (r, top)], 4, board(seed + 2), a0=math.pi / 4, a1=math.pi / 4 + 2 * math.pi, res=0.006)
        for p in cp:
            p.move(x, y, 0)
        parts += cp
    return parts
