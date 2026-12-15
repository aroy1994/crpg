"""'The Night Before' (Blender-2 section 3; docs/systems/batch-10.md BB-2): Harrow's hirelings come for the evidence and
the witnesses at night, in Silverdell (the manor yard or the chapel). Defenders throw up what they have: trestle
barricades, a heaped table-and-barrel barricade, a handcart turned on its side, a barred and shored door; torches
dropped in the fight. Old Dell timber is silvered oak (woodw), as the Dressing set. Front faces -Y (toward the
attackers). Flames are the only emissive part."""
from common import *


def T(**o):
    d = dict(size=1024, cage=0.03, ray=0.08); d.update(o); return d


def ground_trim(parts):
    """Chips, chamfers and roughness pushed a few corners 2-4 cm below the ground; trim them flat on z = 0 (low and
    high meshes alike, so the bake still matches) so nothing sinks into a paved yard or a floor."""
    for p in parts:
        for attr in ("lv", "hv"):
            v = getattr(p, attr)
            if v is not None and len(v):
                v = np.array(v, dtype=np.float64)
                v[:, 2] = np.maximum(v[:, 2], 0.0)
                setattr(p, attr, v)
    return parts


def nail_heads(mat, pts, seed):
    return [solid(mat, [(0.0, 0.0), (0.007, 0.0), (0.0065, 0.002), (0.0, 0.003)], segs=6, seed=seed + k, rough=0.0003).rot(90, "X").move(*p)
            for k, p in enumerate(pts)]


# ---- barricades ----------------------------------------------------------------------------------------------------------

def trestle(x, seed, h=1.0, spread=0.32):
    """A sawhorse: a top beam along Y and two pairs of splayed legs."""
    parts = [beam_between(WOODW, (x, -0.34, h - 0.05), (x, 0.34, h - 0.05), 0.1, 0.1, seed=seed, chamfer=0.015, chip=0.012)]
    for i, y in enumerate((-0.27, 0.27)):
        for j, sx in enumerate((-1, 1)):
            parts.append(beam_between(WOODW, (x + sx * spread / 2, y + 0.02 * np.sign(y), 0.0), (x + sx * 0.03, y, h - 0.06), 0.07, 0.07,
                                      up=(0, 1, 0), seed=seed + 1 + 2 * i + j, chamfer=0.012, chip=0.01))
        parts.append(beam_between(WOODW, (x - spread * 0.32, y, 0.38), (x + spread * 0.32, y, 0.38), 0.05, 0.03, up=(0, 1, 0), seed=seed + 6 + i, chamfer=0.008))
    return parts


@piece("barricade_trestle", "night", **T())
def barricade_trestle(seed=9300):
    """A street barricade: two sawhorses with three heavy planks nailed across their -Y faces and a fourth propped
    slanting against them, 2.4 m wide and waist-to-chest high."""
    parts = []
    for i, x in enumerate((-0.85, 0.85)):
        parts += trestle(x, seed + 10 * i)
    rg = np.random.default_rng(seed)
    yf = -0.37
    for k, z in enumerate((0.32, 0.62, 0.92)):
        a = rg.uniform(-0.04, 0.04)
        p0 = (-1.2, yf - 0.02 * k, z - a); p1 = (1.2, yf - 0.02 * k, z + a)
        parts.append(plank(RAWW if k == 1 else WOODW, p0, p1, 0.22, 0.045, up=(0, -1, 0), seed=seed + 30 + k, chip=0.012))
        parts += nail_heads("ironw", [(x, yf - 0.02 * k - 0.024, z + (0.04 if x > 0 else -0.04) * 0) for x in (-0.85, 0.85)], seed + 40 + 2 * k)
    # a loose plank leaning across the front
    parts.append(plank(WOODW, (-0.4, -0.8, 0.065), (0.55, -0.45, 1.0), 0.2, 0.04, up=(0, -1, 0.4), seed=seed + 50, chip=0.012))
    return parts


