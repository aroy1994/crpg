"""Lore books and notes (Blender-2 section 3). Readables from docs/world/readables.md; seals from
docs/world/heraldry-and-symbols.md. Blank paper everywhere: the words are shown in Unity's reading panel, never on
the model. The closed book and the rolled scroll are not here: the 14 December clutter set already has them
(book_clasped, book_plain, scroll_tied, scroll_roll; see NOTES.md)."""
from common import *


def P(**o):
    d = dict(size=512, cage=0.004, ray=0.012, close=True); d.update(o); return d


# ---- shared paper helpers --------------------------------------------------------------------------------------------

def flat_sheet(mat, w, l, t=0.0012, zf=None, nx_lo=6, ny_lo=6, res=0.005, seed=0, rough=0.0004, ragged=0.0):
    """A sheet lying on z = 0 (w along X, l along Y, t thick). zf(x, y) lifts it (curl, folds, rumples) in both meshes;
    'ragged' nibbles the high mesh's outline in a little (worn, torn edges)."""
    def prof(n):
        xs = np.linspace(-w / 2, w / 2, n)
        return np.vstack([np.stack([xs, np.full(n, -t / 2)], 1), np.stack([xs[::-1], np.full(n, t / 2)], 1)])
    yl = np.linspace(l / 2, -l / 2, ny_lo); yh = np.linspace(l / 2, -l / 2, max(12, int(l / res) + 1))
    path = lambda ys: np.stack([np.zeros(len(ys)), ys, np.full(len(ys), t / 2)], 1)
    def disp(s, tt, P_, N, L, T):
        return fbm(P_ / 0.04 + seed, seed, 3) * rough
    p = sweep(mat, path(yl), prof(nx_lo), path(yh), prof(max(10, int(w / res) + 1)), up=(0, 0, 1), disp=disp, seed=seed)
    ragged = min(ragged, 0.0015)      # deeper nibbles leave the bake rays nothing to hit (black edges)
    if ragged:
        v = p.hv
        ex = np.clip(1 - (w / 2 - np.abs(v[:, 0])) / 0.006, 0, 1); ey = np.clip(1 - (l / 2 - np.abs(v[:, 1])) / 0.006, 0, 1)
        nib = (0.5 + 0.5 * fbm(v * 90.0 + seed, seed + 3, 2)) * ragged
        v[:, 0] -= np.sign(v[:, 0]) * ex * nib; v[:, 1] -= np.sign(v[:, 1]) * ey * nib
    if zf is not None:
        for att in ("lv", "hv"):
            v = getattr(p, att); v[:, 2] += zf(v[:, 0], v[:, 1])
    p.zf = zf
    return p


def on_sheet(zf, lift):
    """bend() for relief(): follows a sheet's zf (relief built on the plane z = 0 facing +Z)."""
    return lambda Q: np.stack([np.zeros(len(Q)), np.zeros(len(Q)), (zf(Q[:, 0], Q[:, 1]) if zf else 0.0 * Q[:, 0]) + 0.0 * lift], 1)


def tone(p, x):
    p.aux = np.tile([x, 0.0, 0.0], (len(p.hv), 1))
    return p


def wax_seal(r, mat, seed=0, emboss=None, emboss_mat=None, lift=0.75, emboss2=None):
    """A blob of sealing wax pressed flat, lying on z = 0, with a raised rim where the seal squeezed it out and the
    device raised on its face ('emboss': outlines about r*1.4 across, lighter so it reads)."""
    prof = [(0.0, 0.0), (r * 1.02, 0.0), (r * 1.1, r * 0.06), (r * 1.06, r * 0.14), (r * 0.9, r * 0.2), (r * 0.84, r * 0.17),
            (r * 0.8, r * 0.15), (0.0, r * 0.15)]
    rg = np.random.default_rng(seed)
    def disp(a, l, P_):
        th = np.arctan2(P_[:, 1], P_[:, 0]); rr = np.hypot(P_[:, 0], P_[:, 1])
        lobe = 0.06 * r * (np.sin(th * 3 + rg.uniform(0, 6)) + 0.6 * np.sin(th * 5 + rg.uniform(0, 6))) * smooth(rr, r * 0.85, r * 1.05)
        return lobe + fbm(P_ / (r * 0.5) + seed, seed, 2) * r * 0.01
    parts = [solid(mat, prof, segs=14, seed=seed, rough=r * 0.02, disp=disp)]
    for i, poly in enumerate(emboss or []):
        e = relief(emboss_mat or mat, poly, r * 0.06, (0, 0, r * 0.15), (1, 0, 0), (0, 1, 0), res=r * 0.025, seed=seed + 1 + i)
        parts.append(tone(e, lift) if emboss_mat is None else e)
    for i, poly in enumerate(emboss2 or []):
        # a second, higher layer (the Collegium's key lies over its book)
        parts.append(tone(relief(mat, poly, r * 0.13, (0, 0, r * 0.15), (1, 0, 0), (0, 1, 0), res=r * 0.025, seed=seed + 20 + i), 0.9))
    return parts


