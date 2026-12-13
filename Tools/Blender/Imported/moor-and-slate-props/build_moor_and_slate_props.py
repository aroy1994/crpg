"""Moor and slate props kit (Sheet 5, moor-and-slate-props-01.png). Accent swapped from heather-violet to muted rust/ochre/slate (violet is Elder-Age only).
Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-12). Not City work.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python THIS.py -- --render --export [--quick]
Needs kitlib.py (same folder). 1 unit = 1 m, Z up in Blender, exported Y-up. Front of every piece faces -Y."""
import os, sys, math, random
ROOT = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ROOT)
from kitlib import *

def build_drystone_wall(M):
    random.seed(31); P = []
    rows = [(0.0, 0.30, 0.60), (0.30, 0.28, 0.55), (0.58, 0.26, 0.50), (0.84, 0.22, 0.45)]
    for ri, (z, h, th) in enumerate(rows):
        x = -1.25; k = 0
        while x < 1.25 - 0.05:
            w = min(random.uniform(0.32, 0.5), 1.25 - x)
            P.append(cbox("dw_s%d_%d" % (ri, k), w - 0.03, th + random.uniform(-0.04, 0.04), h - 0.02, M["rubble"],
                          loc=(x + w / 2, random.uniform(-0.03, 0.03), z + h / 2), rot=(0, random.uniform(-0.05, 0.05), random.uniform(-0.06, 0.06)), bevel=0.03))
            x += w; k += 1
    P.append(box("dw_core", -1.22, 1.22, -0.2, 0.2, 0.02, 1.04, M["rubble"]))
    for i in range(8):
        x = -1.1 + i * 0.315
        P.append(cbox("dw_cope%d" % i, 0.14, 0.42, 0.22, M["cope"], loc=(x, 0, 1.17), rot=(0, random.uniform(-0.2, 0.2), 0), bevel=0.02))
    return finalize("moor_drystone_wall", P, smooth_angle=30)

def build_field_gate(M):
    P = []
    for sx in (-1, 1):
        P.append(box("fg_post%d" % sx, sx * 1.2 - 0.07, sx * 1.2 + 0.07, -0.07, 0.07, 0, 1.25, M["timber"], 0.015))
        P.append(frustum("fg_cap%d" % sx, (sx * 1.2 - 0.07, sx * 1.2 + 0.07, -0.07, 0.07), (sx * 1.2 - 0.02, sx * 1.2 + 0.02, -0.02, 0.02), 1.25, 1.33, M["timber"]))
    for z in (0.2, 0.55, 0.9, 1.12):
        P.append(box("fg_rail%g" % z, -1.13, 1.13, -0.03, 0.03, z, z + 0.09, M["timber"], 0.01))
    P.append(box("fg_mid", -0.04, 0.04, -0.035, 0.035, 0.18, 1.22, M["timber"], 0.01))
    for sx in (-1, 1):
        L = math.hypot(1.0, 0.85); a = math.atan2(0.85, 1.0)
        P.append(cbox("fg_brace%d" % sx, L, 0.05, 0.08, M["timber"], loc=(sx * 0.57, 0.04, 0.67), rot=(0, -a * sx, 0)))
    for z in (0.3, 1.0):
        P.append(box("fg_hinge%g" % z, -1.2, -0.95, -0.045, 0.045, z, z + 0.04, M["iron"]))
    return finalize("moor_field_gate", P)

