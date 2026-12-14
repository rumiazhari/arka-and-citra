param(
    [Parameter(Mandatory)][string]$Godot,
    [ValidateSet('Desktop','Mobile','Software')][string]$Profile='Desktop',
    [switch]$RequireRTX,
    [switch]$BaseSweep
)
$ErrorActionPreference='Stop'
$Godot=(Resolve-Path $Godot).Path
$old=$env:ARKA_REVIEW_DIR
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    if($RequireRTX -and $Profile -ne 'Desktop'){throw 'Select Desktop for RTX acceptance'}
    $root=Join-Path ([IO.Path]::GetTempPath()) ('jakarta-'+[guid]::NewGuid())
    New-Item -ItemType Directory $root|Out-Null
    Write-Host "Captures $root"
    git rev-parse HEAD | Set-Content "$root/revision.txt"
    & ./scripts/verify.ps1 -Godot $Godot
    $engine=@('--audio-driver','Dummy','--fixed-fps','60')
    $tier='high'
    if($Profile -eq 'Software'){
        $engine+=@('--rendering-method','gl_compatibility','--resolution','480x270')
        $tier='low'
    }else{
        $engine+=@('--resolution','1280x720','--disable-vsync')
        if($Profile -eq 'Mobile'){$engine+=@('--rendering-method','mobile','--rendering-driver','vulkan')}
    }
    function Save-JakartaViews([string]$Name,[string[]]$Views,[string[]]$Options){
        $env:ARKA_REVIEW_DIR=Join-Path $root $Name
        New-Item -ItemType Directory $env:ARKA_REVIEW_DIR|Out-Null
        $log=Join-Path $env:ARKA_REVIEW_DIR 'run.txt'
        & $Godot @engine -- --kampung --still --world-review --jakarta-review "--quality=$tier" @Options *> $log
        if($LASTEXITCODE -or (Select-String 'ERROR:' $log)){throw "Render failed in $log"}
        if(!(Select-String 'Using Device' $log)){throw "Missing adapter in $log"}
        if($RequireRTX -and !(Select-String 'Forward\+.*NVIDIA.*RTX 5060' $log)){throw "Wrong adapter in $log"}
        if($Profile -eq 'Mobile' -and !(Select-String 'Vulkan.*Mobile.*Using Device' $log)){throw "Expected Mobile Vulkan in $log"}
        foreach($view in $Views){
            foreach($mode in 'eye','iso'){
                $file="world-$view-$mode.jpg"
                if(!(Get-Item "$env:ARKA_REVIEW_DIR/$file").Length -or !(Select-String -SimpleMatch "WORLD_CAPTURE $file" $log)){
                    throw "Missing $file in $Name"
                }
            }
        }
        Select-String 'Using Device|P10 altitude|JAKARTA |^ART ' $log
    }
    Save-JakartaViews district @('passage','kost','gang','warung','home','roofs','wires') @('--decay-day=365')
    if(!$BaseSweep){
        foreach($day in 0,7,30,90,365){
            Save-JakartaViews "day-$day" @('vacant') @('--view=vacant',"--decay-day=$day")
        }
        Save-JakartaViews rain @('gang') @('--view=gang','--wet','--weather=overcast')
        Save-JakartaViews sunset @('gang') @('--view=gang','--sun=sunset')
        Save-JakartaViews blackout @('gang') @('--view=gang','--blackout')
        Save-JakartaViews harvest @('tank') @('--view=tank')
    }
} finally {
    $env:ARKA_REVIEW_DIR=$old
    Pop-Location
}