def three_thorns(sc):
    """House Thorne's three thorns, points up, in a row, about 1 wide at sc = 1, centred (as Story's seal)."""
    out = []
    for x in (-0.32, 0.0, 0.32):
        out.append([(a + x, b - 0.42) for a, b in thorn_poly(0.22, 0.84, bend=0.06)])
    return [[(a * sc, b * sc) for a, b in poly] for poly in out]


def folded_letter(mat, w=0.16, l=0.105, h=0.004, seed=0):
    """A letter folded into a flat packet (lying on z = 0, the address side down): the top flap's folded edge and
    point show on top, where the seal goes. Returns (parts, seal centre (x, y, z))."""
    rg = np.random.default_rng(seed)
    zf = lambda x, y: 0.0012 * (2 * x / w) ** 2 + 0.0006 * np.sin(x * 40 + seed) * (y / l)
    body = flat_sheet(mat, w, l, t=h, zf=zf, nx_lo=5, ny_lo=4, seed=seed, rough=0.0003, ragged=0.0008)
    parts = [body]
    # the flap: a sheet folded down from the back edge (+y) to a blunt point just past the middle
    flap = ccw([(-w / 2 + 0.002, l / 2 - 0.001), (w / 2 - 0.002, l / 2 - 0.001), (w * 0.12, -l * 0.08), (0.0, -l * 0.14), (-w * 0.12, -l * 0.08)])
    top = h
    fz = lambda x, y: zf(x, y) + top
    parts.append(tone(relief(mat, flap, 0.0007, (0, 0, 0), (1, 0, 0), (0, 1, 0), res=0.004, seed=seed + 2,
                             bend=lambda Q: np.stack([np.zeros(len(Q)), np.zeros(len(Q)), fz(Q[:, 0], Q[:, 1])], 1)), 0.62))
    return parts, (0.0, -l * 0.1, top + 0.0007 + float(zf(0.0, -l * 0.1)))


def letter(seal_mat, emboss, paper="paper_cream", seed=0, emboss_mat=None, ribbon=None, r=0.021, emboss2=None):
    parts, (sx, sy, sz) = folded_letter(paper, seed=seed)
    if ribbon:
        # a ribbon round the packet across its short way, under the seal, loose ends trailing
        w, l, h = 0.16, 0.105, 0.004
        x0 = 0.0
        path = rounded([(x0, -l / 2 - 0.003, -0.0002), (x0, -l / 2 - 0.0035, h + 0.002), (x0, l / 2 + 0.0035, h + 0.002), (x0, l / 2 + 0.003, -0.0002)], 0.002)
        parts.append(strap(ribbon, path, 0.012, 0.0009, n_lo=len(path), up=(0, 0, 1), seed=seed + 40))
        for k, (dx, dy) in enumerate(((0.045, -0.055), (-0.03, -0.065))):
            parts.append(strap(ribbon, [(0.0, sy, h + 0.003), (dx * 0.5, sy - 0.03, h * 0.6), (dx, sy + dy, 0.0006)], 0.011, 0.0009, n_lo=3,
                               up=(0, 0, 1), seed=seed + 41 + k))
    for p in wax_seal(r, seal_mat, seed + 10, emboss, emboss_mat, emboss2=emboss2):
        parts.append(p.move(sx, sy, sz - 0.0004))
    return parts


# ---- the four sealed letters -------------------------------------------------------------------------------------------

@piece("letter_seal_thorne", "lore", **P())
def letter_seal_thorne(seed=9100):
    """A folded letter sealed in green wax with House Thorne's three thorns (R1, Lady Thorne's order, folded as the
    readable describes; Story's sealed_order is the same order rolled for the road)."""
    return letter("wax_green", three_thorns(0.026), "paper_cream", seed)


@piece("letter_seal_raven", "lore", **P())
def letter_seal_raven(seed=9110):
    """A folded letter sealed in black wax with House Blackwood's silver raven (R8 orders, R19-R21 letters)."""
    return letter("wax_black", [raven_poly(0.032)], "paper_cream", seed, emboss_mat="rsilver")


