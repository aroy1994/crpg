"""Story objects (Blender-2 section 3), from docs/world/readables.md, docs/systems/batch-10.md (BB-2 "The Night
Before") and docs/story/quest-outline.md. The closed evidence chest, the evidence-room letters and the neutral ledger
already exist in ../Story (strongbox, letters, ledger); these are the variants and the new story items."""
from common import *
from pieces_lore import flat_sheet, wax_seal, tone, folded_letter, three_thorns


def P(**o):
    d = dict(size=512, cage=0.004, ray=0.012, close=True); d.update(o); return d


# ---- the evidence chest, open ------------------------------------------------------------------------------------------

@piece("evidence_chest_open", "story", size=1024, cage=0.012, ray=0.035)
def evidence_chest_open(seed=9200):
    """The evidence chest (M5 evidence room, carried home for the council; Harrow's men come for it in "The Night
    Before"): Story's oak strongbox, same size and ironwork, here with its lid thrown back and its padlock hanging open,
    holding the proof: the paymaster's ledger, a bundle of letters tied with cord, two black-sealed letters and loose
    sheets. (Closed, use ../Story strongbox.)"""
    W, D, H, HL = 0.68, 0.44, 0.4, 0.12
    T_ = 0.03
    parts = [bx(WOODD, W, D, 0.04, ch=0.006, seed=seed).move(0, 0, 0.0)]
    for i, y in enumerate((-D / 2 + T_ / 2, D / 2 - T_ / 2)):
        parts.append(plank(WOODD, (-W / 2, y, H / 2), (W / 2, y, H / 2), T_, H, up=(0, 0, 1), seed=seed + 1 + i, chip=0.005, facet=0.003))
    for i, x in enumerate((-W / 2 + T_ / 2, W / 2 - T_ / 2)):
        parts.append(plank(WOODD, (x, -D / 2 + T_, H / 2), (x, D / 2 - T_, H / 2), T_, H, up=(0, 0, 1), seed=seed + 3 + i, chip=0.005, facet=0.003))
    # boarded ends (as Story's strongbox)
    for k, sx in enumerate((-1, 1)):
        for j, zc in enumerate((0.1, 0.3)):
            parts.append(plank(WOODD, (sx * (W / 2 + 0.006), -D / 2 + 0.008, zc), (sx * (W / 2 + 0.006), D / 2 - 0.008, zc), 0.19, 0.012, up=(1, 0, 0), seed=seed + 60 + 2 * k + j, chip=0.004, facet=0.002))
    # iron: corner brackets low, two straps down the front and back, drop handles
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
        parts.append(bx("ironw", 0.012, 0.09, 0.12, ch=0.002, seed=seed + 10 + i).move(sx * (W / 2 + 0.005), sy * (D / 2 - 0.045), 0.0))
        parts.append(bx("ironw", 0.09, 0.012, 0.12, ch=0.002, seed=seed + 14 + i).move(sx * (W / 2 - 0.045), sy * (D / 2 + 0.005), 0.0))
        parts.append(bx("ironw", 0.012, 0.09, 0.07, ch=0.002, seed=seed + 18 + i).move(sx * (W / 2 + 0.005), sy * (D / 2 - 0.045), H - 0.07))
    for i, x in enumerate((-0.23, 0.23)):
        for sy in (-1, 1):
            parts.append(strap("ironw", [(x, sy * (D / 2 + 0.004), 0.03), (x, sy * (D / 2 + 0.004), H - 0.004)], 0.055, 0.006, n_lo=2, up=(0, sy, 0), seed=seed + 22 + i + sy))
    parts.append(bx("ironw", 0.07, 0.012, 0.06, ch=0.003, seed=seed + 26).move(0, -D / 2 - 0.012, H - 0.075))     # staple plate
    for i, sx in enumerate((-1, 1)):
        parts.append(wire("ironw", [(sx * (W / 2 + 0.016), -0.07, H - 0.06), (sx * (W / 2 + 0.022), -0.06, H - 0.14), (sx * (W / 2 + 0.022), 0.06, H - 0.14), (sx * (W / 2 + 0.016), 0.07, H - 0.06)],
                          0.007, segs=5, n_lo=4, n_hi=30, seed=seed + 28 + i, up=(1, 0, 0)))
    # the open padlock hanging from the staple, shackle swung free
    lock = [bx("ironw", 0.055, 0.025, 0.05, ch=0.008, seed=seed + 30).move(0, 0, -0.05)]
    lock.append(wire("ironw", [(-0.016, 0, 0.0), (-0.016, 0, 0.022), (0.0, 0, 0.036), (0.016, 0, 0.022), (0.016, 0, 0.008)], 0.0045, segs=4, n_lo=5, n_hi=30, seed=seed + 31, up=(0, 1, 0)))
    for p in lock:
        p.rot(-14, "Y").move(0.012, -D / 2 - 0.03, H - 0.06)
    parts += lock
    # lid: boarded, iron edged, thrown back about 105 degrees and resting on its hinges
    lid = [plank(WOODD, (-W / 2 - 0.01, 0.0, HL / 2), (W / 2 + 0.01, 0.0, HL / 2), D + 0.02, HL, up=(0, 0, 1), seed=seed + 40, chip=0.006, facet=0.003)]
    for i, x in enumerate((-0.23, 0.23)):
        lid.append(bx("ironw", 0.055, D + 0.028, 0.008, ch=0.002, seed=seed + 41 + i).move(x, 0, HL))
        lid.append(bx("ironw", 0.055, 0.008, HL, ch=0.002, seed=seed + 43 + i).move(x, -(D + 0.02) / 2 - 0.004, 0.0))
    lid.append(bx("ironw", 0.07, 0.012, 0.13, ch=0.003, seed=seed + 45).move(0, -(D + 0.02) / 2 - 0.006, -0.06))    # the hasp
    for p in lid:
        p.move(0, -(D / 2 + 0.01), 0).rot(-105, "X").move(0, D / 2 + 0.01, H)
    parts += lid
    for i, x in enumerate((-0.2, 0.2)):
        parts.append(rod_between("ironw", (x - 0.03, D / 2 + 0.012, H + 0.004), (x + 0.03, D / 2 + 0.012, H + 0.004), 0.009, segs=6, seed=seed + 47 + i))
    # the contents
    rg = np.random.default_rng(seed)
    z0 = 0.04
    # loose sheets on the bottom, then the ledger lying aslant, the bundle and two sealed letters on top
    for k in range(4):
        s = flat_sheet("paper_old", 0.2, 0.27, t=0.001, zf=lambda x, y, c=rg.uniform(0.004, 0.012): c * (2 * y / 0.27) ** 4, nx_lo=4, ny_lo=4, seed=seed + 50 + k, ragged=0.002)
        parts.append(s.rot(rg.uniform(-20, 20) + 90, "Z").move(rg.uniform(-0.12, 0.12), rg.uniform(-0.06, 0.06), z0 + 0.0015 * k))
    lw, ll, lh = 0.24, 0.32, 0.055
    led = [bx("leather", lw, ll, 0.007, ch=0.002, seed=seed + 60), bx("leather", lw, ll, 0.007, ch=0.002, seed=seed + 61).move(0, 0, lh - 0.007),
           bx("parchment", lw - 0.016, ll - 0.014, lh - 0.012, ch=0.003, seed=seed + 62).move(0.006, 0, 0.006)]
    sp = solid("leather", [(0.0, 0.0), (lh / 2 - 0.003, 0.0), (lh / 2 - 0.002, ll), (0.0, ll)], segs=10, seed=seed + 63, rough=0.0005, sy=0.55)
    led.append(sp.rot(90, "Z").rot(-90, "X").move(-lw / 2 + 0.01, -ll / 2, lh / 2 - 0.003))
    for p in led:
        p.rot(90 - 8, "Z").rot(9, "Y").move(-0.13, 0.02, z0 + 0.012)
    parts += led
    by_ = 0.0; bx_ = 0.14
    for k in range(5):
        pk = flat_sheet("paper_cream", 0.17, 0.11, t=0.007, nx_lo=3, ny_lo=3, seed=seed + 70 + k, rough=0.0003, ragged=0.001)
        parts.append(pk.rot(rg.uniform(-6, 6) + 15, "Z").move(bx_, by_, z0 + 0.006 + k * 0.0075))
    top = z0 + 0.006 + 5 * 0.0075
    c, s_ = math.cos(math.radians(15)), math.sin(math.radians(15))
    R = lambda x, y: (bx_ + x * c - y * s_, by_ + x * s_ + y * c)
    for path in ([(-0.09, 0, -0.03), (-0.087, 0, 0.003), (0.087, 0, 0.003), (0.09, 0, -0.03)], [(0, -0.06, -0.03), (0, -0.057, 0.004), (0, 0.057, 0.004), (0, 0.06, -0.03)]):
        pts = [(R(x, y)[0], R(x, y)[1], top + z) for x, y, z in path]
        parts.append(wire("cord", pts, 0.0022, segs=4, n_lo=4, n_hi=60, seed=seed + 76, up=(0, 0, 1)))
    for k, (x, y, a) in enumerate(((0.03, -0.1, -18), (0.2, 0.1, 30))):
        lp, (sx, sy, sz) = folded_letter("paper_cream", seed=seed + 80 + k)
        sl = wax_seal(0.016, "wax_black", seed + 85 + k, [raven_poly(0.024)], "rsilver")
        grp = lp + [p.move(sx, sy, sz - 0.0004) for p in sl]
        for p in grp:
            p.rot(a, "Z").rot(6 * (1 - 2 * k), "X").move(x, y, top + 0.004 + 0.012 * k)
        parts += grp
    return parts


