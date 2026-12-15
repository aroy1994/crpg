#!/bin/bash
# Builds Boomtown pieces in ONE Blender process (the Market worker runs at the same time; the brief allows 2 in all).
# Usage: ./run.sh [atlas] [piece ...] [--norender]   (no pieces = all 8)   ./run.sh sheet   ./run.sh check
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
HERE="$(pwd -W)"
mkdir -p log
if [ "$1" = atlas ]; then "$B" --background --factory-startup --python "$HERE/detail.py" > log/atlas.log 2>&1; grep -E "BUILT|Error" log/atlas.log; shift; [ $# -eq 0 ] && exit 0; fi
if [ "$1" = sheet ]; then "$B" --background --factory-startup --python "$HERE/sheet.py" > log/sheet.log 2>&1; grep -E "SHEET|Error" log/sheet.log; exit 0; fi
if [ "$1" = check ]; then "$B" --background --factory-startup --python "$HERE/check_fbx.py" > log/check.log 2>&1; grep -E "^FBX|^COLORS|Error" log/check.log; exit 0; fi
"$B" --background --factory-startup --python "$HERE/build.py" -- "$@" > log/build.log 2>&1
grep -h -E "^DONE|Error|Traceback|line [0-9]" log/build.log
