"""Tiles preview renders into one sheet so a whole batch can be checked at a glance.
blender.exe --background --factory-startup --python _lib/contact.py -- <out.png> <cell px> <cols> <img> <img> ..."""
import bpy, sys, os, numpy as np
a = sys.argv[sys.argv.index("--") + 1:]
out, cell, cols, files = os.path.abspath(a[0]), int(a[1]), int(a[2]), a[3:]
rows = (len(files) + cols - 1) // cols
sheet = np.zeros((rows * cell, cols * cell, 4), np.float32); sheet[..., 3] = 1
for i, f in enumerate(files):
    try:
        im = bpy.data.images.load(os.path.abspath(f))
        w, h = im.size
        px = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(px)
        px = px.reshape(h, w, 4)
        yi = (np.arange(cell) * h / cell).astype(int); xi = (np.arange(cell) * w / cell).astype(int)
        px = px[yi][:, xi]
    except Exception as e:
        print("CONTACT skip", f, e); continue
    r, c = i // cols, i % cols
    y0 = (rows - 1 - r) * cell
    sheet[y0:y0 + cell, c * cell:(c + 1) * cell] = px
o = bpy.data.images.new("sheet", cols * cell, rows * cell, alpha=False)
o.pixels.foreach_set(sheet.ravel()); o.filepath_raw = out; o.file_format = "PNG"; o.save()
print("CONTACT wrote", out)
