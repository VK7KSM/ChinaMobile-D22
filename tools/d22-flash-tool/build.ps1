param(
    [string]$PackageRoot = "",
    [string]$ArchivePath = ""
)

$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$sourceDirectory = Join-Path $projectRoot "src"
$outputDirectory = Join-Path $projectRoot "dist-v4.6.0"
$objectDirectory = Join-Path $projectRoot "obj-v4.6.0"
$output = Join-Path $outputDirectory "D22-Flash-Tool-v4.6.0.exe"
$bundle = Join-Path $outputDirectory "D22_Windows_Flash_Tool_v4.6.0.zip"
$selfTestReport = Join-Path $outputDirectory "D22刷机工具离线自检结果.txt"
$archiveReport = Join-Path $outputDirectory "D22刷机包选择流程测试.txt"
$downloadParserReport = Join-Path $outputDirectory "高速下载进度解析测试.txt"
$deviceHashParserReport = Join-Path $outputDirectory "设备分区哈希解析测试.txt"
$generated = Join-Path $objectDirectory "BuildConstants.g.cs"
$defaultPackageRoot = Join-Path $projectRoot "..\..\..\firmware_D22_universal_full_v4_5_20260902"
$defaultArchive = Join-Path $projectRoot "..\..\..\D22-universal-full-v4.5-20260902.tar.gz"
if (-not $PackageRoot) { $PackageRoot = $defaultPackageRoot }
if (-not $ArchivePath) { $ArchivePath = $defaultArchive }
if (-not (Test-Path -LiteralPath $PackageRoot -PathType Container)) {
    throw "未找到固件目录。请使用 -PackageRoot 指定已解压的 v4.5 固件目录。"
}
if (-not (Test-Path -LiteralPath $ArchivePath -PathType Leaf)) {
    throw "未找到固件归档。请使用 -ArchivePath 指定正式 v4.5 .tar.gz 文件。"
}

$packageRoot = (Resolve-Path -LiteralPath $PackageRoot).Path
$archive = (Resolve-Path -LiteralPath $ArchivePath).Path
$adbRoot = Join-Path $packageRoot "tools"
$aria2Source = Join-Path $projectRoot "vendor\aria2\aria2c.exe"
$aria2License = Join-Path $projectRoot "vendor\aria2\COPYING"
$brandLogo = Join-Path $projectRoot "assets\elfradio-logo.png"
$brandIcon = Join-Path $projectRoot "assets\elfradio.ico"
$baselineSource = Join-Path $packageRoot "固件清单.tsv"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

foreach ($required in @(
    $csc, $aria2Source, $aria2License, $brandLogo, $brandIcon, $baselineSource,
    (Join-Path $adbRoot "adb.exe"), (Join-Path $adbRoot "AdbWinApi.dll"),
    (Join-Path $adbRoot "AdbWinUsbApi.dll")
)) {
    if (-not (Test-Path -LiteralPath $required -PathType Leaf)) { throw "构建依赖不存在：$required" }
}

New-Item -ItemType Directory -Force -Path $outputDirectory, $objectDirectory | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $outputDirectory "tools") | Out-Null

function Copy-IfChanged {
    param(
        [Parameter(Mandatory = $true)][string]$Source,
        [Parameter(Mandatory = $true)][string]$Destination
    )
    if (Test-Path -LiteralPath $Destination -PathType Leaf) {
        $sourceHash = (Get-FileHash -LiteralPath $Source -Algorithm SHA256).Hash
        $destinationHash = (Get-FileHash -LiteralPath $Destination -Algorithm SHA256).Hash
        if ($sourceHash -eq $destinationHash) { return }
    }
    Copy-Item -LiteralPath $Source -Destination $Destination -Force
}

$archiveItem = Get-Item -LiteralPath $archive
$archiveHash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
$aria2Hash = (Get-FileHash -LiteralPath $aria2Source -Algorithm SHA256).Hash
$baselineHash = (Get-FileHash -LiteralPath $baselineSource -Algorithm SHA256).Hash
$generatedSource = @"
namespace D22FlashTool
{
    internal static class BuildConstants
    {
        internal const string OfficialArchiveSha256 = "$archiveHash";
        internal const long OfficialArchiveBytes = $($archiveItem.Length)L;
        internal const string Aria2Sha256 = "$aria2Hash";
        internal const string DeviceBaselineSha256 = "$baselineHash";
    }
}
"@
[System.IO.File]::WriteAllText($generated, $generatedSource, [System.Text.UTF8Encoding]::new($false))

