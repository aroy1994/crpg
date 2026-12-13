"""Blackwood hall furniture kit (Sheet 6, blackwood-hall-furniture-01.png)
Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-12). Not City work.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python THIS.py -- --render --export [--quick]
Needs kitlib.py (same folder). 1 unit = 1 m, Z up in Blender, exported Y-up. Front of every piece faces -Y."""
import os, sys, math, random
ROOT = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ROOT)
from kitlib import *

def build_table(M):
    P = []
    for i in range(5):
        y = -0.5 + 0.2 * (i + 0.5)
        P.append(box("tb_plank%d" % i, -1.5, 1.5, y - 0.098, y + 0.098, 0.70, 0.78, M["oak"], 0.012))
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * 1.28, sy * 0.36
            P.append(box("tb_leg%d%d" % (sx, sy), x - 0.08, x + 0.08, y - 0.08, y + 0.08, 0.0, 0.70, M["oak"], 0.015))
            P.append(box("tb_iron%d%d" % (sx, sy), x - 0.085, x + 0.085, y - 0.085, y + 0.085, 0.56, 0.66, M["iron"]))
            P.append(box("tb_foot%d%d" % (sx, sy), x - 0.1, x + 0.1, y - 0.1, y + 0.1, 0.0, 0.06, M["iron"]))
        P.append(box("tb_cross%d" % sx, sx * 1.28 - 0.05, sx * 1.28 + 0.05, -0.36, 0.36, 0.14, 0.24, M["oak"], 0.01))
    P.append(box("tb_stretch", -1.28, 1.28, -0.04, 0.04, 0.15, 0.25, M["oak"], 0.01))
    for sy in (-1, 1):
        P.append(box("tb_apron%d" % sy, -1.2, 1.2, sy * 0.36 - 0.03, sy * 0.36 + 0.03, 0.58, 0.70, M["oak"], 0.01))
    return finalize("blackwood_long_table", P)

def build_chair(M):
    P = [box("ch_seat", -0.27, 0.27, -0.27, 0.25, 0.44, 0.5, M["oak"], 0.01)]
    for sx in (-1, 1):
        P.append(box("ch_fleg%d" % sx, sx * 0.25 - 0.03, sx * 0.25 + 0.03, -0.27, -0.21, 0, 0.44, M["oak"], 0.008))
        P.append(box("ch_back%d" % sx, sx * 0.25 - 0.035, sx * 0.25 + 0.035, 0.2, 0.27, 0, 1.25, M["oak"], 0.008))
        P.append(frustum("ch_backcap%d" % sx, (sx * 0.25 - 0.035, sx * 0.25 + 0.035, 0.2, 0.27), (sx * 0.25 - 0.01, sx * 0.25 + 0.01, 0.225, 0.245), 1.25, 1.3, M["oak"]))
        P.append(box("ch_srail%d" % sx, sx * 0.25 - 0.02, sx * 0.25 + 0.02, -0.24, 0.22, 0.12, 0.17, M["oak"]))
        P.append(box("ch_iron%d" % sx, sx * 0.25 - 0.037, sx * 0.25 + 0.037, -0.275, -0.205, 0.05, 0.11, M["iron"]))
    P.append(box("ch_panel", -0.21, 0.21, 0.22, 0.25, 0.55, 1.12, M["iron"]))
    P.append(box("ch_toprail", -0.25, 0.25, 0.205, 0.265, 1.12, 1.2, M["oak"], 0.008))
    P.append(prism("ch_crest", [(-0.25, 1.19), (0.25, 1.19), (0.0, 1.35)], 0.21, 0.26, M["oak"], 'Y'))
    P.append(box("ch_frail", -0.22, 0.22, -0.26, -0.22, 0.12, 0.17, M["oak"]))
    return finalize("blackwood_high_chair", P)

def build_candle_stand(M):
    P = [lathe("cs_shaft", [(0.022, 0.12), (0.022, 1.22), (0.0, 1.22)], M["iron"], segs=8),
         lathe("cs_knop", [(0.0, 0.62), (0.045, 0.66), (0.0, 0.70)], M["iron"], segs=8),
         lathe("cs_pan", [(0.0, 1.20), (0.12, 1.22), (0.13, 1.25), (0.11, 1.24), (0.0, 1.235)], M["iron"], segs=12),
         lathe("cs_candle", [(0.04, 1.235), (0.04, 1.42), (0.0, 1.43)], M["wax"], segs=10),
         lathe("cs_spike", [(0.012, 1.40), (0.0, 1.5)], M["iron"], segs=6),
         lathe("cs_hub", [(0.05, 0.08), (0.05, 0.16), (0.0, 0.16)], M["iron"], segs=8)]
    for k in range(3):
        a = 2 * math.pi * k / 3
        P.append(tube("cs_leg%d" % k, [(0, 0, 0.12), (0.18 * math.cos(a), 0.18 * math.sin(a), 0.06), (0.28 * math.cos(a), 0.28 * math.sin(a), 0.015)], [0.02, 0.018, 0.015], M["iron"], 6))
        P.append(tube("cs_arm%d" % k, [(0.1 * math.cos(a), 0.1 * math.sin(a), 1.24), (0.16 * math.cos(a), 0.16 * math.sin(a), 1.3), (0.15 * math.cos(a), 0.15 * math.sin(a), 1.36)], [0.008] * 3, M["iron"], 5))
    return finalize("blackwood_candle_stand", P, smooth_angle=50)

