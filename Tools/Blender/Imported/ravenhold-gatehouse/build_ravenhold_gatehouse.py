"""Ravenhold gatehouse kit (Sheet 1, ravenhold-gatehouse-01.png)
Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-12). Not City work.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python THIS.py -- --render --export [--quick]
Needs kitlib.py (same folder). 1 unit = 1 m, Z up in Blender, exported Y-up. Front of every piece faces -Y."""
import os, sys, math, random
ROOT = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ROOT)
from kitlib import *

TR = 2.7          # tower radius
TX, TY = 5.6, -1.2  # tower centres (+/-TX, TY)
BW, BD, BH = 3.2, 3.4, 7.0   # gate block half-width, half-depth, eave height
GW, GH = 1.3, 2.6            # gate half-width, spring height (arch apex GH+GW = 3.9)

def build_tower(M):
    body = lathe("tw_body", [(TR, 0.0), (TR, 9.5)], M["stone"], segs=24); body["cut"] = True
    P = [body,
         lathe("tw_plinth", [(3.05, 0.0), (2.75, 1.3), (0.0, 1.3)], M["stone"], segs=24, bevel=0.03),
         lathe("tw_course", [(2.82, 4.6), (2.82, 4.85), (0.0, 4.85)], M["cope"], segs=24),
         lathe("tw_corbel", [(2.7, 8.9), (2.95, 9.5), (2.95, 9.75), (0.0, 9.75)], M["cope"], segs=24),
         lathe("tw_roof", [(3.15, 9.6), (3.15, 9.85), (1.2, 13.4), (0.0, 15.6)], M["roof"], segs=24),
         lathe("tw_finial", [(0.09, 15.4), (0.05, 16.4), (0.0, 16.6)], M["iron"], segs=8)]
    C = []
    for z0, angs in ((2.6, (-90, -30, 30, 150, 210)), (6.2, (-90, -150, -30, 90))):
        for a in angs:
            c = cbox("cut_slit", 1.2, 0.18, 1.15, M["void"], loc=(TR * math.cos(math.radians(a)), TR * math.sin(math.radians(a)), z0 + 0.58),
                     rot=(0, 0, math.radians(a)))
            C.append(c)
    return finalize("ravenhold_gate_tower", P, C)

def arch_pts(r, n=10, z0=GH, base=0.0):
    pts = [(-r, base)]
    for i in range(n + 1):
        a = math.pi - math.pi * i / n; pts.append((r * math.cos(a), z0 + r * math.sin(a)))
    pts.append((r, base)); return pts

def build_gate_block(M):
    body = box("gb_body", -BW, BW, -BD, BD, 0, BH, M["stone"]); body["cut"] = True
    P = [body,
         frustum("gb_plinth", (-BW - 0.25, BW + 0.25, -BD - 0.25, BD + 0.25), (-BW, BW, -BD, BD), 0, 0.9, M["stone"]),
         box("gb_course", -BW - 0.1, BW + 0.1, -BD - 0.1, BD + 0.1, BH - 0.35, BH, M["cope"]),
         mesh_obj("gb_roof", [(-BW - 0.35, -BD - 0.35, BH - 0.05), (BW + 0.35, -BD - 0.35, BH - 0.05), (BW + 0.35, BD + 0.35, BH - 0.05),
                              (-BW - 0.35, BD + 0.35, BH - 0.05), (0, -1.1, BH + 3.1), (0, 1.1, BH + 3.1)],
                  [(0, 3, 2, 1), (0, 1, 4), (1, 2, 5, 4), (2, 3, 5), (3, 0, 4, 5)], M["roof"]),
         box("gb_ridge", -0.12, 0.12, -1.15, 1.15, BH + 3.0, BH + 3.22, M["cope"])]
    # voussoir ring around the gate (front and back), slightly proud
    outer = arch_pts(GW + 0.45); inner = list(reversed(arch_pts(GW)))
    ring = outer + inner
    for nm, y0, y1 in (("gb_vous_f", -BD - 0.12, -BD + 0.05), ("gb_vous_b", BD - 0.05, BD + 0.12)):
        P.append(prism(nm, list(reversed(ring)), y0, y1, M["cope"], 'Y'))
    # iron wall brackets for banners
    for sx in (-1, 1):
        P.append(box("gb_bracket%d" % sx, sx * 2.15 - 0.6, sx * 2.15 + 0.6, -BD - 0.16, -BD, 4.75, 4.85, M["iron"]))
    C = [prism("cut_gate", list(reversed(arch_pts(GW, 12, GH, -0.2))), -BD - 0.5, BD + 0.5, M["void"], 'Y'),
         box("cut_groove", -GW - 0.12, GW + 0.12, -BD + 0.55, -BD + 0.75, -0.2, GH + GW + 0.25, M["iron"])]
    for sx in (-0.85, 0.85):
        C.append(cbox("cut_gslit", 0.18, 1.2, 1.0, M["void"], loc=(sx, -BD, 5.4)))
        C.append(cbox("cut_gslitb", 0.18, 1.2, 1.0, M["void"], loc=(sx, BD, 5.4)))
    return finalize("ravenhold_gate_block", P, C)

def build_portcullis(M):
    P = []; w = GW + 0.08; h = GH + GW + 0.1
    for i in range(7):
        x = -w + (2 * w) * (i + 0.5) / 7
        P.append(box("pc_v%d" % i, x - 0.05, x + 0.05, -0.05, 0.05, 0.22, h, M["iron"]))
        P.append(mesh_obj("pc_spike%d" % i, [(x - 0.05, -0.05, 0.22), (x + 0.05, -0.05, 0.22), (x + 0.05, 0.05, 0.22), (x - 0.05, 0.05, 0.22), (x, 0, 0.0)],
                          [(0, 1, 2, 3), (0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)], M["iron"]))
    for j in range(6):
        z = 0.45 + j * (h - 0.6) / 5
        P.append(box("pc_h%d" % j, -w, w, -0.09, -0.04, z - 0.05, z + 0.05, M["timber"]))
    return finalize("ravenhold_portcullis", P)

