@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File ".\sc-refinery-timer.ps1" -Demo
pause
