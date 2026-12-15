"""Nature pieces. Foliage pieces return a Plan (skeleton branches + cards); solid pieces return mk parts.

Species and colour choices (autumn on the road by default; see NOTES.md):
  tree_a  silver birch, young: white bark with dark lenticels, dull-gold crown with some yellow-green
  tree_b  oak: thick short bole forking into sinuous limbs, rust / dull gold / some late dark green
  tree_c  pine: conical young pine in whorls, flat needle sprays, dark green; grey plates low, orange bark high
  bush_a  hazel-like low bush, brown-gold with some red;  bush_b  dogwood-like, red-rust with brown and dark green
  grass_patch, flower_patch, fern_clump (new), reed_clump (new): alpha cards
"""
import math
import numpy as np
import natlib as nl
from natlib import Branch, grow, dir_from, perp_dir, unit
import mk


class Plan:
    def __init__(self):
        self.branches = []     # (Branch, mat, sides, kind, lo_step)
        self.cards = nl.Cards()
        self.plen_max = 1.0
        self.bark_size = 1024

    def bounds(self):
        lo, hi = self.cards.bounds() if self.cards.count() else (np.full(3, 1e9), np.full(3, -1e9))
        for b, *_ in self.branches:
            blo = (b.pts - b.r[:, None]).min(0); blo[2] = max(blo[2], b.pts[:, 2].min() - 0.03)   # tubes start at their ring
            lo = np.minimum(lo, blo); hi = np.maximum(hi, (b.pts + b.r[:, None]).max(0))
        return lo, hi


def pick(rng, pal):
    names, w = zip(*pal)
    w = np.array(w, float)
    return names[rng.choice(len(names), p=w / w.sum())]


def with_plen(brs, parents):
    """Recompute path lengths from the root after scaling: each branch starts where its parent's path stood."""
    for i, b in enumerate(brs):
        seg = np.linalg.norm(np.diff(b.pts, axis=0), axis=1)
        p = parents[i]
        start = 0.0
        if p is not None:
            pb, f = p
            pp = brs[pb]
            start = pp.at(f)[3]
        b.plen = start + np.concatenate([[0], np.cumsum(seg)])
    return brs


def crown_fit(points, rads):
    P = np.array(points); R = np.array(rads)[:, None]
    lo = (P - R).min(0); hi = (P + R).max(0)
    return (lo + hi) / 2, (hi - lo) / 2


def clump(cards, centre, R, n, pal, rng, normal_fn, outward, size, sway_c, phase, up=0.2, fold=0.12, shell=0.65):
    """Leaf cards round a clump centre. Most cards lie roughly tangent to the crown (facing outward, like scales on
    the mass) so the crown reads as soft lumps; the rest point out of it to break the outline."""
    out = unit(outward)
    for k in range(n):
        cell = pick(rng, pal)
        sz = size * rng.uniform(0.85, 1.15)
        if rng.random() < shell:
            nh = unit(out + rng.normal(0, 0.35, 3) + np.array([0, 0, 0.25]))
            d = unit(np.cross(nh, rng.normal(0, 1, 3)) + np.array([0, 0, up]) + out * 0.3)
        else:
            d = unit(out * 0.9 + rng.normal(0, 0.55, 3) + np.array([0, 0, up]))
            nh = unit(rng.normal(0, 1, 3) + np.array([0, 0, 0.6]))
        base = np.asarray(centre) + out * R * 0.25 - d * sz * 0.4 + rng.normal(0, R * 0.3, 3)
        cards.card(base, d, nh, sz, sz, cell, fold=fold, sway0=sway_c, sway1=min(1.0, sway_c + 0.18), phase=phase,
                   normal_fn=normal_fn, flip_u=rng.random() < 0.5)


# ======================================================================================================================
# Trees and bushes. Each builds its skeleton in a fixed random order, then scales it by s = (sx, sy, sz) so the
# finished piece matches the old one's bounds; cards come after the scaling, at their own size.
# ======================================================================================================================