# ---- Blackwood's purse ---------------------------------------------------------------------------------------------------

@piece("purse_letter", "story", **P(cage=0.008, ray=0.02))
def purse_letter(seed=9210):
    """Blackwood's purse folded in a letter (R19): thick cream paper wrapped round a fat leather purse like a gift,
    folded at the ends, sealed with the black wax raven; the purse's drawstring neck pokes out of one end."""
    w, l, hz = 0.17, 0.12, 0.036
    zf = lambda x, y: hz * np.clip(1 - (np.abs(2 * x / w) ** 3), 0, 1) ** 0.6 * np.clip(1 - (np.abs(2 * y / l) ** 4), 0, 1) ** 0.5
    wrap = flat_sheet("paper_cream", w, l, t=0.0015, zf=zf, nx_lo=19, ny_lo=15, seed=seed, rough=0.0003, ragged=0.0)
    parts = [wrap]
    bend = lambda Q: np.stack([np.zeros(len(Q)), np.zeros(len(Q)), zf(Q[:, 0], Q[:, 1]) + 0.0015], 1)
    # the folded ends: triangular flaps tucked over the parcel at +x and -x
    for sx in (-1, 1):
        flap = ccw([(sx * w / 2, -l / 2 + 0.006), (sx * w / 2, l / 2 - 0.006), (sx * w * 0.2, 0.012), (sx * w * 0.16, -0.008)])
        parts.append(tone(relief("paper_cream", flap, 0.0008, (0, 0, 0), (1, 0, 0), (0, 1, 0), res=0.004, seed=seed + 2 + sx, bend=bend), 0.6))
    # the purse's neck at -y: gathered leather above the paper's edge, cord tied round it, two tails
    neck = solid("leather_tan", [(0.0, 0.0), (0.022, 0.0), (0.016, 0.012), (0.013, 0.02), (0.019, 0.032), (0.024, 0.04), (0.012, 0.044), (0.0, 0.042)],
                 segs=10, seed=seed + 5, rough=0.0012, disp=lambda a, l_, P_: 0.0015 * np.sin(np.arctan2(P_[:, 1], P_[:, 0]) * 9) * smooth(P_[:, 2], 0.024, 0.04))
    parts.append(neck.rot(90, "X").move(0.01, -l / 2 + 0.012, 0.016))
    parts.append(hoop("cord", 0.0145, 0.012, 0.005, t=0.002, segs=8, seed=seed + 6).rot(90, "X").move(0.01, -l / 2 + 0.012, 0.016))
    for k, (dx, dz) in enumerate(((0.03, -0.012), (-0.02, -0.014))):
        parts.append(wire("cord", [(0.01, -l / 2 - 0.004, 0.016), (0.01 + dx * 0.5, -l / 2 - 0.02, 0.008), (0.01 + dx, -l / 2 - 0.035, 0.0015)], 0.0018,
                          segs=4, n_lo=3, n_hi=30, seed=seed + 7 + k, up=(0, 0, 1)))
    seal = wax_seal(0.019, "wax_black", seed + 10, [raven_poly(0.028)], "rsilver")
    parts += [p.rot(-6, "X").move(-0.01, 0.008, hz + 0.0005) for p in seal]
    return parts


