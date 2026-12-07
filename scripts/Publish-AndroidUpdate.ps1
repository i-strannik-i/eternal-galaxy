param(
    [Parameter(Mandatory = $true)][string]$Apk,
    [Parameter(Mandatory = $true)][string]$ServerFolder,
    [Parameter(Mandatory = $true)][string]$Aapt,
    [switch]$OfferDownload
)

$ErrorActionPreference = 'Stop'
$package = Get-Item -LiteralPath $Apk
$serverPath = (Resolve-Path -LiteralPath $ServerFolder).Path
if (-not (Test-Path -LiteralPath (Join-Path $serverPath 'EternalGalaxy.Server.exe') -PathType Leaf)) {
    throw 'ServerFolder must contain EternalGalaxy.Server.exe.'
}
if ($package.Extension -ne '.apk' -or $package.Length -le 0 -or $package.Length -gt (300MB)) {
    throw 'Expected an APK of at most 300 MiB.'
}

$badging = & $Aapt dump badging $package.FullName
if ($LASTEXITCODE -ne 0) { throw 'Cannot read Android package metadata.' }
$packageLine = $badging | Where-Object { $_ -like 'package:*' } | Select-Object -First 1
if ($packageLine -notmatch "^package: name='com\.eternalgalaxy\.prototype' versionCode='([0-9]+)'") {
    throw 'Expected an Eternal Galaxy APK.'
}
$versionCode = [int]$Matches[1]
if ($versionCode -lt 3) { throw 'Expected Alpha 3 or newer.' }
$updates = Join-Path $serverPath 'updates'
$null = New-Item -ItemType Directory -Path $updates -Force
$manifest = Join-Path $updates 'android.json'
if (Test-Path -LiteralPath $manifest) {
    $previous = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
    if ($versionCode -lt $previous.versionCode) {
        throw 'The Android version cannot be lower than the current announcement.'
    }
}

$stagingManifest = Join-Path $updates ('.json-' + [guid]::NewGuid().ToString('N'))
$release = @{ versionCode = $versionCode }
if ($OfferDownload) {
    $hash = (Get-FileHash -LiteralPath $package.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $target = Join-Path $updates "$hash.apk"
    if (-not (Test-Path -LiteralPath $target)) {
        $stagingPackage = Join-Path $updates ('.apk-' + [guid]::NewGuid().ToString('N'))
        Copy-Item -LiteralPath $package.FullName -Destination $stagingPackage
        Move-Item -LiteralPath $stagingPackage -Destination $target
    }
    if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -ne $hash) {
        throw 'Stored package checksum does not match the APK.'
    }
    $release.sha256 = $hash
    $release.size = $package.Length
}
$release | ConvertTo-Json -Compress |
    Set-Content -LiteralPath $stagingManifest -Encoding ascii
if (Test-Path -LiteralPath $manifest) {
    [System.IO.File]::Replace($stagingManifest, $manifest, [NullString]::Value)
} else {
    Move-Item -LiteralPath $stagingManifest -Destination $manifest
}
Write-Output "Announced Eternal Galaxy Android version $versionCode."
