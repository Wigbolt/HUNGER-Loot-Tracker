@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:Tracker.ico /optimize /resource:finds.dat,finds /resource:coins.png,coins /resource:chateau.png,chateau /resource:eyes.dat,eyes /resource:catalog.dat,catalog /resource:digits.dat,digits /out:LootTracker-1.0.0-rc.23.exe Loot.cs
