#!/bin/bash
# ./sheet.sh <out.png> <cell> <cols> <panels> <png...>   (paths relative to r3/)
cd "$(dirname "$0")"
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
out=$(cygpath -w "$(pwd)")/$1; shift; cell=$1; cols=$2; pan=$3; shift 3
fs=(); for f in "$@"; do fs+=("$(cygpath -w "$(pwd)/$f")"); done
"$B" --background --factory-startup --python "$(cygpath -w "$(pwd)")/contact.py" -- "$out" $cell $cols $pan "${fs[@]}" 2>&1 | grep -E "CONTACT|Error"