@piece("letter_seal_ray", "lore", **P())
def letter_seal_ray(seed=9120):
    """A folded letter sealed in gold-brown wax with the Church's Sevenfold Ray (R13 tithe claim, the Bishop's
    letters)."""
    return letter("wax_gold", sevenfold_ray(0.036), "paper_old", seed)


@piece("letter_seal_collegium", "lore", **P())
def letter_seal_collegium(seed=9130):
    """A heavy folded paper tied with blue ribbon and sealed in blue wax with the Collegium's book and key (R4,
    Vance's commission)."""
    book, key = book_and_key(0.036)
    return letter("wax_blue", book, "paper_cream", seed, ribbon="ribbon_blue", emboss2=key)


# ---- open book ---------------------------------------------------------------------------------------------------------

def page_block(mat, side, L, seed):
    """One half of an open book's page block, swept along -Y (so profile x is world +x): the pages dive into the
    gutter, swell, then fall gently to the fore-edge."""
    pts = [(0.006, 0.006), (0.205, 0.006), (0.2075, 0.012), (0.2055, 0.021), (0.2, 0.0245), (0.15, 0.0305), (0.09, 0.0345),
           (0.045, 0.033), (0.02, 0.026), (0.009, 0.016), (0.004, 0.009)]
    if side < 0:
        pts = [(-x, z) for x, z in pts][::-1]
    prof = np.array(pts)
    hi = mk.round_profile(prof, 0.003)
    yl = np.linspace(L / 2, -L / 2, 4); yh = np.linspace(L / 2, -L / 2, int(L / 0.004))
    path = lambda ys: np.stack([np.zeros(len(ys)), ys, np.zeros(len(ys))], 1)
    def disp(s, t, P_, N, Lx, T):
        # fine page lines on the fore-edge and the ends (the high mesh only), and a soft ripple on top
        edge = np.abs(N[:, 2]) < 0.6
        return np.where(edge, 0.00025 * np.sin(P_[:, 2] * 2 * math.pi / 0.0011), 0.0) + fbm(P_ / 0.03 + seed, seed, 3) * 0.0004
    # mk.sweep keeps the profile's own winding (the oriented sweep would turn faces by the path, which sits outside)
    return mk.sweep(mat, path(yl), prof, path(yh), hi, up=(0, 0, 1), disp=disp, seed=seed)


@piece("lore_book_open", "lore", **P(size=512))
def lore_book_open(seed=9140):
    """A lore book lying open (docs/world/lore-books.md): leather boards, two curved page blocks, one page caught half
    turned, a red marker ribbon over the fore-edge. Blank pages. (The clutter set's book_open is two flat blocks; this
    is the readable one the player clicks.)"""
    L = 0.3
    parts = []
    for side in (-1, 1):
        cover = bx("leather", 0.218, L + 0.012, 0.005, ch=0.0015, seed=seed + side)
        parts.append(cover.move(side * 0.117, 0, 0.0))
        parts.append(page_block("parchment", side, L, seed + 4 + side))
    # the spine, bowed under the gutter
    a = np.linspace(math.pi * 1.05, math.pi * 1.95, 7)
    sp = np.stack([0.014 * np.cos(a), 0.0095 + 0.009 * np.sin(a)], 1)
    prof = np.vstack([sp, sp[::-1] * [1.0, 1.0] + [0, 0.004]])
    yl = np.linspace(L / 2 + 0.006, -L / 2 - 0.006, 3)
    parts.append(sweep("leather", np.stack([np.zeros(3), yl, np.zeros(3)], 1), prof, np.stack([np.zeros(40), np.linspace(L / 2 + 0.006, -L / 2 - 0.006, 40), np.zeros(40)], 1),
                       mk.round_profile(prof, 0.002), up=(0, 0, 1), seed=seed + 8))
    # a page caught half turned: rises out of the gutter on the right and arcs over
    t = 0.0022
    th = np.linspace(0.0, 1.0, 26)
    cx = 0.006 + 0.09 * np.sin(th * math.pi * 0.62) - 0.012 * th; cz = 0.03 + 0.085 * np.sin(th * math.pi * 0.5) ** 1.3
    curve = np.stack([cx, cz], 1)
    tg = np.gradient(curve, axis=0); tg /= np.linalg.norm(tg, axis=1, keepdims=True); nn = np.stack([-tg[:, 1], tg[:, 0]], 1)
    band = np.array(ccw(np.vstack([curve + nn * t / 2, (curve - nn * t / 2)[::-1]])))
    lo_band = np.array(ccw(np.vstack([(curve + nn * t / 2)[::5], (curve - nn * t / 2)[::-5]])))
    page = mk.sweep("parchment", np.stack([np.zeros(3), np.linspace(L / 2 - 0.004, -L / 2 + 0.004, 3), np.zeros(3)], 1), lo_band,
                 np.stack([np.zeros(60), np.linspace(L / 2 - 0.004, -L / 2 + 0.004, 60), np.zeros(60)], 1), band, up=(0, 0, 1), seed=seed + 9)
    # its free corner droops a little toward the reader
    for att in ("lv", "hv"):
        v = getattr(page, att); v[:, 2] -= 0.012 * smooth(v[:, 0], 0.03, 0.09) * smooth(-v[:, 1], 0.0, 0.15)
    parts.append(tone(page, 0.62))
    # marker ribbon from the gutter over the bottom edge, lying on the table
    parts.append(strap("leather_red", [(0.004, 0.02, 0.028), (0.006, -0.1, 0.031), (0.01, -0.148, 0.027), (0.014, -0.158, 0.012), (0.02, -0.165, 0.003), (0.03, -0.2, 0.0012)],
                       0.011, 0.0012, n_lo=6, up=(0, 0, 1), seed=seed + 12))
    return parts


