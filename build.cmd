@echo off
setlocal
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize+ /platform:x64 /target:winexe /r:System.Web.Extensions.dll /win32icon:source\pulse.ico /out:IsaacPulse.exe source\*.cs
if errorlevel 1 exit /b 1
start "" /wait IsaacPulse.exe --selftest
if errorlevel 1 exit /b 1
echo Isaac Pulse OK