def barrel(seed, h=0.82, r=0.29):
    k = r / 0.2; kz = h / 0.55
    prof = [(0.0, 0.012), (0.15, 0.012), (0.152, 0.0), (0.165, 0.0), (0.188, 0.14), (0.2, 0.275), (0.188, 0.41), (0.165, 0.55), (0.152, 0.55), (0.15, 0.538), (0.0, 0.538)]
    parts = [solid(WOODD, [(a * k, b * kz) for a, b in prof], segs=16, seed=seed, rough=0.002, disp=staves(16, 0.004, 0.006))]
    for i, (z, rr) in enumerate(((0.035, 0.172), (0.15, 0.191), (0.38, 0.192), (0.495, 0.173))):
        parts.append(hoop("ironw", rr * k, z * kz, 0.03 * kz, t=0.005, segs=16, seed=seed + 1 + i))
    return parts


def crate(w, d, h, seed, mat=WOODW, bat=0.06):
    t = 0.02
    parts = [bx(mat, w - 2 * t, d - 2 * t, h - t, ch=0.006, seed=seed)]
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        parts.append(bx(mat, bat, bat, h, ch=0.006, seed=seed + 1 + i).move(sx * (w - bat) / 2, sy * (d - bat) / 2, 0))
    for i, z in enumerate((0.0, h - bat)):
        for s in (-1, 1):
            parts.append(bx(mat, w - 2 * bat + 0.004, t * 1.6, bat, ch=0.004, seed=seed + 6 + i + s).move(0, s * (d - t * 1.6) / 2, z))
            parts.append(bx(mat, t * 1.6, d - 2 * bat + 0.004, bat, ch=0.004, seed=seed + 10 + i + s).move(s * (w - t * 1.6) / 2, 0, z))
    for i, x in enumerate((-w * 0.3, 0.0, w * 0.3)):
        parts.append(bx(mat, bat * 1.3, d - 0.01, t, ch=0.004, seed=seed + 14 + i).move(x, 0, h - t * 0.4))
    return parts


def table_parts(seed):
    """Dressing's outdoor plank table (../Dressing/pieces.py, table), 1.6 x 0.9 x 0.83."""
    parts = []
    for i in range(4):
        y = -0.3375 + i * 0.225
        parts.append(plank(WOODW, (-0.8, y, 0.79), (0.8, y, 0.79), 0.218, 0.08, seed=seed + i, chip=0.008))
    for x in (-0.62, 0.62):
        parts.append(plank(WOODW, (x, -0.42, 0.715), (x, 0.42, 0.715), 0.07, 0.07, seed=seed + 10 + int(x > 0)))
    for i, (x, y) in enumerate([(-0.7, -0.35), (0.7, -0.35), (-0.7, 0.35), (0.7, 0.35)]):
        parts.append(post(WOODW, x, y, 0.0, 0.75, 0.09, seed=seed + 20 + i))
    for y in (-0.35, 0.35):
        parts.append(plank(WOODW, (-0.66, y, 0.62), (0.66, y, 0.62), 0.04, 0.11, seed=seed + 30 + int(y > 0)))
        parts.append(plank(WOODW, (-0.66, y, 0.16), (0.66, y, 0.16), 0.05, 0.06, seed=seed + 32 + int(y > 0)))
    parts.append(plank(WOODW, (0, -0.31, 0.16), (0, 0.31, 0.16), 0.05, 0.06, seed=seed + 40))
    return parts