# ---- the dropped raven badge ---------------------------------------------------------------------------------------------

def heater(w, h):
    """A heater shield outline, top edge straight, point down, centred on its middle."""
    t = np.linspace(0, 1, 9)
    right = [(w / 2, h / 2 - h * 0.45 * u) for u in np.linspace(0, 1, 3)]
    curve = [(w / 2 * math.cos(a * math.pi / 2), h / 2 - h * 0.45 - h * 0.55 * math.sin(a * math.pi / 2)) for a in t[1:]]
    pts = right + curve
    return ccw(pts + [(-x, y) for x, y in pts[::-1]][1:-1] + [(-w / 2, h / 2)])


@piece("raven_badge", "story", **P(size=256, cage=0.003, ray=0.008))
def raven_badge(seed=9220):
    """The dropped silver-raven badge (BB-2's tell, item.dropped-raven-badge): a small cast-silver shield, House
    Blackwood's arms in enamel (silver raven, wings spread, on black, thin red border), a pin behind, lying on the ground
    a little tipped and scuffed."""
    w, h = 0.04, 0.05
    out = heater(w, h)
    t = 0.0028
    plate = slab("rsilver", out, t, seed=seed, res=0.003, rough=0.00004)
    parts = [plate]
    for k, (d, mat) in enumerate(((-0.0018, "wax_red"), (-0.0032, "blackpaint"))):
        parts.append(relief(mat, grow(out, d), 0.0003 + 0.0002 * k, (0, 0, 0.0028), (1, 0, 0), (0, 1, 0), res=0.001, seed=seed + 1 + k))
    parts.append(relief("rsilver", scale_poly(raven_poly(0.03), 1.0, 0.0, 0.002), 0.0006, (0, 0, 0.0033), (1, 0, 0), (0, 1, 0), res=0.0008, seed=seed + 4))
    # the pin under it
    parts.append(wire("rsilver", [(-0.012, 0.012, -0.0008), (0.0, 0.012, -0.0012), (0.014, 0.012, -0.0008)], 0.0007, segs=4, n_lo=3, n_hi=30, seed=seed + 5, up=(0, 0, 1)))
    parts.append(bx("rsilver", 0.004, 0.004, 0.0015, ch=0.0004, seed=seed + 6).move(-0.012, 0.012, -0.0015))
    for p in parts:
        p.move(0, 0, 0.0016).rot(7, "Y").rot(-4, "X").rot(23, "Z")
    lo = min(float(p.lv[:, 2].min()) for p in parts if p.lv is not None)
    lo = min(lo, min(float(p.hv[:, 2].min()) for p in parts))
    return [p.move(0, 0, -lo) for p in parts]


