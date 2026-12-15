"""Figures (Blender-2, 2.7): the Vigil's wardens and works, the Touched and two plain dungeon pieces, rebuilt as static
figure props on the old layouts (Tools/Blender/build_figures.py): same names, sizes within about 5 % and pivots
(origin at the base centre, front -y). Constructs and ghosts only: no bodies and no faces anywhere.

Looks (docs/world/bestiary-lore.md, elder-age-look.md, art-direction.md section 7):
- the Vigil wardens: tall robed figures, a smooth eyeless pale mask filling the hood (nothing behind it), a staff
  ending in the closed ring; ward-light blue-white (the `_glow` slot) only on the rings and their marks;
- the Ward-frame and the Hands: constructs of smooth Elder stone and pale alloy, no faces, light between the bands;
- the Touched (the Stood-Up, the Touched horror, ward-wraiths): wrong, not wounded: violet frost (the `_frost` slot),
  stillness, cloth and timber and shell, never flesh;
- the sump slime and the Hollow Banner's back-banner are ordinary (no Elder look).
Elder alloy and stone are matte-satin and a little worn, never glossy.
"""
import math
import numpy as np
import mk
from mk import Part, rng, lathe, tube_path, rod_between, beam_between, box_part
import figparts as F
from figparts import revolve, folds, cloth_fine, tapered, crystal, closed_ring, disc, blob, sheet, rime, facing

PIECES = {}


def piece(name, **opts):
    def deco(fn):
        PIECES[name] = (fn, opts)
        return fn
    return deco


materials = F.vigil_materials
GLOW = dict(has_glow=True, glow_tint="color", glow_strength={"glow": 1.1, "frost": 1.0})

# ======================================================================================================== the wardens


def robed(seed, s=1.0):
    """A Vigil warden's robe: long body with hanging folds, a shoulder mantle, a deep hood whose opening is filled by
    a smooth, eyeless pale mask with the closed ring on its brow. Returns parts and the hood's mask frame."""
    z = lambda v: v * s
    parts = []
    body = [(0.0, 0.14), (0.32, 0.1), (0.47, 0.03), (0.5, 0.0), (0.485, 0.12), (0.43, 0.42), (0.35, 0.8), (0.3, 1.15),
            (0.27, 1.4), (0.25, 1.58), (0.2, 1.7), (0.11, 1.77), (0.0, 1.79)]
    body = [(r, z(v)) for r, v in body]
    ecc = lambda Z: 1.0 - 0.26 * mk.smooth(Z, z(0.5), z(1.3))
    parts.append(revolve("robe", body, 24, 0.012, seed, fold=folds(6, 0.035, 0.004, 0.0, z(1.5), seed), fine=cloth_fine(seed),
                         ecc=ecc))
    mantle = [(0.27, z(1.33)), (0.315, z(1.31)), (0.325, z(1.4)), (0.31, z(1.53)), (0.27, z(1.66)), (0.18, z(1.76)), (0.0, z(1.8))]
    parts.append(revolve("robe", mantle, 24, 0.01, seed + 1, fold=folds(9, 0.016, 0.004, z(1.3), z(1.7), seed + 1), fine=cloth_fine(seed + 1),
                         ecc=lambda Z: 0.8 + 0 * Z))
    # the hood: deeper than wide, its crown drawn a little back into a soft point
    hood = [(0.13, z(1.72)), (0.2, z(1.79)), (0.235, z(1.9)), (0.232, z(2.02)), (0.205, z(2.13)), (0.13, z(2.21)), (0.0, z(2.25))]
    parts.append(revolve("robe", hood, 20, 0.01, seed + 2, fold=folds(5, 0.012, 0.006, z(1.75), z(2.2), seed + 2), fine=cloth_fine(seed + 2),
                         ecc=lambda Z: 1.12 + 0 * Z, c=(0.0, 0.035)))
    # the mask: a shallow dome about -y, oval (taller than wide), its rim tucked behind a rolled hood edge
    mz = z(1.95); my = -0.215
    dome = [(0.0, 0.07), (0.06, 0.064), (0.11, 0.045), (0.145, 0.018), (0.16, 0.0), (0.155, -0.02)]
    mask = revolve("mask", dome, 20, 0.006, seed + 3, ecc=lambda Z: 1.3 + 0 * Z)
    mask.xf(mk.Matrix.Rotation(math.radians(90), 4, "X")).move(0, my, mz)
    parts.append(mask)
    a = np.linspace(0, 2 * math.pi, 33)
    edge = np.stack([0.17 * np.cos(a), my + 0.012 + 0.0 * a, mz + 0.222 * np.sin(a)], 1)
    edge[:, 1] += 0.02 * np.clip(np.sin(a), 0, 1)      # the hood edge stands proud over the brow
    parts.append(tube_path("robe", edge, 0.024, segs=6, res=0.008, seed=seed + 4, up=(0, -1, 0), caps=False, lo_step=0.045))
    # the closed ring on the brow, the mask's only mark
    parts += closed_ring("alloy_dark", (0, my - 0.045, mz + 0.15), 0.026, 0.005, normal=(0, -1, 0.7), segs=4, n=18, seed=seed + 5)
    return parts


