"""Re-imports every FBX of one set (arg: the set folder) (as old_sizes.md was measured) and prints size, lowest point, centre, objects, UV
layers, colour attributes (the `wear` colours) and material slots."""
import sys; sys.dont_write_bytecode = True  # Blender ignores PYTHONDONTWRITEBYTECODE
import bpy, os
HERE = sys.argv[sys.argv.index("--") + 1]
for f in sorted(os.listdir(os.path.join(HERE, "fbx"))):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(HERE, "fbx", f))
    obs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    o0 = [o for o in obs if not o.name.endswith("_LOD1")]
    pts = [o.matrix_world @ v.co for o in o0 for v in o.data.vertices]
    mn = [min(p[i] for p in pts) for i in range(3)]; mx = [max(p[i] for p in pts) for i in range(3)]
    uvs = sorted({l.name for o in obs for l in o.data.uv_layers})
    cols = sorted({a.name for o in obs for a in o.data.color_attributes})
    print("FBX %-22s %.2f x %.2f x %.2f low %.3f centre %.2f, %.2f objs %s uv %s colours %s mats %s" % (f[:-4], mx[0]-mn[0], mx[2]-mn[2], mx[1]-mn[1], mn[2],
          (mx[0]+mn[0])/2, (mx[1]+mn[1])/2, [o.name for o in obs], uvs, cols, sorted({m.name for o in obs for m in o.data.materials})))
