# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
$ErrorActionPreference='Stop'
. "$PSScriptRoot/../scripts/Candidate.ps1"
$root=(Resolve-Path "$PSScriptRoot/..").Path
$original=Read-Candidate $root
$stage=(New-Item -ItemType Directory (Join-Path $env:TEMP ('buddy-versions-'+[guid]::NewGuid().ToString('N')))).FullName
try{
    New-Item "$stage/work/Source","$stage/scripts" -ItemType Directory | Out-Null
    $paths='work/Source/Loot.cs','work/Source/build.cmd','scripts/Overlay-test.cmd','work/Source/README.md','work/Source/RELEASE_NOTES.md'
    function Reject-Change($path,$old,$bad){
        $file="$stage/$path"
        $text=Get-Content $file -Raw
        if(!$text.Contains($old)){throw "Fixture missing $old"}
        Set-Content $file -NoNewline $text.Replace($old,$bad)
        try{$null=Read-Candidate $stage}
        catch{Write-Output "PASS rejected $path / $bad";return}
        finally{Set-Content $file -NoNewline $text}
        throw "Accepted invalid $bad"
    }
    foreach($version in '1.0.0-rc.177','1.0.0','1.0.1'){
        $core=$version.Split('-')[0]
        $fileVersion=if($version.Contains('-')){'1.0.0.177'}else{"$core.0"}
        foreach($path in $paths){
            $text=Get-Content "$root/$path" -Raw
            $parts=$text -split '## Previous releases',2
            if($path.EndsWith('Loot.cs')){
                $parts[0]=$parts[0].Replace('AssemblyInformationalVersion("'+$original.Version+'"','AssemblyInformationalVersion("'+$version+'"')
                $parts[0]=$parts[0].Replace('AssemblyFileVersion("'+$original.FileVersion+'"','AssemblyFileVersion("'+$fileVersion+'"').Replace('AssemblyVersion("'+$original.Version.Split('-')[0]+'.0"','AssemblyVersion("'+$core+'.0"')
            }else{$parts[0]=$parts[0].Replace($original.Version,$version)}
            Set-Content "$stage/$path" -NoNewline ($parts -join '## Previous releases')
        }
        $candidate=Read-Candidate $stage
        if($candidate.Limit -ne 128MB){throw 'Package limit must match the RC139+ updater'}
        if($candidate.Version -cne $version -or $candidate.FileVersion -cne $fileVersion){throw 'Version mismatch'}
        Write-Output "PASS $version with historical release notes"
        Reject-Change $paths[0] 'AssemblyFileVersion("' 'AssemblyFileVersion("9.'
        Reject-Change $paths[0] 'AssemblyVersion("' 'AssemblyVersion("9.'
        Reject-Change $paths[0] 'AssemblyInformationalVersion("' 'AssemblyInformationalVersion("bad'
        foreach($path in $paths[1..4]){Reject-Change $path "$version.exe" '0.9.9.exe'}
        Reject-Change $paths[3] "$version-win-x64.zip" '1.0.0-rc.99-win-x64.zip'
        Reject-Change $paths[4] "# HUNGER Buddy $version" '# HUNGER Buddy 0.9.9'
    }
}finally{
    if([IO.Path]::GetFileName($stage).StartsWith('buddy-versions-') -and !(Get-Item $stage).LinkType){
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
