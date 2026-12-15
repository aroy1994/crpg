"""Shared helpers for the chapel kit: materials, whitewashed walls with pointed openings, roof faces."""
import sys, os, math
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))  # the set folder (this file is exec-ed into its common.py)
sys.path.insert(0, os.path.join(_PROPS, "..", "_lib"))
import mk, surf
from mk import Part, beam, beam_between, rod, rod_between, lathe, rng, box_part, fbm, facets, smooth
from surf import poly_panel, box, prism, coursed, slates, planks, plaster, panes, cloth

PIECES = {}
OAK, IRON = "oak", "iron"
H = 4.5          # nave wall height
T = 0.25         # half the wall thickness
ZB = 0.45        # plinth height


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.04, ray=0.1); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    mk.mat_wood(OAK, "#514032")
    mk.mat_wood("leather", "#4a3120", dark=0.6, light=1.25, grain=0.3)
    mk.mat_iron(IRON, "#382F28", rust=0.2, metal=0.8, rough=0.6)
    mk.mat_iron("bronze", "#6b5a3a", rust=0.12, metal=0.85, rough=0.5)
    mk.mat_iron("pewter", "#8a8a86", rust=0.03, metal=0.8, rough=0.45)
    mk.mat_iron("gold", "#C9A44C", rust=0.0, metal=0.9, rough=0.42)
    surf.mat_masonry("ashlar", "#B7AE9F", "#857c6c", var=0.22, moss=0.25)
    surf.mat_masonry("dressed", "#B7AE9F", "#857c6c", var=0.1)
    surf.mat_masonry("slate", "#5d6164", "#1e2022", var=0.5, moss=0.4, rough=0.8, bump=0.002)
    surf.mat_plaster("whitewash", "#C1BCB8", daub="#9a917f")
    surf.mat_plaster("linen", "#C8BFB3", daub="#C8BFB3")
    surf.mat_plaster("wax", "#B99A72", daub="#B99A72")
    surf.mat_pane("pane")


ASHLAR = lambda seed: coursed(seed, ch=(0.2, 0.27), lw=(0.35, 0.7), joint=0.006, depth=0.009, bulge=0.004, rough=0.005, warp=0.008)
RUBBLE = lambda seed: coursed(seed, ch=(0.1, 0.22), lw=(0.15, 0.4), joint=0.012, depth=0.016, bulge=0.012, rough=0.008, warp=0.05)
SQUARES = lambda seed: coursed(seed, ch=(0.485, 0.515), lw=(0.46, 0.54), joint=0.008, depth=0.01, bulge=0.003, rough=0.006, warp=0.01)
BLOCK = lambda seed: coursed(seed, ch=(3.0, 4.0), lw=(5.0, 6.0), joint=0.004, depth=0.0, bulge=0.0, rough=0.007, warp=0.0)
WASH = lambda seed: plaster(seed, chips=1.25)


def arc(ow, hs, R, side, n=7):
    """One side of a pointed arch, from its springing up to the apex. The opening is ow wide; R is the arc radius."""
    c = R - ow / 2
    a = np.linspace(0, math.acos(c / R), n)
    return [(side * (R * math.cos(x) - c), hs + R * math.sin(x)) for x in a]


def apex(op):
    return arc(op["w"], op["hs"], op["R"], 1)[-1][1]


def outline(op, grow=0.0):
    """The opening's edge from its lower left, over the arch, to its lower right."""
    ow, R = op["w"] + 2 * grow, op["R"] + grow
    L = arc(ow, op["hs"], R, -1); Rr = arc(ow, op["hs"], R, 1)
    return [(-ow / 2, op["sill"])] + L + Rr[::-1][1:] + [(ow / 2, op["sill"])]


def wall_polys(hw, zb, h1, op):
    """The wall face as fan-able polygons around a pointed opening (x, z; anticlockwise)."""
    if op is None:
        return [[(-hw, zb), (hw, zb), (hw, h1), (-hw, h1)]]
    xl, xr = -op["w"] / 2, op["w"] / 2
    sill = max(op["sill"], zb); hs = op["hs"]; za = apex(op)
    out = [[(-hw, zb), (xl, zb), (xl, h1), (-hw, h1)], [(xr, zb), (hw, zb), (hw, h1), (xr, h1)]]
    if sill > zb + 1e-6:
        out.append([(xl, zb), (xr, zb), (xr, sill), (xl, sill)])
    if h1 <= hs:
        return out
    if h1 > za + 1e-6:
        out.append([(xl, za), (xr, za), (xr, h1), (xl, h1)])
    out.append([(xl, za)] + arc(op["w"], hs, op["R"], -1))
    out.append([(xr, za)] + arc(op["w"], hs, op["R"], 1)[::-1])
    return out


