"""Prints the per-piece report table for a kit README: blender --background --python _lib/table.py -- <kit dir>"""
import json, glob, os, sys
d = sys.argv[sys.argv.index("--") + 1]
for f in sorted(glob.glob(os.path.join(d, "report", "*.json"))):
    r = json.load(open(f))
    print("| %s | %s | %d | %s | %d |" % (r["name"], " / ".join(str(t) for t in r["tris"]), r["texture"],
                                          " x ".join("%.2f" % x for x in r["size_m"]), r["texel_px_per_m"]))
