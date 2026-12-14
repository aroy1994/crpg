"""Sheets 1 to 3: round, heater, kite and buckler in four tiers, and the Blackwood and Hollow Banner variants."""
from common import *

STYLES = {
    "round": dict(ol=lambda: round_outline(0.375), n=8, boss=(0.075, 0.06), rim=0.017),
    "heater": dict(ol=lambda: heater_outline(0.55, 0.70, 0.035), n=6, boss=None, rim=0.014),
    "kite": dict(ol=lambda: kite_outline(0.50, 1.00, 0.05), n=6, boss=None, rim=0.014),
    "buckler": dict(ol=lambda: round_outline(0.15), n=4, boss=(0.06, 0.05), rim=0.012),
}
LOOK = {
    "crude": dict(face="wood_rough", rim="cord", boss="iron_crude", stud=None),
    "common": dict(face="wood", rim="iron", boss="iron", stud=None),
    "fine": dict(face="leather", rim="steel", boss="steel", stud="bronze"),
    "masterwork": dict(face="green", rim="steel_mw", boss="steel_mw", stud="gold"),
    "blackwood": dict(face="black", rim="iron", boss="iron", stud=None),
    "hollow": dict(face="hb_red", rim="iron_crude", boss="iron_crude", stud=None),
}


def back(style, ol, seed):
    """Grip and straps on the bare back. Returns the parts and how far behind the boards the grip centre sits."""
    yb = -PT
    out = boards(ol, "wood_back", seed, yb, front=False, n=STYLES[style]["n"])
    if style in ("round", "buckler"):
        R = ol.hw
        g = min(R * 0.55, 0.14)
        out.append(rod_between("iron", (-g, yb - 0.028, 0), (g, yb - 0.028, 0), 0.008, segs=6, seed=seed + 1, rough=0.0004))
        for k, sg in enumerate((-1, 1)):
            out.append(rod_between("iron", (sg * g, yb + 0.002, 0), (sg * g, yb - 0.03, 0), 0.007, segs=5, seed=seed + 2 + k, rough=0.0004))
        if style == "round":
            out += strap("strap", (-R * 0.7, yb, R * 0.42), (R * 0.15, yb, R * 0.05), seed + 5, lift=0.035)
            out += strap("strap", (-R * 0.5, yb, -R * 0.5), (R * 0.3, yb, -R * 0.4), seed + 9, lift=0.02)
        return out, 0.028
    H = ol.top(0) - ol.bot(0)
    hw = ol.hw
    out += strap("strap", (-hw * 0.6, yb, H * 0.2), (-hw * 0.05, yb, H * 0.14), seed + 5, lift=0.04, w=0.045)      # forearm
    out += strap("strap", (hw * 0.15, yb, H * 0.2), (hw * 0.62, yb, H * 0.14), seed + 9, lift=0.03)                # hand grip
    out += strap("strap", (-hw * 0.55, yb, H * 0.04), (hw * 0.5, yb, -H * 0.02), seed + 13, lift=0.012)
    if style == "kite":
        # the long shoulder strap hangs in a loose loop from two rivets
        out += strap("strap", (-hw * 0.55, yb, H * 0.38), (hw * 0.3, yb, -H * 0.22), seed + 20, lift=0.07, w=0.03)
    return out, 0.03


def shield(style, look, seed):
    S, K = STYLES[style], LOOK[look]
    ol = S["ol"]()
    crude = look in ("crude", "hollow")
    face_kw = dict(n=S["n"], step=0.004 if crude else (0.0025 if look == "common" else 0.0))
    if look == "hollow":
        parts = boards(ol, "hb_red", seed, 0.0, pat=lambda sd: wood_pat(sd, 0.0012, chips=0.55), **face_kw)
    elif look in ("crude", "common"):
        parts = boards(ol, K["face"], seed, 0.0, pat=lambda sd: wood_pat(sd, 0.0012 if crude else 0.0006), **face_kw)
    else:
        parts = boards(ol, K["face"], seed, 0.0, pat=lambda sd: skin_pat(sd, 0.0006 if look == "fine" else 0.0003), **face_kw)
    if look == "masterwork" and style in ("heater", "kite"):
        zc = ol.top(0) - (ol.top(0) - ol.bot(0)) * 0.3
        parts = boards(ol, "redbrown", seed, 0.0, pat=lambda sd: skin_pat(sd, 0.0003), zhi=zc, **face_kw)
        parts += boards(ol, "cream", seed, 0.0, pat=lambda sd: skin_pat(sd, 0.0003), zlo=zc, **face_kw)
    b, grip = back(style, ol, seed + 50)
    parts += b
    parts.append(rim(ol, K["rim"], seed + 80, r=S["rim"] * (1.1 if look == "crude" else 1.0), y=-PT / 2, rough=0.0015 if look == "crude" else 0.0005))
    if K["stud"]:
        parts += studs(ol, K["stud"], seed + 100, 0.0, inset=0.09 if style != "buckler" else 0.16, spacing=0.085 if style != "buckler" else 0.06)
    if look in ("common", "hollow", "blackwood") and style != "buckler":
        parts += studs(ol, "iron", seed + 100, -PT / 2 + S["rim"] * 0.75, inset=0.0, r=0.005, spacing=0.11)     # nails in the rim band
    if S["boss"]:
        parts += boss(K["boss"], S["boss"][0], S["boss"][1], 0.0, seed + 120, lumpy=crude)
    if look == "blackwood":
        parts.append(rim(ol, "red", seed + 130, r=0.005, y=0.0, inset=0.085, segs=4, rough=0.0002, n=30).high_only())
        if style == "round":
            parts += raven(0.01, 0.2, 0.2, 0.002, seed + 140)
        else:
            parts += raven(0.02, (ol.top(0) + ol.bot(0)) / 2 + (ol.top(0) - ol.bot(0)) * 0.12, 0.26 if style == "heater" else 0.2, 0.002, seed + 140)
    if look == "hollow" and style != "round":
        # where the badge was chiselled off: a ragged patch of bare pale wood, no shape left in it
        cz = (ol.top(0) + ol.bot(0)) / 2 + (ol.top(0) - ol.bot(0)) * 0.12
        r = rng(seed + 150)
        pts = [(-0.085, 0.07), (-0.02, 0.085), (0.07, 0.075), (0.09, 0.0), (0.075, -0.08), (0.0, -0.09), (-0.08, -0.07), (-0.095, 0.0)]
        pts = [(a + r.uniform(-0.012, 0.012), 0.0045, cz + b + r.uniform(-0.012, 0.012)) for a, b in pts]
        parts.append(poly_panel("bare", pts, (0, 0, 1), wood_pat(seed + 151, 0.0015), res=0.003).high_only())
    return bend(parts, ol, PT + grip)


for _s in STYLES:
    for _t in TIERS:
        piece("shield_%s_%s" % (_s, _t))(lambda _s=_s, _t=_t: shield(_s, _t, 2000 + list(STYLES).index(_s) * 100 + TIERS.index(_t) * 10))
for _k, _s in enumerate(("round", "heater", "kite")):
    piece("shield_%s_blackwood" % _s)(lambda _s=_s, _k=_k: shield(_s, "blackwood", 2500 + _k * 10))
    piece("shield_%s_hollow_banner" % _s)(lambda _s=_s, _k=_k: shield(_s, "hollow", 2600 + _k * 10))
