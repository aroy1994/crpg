"""Builds the tileable material library (and the trim sheets): maps, flat 2x2 previews and library.json.

blender.exe --background --factory-startup --python materials/build.py -- [name ...] [--trims] [--list] [--size N]
With no names it builds every material. Maps go to materials/maps/<name>/, previews to materials/previews/.
"""
import sys, os, json, time
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import numpy as np
import texgen as tg
import recipes

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if "--size" in args:
    i = args.index("--size"); tg.N = int(args[i + 1]); del args[i:i + 2]
if "--list" in args:
    print("MATERIALS", " ".join(recipes.REG)); sys.exit(0)
names = [a for a in args if not a.startswith("--")] or list(recipes.REG)

lib_path = os.path.join(HERE, "library.json")
lib = json.load(open(lib_path)) if os.path.exists(lib_path) else {}
prev = os.path.join(HERE, "previews"); os.makedirs(prev, exist_ok=True)

for name in names:
    t0 = time.time()
    meta = recipes.REG[name]
    f = tg.Field(meta["tile"], n=tg.N)
    r = meta["fn"](f)
    kw = {k: v for k, v in r.items() if k not in ("h", "col", "smooth", "metal")}
    files, base, nrm, stats = tg.finish(name, f, r["h"], r["col"], r["smooth"], r["metal"],
                                        os.path.join(HERE, "maps", name), **kw)
    tg.flat_preview(os.path.join(prev, "%s_flat.png" % name), base, nrm)
    lib[name] = dict(tile_m=meta["tile"], kind=meta["kind"], use=meta["use"],
                     files={k: os.path.relpath(v, HERE).replace("\\", "/") for k, v in files.items()}, **stats)
    print("BUILT %-18s %5.1f s  smooth %.2f-%.2f  metal %.2f-%.2f  relief %.3f m" % (
        name, time.time() - t0, stats["smooth"][0], stats["smooth"][2], stats["metal"][0], stats["metal"][2], stats["height_m"]))
    # Re-read before writing: the other Blender process may have added entries meanwhile.
    cur = json.load(open(lib_path)) if os.path.exists(lib_path) else {}
    cur[name] = lib[name]
    json.dump(dict(sorted(cur.items())), open(lib_path, "w"), indent=1)
print("DONE")
