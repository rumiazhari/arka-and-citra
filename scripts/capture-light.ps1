param([string]$Godot,[string]$Stage,[string]$Mode,[string]$Quality='high')
$ErrorActionPreference='Stop'
$dir="docs/qa/p05/$Stage"
New-Item -ItemType Directory -Force $dir|Out-Null
$user=Join-Path $env:APPDATA 'Godot/app_userdata/Arka and Citra'
$log=Join-Path $dir 'run.txt'
$start=Get-Date
$extra=@()
if($Mode -eq 'p05-visit'){$extra=@('--fixed-fps','60')}
& $Godot @extra --audio-driver Dummy --resolution 1280x720 --disable-vsync --position 20,20 -- "--$Mode" "--quality=$Quality" *> gpu5.log
if($LASTEXITCODE -or (Select-String 'ERROR:' gpu5.log)){Get-Content gpu5.log -First 30;throw 'Rendering failed'}
Select-String '^(Godot Engine|D3D12|P05|P03_CAPTURE)' gpu5.log|ForEach-Object Line|Set-Content $log
Get-Content $log
if($Mode -eq 'p05-visit'){
    if((Get-ChildItem $user -Filter 'visit-*.jpg'|Where-Object LastWriteTime -ge $start).Count -ne 180){throw 'Incomplete transition'}
    ffmpeg -loglevel error -y -framerate 20 -start_number 1 -i "$user/visit-%03d.jpg" -frames:v 180 -pix_fmt yuv420p -c:v libx264 -crf 18 -movflags +faststart "$dir/visit.mp4"
    if($LASTEXITCODE){throw 'Video encoding failed'}
}elseif($Mode -eq 'p03-qa'){
    Add-Type -AssemblyName System.Drawing
    $enc=[Drawing.Imaging.ImageCodecInfo]::GetImageEncoders()|Where-Object MimeType -eq 'image/jpeg'
    $opt=[Drawing.Imaging.EncoderParameters]::new(1)
    $opt.Param[0]=[Drawing.Imaging.EncoderParameter]::new([Drawing.Imaging.Encoder]::Quality,[long]93)
    foreach($file in Get-ChildItem $user -Filter 'p03-*.png'|Where-Object LastWriteTime -ge $start){
        $img=[Drawing.Image]::FromFile($file.FullName)
        try{$img.Save((Join-Path $PWD "$dir/$($file.BaseName).jpg"),$enc,$opt)}finally{$img.Dispose()}
    }
}else{
    Get-ChildItem $user -Filter 'p05-*.jpg'|Where-Object LastWriteTime -ge $start|Copy-Item -Destination $dir
}
