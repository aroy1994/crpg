"""Builds Boomtown pieces: mesh (LOD0, and LOD1 when LOD0 is over 2k triangles), FBX, preview, report.

    blender.exe --background --factory-startup --python Boomtown/build.py -- <piece> [<piece> ...] [--norender] [--list]
"""
import os, sys, json, re, time
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import boomlib as tl  # noqa: E402
import pieces  # noqa: E402

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if "--list" in args:
    print("PIECES", " ".join(pieces.PIECES)); sys.exit(0)
render = "--norender" not in args
names = [a for a in args if not a.startswith("--")] or list(pieces.PIECES)
SIDE_YAW = {"tent_canvas": -90}   # show the door end (-x)


def old_sizes():
    out = {}
    txt = open(os.path.join(os.path.dirname(HERE), "old_sizes.md"), encoding="utf-8").read()
    sec = txt.split("## Boomtown")[1].split("## ")[0]
    for m in re.finditer(r"\| (\w+) \| ([\d.]+) × ([\d.]+) × ([\d.]+) \| ([-\d.]+) \| ([-\d.]+), ([-\d.]+) \| (\d+)", sec):
        n = m.group(1)
        out[n] = dict(size=[float(m.group(i)) for i in (2, 3, 4)], lowest=float(m.group(5)),
                      centre=[float(m.group(6)), float(m.group(7))], tris=int(m.group(8)))
    return out


OLD = old_sizes()

for name in names:
    t0 = time.time()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    g = tl.Geo(lod=0, seed=sum(map(ord, name)))
    pieces.PIECES[name](g)
    lod0 = tl.to_object(g, name)
    objs = [lod0]
    t_lod0 = tl.tri_count(lod0)
    if t_lod0 > 2000:
        g1 = tl.Geo(lod=1, seed=sum(map(ord, name)))
        pieces.PIECES[name](g1)
        lod1 = tl.to_object(g1, name + "_LOD1")
        lod0.name = lod0.data.name = name + "_LOD0"
        objs.append(lod1)
    lo, hi = tl.bounds([lod0])
    size = [hi.x - lo.x, hi.z - lo.z, hi.y - lo.y]            # Unity order: x wide, y tall, z deep
    centre = [(hi.x + lo.x) / 2, (hi.y + lo.y) / 2]
    old = OLD.get(name)
    dev = [round((a - b) / b * 100, 1) for a, b in zip(size, old["size"])] if old else None
    tl.export_fbx(objs, os.path.join(HERE, "fbx", name + ".fbx"))
    slots = [m.name for m in lod0.data.materials]
    prev = None
    if render:
        for o in objs[1:]:
            o.hide_render = True
        tl.swap_render_materials(lod0, True)
        prev = tl.render_preview(name, lod0, os.path.join(HERE, "previews", name + ".png"), side_yaw=SIDE_YAW.get(name, 90))
        tl.swap_render_materials(lod0, False)
        if len(objs) > 1 and "--lod1" in args:   # review render of LOD1 (not a deliverable)
            lod0.hide_render = True; objs[1].hide_render = False
            tl.swap_render_materials(objs[1], True)
            tl.render_preview(name + "_LOD1", objs[1], os.path.join(HERE, "review", name + "_LOD1.png"), side_yaw=SIDE_YAW.get(name, 90))
            tl.swap_render_materials(objs[1], False)
    rep = dict(name=name, tris=[tl.tri_count(o) for o in objs], size=[round(x, 3) for x in size], lowest=round(lo.z, 3),
               centre=[round(x, 3) for x in centre], old=old, dev_pct=dev, materials=slots, seconds=round(time.time() - t0))
    os.makedirs(os.path.join(HERE, "report"), exist_ok=True)
    json.dump(rep, open(os.path.join(HERE, "report", name + ".json"), "w"), indent=1)
    flag = "OK " if dev and max(abs(d) for d in dev) <= 5 else "OFF"
    print("DONE %s %-20s tris %s size %s old %s dev %s centre %s old %s" % (
        flag, name, rep["tris"], rep["size"], old and old["size"], dev, rep["centre"], old and old["centre"]))
