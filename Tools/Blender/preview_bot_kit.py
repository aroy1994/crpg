"""W-1: the render-and-check previews for a bot-computer kit (CLAUDE.md, "Art tools").

    blender --background --factory-startup --python Tools/Blender/preview_bot_kit.py -- <kit folder> <out.png> [<out.jpg>]

The optional JPG is the small copy to commit (Batch 7 X-4); keep the full-size PNG outside Git for checking.

Imports the kit's single-piece FBX exports (not the showcase, combined, set or assembly-demo files), lays them out in a
row along X with their bases on the ground, and renders preview.py's three views with the baked textures.
"""
import os
import re
import sys

import bpy

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import preview  # noqa: E402

DUPLICATES = re.compile(r"showcase|combined|assembly", re.IGNORECASE)
LINE_LENGTH = 12.0


def is_duplicate(kit_name, stem):
    """Showcase/combined/assembly files and the whole kit as "<kit>-set" or "<kit>-full" (same rule as BotKitImporter)."""
    return bool(DUPLICATES.search(stem)) or stem.lower() in (kit_name.lower() + "-set", kit_name.lower() + "-full")


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    kit, out = argv[0], argv[1]
    jpg = argv[2] if len(argv) > 2 else None
    bpy.ops.wm.read_factory_settings(use_empty=True)
    exports = os.path.join(kit, "exports")
    x = 0.0
    y = 0.0
    line_depth = 0.0
    placed = []
    for name in sorted(os.listdir(exports)):
        stem, ext = os.path.splitext(name)
        if ext.lower() != ".fbx" or is_duplicate(os.path.basename(os.path.normpath(kit)), stem):
            continue
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(exports, name))
        new = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
        if not new:
            continue
        lo, hi = preview._bounds(new)
        # W-1b: big kits (60+ pieces) were too small to read in one row, so wrap into lines about LINE_LENGTH long.
        if x > 0 and x + (hi.x - lo.x) > LINE_LENGTH:
            x = 0.0
            y += line_depth + 0.5
            line_depth = 0.0
        shift = (x - lo.x, y - lo.y, -lo.z)
        for obj in [o for o in bpy.data.objects if o not in before and o.parent is None]:
            obj.location.x += shift[0]
            obj.location.y += shift[1]
            obj.location.z += shift[2]
        bpy.context.view_layer.update()
        x += (hi.x - lo.x) + 0.5
        line_depth = max(line_depth, hi.y - lo.y)
        placed += new
    preview.render(placed, out, color_type="TEXTURE", jpg_path=jpg)


main()
