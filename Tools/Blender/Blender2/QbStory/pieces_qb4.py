"""QB-4 (Batch 16) story props for the slice's set dressing (docs/systems/batch-16.md QB-4):
 - bunting_span, bunting_tatter: the Wendel's Day bunting on Gate Street (dell-valley.md, from 20 Reaping), red and
   yellow, sodden and torn a month on;
 - black_ribbon: Dorcas's black ribbons, knotted on the new graves' markers, the memorial and the dead men's doors;
 - millstone_broken: the old Dell mill's runner stone, split, left on the old mill site when the mill moved;
 - plank_walk: Gate Street's plank walks, raw boomtown timber trodden into the mud;
 - timber_stack: fresh-sawn planks stickered to dry (the Diggings' raw timber, "still sticky with sap").
Front faces -Y (Unity +Z). Pivots: base centre, except the bunting (the cord's middle at the anchor height) and the
ribbon (the back of its knot). Nothing glows."""
from common import *
from mk import lump, tube_path


def T(**o):
    d = dict(size=1024, cage=0.02, ray=0.06); d.update(o); return d


def _sheet(mat, fn, nu, nv, Nu, Nv, flip=False):
    """A surface from fn(U, V, hi) -> (X, Y, Z) on a low and a high grid; UVs in metres (X, Z)."""
    out = {}
    for tag, a, b in (("l", nu, nv), ("h", Nu, Nv)):
        U, V = np.meshgrid(np.linspace(0, 1, a), np.linspace(0, 1, b), indexing="ij")
        X, Y, Z = fn(U, V, tag == "h")
        out[tag] = (np.stack([X, Y, Z], 2), np.stack([X, Z], 2))
    return mk.height_part(mat, out["l"][0], out["h"][0], out["l"][1], flip=flip, sharp=180.0)


def _cloth(mat, fn, nu, nv, Nu, Nv, t=0.004):
    """Both faces of a thin cloth (it bakes on both sides): the second a thickness behind the first along +Y."""
    def back(U, V, hi):
        X, Y, Z = fn(U, V, hi)
        return X, Y + t, Z
    return [_sheet(mat, fn, nu, nv, Nu, Nv, flip=True), _sheet(mat, back, nu, nv, Nu, Nv, flip=False)]


# ---- bunting ---------------------------------------------------------------------------------------------------------

def _cord_z(x, L, sag):
    return -sag * (1.0 - (2.0 * x / L) ** 2)


def _pennant(mat, xc, zc, w, h, seed, tear=0.0, corner=0.0, curl=0.012):
    """One pennant hanging from the cord at (xc, zc): a triangle w across and h long, limp and wet (a closed thin
    sweep, so both faces are real faces). 'tear' cuts its point off (0..0.6 of its length); 'corner' (degrees) swings
    it on its left top corner, as one that has pulled off the cord at the other."""
    r = rng(seed)
    ph = r.uniform(0, 6.28)
    z0 = -h * (1.0 - tear)
    def wave(x):
        return curl * np.cos((x - xc) / w * np.pi) * 0.6 + 0.003 * np.sin((x - xc) * 40.0 + ph)
    def taper(u):
        return np.maximum(0.04, 1.0 - u * (1.0 - tear) * 0.96)
    p = cloth_strip(mat, xc - w / 2, xc + w / 2, z0, 0.0, t=0.004, wave=wave, taper=taper, seed=seed, nx_lo=4)
    p.move(0, 0, zc)
    if corner:
        p.move(-(xc - w / 2), 0, -zc).rot(-corner, "Y").move(xc - w / 2, 0, zc)
    return [p]


def _bunting(L, sag, seed, every=0.5, w=0.32, h=0.42, missing=(), torn=(), loose=()):
    pts = np.array([(x, 0.0, _cord_z(x, L, sag)) for x in np.linspace(-L / 2, L / 2, 41)])
    parts = [tube_path("rope", pts, 0.006, segs=5, seed=seed, lo_step=L / 10.0)]
    n = int(L / every)
    x0 = -(n - 1) * every / 2
    r = rng(seed + 1)
    for i in range(n):
        if i in missing:
            continue
        x = x0 + i * every
        mat = "bunting_red" if i % 2 == 0 else "bunting_yellow"
        tear = r.uniform(0.25, 0.55) if i in torn else r.uniform(0.0, 0.06)
        parts += _pennant(mat, x, _cord_z(x, L, sag) - 0.004, w * r.uniform(0.94, 1.04), h * r.uniform(0.92, 1.05),
                          seed + 10 + i, tear=tear, corner=r.uniform(55, 75) if i in loose else 0.0)
    return parts


