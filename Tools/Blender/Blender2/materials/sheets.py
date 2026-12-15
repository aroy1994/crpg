"""Contact sheets of the previews (flat 2x2, spheres, tiles, trims), so the whole library can be checked at a glance.
blender.exe --background --factory-startup --python materials/sheets.py"""
import bpy, sys, os, json
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
PREV = os.path.join(HERE, "previews")
lib = json.load(open(os.path.join(HERE, "library.json")))
names = list(lib)


def load(p, cell):
    im = bpy.data.images.load(p)
    w, h = im.size
    px = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)
    yi = (np.arange(cell) * h / cell).astype(int); xi = (np.arange(cell) * w / cell).astype(int)
    bpy.data.images.remove(im)
    return px[yi][:, xi]


def sheet(out, files, cell, cols):
    files = [f for f in files if os.path.exists(f)]
    if not files:
        return
    rows = (len(files) + cols - 1) // cols
    s = np.zeros((rows * cell, cols * cell, 4), np.float32); s[..., 3] = 1
    for i, f in enumerate(files):
        r, c = i // cols, i % cols
        y0 = (rows - 1 - r) * cell
        s[y0:y0 + cell, c * cell:(c + 1) * cell] = load(f, cell)
    o = bpy.data.images.new("sheet", cols * cell, rows * cell, alpha=False)
    o.pixels.foreach_set(s.ravel()); o.filepath_raw = out; o.file_format = "PNG"; o.save()
    print("CONTACT wrote", out, "(%d images, order: %s)" % (len(files), ", ".join(os.path.basename(f) for f in files)))


groups = [names[:11], names[11:]]
for gi, g in enumerate(groups):
    for kind in ("flat", "sphere", "tile"):
        sheet(os.path.join(PREV, "_sheet_%s_%d.png" % (kind, gi + 1)), [os.path.join(PREV, "%s_%s.png" % (n, kind)) for n in g], 512, 4)