# ---- loose papers ------------------------------------------------------------------------------------------------------

@piece("note_loose", "lore", **P(size=256))
def note_loose(seed=9150):
    """A loose note: a small torn sheet, folded once and opened again, the crease still standing (R5 notices, R22's
    unsigned note, any found note)."""
    w, l = 0.15, 0.11
    zf = lambda x, y: 0.006 * np.exp(-np.abs(x) / 0.025) + 0.004 * smooth(y, 0.02, 0.055) * smooth(x, 0.02, 0.075)
    return [flat_sheet("paper_old", w, l, t=0.0008, zf=zf, nx_lo=7, ny_lo=4, seed=seed, rough=0.0003, ragged=0.0015)]


@piece("rubbing_cloth", "lore", **P(size=512, cage=0.005, ray=0.015))
def rubbing_cloth(seed=9160):
    """Wren's charcoal rubbing (R18): old undyed cloth, rumpled, a dark field of charcoal rubbed over the marker stone,
    pale where the cut lines were (rows of breaks, never letters), the cloth's hem worn."""
    w, l = 0.56, 0.42
    # rumples rise off the ground (never below it): soft ridges where the cloth was folded in Wren's pack
    zf = lambda x, y: (0.005 * np.clip(fbm(np.stack([x / 0.12, y / 0.12, np.zeros(len(x))], 1) + seed, seed, 2) + 0.35, 0, None)
                       + 0.0025 * (1 + np.sin(x * 22 + 0.5) * np.cos(y * 17)) + 0.0035 * np.exp(-np.abs(x) / 0.02))
    cloth = flat_sheet("cloth_old", w, l, t=0.0016, zf=zf, nx_lo=9, ny_lo=7, res=0.006, seed=seed, rough=0.0006, ragged=0.006)
    parts = [cloth]
    bend = lambda Q: np.stack([np.zeros(len(Q)), np.zeros(len(Q)), zf(Q[:, 0], Q[:, 1]) + 0.0016 + 0.0009], 1)
    rg = np.random.default_rng(seed)
    # the rubbed field: a rough-edged dark rectangle (charcoal stops short of the cloth's edges)
    edge = []
    for (x0, y0), (x1, y1) in (((-0.22, -0.15), (0.22, -0.15)), ((0.22, -0.15), (0.22, 0.17)), ((0.22, 0.17), (-0.22, 0.17)), ((-0.22, 0.17), (-0.22, -0.15))):
        for t_ in np.linspace(0, 1, 9)[:-1]:
            edge.append((x0 + (x1 - x0) * t_ + rg.uniform(-0.006, 0.006), y0 + (y1 - y0) * t_ + rg.uniform(-0.006, 0.006)))
    parts.append(relief("charcoal", ccw(edge), 0.0003, (0, 0, 0), (1, 0, 0), (0, 1, 0), res=0.006, seed=seed + 1, bend=bend))
    # pale breaks in the charcoal where the stone was cut: a heading row and rows below it (dashes, not letters)
    lift = lambda Q: bend(Q) + np.array([0, 0, 0.0005])
    y = 0.12
    for row in range(7):
        x = -0.19 + rg.uniform(0, 0.02)
        hgt = 0.014 if row == 0 else 0.006
        while x < 0.18:
            ln = rg.uniform(0.05, 0.13) * (1.6 if row == 0 else 1.0)
            x1 = min(0.19, x + ln)
            parts.append(relief("cloth_old", ccw([(x, y), (x1, y + rg.uniform(-0.002, 0.002)), (x1, y + hgt), (x, y + hgt)]), 0.0002,
                                (0, 0, 0), (1, 0, 0), (0, 1, 0), res=0.006, seed=seed + 10 + row, bend=lift))
            x = x1 + rg.uniform(0.014, 0.024)
        y -= 0.036 if row == 0 else 0.03
        if row == 0:
            y -= 0.012
    return parts