@piece("bunting_span", "qb4", **T(size=1024))
def bunting_span(seed=16000):
    """Wendel's Day bunting strung across Gate Street: an 8 m cord sagging 0.55 m, sixteen pennants red and yellow,
    hanging limp with rain; two torn off, three torn short, one pulled loose and swinging by a corner. Pivot: the
    cord's middle at the height of its ends (x 0, z 0); the ends are at x = -4 and +4. Scale x to fit the gap."""
    return _bunting(8.0, 0.55, seed, missing=(5, 11), torn=(2, 8, 13), loose=(7,))


@piece("bunting_tatter", "qb4", **T(size=512))
def bunting_tatter(seed=16100):
    """The torn end of a string of bunting still nailed to a post or a wall: 1.3 m of cord hanging from the nail with
    three pennants, one torn. Pivot: the nail (z 0), the cord falling toward +x and down."""
    pts = np.array([(0.0, 0.0, 0.0), (0.25, 0.0, -0.2), (0.55, -0.01, -0.5), (0.8, -0.02, -0.85), (0.92, -0.02, -1.15)])
    parts = [tube_path("rope", pts, 0.006, segs=5, seed=seed)]
    for i, (x, z) in enumerate([(0.18, -0.14), (0.5, -0.45), (0.78, -0.82)]):
        parts += _pennant("bunting_red" if i % 2 == 0 else "bunting_yellow", x, z, 0.25, 0.32, seed + 10 + i,
                          tear=0.45 if i == 1 else 0.03, corner=35.0 + i * 8.0)
    parts.append(rod_between("ironw", (0.0, 0.03, 0.0), (0.0, -0.02, 0.0), 0.006, segs=5, seed=seed + 20))
    return parts


# ---- black ribbon ----------------------------------------------------------------------------------------------------

@piece("black_ribbon", "qb4", **T(size=512, cage=0.01, ray=0.03))
def black_ribbon(seed=16200):
    """A mourning bow of black linen with two long tails, as Dorcas Heron ties them on the new graves' markers, the
    memorial's stake and the dead men's doors. 0.24 m across, the tails 0.42 m long. Pivot: the back of the knot (it
    sits against whatever it is tied to, facing -Y)."""
    parts = []
    for s in (-1, 1):
        # a loop: a flattened, pinched lobe of cloth either side of the knot
        parts.append(blob("linen_black", (0.1, 0.03, 0.075), seed + 1 + s, segs=12, lat=7, lumpy=0.008)
                     .rot(s * 12, "Y").move(s * 0.065, -0.02, -0.03))
        # a tail: a strip falling and fanning out a little
        tail = cloth_strip("linen_black", -0.025, 0.025, -0.42, 0.0, t=0.003, seed=seed + 7 + s, nx_lo=3,
                           wave=lambda x, s=s: 0.006 * np.sin(x * 60.0 + s), taper=lambda u: 1.0 + 0.3 * u)
        parts.append(tail.rot(s * 11, "Y").move(s * 0.02, -0.02, -0.01))
    parts.append(blob("linen_black", (0.05, 0.035, 0.05), seed + 5, segs=10, lat=6, lumpy=0.006).move(0, -0.02, 0))
    return parts


# ---- the old mill's runner stone ---------------------------------------------------------------------------------------

