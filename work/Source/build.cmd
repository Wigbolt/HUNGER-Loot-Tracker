@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize /resource:eyes.dat,eyes /resource:coins.png,coins /resource:catalog.dat,catalog /resource:digits.dat,digits /out:LootTracker-0.8.8.exe Loot.cs



