def grow_to(p0, target, n, rng, r0, r1, wander=0.08, inertia=0.55, d0=None, overshoot=1.0):
    """A polyline from p0 that bends toward target (an attractor), wandering a little."""
    p = np.asarray(p0, float); t = np.asarray(target, float)
    d = unit(t - p) if d0 is None else unit(d0)
    step = np.linalg.norm(t - p) * overshoot / n
    pts = [p]
    for i in range(n):
        want = unit(t - pts[-1]) if np.linalg.norm(t - pts[-1]) > 1e-6 else d
        d = unit(d * inertia + want * (1 - inertia) + rng.normal(0, wander, 3))
        pts.append(pts[-1] + d * step)
    f = np.linspace(0, 1, n + 1)
    return np.array(pts), r1 + (r0 - r1) * (1 - f) ** 1.2


def fib_dirs(n, rng):
    i = np.arange(n) + 0.5
    phi = np.arccos(1 - 2 * i / n); th = math.pi * (1 + 5 ** 0.5) * i + rng.uniform(0, 6.28)
    d = np.stack([np.cos(th) * np.sin(phi), np.sin(th) * np.sin(phi), np.cos(phi)], 1)
    return d + rng.normal(0, 0.08, d.shape)


def crown_plant(s, seed, P):
    """A broadleaf tree or bush built round its crown: limbs grow from the trunk toward sectors of an ellipsoid crown,
    leaf clumps sit in a lumpy shell inside the ellipsoid (big readable masses), and every clump gets a twig from the
    nearest limb so foliage and wood agree. s scales the whole layout (cards keep their size)."""
    rng = np.random.default_rng(seed)
    s = np.asarray(s, float)
    C = np.array([0, 0, P["crown_z"]]) * s
    rad = np.array(P["radii"]) * s
    brs, par, meta = [], [], []
    has_trunk = P["trunk_h"] > 0
    if has_trunk:
        th = P["trunk_h"] * s[2]
        pts, r = grow((0, 0, 0), (0.04, 0.02, 1), th, P["trunk_n"], rng, wander=P.get("trunk_wander", 0.04),
                      r0=P["trunk_r"][0], r1=P["trunk_r"][1])
        r[0] = P["trunk_r"][0] * P.get("flare", 1.3)
        brs.append(Branch(pts, r, 0, 0.0)); par.append(None); meta.append(P["mats"][0])
    limbs = []
    n_l = P["n_limbs"]
    for i in range(n_l):
        az = i * 2 * math.pi / n_l + rng.uniform(-0.35, 0.35)
        hz = rng.uniform(*P["limb_aim_z"])
        tgt = C + np.array([math.cos(az) * rad[0] * P["limb_reach"], math.sin(az) * rad[1] * P["limb_reach"], hz * rad[2]])
        if has_trunk:
            f = rng.uniform(*P["limb_from"])
            p0, d0, rr, _ = brs[0].at(f)
            d_init = unit(unit(tgt - p0) + d0 * P.get("limb_up", 0.6))
            r0 = min(P["limb_r0"], rr * 0.8)
            par.append((0, f))
        else:
            p0 = np.array([math.cos(az), math.sin(az), 0]) * rng.uniform(0.02, 0.1) + np.array([0, 0, -0.03])
            d_init = unit(unit(tgt - p0) + np.array([0, 0, 0.8]))
            r0 = P["limb_r0"]
            par.append(None)
        pts, r = grow_to(p0, tgt, P["limb_n"], rng, r0, P["limb_r1"], wander=P.get("limb_wander", 0.16), d0=d_init)
        brs.append(Branch(pts, r, 1, rng.random())); meta.append(P["mats"][1]); limbs.append(len(brs) - 1)
    with_plen(brs, par)
    # Clump centres in a lumpy shell.
    dirs = fib_dirs(int(P["n_clumps"] * 1.4), rng)
    dirs = dirs[dirs[:, 2] > P.get("min_dz", -0.55)]
    dirs = dirs[np.sort(rng.permutation(len(dirs))[: P["n_clumps"]])]      # thin evenly, not from the top down
    lump = 0.5 + 0.5 * mk.fbm(dirs * 1.6 + seed, seed, 2)
    cents = C + dirs * rad * (P["shell"][0] + (P["shell"][1] - P["shell"][0]) * lump)[:, None]
    # Skeleton samples to attach twigs to.
    samp = []
    for bi, b in enumerate(brs):
        if bi == 0 and has_trunk and not P.get("leader"):
            fs = [1.0]
        else:
            fs = np.linspace(0.3 if b.level == 0 else 0.15, 1.0, 9)
        for f in fs:
            p, d, rr, pl = b.at(f)
            samp.append((p, bi, f, rr, pl))
    SP = np.array([x[0] for x in samp])
    cl = []
    for c in cents:
        j = int(np.argmin(np.linalg.norm(SP - c, axis=1)))
        p, bi, f, rr, pl = samp[j]
        dist = np.linalg.norm(c - p)
        if dist > P.get("twig_min", 0.35):
            pts, r = grow_to(p, c, 3, rng, min(rr * 0.6, P["twig_r0"]), 0.008, wander=0.12, overshoot=0.95)
            tb = Branch(pts, r, 2, brs[bi].phase, 0.0)
            tb.plen = pl + tb.plen
            brs.append(tb); par.append((bi, f)); meta.append(P["mats"][2])
            cl.append((c, tb.plen[-1], brs[bi].phase))
        else:
            cl.append((c, pl + dist, brs[bi].phase))
    plan = Plan(); plan.bark_size = P.get("bark_size", 1024)
    plan.plen_max = max([b.plen[-1] for b in brs] + [x[1] for x in cl])
    for b, (mat, kind, sides, step) in zip(brs, meta):
        plan.branches.append((b, mat, sides, kind, step))
    nf = nl.ellipsoid_normal(C, rad, up_bias=P.get("n_up", 0.25))
    for c, pl, ph in cl:
        out = unit((c - C) / rad ** 2 * rad.max())
        clump(plan.cards, c, P["clump_R"], P["cards_per"], P["pal"], rng, nf, out + np.array([0, 0, P.get("hang", 0.0)]),
              P["card"], nl.sway_of(pl, plan.plen_max), ph, up=P.get("card_up", 0.2), shell=P.get("shell_k", 0.65))
    # No card may dip under the ground (low bushes, the oak's lowest clumps).
    for v in plan.cards.v:
        mz = v[:, 2].min()
        if mz < 0.02:
            v[:, 2] += 0.02 - mz
    return plan