# ---- ledgers and notes ---------------------------------------------------------------------------------------------------

def scales_emblem(s):
    """House Fennimore's scales (a beam on a post, two pans on cords), about 1 wide at s = 1, centred."""
    polys = [bar_poly((0, -0.42), (0, 0.36), 0.07), bar_poly((-0.42, 0.3), (0.42, 0.3), 0.06), bar_poly((-0.16, -0.42), (0.16, -0.42), 0.07)]
    polys.append(ccw(disc_poly(0.06, 10, 0, 0.38)))
    for sx in (-1, 1):
        x = sx * 0.38
        polys.append(bar_poly((x, 0.3), (x - 0.12, -0.08), 0.025)); polys.append(bar_poly((x, 0.3), (x + 0.12, -0.08), 0.025))
        a = np.linspace(math.pi, 2 * math.pi, 9)
        polys.append(ccw([(x + 0.17 * math.cos(t), -0.08 + 0.1 * math.sin(t)) for t in a]))
    return [scale_poly(p, s) for p in polys]


@piece("penn_ledger", "story", **P())
def penn_ledger(seed=9230):
    """Osric Penn's private ledger (R12, S2): smaller and finer than the paymaster's book, bound in House Fennimore's
    purple leather, a gold tooled border and the bank's scales small on the cover, gilt page edges, a brass clasp."""
    W, L, H = 0.2, 0.27, 0.04
    parts = [bx("leather_purple", W, L, 0.006, ch=0.0018, seed=seed).move(0.004, 0, 0.0),
             bx("leather_purple", W, L, 0.006, ch=0.0018, seed=seed + 1).move(0.004, 0, H - 0.006)]
    block = bx("paper_cream", W - 0.014, L - 0.012, H - 0.012, ch=0.002, seed=seed + 2).move(0.008, 0, 0.006)
    parts.append(block)
    sp = solid("leather_purple", [(0.0, 0.0), (H / 2 - 0.002, 0.0), (H / 2 - 0.0015, L), (0.0, L)], segs=10, seed=seed + 3, rough=0.0004, sy=0.5)
    parts.append(sp.rot(90, "Z").rot(-90, "X").move(-W / 2 + 0.009, -L / 2, H / 2 - 0.002))
    # spine bands
    for k, y in enumerate((-0.08, 0.0, 0.08)):
        parts.append(solid("leather_purple", [(0.0, 0.0), (H / 2 + 0.0005, 0.0), (H / 2 + 0.0005, 0.007), (0.0, 0.007)], segs=8, seed=seed + 4 + k, sy=0.55)
                     .rot(90, "Y").move(-W / 2 + 0.009, y, H / 2 - 0.002))
    top = H
    # gilt edges on the page block's fore-edge
    parts.append(relief("jgold", ccw([(-L / 2 + 0.008, 0.0075), (L / 2 - 0.008, 0.0075), (L / 2 - 0.008, H - 0.0075), (-L / 2 + 0.008, H - 0.0075)]), 0.0004,
                        (W / 2 + 0.0012, 0, 0), (0, 1, 0), (0, 0, 1), res=0.004, seed=seed + 8))
    # tooled border and the scales, in gold on the front board
    bw = 0.0035; m = 0.012
    for poly in ([(-W / 2 + m, -L / 2 + m), (W / 2 - m, -L / 2 + m), (W / 2 - m, -L / 2 + m + bw), (-W / 2 + m, -L / 2 + m + bw)],
                 [(-W / 2 + m, L / 2 - m - bw), (W / 2 - m, L / 2 - m - bw), (W / 2 - m, L / 2 - m), (-W / 2 + m, L / 2 - m)],
                 [(-W / 2 + m, -L / 2 + m), (-W / 2 + m + bw, -L / 2 + m), (-W / 2 + m + bw, L / 2 - m), (-W / 2 + m, L / 2 - m)],
                 [(W / 2 - m - bw, -L / 2 + m), (W / 2 - m, -L / 2 + m), (W / 2 - m, L / 2 - m), (W / 2 - m - bw, L / 2 - m)]):
        parts.append(relief("jgold", ccw([(a + 0.004, b) for a, b in poly]), 0.0004, (0, 0, top), (1, 0, 0), (0, 1, 0), res=0.004, seed=seed + 9))
    for k, poly in enumerate(scales_emblem(0.075)):
        parts.append(relief("jgold", ccw(scale_poly(poly, 1.0, 0.004, 0.01)), 0.0006, (0, 0, top), (1, 0, 0), (0, 1, 0), res=0.0015, seed=seed + 10 + k))
    # brass clasp from the back board over the fore-edge onto the front
    parts.append(strap("cbrass", rounded([(W / 2 - 0.03, 0.0, -0.0004), (W / 2 + 0.006, 0.0, -0.0004), (W / 2 + 0.008, 0.0, H + 0.0006), (W / 2 - 0.035, 0.0, H + 0.0006)], 0.004),
                       0.022, 0.0018, n_lo=12, up=(0, 0, 1), seed=seed + 30))
    parts.append(solid("cbrass", [(0.0, 0.0), (0.006, 0.0), (0.005, 0.003), (0.0, 0.004)], segs=8, seed=seed + 31).move(W / 2 - 0.03, 0.0, H + 0.002))
    return parts


