"""Dock kit (queue row B7). One piece per run:

  blender.exe --background --factory-startup --python Tools/Blender/Models/docks/build.py -- --piece <name>
  ... -- --list            prints the piece names

Concept: docs/art/concepts/world/blender/docks/ (NOTES.md and sheet A). Scope: world.
Blender is Z up; sizes are metres; see each piece for its pivot. Sizes are metres.
"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import common
from common import mk, PIECES, ROOT
import pieces_dock  # noqa: F401  (they register the pieces)

if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--list" in args:
        print("PIECES " + " ".join(PIECES)); sys.exit(0)
    name = args[args.index("--piece") + 1]
    fn, opts = PIECES[name]
    mk.reset()
    common.materials()
    parts = fn()
    mk.build_piece(name, parts, ROOT, renders="--no-render" not in args, **opts)
