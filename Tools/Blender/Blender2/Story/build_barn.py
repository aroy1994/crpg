"""Builds the tithe barn on the Town building library (LOD0, LOD1 when over 2k triangles, FBX, preview, report).
    blender.exe --background --factory-startup --python Story/build_barn.py -- [--norender] [--lod1]"""
import os, sys, json, re, time
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import townlib as tl  # noqa: E402
import barn  # noqa: E402

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
render = "--norender" not in args


def old_size(name):
    txt = open(os.path.join(os.path.dirname(HERE), "old_sizes.md"), encoding="utf-8").read()
    sec = txt.split("## Story")[1].split("\n## ")[0]
    m = re.search(r"\| %s \| ([\d.]+) × ([\d.]+) × ([\d.]+) \| ([-\d.]+) \| ([-\d.]+), ([-\d.]+) \| (\d+)" % name, sec)
    return dict(size=[float(m.group(i)) for i in (1, 2, 3)], lowest=float(m.group(4)), centre=[float(m.group(5)), float(m.group(6))], tris=int(m.group(7)))


for name, fn in barn.PIECES.items():
    t0 = time.time()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    g = tl.Geo(lod=0, seed=sum(map(ord, name)))
    fn(g)
    lod0 = tl.to_object(g, name)
    objs = [lod0]
    if tl.tri_count(lod0) > 2000:
        g1 = tl.Geo(lod=1, seed=sum(map(ord, name)))
        fn(g1)
        lod1 = tl.to_object(g1, name + "_LOD1")
        lod0.name = lod0.data.name = name + "_LOD0"
        objs.append(lod1)
    lo, hi = tl.bounds([lod0])
    size = [hi.x - lo.x, hi.z - lo.z, hi.y - lo.y]
    old = old_size(name)
    dev = [round((a - b) / b * 100, 1) for a, b in zip(size, old["size"])]
    tl.export_fbx(objs, os.path.join(HERE, "fbx", name + ".fbx"))
    slots = [m.name for m in lod0.data.materials]
    if render:
        for o in objs[1:]:
            o.hide_render = True
        tl.swap_render_materials(lod0, True)
        tl.render_preview(name, lod0, os.path.join(HERE, "previews", name + ".png"), side_yaw=-90)
        tl.swap_render_materials(lod0, False)
        if len(objs) > 1 and "--lod1" in args:
            lod0.hide_render = True; objs[1].hide_render = False
            tl.swap_render_materials(objs[1], True)
            os.makedirs(os.path.join(HERE, "review"), exist_ok=True)
            tl.render_preview(name + "_LOD1", objs[1], os.path.join(HERE, "review", name + "_LOD1.png"), side_yaw=-90)
            tl.swap_render_materials(objs[1], False)
    rep = dict(name=name, set="Story", tris=[tl.tri_count(o) for o in objs], size_u=[round(x, 3) for x in size], old_size_u=old["size"],
               dev_pct=dev, lowest=round(lo.z, 3), old_lowest=old["lowest"], centre=[round((hi.x + lo.x) / 2, 3), round((hi.y + lo.y) / 2, 3)],
               old_centre=old["centre"], old_tris=old["tris"], materials=slots, seconds=round(time.time() - t0))
    os.makedirs(os.path.join(HERE, "report"), exist_ok=True)
    json.dump(rep, open(os.path.join(HERE, "report", name + ".json"), "w"), indent=1)
    print("DONE", json.dumps(rep))
