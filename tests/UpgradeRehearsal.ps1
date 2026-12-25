# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Supply only the trusted local rehearsal package. The real runtime probe executes.
param([Parameter(Mandatory)][string]$Package,[Parameter(Mandatory)][string]$Sha256,
      [int[]]$Clients=@(61,66,70,76,84,100,101,139,140,163,177),
      [ValidatePattern('^1\.0\.0(-rc\.[1-9][0-9]*)?$')][string]$Target='1.0.0')
$ErrorActionPreference='Stop'
$zip=(Resolve-Path -LiteralPath $Package).Path
if((Get-FileHash $zip).Hash -ne $Sha256){throw 'Rehearsal package hash mismatch'}
Push-Location "$PSScriptRoot/.."
try{
    foreach($n in $Clients){
        & ./tests/Require-IdleGame.ps1
        $ref=if($n -eq 177){'b344f411868f7937a5fde0ea033977d0d1b87200'}else{"v1.0.0-rc.$n"}
        $commit=git rev-parse --verify "$ref^{commit}"
        if($LASTEXITCODE){throw "Missing $ref"}
        $stage=New-Item -ItemType Directory (Join-Path $env:TEMP ('hb-upgrade-'+[guid]::NewGuid().ToString('N')))
        try{
            function Read-ClientSource($name){
                $lines=git show "$($commit):work/Source/$name.cs"
                if($LASTEXITCODE){throw "Missing $name in $commit"}
                $lines -join [Environment]::NewLine
            }
            $updates=Read-ClientSource Updates
            $installer=Read-ClientSource Installer
            $version="1.0.0-rc.$n"
            if(!(Read-ClientSource Loot).Contains('AssemblyInformationalVersion("'+$version+'")')){throw "Wrong source for $version"}
            $modern=if($installer.Contains('string digest,Uri uri')){'MODERN'}else{'LEGACY'}
            $cut=$updates.IndexOf('    static string FetchUpdate(')
            if($cut -lt 0){throw 'Selector boundary changed'}
            Set-Content "$stage/Updates.cs" ($updates.Substring(0,$cut)+'}')
            if($installer.Contains('LauncherSwap.')){Set-Content "$stage/LauncherSwap.cs" (Read-ClientSource LauncherSwap)}
            # Preserve the installer checks. Substitute transport and the UI launch callback only.
            foreach($pair in @(@('DownloadPackage(uri,zip,progress);','LocalDownload(uri,zip,progress);'),
                              @('ReplaceAndStart(exe,staged,StartUpdated);','ReplaceAndStart(exe,staged,LocalStart);'))){
                if([regex]::Matches($installer,[regex]::Escape($pair[0])).Count -ne 1){throw 'Installer seam changed'}
                $installer=$installer.Replace($pair[0],$pair[1])
            }
            Set-Content "$stage/Installer.cs" $installer
            Copy-Item tests/upgrade/Fixture.cs $stage.FullName
            Set-Content "$stage/Client.csproj" @"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
<TargetFramework>net10.0-windows</TargetFramework><UseWindowsForms>true</UseWindowsForms>
<OutputType>Exe</OutputType><DisableWinExeOutputInference>true</DisableWinExeOutputInference>
<InformationalVersion>$version</InformationalVersion><DefineConstants>$modern</DefineConstants>
</PropertyGroup></Project>
"@
            dotnet build "$stage/Client.csproj" -c Release -o "$stage/out" -v:q
            if($LASTEXITCODE){throw "Client build failed $ref"}
            $profile=New-Item -ItemType Directory "$stage/isolated-profile"
            Write-Output "Client $commit runtime probe=$($installer.Contains('CheckRuntime(staged)'))"
            $process=New-Object Diagnostics.ProcessStartInfo
            $process.FileName="$stage/out/Client.exe"
            $process.WorkingDirectory=$profile.FullName
            $process.UseShellExecute=$false
            $process.RedirectStandardOutput=$true
            $process.RedirectStandardError=$true
            foreach($key in 'USERPROFILE','LOCALAPPDATA','APPDATA','TEMP','TMP'){$process.Environment[$key]=$profile.FullName}
            $process.ArgumentList.Add($zip)
            $process.ArgumentList.Add($version)
            $process.ArgumentList.Add($Target)
            $child=[Diagnostics.Process]::Start($process)
            try{
                $output=$child.StandardOutput.ReadToEndAsync()
                $errors=$child.StandardError.ReadToEndAsync()
                if(!$child.WaitForExit(120000)){$child.Kill($true);throw "Client timed out $ref"}
                $output.GetAwaiter().GetResult().Trim()
                if($child.ExitCode){throw "Client failed $ref $($errors.GetAwaiter().GetResult())"}
            }finally{$child.Dispose()}
        }finally{
            if($stage.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $stage.Name -match '^hb-upgrade-[a-f0-9]{32}$' -and !$stage.LinkType){
                Remove-Item -LiteralPath $stage.FullName -Recurse -Force
            }
        }
    }
}finally{Pop-Location}
