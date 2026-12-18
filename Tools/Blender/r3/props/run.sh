#!/bin/bash
# r3 props in ONE Blender process. Usage: ./run.sh [piece ...] [--g=group] [--norender]
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
HERE="$(pwd -W)"
mkdir -p log
TAG=$(echo "$@" | tr -c 'a-zA-Z0-9_\n' '_' | cut -c1-40)
"$B" --background --factory-startup --python "$HERE/build.py" -- "$@" > log/build_$TAG.log 2>&1
grep -h -E "^DONE|^FAIL|Error|Traceback|line [0-9]" log/build_$TAG.log | cut -c1-400