def faces(mat, polys, pat, t=T, seed=0):
    """Each (x, z) polygon as a panel on the -Y face and, mirrored, on the +Y face."""
    parts = []
    for poly in polys:
        x0 = min(p[0] for p in poly); z0 = min(p[1] for p in poly)
        parts.append(poly_panel(mat, [(x, -t, z) for x, z in poly], (1, 0, 0), pat, uv0=(x0 + 10 + seed, z0)))
        parts.append(poly_panel(mat, [(-x, t, z) for x, z in poly], (-1, 0, 0), pat, uv0=(x0 + 30 + seed, z0)))
    return parts


def stone_disp(seed, every=0.3):
    def f(s, t, P, N, L, TT):
        j = s / every
        e = np.abs(j - np.round(j)) * every
        g = 1 - smooth(e, 0.003, 0.01)
        q = np.stack([s / 0.08, t / 0.08, np.zeros_like(s)], 1) + seed
        return -0.008 * g + facets(q, seed, concave=True) * 0.003 + fbm(q * 4, seed + 1, 2) * 0.001
    return f


def ring(op, seed, t=T, w=0.2, proud=0.035):
    """Dressed stone round the opening: its surround on both faces and its reveal, as one curved block."""
    path = np.array([(x, 0.0, z) for x, z in outline(op, w / 2)])
    pl = mk.rect_profile(w, 2 * t + 2 * proud, 0.012)
    ph = mk.round_profile(mk.rect_profile(w, 2 * t + 2 * proud, 0.012), 0.012)
    return mk.sweep("dressed", path, pl, mk.resample(path, 0.012), ph, up=(0, 1, 0), disp=stone_disp(seed), seed=seed)


def wall_seg(width, seed, h=H, op=None, low=False, ends="", plate=True, t=T):
    """A whitewashed rubble wall on an ashlar plinth, with an oak wall plate, and perhaps one pointed opening."""
    hw = width / 2
    h1 = 0.9 if low else h - (0.2 if plate else 0.0)
    parts = []
    door = op is not None and op["sill"] <= 0.01
    if low and op is not None and not door:
        op = None
    if door:
        g = op["w"] / 2 + 0.2
        parts += box("ashlar", (-hw, -t - 0.05, 0), (-g, t + 0.05, ZB), ASHLAR(seed), faces="-y+y+z+x" + ends.replace("+x", ""), res=0.008)
        parts += box("ashlar", (g, -t - 0.05, 0), (hw, t + 0.05, ZB), ASHLAR(seed + 1), faces="-y+y+z-x" + ends.replace("-x", ""), res=0.008)
    else:
        parts += box("ashlar", (-hw, -t - 0.05, 0), (hw, t + 0.05, ZB), ASHLAR(seed), faces="-y+y+z" + ends, res=0.008)
    parts += faces("whitewash", wall_polys(hw, ZB, h1, op), WASH(seed), t, seed)
    if ends:
        parts += box("whitewash", (-hw, -t, ZB), (hw, t, h1), WASH(seed + 2), faces=ends)
    if low:
        parts += box("ashlar", (-hw, -t, h1 - 0.01), (hw, t, h1), RUBBLE(seed + 3), faces="+z", res=0.008)
        if door:
            parts += box("dressed", (-op["w"] / 2 - 0.2, -t - 0.035, 0), (-op["w"] / 2, t + 0.035, h1 + 0.02), ASHLAR(seed + 4), faces="-x+x-y+y+z", res=0.008)
            parts += box("dressed", (op["w"] / 2, -t - 0.035, 0), (op["w"] / 2 + 0.2, t + 0.035, h1 + 0.02), ASHLAR(seed + 5), faces="-x+x-y+y+z", res=0.008)
    else:
        if plate:
            parts.append(beam_between(OAK, (-hw, 0, h - 0.1), (hw, 0, h - 0.1), 2 * t + 0.08, 0.2, seed=seed + 6, chamfer=0.02, stations=3))
        if op is not None:
            parts.append(ring(op, seed + 7, t))
    return parts


def moved(parts, x=0.0, y=0.0, z=0.0, rot=0.0):
    for p in parts:
        if rot:
            p.rot(rot)
        p.move(x, y, z)
    return parts


def roof_face(plan, h, dn, seed, under=True, pitch=1.0):
    """One flat slope. plan: its outline from above; h(x, y): roof height; dn: the downhill direction (unit)."""
    pts = [(x, y, h(x, y)) for x, y in plan]
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(plan, plan[1:] + plan[:1]))
    if area < 0:
        pts = pts[::-1]
    u = (-dn[1], dn[0], 0)
    parts = [poly_panel("slate", pts, u, slates(seed))]
    if under:
        n = np.array([dn[0] * pitch, dn[1] * pitch, 1.0]); n /= np.linalg.norm(n)
        low = [tuple(np.array(p) - n * 0.06) for p in pts][::-1]
        parts.append(poly_panel(OAK, low, (-u[0], -u[1], 0), planks(seed + 5, bw=0.18), res=0.014, uvscale=0.5))
    return parts


def cap(p0, p1, seed, w=0.15):
    return beam_between(OAK, p0, p1, w, w, up=(1, 1, 1.4), seed=seed, chamfer=0.012, stations=3, wander=0.004)
