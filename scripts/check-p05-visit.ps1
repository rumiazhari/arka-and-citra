param([Parameter(Mandatory)][string]$Log)
$ErrorActionPreference='Stop'
$frames=0
$changes=0
$peak=0
$previous=$true
$last=0
foreach($line in Get-Content $Log) {
    if($line -notmatch '^P05 visit (\d+) z=([-0-9.,]+) EV=([-0-9.,]+) roof=(True|False)'){continue}
    $frames++
    $z=[double]($Matches[2].Replace(',','.'))
    $ev=[double]($Matches[3].Replace(',','.'))
    $roof=[bool]::Parse($Matches[4])
    if([int]$Matches[1] -ne $frames){throw "Nonsequential visit at $frames"}
    # Three 60 Hz ticks. Allow quantization of the logged EV.
    $tau=if($ev -gt $last){1.58}else{.36}
    $limit=1.18*(1-[Math]::Exp(-.05/$tau))+.002
    if($ev -lt 0 -or $ev -gt 1.18 -or [math]::Abs($ev-$last) -gt $limit){throw "Exposure discontinuity at $frames"}
    if($roof -ne $previous){$changes++}
    if($frames -eq 1 -and (!$roof -or $z -le 0)){throw 'Expected street start'}
    $previous=$roof
    $last=$ev
    $peak=[Math]::Max([double]$peak,$ev)
}
if($frames -ne 180 -or $changes -ne 2 -or !$previous -or $z -le 0 -or $peak -lt .42 -or $last -ge .1){
    throw "Visit failed frames=$frames changes=$changes peak=$peak final=$last"
}
Write-Host "PASS visit frames=$frames changes=$changes peak=$peak final=$last"
