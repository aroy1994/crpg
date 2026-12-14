"""Shared helpers for the dock kit."""
import sys, os, math
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(ROOT, "..", "_lib"))
import mk, surf
from mk import Part, beam, beam_between, rod, rod_between, lathe, rng, box_part, fbm, smooth, tube_path
from surf import poly_panel, box, prism

PIECES = {}
PLANK, WET, IRON, ROPE = "plank", "wood_wet", "iron", "rope"
TB = dict(chamfer=0.014, stations=2, wander=0)
BEAM, DECK_T = 0.2, 0.06          # cross-beam depth and plank thickness
TOP = BEAM + DECK_T               # deck surface above the deck's pivot (its underside)
DEEP = 1.0                        # how far piles go below their pivot (the water line)


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.04, ray=0.1, size=2048); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    mk.mat_wood(PLANK, "#7D766D", dark=0.45, light=1.3)
    mk.mat_wood(WET, "#363124")
    mk.mat_wood("boat", "#5d5545", dark=0.5, light=1.35)
    mk.mat_iron(IRON, "#3B3328", rust=0.6, metal=0.75, rough=0.7)
    mk.mat_rope(ROPE, "#655C48")


def nail(p, n, seed=0, r=0.011):
    n = np.array(n, float); n /= np.linalg.norm(n)
    prof = [(0.0, -0.01), (r * 0.9, -0.01), (r, 0.002), (r * 0.7, 0.004), (0.0, 0.005)]
    part = lathe(IRON, prof, segs=6, res=0.003, seed=seed, rough=0.0006)
    xd = np.cross(n, (0, 0, 1)) if abs(n[2]) < 0.9 else np.array((1.0, 0, 0))
    return part.place(p, xd, n).high_only()


def planking(x0, x1, y0, y1, seed, pw=0.154, t=DECK_T, top=TOP, nails=(), mat=PLANK, ragged=0.03):
    """Planks lying across Y, side by side along X, each a little different in length and level."""
    parts = []
    r = rng(seed)
    n = int(round((x1 - x0) / pw))
    w = (x1 - x0) / n
    for k in range(n):
        x = x0 + w * (k + 0.5)
        a, b = y0 - r.uniform(0, ragged), y1 + r.uniform(0, ragged)
        dz = r.uniform(-0.006, 0.004)
        parts.append(beam_between(mat, (x, a, top - t / 2 + dz), (x, b, top - t / 2 + dz), w - 0.012, t, seed=seed + k, chamfer=0.01, stations=2, wander=0))
        for y in nails:
            parts.append(nail((x, y, top + dz), (0, 0, 1), seed + k))
    return parts


def pile(h, seed, x=0.0, y=0.0, r=0.15, strap=None, deep=DEEP, dome=True):
    """A round pile from 'deep' below its pivot up to h, leaning a touch, with an optional iron strap."""
    rr = rng(seed)
    lean = (rr.uniform(-0.012, 0.012), rr.uniform(-0.012, 0.012))
    top = h - (0.05 if dome else 0)
    parts = [rod_between(WET, (x, y, -deep), (x + lean[0], y + lean[1], top), r, segs=10, rough=0.007, seed=seed)]
    if dome:
        cap = lathe(WET, [(0.0, -0.02), (r * 0.99, -0.02), (r * 0.97, 0.01), (r * 0.8, 0.04), (0.0, 0.055)], segs=10, res=0.008, seed=seed + 1, rough=0.004)
        parts.append(cap.move(x + lean[0], y + lean[1], top))
    if strap is not None:
        band = lathe(IRON, [(r - 0.005, strap - 0.035), (r + 0.012, strap - 0.035), (r + 0.012, strap + 0.035), (r - 0.005, strap + 0.035)], segs=10, res=0.005, seed=seed + 2, rough=0.0008)
        parts.append(band.move(x + lean[0] * 0.6, y + lean[1] * 0.6, 0))
    return parts


def rope_wrap(r, z0, z1, seed, x=0.0, y=0.0, rr=0.016):
    """Rope wound round a post of radius r between two heights: a plain sleeve in the low mesh, real turns baked onto it."""
    sleeve = lathe(ROPE, [(r - 0.01, z0 - 0.01), (r + rr * 1.7, z0), (r + rr * 1.9, (z0 + z1) / 2), (r + rr * 1.7, z1), (r - 0.01, z1 + 0.01)], segs=10, res=0.01, seed=seed)
    sleeve.hv = sleeve.hf = sleeve.hg = None
    turns = max(2, int((z1 - z0) / (rr * 2.05)))
    a = np.linspace(0, 2 * math.pi * turns, turns * 28)
    helix = np.stack([(r + rr * 0.9) * np.cos(a), (r + rr * 0.9) * np.sin(a), z0 + rr + (z1 - z0 - 2 * rr) * a / a[-1]], 1)
    coil = tube_path(ROPE, helix, rr, segs=5, res=0.006, seed=seed + 1, up=(0, 0, 1)).high_only()
    return [p.move(x, y, 0) for p in (sleeve, coil)]


def moved(parts, x=0.0, y=0.0, z=0.0, rot=0.0):
    for p in parts:
        if rot:
            p.rot(rot)
        p.move(x, y, z)
    return parts
