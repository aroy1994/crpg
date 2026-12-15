"""Builds section 3's props in one Blender process:
    blender.exe --background --factory-startup --python Props/build.py -- [piece ...] [--g=<group>] [--norender] [--list]
Groups: lore, story, night, town (the mended ward stones are built by Breach/build.py)."""
import os, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(0, os.path.join(HERE, "..", "_props")); sys.path.insert(0, os.path.join(HERE, "..", "_lib"))
import common
import pieces_lore, pieces_story, pieces_night, pieces_town  # noqa: F401  (register the pieces)
import newbuild
newbuild.main(common)
