@echo off
setlocal
set "REC="
if /I "%~1"=="-IncludeRecordings" set "REC=-IncludeRecordings"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\release.ps1" Publish %REC%
if errorlevel 1 (
    pause
    exit /b 1
)
exit /b 0
