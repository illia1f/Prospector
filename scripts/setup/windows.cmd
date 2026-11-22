@echo off
rem Windows entry point for setup: runs windows.ps1 (docs: docs/guide/using/getting-started.md). Batch files aren't subject to
rem PowerShell's execution policy, and -ExecutionPolicy Bypass lifts it for this one run without changing any setting.
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0windows.ps1" %*
set "exitcode=%ERRORLEVEL%"
rem No mode given: usually a double-click, so keep the window open to leave the summary or the error readable.
if "%~1"=="" pause
exit /b %exitcode%
