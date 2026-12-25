@echo off
rem Runs the Fast reader on a folder of screenshots: calibrate-reader.bat "C:\path\to\screenshots" [-Cut 5]
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0calibrate-reader.ps1" -Folder %*
pause
