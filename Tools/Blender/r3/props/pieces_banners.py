"""r3 banners named by examine lines that have no model yet.
- banner_grey_company: the Grey Company's flag on a pole (heraldry-and-symbols: "a plain grey banner with one white
  stripe (old colors torn off)... undyed field cloth with no red border"). r2's camp_flag is the same flag on a
  cairn-set camp pole; this one is Dressing's banner_pole layout, for a yard, a gate or a tent door.
- hollow_banner_hanging: the Hollow Banners' war banner with its middle cut clean out, hung from a crossbar (the
  Hideout crates; Deep Works). Pivot: the hanging point.
- hollow_banner_strip: the tie-back strip of old war banner on the Banners' tent flap.
No text, no logos. The only mark is the empty square itself."""
from common import *


def T(**o):
    d = dict(size=1024, cage=0.015, ray=0.05); d.update(o); return d


def pole_frame(seed, mat=WOODW):
    """Dressing banner_pole's pole, ferrule, cap, arm and brace (pole at the origin, arm toward +X at z 3.8)."""
    parts = [pole(mat, (0, 0, 0.0), (0, 0, 3.95), 0.055, seed=seed, segs=10)]
    parts.append(solid("ironw", [(0.0, 0.0), (0.06, 0.0), (0.06, 0.3), (0.0, 0.3)], segs=10, seed=seed + 1))
    parts.append(solid("ironw", [(0.0, 3.9), (0.062, 3.9), (0.058, 3.95), (0.03, 4.0), (0.0, 4.0)], segs=10, seed=seed + 2))
    parts.append(beam_between(mat, (0.0, 0, 3.8), (1.0, 0, 3.8), 0.06, 0.06, seed=seed + 3, chamfer=0.012, chip=0.01))
    parts.append(beam_between(mat, (0.03, 0, 3.42), (0.38, 0, 3.78), 0.045, 0.045, up=(0, 1, 0), seed=seed + 4, chamfer=0.01, chip=0.008))
    parts.append(rod_between(mat, (0.03, 0, 3.73), (0.97, 0, 3.73), 0.014, segs=6, seed=seed + 6))
    for x in (0.12, 0.88):
        parts.append(wire("cord", [(x, 0, 3.74), (x, 0, 3.78)], 0.005, segs=4, n_lo=2, n_hi=6, seed=seed + 7, up=(1, 0, 0)))
    return parts


def both_faces(mat, poly, at_z, t, bend, seed, thick=0.0015, res=0.006):
    """A painted/sewn shape on both faces of a cloth_strip in the XZ plane (poly in (x, z) around x = 0 .. 1)."""
    out = [relief(mat, [(a, b + at_z) for a, b in poly], thick, (0, -t / 2 - 0.0012, 0), (1, 0, 0), (0, 0, 1), res=res, seed=seed, bend=bend)]
    out.append(relief(mat, [(-a, b + at_z) for a, b in poly][::-1], thick, (0, t / 2 + 0.0012, 0), (-1, 0, 0), (0, 0, 1), res=res, seed=seed + 1, bend=bend))
    return out


def rect(x0, x1, z0, z1):
    return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]


