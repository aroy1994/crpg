#!/bin/bash
# Rebuilds the library: maps + flat previews (build.py), trim sheets (trims.py), Cycles renders (render.py) and the
# contact sheets. Two Blender processes at most. Usage: ./run.sh [maps|trims|render|sheets|all] [names...]
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
HERE="$(pwd -W)"
mkdir -p log
step=${1:-all}; shift
names="$*"
[ -z "$names" ] && names=$("$B" --background --factory-startup --python "$HERE/build.py" -- --list 2>/dev/null | grep '^MATERIALS' | cut -d' ' -f2-)
half() {  # split the names into two lists, alternating, so the two processes get similar loads
  local i=0 a="" b=""
  for n in $names; do if [ $((i % 2)) -eq 0 ]; then a="$a $n"; else b="$b $n"; fi; i=$((i + 1)); done
  echo "$a|$b"
}
two() {  # two() <script> : runs the script on each half in parallel
  local s=$1 ab; ab=$(half)
  "$B" --background --factory-startup --python "$HERE/$s" -- ${ab%%|*} > log/${s%.py}_a.log 2>&1 &
  "$B" --background --factory-startup --python "$HERE/$s" -- ${ab##*|} > log/${s%.py}_b.log 2>&1 &
  wait
  grep -h -E "^BUILT|^RENDERED|Error|Traceback" log/${s%.py}_a.log log/${s%.py}_b.log
}
if [ "$step" = maps ] || [ "$step" = all ]; then two build.py; fi
if [ "$step" = trims ] || [ "$step" = all ]; then "$B" --background --factory-startup --python "$HERE/trims.py" > log/trims.log 2>&1; grep -E "^BUILT|Error|Traceback" log/trims.log; fi
if [ "$step" = render ] || [ "$step" = all ]; then two render.py; [ -z "$*" ] && "$B" --background --factory-startup --python "$HERE/render.py" -- trim_timber trim_stone > log/render_trims.log 2>&1; grep -h -E "^RENDERED|Error|Traceback" log/render_trims.log; fi
if [ "$step" = sheets ] || [ "$step" = all ]; then "$B" --background --factory-startup --python "$HERE/sheets.py" > log/sheets.log 2>&1; grep -E "CONTACT|Error" log/sheets.log; fi