def _half_stone(seed, R=0.66, t=0.3, eye=0.12):
    """Half a millstone (the side y < 0 of a split runner), lying on its back face, the dressed grinding face up:
    furrows (harps) run out from the eye, and the split is a rough break across the middle."""
    r = rng(seed)
    parts = []

    def face(U, V, hi):
        a = np.pi + U * np.pi
        rad = eye + V * (R - eye)
        X = rad * np.cos(a); Y = rad * np.sin(a)
        Z = np.full_like(X, t)
        # harps: shallow furrows running out from the eye, each at a slant
        k = 10.0
        lead = (a * k / np.pi + rad * 3.0) % 1.0
        Z = Z - 0.012 * np.clip(1.0 - lead * 3.0, 0, 1) * (V > 0.1)
        # worn smooth toward the rim, chipped at the edge
        Z = Z - 0.02 * V ** 6
        if hi:
            q = np.stack([X.ravel() / 0.04, Y.ravel() / 0.04, np.zeros(X.size)], 1) + seed
            Z = Z + (mk.fbm(q, seed, 3) * 0.004).reshape(X.shape)
        return X, Y, Z
    parts.append(_sheet("millgrit", face, 16, 5, 120, 40, flip=False))
    # the rim: a band round the half circle
    def rim(U, V, hi):
        a = np.pi + U * np.pi
        rad = R + 0.008 * np.sin(a * 23 + seed) * (1 if hi else 0)
        X = rad * np.cos(a); Y = rad * np.sin(a)
        Z = V * (t - 0.02)
        if hi:
            q = np.stack([X.ravel() / 0.03, Z.ravel() / 0.03, np.zeros(X.size)], 1) + seed
            X = X + (mk.fbm(q, seed + 1, 3) * 0.006).reshape(X.shape) * np.cos(a)
        return X, Y, Z
    parts.append(_sheet("millgrit", rim, 16, 3, 140, 18, flip=True))
    # the break: a rough face across the diameter (y = 0), stepped and pitted
    def brk(U, V, hi):
        X = -R + U * 2 * R
        Z = V * t
        inner = np.abs(X) < eye
        Y = 0.02 * np.sin(X * 9.0 + seed) - 0.015 * V
        if hi:
            q = np.stack([X.ravel() / 0.05, Z.ravel() / 0.05, np.zeros(X.size)], 1) + seed
            Y = Y + (mk.fbm(q, seed + 2, 4) * 0.02).reshape(X.shape)
        Y = np.where(inner, -eye * 0.0, Y)
        return X, Y, Z
    parts.append(_sheet("millgrit", brk, 10, 3, 90, 24, flip=False))
    # the underside (lies on the ground; low only to close it)
    def under(U, V, hi):
        a = np.pi + U * np.pi
        rad = eye + V * (R - eye)
        return rad * np.cos(a), rad * np.sin(a), np.zeros_like(U) + 0.001
    parts.append(_sheet("millgrit", under, 8, 3, 16, 4, flip=True))
    # the eye's wall
    def eyewall(U, V, hi):
        a = np.pi + U * np.pi
        return eye * np.cos(a), eye * np.sin(a), V * t
    parts.append(_sheet("millgrit", eyewall, 8, 2, 30, 8, flip=False))
    # lichen in a few patches on the old face
    for i in range(4):
        a = math.pi + r.uniform(0.3, 2.8); d = r.uniform(0.3, 0.58)
        parts.append(lump("lichen", r.uniform(0.04, 0.07), seed=seed + 30 + i, squash=(1, 1, 0.12)).move(d * math.cos(a), d * math.sin(a), t - 0.012))
    return parts


@piece("millstone_broken", "qb4", **T(size=1024, cage=0.03, ray=0.08))
def millstone_broken(seed=16300):
    """The old Dell mill's runner stone, 1.3 m across and 0.3 thick, split in two: one half lying face up in the grass,
    the other propped on edge against it, where they were left when the mill moved out to its race. Pivot: base
    centre of the pair."""
    flat = _half_stone(seed)
    for p in flat:
        p.move(0.0, -0.1, 0.0)
    lean = _half_stone(seed + 50)
    for p in lean:
        p.rot(180, "Z").rot(64, "X").move(0.12, 0.32, 0.0)
    parts = flat + lean
    # a few chips and stones round its foot
    r = rng(seed + 90)
    for i in range(7):
        a = r.uniform(0, 6.28); d = r.uniform(0.7, 1.0)
        parts.append(lump("millgrit", r.uniform(0.03, 0.07), seed=seed + 100 + i, squash=(1, 0.9, 0.6)).move(d * math.cos(a), d * math.sin(a) * 0.8, 0.0))
    return _floor(parts)


def _floor(parts):
    zmin = min(float(np.min(p.lv[:, 2])) for p in parts if p.lv is not None and len(p.lv))
    for p in parts:
        p.move(0, 0, -zmin - 0.01)
    return parts


# ---- Gate Street's plank walk ------------------------------------------------------------------------------------------

