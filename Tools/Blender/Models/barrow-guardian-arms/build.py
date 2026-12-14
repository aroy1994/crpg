"""Barrow guardian arms (queue row C2b). One piece per run:

  blender.exe --background --factory-startup --python Tools/Blender/Models/barrow-guardian-arms/build.py -- --piece <name>
  ... -- --list            prints the piece names

Concept: docs/art/concepts/skarn/blender/barrow-guardian-arms/ (NOTES.md and sheets 1 and 2). Scope: Skarn.
Blender is Z up; a shield faces +Y with its top toward +Z and its pivot at the grip centre on the back. Sizes are metres.
"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import common
from common import mk, PIECES, ROOT
import pieces_arms  # noqa: F401  (they register the pieces)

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
