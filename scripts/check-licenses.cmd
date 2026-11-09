@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0check-licenses.ps1" %*
exit /b %ERRORLEVEL%
