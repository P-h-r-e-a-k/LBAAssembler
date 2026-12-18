@echo off
rem Rebuild the patch data from popcave.asm and compile the patcher (Windows, MSYS2 ucrt64 gcc).
rem   build.bat <path to the retail LBA2.DOS> [nasm]
if "%~1"=="" (echo usage: build.bat ^<retail LBA2.DOS^> [nasm] & exit /b 1)
set NASM=%~2
if "%NASM%"=="" set NASM=nasm
cd /d "%~dp0"
python gen_patch.py "%~1" "%NASM%" || exit /b 1
gcc -static -Os -Wall -o popcornpatch.exe popcornpatch.c