def build_wine_table(M):
    P = [lathe("wt_top", [(0.0, 0.71), (0.45, 0.71), (0.45, 0.75), (0.0, 0.75)], M["oak"], segs=20, sx=1.0, sy=0.6667)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            P.append(frustum("wt_leg%d%d" % (sx, sy), (sx * 0.25 - 0.035, sx * 0.25 + 0.035, sy * 0.15 - 0.035, sy * 0.15 + 0.035),
                             (sx * 0.22 - 0.03, sx * 0.22 + 0.03, sy * 0.13 - 0.03, sy * 0.13 + 0.03), 0.0, 0.71, M["oak"]))
    P.append(box("wt_strx", -0.24, 0.24, -0.02, 0.02, 0.18, 0.23, M["oak"]))
    P.append(box("wt_stry", -0.02, 0.02, -0.14, 0.14, 0.18, 0.23, M["oak"]))
    P.append(lathe("wt_jug", [(0.0, 0.75), (0.06, 0.75), (0.075, 0.82), (0.045, 0.9), (0.04, 0.95), (0.05, 0.98), (0.0, 0.97)], M["pewter"], segs=12, loc=(-0.15, 0.03, 0)))
    P.append(tube("wt_handle", [(-0.2, 0.03, 0.93), (-0.25, 0.03, 0.9), (-0.24, 0.03, 0.82), (-0.21, 0.03, 0.8)], [0.01] * 4, M["pewter"], 5))
    for i, (x, y) in enumerate(((0.1, -0.08), (0.2, 0.06))):
        P.append(lathe("wt_cup%d" % i, [(0.0, 0.75), (0.03, 0.75), (0.035, 0.83), (0.03, 0.83), (0.0, 0.8)], M["pewter"], segs=10, loc=(x, y, 0)))
    return finalize("blackwood_wine_table", P, smooth_angle=50)

def build_banner(M):
    w, top, bot = 1.0, 2.15, 0.62; t = 0.02
    prof = [(-w / 2, bot), (0.0, bot + 0.28), (w / 2, bot), (w / 2, top), (-w / 2, top)]
    P = [box("bs_foot", -0.2, 0.2, -0.2, 0.2, 0.0, 0.08, M["iron"]),
         lathe("bs_pole", [(0.025, 0.08), (0.025, 2.3), (0.0, 2.3)], M["oak"], segs=8, loc=(0, 0.04, 0)),
         lathe("bs_finial", [(0.03, 2.28), (0.0, 2.4)], M["iron"], segs=6, loc=(0, 0.04, 0)),
         lathe("bs_bar", [(0.018, -0.58), (0.018, 0.58)], M["iron"], segs=8, loc=(0, 0.0, top + 0.03), rot=(0, math.pi / 2, 0))]
    for sx in (-1, 1):
        P.append(lathe("bs_barend%d" % sx, [(0.03, 0.0), (0.0, 0.07)], M["iron"], segs=6, loc=(sx * 0.58, 0, top + 0.03), rot=(0, sx * math.pi / 2, 0)))
    P.append(prism("bs_cloth", list(reversed(prof)), -t / 2, t / 2, M["cloth"], 'Y'))
    P.append(bird_plate("bs_bird_f", 0, 1.55, 0.6, -t / 2, -0.004, M["silver"]))
    P.append(bird_plate("bs_bird_b", 0, 1.55, 0.6, t / 2, 0.004, M["silver"]))
    return finalize("blackwood_banner_stand", P)

def build_hearth(M):
    """Plain stone hearth surround with a RECTANGULAR firebox (1.3 m wide x 0.85 m high, 0.75 m deep). QC fix H1: the old
    arch cylinder cutter and the separate void back-box were removed; the firebox is one clean boolean cut."""
    body = box("hr_body", -1.2, 1.2, -0.35, 0.35, 0.12, 1.75, M["cope"]); body["cut"] = True
    P = [body,
         box("hr_mantel", -1.25, 1.25, -0.42, 0.38, 1.75, 2.0, M["cope"], 0.02),
         box("hr_slab", -1.2, 1.2, -0.85, 0.35, 0.0, 0.12, M["cope"], 0.02)]
    for sx in (-1, 1):
        P.append(box("hr_pier%d" % sx, sx * 1.0 - 0.22, sx * 1.0 + 0.22, -0.42, 0.35, 0.12, 1.75, M["cope"], 0.02))
    C = [box("cut_fire", -0.65, 0.65, -0.6, 0.15, 0.12, 0.97, M["void"])]
    return finalize("blackwood_stone_hearth", P, C)

if __name__ == "__main__":
    run_kit(ROOT, "blackwood-hall-furniture",
            [("blackwood-stone-hearth", build_hearth), ("blackwood-banner-stand", build_banner), ("blackwood-candle-stand", build_candle_stand),
             ("blackwood-long-table", build_table), ("blackwood-wine-table", build_wine_table), ("blackwood-high-chair", build_chair)],
            cols=3, gap=0.9, metal={"blackwood_candle_stand": 0.6}, cam_cfg={"alt": (22, -32), "closeup": ("blackwood_high_chair", 20, 38, 1.5, "preview-chair-closeup.png")})
