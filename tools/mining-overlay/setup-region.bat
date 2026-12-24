@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File ".\sc-mining-overlay.ps1" -Setup
pause
