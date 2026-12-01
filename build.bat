@echo off
chcp 65001 >nul
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo [X] .NET Framework 4 compiler not found.
  pause
  exit /b 1
)
echo Building Omer Cleaner...
"%CSC%" /nologo /target:winexe /optimize+ /utf8output /codepage:65001 /platform:anycpu ^
  /out:OmerCleaner.exe /win32icon:app.ico /win32manifest:app.manifest ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /recurse:src\*.cs > build.log 2>&1
if errorlevel 1 (
  type build.log
  echo.
  echo [X] Build failed. See build.log
  pause
  exit /b 1
)
echo [OK] Built OmerCleaner.exe
