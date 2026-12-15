"""Contact sheets of the previews (each preview is four views side by side): review/_sheet_<n>.png, 4 rows each."""
import bpy, os, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
files = sorted(f for f in os.listdir(os.path.join(HERE, "previews")) if f.endswith(".png"))
W, H = 1920, 480   # four panels per preview
os.makedirs(os.path.join(HERE, "review"), exist_ok=True)
for k in range(0, len(files), 4):
    chunk = files[k:k + 4]
    sheet = np.ones((H * len(chunk), W, 4), np.float32)
    for i, f in enumerate(chunk):
        im = bpy.data.images.load(os.path.join(HERE, "previews", f)); w, h = im.size
        a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(h, w, 4)
        yi = (np.arange(H) * h / H).astype(int); xi = (np.arange(W) * w / W).astype(int)
        sheet[(len(chunk) - 1 - i) * H:(len(chunk) - i) * H] = a[yi][:, xi]
        bpy.data.images.remove(im)
    o = bpy.data.images.new("s", W, H * len(chunk), alpha=False); o.pixels.foreach_set(sheet.ravel())
    p = os.path.join(HERE, "review", "_sheet_%d.png" % (k // 4 + 1)); o.filepath_raw = p; o.file_format = "PNG"; o.save()
    print("SHEET", p, chunk)
