@echo off
setlocal
title Vybora
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-rdna-pre3.ps1" %*
set "RC=%ERRORLEVEL%"
echo.
if not "%RC%"=="0" echo O launcher terminou com erro (codigo %RC%).
pause
endlocal & exit /b %RC%
