param([Parameter(Mandatory=$true)][string]$Godot)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $version = & $Godot --version
    if ($LASTEXITCODE -ne 0 -or "$version" -notmatch '4\.8\.stable\.mono') { throw "Expected Godot 4.8 stable .NET; found $version" }
    dotnet build ArkaAndCitra.csproj --configuration Debug
    if ($LASTEXITCODE -ne 0) { throw 'C# compilation failed' }
    & $Godot --headless --path $root --editor --import
    if ($LASTEXITCODE -ne 0) { throw 'Asset import failed' }
    $output = & $Godot --headless --path $root --quit-after 120 -- --p00-smoke-test 2>&1
    $code = $LASTEXITCODE
    $output | Write-Host
    if ($code -ne 0 -or ($output -join "`n") -notmatch 'P00_SMOKE_RESULT:PASS failures=0') { throw 'Engine smoke test failed' }
    $p01 = & $Godot --headless --path $root --quit-after 300 -- --p01-smoke-test 2>&1
    $code = $LASTEXITCODE
    $p01 | Write-Host
    if ($code -ne 0 -or ($p01 -join "`n") -notmatch 'P01_SMOKE_RESULT:PASS failures=0') { throw 'P01 engine smoke test failed' }
    if (($p01 -join "`n") -notmatch 'P02_SMOKE_RESULT:PASS failures=0') { throw 'P02 engine smoke test failed' }
    if (($p01 -join "`n") -notmatch 'P02B_SMOKE_RESULT:PASS failures=0') { throw 'P02-B presentation smoke test failed' }
    if (($p01 -join "`n") -notmatch 'ARTINT_SMOKE_RESULT:PASS failures=0') { throw 'Art integration terrain regression failed' }
    $p03 = & $Godot --headless --path $root --fixed-fps 60 --quit-after 2400 -- --p03-test 2>&1
    $code = $LASTEXITCODE
    $p03 | Write-Host
    if ($code -ne 0 -or ($p03 -join "`n") -notmatch 'P03_SMOKE_RESULT:PASS failures=0') { throw 'Kampung traversal failed' }
    & ./scripts/verify-population.ps1 -Godot $Godot
    $mobile = & $Godot --headless --path $root --rendering-method mobile --quit-after 240 -- --mobile-test 2>&1
    $code = $LASTEXITCODE
    $mobile | Write-Host
    if ($code -ne 0 -or ($mobile -join "`n") -notmatch 'MOBILE_SMOKE_RESULT:PASS failures=0') { throw 'Mobile controls or quality profile failed' }
} finally { Pop-Location }
