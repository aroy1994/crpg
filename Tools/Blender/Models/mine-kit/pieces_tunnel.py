"""Sheet A: tunnel cells. A cell is 4 m square with a 3.0 x 2.8 m passage; ports sit at the middle of the cell edges.
Walls are chisel-cut rock (tilted beds, ledges, flat pick-cut facets), not laid stone, as NOTES.md asks."""
from common import *
from common import _h1


def fillet(pts, r, n=6):
    pts = [np.array(p, float) for p in pts]
    out = [pts[0]]
    for i in range(1, len(pts) - 1):
        a, b, c = pts[i - 1], pts[i], pts[i + 1]
        d1 = a - b; l1 = np.linalg.norm(d1); d2 = c - b; l2 = np.linalg.norm(d2)
        rr = min(r, l1 * 0.48, l2 * 0.48)
        p1 = b + d1 / l1 * rr; p2 = b + d2 / l2 * rr
        for t in np.linspace(0, 1, n):
            out.append((1 - t) ** 2 * p1 + 2 * t * (1 - t) * b + t * t * p2)
    out.append(pts[-1])
    return np.array(out)


def port_prof(v):
    """The wall's shape at a port. Every port in the kit uses it, so any two cells meet without a step."""
    q = np.stack([v * 1.7, np.zeros_like(v), np.zeros_like(v)], 1)
    return 0.05 * mk.fbm(q + 31.7, 777, 3) + 0.08 * (1 - mk.smooth(v, 0, 0.4)) ** 2


WALL_TOP = 2.86


def wall_d(s, v, L, seed, fine, bulge=0.0):
    """How far the rock face stands in from the wall line. Hewn rock, not masonry: big uneven chunks split off along
    no grid at all, their faces scalloped by pick work that runs down and across the wall."""
    o = seed * 5.3
    q0 = np.stack([s / 1.7 + o, v / 1.5, np.zeros_like(s)], 1)
    ws = s + 0.30 * mk.fbm(q0, seed, 2); wv = v + 0.24 * mk.fbm(q0 + 9.1, seed + 1, 2)
    Q = lambda a, b, sh=0.0: np.stack([(ws + sh * wv) / a + o, wv / b + o * 0.37, np.zeros_like(s)], 1)
    d = mk.facets(Q(1.25, 0.85, 0.35), seed + 2, k=0.55, tilt=1.2, hamp=0.9) * 0.29
    d = d + mk.fbm(Q(2.2, 2.9), seed + 3, 2) * 0.07
    if fine:
        d = d + mk.facets(Q(0.42, 0.30, -0.5), seed + 4, k=0.8, tilt=1.0, hamp=0.7, concave=True) * 0.11
        d = d + mk.facets(Q(0.10, 0.17, 0.6), seed + 5, k=0.9, tilt=0.9, hamp=0.5, concave=True) * 0.016
        d = d + mk.fbm(Q(0.05, 0.05), seed + 9, 3) * 0.005
    else:
        d = d + mk.facets(Q(0.42, 0.30, -0.5), seed + 4, k=0.8, tilt=1.0, hamp=0.7, concave=True) * 0.04 - 0.012
    d = d + 0.10 * (1 - mk.smooth(v, 0, 0.45)) ** 2
    e = np.minimum(s, L - s)
    w = mk.smooth(e, 0.0, 0.55)
    pp = port_prof(v)
    return pp + w * (d - pp) + bulge * mk.smooth(e, 0, 0.3) * (1 - 0.3 * v / 2.8)


