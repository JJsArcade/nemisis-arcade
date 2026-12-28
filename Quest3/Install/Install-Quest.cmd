@echo off
setlocal
rem Let Windows PowerShell load its own modules when launched from PowerShell 7.
set "PSModulePath="
pushd "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install-Quest.ps1" %*
set "RESULT=%ERRORLEVEL%"
popd
pause
exit /b %RESULT%