OAK = dict(trunk_h=2.3, trunk_n=5, trunk_r=(0.36, 0.26), flare=1.4, crown_z=4.75, radii=(2.4, 2.2, 3.15),
           n_limbs=5, limb_from=(0.7, 1.0), limb_aim_z=(-0.1, 0.65), limb_reach=0.7, limb_r0=0.2, limb_r1=0.05, limb_n=7,
           n_clumps=52, shell=(0.5, 0.95), clump_R=0.7, cards_per=7, card=1.25, twig_r0=0.07, min_dz=-0.85,
           pal=[("oak_rust", 0.45), ("oak_gold", 0.3), ("oak_green", 0.25)],
           mats=[("bark_oak", "oak", 8, 0.5), ("bark_oak", "oak", 6, 0.5), ("bark_oak", "oak", 4, 0.5)])
BIRCH = dict(trunk_h=5.2, trunk_n=10, trunk_r=(0.16, 0.035), flare=1.35, leader=True, crown_z=3.6, radii=(1.6, 1.5, 2.3),
             n_limbs=8, limb_from=(0.3, 0.75), limb_aim_z=(-0.5, 0.6), limb_reach=0.85, limb_r0=0.05, limb_r1=0.012,
             limb_n=5, limb_up=1.0, n_clumps=47, shell=(0.55, 0.92), clump_R=0.45, cards_per=6, card=0.9, twig_r0=0.022,
             hang=-0.45, card_up=-0.15, min_dz=-0.88, trunk_wander=0.025,
             pal=[("birch_gold", 0.65), ("birch_lime", 0.35)],
             mats=[("bark_birch", "birch", 8, 0.55), ("bark_birch_twig", "birch_twig", 5, 0.4),
                   ("bark_birch_twig", "birch_twig", 3, 0.4)])
BUSH_A = dict(trunk_h=0, crown_z=0.36, radii=(0.7, 0.72, 0.3), n_limbs=7, limb_aim_z=(-0.2, 0.5), limb_reach=0.75,
              limb_r0=0.028, limb_r1=0.008, limb_n=3, n_clumps=30, shell=(0.45, 0.85), clump_R=0.28, cards_per=5,
              card=0.42, twig_r0=0.014, twig_min=0.25, bark_size=512, min_dz=-0.5, n_up=0.4, card_up=0.3,
              pal=[("bush_brown", 0.65), ("bush_red", 0.35)],
              mats=[("bark_bush", "bush", 4, 0.3), ("bark_bush", "bush", 4, 0.3), ("bark_bush", "bush", 3, 0.3)])
