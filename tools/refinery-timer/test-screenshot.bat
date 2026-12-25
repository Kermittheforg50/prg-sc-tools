@echo off
cd /d "%~dp0"
if "%~1"=="" (
  echo Drag a screenshot of the refinery screen onto this file to see what the timer reads from it.
  pause
  exit /b
)
powershell -NoProfile -ExecutionPolicy Bypass -File ".\sc-refinery-timer.ps1" -TestImage "%~1"
pause
