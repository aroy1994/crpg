"""Preview renders for every Blender model (CLAUDE.md, "Art tools": render and check every model).

    import preview; preview.render(objects, "Tools/Blender/Previews/<model>.png")

One PNG with three views side by side: a three-quarter view from the game camera's angle (about 50 degrees down), a
front view and a side view, each with a 1.8 m figure block beside the model for scale. Workbench, flat lighting with
the vertex colors, so proportions, gaps and floating parts are easy to see.
"""
import math
import os

import bpy
import numpy as np
from mathutils import Vector

SIZE = 640
JPG_MAX = 1024


def _scale_block(offset_x, offset_y=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1)
    block = bpy.context.active_object
    block.name = "ScaleFigure_1.8m"
    block.scale = (0.45, 0.3, 1.8)
    block.location = (offset_x, offset_y, 0.9)
    mat = bpy.data.materials.get("PreviewBlock") or bpy.data.materials.new("PreviewBlock")
    mat.diffuse_color = (0.55, 0.6, 0.7, 1)
    block.data.materials.append(mat)
    return block


def _bounds(objects):
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for obj in objects:
        for corner in obj.bound_box:
            world = obj.matrix_world @ Vector(corner)
            lo = Vector((min(lo[i], world[i]) for i in range(3)))
            hi = Vector((max(hi[i], world[i]) for i in range(3)))
    return lo, hi


def _camera(name, direction, target, distance, ortho_scale):
    cam_data = bpy.data.cameras.new(name)
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = ortho_scale
    cam = bpy.data.objects.new(name, cam_data)
    bpy.context.scene.collection.objects.link(cam)
    cam.location = target + direction.normalized() * distance
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    return cam


def render(objects, path, color_type="VERTEX", jpg_path=None, block_offset=None):
    """Renders the objects (already placed, origin at their base) and saves the three-view PNG to path.

    color_type: "VERTEX" for our kit (colors in the mesh), "TEXTURE" for imported models with baked textures (W-1).
    jpg_path: also save a copy scaled down to JPG_MAX px wide, for committing (Batch 7 X-4).
    block_offset: (x, y) for the scale block; default beside the model on +X. Characters in a T- or A-pose pass a spot
    behind them too, so the block doesn't hide them in the side view.
    """
    scene = bpy.context.scene
    lo, hi = _bounds(objects)
    block = _scale_block(hi.x + 0.6) if block_offset is None else _scale_block(block_offset[0], block_offset[1])
    lo2, hi2 = _bounds(list(objects) + [block])
    center = (lo2 + hi2) / 2
    extent = max(hi2.x - lo2.x, hi2.y - lo2.y, hi2.z - lo2.z, 1.0)

    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = color_type
    # The kit writes its colors to a "Col" corner attribute; Workbench shows the active one.
    for obj in objects:
        attrs = getattr(obj.data, "color_attributes", None)
        if attrs is not None and len(attrs) > 0:
            attrs.active_color = attrs[0]
            attrs.render_color_index = 0
    scene.display.shading.show_cavity = True
    scene.display.shading.show_object_outline = True
    scene.render.resolution_x = SIZE
    scene.render.resolution_y = SIZE
    scene.render.film_transparent = False
    world = scene.world or bpy.data.worlds.new("PreviewWorld")
    scene.world = world
    world.color = (0.16, 0.16, 0.18)

    # Game camera: about 50 degrees down, looking from the south-west (Unity's +Z is Blender's +Y here).
    pitch = math.radians(50)
    views = [
        ("three_quarter", Vector((-math.cos(pitch) * 0.7, -math.cos(pitch) * 0.7, math.sin(pitch)))),
        ("front", Vector((0, -1, 0.0001))),
        ("side", Vector((1, 0, 0.0001))),
    ]
    tiles = []
    folder = os.path.dirname(path)
    os.makedirs(folder, exist_ok=True)
    for name, direction in views:
        cam = _camera("Preview_" + name, direction, center, extent * 3, extent * 1.25)
        scene.camera = cam
        tile = os.path.join(folder, f"_tile_{name}.png")
        scene.render.filepath = tile
        bpy.ops.render.render(write_still=True)
        tiles.append(tile)
        bpy.data.objects.remove(cam)

    # Side by side in one PNG.
    pixels = []
    for tile in tiles:
        image = bpy.data.images.load(tile)
        pixels.append(np.array(image.pixels[:]).reshape(SIZE, SIZE, 4))
        bpy.data.images.remove(image)
        os.remove(tile)
    sheet = np.concatenate(pixels, axis=1)
    out = bpy.data.images.new("PreviewSheet", SIZE * 3, SIZE, alpha=True)
    out.pixels = sheet.flatten().tolist()
    out.filepath_raw = path
    out.file_format = "PNG"
    out.save()
    if jpg_path:
        # Batch 7 X-4: the copy that goes into Git is a JPG at most 1024 px wide; the full-size PNG is for checking.
        width = min(SIZE * 3, JPG_MAX)
        out.scale(width, round(SIZE * width / (SIZE * 3)))
        out.filepath_raw = os.path.abspath(jpg_path)
        out.file_format = "JPEG"
        out.save()
        print("PREVIEW", jpg_path)
    bpy.data.images.remove(out)
    bpy.data.objects.remove(block)
    print("PREVIEW", path)
