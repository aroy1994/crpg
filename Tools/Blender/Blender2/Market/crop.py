"""Review helper: crops a region of a preview and scales it up. -- <in.png> <out.png> <x0> <y0> <x1> <y1> (pixels from top-left) <scale>"""
import bpy, sys, numpy as np
a = sys.argv[sys.argv.index("--") + 1:]
im = bpy.data.images.load(a[0]); w, h = im.size
px = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(h, w, 4)[::-1]
x0, y0, x1, y1, k = int(a[2]), int(a[3]), int(a[4]), int(a[5]), int(a[6])
c = px[y0:y1, x0:x1].repeat(k, 0).repeat(k, 1)[::-1]
o = bpy.data.images.new("c", c.shape[1], c.shape[0]); o.pixels.foreach_set(c.ravel()); o.filepath_raw = a[1]; o.file_format = "PNG"; o.save()
