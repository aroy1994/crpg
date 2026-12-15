#!/bin/bash
# Builds Town pieces in ONE Blender process (another worker builds Elder at the same time; the brief allows 2 in all).
# Usage: ./run.sh [atlas] [piece ...] [--norender] [--lod1]   (no pieces = all 20)   ./run.sh sheet   ./run.sh check
# Logs: log/build.log, log/atlas.log, log/sheet.log, log/check.log
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
HERE="$(pwd -W)"
mkdir -p log
if [ "$1" = atlas ]; then "$B" --background --factory-startup --python "$HERE/detail.py" -- atlas > log/atlas.log 2>&1; grep -E "BUILT|Error" log/atlas.log; shift; [ $# -eq 0 ] && exit 0; fi
if [ "$1" = sheet ]; then "$B" --background --factory-startup --python "$HERE/sheet.py" > log/sheet.log 2>&1; grep -E "SHEET|Error" log/sheet.log; exit 0; fi
if [ "$1" = check ]; then "$B" --background --factory-startup --python "$HERE/check_fbx.py" > log/check.log 2>&1; grep -E "^FBX|^COLORS|Error" log/check.log; exit 0; fi
"$B" --background --factory-startup --python "$HERE/build.py" -- "$@" > log/build.log 2>&1
grep -h -E "^DONE|Error|Traceback|line [0-9]" log/build.log
