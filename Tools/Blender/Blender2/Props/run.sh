#!/bin/bash
# Builds pieces in ONE Blender process (another worker builds Mine/Figures at the same time).
# Usage: ./run.sh [piece ...] [--g=lore|story|night|town] [--norender]   (no pieces = all)    ./run.sh breach [piece ...]
# Log: log/*.log
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
HERE="$(pwd -W)"
mkdir -p log
if [ "$1" = breach ]; then shift; "$B" --background --factory-startup --python "$HERE/Breach/build.py" -- "$@" > log/breach.log 2>&1; grep -h -E "^DONE|Error|Traceback|line [0-9]" log/breach.log | cut -c1-400; exit 0; fi
TAG=$(echo "$@" | tr -c 'a-zA-Z0-9_\n' '_' | cut -c1-40)
"$B" --background --factory-startup --python "$HERE/build.py" -- "$@" > log/build_$TAG.log 2>&1
grep -h -E "^DONE|^FAIL|Error|Traceback|line [0-9]" log/build_$TAG.log | cut -c1-400
