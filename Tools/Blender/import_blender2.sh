#!/bin/bash
# CC-0b: copies the Blender 2 output into this checkout (see import_blender2.js for what goes where).
# Run from Git Bash in the main checkout:  Tools/Blender/import_blender2.sh [--dry-run] [--scripts-only] [--from <folder>]
exec node "$(dirname "$0")/import_blender2.js" "$@"