def wall(plan, outer, seed, z0=lambda x, y: 0 * x, r=0.5, bulge=0.0, lo_step=0.22, lo_rows=13):
    """One run of rock wall: face, broken top and plain back, as a single surface. The passage is on the plan's left."""
    out = {}
    plan_f = fillet(plan, r)
    L = mk._plen(plan_f)[-1]
    one_pt = len(outer) == 1
    for tag, step, nv, fine in (("l", lo_step, lo_rows, False), ("h", 0.02, int(2.9 / 0.02), True)):
        p = mk.resample(plan_f, step)
        n = len(p)
        s = mk._plen(p)
        t = np.gradient(p, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True)
        nin = np.stack([-t[:, 1], t[:, 0]], 1)
        e = np.minimum(s, L - s)
        H = WALL_TOP + (0.3 * mk.fbm(np.stack([s / 0.7 + seed, 0 * s, 0 * s], 1), seed + 11, 3) - 0.08) * mk.smooth(e, 0, 0.5)
        vr = np.linspace(0, 1, nv)
        Vv = -0.08 + (H[:, None] + 0.08) * vr[None, :]
        S = np.broadcast_to(s[:, None], Vv.shape)
        d = wall_d(S.ravel(), Vv.ravel(), L, seed, fine, bulge).reshape(Vv.shape)
        base = z0(p[:, 0], p[:, 1])
        X = p[:, None, 0] + nin[:, None, 0] * d; Y = p[:, None, 1] + nin[:, None, 1] * d
        Z = base[:, None] + Vv
        face = np.stack([X, Y, Z], 2)
        if one_pt:
            op = np.broadcast_to(np.array(outer[0], float)[None, :], (n, 2)).copy()
        else:
            o = np.array(outer, float)
            so = mk._plen(o); tt = s / s[-1] * so[-1]
            op = np.stack([np.interp(tt, so, o[:, 0]), np.interp(tt, so, o[:, 1])], 1)
        top = face[:, -1, :]
        zo = z0(op[:, 0], op[:, 1]) + WALL_TOP - 0.04
        rows = [face]
        ncap = 2 if tag == "l" else 24
        for k in range(1, ncap + 1):
            a = k / ncap
            xy = top[:, :2] * (1 - a) + op * a
            q = np.stack([xy[:, 0], xy[:, 1], 0 * s], 1)
            bump = 0.11 * math.sin(math.pi * a) * (0.6 + mk.fbm(q / 0.5 + seed, seed + 20, 3))
            if fine:
                bump = bump + mk.worley(q / 0.16 + seed, seed + 21)[3] * 0.03 * math.sin(math.pi * a)
            z = top[:, 2] * (1 - a) + zo * a + bump * mk.smooth(e, 0, 0.3)
            rows.append(np.stack([xy[:, 0], xy[:, 1], z], 1)[:, None, :])
        capw = float(np.linalg.norm(top[:, :2] - op, axis=1).mean())
        uvv = [Vv] + [H[:, None] + capw * k / ncap for k in range(1, ncap + 1)]
        if not one_pt:
            nb = 2 if tag == "l" else 30
            zb = z0(op[:, 0], op[:, 1]) - 0.08
            for k in range(1, nb + 1):
                a = k / nb
                rows.append(np.stack([op[:, 0], op[:, 1], zo * (1 - a) + zb * a], 1)[:, None, :])
                uvv.append(H[:, None] + capw + 2.9 * 0.3 * a)
        G = np.concatenate(rows, axis=1)
        UV = np.stack([np.broadcast_to(s[:, None], G.shape[:2]), np.concatenate(uvv, axis=1)], 2)
        out[tag] = (G, UV)
    return height_part("rock", out["l"][0], out["h"][0], out["l"][1])


def floor(bank, seed, xr=(-1.75, 1.75), rise=0.0, lo_step=0.25):
    """Trodden earth, banked up against the walls. It flattens to one fixed profile at every port."""
    out = {}
    for tag, step in (("l", lo_step), ("h", 0.02)):
        xs = np.linspace(xr[0], xr[1], int(round((xr[1] - xr[0]) / step)) + 1)
        ys = np.linspace(-2, 2, int(round(4 / step)) + 1)
        X, Y = np.meshgrid(xs, ys, indexing="ij")
        q = np.stack([X.ravel(), Y.ravel(), np.zeros(X.size)], 1)
        w = mk.smooth(2 - np.maximum(np.abs(X), np.abs(Y)), 0, 0.45).ravel()
        z = bank(X.ravel(), Y.ravel()) * 0.08
        nz = mk.fbm(q / 0.9 + seed, seed, 3) * 0.04 + mk.fbm(q / 0.28 + seed, seed + 1, 2) * 0.012
        if tag == "h":
            nz = nz + mk.fbm(q / 0.07 + seed, seed + 2, 3) * 0.005
        z = z + nz * w + rise * (Y.ravel() + 2) / 4
        out[tag] = (np.stack([X, Y, z.reshape(X.shape)], 2), np.stack([X, Y], 2))
    parts = [height_part("mud", out["l"][0], out["h"][0], out["l"][1], flip=True, uvscale=0.8)]
    # Stones trodden into the floor: baked only.
    r = rng(seed + 77)
    for k in range(46):
        x = r.uniform(xr[0] + 0.1, xr[1] - 0.1); y = r.uniform(-1.9, 1.9)
        rad = r.uniform(0.015, 0.05) * (1.6 if k < 6 else 1.0)
        z = float(bank(np.array([x]), np.array([y]))[0]) * 0.08 + rise * (y + 2) / 4 + rad * 0.15
        parts.append(lump("rock", rad, seed * 7 + k, squash=(1, r.uniform(0.7, 1), 0.6), sub_hi=4).rot(r.uniform(0, 360)).move(x, y, z).high_only())
    return parts


