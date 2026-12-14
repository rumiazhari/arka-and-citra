param([Parameter(Mandatory)][string]$Godot,[switch]$AllWeather,[switch]$RequireRTX,[switch]$Interiors,[switch]$Exteriors,[switch]$Art)
$ErrorActionPreference='Stop'
$Godot=(Resolve-Path $Godot).Path
$old=$env:ARKA_REVIEW_DIR
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $root=Join-Path ([IO.Path]::GetTempPath()) ("kampung-"+[guid]::NewGuid())
    New-Item -ItemType Directory $root|Out-Null
    Write-Host "Captures $root"
    git rev-parse HEAD | Set-Content "$root/revision.txt"
    & ./scripts/verify.ps1 -Godot $Godot
    $modeArg='--world-review'
    $views=@('lane','home','wash','bed','warung','bend','utility','roof')
    if($Interiors){
        $modeArg='--interior-review'
        $views=@('wash','tamu','kerja','dapur','keluarga','bed','bunks','kos','landing','cuci')
    }
    if($Interiors -and $Exteriors){throw 'Select one review mode per invocation'}
    $extra=@()
    if($Exteriors){
        $extra=@('--exteriors')
        $views=@('jamb','awning','court','parapet','eaves','strip')
    }
    if($Art){
        if($Interiors -or $Exteriors -or $AllWeather){throw "Art supplies its own views and light sequence"}
        $extra=@("--art-review")
        $views=@("gang","fascia","toko","dapur","tamu","bunks","wash","aerial","sunrise","sunset","night","night-shop")
    }
    $cases=@('day-humid')
    if($AllWeather){$cases+=@('sunrise-clear','day-overcast','sunset-humid','twilight-clear')}
    foreach($case in $cases){
        $env:ARKA_REVIEW_DIR=Join-Path $root $case
        New-Item -ItemType Directory $env:ARKA_REVIEW_DIR|Out-Null
        $sun,$weather=$case.Split('-')
        $log=Join-Path $env:ARKA_REVIEW_DIR 'run.txt'
        & $Godot --audio-driver Dummy --resolution 1280x720 --fixed-fps 60 --disable-vsync -- --kampung $modeArg --still "--sun=$sun" "--weather=$weather" --quality=high @extra *> $log
        if($LASTEXITCODE -or (Select-String 'ERROR:' $log)){throw "Render failed in $log"}
        if($RequireRTX -and !(Select-String 'Forward\+.*NVIDIA.*RTX 5060' $log)){throw "Wrong adapter in $log"}
        foreach($view in $views){
            foreach($mode in 'eye','iso'){
                if(!(Get-Item "$env:ARKA_REVIEW_DIR/world-$view-$mode.jpg").Length){throw "Missing $view $mode"}
            }
        }
        Select-String 'Using Device|P10 altitude' $log
    }
} finally {
    $env:ARKA_REVIEW_DIR=$old
    Pop-Location
}
