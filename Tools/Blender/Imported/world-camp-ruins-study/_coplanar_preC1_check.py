import bpy, bmesh, numpy as np, json
exec(open("/workspace/crpg/models/world-camp-ruins-study/_coplanar.py").read())
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath="/workspace/crpg/models/world-camp-ruins-study/_old/pre-C1/exports/study-chest-open-empty.glb")
o=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
print("PRE_C1", json.dumps(coplanar_pairs(o)))