@piece("barricade_heap", "night", **T())
def barricade_heap(seed=9310):
    """A yard barricade of whatever was to hand: the outdoor table tipped on its side as a shield (top to the front),
    two barrels and a crate behind and beside it, grain sacks stuffed into the gaps."""
    parts = []
    # the table on its side: its top faces -Y, legs point back (+Y)
    for p in table_parts(seed):
        p.rot(90, "X").move(0, -0.02 + 0.83 - 0.83, 0.45)
        parts.append(p)
    for p in parts:
        p.move(-0.25, -0.0, 0.0)
    # (after the turn the top's face is at y = -0.83; bring the whole table forward so the top sits on y = -0.35)
    for p in parts:
        p.move(0, 0.48, 0.0)
    rg = np.random.default_rng(seed)
    for k, (x, y, lean) in enumerate(((0.95, 0.05, 0.0), (0.85, 0.65, 0.0))):
        for p in barrel(seed + 20 + 10 * k):
            parts.append(p.move(x, y, 0.0))
    for p in crate(0.62, 0.48, 0.48, seed + 50):
        parts.append(p.rot(8, "Z").move(-0.55, 0.85, 0.0))
    for k, (x, y, h, lean) in enumerate(((-1.3, -0.2, 0.72, 6.0), (0.4, -0.68, 0.68, -8.0))):
        for p in sack_standing(h=h, r=0.25, seed=seed + 60 + 5 * k, lean=lean):
            parts.append(p.move(x, y, 0.0))
    for p in sack_lying(0.8, 0.46, 0.3, seed=seed + 70):
        parts.append(p.rot(-20, "Z").move(-0.5, -0.7, 0.0))
    return ground_trim(parts)


# ---- the overturned cart ---------------------------------------------------------------------------------------------------

def cart_parts(seed=8170):
    """Dressing's two-wheeled handcart (../Dressing/pieces.py, cart), at the same scale (Dressing fitted it 0.958 in
    depth), without its prop leg."""
    parts = []
    for i in range(5):
        y = -0.44 + i * 0.22
        parts.append(plank(WOODW, (-0.8, y, 0.62), (0.8, y, 0.62), 0.215, 0.04, seed=seed + i, chip=0.008))
    for i, y in enumerate((-0.35, 0.35)):
        parts.append(beam_between(WOODW, (-0.85, y, 0.565), (2.3, y, 0.565), 0.07, 0.07, up=(0, 0, 1), seed=seed + 10 + i, taper=0.25, chamfer=0.015, chip=0.012))
        parts.append(solid(WOODW, [(0.0, 0.0), (0.028, 0.0), (0.03, 0.1), (0.026, 0.2), (0.0, 0.2)], segs=6, seed=seed + 12 + i).rot(90, "Y").move(2.1, y, 0.565))
    parts.append(beam_between(WOODW, (1.6, -0.39, 0.565), (1.6, 0.39, 0.565), 0.05, 0.05, seed=seed + 14, chamfer=0.01))
    parts.append(beam_between(WOODW, (0, -0.6, 0.5), (0, 0.6, 0.5), 0.09, 0.08, seed=seed + 15, chamfer=0.015))
    for i, y in enumerate((-0.53, 0.53)):
        parts.append(plank(WOODW, (-0.8, y, 0.9), (0.8, y, 0.9), 0.04, 0.22, seed=seed + 20 + i))
        parts.append(plank(WOODW, (-0.8, y, 1.08), (0.8, y, 1.08), 0.04, 0.1, seed=seed + 22 + i))
        for j, x in enumerate((-0.75, -0.25, 0.25, 0.75)):
            parts.append(post(WOODW, x, y * 1.06, 0.6, 1.15, 0.045, seed=seed + 30 + j + 4 * i))
    for i, x in enumerate((-0.78, 0.78)):
        parts.append(beam_between(WOODW, (x, -0.5, 0.84), (x, 0.5, 0.84), 0.035, 0.24, up=(0, 0, 1), seed=seed + 40 + i, chamfer=0.008, chip=0.01))
    for i, y in enumerate((-0.645, 0.645)):
        parts += [p.move(0, y, 0.5) for p in wheel(0.5, 0.075, 8, seed=seed + 50 + 30 * i, hub_len=0.15)]
    M = np.diag([1.0, 0.958, 1.0, 1.0])
    for p in parts:
        p.xf(M)
    return parts


