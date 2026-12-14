"""Weapons by tier (queue row C1). One piece per run:

  blender.exe --background --factory-startup --python Tools/Blender/Models/weapons-by-tier/build.py -- --piece <name>
  ... -- --list            prints the piece names

Concept: docs/art/concepts/world/blender/weapons-by-tier/ (NOTES.md and sheets 1 to 5). Scope: world.
Blender is Z up; a held weapon lies along +Y with its pivot at the grip centre; blade flats face +Z and -Z. Sizes are metres.
"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import common
from common import mk, PIECES, ROOT
import pieces_blades, pieces_hafted, pieces_ranged  # noqa: F401  (they register the pieces)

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
