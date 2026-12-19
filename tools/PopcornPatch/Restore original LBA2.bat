@echo off
rem Puts the original LBA2.DOS back: drag the game's folder onto this file.
if "%~1"=="" (
  echo Drag the game's folder onto this file to put the original LBA2.DOS back.
  pause
  exit /b 1
)
"%~dp0popcornpatch.exe" --restore "%~1"
pause