@piece("banner_grey_company", "banners", **T())
def banner_grey_company(seed=13000):
    """The Grey Company's banner: undyed grey field cloth with one white stripe sewn down the middle, a paler square
    in the top corner by the pole where the old colours were unpicked (a ring of needle holes still shows), a square
    foot gone to fraying threads. On Dressing's banner pole. 4.0 m tall, 1.05 m wide."""
    parts = pole_frame(seed)
    t = 0.008
    wave = lambda x: 0.018 * np.sin(2 * math.pi * (x - 0.05) / 0.32 + 0.9) + 0.006 * np.sin(2 * math.pi * x / 0.13)
    bend = lambda P: np.stack([np.zeros(len(P)), wave(P[:, 0]), np.zeros(len(P))], 1)
    z1, z0 = 3.72, 1.62
    parts.append(cloth_strip("company_grey", 0.05, 0.95, z0, z1, t=t, wave=wave, nx_lo=10, seed=seed + 10, res=0.01))
    # the white stripe, sewn on: slightly wider than the seams so its edges stand a hair proud
    parts += both_faces("company_white", rect(0.42, 0.58, 0.0, z1 - z0 - 0.02), z0 + 0.01, t, bend, seed + 20, thick=0.002)
    # the unpicked canton: a slightly paler square with needle holes round it
    parts += both_faces("company_grey_pale", rect(0.07, 0.36, 0.0, 0.5), z1 - 0.56, t, bend, seed + 30, thick=0.0006)
    holes = []
    for k in range(44):
        s = k / 44 * 4
        a, b = [(0.07 + 0.29 * s, 0.0), (0.36, 0.5 * (s - 1)), (0.36 - 0.29 * (s - 2), 0.5), (0.07, 0.5 - 0.5 * (s - 3))][int(s)]
        holes.append((a, b))
    for k, (a, b) in enumerate(holes[::2]):
        parts += both_faces("ink", [(a - 0.004, b - 0.004), (a + 0.004, b - 0.004), (a + 0.004, b + 0.004), (a - 0.004, b + 0.004)],
                            z1 - 0.56, t, bend, seed + 40 + 2 * k, thick=0.0004, res=0.0)
    # frayed foot: loose threads of differing length hanging from the square bottom edge
    rng = np.random.default_rng(seed)
    for k in range(16):
        x = 0.08 + k * 0.054 + rng.uniform(-0.012, 0.012)
        L = rng.uniform(0.02, 0.07)
        mat = "company_white" if 0.42 < x < 0.58 else "company_grey"
        parts.append(cloth_strip(mat, x - 0.006, x + 0.006, z0 - L, z0 + 0.005, t=0.004, nx_lo=2, seed=seed + 60 + k, res=0.006,
                                 wave=lambda xx, w=wave: w(xx)).high_only())
    return parts


def hollow_cloth(seed, W=1.1, H=1.4, hole=(0.48, 0.52), hole_z=0.82, top=0.0, mat="banner_red_faded"):
    """The Banners' war banner hanging from z = top - 0.04 down: four panels round a square hole (its edges ragged
    where it was hacked out), the foot torn into uneven tails. Returns (parts, wave, bend)."""
    parts = []
    t = 0.008
    wave = lambda x: 0.022 * np.sin(2 * math.pi * x / 0.36 + 0.5) + 0.007 * np.sin(2 * math.pi * x / 0.12 + 1.3)
    bend = lambda P: np.stack([np.zeros(len(P)), wave(P[:, 0]), np.zeros(len(P))], 1)
    zt = top - 0.04
    zb = zt - H
    hw, hh = hole[0] / 2, hole[1] / 2
    hz = zt - hole_z                       # hole centre
    x0, x1 = -W / 2, W / 2
    # side panels full height, top and bottom bands between them
    nx = lambda a, b: max(4, int((b - a) / 0.04))
    parts.append(cloth_strip(mat, x0, -hw, zb + 0.25, zt, t=t, wave=wave, nx_lo=nx(x0, -hw), seed=seed, res=0.01))
    parts.append(cloth_strip(mat, hw, x1, zb + 0.25, zt, t=t, wave=wave, nx_lo=nx(hw, x1), seed=seed + 1, res=0.01))
    # the bands run 4 cm under the side panels, a cloth's thickness behind, so no seam opens
    wb = lambda x: wave(x) + t * 0.9
    parts.append(cloth_strip(mat, -hw - 0.04, hw + 0.04, hz + hh, zt - 0.002, t=t, wave=wb, nx_lo=nx(-hw, hw) + 2, seed=seed + 2, res=0.01))
    parts.append(cloth_strip(mat, -hw - 0.04, hw + 0.04, zb + 0.252, hz - hh, t=t, wave=wb, nx_lo=nx(-hw, hw) + 2, seed=seed + 3, res=0.01))
    # torn tails
    rng = np.random.default_rng(seed)
    xs = np.linspace(x0, x1, 7)
    for k in range(6):
        a, b = xs[k] + 0.004, xs[k + 1] - 0.004
        L = rng.uniform(0.08, 0.25) if k not in (1, 4) else rng.uniform(0.2, 0.3)
        parts.append(cloth_strip(mat, a, b, zb + 0.25 - L, zb + 0.26, t=t, wave=wb if k in (2, 3) else wave, nx_lo=4, seed=seed + 10 + k, res=0.01,
                                 taper=lambda u, r=rng.uniform(0.3, 0.7): 1 - u * (1 - r)))
    # a darker, scorched-looking hem round the hole where it was hacked out, and darker old stitch lines at the hem
    ring = []
    for (a, b, c, d) in ((-hw, -hw - 0.03, hz - hh - 0.03, hz + hh + 0.03), (hw, hw + 0.03, hz - hh - 0.03, hz + hh + 0.03)):
        ring.append(rect(min(a, b), max(a, b), c, d))
    ring.append(rect(-hw, hw, hz + hh, hz + hh + 0.03))
    ring.append(rect(-hw, hw, hz - hh - 0.03, hz - hh))
    for k, r in enumerate(ring):
        parts += both_faces("banner_red_hem", r, 0.0, t, bend, seed + 30 + 2 * k, thick=0.0006, res=0.008)
    return parts, wave, bend, zb


