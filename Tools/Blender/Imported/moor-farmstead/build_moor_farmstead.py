"""Moor farmstead kit (Sheet 4, moor-farmstead-01.png)
Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-12). Not City work.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python THIS.py -- --render --export [--quick]
Needs kitlib.py (same folder). 1 unit = 1 m, Z up in Blender, exported Y-up. Front of every piece faces -Y."""
import os, sys, math, random
ROOT = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ROOT)
from kitlib import *

L, Wd, WH, T = 5.5, 2.75, 2.4, 0.7   # longhouse half-length (X), half-width (Y), wall height, wall thickness

def build_longhouse(M):
    ridge = WH + 2.45
    walls = []
    outer = box("lh_walls", -L, L, -Wd, Wd, 0, WH, M["rubble"]); outer["cut"] = True; walls.append(outer)
    for sx in (-1, 1):  # stone gables to the ridge
        g = prism("lh_gable%d" % sx, [(-Wd, WH - 0.01), (Wd, WH - 0.01), (0, ridge - 0.05)], sx * L - T / 2 * sx - T / 2, sx * L - T / 2 * sx + T / 2, M["rubble"], 'X')
        walls.append(g)
    P = walls + [frustum("lh_footing", (-L - 0.15, L + 0.15, -Wd - 0.15, Wd + 0.15), (-L, L, -Wd, Wd), -0.1, 0.35, M["rubble"])]
    ov = 0.35; th = 0.16
    for sy in (-1, 1):  # two roof slopes as thick slabs
        y_e = sy * (Wd + ov); z_e = WH - ov * (2.45 / Wd)
        v = [(-L - 0.2, 0, ridge), (L + 0.2, 0, ridge), (L + 0.2, y_e, z_e), (-L - 0.2, y_e, z_e)]
        v += [(x, y, z - th) for (x, y, z) in v]
        P.append(mesh_obj("lh_roof%d" % sy, v, [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], M["roof"]))
    P.append(lathe("lh_ridge", [(0.16, -L - 0.25), (0.16, L + 0.25)], M["cope"], segs=6, loc=(0, 0, ridge + 0.02), rot=(0, math.pi / 2, 0)))
    random.seed(3)
    # weighting stones: along the ridge, both eaves and the gable verges
    slope = 2.45 / Wd
    for sy in (-1, 1):
        for i in range(12):
            x = -L + 0.3 + i * (2 * L - 0.6) / 11
            for frac in (0.12, 0.62):
                y = sy * (Wd + ov) * (1 - frac); z = ridge - abs(y) * slope + 0.03
                P.append(blob("lh_wt%d_%d_%g" % (sy, i, frac), (x + random.uniform(-0.12, 0.12), y, z), (0.2, 0.17, 0.12), M["cope"], 0.2, 1,
                              (0, sy * math.atan(slope), random.uniform(0, 3))))
        for sx in (-1, 1):
            for j in range(5):
                y = sy * (0.25 + j * (Wd + ov - 0.4) / 4); z = ridge - abs(y) * slope + 0.06
                P.append(blob("lh_vg%d%d%d" % (sy, sx, j), (sx * (L + 0.05), y, z), (0.22, 0.2, 0.14), M["cope"], 0.2, 1, (0, 0, random.uniform(0, 3))))
    P.append(box("lh_door", -0.48, 0.48, -Wd + 0.25, -Wd + 0.33, 0.0, 1.88, M["timber"]))
    P.append(box("lh_lintel", -0.7, 0.7, -Wd - 0.04, -Wd + 0.3, 1.9, 2.1, M["cope"]))
    P.append(box("lh_door_g", L - 0.33, L - 0.25, -0.45, 0.45, 0.0, 1.85, M["timber"]))
    P.append(box("lh_lintel_g", L - 0.3, L + 0.04, -0.68, 0.68, 1.87, 2.07, M["cope"]))
    C = [box("cut_door", -0.5, 0.5, -Wd - 0.5, -Wd + 0.3, -0.2, 1.9, M["timber"]),
         box("cut_door_g", L - 0.3, L + 0.5, -0.47, 0.47, -0.2, 1.87, M["timber"])]
    for x in (-3.4, 2.6):
        C.append(box("cut_win%g" % x, x - 0.25, x + 0.25, -Wd - 0.5, -Wd + 0.4, 1.1, 1.55, M["void"]))
    C.append(box("cut_win_b", -1.0, -0.5, Wd - 0.4, Wd + 0.5, 1.1, 1.55, M["void"]))
    P.append(box("lh_inner_dark", -L + T, L - T, -Wd + T, Wd - T, 0.05, WH, M["void"]))
    return finalize("moor_longhouse", P, C)

