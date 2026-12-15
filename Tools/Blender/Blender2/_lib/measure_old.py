"""Measure every old flat-colour piece (Assets/_Project/Art/Generated/<Set>/*.fbx) and write old_sizes.md.
Sizes are in Unity's axes: x wide, y tall, z deep. 'Pivot' gives where the origin sits inside the bounds."""
import bpy, os, sys

SRC = "C:/Users/antho/CRPG/Assets/_Project/Art/Generated"
SETS = ["Town", "Boomtown", "Market", "Elder", "Nature", "Dressing", "Life", "Story", "Mine", "Figures"]
OUT = sys.argv[sys.argv.index("--") + 1]

rows = []
for s in SETS:
    d = os.path.join(SRC, s)
    for f in sorted(os.listdir(d)):
        if not f.lower().endswith(".fbx"):
            continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=os.path.join(d, f))
        obs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
        if not obs:
            rows.append((s, f[:-4], None)); continue
        pts = [o.matrix_world @ v.co for o in obs for v in o.data.vertices]
        tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in obs)
        mn = [min(p[i] for p in pts) for i in range(3)]
        mx = [max(p[i] for p in pts) for i in range(3)]
        # Blender Z-up -> Unity: x = x, y(tall) = z, z(deep) = y
        size = (mx[0] - mn[0], mx[2] - mn[2], mx[1] - mn[1])
        lo = mn[2]
        cx = (mx[0] + mn[0]) / 2; cy = (mx[1] + mn[1]) / 2
        mats = sorted({m.name for o in obs for m in o.data.materials if m})
        rows.append((s, f[:-4], (size, lo, cx, cy, tris, len(obs), mats)))

with open(OUT, "w", encoding="utf-8") as fh:
    fh.write("# Old pieces (flat palette colours), measured from their FBX\n\n")
    fh.write("x wide, y tall, z deep, metres. 'Lowest' is the bottom relative to the pivot. 'Centre off' is the bounds' centre in x/z relative to the pivot.\n\n")
    cur = None
    for s, n, r in rows:
        if s != cur:
            cur = s
            fh.write(f"\n## {s}\n\n| Piece | Size (x × y × z) | Lowest | Centre off (x, z) | Tris | Objects | Materials |\n|---|---|---|---|---|---|---|\n")
        if r is None:
            fh.write(f"| {n} | no mesh | | | | | |\n"); continue
        size, lo, cx, cy, tris, nob, mats = r
        fh.write(f"| {n} | {size[0]:.2f} × {size[1]:.2f} × {size[2]:.2f} | {lo:.2f} | {cx:.2f}, {cy:.2f} | {tris} | {nob} | {', '.join(mats)[:80]} |\n")
print("WROTE", OUT, len(rows))
