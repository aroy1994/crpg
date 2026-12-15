"""Dressing (Blender-2 section 2.6). Everything comes from ../_props/props.py (the 14 December clutter kit's helpers and
materials, copied and re-pathed, plus this section's own); pieces live in pieces.py."""
import os, sys
sys.dont_write_bytecode = True
_PROPS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "_props")
exec(compile(open(os.path.join(_PROPS, "props.py")).read(), os.path.join(_PROPS, "props.py"), "exec"))
ROOT = os.path.dirname(os.path.abspath(__file__))
SET = "Dressing"
