#!/bin/bash
# Builds Elder pieces in ONE Blender process (other sets build at the same time). Usage: ./run.sh [atlas] [piece ...] [--norender]
# With no pieces it builds all 19. Log: log/build.log. Then: ./run.sh check  (re-imports every FBX)
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
HERE="$(pwd -W)"
mkdir -p log
if [ "$1" = atlas ]; then "$B" --background --factory-startup --python "$HERE/atlas.py" > log/atlas.log 2>&1; grep -E "BUILT|Error" log/atlas.log; shift; [ $# -eq 0 ] && exit 0; fi
if [ "$1" = check ]; then "$B" --background --factory-startup --python "$HERE/check_fbx.py" > log/check.log 2>&1; grep -E "^FBX|Error" log/check.log; exit 0; fi
"$B" --background --factory-startup --python "$HERE/build.py" -- "$@" > log/build.log 2>&1
grep -h -E "^DONE|Error|Traceback|line [0-9]" log/build.log
