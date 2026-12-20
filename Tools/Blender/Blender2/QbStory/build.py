"""QB-4: builds the story props in one Blender process, on the Blender-2 section-3 driver (../Props/newbuild.py).
    blender.exe --background --factory-startup --python Blender2/QbStory/build.py -- [piece ...] [--norender] [--list]
Output (git-ignored): fbx/, glb/, maps/, previews/, report/ in this folder. Copy fbx/*.fbx and maps/**/T_*_{BaseColor,
Normal,Mask}.png into Assets/_Project/Art/Generated/Blender/b2-props/{Models,Textures}/ (copy_to_assets.js), then run
Crpg.Editor.Blender2Importer in Unity to make the materials."""
import os, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
B2 = os.path.abspath(os.path.join(HERE, ".."))
for p in (os.path.join(B2, "_lib"), os.path.join(B2, "_props"), os.path.join(B2, "Props"), HERE):
    sys.path.insert(0, p)
import common
common.PIECES.clear()
import pieces_qb4  # noqa: F401
import newbuild

newbuild.main(common)