def notice(w, l, seed, mat="paper_old", border=None, curl=0.006):
    """A sheet pinned flat to a board: built lying down, then stood up on the board's face (y = 0, facing -Y) with
    its bottom edge on z = 0. Tacks at the top corners; the bottom corners curl off the board."""
    zf = lambda x, y: curl * smooth(-y, l * 0.25, l / 2) * (0.4 + 0.6 * smooth(np.abs(x), w * 0.15, w / 2)) + 0.0006
    sh = flat_sheet(mat, w, l, t=0.0009, zf=zf, nx_lo=5, ny_lo=5, seed=seed, rough=0.0003, ragged=0.003)
    parts = [sh]
    bend = lambda Q: np.stack([np.zeros(len(Q)), np.zeros(len(Q)), zf(Q[:, 0], Q[:, 1]) + 0.0009], 1)
    if border:
        bw = 0.012
        for poly in ([(-w / 2 + 0.006, -l / 2 + 0.006), (w / 2 - 0.006, -l / 2 + 0.006), (w / 2 - 0.006, -l / 2 + 0.006 + bw), (-w / 2 + 0.006, -l / 2 + 0.006 + bw)],
                     [(-w / 2 + 0.006, l / 2 - 0.006 - bw), (w / 2 - 0.006, l / 2 - 0.006 - bw), (w / 2 - 0.006, l / 2 - 0.006), (-w / 2 + 0.006, l / 2 - 0.006)],
                     [(-w / 2 + 0.006, -l / 2 + 0.006), (-w / 2 + 0.006 + bw, -l / 2 + 0.006), (-w / 2 + 0.006 + bw, l / 2 - 0.006), (-w / 2 + 0.006, l / 2 - 0.006)],
                     [(w / 2 - 0.006 - bw, -l / 2 + 0.006), (w / 2 - 0.006, -l / 2 + 0.006), (w / 2 - 0.006, l / 2 - 0.006), (w / 2 - 0.006 - bw, l / 2 - 0.006)]):
            parts.append(relief(border, ccw(poly), 0.0002, (0, 0, 0), (1, 0, 0), (0, 1, 0), res=0.006, seed=seed + 3, bend=bend))
    for k, (x, y) in enumerate(((-w / 2 + 0.018, l / 2 - 0.016), (w / 2 - 0.018, l / 2 - 0.016))):
        tack = solid("ironw", [(0.0, 0.0), (0.0055, 0.0), (0.006, 0.0012), (0.004, 0.0022), (0.0, 0.0025)], segs=8, seed=seed + 5 + k, rough=0.0001)
        parts.append(tack.move(x, y, float(zf(np.array([x]), np.array([y]))[0]) + 0.0009))
    out = []
    for p in parts:
        out.append(p.move(0, l / 2, 0).rot(90, "X"))
    return out


@piece("notice_sheet", "lore", **P(size=256))
def notice_sheet(seed=9170):
    """One notice tacked to a board (R5): pivot at the middle of its bottom edge on the board's face; it faces -Y."""
    return notice(0.2, 0.27, seed)


@piece("notice_sheets", "lore", **P(size=512))
def notice_sheets(seed=9180):
    """The Lucky Strike notice board's papers (R5) and the Ashen proclamation (R3, red-bordered): five sheets of
    different sizes tacked up, overlapping a little. Pivot at the middle of the group's bottom on the board's face."""
    out = []
    layout = [(-0.29, 0.03, 0.2, 0.26, "paper_old", None, 0.0, 0.0), (-0.06, 0.12, 0.17, 0.2, "paper_cream", None, 2.5, 0.0012),
              (0.17, 0.0, 0.24, 0.33, "paper_cream", "paper_red_border", -1.5, 0.0),
              (-0.12, 0.005, 0.14, 0.1, "paper_grease", None, -4.0, 0.0024), (0.0, 0.33, 0.13, 0.11, "paper_old", None, 5.0, 0.0006)]
    for k, (x, z, w, l, mat, border, ang, dy) in enumerate(layout):
        ps = notice(w, l, seed + 10 * k, mat=mat, border="wax_red" if border else None, curl=0.005 + 0.003 * (k % 2))
        for p in ps:
            p.rot(ang, "Y").move(x, -dy, z + 0.006)
        out += ps
    return out
