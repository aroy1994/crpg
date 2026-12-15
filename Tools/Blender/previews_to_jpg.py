"""Make a small JPG copy of each Meshy character preview, for committing.

The PNG previews from build_meshy_batch.py are about 2 MB each (117 MB for the 31 characters), which is more Git LFS
room than the project has. This writes <name>.jpg beside each meshy-*.png, at most 1600 px wide. The PNGs stay on disk
and are git-ignored.

    blender --background --factory-startup --python Tools/Blender/previews_to_jpg.py
"""
import glob
import os

import bpy

FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), "Previews")
MAX_WIDTH = 1600

scene = bpy.context.scene
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 82
scene.render.image_settings.color_mode = "RGB"
scene.view_settings.view_transform = "Standard"

count = 0
for path in sorted(glob.glob(os.path.join(FOLDER, "meshy-*.png"))):
    image = bpy.data.images.load(path)
    width, height = image.size
    if width > MAX_WIDTH:
        image.scale(MAX_WIDTH, int(height * MAX_WIDTH / width))
    image.save_render(path[:-4] + ".jpg", scene=scene)
    bpy.data.images.remove(image)
    count += 1

print(f"previews_to_jpg: wrote {count} JPG files")
