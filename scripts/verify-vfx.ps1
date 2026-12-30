param(
    [Parameter(Mandatory=$true)][string]$Godot,
    [Parameter(Mandatory=$true)][string]$OutDir
)
# Windows Forward+ render tests. Start after dotnet build and editor import.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$oldDir = $env:ARKA_REVIEW_DIR
$target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)
if (Test-Path -LiteralPath $target) { throw 'Pick a fresh directory so stale captures cannot pass.' }
Add-Type -AssemblyName System.Drawing
function Invoke-VfxCheck([string]$name, [string]$shots, [string[]]$options) {
    $dir = New-Item -ItemType Directory -Path (Join-Path $target $name) -Force
    $env:ARKA_REVIEW_DIR = $dir.FullName
    $log = & $Godot --path $root --resolution 1920x1080 --position 22,22 --fixed-fps 30 --disable-vsync -- --kelurahan "--vfx-shot=$shots" @options 2>&1
    $code = $LASTEXITCODE
    $log | Set-Content -LiteralPath (Join-Path $dir 'render.log')
    $trace = $log -join [Environment]::NewLine
    if ($code -ne 0 -or $trace -match 'ERROR:|Unhandled exception|SHADER ERROR|SCRIPT ERROR') { throw "Render failed in $dir" }
    foreach ($shot in $shots.Split(',')) {
        if ($trace -notmatch "VFX DONE $shot ") { throw "Missing $shot in $dir" }
        $frame = [Drawing.Bitmap]::new((Join-Path $dir "$shot.png"))
        try {
            if ($frame.Width -ne 1920 -or $frame.Height -ne 1080) { throw "Unexpected resolution in $dir" }
            $values = foreach ($x in 160,560,960,1360,1760) {
                foreach ($y in 180,540,900) { $frame.GetPixel($x,$y).GetBrightness() }
            }
            $stats = $values | Measure-Object -Maximum -Minimum
            if ($stats.Maximum - $stats.Minimum -lt .08) { throw "Blank frame $shot in $dir" }
        } finally { $frame.Dispose() }
    }
    if ($name -eq 'high') {
        foreach ($shot in 'kaca','cermin') {
            if ($trace -notmatch "VFX DONE $shot .*mirror=True") { throw "No planar reflection for $shot" }
        }
        if ($trace -notmatch 'VFX DONE pasar .*mirror=False') { throw 'Unexpected reflection camera in market overview' }
    }
    if ($name -in 'low','off' -and $trace -match 'mirror=True') { throw 'Planar pass outside its budget' }
    if ($name -in 'high','dry' -and $trace -notmatch 'VFX DONE jalan .*steps=[1-9]') { throw 'No ankle contacts' }
    Write-Output "PASS $name ($shots)"
}
try {
    $shots = 'kaca,air,cermin,pasar,uap,logam,gang,jalan'
    Invoke-VfxCheck 'off' $shots @('--wet','--quality=high','--vfx=off')
    Invoke-VfxCheck 'high' $shots @('--wet','--quality=high')
    Invoke-VfxCheck 'low' 'pasar,kaca,cermin' @('--wet','--quality=low')
    Invoke-VfxCheck 'dry' 'jalan,gang' @('--weather=clear','--quality=high')
    Invoke-VfxCheck 'story' 'episode' @('--episode1','--quality=high')
    foreach ($shot in 'air','uap','cermin','kaca') {
        # Compare equally framed captures within each subject, avoiding the HUD.
        $a = [Drawing.Bitmap]::new((Join-Path $target "off/$shot.png"))
        $b = [Drawing.Bitmap]::new((Join-Path $target "high/$shot.png"))
        try {
            $delta = 0.0
            $n = 0
            $box = switch ($shot) {
                'air'    { 610,480,1510,830 }
                'uap'    { 1000,100,1470,550 }
                'cermin' { 700,240,1210,770 }
                'kaca'   { 580,230,1090,850 }
            }
            for ($x=$box[0];$x -lt $box[2];$x+=5) {
                for ($y=$box[1];$y -lt $box[3];$y+=5) {
                    $delta += [Math]::Abs($b.GetPixel($x,$y).GetBrightness() - $a.GetPixel($x,$y).GetBrightness())
                    $n++
                }
            }
            if ($delta/$n -lt .002) { throw "No measurable image change for $shot" }
            Write-Output ("PASS {0} mean absolute brightness change {1:F4}" -f $shot,($delta/$n))
        } finally { $a.Dispose(); $b.Dispose() }
    }
} finally { $env:ARKA_REVIEW_DIR = $oldDir }