def sleeve(path, r0, r1, seed, mat="robe"):
    """A wide hanging sleeve: tapered tube widening to the cuff, the cuff opening dark (no hand inside)."""
    path = np.asarray(path, float)
    hi = mk.resample(path, 0.01)
    sc = lambda P: (r0 + (r1 - r0) * mk._plen(P) / mk._plen(P)[-1]) / r0
    def disp(s, t, P, N, L, T):
        return mk.fbm(np.stack([s / 0.12, t / 0.05, np.zeros_like(s)], 1) + seed, seed, 3) * 0.008 + 0.006 * np.sin(t / (2 * math.pi * r0) * 2 * math.pi * 3)
    p = mk.sweep(mat, path, mk.circle_profile(r0, 8), hi, mk.circle_profile(r0, 40), up=(0, -1, 0), disp=disp, scale_lo=sc(path),
                 scale_hi=sc(hi), seed=seed, sharp=55.0)
    d = path[-1] - path[-2]; d /= np.linalg.norm(d)
    return [p, disc("robe_dark", path[-1] + d * 0.003, d, r1 * 0.86, seed=seed + 1, segs=10)]


def staff(x, y, top, seed, ring_r=0.2, blades=0):
    """The staff: a slender dark-alloy shaft with a foot ferrule and a socket, ending in the closed ring (ward-light),
    gap up and sealed by the bar. blades: that many ward-light blades round the ring (a fighting staff)."""
    parts = [rod_between("alloy_dark", (x, y, 0.0), (x, y, top), 0.024, segs=6, seed=seed, rough=0.0008)]
    parts.append(lathe("alloy", [(0, 0), (0.032, 0), (0.034, 0.1), (0.026, 0.12), (0, 0.12)], segs=6, res=0.004, seed=seed + 1).move(x, y, 0))
    parts.append(lathe("alloy", [(0, 0), (0.03, 0), (0.042, 0.04), (0.036, 0.08), (0, 0.08)], segs=6, res=0.004, seed=seed + 2).move(x, y, top - 0.06))
    c = (x, y, top + ring_r)
    parts += closed_ring("ward", c, ring_r, 0.022, normal=(0, -1, 0), up=(0, 0, -1), segs=6, n=36, seed=seed + 3, bar_mat="ward")
    for k in range(blades):
        a = math.radians(90 + (k + 0.5) * 360.0 / blades)
        u = np.array([math.cos(a), 0, math.sin(a)])
        if abs(math.degrees(a) % 360 - 90) < 20:
            continue
        p0 = np.array(c) + u * (ring_r - 0.004)
        parts.append(tapered("ward", [p0, p0 + u * 0.075], 0.02, 0.006, segs=3, res=0.004, seed=seed + 10 + k, ry=0.35, up=(0, -1, 0)))
    return parts


@piece("vigil_warden", size=1024, **GLOW)
def vigil_warden():
    """The Vigil's warden: a tall robed figure (2.25 m to the hood), a smooth eyeless mask, a ring-topped staff held in
    the right sleeve. A ghost: Unity adds the fade and the cold light."""
    parts = robed(301)
    parts += sleeve([(0.2, -0.02, 1.62), (0.32, -0.07, 1.4), (0.43, -0.12, 1.24), (0.555, -0.125, 1.28)], 0.085, 0.13, 310)
    parts += sleeve([(-0.2, -0.02, 1.62), (-0.31, -0.03, 1.36), (-0.335, -0.07, 1.1), (-0.3, -0.13, 0.93)], 0.085, 0.13, 311)
    parts += staff(0.62, -0.125, 2.24, 320)
    return parts


@piece("vigil_sentinel", size=1024, **GLOW)
def vigil_sentinel():
    """A warden who fell armed: the same robe, alloy shoulder plates, a quiver of ward-bolts on the back and a staff
    whose closed ring carries blades of ward-light."""
    parts = robed(331, s=1.02)
    parts += sleeve([(0.2, -0.02, 1.65), (0.33, -0.07, 1.42), (0.45, -0.12, 1.26), (0.575, -0.125, 1.3)], 0.085, 0.13, 340)
    parts += sleeve([(-0.2, -0.02, 1.65), (-0.31, -0.03, 1.38), (-0.335, -0.07, 1.12), (-0.3, -0.13, 0.95)], 0.085, 0.13, 341)
    parts += staff(0.64, -0.125, 2.435, 350, ring_r=0.19, blades=7)
    for sx in (-1, 1):
        rot = mk.Matrix.Rotation(math.radians(-20 * sx), 3, "Y")
        parts.append(blob("alloy", (0.2 * sx, 0.0, 1.71), (0.15, 0.17, 0.045), 360 + sx, ex=2.4, nu=12, nv=6, fine=0.0006,
                          rot=np.array(rot)))
    # the quiver: a dark leather case strapped across the back, four ward-bolts standing out of it
    q0 = np.array((-0.1, 0.27, 0.85)); q1 = np.array((0.08, 0.3, 1.6))
    parts.append(tapered("leather", [q0, q1], 0.065, 0.07, segs=8, res=0.008, seed=370, round_end=False, up=(0, 1, 0)))
    d = (q1 - q0) / np.linalg.norm(q1 - q0)
    for t in (0.15, 0.85):
        c = q0 + (q1 - q0) * t
        parts.append(tapered("alloy", [c - d * 0.02, c + d * 0.02], 0.072, 0.072, segs=8, res=0.004, seed=371, round_end=False, up=(0, 1, 0)))
    for k in range(4):
        off = np.array([(k - 1.5) * 0.028, 0.0, 0.0])
        b0 = q1 - d * 0.1 + off; b1 = q1 + d * 0.24 + off + np.array([0.0, 0.01 * k, 0.0])
        parts.append(tapered("ward", [b0, b1], 0.011, 0.008, segs=4, res=0.004, seed=380 + k))
    parts.append(tube_path("leather", np.array([(0.16, -0.2, 1.62), (0.05, -0.27, 1.35), (-0.12, -0.3, 1.05), (-0.2, -0.22, 0.92)]), 0.012,
                           segs=4, res=0.006, seed=390).high_only())
    return parts

