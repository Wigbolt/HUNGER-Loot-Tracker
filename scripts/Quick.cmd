@echo off
setlocal
cd /d "%~dp0.." || exit /b 1
rem Explorer does not inherit the Codex terminal's PowerShell and Git paths.
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -Command ^
  "$ErrorActionPreference='Stop';" ^
  "$env:Path+=';'+$env:ProgramFiles+'\PowerShell\7;'+$env:ProgramFiles+'\Git\cmd';" ^
  "if (!(Get-Command pwsh.exe -ErrorAction Ignore) -or !(Get-Command git.exe -ErrorAction Ignore)) {" ^
  "  Get-AppxPackage 'OpenAI.CodexPrimaryRuntime*' | Sort-Object Version -Descending | ForEach-Object {" ^
  "    $native=$_.InstallLocation+'\dependencies\native';" ^
  "    $env:Path+=';'+$native+'\powershell;'+$native+'\git\cmd'" ^
  "  }" ^
  "};" ^
  "foreach ($tool in 'pwsh.exe','git.exe') {" ^
  "  if (!(Get-Command $tool -ErrorAction Ignore)) { throw ('Missing '+$tool+'. RC183 requires PowerShell 7.2+ and Git.') }" ^
  "};" ^
  "& pwsh.exe -NoProfile -File scripts\Regression.ps1 -Mode Quick; exit $LASTEXITCODE"
set "result=%errorlevel%"
if not "%result%"=="0" echo RC183 failed. See the error above.
pause
exit /b %result%