BUSH_B = dict(trunk_h=0, crown_z=0.6, radii=(1.1, 0.98, 0.5), n_limbs=9, limb_aim_z=(-0.2, 0.55), limb_reach=0.75,
              limb_r0=0.035, limb_r1=0.009, limb_n=3, n_clumps=40, shell=(0.45, 0.85), clump_R=0.38, cards_per=6,
              card=0.66, twig_r0=0.016, twig_min=0.3, bark_size=512, min_dz=-0.5, n_up=0.4, card_up=0.3,
              pal=[("bush_red", 0.6), ("bush_brown", 0.25), ("oak_green", 0.15)],
              mats=[("bark_bush", "bush", 4, 0.3), ("bark_bush", "bush", 4, 0.3), ("bark_bush", "bush", 3, 0.3)])


def oak(s):
    return crown_plant(s, 11, OAK)


def birch(s):
    return crown_plant(s, 23, BIRCH)


def bush_a(s):
    return crown_plant(s, 51, BUSH_A)


def bush_b(s):
    return crown_plant(s, 67, BUSH_B)


def pine(s, seed=37):
    rng = np.random.default_rng(seed)
    brs, par, meta = [], [], []
    H = 6.7
    pts, r = grow((0, 0, 0), (0.0, 0.02, 1), H, 12, rng, wander=0.02, r0=0.2, r1=0.03)
    r[0] = 0.28
    brs.append(Branch(pts, r, 0, 0.0)); par.append(None); meta.append(("bark_pine", "pine", 8, 0.55))
    whorls = []
    for wi, h in enumerate(np.arange(1.0, 6.25, 0.5)):
        f = h / H
        p, d, rr, _ = brs[0].at(f)
        n = 5
        a0 = rng.uniform(0, 2 * math.pi)
        for k in range(n):
            az = a0 + k * 2 * math.pi / n + rng.uniform(-0.3, 0.3)
            el = math.radians(rng.uniform(-6, 10))
            L = (0.25 + 1.85 * ((H - 0.1 - h) / (H - 1.1)) ** 0.9) * rng.uniform(0.85, 1.1)
            pts, r = grow(p, dir_from(az, el), L, 4, rng, wander=0.06, gravity=0.25, tip_up=0.35,
                          r0=0.015 + 0.03 * L / 2, r1=0.008)
            brs.append(Branch(pts, r, 1, rng.random())); par.append((0, f)); meta.append(("bark_pine_twig", "pine_twig", 3, 0.5))
            whorls.append(len(brs) - 1)
    for b in brs:
        b.pts = b.pts * np.asarray(s)
    with_plen(brs, par)
    plan = Plan(); plan.plen_max = max(b.plen[-1] for b in brs)
    for b, (mat, kind, sides, step) in zip(brs, meta):
        plan.branches.append((b, mat, sides, kind, step))
    top = brs[0].pts[-1]
    def nf(p):
        q = np.asarray(p, float)
        hz = np.array([q[0], q[1], 0.0])
        hn = np.linalg.norm(hz)
        hz = hz / hn if hn > 1e-6 else np.zeros(3)
        return unit(hz * 0.8 + np.array([0, 0, 0.75]))
    pal = [("pine_a", 0.5), ("pine_b", 0.5)]
    cards = plan.cards
    for bi in whorls:
        b = brs[bi]
        L = b.plen[-1] - b.plen[0]
        n = max(1, int(math.ceil(L / 0.38)))
        side_ax = unit(np.cross(b.at(0.5)[1], [0, 0, 1]))
        for k in range(n):
            f0 = 0.04 + 0.96 * k / n
            p, d, _, pl = b.at(f0)
            rest = L * (1 - f0)
            sw = nl.sway_of(pl, plan.plen_max)
            for roll in (rng.uniform(-0.25, 0.25), rng.choice([-1, 1]) * rng.uniform(0.5, 0.8)):
                # Sprays lying along the branch, flat or rolled to one side: they read from above as layered
                # shelves, the pine's look from the game camera, and the rolled ones give side views body.
                nh = unit(np.array([0, 0, 1.0]) * math.cos(roll) + side_ax * math.sin(roll) + rng.normal(0, 0.12, 3))
                w = rng.uniform(0.9, 1.15)
                h = min(rest + 0.35, 1.05) * rng.uniform(0.9, 1.0)
                cards.card(p - d * 0.08, unit(d + np.array([0, 0, 0.1])), nh, w, h, pick(rng, pal), fold=0.12,
                           droop=0.08, sway0=sw, sway1=min(1, sw + 0.2), phase=b.phase, normal_fn=nf,
                           flip_u=rng.random() < 0.5)
    # The leader: crossed upright sprays over the top metre and a half.
    for zoff, sz in ((0.75, 0.95), (1.45, 0.9)):
        for k in range(3):
            a = k * math.pi / 3 + zoff
            cards.card(top - np.array([0, 0, zoff]), (0, 0, 1), (math.cos(a), math.sin(a), 0), 0.75, sz, "pine_a",
                       fold=0.1, sway0=0.7, sway1=1.0, phase=0.3, normal_fn=nf)
    return plan