# ======================================================================================================== constructs


def band(mat, c, rx, ry, z, h=0.06, t=0.022, seed=0, segs=16, tilt=None):
    """A flat alloy band (a short wide ring) round an elliptic outline, its edges softened."""
    prof = [(1.0 - t / max(rx, 0.01), -h / 2), (1.0, -h / 2 + 0.006), (1.0 + 0.004 / max(rx, 0.01), 0.0), (1.0, h / 2 - 0.006),
            (1.0 - t / max(rx, 0.01), h / 2), (1.0 - t / max(rx, 0.01), -h / 2)]
    p = revolve(mat, [(r * rx, zz) for r, zz in prof], segs, 0.005, seed, ecc=lambda Z: ry / rx + 0 * Z)
    if tilt is not None:
        p.xf(tilt)
    return p.move(c[0], c[1], z)


def limb_bands(mat, p0, p1, r, n, seed, h=0.05):
    """Bands round a limb's line from p0 to p1 (the outline of an arm or leg drawn in hoops)."""
    p0 = np.array(p0, float); p1 = np.array(p1, float)
    d = p1 - p0; L = np.linalg.norm(d); d /= L
    out = []
    for k in range(n):
        t = (k + 0.5) / n
        c = p0 + (p1 - p0) * t
        rr = r * (1.0 - 0.18 * t)
        b = band(mat, (0, 0), rr, rr, 0.0, h=h, t=0.018, seed=seed + k, segs=12)
        xd = np.cross(d, (0, 1, 0)) if abs(d[1]) < 0.9 else np.array((1.0, 0, 0))
        out.append(b.place(c, xd, d))
    return out


@piece("ward_frame", size=1024, **GLOW)
def ward_frame():
    """The Ward-frame: bands of pale alloy in the outline of a standing guard (legs, hips, chest, shoulders, a head of
    hoops), slender rods holding them, cold light between them; a ring-bladed staff in its right hand. No helm, no
    face, no body. Static: Unity turns it slowly as one piece."""
    parts = []
    # legs
    for sx in (-1, 1):
        parts += limb_bands("alloy", (0.13 * sx, 0.0, 0.08), (0.12 * sx, 0.0, 0.92), 0.1, 6, 400 + sx * 10, h=0.05)
        parts.append(rod_between("alloy_dark", (0.13 * sx, 0.0, 0.0), (0.12 * sx, 0.0, 1.0), 0.016, segs=5, seed=405 + sx))
        parts.append(lathe("alloy_dark", [(0, 0), (0.08, 0), (0.075, 0.03), (0, 0.035)], segs=8, res=0.004, seed=407).move(0.13 * sx, -0.02, 0))
    # body: hips to shoulders, a little broader at the chest, as a guard stands
    rows = [(1.0, 0.26, 0.2), (1.14, 0.27, 0.22), (1.28, 0.3, 0.27), (1.42, 0.33, 0.33), (1.55, 0.34, 0.36), (1.66, 0.3, 0.25)]
    for k, (zz, rx, ry) in enumerate(rows):
        parts.append(band("alloy", (0, 0), rx, ry, zz, h=0.07, t=0.022, seed=410 + k, segs=18))
    for a in np.radians([30, 150, 210, 330, 90, 270]):
        pts = [(0.92 * rx * math.cos(a), 0.92 * ry * math.sin(a), zz) for zz, rx, ry in rows]
        parts.append(tube_path("alloy_dark", np.array(pts), 0.012, segs=4, res=0.005, seed=420, lo_step=0.15))
    # neck and head: hoops only, nothing inside them
    parts.append(band("alloy", (0, 0), 0.1, 0.1, 1.76, h=0.05, t=0.018, seed=430, segs=12))
    for k, (zz, rr) in enumerate(((1.86, 0.11), (1.97, 0.125), (2.08, 0.12), (2.17, 0.085))):
        parts.append(band("alloy", (0, 0), rr, rr * 1.08, zz, h=0.045, t=0.016, seed=431 + k, segs=14))
    parts.append(tube_path("alloy_dark", np.array([(0, 0.0, 1.7), (0, 0.02, 1.95), (0, 0.0, 2.2)]), 0.01, segs=4, res=0.005, seed=436).high_only())
    # arms: the left hangs out from the shoulder, the right reaches to the staff
    parts += limb_bands("alloy", (-0.36, 0.0, 1.56), (-0.73, -0.05, 0.97), 0.075, 5, 440)
    parts.append(rod_between("alloy_dark", (-0.34, 0.0, 1.58), (-0.74, -0.05, 0.94), 0.013, segs=4, seed=446))
    parts += limb_bands("alloy", (0.36, 0.0, 1.56), (0.47, -0.08, 1.24), 0.075, 3, 450)
    parts += limb_bands("alloy", (0.47, -0.08, 1.24), (0.575, -0.1, 1.27), 0.065, 2, 455)
    parts.append(tube_path("alloy_dark", np.array([(0.34, 0.0, 1.58), (0.47, -0.08, 1.24), (0.57, -0.1, 1.27)]), 0.013, segs=4, res=0.005, seed=457))
    # the light between the bands: a dim column of ward-light through the body and head, thin cores in the limbs
    core = [(0.0, 0.98), (0.14, 1.0), (0.2, 1.25), (0.24, 1.48), (0.2, 1.64), (0.05, 1.74), (0.07, 1.84), (0.085, 1.98), (0.06, 2.12), (0.0, 2.18)]
    parts.append(revolve("ward_dim", core, 12, 0.012, 460, ecc=lambda Z: 0.85 + 0 * Z))
    for sx in (-1, 1):
        parts.append(tapered("ward_dim", [(0.125 * sx, 0, 0.1), (0.12 * sx, 0, 1.0)], 0.04, 0.05, segs=6, res=0.01, seed=461, round_start=True))
    parts.append(tapered("ward_dim", [(-0.34, 0.0, 1.55), (-0.69, -0.05, 0.99)], 0.035, 0.025, segs=6, res=0.01, seed=462, round_start=True))
    parts += staff(0.58, -0.1, 2.34, 470, ring_r=0.24, blades=7)
    return parts