@piece("cart_overturned", "night", **T())
def cart_overturned(seed=9320):
    """Dressing's handcart turned on its side for a barricade: it lies on its +Y wheel and side rail, the bed standing
    up as a wall facing -Y, the shafts sticking out level, a sideboard plank knocked loose, two sacks spilled."""
    parts = cart_parts()
    for p in parts:
        p.move(-0.72, 0, -0.565).rot(-84, "X")          # roll toward +Y: the bed's underside faces -Y
    lo = min(float(p.lv[:, 2].min()) for p in parts if p.lv is not None)
    for p in parts:
        p.move(0, 0, -lo)
    # a sideboard plank knocked off, lying in front
    parts.append(plank(WOODW, (-1.25, -0.95, 0.03), (0.2, -1.12, 0.022), 0.22, 0.04, up=(0, 0, 1), seed=seed + 5, chip=0.012))
    for p in sack_lying(0.78, 0.46, 0.3, seed=seed + 10):
        parts.append(p.rot(70, "Z").move(-0.9, 0.95, 0.0))
    for p in sack_standing(h=0.7, r=0.25, seed=seed + 20, lean=14):
        parts.append(p.move(0.35, 1.05, 0.0))
    return ground_trim(parts)


# ---- the door brace --------------------------------------------------------------------------------------------------------

@piece("door_brace", "night", **T())
def door_brace(seed=9330):
    """A door barred and shored from inside: an oak bar dropped into two iron brackets (spiked into the frame at
    x = +-0.78 m), and two raking shores from the floor wedged under the bar, their feet held by a cleat. Pivot: the
    door's inside face (y = 0) at floor level, middle of the door; the brace stands on the -Y side."""
    parts = []
    zb = 1.0
    for i, x in enumerate((-0.78, 0.78)):
        # bracket: a plate on the frame and an open U the bar drops into
        parts.append(bx("ironw", 0.06, 0.012, 0.22, ch=0.002, seed=seed + i).move(x, -0.006, zb - 0.12))
        parts.append(strap("ironw", rounded([(x, -0.012, zb - 0.134), (x, -0.141, zb - 0.134), (x, -0.141, zb + 0.04)], 0.015), 0.012, 0.05, n_lo=8, up=(1, 0, 0), seed=seed + 2 + i))
        parts += nail_heads("ironw", [(x, -0.013, zb - 0.2), (x, -0.013, zb + 0.06)], seed + 4 + 2 * i)
    parts.append(beam_between(WOODD, (-1.0, -0.07, zb - 0.06), (1.0, -0.07, zb - 0.06), 0.11, 0.13, seed=seed + 10, chamfer=0.018, chip=0.014))
    # the shores and their floor cleat
    for i, x in enumerate((-0.42, 0.42)):
        parts.append(beam_between(WOODW, (x * 1.1, -1.15, 0.0), (x, -0.15, zb - 0.06), 0.1, 0.09, up=(0, 0, 1), seed=seed + 20 + i, chamfer=0.016, chip=0.014))
        parts.append(bx(WOODD, 0.12, 0.08, 0.06, ch=0.01, seed=seed + 24 + i).move(x * 1.08, -0.12, zb - 0.06 - 0.12))   # wedge under the bar
    parts.append(beam_between(WOODD, (-0.7, -1.27, 0.04), (0.7, -1.27, 0.04), 0.09, 0.08, seed=seed + 30, chamfer=0.014, chip=0.012))
    parts += nail_heads("ironw", [(-0.46, -1.312, 0.06), (0.46, -1.312, 0.06)], seed + 32)
    return ground_trim(parts)


# ---- torches ---------------------------------------------------------------------------------------------------------------

def flame(h, r, seed):
    """A torch flame standing upright from z = 0: a main tongue and three smaller licks round it."""
    rg = np.random.default_rng(seed)
    out = []
    def tongue(hh, rr, s):
        prof = [(0.0, 0.0), (rr * 0.85, hh * 0.04), (rr, hh * 0.18), (rr * 0.9, hh * 0.38), (rr * 0.6, hh * 0.62), (rr * 0.28, hh * 0.84), (rr * 0.08, hh * 0.96), (0.0, hh)]
        def disp(a, l, P_):
            return 0.12 * rr * np.sin(P_[:, 2] / hh * 9 + np.arctan2(P_[:, 1], P_[:, 0]) * 2 + s) * smooth(P_[:, 2], hh * 0.2, hh * 0.6)
        return solid("flame_torch", prof, segs=10, seed=s, rough=0.0, disp=disp)
    out.append(tongue(h, r, seed))
    for k in range(3):
        a = 2 * math.pi * k / 3 + rg.uniform(-0.4, 0.4)
        t = tongue(h * rg.uniform(0.45, 0.65), r * 0.55, seed + 1 + k)
        out.append(t.rot(rg.uniform(8, 18), "Y").rot(math.degrees(a), "Z").move(r * 0.45 * math.cos(a), r * 0.45 * math.sin(a), h * 0.04))
    return out