# ======================================================================================================================
# Clumps (cards only)
# ======================================================================================================================

def _clump_normal(c):
    def f(p):
        q = np.asarray(p, float) - np.asarray(c)
        q[2] = 0
        return unit(q * 0.6 + np.array([0, 0, 1.0]))
    return f


def tufts(s, seed, n_tufts, per, pal, w_range, h_range, spread, rows=2, droop=0.08, lean=0.25):
    rng = np.random.default_rng(seed)
    plan = Plan()
    nf = _clump_normal((0, 0, 0))
    for i in range(n_tufts):
        a = rng.uniform(0, 2 * math.pi); rr = spread * math.sqrt(rng.uniform(0.0, 1.0)) if i else 0.0
        c = np.array([math.cos(a) * rr * s[0], math.sin(a) * rr * s[1], 0.0])
        a0 = rng.uniform(0, math.pi)
        out = unit(np.array([c[0], c[1], 0]) + rng.normal(0, 0.05, 3) * np.array([1, 1, 0]))
        for k in range(per):
            az = a0 + k * math.pi / per
            nh = np.array([math.cos(az), math.sin(az), 0.0])
            up = unit(np.array([0, 0, 1.0]) + out * lean * rng.uniform(0.5, 1.2))
            w = rng.uniform(*w_range); h = rng.uniform(*h_range) * s[2]
            plan.cards.card(c, up, nh, w, h, pick(rng, pal), fold=0.05, rows=rows, droop=droop * rng.choice([-1, 1]),
                            sway0=0.0, sway1=1.0, phase=rng.random(), normal_fn=nf, flip_u=rng.random() < 0.5, ground=True)
    return plan


def grass_patch(s):
    return tufts(s, 71, 10, 3, [("grass_dry", 0.55), ("grass_olive", 0.45)], (0.5, 0.62), (0.5, 0.56), 0.42)


def flower_patch(s):
    return tufts(s, 73, 10, 3, [("flowers", 0.45), ("grass_olive", 0.3), ("grass_dry", 0.25)], (0.5, 0.62),
                 (0.5, 0.56), 0.42)


def fern_clump(s, seed=79):
    rng = np.random.default_rng(seed)
    plan = Plan()
    nf = _clump_normal((0, 0, 0))
    pal = [("fern_rust", 0.6), ("fern_olive", 0.4)]
    n = 10
    for k in range(n):
        a = k * 2 * math.pi / n + rng.uniform(-0.25, 0.25)
        out = np.array([math.cos(a), math.sin(a), 0.0])
        inner = k % 3 == 0
        up = unit(out * (0.45 if inner else 0.8) + np.array([0, 0, 1.0 if inner else 0.6]))
        base = out * 0.06 * np.array([s[0], s[1], 0])
        side = np.cross(up, out)
        nh = np.cross(side, up)
        L = rng.uniform(0.62, 0.78) * s[2]
        plan.cards.card(base, up, nh, 0.42, L, pick(rng, pal), fold=0.08, rows=3, droop=-0.22, sway0=0.0, sway1=1.0,
                        phase=rng.random(), normal_fn=nf, flip_u=rng.random() < 0.5, ground=True)
    return plan


