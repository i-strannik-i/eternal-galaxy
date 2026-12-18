param(
    [Parameter(Mandatory=$true)][string]$SdkRoot,
    [Parameter(Mandatory=$true)][string]$JavaHome,
    [Parameter(Mandatory=$true)][string]$OutputDirectory
)
$ErrorActionPreference = 'Stop'
$toolset = Join-Path $SdkRoot 'build-tools/36.0.0'
$androidJar = Join-Path $SdkRoot 'platforms/android-36/android.jar'
$java = Join-Path $JavaHome 'bin/java.exe'
$javac = Join-Path $JavaHome 'bin/javac.exe'
$jar = Join-Path $JavaHome 'bin/jar.exe'
$keyStore = Join-Path $env:USERPROFILE '.android/debug.keystore'
function Run([string]$Tool, [string[]]$Arguments) {
    & $Tool @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Tool failed with code $LASTEXITCODE" }
}
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$out = (Resolve-Path -LiteralPath $OutputDirectory).Path
$scratch = Join-Path $out ([Guid]::NewGuid().ToString('N'))
$classes = Join-Path $scratch 'classes'
$dex = Join-Path $scratch 'dex'
New-Item -ItemType Directory -Path $classes,$dex | Out-Null
$unsigned = Join-Path $scratch 'unsigned.apk'
$aligned = Join-Path $scratch 'aligned.apk'
$apk = Join-Path $out 'EternalGalaxy-Connection-Check-1.1.apk'

Run $javac @('-encoding','UTF-8','--release','8','-cp',$androidJar,'-d',$classes,(Join-Path $PSScriptRoot 'src/MainActivity.java'))
$classFiles = Get-ChildItem -LiteralPath $classes -Recurse -Filter '*.class' | Select-Object -ExpandProperty FullName
Run $java (@('-cp', (Join-Path $toolset 'lib/d8.jar'), 'com.android.tools.r8.D8', '--release', '--lib', $androidJar,
    '--min-api', '26', '--output', $dex) + $classFiles)
Run (Join-Path $toolset 'aapt2.exe') @('link','-I',$androidJar,'--manifest',(Join-Path $PSScriptRoot 'AndroidManifest.xml'),'-o',$unsigned)
Run $jar @('uf',$unsigned,'-C',$dex,'classes.dex')
Run (Join-Path $toolset 'zipalign.exe') @('-P','16','4',$unsigned,$aligned)
$signer = Join-Path $toolset 'lib/apksigner.jar'
Run $java @('-jar',$signer,'sign','--ks',$keyStore,'--ks-key-alias','androiddebugkey','--ks-pass','pass:android',
    '--key-pass','pass:android','--v2-signing-enabled','true','--v4-signing-enabled','false','--out',$apk,$aligned)
Run $java @('-jar',$signer,'verify','--verbose',$apk)
Run (Join-Path $toolset 'zipalign.exe') @('-c','-P','16','4',$apk)
$hash = (Get-FileHash -LiteralPath $apk).Hash.ToLowerInvariant()
"$hash  EternalGalaxy-Connection-Check-1.1.apk" | Set-Content -Encoding ascii -LiteralPath (Join-Path $out 'SHA256SUMS.txt')
Get-Item -LiteralPath $apk | Select-Object Name,Length
$hash