@piece("vettel_note", "story", **P(size=256, cage=0.006, ray=0.016))
def vettel_note(seed=9240):
    """Vettel's charcoal note (R7): the back of a torn tavern bill, crumpled and flattened again, smeared with a few
    broad charcoal strokes (scrawl, nothing legible)."""
    w, l = 0.13, 0.085
    rg = np.random.default_rng(seed)
    creases = [(rg.uniform(-0.04, 0.04), rg.uniform(-0.03, 0.03), rg.uniform(0, math.pi), rg.uniform(0.002, 0.004)) for _ in range(6)]
    def zf(x, y):
        z = 0.002 + 0.0 * x
        for cx, cy, a, amp in creases:
            d = (x - cx) * math.sin(a) - (y - cy) * math.cos(a)
            z = z + amp * np.exp(-(d / 0.012) ** 2) * (0.8 + 0.2 * np.tanh(d / 0.01))
        return z
    sheet = flat_sheet("paper_grease", w, l, t=0.0008, zf=zf, nx_lo=15, ny_lo=11, res=0.003, seed=seed, rough=0.0003, ragged=0.0)
    parts = [sheet]
    bend = lambda Q: np.stack([np.zeros(len(Q)), np.zeros(len(Q)), zf(Q[:, 0], Q[:, 1]) + 0.0008], 1)
    for k in range(3):
        y0 = 0.022 - k * 0.019 + rg.uniform(-0.003, 0.003)
        xs = np.linspace(-0.05, 0.035 + rg.uniform(-0.01, 0.015) - 0.02 * (k == 2), 22)
        ys = y0 + 0.0018 * np.sin(xs * 260 + k) + 0.004 * (xs + 0.05)
        wd = 0.0028 + 0.0012 * np.sin(xs * 90 + k * 2)
        poly = [(x, y - d / 2) for x, y, d in zip(xs, ys, wd)] + [(x, y + d / 2) for x, y, d in zip(xs[::-1], ys[::-1], wd[::-1])]
        parts.append(relief("charcoal", ccw(poly), 0.0002, (0, 0, 0), (1, 0, 0), (0, 1, 0), res=0.0015, seed=seed + 2 + k, bend=bend))
    # a smudge where a thumb dragged
    parts.append(relief("charcoal", ccw(disc_poly(0.009, 12, 0.042, -0.027, 0.006)), 0.0001, (0, 0, 0), (1, 0, 0), (0, 1, 0), res=0.002, seed=seed + 9, bend=bend))
    return parts


