@echo off
rem Spectra: short for py -3 .claude\scripts\spectra.py (cmd: spectra approve 1, PowerShell: .\spectra approve 1)
setlocal
set "SPECTRA=%~dp0.claude\scripts\spectra.py"
where py >nul 2>nul
if %errorlevel%==0 (py -3 "%SPECTRA%" %*) else (python "%SPECTRA%" %*)
exit /b %errorlevel%
