param([Parameter(Mandatory)][string]$Godot)
$ErrorActionPreference='Stop'
$Godot=(Resolve-Path $Godot).Path
$oldData=$env:ARKA_REVIEW_DIR
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    if (!$IsWindows) {throw 'Use PowerShell 7 on Windows with the Godot .NET console executable'}
    $sha=git rev-parse HEAD
    if ($LASTEXITCODE -or (git status --porcelain --untracked-files=no)) {throw 'Use a clean revision'}
    & ./scripts/verify.ps1 -Godot $Godot
    $root=Join-Path $env:TEMP ("p05h-"+$sha.Substring(0,8)+"-"+[guid]::NewGuid())
    New-Item -ItemType Directory $root | Out-Null
    Write-Host "Evidence directory $root"
    $sha | Set-Content "$root/revision.txt"
    foreach($mode in 'p05-inspect','p03-qa','p05-lab','p05-visit'){
        $env:ARKA_REVIEW_DIR=Join-Path $root $mode
        New-Item -ItemType Directory $env:ARKA_REVIEW_DIR | Out-Null
        $log=Join-Path $env:ARKA_REVIEW_DIR 'run.txt'
        $extra=@()
        if($mode -eq 'p05-visit'){$extra=@('--fixed-fps','60')}
        & $Godot @extra --rendering-driver d3d12 --audio-driver Dummy --resolution 1280x720 --disable-vsync -- "--$mode" --quality=high *> $log
        if($LASTEXITCODE -or (Select-String 'ERROR:' $log)){throw "Render failed in $log"}
        if(!(Select-String '^D3D12.*Forward\+.*NVIDIA.*RTX 5060' $log)){throw "Unexpected adapter in $log"}
        $data=$env:ARKA_REVIEW_DIR
        $pattern='p05-*.jpg'
        switch($mode){
            'p05-inspect' {
                $line=Select-String '^P05 expected (\d+)' $log
                $count=[int]$line.Matches[0].Groups[1].Value
                if($count -le 77){throw 'Missing perimeter sweep'}
            }
            'p03-qa' {$count=11; $pattern='p03-*.png'}
            'p05-lab' {$count=8}
            'p05-visit' {& ./scripts/check-p05-visit.ps1 -Log $log; $count=180; $pattern='visit-*.jpg'}
        }
        $images=@(Get-ChildItem $data -Filter $pattern | Where-Object Length -gt 0)
        if($images.Count -ne $count){throw "Incomplete $mode capture"}
        $images | Get-FileHash | Export-Csv "$env:ARKA_REVIEW_DIR/hashes.csv" -NoTypeInformation
    }
    Write-Host "Acquisition complete. Visual review pending in $root"
} finally {
    $env:ARKA_REVIEW_DIR=$oldData
    Pop-Location
}
