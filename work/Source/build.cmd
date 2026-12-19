@echo off
setlocal
cd /d "%~dp0" || exit /b 1
dotnet publish Tracker.csproj -c Release -o bin\launcher || exit /b 1
copy /y "bin\launcher\LootTracker.exe" "LootTracker-1.0.0-rc.170.exe" >nul
exit /b %errorlevel%
