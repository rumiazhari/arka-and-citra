param(
    [Parameter(Mandatory=$true)][string]$Godot,
    [Parameter(Mandatory=$true)][string]$AndroidSdk,
    [Parameter(Mandatory=$true)][string]$JavaHome,
    [string]$OutputName='ArkaAndCitra-S26-v0.1.0.apk'
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $ver=& $Godot --version
    if($LASTEXITCODE -ne 0 -or "$ver" -notmatch '4\.8\.stable\.mono'){throw "Unexpected Godot version: $ver"}
    $env:ANDROID_HOME=$AndroidSdk
    $env:ANDROID_SDK_ROOT=$AndroidSdk
    $env:JAVA_HOME=$JavaHome
    $java=Join-Path $JavaHome 'bin/java.exe'
    $bt=Join-Path $AndroidSdk 'build-tools/36.1.0'
    $signer=Join-Path $bt 'lib/apksigner.jar'
    $key=Join-Path $HOME '.android/debug.keystore'
    if(!(Test-Path $key)){throw 'Create the standard local Android debug keystore first.'}
    $env:GODOT_ANDROID_KEYSTORE_DEBUG_PATH=$key
    $env:GODOT_ANDROID_KEYSTORE_DEBUG_USER='androiddebugkey'
    $env:GODOT_ANDROID_KEYSTORE_DEBUG_PASSWORD='android'
    New-Item -ItemType Directory -Force build/android|Out-Null
    $dst=Join-Path $root "build/android/$OutputName"
    $raw=Join-Path $root "build/android/raw-$OutputName"
    if((Test-Path $dst) -or (Test-Path $raw)){throw 'Output already exists; choose a new OutputName.'}
    & $Godot --headless --path $root --editor --import
    if($LASTEXITCODE){throw 'Import failed'}
    & $Godot --headless --path $root --export-debug 'Android ARM64' $raw
    if($LASTEXITCODE -or !(Test-Path $raw)){throw 'Android export failed'}
    # Use Java directly: some Windows environments cannot launch apksigner.bat from Godot.
    & $java -jar $signer sign --ks $key --ks-key-alias androiddebugkey --ks-pass pass:android --key-pass pass:android --out $dst $raw
    if($LASTEXITCODE){throw 'Signing failed'}
    & $java -jar $signer verify --verbose $dst
    if($LASTEXITCODE){throw 'Signature check failed'}
    & (Join-Path $bt 'zipalign.exe') -c -P 16 4 $dst
    if($LASTEXITCODE){throw 'APK alignment check failed'}
    $info=& (Join-Path $bt 'aapt2.exe') dump badging $dst
    if($LASTEXITCODE -or ($info -join "`n") -notmatch "native-code: 'arm64-v8a'"){throw 'ARM64 check failed'}
    $info | Select-String 'package:|sdkVersion|targetSdkVersion|native-code'
    Get-FileHash $dst -Algorithm SHA256
} finally { Pop-Location }