def reed_clump(s, seed=83):
    rng = np.random.default_rng(seed)
    plan = Plan()
    nf = _clump_normal((0, 0, 0))
    for k in range(6):
        a = rng.uniform(0, 2 * math.pi); rr = rng.uniform(0, 0.22)
        c = np.array([math.cos(a) * rr * s[0], math.sin(a) * rr * s[1], 0.0])
        az = k * math.pi / 6 + rng.uniform(-0.2, 0.2)
        up = unit(np.array([0, 0, 1.0]) + np.array([c[0], c[1], 0]) * 0.4)
        plan.cards.card(c, up, (math.cos(az), math.sin(az), 0), 0.8, 1.6 * s[2] * rng.uniform(0.92, 1.0), "reed",
                        fold=0.04, rows=3, droop=0.04 * rng.choice([-1, 1]), sway0=0.0, sway1=1.0, phase=rng.random(),
                        normal_fn=nf, flip_u=rng.random() < 0.5)
    for k in range(4):
        az = k * math.pi / 4 + 0.3
        plan.cards.card((0, 0, 0), (0, 0, 1), (math.cos(az), math.sin(az), 0), 0.75, 0.5 * s[2], "grass_olive",
                        fold=0.05, rows=2, droop=0.05, sway0=0.0, sway1=0.35, phase=rng.random(), normal_fn=nf, ground=True)
    return plan


# ======================================================================================================================
# Solid pieces (mk parts, baked)
# ======================================================================================================================

def rock_shape(sub, seed):
    """Big split planes (upper envelope of tilted, almost flat planes) plus, for the high poly, smaller chips."""
    d, f = mk._ico(sub)
    big = mk.facets(d * 1.05 + seed * 0.37, seed, 0.12, 2.4, 0.6) + 0.45 * mk.facets(d * 2.4 + seed, seed + 5, 0.15, 2.2, 0.5)
    det = 0.18 * mk.facets(d * 6.0 + seed, seed + 9, 0.25, 1.8, 0.4) + 0.04 * mk.fbm(d * 26 + seed, seed + 3, 3)
    return d, f, big, det


def rock_parts(target, lowest, seed, sub_lo, squash=(1, 1, 0.7), amp=0.16):
    """A faceted field rock scaled to target (x, y depth, z height above its lowest point)."""
    dh, fh, bh, deth = rock_shape(6, seed)
    dl, fl, bl, _ = rock_shape(sub_lo, seed)
    m, sd = bh.mean(), bh.std() + 1e-9
    sq = np.array(squash, float)
    def shape(d, big, det):
        r = 1 + amp * (big - m) / sd + amp * det / sd
        v = d * r[:, None] * sq
        v[:, 2] = np.where(v[:, 2] < -0.1, -0.1 + (v[:, 2] + 0.1) * 0.35, v[:, 2])   # flatter underside
        return v
    vh = shape(dh, bh, deth); vl = shape(dl, bl, 0.0)
    lo, hi = vl.min(0), vl.max(0)          # the exported (low) mesh matches the old bounds
    sc = np.asarray(target, float) / (hi - lo)
    ctr = (lo + hi) / 2
    zmin = ((vl - ctr) * sc)[:, 2].min()
    vh = (vh - ctr) * sc + np.array([0, 0, lowest - zmin])
    vl = (vl - ctr) * sc + np.array([0, 0, lowest - zmin])
    fl_ = mk._orient(vl, [fl])[0]
    sv = vl[fl_.ravel()]
    sf = [np.arange(len(sv)).reshape(-1, 3)]
    off = mk.rng(seed + 999).uniform(-50, 50, 3)
    return mk.Part("fieldstone", sv, sf, None, vh, mk._orient(vh, [fh]), vh * 0.6 + off, 180.0)


def rock_wear(P, N):
    """R damp at the foot (fading out by 0.35 m), B moss on tops and north (-y) faces, in patches."""
    out = np.zeros((len(P), 4)); out[:, 3] = 1
    z = P[:, 2]
    nz = np.clip(N[:, 2], 0, 1); north = np.clip(-N[:, 1], 0, 1)
    br = mk.fbm(P * 1.8 + 3.1, 7, 3)
    patch = mk.smooth(mk.fbm(P * 3.5 + 1.7, 11, 3), -0.15, 0.25)
    damp = (1 - mk.smooth(z, 0.02, 0.35)) * np.clip(0.75 + 0.5 * br, 0, 1)
    moss = np.clip(nz ** 1.6 * 0.8 + north * 0.5 * (0.4 + 0.6 * mk.smooth(z, 0.1, 0.6)), 0, 1)
    moss = np.clip(moss * patch * 1.2, 0, 1) * mk.smooth(z, 0.05, 0.25)
    out[:, 0] = damp; out[:, 2] = moss
    return out


