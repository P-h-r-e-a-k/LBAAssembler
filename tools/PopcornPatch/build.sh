#!/bin/sh
# Rebuild the patch data from popcave.asm and compile the patcher.
#   ./build.sh <path to the retail LBA2.DOS> [nasm] [cc]
set -e
cd "$(dirname "$0")"
DOS="${1:?usage: build.sh <retail LBA2.DOS> [nasm] [cc]}"
NASM="${2:-nasm}"
CC="${3:-cc}"
python3 gen_patch.py "$DOS" "$NASM" 2>/dev/null || python gen_patch.py "$DOS" "$NASM"
case "$(uname -s 2>/dev/null)" in
  MINGW*|MSYS*|CYGWIN*) "$CC" -static -Os -Wall -o popcornpatch.exe popcornpatch.c ;;
  *) "$CC" -Os -Wall -o popcornpatch popcornpatch.c ;;
esac
