@echo off
setlocal
set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" set "compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%compiler%" (
    echo The .NET Framework 4.x C# compiler is required to build this application. 1>&2
    exit /b 1
)
if not exist "%~dp0build\" (
    mkdir "%~dp0build" || exit /b 1
)
"%compiler%" /nologo /codepage:65001 /target:winexe /optimize+ /out:"%~dp0build\alt tab mouse guard.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "%~dp0src\alt tab mouse guard.cs"
exit /b %errorlevel%
