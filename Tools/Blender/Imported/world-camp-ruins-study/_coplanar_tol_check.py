import bpy, bmesh, numpy as np, json
src=open("/workspace/crpg/models/world-camp-ruins-study/_coplanar.py").read().replace("def coplanar_pairs(o):","def coplanar_pairs(o, tol=5e-4):").replace("< 5e-4) & (I[i + 1:]","< tol) & (I[i + 1:]")
exec(src)
for f in ["exports/study-chest-open-empty.glb","_old/pre-C1/exports/study-chest-open-empty.glb"]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath="/workspace/crpg/models/world-camp-ruins-study/"+f)
    o=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
    for tol in (1e-3, 1.5e-3, 2e-3):
        r=coplanar_pairs(o,tol); print("TOL",f,tol*1000,r["pairs"],r["overlap_cm2"])
