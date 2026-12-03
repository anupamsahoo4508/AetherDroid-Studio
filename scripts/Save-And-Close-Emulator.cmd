@echo off
if "%ANDROID_HOME%"=="" set "ANDROID_HOME=D:\Android\Sdk"
echo Saving Quick Boot state and closing Android Emulator...
"%ANDROID_HOME%\platform-tools\adb.exe" emu avd snapshot save default_boot
"%ANDROID_HOME%\platform-tools\adb.exe" emu kill
