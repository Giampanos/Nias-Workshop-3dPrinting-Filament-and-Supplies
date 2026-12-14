@echo off
setlocal
set "VSROOT=C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools"
call "%VSROOT%\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
if not exist "build" mkdir "build"
rc /nologo /fo build\resource.res resource.rc
if errorlevel 1 exit /b 1
cl /nologo /std:c++20 /O2 /MT /EHsc main.cpp build\resource.res /link /SUBSYSTEM:WINDOWS user32.lib gdi32.lib comctl32.lib /OUT:build\NiasWorkshopNativeTrial.exe
exit /b %errorlevel%