def finger(base, d_along, d_up, length, r, seed, curl=0.18, mat="elder"):
    """A stone finger: three segments curling gently toward the palm's up side, knuckles a touch proud, rounded tip."""
    a = np.array(d_along, float); u = np.array(d_up, float)
    pts = [np.array(base, float)]
    ang = 0.0; p = pts[0].copy()
    for k, frac in enumerate((0.42, 0.33, 0.25)):
        ang += curl * (k + 1)
        dirv = a * math.cos(ang) + u * math.sin(ang)
        p = p + dirv * length * frac
        pts.append(p.copy())
    pts = mk.resample(np.array(pts), length / 9)
    bulge = lambda t: 1.0 + 0.07 * (np.exp(-((t - 0.42) / 0.06) ** 2) + np.exp(-((t - 0.75) / 0.05) ** 2))
    return tapered(mat, pts, r, r * 0.8, segs=8, res=0.008, seed=seed, bulge=bulge, up=tuple(u))


def hand(side, wrist, seed):
    """An open stone hand, palm up and a little forward, fingers spread outward: Elder carving, smooth, no nails."""
    sx = side
    along = np.array([sx * 0.95, -0.3, 0.0]); along /= np.linalg.norm(along)
    up = np.array([0.0, -0.36, 0.93]); up = up - along * np.dot(up, along); up /= np.linalg.norm(up)
    across = np.cross(up, along)
    w = np.array(wrist, float)
    pc = w + along * 0.2 + up * 0.0
    R = np.stack([along, across, up], 1)
    parts = [blob("elder", tuple(pc), (0.21, 0.19, 0.07), seed, ex=2.6, nu=16, nv=8, fine=0.0006, rot=R)]
    for k in range(4):
        t = (k - 1.5) / 1.5
        base = pc + along * (0.17 - 0.03 * abs(t)) + across * (0.135 * t) * sx + up * 0.01
        spread = along + across * 0.16 * t * sx
        spread /= np.linalg.norm(spread)
        ln = (0.36, 0.41, 0.39, 0.31)[k] if sx > 0 else (0.31, 0.39, 0.41, 0.36)[k]
        parts.append(finger(base, spread, up, ln, 0.042, seed + 10 + k))
    # thumb: from the palm's forward side, pointing forward and up
    tb = pc - across * 0.16 * sx * -1 + along * 0.02
    tb = pc + across * (-0.17) * sx + along * 0.0
    td = -across * sx * 0.75 + along * 0.55 + up * 0.25
    parts.append(finger(tb, td / np.linalg.norm(td), up, 0.33, 0.048, seed + 20, curl=0.12))
    return parts


