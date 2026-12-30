param([Parameter(Mandatory=$true)][string]$Godot, [switch]$KelurahanOnly)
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
    # Load the district separately from the historical P03 scene. This
    # also resolves each new imported material pair in a clean checkout.
    $town = & $Godot --headless --path $root --quit-after 3 -- --kelurahan --first-person --cek-kelurahan --wet --quality=low 2>&1
    $code = $LASTEXITCODE
    $town | Write-Host
    if ($code -ne 0 -or ($town -join "`n") -notmatch 'KELURAHAN lokasi=12 gang_pasar=terbuka' -or
        ($town -join "`n") -notmatch 'INTERIOR sampel=30 tangga=26 pintu=\d+ kembali=ok' -or
        ($town -join "`n") -match 'SHADER ERROR:|ERROR:|Unhandled exception') {
        throw 'Kelurahan materials or traversal failed'
    }
    # Loose goods need a running solver, so this pass quits by itself.
    $goods = & $Godot --headless --path $root --fixed-fps 60 -- --kelurahan --still --cek-barang 2>&1
    $code = $LASTEXITCODE
    $goods | Write-Host
    if ($code -ne 0 -or ($goods -join "`n") -notmatch 'BARANG PASS') { throw 'Loose goods, physics or resident activity failed' }
    # Street fronts: signs, washing, posters, lamps and loose sheets, all moving.
    $front = & $Godot --headless --path $root --fixed-fps 60 -- --kelurahan --still --cek-luar 2>&1
    $code = $LASTEXITCODE
    $front | Where-Object { "$_" -match 'ERROR|LUAR' } | Write-Host
    if ($code -ne 0 -or ($front -join "`n") -notmatch 'LUAR PASS') { throw 'Street-front physics or interaction failed' }
    # The ring wall: closed all the way round, higher and further than any roof.
    $ring = & $Godot --headless --path $root -- --kelurahan --still --cek-tembok 2>&1
    $code = $LASTEXITCODE
    $ring | Where-Object { "$_" -match 'ERROR|TEMBOK' } | Write-Host
    if ($code -ne 0 -or ($ring -join "`n") -notmatch 'TEMBOK PASS') { throw 'Ring wall is not closed' }
    # A long walk: what the streamed city leaves behind must really be released.
    $walk = & $Godot --headless --path $root --fixed-fps 60 -- --kelurahan --still --first-person --quality=low --cek-tahan=3 2>&1
    $code = $LASTEXITCODE
    $walk | Where-Object { "$_" -match 'ERROR|TAHAN' } | Write-Host
    if ($code -ne 0 -or ($walk -join "`n") -notmatch 'TAHAN PASS') { throw 'Memory keeps climbing while walking' }
    # Nobody and nothing appears, vanishes or jumps while Arka is looking.
    $homes = & $Godot --headless --path $root -- --kelurahan --first-person --still --quality=low --cek-huni=6 2>&1
    $code = $LASTEXITCODE
    $homes | Where-Object { "$_" -match 'ERROR|HUNI' } | Write-Host
    if ($code -ne 0 -or ($homes -join "`n") -notmatch 'HUNI PASS') { throw 'People or vehicles pop in, vanish or jump' }
    # Episode 1: every branch of the script, every errand on foot, all three endings.
    $story = & $Godot --headless --path $root -- --episode1 --still --cek-episode1 2>&1
    $code = $LASTEXITCODE
    $story | Where-Object { "$_" -match 'ERROR|EPISODE1' } | Write-Host
    if ($code -ne 0 -or ($story -join "`n") -notmatch 'EPISODE1 PASS') { throw 'Episode 1 prototype failed' }
    # Traffic: order and errands, then every kind of collision and parking dispute.
    # Part 3: steering, braking, goods and the player knocked, riding the angkot.
    foreach ($part in 1, 2, 3) {
        $rate = if ($part -eq 3) { @('--fixed-fps', '60') } else { @() }
        $lanes = & $Godot --headless --path $root @rate -- --kelurahan --still --cek-lalin "--bagian=$part" 2>&1
        $code = $LASTEXITCODE
        $lanes | Write-Host
        if ($code -ne 0 -or ($lanes -join "`n") -notmatch 'LALIN PASS') { throw "Lane traffic failed (part $part)" }
    }
    # Arka's own body: outlines, bumps, falls, walking pace, and the street seen through a door.
    $body = & $Godot --headless --path $root --fixed-fps 60 -- --kelurahan --still --quality=low --cek-raga 2>&1
    $code = $LASTEXITCODE
    $body | Where-Object { "$_" -match 'ERROR|RAGA' } | Write-Host
    if ($code -ne 0 -or ($body -join "`n") -notmatch 'RAGA PASS') { throw 'Body contact or first-person body failed' }
    # Every building in the register: rooms, doors, furniture, beds and people.
    $plans = & $Godot --headless --path $root -- --kelurahan --still --audit-interiors 2>&1
    $code = $LASTEXITCODE
    $plans | Where-Object { "$_" -match 'ERROR|PLANS|RUANG ' } | Write-Host
    if ($code -ne 0 -or ($plans -join "`n") -notmatch 'PLANS parcels=13510 bagian=0/1 errors=0 ') { throw 'Interior plans failed' }
    if ($KelurahanOnly) { return }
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
    $atlas = & $Godot --headless --path $root res://scenes/RiverAtlas.tscn --fixed-fps 60 --quit-after 120 -- --river-test 2>&1
    $code = $LASTEXITCODE
    $atlas | Write-Host
    if ($code -ne 0 -or ($atlas -join "`n") -notmatch 'River PASS') { throw 'River architectural atlas failed' }
} finally { Pop-Location }