@piece("plank_walk", "qb4", **T(size=1024, cage=0.02, ray=0.06))
def plank_walk(seed=16400):
    """A 3 m length of Gate Street's plank walk, 1 m wide: rough-sawn boards nailed across two sleepers laid in the
    mud, raw timber gone grey at the edges, one board split and sunk, mud trodden onto the boards. Runs along x.
    Pivot: base centre."""
    r = rng(seed)
    parts = []
    for y in (-0.36, 0.36):
        parts.append(plank(RAWW, (-1.5, y, 0.05), (1.5, y, 0.05), 0.11, 0.1, seed=seed + int(y * 10)))
    x = -1.42
    i = 0
    while x < 1.45:
        w = r.uniform(0.2, 0.27)
        sink = 0.0 if i != 7 else -0.05
        tilt = r.uniform(-0.012, 0.012)
        z = 0.115 + sink
        if i == 7:
            # the split board: two halves with a gap, one end trodden down
            parts.append(plank(RAWW, (x + w / 2, -0.52, z - 0.03), (x + w / 2, -0.04, z), w * 0.48, 0.035, up=(0, 0, 1), seed=seed + 40 + i))
            parts.append(plank(RAWW, (x + w / 2 + 0.01, 0.06, z), (x + w / 2, 0.5, z + 0.004), w * 0.46, 0.035, up=(0, 0, 1), seed=seed + 60 + i))
        else:
            parts.append(plank(RAWW, (x + w / 2, -0.5 + r.uniform(-0.03, 0.03), z + tilt), (x + w / 2, 0.5 + r.uniform(-0.03, 0.03), z - tilt),
                               w - 0.012, 0.035, up=(0, 0, 1), seed=seed + 40 + i))
            for y in (-0.36, 0.36):
                parts += nail_heads("ironw", [(x + w / 2 + r.uniform(-0.04, 0.04), y, z + 0.018)], seed + 80 + i)
        x += w + r.uniform(0.008, 0.03)
        i += 1
    # trodden mud on the boards and squeezed up between them
    for k in range(9):
        parts.append(lump("mud_wet", r.uniform(0.05, 0.12), seed=seed + 200 + k, squash=(1.6, 1, 0.12)).move(r.uniform(-1.4, 1.4), r.uniform(-0.45, 0.45), 0.13))
    return _floor(parts)


def nail_heads(mat, pts, seed):
    return [rod_between(mat, (x, y, z - 0.004), (x, y, z + 0.004), 0.008, segs=6, seed=seed + k) for k, (x, y, z) in enumerate(pts)]


# ---- fresh-sawn timber ------------------------------------------------------------------------------------------------

@piece("timber_stack", "qb4", **T(size=1024, cage=0.02, ray=0.06))
def timber_stack(seed=16500):
    """Fresh-sawn boards stickered to dry on two bearers: three layers of raw timber, 3 m long, a few boards out of
    line, the top layer half taken. The Diggings' raw timber (art direction: "nothing looks new except ... the
    Diggings' raw timber"). Pivot: base centre."""
    r = rng(seed)
    parts = []
    for x in (-1.1, 1.1):
        parts.append(plank(WOODW, (x, -0.55, 0.06), (x, 0.55, 0.06), 0.12, 0.12, seed=seed + int(x * 10)))
    z = 0.12
    for layer in range(3):
        count = 5 if layer < 2 else 3
        for b in range(count):
            y = -0.44 + b * 0.22 + r.uniform(-0.02, 0.02)
            dx = r.uniform(-0.08, 0.08)
            ang = r.uniform(-0.02, 0.02)
            parts.append(plank(RAWW, (-1.5 + dx, y - ang, z + 0.018), (1.5 + dx, y + ang, z + 0.018), 0.2, 0.036, up=(0, 0, 1), seed=seed + 20 + layer * 10 + b))
        z += 0.036
        if layer < 2:
            for x in (-1.1, 0.0, 1.1):
                parts.append(plank(RAWW, (x, -0.52, z + 0.012), (x, 0.52, z + 0.012), 0.03, 0.024, up=(0, 0, 1), seed=seed + 70 + layer * 5 + int(x * 3)))
            z += 0.024
    return _floor(parts)


@piece("bunting_pole", "qb4", **T(size=512, cage=0.02, ray=0.05))
def bunting_pole(seed=16600):
    """A barked larch pole 3.6 m tall, sunk in the mud and wedged with stones, a few turns of cord and a nail at the
    top for the bunting (dell-valley.md: strung up on the street for Wendel's Day). Pivot: base centre; the cord's
    anchor is at (0, 0, 3.4) in Blender (Unity y 3.4)."""
    r = rng(seed)
    parts = [pole("bark", (0, 0, -0.1), (0.04, 0.02, 3.6), 0.07, seed=seed, segs=8, bark=True)]
    for k in range(3):
        z = 3.32 + k * 0.035
        parts.append(tube_path("rope", [(0.075 * math.cos(a), 0.075 * math.sin(a), z + a * 0.002) for a in np.linspace(0, 6.6, 18)], 0.006, segs=4, seed=seed + k))
    parts.append(rod_between("ironw", (0.03, -0.05, 3.4), (0.03, -0.12, 3.39), 0.007, segs=5, seed=seed + 9))
    for i in range(5):
        a = i * 1.26 + r.uniform(-0.2, 0.2)
        parts.append(lump("stone", r.uniform(0.07, 0.11), seed=seed + 20 + i, squash=(1.2, 1, 0.7)).move(0.16 * math.cos(a), 0.16 * math.sin(a), 0.0))
    return _floor(parts)