@piece("vigil_hands", size=1024, **GLOW)
def vigil_hands():
    """The Hands: a smooth Elder-stone pillar with the closed ring in ward-light on its face; from its sides two great
    stone arms in pale-alloy collars hold out open hands, palms up. Carved hands, never a face."""
    parts = []
    col = [(0.0, 0.2), (0.45, 0.2), (0.45, 0.6), (0.438, 0.62), (0.445, 0.64), (0.43, 2.86), (0.42, 2.88), (0.425, 2.9), (0.42, 3.2), (0.0, 3.2)]
    parts.append(revolve("elder", col, 24, 0.012, 480, ex=3.2))
    parts.append(revolve("elder", [(0.0, 0.0), (0.555, 0.0), (0.56, 0.14), (0.53, 0.2), (0.0, 0.2)], 24, 0.01, 481, ex=3.4))
    parts.append(revolve("elder", [(0.0, 3.19), (0.47, 3.19), (0.5, 3.25), (0.495, 3.33), (0.46, 3.35), (0.0, 3.35)], 24, 0.01, 482, ex=3.4))
    parts.append(revolve("alloy", [(0.44, 0.58), (0.465, 0.585), (0.465, 0.655), (0.44, 0.66), (0.44, 0.58)], 24, 0.005, 483, ex=3.2))
    parts += closed_ring("ward", (0.0, -0.452, 2.4), 0.2, 0.026, normal=(0, -1, 0), segs=6, n=36, seed=484)
    for sx in (-1, 1):
        sh = np.array((0.4 * sx, -0.02, 1.25))
        wr = np.array((0.85 * sx, -0.18, 1.42))
        parts.append(tapered("elder", [sh, sh + (wr - sh) * 0.5 + np.array((0, 0, -0.04)), wr], 0.17, 0.115, segs=12, res=0.01, seed=490 + sx,
                             round_end=False))
        d = (wr - sh) / np.linalg.norm(wr - sh)
        for t, rr, hh in ((0.12, 0.19, 0.09), (0.93, 0.13, 0.07)):
            c = sh + (wr - sh) * t
            parts.append(tapered("alloy", [c - d * hh / 2, c + d * hh / 2], rr, rr, segs=14, res=0.006, seed=495, round_end=False))
        parts += hand(sx, wr, 500 + sx * 40)
    return parts

# ======================================================================================================== the Touched


@piece("stood_up", size=1024, **GLOW)
def stood_up():
    """The Stood-Up: a miner's wet coat, a coil of rope and broken pit-props stood up by the cold. The props are its
    legs and spine; the rope binds them; the empty coat hangs where a body would be, its hood up over nothing.
    Violet frost along the timber and the coat's seams. No body, no face, no hands."""
    parts = []
    for sx in (-1, 1):
        parts.append(beam_between("oak_wet", (0.17 * sx, -0.04, 0.0), (0.12 * sx, 0.0, 1.05), 0.1, 0.095, up=(0, -1, 0), seed=510 + sx,
                                  chamfer=0.014, stations=3, facet=0.006, chip=0.016))
    parts.append(beam_between("oak_wet", (0.0, 0.28, 0.0), (0.02, 0.665, 1.86), 0.085, 0.08, up=(0, -1, 0), seed=512, chamfer=0.012, stations=4))
    coat = [(0.0, 0.62), (0.22, 0.6), (0.33, 0.555), (0.345, 0.56), (0.34, 0.75), (0.31, 1.05), (0.28, 1.3), (0.27, 1.48), (0.2, 1.6),
            (0.15, 1.66), (0.14, 1.72), (0.0, 1.73)]
    parts.append(revolve("coat", coat, 22, 0.01, 520, fold=folds(5, 0.03, 0.008, 0.55, 1.5, 520), fine=cloth_fine(520, 0.005),
                         ecc=lambda Z: 0.82 + 0 * Z))
    # the hood, up and stiff with frost, open to the front and dark inside: no one in it
    hood = [(0.12, 1.66), (0.165, 1.72), (0.18, 1.85), (0.165, 1.98), (0.11, 2.07), (0.0, 2.1)]
    parts.append(revolve("coat", hood, 16, 0.01, 521, fold=folds(4, 0.01, 0.006, 1.7, 2.1, 521), fine=cloth_fine(521, 0.004),
                         ecc=lambda Z: 1.1 + 0 * Z, c=(0.0, 0.02)))
    a = np.linspace(0, 2 * math.pi, 25)
    # a sagging, peaked opening (not a round port): narrower at the chin, drawn up to a point at the brow
    sa = np.sin(a)
    mouth = np.stack([0.1 * np.cos(a) * (1 - 0.35 * np.clip(sa, 0, 1) ** 2), -0.175 + 0.012 * np.clip(sa, 0, 1) + 0.0 * a,
                      1.86 + np.where(sa > 0, 0.17, 0.11) * sa], 1)
    parts.append(tube_path("coat", mouth, 0.016, segs=6, res=0.008, seed=522, up=(0, -1, 0), caps=False, lo_step=0.05))
    inner = revolve("shadow", [(0.0, 0.0), (0.06, -0.004), (0.1, -0.012), (0.105, -0.02)], 14, 0.008, 523, ecc=lambda Z: 1.35 + 0 * Z)
    inner.xf(mk.Matrix.Rotation(math.radians(-90), 4, "X")).move(0, -0.16, 1.87)
    parts.append(facing(inner, (0, -1, 0)))
    # sleeves hang heavy and empty; a broken batten pokes out of the right cuff
    parts += sleeve([(0.24, -0.01, 1.5), (0.34, -0.02, 1.3), (0.4, -0.03, 1.1), (0.42, -0.05, 0.92)], 0.075, 0.105, 530, mat="coat")
    parts += sleeve([(-0.24, -0.01, 1.5), (-0.34, -0.02, 1.3), (-0.4, -0.04, 1.1), (-0.43, -0.07, 0.94)], 0.075, 0.105, 531, mat="coat")
    parts.append(beam_between("oak_wet", (0.38, -0.03, 1.2), (0.445, -0.07, 0.8), 0.05, 0.045, up=(0, -1, 0), seed=532, chamfer=0.008, stations=2, taper=0.3))
    # rope: three turns binding coat and props, sagging a little, the end hanging
    for k, (zz, rr) in enumerate(((0.76, 0.345), (1.02, 0.325), (1.33, 0.3))):
        t = np.linspace(0, 2 * math.pi, 33)
        loop = np.stack([(rr + 0.01) * np.cos(t), (rr * 0.82 + 0.01) * np.sin(t) + 0.0, zz + 0.025 * np.sin(t + k)], 1)
        parts.append(tube_path("rope", loop, 0.014, segs=5, res=0.006, seed=540 + k, caps=False, lo_step=0.09))
    parts.append(tube_path("rope", np.array([(0.3, -0.18, 0.77), (0.31, -0.2, 0.62), (0.3, -0.21, 0.5)]), 0.013, segs=5, res=0.006, seed=545))
    # frost: crystals along the props and the coat's seams, rime on the shoulders and the rope
    r = rng(550)
    for k in range(16):
        if k < 6:
            sx = 1 if k % 2 else -1
            z = r.uniform(0.15, 0.55); base = (0.16 * sx - 0.01 * sx * z, -0.09, z)
            d = (0.3 * sx, -0.7, r.uniform(0.2, 0.8))
        elif k < 10:
            z = r.uniform(0.8, 1.7); base = (0.01, 0.38 + (z / 1.86) * 0.33, z)
            d = (r.uniform(-0.5, 0.5), 0.7, 0.6)
        else:
            ang = r.uniform(-2.6, -0.5); z = r.uniform(0.95, 1.5)
            rr = 0.3 - (z - 0.95) * 0.06
            base = (rr * math.cos(ang), rr * 0.82 * math.sin(ang), z)
            d = (math.cos(ang), math.sin(ang), 0.8)
        parts.append(crystal("frost", base, d, r.uniform(0.07, 0.15), r.uniform(0.012, 0.02), seed=560 + k))
    pts = [(0.25 * math.cos(t), 0.2 * math.sin(t), 1.5 + 0.03 * math.sin(3 * t)) for t in np.linspace(0, 2 * math.pi, 18, endpoint=False)]
    pts += [(0.0, -0.3 * 0.82 - 0.005, z) for z in np.linspace(0.65, 1.5, 12)]
    parts += rime("frost", pts, 570, r=(0.02, 0.045))
    return parts


