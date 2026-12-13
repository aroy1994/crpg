"""Raven tower top kit (Sheet 3, raven-tower-top-01.png)
Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-12). Not City work.
Run: /workspace/tools/blender --background --factory-startup --threads 4 --python THIS.py -- --render --export [--quick]
Needs kitlib.py (same folder). 1 unit = 1 m, Z up in Blender, exported Y-up. Front of every piece faces -Y."""
import os, sys, math, random
ROOT = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ROOT)
from kitlib import *

R = 2.6   # drum radius; module stacks on a 2.6 m radius tower shaft or stands on the ground

def ledge_parts(M, pre, ang, z, out=0.95, w=0.85, braces=True, r0=R):
    """Timber perch platform projecting radially at angle ang (deg), deck top at z."""
    a = math.radians(ang); P = []
    def place(ob, lx, ly, lz, rot=(0, 0, 0)):
        ob.location = (math.cos(a) * lx - math.sin(a) * ly, math.sin(a) * lx + math.cos(a) * ly, lz)
        ob.rotation_euler = (rot[0], rot[1], a + rot[2]); return ob
    rr = r0 - 0.25
    for i in range(4):  # planks
        ly = -w / 2 + w * (i + 0.5) / 4
        P.append(place(cbox(pre + "_pl%d" % i, out + 0.25, w / 4 - 0.02, 0.07, M["timber"]), rr + (out + 0.25) / 2, ly, z - 0.035))
    for sy in (-1, 1):
        P.append(place(cbox(pre + "_joist%d" % sy, out + 0.35, 0.09, 0.12, M["timber"]), rr + (out + 0.35) / 2, sy * (w / 2 - 0.08), z - 0.13))
        if braces:
            L = math.hypot(out * 0.8, 0.75)
            P.append(place(cbox(pre + "_brace%d" % sy, L, 0.08, 0.08, M["timber"]), r0 + out * 0.4 - 0.05, sy * (w / 2 - 0.08), z - 0.19 - 0.375,
                           (0, -math.atan2(0.75, out * 0.8), 0)))
    P.append(place(cbox(pre + "_perch", 0.07, w + 0.1, 0.07, M["timber"]), r0 + out - 0.08, 0, z + 0.12))
    for sy in (-1, 1):
        P.append(place(cbox(pre + "_post%d" % sy, 0.07, 0.07, 0.16, M["timber"]), r0 + out - 0.08, sy * w / 2, z + 0.06))
    return P

def build_tower_top(M):
    P = [lathe("tt_plinth", [(2.78, 0.0), (2.62, 0.45), (0, 0.45)], M["stone"], segs=24),
         lathe("tt_drum", [(R, 0.0), (R, 3.0), (0, 3.0)], M["stone"], segs=24),
         lathe("tt_course", [(2.74, 2.95), (2.74, 3.25), (0, 3.25)], M["cope"], segs=24),
         lathe("tt_core", [(2.05, 3.2), (2.05, 4.65), (0, 4.65)], M["void"], segs=24),
         lathe("tt_beam", [(2.66, 4.42), (2.66, 4.62), (2.0, 4.62), (2.0, 4.42)], M["timber"], segs=24),
         lathe("tt_cornice", [(2.62, 4.6), (2.82, 4.75), (2.82, 5.15), (2.4, 5.15), (2.4, 4.6)], M["cope"], segs=24),
         lathe("tt_roof", [(2.5, 4.95), (2.5, 5.15), (0.9, 7.7), (0.0, 8.7)], M["roof"], segs=24),
         lathe("tt_finial", [(0.07, 8.55), (0.04, 9.2), (0.0, 9.3)], M["iron"], segs=8)]
    for i in range(12):  # gallery posts
        a = 2 * math.pi * (i + 0.5) / 12
        P.append(cbox("tt_post%d" % i, 0.16, 0.16, 1.2, M["timber"], loc=(2.5 * math.cos(a), 2.5 * math.sin(a), 3.83), rot=(0, 0, a)))
    for k, (ang, z) in enumerate(((-90, 3.25), (-30, 3.25), (30, 3.25), (150, 3.25), (210, 3.25), (90, 3.25), (-150, 2.1), (-60, 2.1))):
        P += ledge_parts(M, "tt_l%d" % k, ang, z)
    return finalize("raven_tower_top", P)

