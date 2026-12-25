@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\ModManager.ps1" -Action BackupSave
echo.
pause