$sources = @(Get-ChildItem -LiteralPath $sourceDirectory -Filter "*.cs" -File | ForEach-Object { $_.FullName })
$sources += $generated
$compilerArguments = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll",
    "/win32icon:$brandIcon",
    "/resource:$brandLogo,D22FlashTool.Logo.png",
    "/resource:$brandIcon,D22FlashTool.AppIcon.ico",
    "/out:$output"
)
& $csc @compilerArguments @sources
if ($LASTEXITCODE -ne 0) { throw "D22 线刷工具编译失败" }

Copy-IfChanged -Source (Join-Path $adbRoot "adb.exe") -Destination (Join-Path $outputDirectory "tools\adb.exe")
Copy-IfChanged -Source (Join-Path $adbRoot "AdbWinApi.dll") -Destination (Join-Path $outputDirectory "tools\AdbWinApi.dll")
Copy-IfChanged -Source (Join-Path $adbRoot "AdbWinUsbApi.dll") -Destination (Join-Path $outputDirectory "tools\AdbWinUsbApi.dll")
Copy-IfChanged -Source $aria2Source -Destination (Join-Path $outputDirectory "tools\aria2c.exe")
Copy-IfChanged -Source $aria2License -Destination (Join-Path $outputDirectory "tools\aria2-COPYING.txt")
Copy-Item -LiteralPath $baselineSource -Destination (Join-Path $outputDirectory "device-baseline.tsv") -Force
Copy-Item -LiteralPath (Join-Path $projectRoot "使用说明.md") -Destination (Join-Path $outputDirectory "D22刷机工具使用说明.md") -Force

$process = Start-Process -FilePath $output -ArgumentList @("--self-test", $selfTestReport, $packageRoot) -Wait -PassThru
if ($process.ExitCode -ne 0) {
    throw "D22 刷机工具离线自检失败：`n$(Get-Content -Raw -LiteralPath $selfTestReport)"
}

$verify = Start-Process -FilePath $output -ArgumentList @("--verify-archive", $archive, $outputDirectory, $archiveReport) -Wait -PassThru
if ($verify.ExitCode -ne 0) {
    throw "D22 刷机包选择流程测试失败：`n$(Get-Content -Raw -LiteralPath $archiveReport)"
}

$downloadParser = Start-Process -FilePath $output -ArgumentList @("--test-download-progress", $downloadParserReport) -Wait -PassThru
if ($downloadParser.ExitCode -ne 0) {
    throw "高速下载进度解析测试失败：`n$(Get-Content -Raw -LiteralPath $downloadParserReport)"
}

$deviceHashParser = Start-Process -FilePath $output -ArgumentList @("--test-device-hash-parser", $deviceHashParserReport) -Wait -PassThru
if ($deviceHashParser.ExitCode -ne 0) {
    throw "设备分区哈希解析测试失败：`n$(Get-Content -Raw -LiteralPath $deviceHashParserReport)"
}

$bundleStaging = Join-Path $objectDirectory "D22_Windows_Flash_Tool_v4.6.0"
if (Test-Path -LiteralPath $bundleStaging) { Remove-Item -LiteralPath $bundleStaging -Recurse -Force }
New-Item -ItemType Directory -Force -Path (Join-Path $bundleStaging "tools") | Out-Null
Copy-Item -LiteralPath $output -Destination $bundleStaging
Copy-Item -LiteralPath (Join-Path $outputDirectory "device-baseline.tsv") -Destination $bundleStaging
Copy-Item -LiteralPath (Join-Path $outputDirectory "D22刷机工具使用说明.md") -Destination $bundleStaging
Get-ChildItem -LiteralPath (Join-Path $outputDirectory "tools") -File | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $bundleStaging "tools")
}
if (Test-Path -LiteralPath $bundle) { Remove-Item -LiteralPath $bundle -Force }
Compress-Archive -Path (Join-Path $bundleStaging "*") -DestinationPath $bundle -CompressionLevel Optimal

[PSCustomObject]@{
    工具 = $output
    工具字节数 = (Get-Item -LiteralPath $output).Length
    工具SHA256 = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash
    工具包 = $bundle
    工具包字节数 = (Get-Item -LiteralPath $bundle).Length
    工具包SHA256 = (Get-FileHash -LiteralPath $bundle -Algorithm SHA256).Hash
    固件SHA256 = $archiveHash
    设备基准SHA256 = $baselineHash
    aria2SHA256 = $aria2Hash
    自检 = (Get-Content -Tail 1 -LiteralPath $selfTestReport)
    刷机包选择 = (Get-Content -Tail 1 -LiteralPath $archiveReport)
    高速下载进度解析 = (Get-Content -Tail 1 -LiteralPath $downloadParserReport)
    设备分区哈希解析 = (Get-Content -Tail 1 -LiteralPath $deviceHashParserReport)
}
