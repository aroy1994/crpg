"""Prints the old Elder pieces' bounds in Blender axes after FBX import (x, y = depth, z = up), and where each
material sits (bounds per material), so the new pieces keep size, pivot and the glow placement."""
import sys; sys.dont_write_bytecode = True
import bpy, os
SRC = "C:/Users/antho/CRPG/Assets/_Project/Art/Generated/Elder"
for f in sorted(os.listdir(SRC)):
    if not f.endswith(".fbx"): continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(SRC, f))
    obs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    pts = [o.matrix_world @ v.co for o in obs for v in o.data.vertices]
    mn = [min(p[i] for p in pts) for i in range(3)]; mx = [max(p[i] for p in pts) for i in range(3)]
    print("OLD %-26s x %.3f..%.3f  y %.3f..%.3f  z %.3f..%.3f objs %s" % (f[:-4], mn[0], mx[0], mn[1], mx[1], mn[2], mx[2], [(o.name, tuple(round(a,3) for a in o.location), tuple(round(a,3) for a in o.rotation_euler), tuple(round(a,3) for a in o.scale)) for o in obs]))
    for o in obs:
        me = o.data
        for mi, m in enumerate(me.materials):
            vs = [o.matrix_world @ me.vertices[v].co for p in me.polygons if p.material_index == mi for v in p.vertices]
            if not vs: continue
            a = [min(p[i] for p in vs) for i in range(3)]; b = [max(p[i] for p in vs) for i in range(3)]
            print("    mat %-8s x %.2f..%.2f y %.2f..%.2f z %.2f..%.2f  faces %d" % (m.name if m else None, a[0], b[0], a[1], b[1], a[2], b[2], sum(1 for p in me.polygons if p.material_index == mi)))
