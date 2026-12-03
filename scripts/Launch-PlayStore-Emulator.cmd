@echo off
if "%ANDROID_HOME%"=="" set "ANDROID_HOME=D:\Android\Sdk"
if "%ANDROID_SDK_ROOT%"=="" set "ANDROID_SDK_ROOT=%ANDROID_HOME%"
if "%TEMP%"=="" set "TEMP=D:\Android\temp"
if "%TMP%"=="" set "TMP=%TEMP%"
echo Starting Google Play Store Emulator (Hardware GPU)...
start "" "%ANDROID_HOME%\emulator\emulator.exe" -avd PlayStore_PC -gpu host -memory 1536 -no-boot-anim -no-metrics
