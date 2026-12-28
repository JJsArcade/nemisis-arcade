@echo off
setlocal
set "PSModulePath="
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build-Quest.ps1" %*
set "RESULT=%ERRORLEVEL%"
pause
exit /b %RESULT%