def build_ledge(M):
    P = ledge_parts(M, "pl", 0, 0.968, r0=0.25)
    P.append(box("pl_wallplate", 0.0, 0.08, -0.5, 0.5, 0.0, 1.1, M["timber"]))
    ob = finalize("raven_perch_ledge", P)
    return ob

def build_raven(M):
    P = [blob("rv_body", (0, 0, 0.21), (0.17, 0.095, 0.105), M["raven"], 0.05, 2, (0, 0.25, 0)),
         blob("rv_head", (0.15, 0, 0.30), (0.07, 0.058, 0.062), M["raven"], 0.04, 2),
         lathe("rv_beak", [(0.026, 0.0), (0.0, 0.09)], M["beak"], segs=6, loc=(0.20, 0, 0.297), rot=(0, math.radians(97), 0)),
         mesh_obj("rv_tail", [(-0.10, -0.035, 0.20), (-0.10, 0.035, 0.20), (-0.33, 0.06, 0.12), (-0.33, -0.06, 0.12),
                              (-0.10, -0.03, 0.225), (-0.10, 0.03, 0.225), (-0.33, 0.055, 0.135), (-0.33, -0.055, 0.135)],
                  [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], M["raven"])]
    for sy in (-1, 1):
        P.append(blob("rv_wing%d" % sy, (-0.05, sy * 0.075, 0.225), (0.19, 0.03, 0.075), M["raven"], 0.03, 1, (0, 0.3, sy * 0.08)))
        P.append(lathe("rv_leg%d" % sy, [(0.012, 0.0), (0.012, 0.14), (0, 0.14)], M["beak"], segs=5, loc=(0.0, sy * 0.035, 0.0)))
        P.append(box("rv_foot%d" % sy, -0.02, 0.06, sy * 0.035 - 0.012, sy * 0.035 + 0.012, 0.0, 0.015, M["beak"]))
    return finalize("raven_perched", P, smooth_angle=60)

def build_ladder(M):
    P = []
    for sy in (-0.24, 0.24):
        P.append(box("ld_rail%g" % sy, -0.05, 0.05, sy - 0.05, sy + 0.05, 0.0, 4.4, M["timber"]))
    for i in range(13):
        z = 0.32 + i * 0.32
        P.append(lathe("ld_rung%d" % i, [(0.025, -0.27), (0.025, 0.27)], M["timber"], segs=6, loc=(0, 0, z), rot=(math.pi / 2, 0, 0)))
    for z in (1.4, 3.8):
        P.append(box("ld_stand%g" % z, -0.20, -0.05, -0.3, 0.3, z, z + 0.1, M["timber"]))
    return finalize("raven_tower_ladder", P)

def assembly(P, coll, M):
    instance(P["raven_tower_top"], coll, (0, 0, 0))
    instance(P["raven_tower_ladder"], coll, (2.8, 0, 0))
    spots = [(-90, 3.25, 10), (-30, 3.25, -40), (30, 3.25, 200), (150, 3.25, 120), (210, 3.25, 60), (-150, 2.1, 160)]
    for ang, z, yaw in spots:
        a = math.radians(ang); r = R + 0.95 - 0.08
        instance(P["raven_perched"], coll, (r * math.cos(a), r * math.sin(a), z + 0.155), yaw)
    scale_figure(M, "ScaleFigure_Asm", (3.0, -3.4, 0), coll)

if __name__ == "__main__":
    run_kit(ROOT, "raven-tower-top",
            [("raven-tower-top", build_tower_top), ("raven-perch-ledge", build_ledge), ("raven-perched", build_raven), ("raven-tower-ladder", build_ladder)],
            assembly=assembly, gap=1.0, cam_cfg={"alt": (22, -40), "alt_coll_asm": False})
