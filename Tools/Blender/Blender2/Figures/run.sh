#!/bin/bash
# Builds Figures pieces in ONE Blender process (another set may be building at the same time).
# Usage: ./run.sh [piece ...] [--norender] [--measure]     (no pieces = all). Log: log/build.log
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
HERE="$(pwd -W)"
mkdir -p log
"$B" --background --factory-startup --python "$HERE/build.py" -- "$@" > log/build.log 2>&1
grep -h -E "^DONE|^MEASURE|^FAIL|Error|Traceback|line [0-9]" log/build.log