@piece("touched_horror", size=1024, **GLOW)
def touched_horror():
    """The Touched horror: a crawler's empty shell (pale plates, a dozen splayed legs, a blind head plate and feelers)
    holding a knot of shadow, bristling with violet frost and pierced by shards of stolen ward-light. About 4.2 m."""
    parts = []
    r = rng(600)
    ys = np.linspace(-1.45, 1.45, 6)
    for k, y in enumerate(ys):
        t = k / 5.0
        w = 0.5 + 0.32 * math.sin(t * math.pi)
        rot = np.array(mk.Matrix.Rotation(math.radians(r.uniform(-6, 6)), 3, "Y") @ mk.Matrix.Rotation(math.radians(-8 + 3 * k), 3, "X"))
        parts.append(blob("chitin", (0.0, y, 0.52 + 0.16 * math.sin(t * math.pi)), (w, 0.4, 0.22), 610 + k, ex=2.9, nu=16, nv=8,
                          fine=0.0015, rot=rot))
    # head plate (blind, no face) and two feelers reaching forward
    parts.append(blob("chitin", (0.0, -1.88, 0.42), (0.3, 0.26, 0.17), 620, ex=2.2, nu=12, nv=6, fine=0.0012))
    for sx in (-1, 1):
        parts.append(tapered("chitin", [(0.12 * sx, -2.0, 0.45), (0.25 * sx, -2.08, 0.55), (0.38 * sx, -2.12, 0.42)], 0.018, 0.006,
                             segs=5, res=0.006, seed=621 + sx, lo_step=0.08))
    # tail: two short spines
    for sx in (-1, 1):
        parts.append(tapered("chitin", [(0.1 * sx, 1.7, 0.45), (0.2 * sx, 2.06, 0.3)], 0.05, 0.015, segs=5, res=0.006, seed=625 + sx))
    # legs: jointed, splayed, still
    for k in range(6):
        y = -1.25 + k * 0.5
        for sx in (-1, 1):
            hip = (0.45 * sx, y, 0.48); knee = (0.95 * sx, y + 0.06 * sx, 0.78); foot = (1.22 * sx, y + r.uniform(-0.1, 0.1), 0.02)
            parts.append(tapered("chitin", mk.resample(np.array([hip, knee, foot]), 0.1), 0.055, 0.02, segs=6, res=0.008,
                                 seed=630 + k * 2 + (sx > 0), bulge=lambda t: 1 + 0.18 * np.exp(-((t - 0.45) / 0.06) ** 2)))
    # the knot of shadow over its back
    parts.append(blob("shadow", (0.0, 0.05, 1.08), (0.62, 0.95, 0.56), 650, ex=2.0, nu=20, nv=12, amp=0.14, fine=0.006))
    parts.append(blob("shadow", (0.12, -0.7, 0.98), (0.38, 0.45, 0.4), 651, ex=2.0, nu=14, nv=8, amp=0.1, fine=0.006))
    # frost bristling from back and shell
    # frost: feathers of fine needles in tufts, splayed low over the back (rime, not gems)
    for k in range(24):
        y = r.uniform(-1.4, 1.4); ang = r.uniform(-1.2, 1.2)
        base = np.array((0.45 * math.sin(ang), y, 1.05 + 0.5 * math.cos(ang) * (1 - (y / 1.8) ** 2)))
        up = np.array((math.sin(ang), 0.0, math.cos(ang)))
        for j in range(4):
            d = up + np.array((r.uniform(-0.9, 0.9), r.uniform(-0.9, 0.9), r.uniform(-0.2, 0.2)))
            parts.append(crystal("frost", base, d, r.uniform(0.14, 0.34), r.uniform(0.018, 0.032), seed=660 + k * 4 + j, sides=3))
    rp = [(r.uniform(-0.6, 0.6), y, 0.75) for y in np.linspace(-1.4, 1.4, 20)]
    parts += rime("frost", rp, 690, r=(0.04, 0.09))
    # stolen ward-light: shards driven through the mass
    for k in range(5):
        a = k * 1.26
        c = np.array((math.cos(a) * 0.32, 0.15 + math.sin(a) * 0.6, 1.4))
        d = np.array((math.cos(a) * 0.5 + r.uniform(-0.2, 0.2), r.uniform(-0.4, 0.4), 1.0)); d /= np.linalg.norm(d)
        parts.append(tapered("ward", [c - d * 0.3, c + d * 0.62], 0.07, 0.016, segs=4, res=0.006, seed=700 + k, round_start=True, ry=0.6))
    return parts


