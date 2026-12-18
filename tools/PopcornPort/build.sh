#!/bin/sh
# build.sh: the test programs, against the engine's copy of the port -- pophost (a trace of a scripted run, to diff
# against runner.py's) and livetest (the port through POPAPI.H as the engine drives it, its sound to a WAV).
# MSYS2 ucrt64's g++, static so they run without its DLLs on PATH.
D=$(cd "$(dirname "$0")" && pwd)
S=$D/../../native/lba2-classic-community/SOURCES/POPCORN
export PATH=/c/msys64/ucrt64/bin:$PATH
cd "$D" || exit 1
g++ -std=c++17 -O1 -g -static -Wall -Wno-unused-label -I"$S" -o pophost.exe pophost.cpp "$S/POPMACHINE.CPP" "$S/POPCODE.CPP" "$S/POPTEXT.CPP" "$S/POPTEXTDATA.CPP" || exit 1
g++ -std=c++17 -O1 -g -static -Wall -Wno-unused-label -I"$S" -o livetest.exe livetest.cpp "$S/POPAPI.CPP" "$S/POPMACHINE.CPP" "$S/POPCODE.CPP" "$S/POPTEXT.CPP" "$S/POPTEXTDATA.CPP" -lpthread || exit 1
