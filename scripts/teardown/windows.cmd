@echo off
rem Windows entry point for teardown: runs windows.ps1 (docs: docs/guide/using/getting-started.md). Same wrapper as setup's: batch
rem files aren't subject to PowerShell's execution policy, and -ExecutionPolicy Bypass lifts it for this one run.
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0windows.ps1" %*
set "exitcode=%ERRORLEVEL%"
rem On failure, keep a double-clicked window open so the error stays readable.
if not "%exitcode%"=="0" pause
exit /b %exitcode%
