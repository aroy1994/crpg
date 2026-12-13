"""W-1: the render-and-check previews for a bot-computer kit (CLAUDE.md, "Art tools").

    blender --background --factory-startup --python Tools/Blender/preview_bot_kit.py -- <kit folder> <out.png>

Imports the kit's single-piece FBX exports (not the showcase, combined, set or assembly-demo files), lays them out in a
row along X with their bases on the ground, and renders preview.py's three views with the baked textures.
"""
import os
import re
import sys

import bpy

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import preview  # noqa: E402

DUPLICATES = re.compile(r"showcase|combined|assembly|-set$", re.IGNORECASE)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    kit, out = argv[0], argv[1]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    exports = os.path.join(kit, "exports")
    x = 0.0
    placed = []
    for name in sorted(os.listdir(exports)):
        stem, ext = os.path.splitext(name)
        if ext.lower() != ".fbx" or DUPLICATES.search(stem):
            continue
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(exports, name))
        new = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
        if not new:
            continue
        lo, hi = preview._bounds(new)
        shift = (x - lo.x, -(lo.y + hi.y) / 2, -lo.z)
        for obj in [o for o in bpy.data.objects if o not in before and o.parent is None]:
            obj.location.x += shift[0]
            obj.location.y += shift[1]
            obj.location.z += shift[2]
        bpy.context.view_layer.update()
        x += (hi.x - lo.x) + 0.5
        placed += new
    preview.render(placed, out, color_type="TEXTURE")


main()
