@echo off
rem Builds TinyCleaner.exe and puts it next to START-HERE.txt, or wherever you say: build.cmd other\place.exe
rem Needs nothing extra: the compiler comes with Windows.
rem For a version that only touches things planted in C:\TinyCleanerTest: build.cmd some\test.exe /define:TEST
setlocal
set "app=TinyCleaner"
set "out=%~f1"
if "%~1"=="" set "out=%~dp0..\%app%.exe"
cd /d "%~dp0"

"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /platform:x64 /r:System.IO.Compression.dll /win32icon:%app%.ico /win32manifest:%app%.manifest "/out:%out%" %app%.cs %2
if errorlevel 1 goto failed
echo Done: %out%
if "%~1"=="" pause
exit /b 0

:failed
echo If it says the file is in use, close %app% and run this again.
if "%~1"=="" pause
exit /b 1
