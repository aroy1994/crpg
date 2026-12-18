#!/bin/bash
# r3 ground cover. Usage: ./run.sh atlas | ./run.sh [piece ...] [--norender]
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
HERE="$(pwd -W)"
mkdir -p log
if [ "$1" = atlas ]; then "$B" --background --factory-startup --python "$HERE/gc_atlas.py" > log/atlas.log 2>&1; grep -E "BUILT|Error|Traceback|line [0-9]" log/atlas.log; exit 0; fi
"$B" --background --factory-startup --python "$HERE/gc_build.py" -- "$@" > log/build.log 2>&1
grep -h -E "^DONE|^SHEET|Error|Traceback|line [0-9]" log/build.log
