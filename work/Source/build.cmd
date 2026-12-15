@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo The 64-bit .NET Framework 4 compiler is required.
    exit /b 1
)
"%CSC%" /nologo /noconfig /codepage:65001 /target:winexe /platform:x64 /optimize+ ^
 /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll ^
 /reference:System.Runtime.Serialization.dll /reference:System.Xml.dll /reference:System.IO.Compression.dll ^
 /win32icon:Tracker.ico /resource:finds.dat,finds /resource:coins.png,coins /resource:chateau.png,chateau ^
 /resource:eyes.dat,eyes /resource:catalog.dat,catalog /resource:digits.dat,digits ^
 /out:LootTracker-1.0.0-rc.59.exe Loot.cs Updates.cs Diagnostics.cs Installer.cs CoinPickup.cs EndScreen.cs AutoReport.cs Timeline.cs RaidTime.cs RaidCycle.cs StartScreen.cs ReportDetails.cs
exit /b %errorlevel%
