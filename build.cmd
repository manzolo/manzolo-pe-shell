@echo off
rem Builds ManzoloShell.exe with the C# compiler that ships in every Windows (.NET Framework 4): no SDK needed.
setlocal
set CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (echo csc.exe not found: %CSC% & exit /b 1)
if not exist "%~dp0out" mkdir "%~dp0out"
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /warn:4 /out:"%~dp0out\ManzoloShell.exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "%~dp0src\*.cs" || exit /b 2
if exist "%~dp0icons\png" xcopy /y /q /i "%~dp0icons\png\*.png" "%~dp0out\icons\" >nul
echo built %~dp0out\ManzoloShell.exe
