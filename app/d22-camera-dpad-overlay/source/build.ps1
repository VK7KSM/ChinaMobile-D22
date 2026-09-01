param(
    [string]$AndroidSdk = $env:ANDROID_HOME,
    [Parameter(Mandatory = $true)][string]$CameraApk,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot "build"),
    [string]$Keystore,
    [string]$StorePassword,
    [string]$KeyAlias,
    [string]$KeyPassword
)

$ErrorActionPreference = "Stop"

if (-not $AndroidSdk) {
    throw "请通过 -AndroidSdk 或 ANDROID_HOME 指定 Android SDK。"
}

$buildTools = Get-ChildItem -LiteralPath (Join-Path $AndroidSdk "build-tools") -Directory |
    Sort-Object Name -Descending |
    Select-Object -First 1
if (-not $buildTools) {
    throw "Android SDK 中没有 build-tools。"
}

$aapt = Join-Path $buildTools.FullName "aapt.exe"
$zipalign = Join-Path $buildTools.FullName "zipalign.exe"
$apksigner = Join-Path $buildTools.FullName "apksigner.bat"
$platform = Get-ChildItem -LiteralPath (Join-Path $AndroidSdk "platforms") -Directory |
    Sort-Object Name -Descending |
    Select-Object -First 1
if (-not $platform) {
    throw "Android SDK 中没有 platform。"
}
$androidJar = Join-Path $platform.FullName "android.jar"
foreach ($required in @($aapt, $zipalign, $androidJar, $CameraApk)) {
    if (-not (Test-Path -LiteralPath $required -PathType Leaf)) {
        throw "缺少构建文件：$required"
    }
}

New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$unsigned = Join-Path $OutputDirectory "D22CameraDpadOverlay-unsigned.apk"
$aligned = Join-Path $OutputDirectory "D22CameraDpadOverlay-aligned.apk"
$signed = Join-Path $OutputDirectory "D22CameraDpadOverlay-signed.apk"

& $aapt package -f --auto-add-overlay `
    -M (Join-Path $PSScriptRoot "AndroidManifest.xml") `
    -S (Join-Path $PSScriptRoot "res") `
    -I $androidJar -I $CameraApk -F $unsigned
if ($LASTEXITCODE -ne 0) { throw "aapt 构建失败。" }

& $zipalign -f 4 $unsigned $aligned
if ($LASTEXITCODE -ne 0) { throw "zipalign 失败。" }

if ($Keystore) {
    foreach ($value in @($apksigner, $StorePassword, $KeyAlias, $KeyPassword)) {
        if (-not $value) { throw "签名时必须同时提供 Keystore、StorePassword、KeyAlias 和 KeyPassword。" }
    }
    & $apksigner sign --ks $Keystore --ks-pass "pass:$StorePassword" `
        --ks-key-alias $KeyAlias --key-pass "pass:$KeyPassword" `
        --out $signed $aligned
    if ($LASTEXITCODE -ne 0) { throw "APK 签名失败。" }
    Write-Host "已生成：$signed"
} else {
    Write-Host "已生成未签名制品：$aligned"
}