def torch(seed, state="lit"):
    """A hand torch lying on the ground along +X (head at +X): a wooden shaft and a rag head bound with cord and soaked
    in pitch. 'lit': the head is charred and burning (flame upright); 'out': burnt down, black and crumbling."""
    L, hz = 0.55, 0.04
    parts = [solid(DARKW, [(0.0, 0.0), (0.015, 0.0), (0.017, 0.01), (0.014, 0.2), (0.02, 0.4), (0.0, 0.4)], segs=8, seed=seed, rough=0.001)]
    head_mat = "pitch" if state == "lit" else "char"
    s = 1.0 if state == "lit" else 0.8
    parts.append(blob(head_mat, (0.1 * s, 0.1 * s, 0.17 * s), seed + 1, lumpy=0.018, tone=lambda P: 0.3 + 0.3 * fbm(P / 0.03, seed, 2)).move(0, 0, 0.375))
    if state == "lit":
        for i in range(3):
            z = np.linspace(0.39, 0.5, 24); th = (i * 2 * math.pi / 3) + (1 if i % 2 else -1) * 2.2 * (z - 0.39) / 0.11
            rr = 0.05 * np.sin(np.clip((z - 0.38) / 0.17, 0.02, 0.98) * math.pi) ** 0.5 * 1.04 + 0.002
            parts.append(wire("cord", np.stack([rr * np.cos(th), rr * np.sin(th), z], 1), 0.004, segs=3, n_lo=8, n_hi=40, seed=seed + 3 + i, up=(0, 0, 1)))
    # lay it down: shaft along +X, butt on the ground, head propped a little on its own bulk
    out = []
    for p in parts:
        out.append(p.rot(90, "Y").rot(-4, "Y").move(-0.25, 0, 0.0))
    lo = min(float(p.lv[:, 2].min()) for p in out if p.lv is not None)
    for p in out:
        p.move(0, 0, -lo)
    hc = out[1].hv.mean(0)
    if state == "lit":
        out += [f.move(hc[0] + 0.01, hc[1], hc[2] + 0.005) for f in flame(0.2, 0.055, seed + 20)]
    else:
        out.append(blob("ash", (0.16, 0.13, 0.008), seed + 30, segs=10, lat=3, lumpy=0.002).move(hc[0] + 0.03, hc[1], 0.0))
    return out


@piece("torch_dropped_lit", "night", **T(size=512, cage=0.01, ray=0.03, glow=True, glow_strength=1.2, close=True))
def torch_dropped_lit(seed=9340):
    """A torch dropped in the fight, still burning: lying on the ground, its pitch-soaked head flaming upright (the
    flame is the only emissive part). Pivot under the middle of the shaft."""
    return torch(seed, "lit")


@piece("torch_dropped_out", "night", **T(size=512, cage=0.01, ray=0.03, close=True))
def torch_dropped_out(seed=9350):
    """A dropped torch burnt out: the head charred black and crumbling, a little ash under it."""
    return torch(seed, "out")


@piece("torches_scattered", "night", **T(size=1024, cage=0.01, ray=0.03, glow=True, glow_strength=1.2))
def torches_scattered(seed=9360):
    """Three torches dropped where a line broke: one still burning, two burnt out, lying at odd angles over about
    1.3 m. Pivot at the group's middle."""
    out = []
    for k, (x, y, a, state) in enumerate(((-0.35, 0.18, 25, "out"), (0.3, -0.1, -140, "lit"), (0.05, 0.42, 160, "out"))):
        for p in torch(seed + 40 * k, state):
            out.append(p.rot(a, "Z").move(x, y, 0.0))
    return out
