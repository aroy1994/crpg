#!/bin/bash
# Prints a NOTES.md table row per report/<piece>.json of one set:  ./table.sh <set folder>
# | piece | old size | new size | dev % | tris LOD0 / LOD1 | maps |
cd "$1"
for f in report/*.json; do
  j=$(tr -d ' \n' < "$f")
  g() { echo "$j" | grep -o "\"$1\":[^]]*]" | head -1 | sed "s/\"$1\":\[//; s/]//"; }
  s() { echo "$j" | grep -o "\"$1\":[^,}]*" | head -1 | sed "s/\"$1\"://; s/\"//g"; }
  name=$(s name); tris=$(g tris | sed 's/,/ \/ /'); old=$(g old_size_u | sed 's/,/ × /g'); new=$(g size_u | sed 's/,/ × /g')
  dev=$(g dev_pct | sed 's/,/, /g'); tex=$(s texture); ot=$(s old_tris)
  echo "| $name | $old | $new | $dev | $ot → $tris | ${tex:-library} |"
done
