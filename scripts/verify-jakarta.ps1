param([Parameter(Mandatory)][string]$Godot)
$ErrorActionPreference='Stop'
$Godot=(Resolve-Path $Godot).Path
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & ./scripts/verify.ps1 -Godot $Godot
    foreach($day in 0,7,30,90,365){
        $options=@("--decay-day=$day")
        if($day -eq 7){$options+='--blackout'}
        if($day -eq 90){$options+=@('--wet','--weather=overcast')}
        if($day -eq 365){$options+=@('--mobile-budget','--quality=ultra')}
        $result=& $Godot --headless --fixed-fps 60 --quit-after 2400 -- --p03-test @options 2>&1
        $code=$LASTEXITCODE
        $result|Write-Host
        $text=$result -join "`n"
        if($code -or $text -match 'ERROR:' -or $text -notmatch "JAKARTA day=$day " -or
           $text -notmatch 'P03_SMOKE_RESULT:PASS failures=0'){throw "Failed at day $day"}
        if($day -eq 365 -and $text -notmatch 'P05 tier=Medium'){throw 'Mobile budget did not cap Ultra'}
    }
} finally { Pop-Location }
