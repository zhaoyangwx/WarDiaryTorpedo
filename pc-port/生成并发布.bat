@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\release.ps1" Publish
if errorlevel 1 (
    pause
    exit /b 1
)
exit /b 0
