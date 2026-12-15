"""Prints the old Market pieces' bounds in Blender axes after FBX import (x, y = depth, z = up)."""
import bpy, os
SRC = "C:/Users/antho/CRPG/Assets/_Project/Art/Generated/Market"
for f in sorted(os.listdir(SRC)):
    if not f.endswith(".fbx"): continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(SRC, f))
    obs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    pts = [o.matrix_world @ v.co for o in obs for v in o.data.vertices]
    mn = [min(p[i] for p in pts) for i in range(3)]; mx = [max(p[i] for p in pts) for i in range(3)]
    # where is the counter (z ~ 0.85-0.9)? find mean y of verts near the back shelf (z 0.45-0.5) to learn the sign
    shelf = [p.y for p in pts if 0.44 < p.z < 0.50]
    print("OLD %-14s x %.3f..%.3f  y %.3f..%.3f  z %.3f..%.3f  shelf_y_mean %.2f" % (f[:-4], mn[0], mx[0], mn[1], mx[1], mn[2], mx[2], sum(shelf)/max(1,len(shelf))))