def build_quarry_cart(M):
    P = [frustum("qc_tub", (-0.6, 0.6, -0.42, 0.42), (-0.78, 0.78, -0.55, 0.55), 0.38, 1.05, M["timber"], 0.02)]
    P.append(box("qc_load", -0.72, 0.72, -0.49, 0.49, 0.9, 1.0, M["stone"]))
    for x in (-0.55, 0.0, 0.55):
        P.append(frustum("qc_strap%g" % x, (x - 0.04, x + 0.04, -0.43, 0.43), (x * 1.3 - 0.04, x * 1.3 + 0.04, -0.565, 0.565), 0.37, 1.06, M["iron"]))
    P.append(box("qc_rim", -0.8, 0.8, -0.57, 0.57, 1.03, 1.08, M["iron"]))
    P[-1]["cut"] = True
    for sx in (-1, 1):
        P.append(lathe("qc_axle%d" % sx, [(0.035, -0.5), (0.035, 0.5)], M["iron"], segs=6, loc=(sx * 0.42, 0, 0.24), rot=(math.pi / 2, 0, 0)))
        for sy in (-1, 1):
            P.append(lathe("qc_wheel%d%d" % (sx, sy), [(0.22, -0.04), (0.24, -0.04), (0.24, 0.04), (0.22, 0.04), (0.0, 0.04)], M["iron"], segs=14,
                           loc=(sx * 0.42, sy * 0.46, 0.25), rot=(math.pi / 2, 0, 0)))
    for sy in (-1, 1):
        P.append(box("qc_rail%d" % sy, -1.0, 1.0, sy * 0.46 - 0.03, sy * 0.46 + 0.03, 0.06, 0.12, M["iron"]))
    for x in (-0.85, -0.3, 0.3, 0.85):
        P.append(box("qc_sleeper%g" % x, x - 0.08, x + 0.08, -0.62, 0.62, 0.0, 0.06, M["timber"], 0.01))
    C = [box("cut_tubhollow", -0.72, 0.72, -0.49, 0.49, 1.0, 1.3, M["void"])]
    return finalize("moor_slate_quarry_cart", P, C)

def build_slate_stack(M):
    random.seed(41); P = []
    z = 0.0
    for i in range(8):
        t = random.uniform(0.05, 0.08); w = random.uniform(0.75, 1.0); d = random.uniform(0.5, 0.65)
        P.append(cbox("ss_slab%d" % i, w, d, t, M["roof"], loc=(random.uniform(-0.05, 0.05), random.uniform(-0.04, 0.04), z + t / 2),
                      rot=(0, 0, random.uniform(-0.25, 0.25)), bevel=0.015))
        z += t - 0.004
    return finalize("moor_split_slate_stack", P, smooth_angle=30)

def build_wool_bale(M):
    me_ob = blob("wb_body", (0, 0, 0.36), (0.47, 0.36, 0.36), M["wool"], 0.04, 2)
    import bmesh as _b
    bm = _b.new(); bm.from_mesh(me_ob.data)
    for v in bm.verts:  # squarish bale: push toward a rounded box
        p = v.co - Vector((0, 0, 0.36))
        q = Vector((p.x / 0.47, p.y / 0.36, p.z / 0.36))
        n = (abs(q.x) ** 4 + abs(q.y) ** 4 + abs(q.z) ** 4) ** 0.25
        if n > 0: q = q / n * (q.length ** 0.0)
        v.co = Vector((q.x * 0.45, q.y * 0.34, max(-0.36, q.z * 0.35))) + Vector((0, 0, 0.36))
    bm.to_mesh(me_ob.data); bm.free()
    P = [me_ob]
    for x in (-0.18, 0.18):
        P.append(lathe("wb_rope%g" % x, [(0.0, 0)], M["rope"], segs=3))  # placeholder removed below
        P.pop()
        pts = [(x, 0.36 * math.cos(a), 0.36 + 0.37 * math.sin(a)) for a in [2 * math.pi * k / 16 for k in range(17)]]
        P.append(tube("wb_rope%g" % x, pts, [0.022] * len(pts), M["rope"], 6))
    pts = [(0.47 * math.cos(a), 0.37 * math.sin(a), 0.36) for a in [2 * math.pi * k / 18 for k in range(19)]]
    P.append(tube("wb_ropeh", pts, [0.022] * len(pts), M["rope"], 6))
    P.append(cbox("wb_mark", 0.18, 0.012, 0.16, M["rust"], loc=(0.12, -0.345, 0.45)))
    return finalize("moor_wool_bale", P, smooth_angle=60)

def build_crook(M):
    pts = [(0, 0, 0.0), (0, 0, 1.3), (0.01, 0, 1.42), (0.05, 0, 1.52), (0.12, 0, 1.58), (0.19, 0, 1.56), (0.22, 0, 1.48), (0.2, 0, 1.40)]
    P = [tube("ck_staff", pts, [0.022, 0.022, 0.021, 0.02, 0.019, 0.018, 0.017, 0.015], M["timber"], 8),
         lathe("ck_wrap", [(0.03, 1.05), (0.03, 1.22), (0.0, 1.22)], M["rust"], segs=8),
         lathe("ck_ferrule", [(0.026, 0.0), (0.026, 0.06), (0.0, 0.06)], M["iron"], segs=8)]
    return finalize("moor_shepherds_crook", P, smooth_angle=60)