def mk_rock(name):
    T = {"rock_a": ((1.01, 0.99, 0.57), -0.05, 3, 3, (1, 1, 0.62)),
         "rock_b": ((1.64, 1.55, 0.76), -0.08, 5, 4, (1, 1, 0.5)),
         "rock_c": ((0.76, 0.71, 0.77), -0.04, 7, 3, (1, 1, 0.95)),
         "boulder": ((3.10, 2.91, 2.30), -0.17, 13, 4, (1.1, 1, 0.8))}
    tgt, low, seed, sub, sq = T[name]
    return [rock_parts(tgt, low, seed, sub, sq)]


def log_parts():
    L, r, zc = 3.0, 0.29, 0.275
    rng = mk.rng(5)
    xs = np.linspace(0, L, 9)
    path = np.stack([xs, rng.uniform(-0.01, 0.01, 9), zc + 0.015 * np.sin(np.pi * xs / L)], 1)
    path[0, 1:] = (0, zc); path[-1, 1:] = (0, zc)
    radii = r * (1 - 0.06 * xs / L) * (1 + rng.uniform(-0.03, 0.03, 9))
    b = Branch(path, radii, 0, 0.0)
    parts = [nl.branch_part("bark_oak", b, 10, "oak", 3, res=0.015, lo_step=0.4)]
    parts += end_cap(path[0], (-1, 0, 0), radii[0], 7)
    parts += end_cap(path[-1], (1, 0, 0), radii[-1], 8)
    # Two broken-off branch stubs.
    for x, ang, rr in ((0.9, 0.6, 0.06), (2.1, -1.1, 0.05)):
        p0 = np.array([x, math.sin(ang) * 0.12, zc + math.cos(ang) * 0.12])
        d = np.array([0.35, math.sin(ang), math.cos(ang)]); d = d / np.linalg.norm(d)
        pts = np.array([p0, p0 + d * 0.1, p0 + d * 0.19])
        sb = Branch(pts, [rr, rr * 0.9, rr * 0.8], 1, 0.0)
        parts.append(nl.branch_part("bark_oak", sb, 6, "oak", 11, res=0.01, lo_step=0.12))
        parts += end_cap(pts[-1], d, rr * 0.8, 12, one=True)
    return parts


def end_cap(c, n, r, seed, one=True):
    """A flat disc of end grain facing n (low: a 12-gon fan; high: a dense polar grid with checks)."""
    n = unit(n); a = unit(np.cross(n, [0.3, 0.5, 0.8])); b = np.cross(n, a)
    def ring(nr, ns, rmax):
        rs = np.linspace(0, rmax, nr); ang = np.linspace(0, 2 * math.pi, ns + 1)
        R, A = np.meshgrid(rs, ang, indexing="ij")
        return R, A
    out = {}
    for tag, nr, ns in (("l", 2, 12), ("h", 60, 160)):
        R, A = ring(nr, ns, r * 0.985)
        loc = np.stack([R * np.cos(A), R * np.sin(A)], -1)
        dent = 0.0 if tag == "l" else (-0.004 * (R / r) ** 2 + 0.002 * mk.fbm(np.stack([loc[..., 0] * 30, loc[..., 1] * 30, np.zeros_like(R)], -1).reshape(-1, 3), seed, 3).reshape(R.shape))
        P = np.asarray(c) + loc[..., 0, None] * a + loc[..., 1, None] * b + np.asarray(n) * (dent if np.ndim(dent) == 0 else dent[..., None])
        out[tag] = (P, loc)
    Pl, ll = out["l"]; Ph, lh = out["h"]
    gl = np.concatenate([np.zeros(Pl.shape[:2] + (1,)), ll], -1)
    gh = np.concatenate([np.full(Ph.shape[:2] + (1,), seed * 3.0), lh], -1)
    part = mk.height_part("endgrain", Pl, Ph, ll + 10, gh, flip=False, sharp=40.0)
    part.lf = _face_dir(part.lv, part.lf, n)
    part.hf = _face_dir(part.hv, part.hf, n)
    return [part]


