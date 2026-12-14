"""Skarn artifacts and wayside stones. Takes on everything in ../sun-artifacts/common.py (and the kits under it)."""
import os, sys

_S = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "sun-artifacts")
exec(compile(open(os.path.join(_S, "common.py")).read(), os.path.join(_S, "common.py"), "exec"))
ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ROOT)
import carve
PIECES.clear()
_sun_materials = materials
BRZ = "skbronze"


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.004, ray=0.012, size=1024, ground_ao=False); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def mat_skarn_stone(name, base="#7C766A", moss="#5E6B3E", pale="#A9B07C", rust="#A8652F"):
    """Weathered grey stone with painted value shifts, pale-green and rust lichen, a moss cap (aux.x), darker carving
    (aux.y) and one tone per bed of the rock (aux.z)."""
    m, nt = mk._new_mat(name)
    g = nt.attr(); a = nt.sep(nt.attr("aux"))
    c = mk.hexc(base)
    mul = lambda k, w=(1, 1, 1): tuple(min(1.0, c[i] * k * w[i]) for i in range(3)) + (1,)
    col = nt.ramp(a[2], [(0.0, mul(0.72, (1.05, 1.0, 0.92))), (0.35, mul(0.9)), (0.6, c), (1.0, mul(1.22, (1.0, 1.0, 1.04)))])
    big = nt.noise(g, 2.2, 4, 0.6)
    col = nt.mix(nt.ramp(big, [(0.32, 0.45), (0.55, 0.0)]), col, mul(0.6, (1.04, 1.0, 0.9)))
    col = nt.mix(nt.ramp(big, [(0.55, 0.0), (0.8, 0.35)]), col, mul(1.3))
    mott = nt.noise(g, 14.0, 5, 0.65)
    col = nt.mix(nt.ramp(mott, [(0.3, 0.3), (0.6, 0.0)]), col, mul(0.62))
    col = nt.mix(nt.ramp(mott, [(0.62, 0.0), (0.9, 0.3)]), col, mul(1.4))
    edge = nt.ramp(nt.noise(g, 55.0, 3, 0.6), [(0.35, 0.0), (0.6, 1.0)])
    lp = nt.math("MULTIPLY", nt.ramp(nt.noise(nt.mapping(g, loc=(7.3, 1.1, 4.2)), 6.0, 4, 0.6, 0.6), [(0.6, 0.0), (0.66, 1.0)]), edge)
    pc = mk.hexc(pale)
    col = nt.mix(nt.math("MULTIPLY", lp, 0.8), col, nt.ramp(nt.noise(g, 90.0, 2, 0.5), [(0.3, tuple(x * 0.78 for x in pc[:3]) + (1,)), (0.8, pc)]))
    lr = nt.math("MULTIPLY", nt.ramp(nt.noise(nt.mapping(g, loc=(2.9, 8.4, 0.7)), 3.4, 4, 0.6, 0.8), [(0.63, 0.0), (0.68, 1.0)]), edge)
    rc = mk.hexc(rust)
    col = nt.mix(nt.math("MULTIPLY", lr, 0.8), col, nt.ramp(nt.noise(g, 70.0, 2, 0.5), [(0.3, tuple(x * 0.7 for x in rc[:3]) + (1,)), (0.8, rc)]))
    col = nt.mix(nt.math("MULTIPLY", a[1], 0.6), col, mul(0.42, (1.0, 0.97, 0.9)))
    mc = mk.hexc(moss)
    mcol = nt.ramp(nt.noise(g, 45.0, 4, 0.65), [(0.25, tuple(x * 0.5 for x in mc[:3]) + (1,)), (0.55, mc), (0.85, tuple(min(1, x * 1.12) for x in mc[:3]) + (1,))])
    mm = nt.ramp(nt.math("ADD", a[0], nt.math("MULTIPLY", nt.math("SUBTRACT", nt.noise(g, 28.0, 4, 0.7), 0.5), 0.7)), [(0.35, 0.0), (0.62, 1.0)])
    col = nt.mix(mm, col, mcol)
    h = nt.math("ADD", nt.math("MULTIPLY", nt.noise(g, 80.0, 4, 0.7), 0.4), nt.math("MULTIPLY", mott, 0.6))
    h = nt.math("ADD", h, nt.math("MULTIPLY", mm, nt.math("MULTIPLY", nt.noise(g, 160.0, 3, 0.6), 1.5)))
    return mk._finish(name, m, nt, col, 0.92, 0.0, h, bump_dist=0.004)


