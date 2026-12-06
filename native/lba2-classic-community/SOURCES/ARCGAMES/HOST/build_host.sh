#!/bin/sh
# The arcade games' own test program (ARCHOST.CPP), built on its own: build_host.sh <out exe>
here=$(cd "$(dirname "$0")" && pwd)
out=${1:-$here/archost.exe}
PATH=/c/msys64/ucrt64/bin:$PATH g++ -std=c++17 -O2 -Wall -Wno-unused-function -I"$here/.." "$here/../ARCKIT.CPP" "$here/../ARCGAMES.CPP" \
  "$here/../MAZE.CPP" "$here/../SHOOTER.CPP" "$here/../MINE.CPP" "$here/../WACK.CPP" "$here/ARCHOST.CPP" -static -o "$out"
