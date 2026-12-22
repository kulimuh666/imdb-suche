@echo off
REM Baut ImdbSearch.exe, ImdbShell.dll und ImdbSetup.exe aus dem Quellcode.
cd /d "%~dp0"
set CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo csc.exe nicht gefunden - .NET Framework 4.x erforderlich.
  pause
  exit /b 1
)
"%CSC%" /nologo /target:exe /platform:x64 /out:ImdbSearch.exe ImdbSearch.cs
if errorlevel 1 ( echo FEHLER: ImdbSearch.exe & pause & exit /b 1 )
"%CSC%" /nologo /target:library /platform:x64 /out:ImdbShell.dll ImdbShell.cs
if errorlevel 1 ( echo FEHLER: ImdbShell.dll & pause & exit /b 1 )
"%CSC%" /nologo /target:exe /platform:x64 /win32icon:imdb.ico /out:ImdbSetup.exe ^
  /resource:ImdbSearch.exe,payload.ImdbSearch.exe ^
  /resource:ImdbShell.dll,payload.ImdbShell.dll ^
  /resource:imdb.ico,payload.imdb.ico ^
  /resource:imdb-settings.json,payload.imdb-settings.json ^
  ImdbSetup.cs
if errorlevel 1 ( echo FEHLER: ImdbSetup.exe & pause & exit /b 1 )
echo.
echo Fertig: ImdbSearch.exe, ImdbShell.dll, ImdbSetup.exe
pause
