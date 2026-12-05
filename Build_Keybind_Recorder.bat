@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Could not find the .NET Framework C# compiler on this PC.
  pause
  exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /out:"%~dp0Desktop_Keybind_Recorder.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "%~dp0Desktop_Keybind_Recorder.cs"
if errorlevel 1 (
  echo.
  echo Build failed. Keep Desktop_Keybind_Recorder.cs in the same folder as this file.
  pause
  exit /b 1
)
echo.
echo Done: Desktop_Keybind_Recorder.exe is next to this file.
pause
