@echo off
rem Opens AIZEN. If it is already open, this brings its cockpit back.
cd /d "%~dp0"
if not exist "dist\v2\AizenSpatial.exe" (echo AIZEN is not built yet. Run setup.ps1 first. & pause & exit /b 1)
tasklist /fi "imagename eq Aizen.exe" | find /i "Aizen.exe" >nul && "dist\app\aizen-cli.exe" quit >nul
start "" "dist\v2\AizenSpatial.exe"
