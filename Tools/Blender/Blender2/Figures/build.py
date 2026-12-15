"""Builds Figures pieces in ONE Blender process (bake, LOD, FBX + GLB, preview sheet, report/<piece>.json).

    blender.exe --background --factory-startup --python Figures/build.py -- [piece ...] [--norender] [--measure] [--list]
"""
import sys; sys.dont_write_bytecode = True  # Blender ignores PYTHONDONTWRITEBYTECODE
import os
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(0, os.path.join(os.path.dirname(HERE), "_lib"))
import bakeset  # noqa: E402
import pieces  # noqa: E402

bakeset.main(HERE, "Figures", pieces, pieces.materials)
