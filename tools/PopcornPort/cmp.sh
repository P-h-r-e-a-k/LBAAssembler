#!/bin/sh
# cmp.sh <name> <script> <ms> [extra runner/pophost args]: the original program under runner.py and the port under
# pophost, the same script for <ms> of the program's time; their traces diffed (nothing printed after the line
# counts = the same events at the same times with the same memory).
# env: POPCORN_EXE (the CD's UNSUPP/POPCORN/POPCORN.EXE), PYTHON (one with unicorn, capstone and Pillow),
#      POPCORN_WORK (where the runs go; default ./cmp)
D=$(cd "$(dirname "$0")" && pwd)
W=${POPCORN_WORK:-cmp}
PY=${PYTHON:-python}
n=$1; s=$2; ms=$3; shift 3
rm -rf "$W/ref_$n" "$W/port_$n"; mkdir -p "$W/port_$n/files"
"$PY" "$D/runner.py" "$POPCORN_EXE" "$W/ref_$n" --script "$s" --ms "$ms" --hash "$@" | head -1 &
"$D/pophost.exe" "$POPCORN_EXE" "$W/port_$n" --script "$s" --ms "$ms" "$@"
wait
tr -d '\r' < "$W/ref_$n/trace.txt" > "$W/ref_$n/t.txt"
wc -l "$W/ref_$n/t.txt" "$W/port_$n/trace.txt" | head -2
diff "$W/ref_$n/t.txt" "$W/port_$n/trace.txt" | head -8
