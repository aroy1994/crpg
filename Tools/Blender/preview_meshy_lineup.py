"""Line-up of the built Meshy characters, side by side at their true heights (Batch 9, AA-1).

    blender --background --factory-startup --python Tools/Blender/preview_meshy_lineup.py -- [--out <png>] [--rows 2]

Reads the exported FBX of every character in build_meshy_batch.CHARACTERS from Tools/Meshy/_built/<slug>/ (so it also
checks what Unity will get: the height after the FBX round trip and the bone count are printed as LINEUP lines), puts
them in the table's order with a 1.8 m block at the start of each row, and renders a front view of each row at one
scale. The rows are stacked into Tools/Blender/Previews/meshy-lineup.png.
"""
import argparse
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import build_meshy_batch as batch  # noqa: E402

GAP = 0.25           # metres between two figures
PIXELS_PER_METRE = 215
ROW_HEIGHT_M = 2.85  # tall enough for the 2.5 m howe-guard


def load(slug):
    """Imports one built FBX; returns (LOD0 mesh, height, bone count)."""
    folder = os.path.join(batch.BUILT, slug)
    path = os.path.join(folder, slug + ".fbx")
    if not os.path.exists(path):
        return None
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path, ignore_leaf_bones=False, automatic_bone_orientation=False)
    new = [o for o in bpy.data.objects if o not in before]
    armature = next(o for o in new if o.type == "ARMATURE")
    body = next(o for o in new if o.type == "MESH" and o.name.split(".")[0].endswith("_LOD0"))
    for obj in new:
        if obj.type == "MESH" and obj is not body:
            obj.hide_render = True
    armature.hide_render = True
    bpy.context.view_layer.update()
    points = [body.matrix_world @ v.co for v in body.data.vertices]
    height = max(p.z for p in points) - min(p.z for p in points)
    low = min(p.z for p in points)

    texture = os.path.join(folder, "Textures", slug + "_BaseColor.png")
    material = bpy.data.materials.new(slug)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    image_node = nodes.new("ShaderNodeTexImage")
    if os.path.exists(texture):
        image_node.image = bpy.data.images.load(texture)
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    material.node_tree.links.new(image_node.outputs["Color"], bsdf.inputs["Base Color"])
    nodes.active = image_node
    body.data.materials.clear()
    body.data.materials.append(material)
    print(f"LINEUP {slug}: FBX height {height:.3f} m, lowest point {low:.4f}, {len(armature.data.bones)} bones, "
          f"armature scale {armature.scale.x:.3f}")
    root = armature if body.parent is armature else body
    return root, body, points, height


def block(x):
    bpy.ops.mesh.primitive_cube_add(size=1)
    cube = bpy.context.active_object
    cube.scale = (0.45, 0.3, 1.8)
    cube.location = (x, 0.0, 0.9)
    material = bpy.data.materials.new("Block")
    material.diffuse_color = (0.55, 0.6, 0.7, 1)
    cube.data.materials.append(material)
    return cube


def render_row(x_from, x_to, y, path, width_px):
    scene = bpy.context.scene
    camera_data = bpy.data.cameras.new("Row")
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = x_to - x_from
    camera = bpy.data.objects.new("Row", camera_data)
    scene.collection.objects.link(camera)
    camera.location = ((x_from + x_to) / 2, y - 20, ROW_HEIGHT_M / 2 - 0.1)
    camera.rotation_euler = (1.5707963, 0, 0)
    scene.camera = camera
    scene.render.resolution_x = width_px
    scene.render.resolution_y = round(ROW_HEIGHT_M * width_px / (x_to - x_from))
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(camera)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(prog="preview_meshy_lineup.py")
    parser.add_argument("--out", default=os.path.join(batch.PREVIEWS, "meshy-lineup.png"))
    parser.add_argument("--rows", type=int, default=2)
    args = parser.parse_args(argv)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    scene.display.shading.show_object_outline = True
    scene.world = bpy.data.worlds.new("Lineup")
    scene.world.color = (0.16, 0.16, 0.18)

    slugs = [c[1] for c in batch.CHARACTERS]
    per_row = -(-len(slugs) // args.rows)
    rows, widest = [], 0.0
    for r in range(args.rows):
        y = 0.0
        x = 0.0
        shown = [block(x)]
        x += 0.225 + GAP
        for slug in slugs[r * per_row:(r + 1) * per_row]:
            loaded = load(slug)
            if loaded is None:
                print("LINEUP", slug, "MISSING")
                continue
            root, body, points, height = loaded
            lo_x, hi_x = min(p.x for p in points), max(p.x for p in points)
            root.location += Vector((x - lo_x, y, 0))
            x += (hi_x - lo_x) + GAP
            shown.append(body)
        rows.append((shown, x))
        widest = max(widest, x)

    width_px = round((widest + 0.5) * PIXELS_PER_METRE)
    tiles = []
    folder = os.path.dirname(os.path.abspath(args.out))
    for index, (shown, _) in enumerate(rows):
        # An orthographic camera sees every row at once, so the other rows are switched off for this render.
        for other, _ in rows:
            for obj in other:
                obj.hide_render = other is not shown
        tile = os.path.join(folder, f"_lineup_row{index}.png")
        render_row(-0.5, widest, 0.0, tile, width_px)
        image = bpy.data.images.load(tile)
        w, h = image.size
        tiles.append(np.array(image.pixels[:]).reshape(h, w, 4))
        bpy.data.images.remove(image)
        os.remove(tile)
    sheet = np.concatenate(tiles[::-1], axis=0)  # image rows run bottom-up: the first row ends on top
    out = bpy.data.images.new("Lineup", sheet.shape[1], sheet.shape[0], alpha=True)
    out.pixels = sheet.flatten().tolist()
    out.filepath_raw = os.path.abspath(args.out)
    out.file_format = "PNG"
    out.save()
    print("PREVIEW", args.out)


if __name__ == "__main__":
    main()
