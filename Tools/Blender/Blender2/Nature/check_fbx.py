"""Re-imports every Nature FBX and prints objects, triangles, colour layers, material slots and bounds (Unity order).

    blender.exe --background --factory-startup --python Nature/check_fbx.py
"""
import os, glob
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
for path in sorted(glob.glob(os.path.join(HERE, "fbx", "*.fbx"))):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    obs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    for o in obs:
        me = o.data
        pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
        lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
        hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
        tris = sum(len(p.vertices) - 2 for p in me.polygons)
        cols = [(c.name, c.domain, c.data_type) for c in me.color_attributes]
        print("FBX %-14s %-18s tris %5d size %.2f x %.2f x %.2f low %.2f colours %s mats %s uv %d custom_normals %s" % (
            os.path.basename(path)[:-4], o.name, tris, hi.x - lo.x, hi.z - lo.z, hi.y - lo.y, lo.z, cols,
            [m.name for m in me.materials], len(me.uv_layers), me.has_custom_normals))