@piece("hollow_banner_hanging", "banners", **T())
def hollow_banner_hanging(seed=13100):
    """The Hollow Banners' old war banner hung up over their crates: faded red, 1.1 m wide, its middle cut clean out
    in a square, the foot torn into tails, nailed to a pole crossbar that hangs from a cord loop. Pivot: the top of the
    cord loop (the nail or beam it hangs from); everything hangs below z = 0."""
    parts = []
    bar = 1.24
    parts.append(pole(WOODW, (-bar / 2, 0, -0.32), (bar / 2, 0, -0.32), 0.022, seed=seed, segs=7))
    for x in (-bar / 2, bar / 2):
        parts.append(wire("cord", [(x * 0.94, 0, -0.30), (x * 0.94, 0, -0.34)], 0.006, segs=4, n_lo=2, n_hi=6, seed=seed + 2, up=(1, 0, 0)))
    # cord: two legs up to the loop
    parts.append(wire("cord", [(-0.5, 0, -0.31), (-0.25, 0, -0.17), (0.0, 0, -0.02)], 0.005, segs=4, n_lo=3, n_hi=40, seed=seed + 3, up=(0, 1, 0)))
    parts.append(wire("cord", [(0.5, 0, -0.31), (0.25, 0, -0.17), (0.0, 0, -0.02)], 0.005, segs=4, n_lo=3, n_hi=40, seed=seed + 4, up=(0, 1, 0)))
    parts.append(wire("cord", [(-0.015, 0, -0.03), (-0.012, 0, 0.0), (0.012, 0, 0.0), (0.015, 0, -0.03)], 0.005, segs=4, n_lo=4, n_hi=12, seed=seed + 5, up=(0, 1, 0)))
    cloth, wave, bend, zb = hollow_cloth(seed + 20, top=-0.32 + 0.025)
    parts += cloth
    # nails through the top hem into the bar
    for k, x in enumerate(np.linspace(-0.48, 0.48, 5)):
        parts.append(solid("ironw", [(0.0, 0.0), (0.007, 0.0), (0.007, 0.003), (0.0, 0.003)], segs=6, seed=seed + 60 + k)
                     .rot(90, "X").move(x, -0.026, -0.34))
    return parts


@piece("hollow_banner_strip", "banners", **T(size=512, cage=0.008, ray=0.02))
def hollow_banner_strip(seed=13200):
    """A tie-back cut from the same faded red war banner: a strip knotted twice round a tent pole (the pole is not
    part of the piece, 0.06 m), its two ends hanging, the cut edge of the hole still showing as a straight dark hem
    along one end. Pivot: the centre of the knot, around a vertical pole at the origin."""
    parts = []
    R = 0.034
    # two wraps round the pole
    for k, z in enumerate((-0.01, 0.025)):
        parts.append(hoop("banner_red_faded", R, z, 0.04, t=0.003, segs=10, seed=seed + k))
    # the knot
    parts.append(blob("banner_red_faded", (0.05, 0.034, 0.042), seed=seed + 5, segs=8, lat=4, lumpy=0.004).move(0, -R - 0.01, 0.0))
    # the two hanging ends, one longer
    for k, (x, L, sh) in enumerate(((-0.025, 0.42, 0.012), (0.028, 0.3, -0.01))):
        p = cloth_strip("banner_red_faded", x - 0.024, x + 0.024, -L, 0.03, t=0.004, nx_lo=3, seed=seed + 10 + k, res=0.008,
                        wave=lambda xx, s=sh: s * np.sin(xx * 40.0), taper=lambda u: 1.0 - 0.25 * u)
        parts.append(p.move(0, -R - 0.016, 0.0))
    # the hacked-out edge of the hole along the long end: a darker hem
    parts.append(relief("cloth_old", rect(-0.05, -0.0, -0.42, -0.385), 0.0006, (0, -R - 0.016 - 0.003, 0), (1, 0, 0), (0, 0, 1), res=0.006, seed=seed + 20))
    return parts
