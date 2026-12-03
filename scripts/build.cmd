@echo off
setlocal
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "WPF=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
set "SRC=%~dp0..\src\DroidDesk.cs"
if not exist "%SRC%" set "SRC=%~dp0DroidDesk.cs"
set "OUT=%~dp0DroidDesk.exe"
if exist "%~dp0..\src\DroidDesk.cs" set "OUT=%~dp0..\DroidDesk.exe"

"%CSC%" /nologo /target:winexe /out:"%OUT%" ^
  /r:"%WPF%\PresentationCore.dll" ^
  /r:"%WPF%\PresentationFramework.dll" ^
  /r:"%WPF%\WindowsBase.dll" ^
  /r:"System.Xaml.dll" ^
  /r:"System.Drawing.dll" ^
  /r:"System.Xml.dll" ^
  "%SRC%"

if errorlevel 1 (
  echo Build FAILED.
  exit /b 1
)
echo Built "%OUT%" successfully.
