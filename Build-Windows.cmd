@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -File "%~dp0Build-Windows.ps1"
if errorlevel 1 echo Build or test failed. Check Build logs.
pause
