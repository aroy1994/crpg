"""Mine kit (queue row B1). One piece per run:

  blender.exe --background --factory-startup --python Tools/Blender/Models/mine-kit/build_mine_kit.py -- --piece <name>
  ... -- --list            prints the piece names

Concept: docs/art/concepts/world/blender/mine-kit/ (NOTES.md and sheets A to D). Scope: world.
Blender is Z up with the front on -Y; a tunnel runs along Y. Sizes are metres.
The pieces live in pieces_tunnel.py, pieces_timber.py, pieces_track.py and pieces_props.py; common.py holds shared parts.
"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import common
from common import mk, PIECES, ROOT
import pieces_tunnel, pieces_timber, pieces_track, pieces_props  # noqa: F401  (they register the pieces)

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