def _b(v):
    return mk.smooth(v, 1.2, 1.62)


BANK = {
    "straight": lambda x, y: _b(np.abs(x)),
    "cross": lambda x, y: _b(np.minimum(np.abs(x), np.abs(y))),
    "tee": lambda x, y: np.maximum(_b(np.minimum(np.abs(x), np.abs(y))), _b(y)),
    "corner": lambda x, y: np.maximum.reduce([_b(np.minimum(np.abs(x), np.abs(y))), _b(y), _b(-x)]),
    "dead": lambda x, y: np.maximum(_b(np.abs(x)), mk.smooth(y, 0.8, 1.3)),
}


def pillar(which, seed):
    """A corner of rock between two ports: SE, SW, NW or NE."""
    plan = {"SE": [(1.5, -2), (1.5, -1.5), (2, -1.5)], "SW": [(-2, -1.5), (-1.5, -1.5), (-1.5, -2)],
            "NW": [(-1.5, 2), (-1.5, 1.5), (-2, 1.5)], "NE": [(2, 1.5), (1.5, 1.5), (1.5, 2)]}[which]
    outer = {"SE": [(2, -2)], "SW": [(-2, -2)], "NW": [(-2, 2)], "NE": [(2, 2)]}[which]
    return wall(plan, outer, seed, r=0.22, bulge=0.07, lo_step=0.2)


def rubble(n, seed, cx, cy, spread, rmin=0.08, rmax=0.22, z=0.0, mat="rock"):
    r = rng(seed)
    out = []
    for k in range(n):
        rad = r.uniform(rmin, rmax)
        a = r.uniform(0, 6.283); dd = abs(r.normal(0, spread * 0.5))
        p = lump(mat, rad, seed * 13 + k, squash=(1, r.uniform(0.7, 1.0), r.uniform(0.55, 0.8)), sub_lo=2 if rad > 0.13 else 1,
                 sub_hi=6 if rad > 0.13 else 5)
        p.rot(r.uniform(0, 360), "Z").move(cx + math.cos(a) * dd, cy + math.sin(a) * dd, z + rad * 0.42)
        out.append(p)
    return out


TUNNEL = dict(size=2048, cage=0.14, ray=0.34, ground_ao=False, interior=True, bake_kw=dict(ao_strength=0.5, edge=0.2, cavity=0.5))


@piece("mine_tunnel_straight", **TUNNEL)
def tunnel_straight(seed=11):
    return [wall([(-1.5, 2), (-1.5, -2)], [(-2, 2), (-2, -2)], seed), wall([(1.5, -2), (1.5, 2)], [(2, -2), (2, 2)], seed + 1),
            *floor(BANK["straight"], seed)] + rubble(3, seed, -1.2, 0.6, 0.3, 0.06, 0.13)


@piece("mine_tunnel_straight_timbered", **TUNNEL)
def tunnel_timbered():
    return tunnel_straight(seed=21) + door_frame(y=-1.0, seed=5) + door_frame(y=1.0, seed=6)


@piece("mine_tunnel_corner", **TUNNEL)
def tunnel_corner(seed=31):
    return [wall([(2, 1.5), (-1.5, 1.5), (-1.5, -2)], [(2, 2), (-2, 2), (-2, -2)], seed, r=0.7), pillar("SE", seed + 1),
            *floor(BANK["corner"], seed, xr=(-2, 2))] + rubble(4, seed, -1.1, 1.1, 0.35, 0.07, 0.16)


@piece("mine_tunnel_tee", **TUNNEL)
def tunnel_tee(seed=41):
    return [wall([(2, 1.5), (-2, 1.5)], [(2, 2), (-2, 2)], seed), pillar("SE", seed + 1), pillar("SW", seed + 2),
            *floor(BANK["tee"], seed, xr=(-2, 2))] + rubble(3, seed, 0.9, 1.25, 0.3, 0.06, 0.13)


@piece("mine_tunnel_crossing", **TUNNEL)
def tunnel_crossing(seed=51):
    return [pillar("SE", seed), pillar("SW", seed + 1), pillar("NW", seed + 2), pillar("NE", seed + 3),
            *floor(BANK["cross"], seed, xr=(-2, 2))]


