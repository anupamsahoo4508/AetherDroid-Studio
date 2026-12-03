@echo off
if "%ANDROID_HOME%"=="" set "ANDROID_HOME=D:\Android\Sdk"
if "%~1"=="" (
    echo Drag and drop an .apk file onto this script to install it into your running Android Emulator.
    pause
    exit /b 1
)
echo Installing "%~nx1" into Android Emulator...
"%ANDROID_HOME%\platform-tools\adb.exe" install -r "%~1"
pause
