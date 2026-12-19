@echo off
setlocal
cd /d "%~dp0" || exit /b 1
if not exist "LootTracker-1.0.0-rc.178.exe" (
  echo Extract the full 1.0.0-rc.178 test zip first.
  pause
  exit /b 1
)
if not defined LOOT_TRACE_MS set "LOOT_TRACE_MS=8"
set "LOOT_GPU_QUERY="
set "LOOT_GPU_TIMESTAMPS="
set "LOOT_TEST_NO_ECO="
:menu
echo.
echo Close Buddy before each run. Keep Always mode and FreeSync unchanged.
echo Walk the same 60-second route with inventory and stash closed.
echo E   Game only, leave Buddy closed
echo F   DXGI with HUD hidden
echo G   Static DirectComposition HUD only, no capture, exits automatically
echo A   DXGI + DirectComposition
echo B   DXGI + legacy HUD
echo C   GDI  + DirectComposition
echo D   GDI  + legacy HUD
echo L   Open log folder
echo Q   Quit
choice /c EFGABCDLQ /n /m "Choose E, F, G, A, B, C, D, L or Q  "
if errorlevel 9 exit /b 0
if errorlevel 8 (
  explorer "%LOCALAPPDATA%\HungerLootTracker\Logs"
  goto menu
)
if errorlevel 7 (set "LOOT_BENCH=D") else if errorlevel 6 (set "LOOT_BENCH=C") else if errorlevel 5 (set "LOOT_BENCH=B") else if errorlevel 4 (set "LOOT_BENCH=A") else if errorlevel 3 (set "LOOT_BENCH=G") else if errorlevel 2 (set "LOOT_BENCH=F") else (
  echo Leave Buddy closed. Record this baseline in PresentMon or CapFrameX.
  goto menu
)
set "LOOT_DXGI=1"
set "LOOT_COMPOSITION=1"
if "%LOOT_BENCH%"=="C" set "LOOT_DXGI=0"
if "%LOOT_BENCH%"=="D" set "LOOT_DXGI=0"
if "%LOOT_BENCH%"=="G" set "LOOT_DXGI=0"
if "%LOOT_BENCH%"=="B" set "LOOT_COMPOSITION=0"
if "%LOOT_BENCH%"=="D" set "LOOT_COMPOSITION=0"
echo Test %LOOT_BENCH% writes Overlay-test-%LOOT_BENCH%.txt. Nothing is uploaded.
if "%LOOT_BENCH%"=="G" echo Focus HUNGER within 120 seconds. HUD closes after 90 seconds.
"LootTracker-1.0.0-rc.178.exe"
if errorlevel 1 echo Test did not complete. Check Buddy is closed and HUNGER is running.
goto menu
