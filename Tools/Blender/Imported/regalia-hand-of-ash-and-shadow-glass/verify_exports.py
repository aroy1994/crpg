
import bpy, sys, os, json, glob
root = sys.argv[sys.argv.index("--") + 1]
res = {}
for fp in sorted(glob.glob(os.path.join(root, "exports", "*.glb")) + glob.glob(os.path.join(root, "exports", "*.fbx"))):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if fp.endswith(".glb"): bpy.ops.import_scene.gltf(filepath=fp)
    else: bpy.ops.import_scene.fbx(filepath=fp)
    bpy.context.view_layer.update()
    objs = {}
    for o in bpy.context.scene.objects:
        d = {"type": o.type, "parent": o.parent.name if o.parent else None, "loc": [round(v, 4) for v in o.matrix_world.translation]}
        if o.type == 'MESH':
            me = o.data; me.calc_loop_triangles()
            ws = [o.matrix_world @ v.co for v in me.vertices]
            d["tris"] = len(me.loop_triangles); d["uv"] = [l.name for l in me.uv_layers]
            d["world_min"] = [round(min(p[i] for p in ws), 4) for i in range(3)]; d["world_max"] = [round(max(p[i] for p in ws), 4) for i in range(3)]
            mats = []
            for s in o.material_slots:
                m = s.material; imgs = []
                if m and m.use_nodes:
                    for n in m.node_tree.nodes:
                        if n.type == 'TEX_IMAGE' and n.image:
                            lk = [l.to_socket.name for l in n.outputs[0].links]
                            imgs.append((n.image.name, n.image.size[0], ",".join(lk) or "-"))
                mats.append({"name": m.name if m else None, "images": imgs})
            d["materials"] = mats
        objs[o.name] = d
    res[os.path.basename(fp)] = objs
with open(os.path.join(root, "export_verify.json"), "w") as f: json.dump(res, f, indent=1)
print("VERIFY_OK", len(res))
