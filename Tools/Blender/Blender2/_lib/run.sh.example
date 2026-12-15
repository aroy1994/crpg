#!/bin/bash
# Builds the named pieces (or all of them), three at a time. Logs go to log/<piece>.log.
cd "$(dirname "$0")"
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
mkdir -p log
if [ $# -eq 0 ]; then set -- $("$B" --background --factory-startup --python build_mine_kit.py -- --list 2>/dev/null | grep '^PIECES' | cut -d' ' -f2-); fi
printf '%s\n' "$@" | xargs -P 3 -I{} sh -c '"$0" --background --factory-startup --python build_mine_kit.py -- --piece {} > log/{}.log 2>&1; if grep -q "^DONE" log/{}.log; then echo "ok   {}"; else echo "FAIL {}"; fi' "$B"