@piece("mine_tunnel_dead_end", **TUNNEL)
def tunnel_dead_end(seed=61):
    return [wall([(1.5, -2), (1.5, 1.4), (-1.5, 1.4), (-1.5, -2)], [(2, -2), (2, 2), (-2, 2), (-2, -2)], seed, r=0.75),
            *floor(BANK["dead"], seed)] + rubble(9, seed, 0.3, 0.95, 0.55, 0.08, 0.24) + rubble(5, seed + 1, -0.7, 0.7, 0.4, 0.05, 0.1)


@piece("mine_tunnel_ramp", **TUNNEL)
def tunnel_ramp(seed=71):
    z0 = lambda x, y: 1.0 * (y + 2) / 4
    return [wall([(-1.5, 2), (-1.5, -2)], [(-2, 2), (-2, -2)], seed, z0=z0), wall([(1.5, -2), (1.5, 2)], [(2, -2), (2, 2)], seed + 1, z0=z0),
            *floor(BANK["straight"], seed, rise=1.0)]


def roof(kind, seed):
    """The rock over a cell, as its own piece so the game can hide it: vaulted underside, rough top."""
    out = {}
    vault = lambda u: np.clip((1.5 - np.abs(u)) * 0.95, 0, 0.5)
    for tag, step in (("l", 0.33), ("h", 0.02)):
        xs = np.linspace(-2, 2, int(round(4 / step)) + 1)
        X, Y = np.meshgrid(xs, xs, indexing="ij")
        x, y = X.ravel(), Y.ravel()
        q = np.stack([x, y, np.zeros(x.size)], 1)
        z = vault(x) if kind == "straight" else np.maximum(vault(x), vault(y))
        w = mk.smooth(2 - np.maximum(np.abs(x), np.abs(y)), 0, 0.45)
        qw = q + 0.3 * np.stack([mk.fbm(q / 1.6 + seed, seed + 3, 2), mk.fbm(q / 1.6 + seed + 7.7, seed + 4, 2), 0 * x], 1)
        nz = mk.facets(qw / np.array([1.3, 0.9, 1.0]) + seed, seed, k=0.55, tilt=1.2, hamp=0.9) * 0.2 + mk.fbm(q / 1.4 + seed, seed + 1, 2) * 0.07
        if tag == "h":
            nz = nz + mk.facets(qw / np.array([0.4, 0.3, 1.0]) + seed, seed + 2, k=0.8, concave=True) * 0.08 + mk.facets(qw / np.array([0.11, 0.16, 1.0]) + seed, seed + 6, k=0.9, concave=True) * 0.016
        z = 2.8 + z + nz * w * (0.35 + 0.65 * (z > 0.02))
        out[tag] = (np.stack([X, Y, z.reshape(X.shape)], 2), np.stack([X, Y], 2))
    parts = [height_part("rock", out["l"][0], out["h"][0], out["l"][1])]
    top = {}
    for tag, step in (("l", 1.0), ("h", 0.04)):
        xs = np.linspace(-2, 2, int(round(4 / step)) + 1)
        X, Y = np.meshgrid(xs, xs, indexing="ij")
        q = np.stack([X.ravel(), Y.ravel(), np.zeros(X.size)], 1)
        w = mk.smooth(2 - np.maximum(np.abs(X), np.abs(Y)), 0, 0.5).ravel()
        nz = mk.fbm(q / 1.2 + seed, seed + 5, 3) * 0.12
        if tag == "h":
            nz = nz + mk.facets(q / np.array([1.1, 0.8, 1.0]) + seed, seed + 6, k=0.6, tilt=1.2, hamp=0.8) * 0.12 + mk.fbm(q / 0.15 + seed, seed + 8, 3) * 0.012
        z = 3.7 + nz * w
        top[tag] = (np.stack([X, Y, z.reshape(X.shape)], 2), np.stack([X + 4.2, Y], 2))
    parts.append(height_part("rock", top["l"][0], top["h"][0], top["l"][1], flip=True, uvscale=0.5))
    return parts


ROOF = dict(size=2048, cage=0.14, ray=0.34, ground_ao=False, views=("34", "under"), bake_kw=dict(ao_strength=0.5, edge=0.2, cavity=0.5))


@piece("mine_tunnel_roof_straight", **ROOF)
def roof_straight():
    return roof("straight", 81)


@piece("mine_tunnel_roof_junction", **ROOF)
def roof_junction():
    return roof("junction", 91)