def _face_dir(v, fblocks, n):
    """Flips a block of faces if most of them face away from n."""
    out = []
    for f in fblocks:
        k = f.shape[1]          # Newell normal: robust when two corners of a quad meet at a fan centre
        fn = sum(np.cross(v[f[:, i]], v[f[:, (i + 1) % k]]) for i in range(k))
        out.append(f if (fn @ np.asarray(n, float)).sum() >= 0 else f[:, ::-1])
    return out


def stump_parts():
    # The bole: a short tube with a flared foot, sawn top at 0.5 m.
    zs = np.array([-0.02, 0.06, 0.14, 0.26, 0.37, 0.47])
    rs = np.array([0.40, 0.36, 0.32, 0.30, 0.29, 0.28])
    path = np.stack([np.zeros(6) + 0.03, np.zeros(6), zs], 1)
    b = Branch(path, rs, 0, 0.0)
    parts = [nl.branch_part("bark_oak", b, 12, "oak", 21, res=0.012, lo_step=0.12)]
    parts += end_cap(path[-1], (0, 0, 1), rs[-1], 22)
    # Roots running out and down into the ground.
    rng = mk.rng(4)
    for k, (az, L) in enumerate(((0.1, 0.33), (1.6, 0.37), (2.9, 0.29), (4.4, 0.35))):
        d0 = np.array([math.cos(az), math.sin(az), 0.0])
        p0 = np.array([0.03, 0, 0.16]) + d0 * 0.18
        pts = np.array([p0, p0 + d0 * L * 0.5 + [0, 0, -0.08], p0 + d0 * L + [0, 0, -0.15]])
        rb = Branch(pts, [0.11, 0.08, 0.045], 1, 0.0)
        parts.append(nl.branch_part("bark_oak", rb, 7, "oak", 30 + k, res=0.012, lo_step=0.2))
    return parts


def puddle_parts():
    rx, ry = 1.0, 0.7
    def grid(nr, ns):
        rs = np.linspace(0.02, 1.0, nr); a = np.linspace(0, 2 * math.pi, ns + 1)
        R, A = np.meshgrid(rs, a, indexing="ij")
        x = R * np.cos(A) * rx; y = R * np.sin(A) * ry
        wob = 1 + 0.06 * np.sin(3 * A + 1) + 0.04 * np.sin(5 * A + 2)
        x = x * wob; y = y * wob
        return R, A, x, y
    def height(R, x, y, hi):
        z = np.where(R < 0.6, 0.012, 0.012 + 0.03 * np.sin(np.clip((R - 0.6) / 0.4, 0, 1) * np.pi) ** 1.5)
        z = np.where(R > 0.97, 0.0, z)
        if hi:
            n = mk.fbm(np.stack([x * 6, y * 6, np.zeros_like(x)], -1).reshape(-1, 3), 3, 4).reshape(x.shape)
            z = z + np.where(R < 0.6, 0.0, 0.008 * n * np.sin(np.clip((R - 0.6) / 0.4, 0, 1) * np.pi))
        return z
    R, A, x, y = grid(6, 24)
    lo = np.stack([x, y, height(R, x, y, False)], -1)
    Rh, Ah, xh, yh = grid(160, 480)
    hi = np.stack([xh, yh, height(Rh, xh, yh, True)], -1)
    gh = np.stack([xh / rx, yh / ry, np.zeros_like(xh)], -1)
    p = mk.height_part("puddle", lo, hi, np.stack([x, y], -1), gh, flip=False, sharp=60.0)
    p.lf = _face_dir(p.lv, p.lf, (0, 0, 1)); p.hf = _face_dir(p.hv, p.hf, (0, 0, 1))
    return [p]


FOLIAGE = {"tree_a": birch, "tree_b": oak, "tree_c": pine, "bush_a": bush_a, "bush_b": bush_b}
CLUMPS = {"grass_patch": grass_patch, "flower_patch": flower_patch, "fern_clump": fern_clump, "reed_clump": reed_clump}
SOLID = {"rock_a": lambda: mk_rock("rock_a"), "rock_b": lambda: mk_rock("rock_b"), "rock_c": lambda: mk_rock("rock_c"),
         "boulder": lambda: mk_rock("boulder"), "log": log_parts, "stump": stump_parts, "mud_puddle": puddle_parts}
NEW_SIZES = {"fern_clump": (1.30, 0.70, 1.30), "reed_clump": (1.10, 1.70, 1.00)}   # Unity order x, y tall, z deep
