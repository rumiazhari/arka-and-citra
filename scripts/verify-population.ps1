param([Parameter(Mandatory=$true)][string]$Godot)
$ErrorActionPreference = 'Stop'
$output = & $Godot --headless --quit-after 300 -- --character-atlas --population-test 2>&1
$code = $LASTEXITCODE
$output | Write-Host
if ($code -ne 0 -or ($output -join "`n") -notmatch 'P03B_RESULT:PASS failures=0' -or ($output -join "`n") -match 'ERROR:') {
    throw 'Character Atlas population tests failed'
}
# Generated neighbours: demography, aurat, and cloth against body in every pose.
$people = & $Godot --headless -- --character-atlas --cek-warga --orang=40 2>&1
$code = $LASTEXITCODE
$people | Write-Host
if ($code -ne 0 -or ($people -join "`n") -notmatch 'WARGA PASS' -or ($people -join "`n") -match 'ERROR:') {
    throw 'Generated residents failed'
}