@piece("ward_wraith", size=1024, **GLOW)
def ward_wraith():
    """A ward-wraith (lantern-shade): a dim, broken shape of ward-light in the form of a miner's lantern (a bright
    core, a bent cage, a hood and ring), trailing a twist of fading light below. All light: Unity drifts and
    flickers it."""
    parts = [blob("ward", (0.0, 0.0, 0.76), (0.085, 0.085, 0.12), 710, ex=2.0, nu=12, nv=8)]
    r = rng(711)
    for k, (x, y) in enumerate(((-1, -1), (-1, 1), (1, -1), (1, 1))):
        bend = np.array((r.uniform(-0.02, 0.02), r.uniform(-0.02, 0.02), 0))
        pts = np.array([(x * 0.1, y * 0.1, 0.56), (x * 0.115, y * 0.115, 0.76) + bend, (x * 0.1, y * 0.1, 0.95)])
        parts.append(tube_path("ward_dim", mk.resample(pts, 0.02), 0.011, segs=4, res=0.004, seed=712 + k, lo_step=0.1))
    parts.append(lathe("ward_dim", [(0, 0), (0.15, 0), (0.15, 0.015), (0.0, 0.02)], segs=4, res=0.004, seed=716).rot(45).move(0, 0, 0.53))
    parts.append(lathe("ward_dim", [(0, 0), (0.212, 0), (0.192, 0.02), (0.05, 0.13), (0.035, 0.15), (0, 0.15)], segs=4, res=0.004, seed=717).rot(45).move(0, 0, 0.95))
    t = np.linspace(0, 2 * math.pi, 17)
    ring = np.stack([0.0 * t, 0.06 * np.cos(t), 1.17 + 0.06 * np.sin(t)], 1)
    parts.append(tube_path("ward_dim", ring, 0.016, segs=5, res=0.004, seed=718, caps=False, up=(1, 0, 0), lo_step=0.05))
    # the tail: a twisting, tapering wisp
    s = np.linspace(0, 1, 16)
    tail = np.stack([0.04 * np.sin(s * 7), 0.04 * np.cos(s * 6) - 0.02, 0.54 - s * 0.44], 1)
    parts.append(tapered("ward_dim", tail, 0.17, 0.02, segs=7, res=0.008, seed=720, fine=0.006))
    for k in range(5):
        a = k * 1.25
        parts.append(crystal("ward_dim", (0.08 * math.cos(a), 0.08 * math.sin(a), 0.42 - k * 0.05), (math.cos(a), math.sin(a), -0.6),
                             0.09, 0.015, seed=725 + k))
    return parts

# ======================================================================================================== ordinary


