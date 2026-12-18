"""Contact sheet of preview strips (r3). Each preview is a row of square panels; this takes the chosen panels of
every file and tiles them.
blender.exe --background --factory-startup --python r3/contact.py -- <out.png> <cell px> <cols> <panels e.g. 0,3> <img> ..."""
import bpy, sys, os, numpy as np
a = sys.argv[sys.argv.index("--") + 1:]
out, cell, cols, panels, files = os.path.abspath(a[0]), int(a[1]), int(a[2]), [int(x) for x in a[3].split(",")], a[4:]
tiles = []
for f in files:
    im = bpy.data.images.load(os.path.abspath(f)); w, h = im.size
    px = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(h, w, 4)
    npan = w // h
    for p in panels:
        if p >= npan:
            p = npan - 1
        sub = px[:, p * h:(p + 1) * h]
        idx = (np.arange(cell) * h / cell).astype(int)
        t = sub[idx][:, idx].copy()
        t[:2] = 0.1; t[:, :2] = 0.1; t[..., 3] = 1
        tiles.append(t)
    bpy.data.images.remove(im)
rows = (len(tiles) + cols - 1) // cols
sheet = np.full((rows * cell, cols * cell, 4), 0.1, np.float32); sheet[..., 3] = 1
for i, t in enumerate(tiles):
    r, c = i // cols, i % cols
    y0 = (rows - 1 - r) * cell
    sheet[y0:y0 + cell, c * cell:(c + 1) * cell] = t
o = bpy.data.images.new("sheet", cols * cell, rows * cell, alpha=False)
o.pixels.foreach_set(sheet.ravel()); o.filepath_raw = out; o.file_format = "PNG"; o.save()
print("CONTACT wrote", out)
