param([Parameter(Mandatory=$true)][string]$Godot)
$ErrorActionPreference = 'Stop'
$output = & $Godot --headless res://scenes/CharacterAtlas.tscn --quit-after 300 -- --population-test 2>&1
$code = $LASTEXITCODE
$output | Write-Host
if ($code -ne 0 -or ($output -join "`n") -notmatch 'P03B_RESULT:PASS failures=0' -or ($output -join "`n") -match 'ERROR:') {
    throw 'Character Atlas population tests failed'
}