def oval_wall(M, pre, rx, ry, a0, a1, h, t0, t1, n=40):
    pts = []; P = []
    for i in range(n + 1):
        a = math.radians(a0 + (a1 - a0) * i / n); pts.append((rx * math.cos(a), ry * math.sin(a), math.atan2(ry * math.cos(a), -rx * math.sin(a))))
    verts = []; faces = []
    for (x, y, d) in pts:
        nx, ny = math.cos(d - math.pi / 2), math.sin(d - math.pi / 2)  # outward normal-ish
        for (o, z) in ((-t0 / 2, 0.0), (t0 / 2, 0.0), (t1 / 2, h), (-t1 / 2, h)):
            verts.append((x + nx * o, y + ny * o, z if z == 0 else z))
    m = len(pts)
    for i in range(m - 1):
        for k in range(4):
            j = (k + 1) % 4; faces.append((i * 4 + k, i * 4 + j, (i + 1) * 4 + j, (i + 1) * 4 + k))
    faces.append((3, 2, 1, 0)); faces.append(((m - 1) * 4, (m - 1) * 4 + 1, (m - 1) * 4 + 2, (m - 1) * 4 + 3))
    P.append(mesh_obj(pre + "_wall", verts, faces, M["rubble"]))
    random.seed(9)
    for i in range(0, m, 1):  # cope stones set on edge along the top
        x, y, d = pts[i]
        P.append(cbox(pre + "_cope%d" % i, 0.12 + random.uniform(0, 0.08), t1 + 0.08, 0.26 + random.uniform(-0.05, 0.05), M["cope"],
                      loc=(x, y, h + 0.1), rot=(random.uniform(-0.15, 0.15), 0, d), bevel=0))
    return P

def build_sheepfold(M):
    P = oval_wall(M, "sf", 3.4, 2.3, -55, 245, 1.0, 0.75, 0.42, n=44)
    for sx in (-1, 1):  # gate-gap end posts (rough upright stones)
        a = math.radians(-55 if sx > 0 else 245)
        P.append(blob("sf_post%d" % sx, (3.4 * math.cos(a), 2.3 * math.sin(a), 0.6), (0.22, 0.22, 0.65), M["cope"], 0.12, 1, zmin=0.0))
    return finalize("moor_sheepfold", P, smooth_angle=30)

def build_peat_stack(M):
    P = [lathe("ps_core", [(1.25, 0.0), (1.22, 0.45), (1.05, 0.95), (0.72, 1.35), (0.3, 1.6), (0.0, 1.66)], M["peat"], segs=16, phase=0.1)]
    random.seed(4)
    for i in range(10):
        a = 2 * math.pi * i / 10 + random.uniform(-0.1, 0.1)
        P.append(cbox("ps_turf%d" % i, 0.34, 0.16, 0.13, M["peat"], loc=(1.38 * math.cos(a), 1.38 * math.sin(a), 0.065), rot=(0, 0, a + math.pi / 2 + random.uniform(-0.3, 0.3))))
    return finalize("moor_peat_stack", P, smooth_angle=50)

