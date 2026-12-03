@echo off
setlocal
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "WPF=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
set "APP=AetherDroid"
set "SRC=%~dp0..\src\%APP%.cs"
if not exist "%SRC%" set "SRC=%~dp0%APP%.cs"
set "OUT=%~dp0%APP%.exe"
if exist "%~dp0..\src\%APP%.cs" set "OUT=%~dp0..\%APP%.exe"

"%CSC%" /nologo /target:winexe /out:"%OUT%" ^
  /r:"%WPF%\PresentationCore.dll" ^
  /r:"%WPF%\PresentationFramework.dll" ^
  /r:"%WPF%\WindowsBase.dll" ^
  /r:"System.Xaml.dll" ^
  /r:"System.Drawing.dll" ^
  /r:"System.Xml.dll" ^
  /r:"System.IO.Compression.dll" ^
  /r:"System.IO.Compression.FileSystem.dll" ^
  "%SRC%"

if errorlevel 1 (
  echo Build FAILED.
  exit /b 1
)
echo Built "%OUT%" successfully.
