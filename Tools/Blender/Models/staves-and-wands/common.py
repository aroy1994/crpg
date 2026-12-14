"""Staves and wands. Takes on everything in ../weapons-magic/common.py (which itself builds on ../weapons-by-tier):
tier materials, glow gems, bands, grips."""
import os, sys

_M = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "weapons-magic")
exec(compile(open(os.path.join(_M, "common.py")).read(), os.path.join(_M, "common.py"), "exec"))
_magic_materials = materials


def materials():
    _magic_materials()
    surf.mat_plaster("bone", "#D9CDB0", daub="#b3a583")
    mk.mat_wood("staff", "#7A5634", dark=0.6, light=1.25, new=True)
    mk.mat_wood("wand", "#4A3A2C", dark=0.6, light=1.3, new=True)


def shaft(mat, y0, y1, r0, r1, seed, wob=0.006, n=12, knob=0.08, disp=None, swell=None, segs=8, n_hi=220, hi_segs=40):
    """A round stick from y0 to y1, r0 thick at the foot and r1 at the top, a little crooked and knobbly, with a rounded top.
    'swell' is an optional (u, factor) list that fattens it along its length."""
    r = rng(seed)
    u = np.concatenate([np.linspace(0, 0.97, n - 2), [0.992, 1.0]])
    rad = (r0 + (r1 - r0) * u) * (1 + r.uniform(-knob, knob, n))
    if swell:
        rad = rad * np.interp(u, [a for a, _ in swell], [b for _, b in swell])
    rad[-2] *= 0.8; rad[-1] *= 0.3; rad[0] *= 0.9
    xs = r.uniform(-wob, wob, n); zs = r.uniform(-wob, wob, n)
    xs[:2] = 0; zs[:2] = 0
    k = rad / r0
    if disp is None:
        disp = lambda s_, t_, P, N, Lx, T: fbm(np.stack([P[:, 0] / 0.01, P[:, 1] / 0.06, P[:, 2] / 0.01], 1) + seed, seed, 3) * 0.0006
    return swept(mat, y0 + (y1 - y0) * u, xs, k, k, mk.circle_profile(r0, segs), seed, disp, n_hi=n_hi, zs=zs, sharp=80.0, prof_hi=mk.circle_profile(r0, hi_segs))


def prong_gem(colour, y, rc, gh, gr, seed, metal="bronze", n=4):
    """A basket of claw prongs on a collar at height y, holding one long cut gem. No ring round the stone."""
    out = [along_y(lathe("glow_" + colour, [(0.0, 0.0), (gr * 0.6, gh * 0.14), (gr, gh * 0.45), (gr * 0.55, gh * 0.84), (0.0, gh)], segs=6, res=0.0015, seed=seed, rough=0.0, sharp=20.0), y + gh * 0.08)]
    for k in range(n):
        a = 2 * math.pi * k / n + 0.4
        c, s = math.cos(a), math.sin(a)
        pts = [(c * rc * 0.9, y - 0.004, s * rc * 0.9), (c * gr * 1.22, y + gh * 0.22, s * gr * 1.22), (c * gr * 1.18, y + gh * 0.5, s * gr * 1.18), (c * gr * 0.6, y + gh * 0.82, s * gr * 0.6)]
        out.append(mk.tube_path(metal, pts, max(0.0016, gr * 0.12), segs=5, res=0.0015, seed=seed + 1 + k, rough=0.0002, up=(c, 0, s), caps=True))
    return out


def collar(mat, y, r, h, seed, lip=0.003):
    return band(mat, y, r, h, seed, lip=lip)
