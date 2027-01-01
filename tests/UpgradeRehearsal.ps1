# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Supply only the trusted local rehearsal package. The real runtime probe executes.
param([Parameter(Mandatory)][string]$Package,[Parameter(Mandatory)][string]$Sha256,
      [int[]]$Clients=@(61,66,70,76,84,100,101,139,140,163,177),
      [ValidatePattern('^1\.0\.0(-rc\.[1-9][0-9]*)?$')][string]$Target='1.0.0')
$ErrorActionPreference='Stop'
# Local source snapshots, including the RC177 checkpoint in this history.
# Pin the client code that will run, even in a checkout with no release tags.
$sources=@{
    61 ='a2d8ed9829ee9265aaa92045cdf6300a3cade22e'
    66 ='d0a416d824b55b58dc20a6ea7fc58e7168d454c3'
    70 ='2cc8ff10a4293d246ba02dcb61fa95e0aacec33d'
    76 ='2d6705865aacb6616bdf229b031b1952e5324852'
    84 ='666f33e41477522a0e2cef97ad7e8bb62920c2df'
    100='de8a1df7ef6594dd03dc3f2c504c09db46696bf3'
    101='a89c285cd8103b09540bccb414fdcf734a5c308e'
    139='a1e360b76e467f0b5202f6bc59a8111b317a40cc'
    140='4431aabd426460d643b6a834e2cf7e7d19c97300'
    163='619fd88e0ea5255b217a217fd9b29811655121b4'
    177='1efa9fdc5cbc9077d0503a8bb918ea626e7a7966'
    191='590646f9c9761ad306d51eea37c7b94b33fea560'
    192='86e9124717cb845d1e07ba33d415d35d5219746f'
    193='5d939befeefdd8c81f90b00fc2952e339f5ad53d'
    196='a16a99c72df221e163b49807c5851d3dd7008ece'
    195='ceaf40c8806e1025abcbf214c6be88539debbe86'
}
# Keep the documented RC181 rehearsal and explicit -Clients selections intact.
if(!$PSBoundParameters.ContainsKey('Clients')){
    foreach($client in 191,192,193,195,196){
        if($Target -eq '1.0.0' -or [int]$Target.Split('.')[-1] -gt $client){$Clients+=$client}
    }
}
if(!$Clients){throw 'No upgrade clients selected'}
$zip=(Resolve-Path -LiteralPath $Package).Path
if((Get-FileHash $zip).Hash -ne $Sha256){throw 'Rehearsal package hash mismatch'}
Push-Location "$PSScriptRoot/.."
try{
    foreach($n in $Clients){
        & ./tests/Require-IdleGame.ps1
        $ref=$sources[$n]
        if(!$ref){throw "No pinned client for RC$n"}
        $commit=git --no-replace-objects rev-parse --verify "$ref^{commit}"
        if($LASTEXITCODE -or $commit -cne $ref){throw "Missing RC$n source $ref"}
        $stage=New-Item -ItemType Directory (Join-Path $env:TEMP ('hb-upgrade-'+[guid]::NewGuid().ToString('N')))
        try{
            function Read-ClientSource($name){
                $lines=git --no-replace-objects show "$($commit):work/Source/$name.cs"
                if($LASTEXITCODE){throw "Missing $name in $commit"}
                $lines -join [Environment]::NewLine
            }
            $updates=Read-ClientSource Updates
            $installer=Read-ClientSource Installer
            $version="1.0.0-rc.$n"
            if(!(Read-ClientSource Loot).Contains('AssemblyInformationalVersion("'+$version+'")')){throw "Wrong source for $version"}
            $modern=if($installer.Contains('string digest,Uri uri')){'MODERN'}else{'LEGACY'}
            # RC191 enables the atomic settings writer and its lock test in Fixture.cs.
            if($n -in 191,192,193,195,196){
                Set-Content "$stage/UserData.cs" (Read-ClientSource UserData)
                $modern+=';RC191'
            }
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
<!-- A scratch directory inside a checkout must not append its commit to the pinned client version. -->
<IncludeSourceRevisionInInformationalVersion>false</IncludeSourceRevisionInInformationalVersion>
<InformationalVersion>$version</InformationalVersion><DefineConstants>$modern</DefineConstants>
</PropertyGroup></Project>
"@
            dotnet build "$stage/Client.csproj" -c Release -o "$stage/out" -v:q "-p:RestoreSources=$stage" -p:NuGetAudit=false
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
            $process.ArgumentList.Add($Sha256)
            & ./tests/Require-IdleGame.ps1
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
