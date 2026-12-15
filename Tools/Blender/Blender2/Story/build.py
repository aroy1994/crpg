"""Builds this set's pieces in one Blender process:
    blender.exe --background --factory-startup --python <set>/build.py -- [piece ...] [--norender] [--list]"""
import os, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(0, os.path.join(HERE, "..", "_props"))
import common
import pieces  # noqa: F401  (registers the pieces)
import propbuild
propbuild.main(common)