def build_marker(M):
    random.seed(51)
    P = [lathe("mk_stone", [(0.34, 0.0), (0.31, 0.7), (0.24, 1.15), (0.12, 1.36), (0.0, 1.4)], M["cope"], segs=8, sx=1.0, sy=0.62)]
    for i in range(9):
        a = 2 * math.pi * i / 9
        P.append(blob("mk_base%d" % i, (0.55 * math.cos(a), 0.45 * math.sin(a), 0.03), (0.14, 0.12, 0.09), M["rubble"], 0.2, 1, zmin=0.0))
    for i in range(7):
        a = 2 * math.pi * i / 7 + 0.3
        P.append(lathe("mk_tuft%d" % i, [(0.07, 0.0), (0.0, 0.22)], M["leaf"], segs=5, loc=(0.42 * math.cos(a), 0.34 * math.sin(a), 0)))
    P.append(cbox("mk_lichen", 0.14, 0.01, 0.12, M["rust"], loc=(0.08, -0.205, 0.75), rot=(0.05, 0, 0)))
    return finalize("moor_wayside_marker", P, smooth_angle=50)

def build_spade(M):
    blade = [(-0.11, 0.30), (0.11, 0.30), (0.11, 0.08), (0.0, 0.0), (-0.11, 0.08)]
    P = [prism("sp_blade", list(reversed(blade)), -0.008, 0.008, M["iron"], 'Y'),
         lathe("sp_socket", [(0.03, 0.28), (0.025, 0.40), (0.0, 0.40)], M["iron"], segs=8),
         lathe("sp_shaft", [(0.02, 0.38), (0.02, 1.0), (0.0, 1.0)], M["timber"], segs=8),
         lathe("sp_wrap", [(0.026, 0.40), (0.026, 0.48), (0.0, 0.48)], M["rust"], segs=8),
         lathe("sp_grip", [(0.022, -0.12), (0.022, 0.12)], M["timber"], segs=8, loc=(0, 0, 1.06), rot=(0, math.pi / 2, 0))]
    return finalize("moor_peat_spade", P, smooth_angle=50)

def build_scales(M):
    P = [box("sc_base", -0.2, 0.2, -0.13, 0.13, 0, 0.05, M["timber"], 0.008),
         box("sc_post", -0.018, 0.018, -0.018, 0.018, 0.05, 0.46, M["timber"]),
         lathe("sc_finial", [(0.02, 0.46), (0.0, 0.5)], M["iron"], segs=6),
         box("sc_beam", -0.22, 0.22, -0.01, 0.01, 0.42, 0.44, M["iron"])]
    for sx in (-1, 1):
        x = sx * 0.2
        for k, (dx, dy) in enumerate(((0.05, 0), (-0.025, 0.043), (-0.025, -0.043))):
            P.append(tube("sc_chain%d%d" % (sx, k), [(x, 0, 0.42), (x + dx, dy, 0.17)], [0.003, 0.003], M["iron"], 4))
        P.append(lathe("sc_pan%d" % sx, [(0.0, 0.14), (0.04, 0.14), (0.075, 0.17), (0.07, 0.172), (0.0, 0.155)], M["pewter"], segs=12, loc=(x, 0, 0)))
    for i, (x, y, s) in enumerate(((0.12, -0.07, 0.035), (0.15, 0.06, 0.028), (-0.14, 0.07, 0.03))):
        P.append(box("sc_weight%d" % i, x - s, x + s, y - s, y + s, 0.05, 0.05 + s * 1.4, M["rust"]))
    return finalize("moor_wool_scales", P, smooth_angle=50)

if __name__ == "__main__":
    run_kit(ROOT, "moor-and-slate-props",
            [("moor-drystone-wall", build_drystone_wall), ("moor-field-gate", build_field_gate), ("moor-slate-quarry-cart", build_quarry_cart),
             ("moor-split-slate-stack", build_slate_stack), ("moor-wool-bale", build_wool_bale), ("moor-shepherds-crook", build_crook),
             ("moor-wayside-marker", build_marker), ("moor-peat-spade", build_spade), ("moor-wool-scales", build_scales)],
            cols=5, gap=0.6, cam_cfg={"alt": (22, -35)})
