"""Re-imports every Town FBX (as old_sizes.md was measured) and prints size, lowest point, centre, objects, materials."""
import bpy, os
HERE = os.path.dirname(os.path.abspath(__file__))
for f in sorted(os.listdir(os.path.join(HERE, "fbx"))):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(HERE, "fbx", f))
    obs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    o0 = [o for o in obs if not o.name.endswith("_LOD1")]
    pts = [o.matrix_world @ v.co for o in o0 for v in o.data.vertices]
    mn = [min(p[i] for p in pts) for i in range(3)]; mx = [max(p[i] for p in pts) for i in range(3)]
    uvs = sorted({l.name for o in obs for l in o.data.uv_layers})
    print("FBX %-20s %.2f x %.2f x %.2f low %.2f centre %.2f, %.2f objs %s uv %s mats %s" % (f[:-4], mx[0]-mn[0], mx[2]-mn[2], mx[1]-mn[1], mn[2],
          (mx[0]+mn[0])/2, (mx[1]+mn[1])/2, [o.name for o in obs], uvs, sorted({m.name for o in obs for m in o.data.materials})))
    cols = sorted({(a.name, a.domain, a.data_type) for o in obs for a in o.data.color_attributes})
    rng = []
    for o in obs:
        a = o.data.color_attributes[0] if o.data.color_attributes else None
        if a:
            import numpy as np
            v = np.empty(len(a.data) * 4, np.float32); a.data.foreach_get("color", v); v = v.reshape(-1, 4)
            rng.append("%s max R %.2f G %.2f B %.2f mean %.2f %.2f %.2f" % ((o.name,) + tuple(v[:, :3].max(0)) + tuple(v[:, :3].mean(0))))
    print("COLORS %-20s %s %s" % (f[:-4], cols, rng))