def build_banner(M, name="ravenhold_banner_wall", w=0.9, h=2.0):
    """Wall banner: back face at Y=0 (flush to wall), front faces -Y, pivot bottom-centre."""
    t = 0.03; tail = 0.3
    prof = [(-w / 2, 0.0), (0.0, tail), (w / 2, 0.0), (w / 2, h), (-w / 2, h)]
    P = [prism("bn_cloth", list(reversed(prof)), -0.06 - t, -0.06, M["cloth"], 'Y'),
         lathe("bn_rod", [(0.03, -w / 2 - 0.12), (0.03, w / 2 + 0.12)], M["iron"], segs=8, loc=(0, -0.075, h + 0.03), rot=(0, math.pi / 2, 0)),
         bird_plate("bn_bird_f", 0, h * 0.58, 0.62, -0.06 - t, -0.004, M["silver"]),
         bird_plate("bn_bird_b", 0, h * 0.58, 0.62, -0.06, 0.004, M["silver"])]
    return finalize(name, P)

def build_crag(M):
    """One cohesive faceted crag: irregular rings lathed into a battered mass with a flat building plateau and a front ramp."""
    random.seed(5)
    segs = 36; rings = [(-0.2, 1.0), (0.6, 0.97), (1.6, 0.9), (2.4, 0.82), (3.0, 0.76)]
    jit = [random.uniform(0.9, 1.1) for _ in range(segs)]
    verts = []; faces = []
    for ri, (z, s) in enumerate(rings):
        for k in range(segs):
            a = 2 * math.pi * k / segs
            ex, ey = 13.5, 9.5
            c, si = math.cos(a), math.sin(a)
            r = 1.0 / ((abs(c) ** 3 + abs(si) ** 3) ** (1 / 3))  # superellipse
            j = jit[k] * random.uniform(0.95, 1.05) if 0 < ri < len(rings) - 1 else jit[k]
            zz = z + (random.uniform(-0.25, 0.25) if 0 < ri < len(rings) - 1 else 0)
            verts.append((ex * c * r * s * j, ey * si * r * s * j, zz))
    for ri in range(len(rings) - 1):
        for k in range(segs):
            j = (k + 1) % segs; a, b = ri * segs, (ri + 1) * segs
            faces.append((a + k, a + j, b + j, b + k))
    faces.append(tuple(reversed(range(segs)))); faces.append(tuple(range((len(rings) - 1) * segs, len(rings) * segs)))
    body = mesh_obj("cr_body", verts, faces, M["rock"])
    P = [body]
    # embedded spurs for silhouette (fused into the mass, not loose boulders)
    for i, (c, s) in enumerate((((-9.5, -5.5, 1.2), (2.4, 2.0, 1.8)), ((9.0, -5.8, 1.0), (2.6, 2.2, 1.6)), ((-10.5, 4.0, 1.1), (2.2, 2.6, 1.7)),
                               ((10.6, 3.5, 1.3), (2.0, 2.4, 1.9)), ((3.0, -8.6, 0.9), (2.2, 1.6, 1.3)), ((-4.0, 8.4, 1.0), (2.6, 1.6, 1.5)))):
        P.append(blob("cr_spur%d" % i, c, s, M["rock"], 0.18, 1, (0.2 * i, 0.1, 0.7 * i), zmin=-0.2))
    # ramp up to the gate (front, -Y), earth path on top
    ramp = [(-8.8 - 6.5, -0.2), (-8.8 - 6.5, 0.15), (-6.6, 2.96), (-3.0, 2.96), (-3.0, -0.2)]
    P.append(prism("cr_ramp", [(y, z) for (y, z) in ramp], -3.0, 3.0, M["rock"], 'X'))
    path = [(-15.4, 0.17), (-6.6, 3.03), (-3.0, 3.03), (-3.0, 2.95), (-6.6, 2.95), (-15.4, 0.09)]
    P.append(prism("cr_path", path, -1.7, 1.7, M["path"], 'X'))
    P.append(box("cr_plateau_path", -1.7, 1.7, -3.2, 3.6, 2.95, 3.03, M["path"]))
    return finalize("ravenhold_crag", P, smooth_angle=25)

CRAG_TOP = 3.0
def assembly(P, coll, M):
    z = CRAG_TOP
    instance(P["ravenhold_crag"], coll, (0, 0, 0))
    instance(P["ravenhold_gate_block"], coll, (0, 0, z))
    instance(P["ravenhold_gate_tower"], coll, (-TX, TY, z), 180)
    instance(P["ravenhold_gate_tower"], coll, (TX, TY, z), 0)
    instance(P["ravenhold_portcullis"], coll, (0, -BD + 0.65, z + 1.7))  # raised 1.7 m (half open)
    for sx in (-1, 1): instance(P["ravenhold_banner_wall"], coll, (sx * 2.15, -BD, z + 2.75))
    scale_figure(M, "ScaleFigure_Asm", (-5.0, -13.0, 0.0), coll)

if __name__ == "__main__":
    run_kit(ROOT, "ravenhold-gatehouse",
            [("ravenhold-gate-tower", build_tower), ("ravenhold-gate-block", build_gate_block), ("ravenhold-portcullis", build_portcullis),
             ("ravenhold-banner-wall", build_banner), ("ravenhold-crag", build_crag)],
            assembly=assembly, gap=2.0, metal={"ravenhold_portcullis": 0.5},
            cam_cfg={"alt": (12, -30), "alt_coll_asm": True})
