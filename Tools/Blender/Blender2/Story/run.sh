#!/bin/bash
# Builds pieces in ONE Blender process (another worker builds Nature at the same time).
# Usage: ./run.sh [piece ...] [--norender]   (no pieces = all baked props)    ./run.sh barn [--lod1]   Log: log/*.log
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
HERE="$(pwd -W)"
mkdir -p log
if [ "$1" = barn ]; then shift; "$B" --background --factory-startup --python "$HERE/build_barn.py" -- "$@" > log/barn.log 2>&1; grep -h -E "^DONE|Error|Traceback|line [0-9]" log/barn.log | cut -c1-400; exit 0; fi
"$B" --background --factory-startup --python "$HERE/build.py" -- "$@" > log/build.log 2>&1
grep -h -E "^DONE|^FAIL|Error|Traceback|line [0-9]" log/build.log | cut -c1-400