@piece("coombs_notebook", "story", **P())
def coombs_notebook(seed=9250):
    """Foreman Coombs's greasy notebook (R6): a pocket book in soft oiled leather gone dark with handling, the cover's
    long flap wrapped round and tied with a thong, a stub of carpenter's pencil pushed under it, page edges grey with
    grease and the corners curled."""
    W, L, H = 0.1, 0.15, 0.022
    soft = lambda x, y: 0.0012 * np.sin(x * 50 + 1) * np.sin(y * 30) + 0.002 * smooth(np.abs(x) + np.abs(y) * 0.6, 0.08, 0.11)
    parts = [flat_sheet("leather_greasy", W + 0.004, L + 0.004, t=0.003, zf=soft, nx_lo=4, ny_lo=4, seed=seed, rough=0.0006)]
    blk = bx("paper_grease", W - 0.006, L - 0.008, H - 0.007, ch=0.0025, seed=seed + 1).move(0.002, 0, 0.003)
    parts.append(blk)
    topc = flat_sheet("leather_greasy", W + 0.004, L + 0.004, t=0.003, zf=lambda x, y: soft(x, y) + 0.0015 * smooth(x, 0.02, 0.05), nx_lo=4, ny_lo=4, seed=seed + 2, rough=0.0006)
    parts.append(topc.move(0, 0, H - 0.003))
    # the soft spine at -x, wrapping from bottom to top cover
    a = np.linspace(math.pi / 2, 3 * math.pi / 2, 7)
    sp = np.stack([(H / 2) * 0.55 * np.cos(a), H / 2 + (H / 2) * np.sin(a)], 1)
    prof = np.vstack([sp, (sp * [0.8, 1.0])[::-1] * [1.0, 0.86] + [0.0, H * 0.07]])
    parts.append(sweep("leather_greasy", np.stack([np.full(3, -W / 2 - 0.001), np.linspace(L / 2 + 0.002, -L / 2 - 0.002, 3), np.zeros(3)], 1), prof,
                       np.stack([np.full(40, -W / 2 - 0.001), np.linspace(L / 2 + 0.002, -L / 2 - 0.002, 40), np.zeros(40)], 1), mk.round_profile(prof, 0.0015), up=(0, 0, 1), seed=seed + 3))
    # the wrap flap from the back cover's fore-edge over the front
    flap = strap("leather_greasy", rounded([(W / 2 - 0.01, 0.0, 0.0008), (W / 2 + 0.004, 0.0, 0.0008), (W / 2 + 0.006, 0.0, H + 0.0012), (W / 2 - 0.04, 0.0, H + 0.0022)], 0.004),
                 L * 0.86, 0.0022, n_lo=8, up=(0, 0, 1), seed=seed + 4)
    parts.append(flap)
    # the thong: twice round the book, knotted on the flap, tails trailing
    for k, y in enumerate((-0.012, 0.0)):
        path = rounded([(-W / 2 - 0.006, y, H * 0.5), (-W / 2 - 0.004, y, H + 0.0045), (W / 2 + 0.008, y, H + 0.0045), (W / 2 + 0.009, y, -0.0005), (-W / 2 - 0.004, y, -0.0005), (-W / 2 - 0.006, y, H * 0.5)], 0.003)
        parts.append(wire("leather_tan", path, 0.0014, segs=4, n_lo=len(path), n_hi=120, seed=seed + 6 + k, up=(0, 1, 0)))
    parts.append(blob("leather_tan", (0.008, 0.014, 0.004), seed + 8, segs=6, lat=3, lumpy=0.0004).move(0.01, -0.006, H + 0.0035))
    for k, (dx, dy) in enumerate(((0.035, -0.04), (0.05, -0.02))):
        parts.append(wire("leather_tan", [(0.012, -0.008, H + 0.005), (0.012 + dx * 0.5, -0.008 + dy * 0.6, H + 0.004), (0.012 + dx, -0.008 + dy, 0.001)], 0.0012,
                          segs=4, n_lo=3, n_hi=40, seed=seed + 9 + k, up=(0, 0, 1)))
    # pencil stub under the thong
    pen = solid("woodraw", [(0.0, 0.0), (0.004, 0.0), (0.0045, 0.004), (0.0045, 0.055), (0.002, 0.068), (0.0, 0.07)], segs=6, seed=seed + 12, rough=0.0002)
    parts.append(pen.rot(90, "X").rot(-12, "Z").move(-0.02, 0.03, H + 0.0055))
    return parts