@piece("sump_slime", size=1024)
def sump_slime():
    """Sump slime: a low, lumpy skin of grey slime thick with tailings and lamp oil (Unity moves it with its own
    shader). Not Touched: no frost, no ward-light."""
    parts = []
    out = {}
    a, b, H = 1.36, 1.1, 0.37
    for tag in ("l", "h"):
        n = (10, 28) if tag == "l" else (int(a / 0.012), int(2 * math.pi * a / 0.012))
        R, U = np.meshgrid(np.linspace(0, 1, n[0] + 1), np.linspace(0, 2 * math.pi, n[1] + 1), indexing="ij")
        q = np.stack([np.cos(U) * 1.2, np.sin(U) * 1.2, 0 * U], -1).reshape(-1, 3)
        wob = (1 + 0.15 * mk.fbm(q + 3.0, 740, 2)).reshape(R.shape)
        X = a * R * np.cos(U) * wob; Y = b * R * np.sin(U) * wob
        P = np.stack([X.ravel(), Y.ravel(), 0 * X.ravel()], 1)
        Z = H * np.clip(1 - R ** 2, 0, 1) ** 0.55 * (0.75 + 0.35 * mk.fbm(P / 0.6 + 1.0, 741, 3).reshape(R.shape)) - 0.12 * mk.smooth(R, 0.82, 1.0)
        if tag == "h":
            Z = Z + mk.fbm(P / 0.12 + 2.0, 742, 3).reshape(R.shape) * 0.012 * (1 - R ** 3)
            bub = mk.worley(P / 0.07 + 5.0, 743)[0].reshape(R.shape)
            Z = Z + np.clip(0.3 - bub, 0, 1) * 0.04 * (1 - R ** 2) * (mk.fbm(P / 0.5, 744, 2).reshape(R.shape) > 0.05)
        out[tag] = (np.stack([X, Y, Z], 2), np.stack([X, Y], 2))
    parts.append(mk.height_part("slime", out["l"][0], out["h"][0], out["l"][1], flip=True, sharp=180.0))
    r = rng(745)
    for k in range(4):
        ang = k * 1.7
        c = (math.cos(ang) * 0.78, math.sin(ang) * 0.62, 0.02)
        parts.append(blob("slime", c, (0.36, 0.3, 0.13), 746 + k, ex=2.0, nu=12, nv=6, amp=0.03, fine=0.003))
    for k in range(70):                                   # tailings grit caught in it
        ang = r.uniform(0, 2 * math.pi); rr = math.sqrt(r.uniform(0, 0.8))
        x, y = 1.2 * rr * math.cos(ang), 1.0 * rr * math.sin(ang)
        z = H * max(0.0, 1 - rr ** 2) ** 0.55 * 0.8 - 0.01
        parts.append(mk.lump("chitin", r.uniform(0.008, 0.02), 750 + k, squash=(1, 1, 0.5), sub_hi=2).move(x, y, z).high_only())
    return parts


@piece("hollow_banner_back", size=1024, cage=0.012, ray=0.03)
def hollow_banner_back():
    """A Hollow Banner's war banner on a short back-pole: faded red wool on a crossbar, its middle cut out in a ragged
    square (the band's mark), the lower edge torn into tails. No badge, no lettering."""
    parts = [rod_between("oak_wet", (0.0, 0.0, 0.0), (0.0, 0.0, 1.9), 0.021, segs=6, seed=760, rough=0.002),
             rod_between("oak_wet", (-0.03, 0.0, 1.845), (0.585, 0.0, 1.845), 0.016, segs=6, seed=761, rough=0.002)]
    parts.append(lathe("iron_rust", [(0, 0), (0.026, 0), (0.026, 0.05), (0, 0.05)], segs=6, res=0.004, seed=762).move(0, 0, 0.0))
    ns, nt = 14, 18
    x0, x1, ztop, zbot = 0.035, 0.575, 1.815, 1.14
    r = rng(763)
    tails = {i: r.uniform(0, 1) for i in range(ns)}
    hole = (4, 10, 5, 12)                 # cells (i0, i1, j0, j1) cut out: the ragged empty square
    def keep(i, j):
        if hole[0] <= i < hole[1] and hole[2] <= j < hole[3]:
            edge = i in (hole[0], hole[1] - 1) or j in (hole[2], hole[3] - 1)
            return edge and r.uniform(0, 1) < 0.0
        if j >= nt - 2:                    # bottom rows: torn into tails
            return tails[i] > (0.35 if j == nt - 2 else 0.6)
        return True
    keep_map = {(i, j): keep(i, j) for i in range(ns) for j in range(nt)}
    def P(S, T):
        x = x0 + (x1 - x0) * S
        z = ztop - (ztop - zbot) * T
        q = np.stack([S * 3.0, T * 3.0, 0 * S], -1).reshape(-1, 3)
        j = mk.fbm(q + 7.0, 764, 3).reshape(S.shape)
        # ragged cut edges: jitter vertices near the hole and the hem; the cloth hangs in two soft waves
        hx = ((S * ns > hole[0] - 0.5) & (S * ns < hole[1] + 0.5) & (T * nt > hole[2] - 0.5) & (T * nt < hole[3] + 0.5))
        hem = T > (nt - 2.5) / nt
        x = x + np.where(hx | hem, j * 0.012, 0.0)
        z = z + np.where(hx | hem, mk.fbm(q + 3.0, 765, 3).reshape(S.shape) * 0.014, 0.0)
        y = 0.038 * np.sin(S * 2 * math.pi * 1.3 + 0.4) * (0.4 + 0.6 * T) + 0.004 * np.sin(T * 9)
        return x, y, z
    wave = lambda S, T: mk.fbm(np.stack([S * 6, T * 6, 0 * S], -1).reshape(-1, 3) + 2.0, 766, 3).reshape(S.shape) * 0.002
    parts.append(sheet("banner", P, ns, nt, keep=lambda i, j: keep_map[(i, j)], sub=4, thick=0.005, seed=767, wave=wave))
    for k, x in enumerate((0.06, 0.2, 0.34, 0.48)):        # cord ties round the crossbar
        t = np.linspace(0, 2 * math.pi, 13)
        loop = np.stack([x + 0.0 * t, 0.022 * np.cos(t), 1.832 + 0.022 * np.sin(t)], 1)
        parts.append(tube_path("rope", loop, 0.0045, segs=4, res=0.003, seed=770 + k, caps=False, up=(1, 0, 0)).high_only())
    return parts
