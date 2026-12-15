"""Numerical seam check: for every map, the step across the wrap edge (last column to first, last row to first) compared
with the average step between neighbouring pixel columns/rows inside the image. A ratio near 1 means the seam is
invisible; up to about 2 is ordinary (some interior rows also run along joints). The percentile says where the wrap step
sits among all 2047 interior row (or column) steps: a real seam shows as p99 with a ratio far above 2.
Both axes count toward the worst ratio (an earlier version only tracked U, which hid the V seams on the coursed maps).
blender.exe --background --factory-startup --python materials/seamcheck.py [-- name ...]"""
import bpy, os, sys, json
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
lib = json.load(open(os.path.join(HERE, "library.json")))
only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
worst = (0, "")
for name, d in lib.items():
    if only and name not in only:
        continue
    out = []
    for key in ("BaseColor", "Normal", "Mask"):
        im = bpy.data.images.load(os.path.join(HERE, d["files"][key])); im.colorspace_settings.name = "Non-Color"
        w, h = im.size
        a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(h, w, 4)
        col_steps = np.abs(np.diff(a, axis=1)).mean(axis=(0, 2))      # per interior column pair
        row_steps = np.abs(np.diff(a, axis=0)).mean(axis=(1, 2))      # per interior row pair
        seam_u = np.abs(a[:, 0] - a[:, -1]).mean(); seam_v = np.abs(a[0] - a[-1]).mean()
        ru = seam_u / (col_steps.mean() + 1e-9); rv = seam_v / (row_steps.mean() + 1e-9)
        pu = (col_steps < seam_u).mean() * 100; pv = (row_steps < seam_v).mean() * 100
        for r, axis in ((ru, "u"), (rv, "v")):
            if r > worst[0]:
                worst = (r, "%s %s %s" % (name, key, axis))
        out.append("%s u %.2f (p%02.0f) v %.2f (p%02.0f)" % (key, ru, min(pu, 99), rv, min(pv, 99)))
        bpy.data.images.remove(im)
    print("SEAM %-18s %s" % (name, "   ".join(out)))
print("SEAM worst ratio %.2f (%s)" % worst)