def mat_turf(name, peat="#4A3A28", moss="#5E6B3E"):
    m, nt = mk._new_mat(name)
    g = nt.attr()
    pc, mc = mk.hexc(peat), mk.hexc(moss)
    k = lambda c, f: tuple(min(1.0, x * f) for x in c[:3]) + (1,)
    col = nt.ramp(nt.noise(g, 30.0, 4, 0.65), [(0.25, k(pc, 0.6)), (0.55, pc), (0.9, k(pc, 1.3))])
    gm = nt.ramp(nt.noise(g, 7.0, 4, 0.65, 0.5), [(0.4, 0.0), (0.55, 1.0)])
    col = nt.mix(gm, col, nt.ramp(nt.noise(g, 60.0, 3, 0.6), [(0.25, k(mc, 0.55)), (0.6, mc), (0.9, k(mc, 1.3, ))]))
    h = nt.math("ADD", nt.noise(g, 90.0, 4, 0.7), nt.math("MULTIPLY", nt.noise(g, 25.0, 3, 0.6), 0.8))
    return mk._finish(name, m, nt, col, 0.95, 0.0, h, bump_dist=0.006)


def materials():
    _sun_materials()
    mat_skarn_stone("skstone")
    mat_skarn_stone("river", base="#6C645A")
    mat_turf("turf")
    mk.mat_iron(BRZ, "#7A6638", rust=0.0, metal=0.8, rough=0.55, pitting=0.25)
    mat_horn("horn")
    mat_carved_oak("skoak")
    surf.mat_plaster("bone", "#D9CDB0", daub="#9c8d6c")
    surf.mat_plaster("horndark", "#3d3022", daub="#2a2118")


def flatpat(fn=None):
    """A poly_panel pattern from a height function fn(u, v) -> (d, mask); plain when fn is None."""
    def pat(u, v):
        if fn is None:
            d, mk_ = np.zeros_like(u), np.zeros_like(u)
        else:
            d, mk_ = fn(u, v)
        q = np.stack([u / 0.01, v / 0.01, np.zeros_like(u)], 1)
        return dict(d=d + fbm(q, 3, 3) * 0.0002, id=np.full(len(u), 0.5), joint=mk_)
    return pat


def mat_horn(name):
    """Cattle horn: cream at the mouth to dark brown at the tip (aux.x), fibres along the length, dark carved floors
    (aux.y)."""
    m, nt = mk._new_mat(name)
    g = nt.attr(); a = nt.sep(nt.attr("aux"))
    h = mk.hexc
    col = nt.ramp(a[0], [(0.05, h("#46341f")), (0.35, h("#86683f")), (0.65, h("#c2ab7f")), (0.95, h("#E0D5B8"))])
    fib = nt.noise(nt.mapping(g, (110.0, 7.0, 110.0)), 1.0, 4, 0.6)
    col = nt.mix(nt.ramp(fib, [(0.35, 0.45), (0.6, 0.0)]), col, (0.5, 0.4, 0.28, 1), "MULTIPLY")
    col = nt.mix(nt.ramp(fib, [(0.62, 0.0), (0.85, 0.2)]), col, h("#EDE4CC"))
    col = nt.mix(nt.math("MULTIPLY", a[1], 0.75), col, h("#35281a"))
    return mk._finish(name, m, nt, col, 0.5, 0.0, nt.math("MULTIPLY", fib, 0.5), bump_dist=0.0008)


def mat_carved_oak(name, base="#4A3A2C"):
    """Dark oak for carving: grain along gco.x, lighter on the high parts of the carving (aux.x), dark in the cuts."""
    m, nt = mk._new_mat(name)
    g = nt.attr(); a = nt.sep(nt.attr("aux"))
    c = mk.hexc(base)
    k = lambda f, w=(1, 1, 1): tuple(min(1.0, c[i] * f * w[i]) for i in range(3)) + (1,)
    col = nt.ramp(a[0], [(0.0, k(0.3)), (0.3, k(0.62)), (0.55, c), (0.85, k(1.45, (1.0, 0.97, 0.9))), (1.0, k(1.75, (1.0, 0.96, 0.88)))])
    grain = nt.noise(nt.mapping(g, (5.0, 120.0, 120.0)), 1.0, 4, 0.6)
    col = nt.mix(nt.ramp(grain, [(0.35, 0.4), (0.6, 0.0)]), col, (0.55, 0.5, 0.45, 1), "MULTIPLY")
    col = nt.mix(nt.ramp(nt.noise(g, 9.0, 4, 0.6), [(0.3, 0.25), (0.6, 0.0)]), col, k(0.6))
    return mk._finish(name, m, nt, col, 0.72, 0.0, nt.math("MULTIPLY", grain, 0.5), bump_dist=0.0012)