def build_thorn_tree(M):
    random.seed(21)
    trunk = [(0, 0, -0.1), (0.05, 0, 0.8), (0.35, 0.05, 1.7), (0.9, 0.1, 2.5), (1.6, 0.15, 3.1), (2.4, 0.2, 3.5)]
    P = [tube("tt_trunk", trunk, [0.24, 0.2, 0.17, 0.14, 0.1, 0.05], M["bark"], 8)]
    br = [([(0.35, 0.05, 1.7), (0.6, -0.5, 2.5), (1.3, -0.9, 3.1)], 0.09), ([(0.9, 0.1, 2.5), (0.9, 0.7, 3.4), (1.5, 1.1, 3.9)], 0.08),
          ([(0.05, 0, 1.2), (-0.4, 0.3, 2.0), (-0.3, 0.5, 2.7)], 0.07), ([(1.6, 0.15, 3.1), (2.3, -0.4, 3.2), (2.9, -0.5, 3.0)], 0.06),
          ([(0.6, -0.5, 2.5), (0.2, -0.9, 3.1)], 0.05)]
    for i, (pts, r) in enumerate(br):
        P.append(tube("tt_br%d" % i, pts, [r, r * 0.6, r * 0.25][:len(pts)], M["bark"], 6))
    for i, (c, s) in enumerate((((1.3, -0.9, 3.2), (0.9, 0.7, 0.5)), ((1.6, 1.0, 3.95), (1.0, 0.8, 0.55)), ((2.5, 0.0, 3.6), (1.1, 0.8, 0.5)),
                               ((-0.3, 0.5, 2.8), (0.6, 0.55, 0.4)), ((2.9, -0.5, 3.1), (0.6, 0.5, 0.35)), ((0.4, -0.9, 3.2), (0.55, 0.5, 0.35)))):
        P.append(blob("tt_leaf%d" % i, c, s, M["leaf"], 0.25, 1, (0, 0, random.uniform(0, 3))))
    P.append(blob("tt_roots", (0, 0, 0.0), (0.45, 0.4, 0.18), M["bark"], 0.2, 1, zmin=-0.1))
    return finalize("moor_thorn_tree", P, smooth_angle=50)

def build_ground(M):
    random.seed(13)
    nx, ny, sx, sy = 12, 9, 13.0, 9.5
    verts = []; faces = []
    for j in range(ny + 1):
        for i in range(nx + 1):
            x = -sx + 2 * sx * i / nx; y = -sy + 2 * sy * j / ny
            edge = i in (0, nx) or j in (0, ny)
            jx = random.uniform(-0.5, 0.5) if edge else 0; jy = random.uniform(-0.5, 0.5) if edge else 0
            z = -0.12 if edge else random.uniform(0.0, 0.05)
            verts.append((x + jx, y + jy, z))
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i; faces.append((a, a + 1, a + nx + 2, a + nx + 1))
    P = [mesh_obj("gr_top", verts, faces, M["earth"])]
    for i, (x, y) in enumerate(((-9.5, -6), (7.5, -7.0), (10.5, 5.5), (-11, 6.5), (2.0, -1.8), (-1.5, -7.8))):
        P.append(blob("gr_stone%d" % i, (x, y, 0.0), (0.3, 0.25, 0.18), M["rock"], 0.2, 1, zmin=-0.05))
    return finalize("moor_ground_patch", P, smooth_angle=60)

def assembly(P, coll, M):
    instance(P["moor_ground_patch"], coll, (0, 0, 0))
    instance(P["moor_longhouse"], coll, (-2.0, 4.0, 0))
    instance(P["moor_sheepfold"], coll, (-5.5, -4.2, 0))
    instance(P["moor_peat_stack"], coll, (5.5, -3.0, 0))
    instance(P["moor_thorn_tree"], coll, (5.6, 5.0, 0), -10)
    scale_figure(M, "ScaleFigure_Asm", (1.2, -6.5, 0.02), coll)

if __name__ == "__main__":
    run_kit(ROOT, "moor-farmstead",
            [("moor-longhouse", build_longhouse), ("moor-sheepfold", build_sheepfold), ("moor-peat-stack", build_peat_stack),
             ("moor-thorn-tree", build_thorn_tree), ("moor-ground-patch", build_ground)],
            assembly=assembly, gap=1.5, cam_cfg={"alt": (14, -25), "alt_coll_asm": True})
