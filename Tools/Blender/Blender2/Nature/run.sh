#!/bin/bash
# Builds Nature pieces in ONE Blender process (another worker runs Elder at the same time).
# Usage: ./run.sh atlas            rebuild the foliage atlas
#        ./run.sh [piece ...] [--norender] [--lods]   (no pieces = all 16)
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
HERE="$(pwd -W)"
mkdir -p log
if [ "$1" = atlas ]; then "$B" --background --factory-startup --python "$HERE/atlas.py" > log/atlas.log 2>&1; grep -E "BUILT|Error" log/atlas.log; exit 0; fi
if [ "$1" = check ]; then "$B" --background --factory-startup --python "$HERE/check_fbx.py" > log/check.log 2>&1; grep -E "^FBX|Error" log/check.log; exit 0; fi
"$B" --background --factory-startup --python "$HERE/build.py" -- "$@" > log/build.log 2>&1
grep -h -E "^DONE|Error|Traceback|line [0-9]" log/build.log
