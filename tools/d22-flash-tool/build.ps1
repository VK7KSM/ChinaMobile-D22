param(
    [string]$PackageRoot = "",
    [string]$ArchivePath = ""
)

$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$sourceDirectory = Join-Path $projectRoot "src"
$outputDirectory = Join-Path $projectRoot "dist"
$output = Join-Path $outputDirectory "D22-Flash-Tool-v4.5.0.exe"
$report = Join-Path $outputDirectory "offline-self-test.txt"
$generated = Join-Path $outputDirectory "BuildConstants.g.cs"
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
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path -LiteralPath $csc)) { throw "未找到 .NET Framework C# 编译器" }
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$archiveHash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
$generatedSource = @"
namespace D22FlashTool
{
    internal static class BuildConstants
    {
        internal const string OfficialArchiveSha256 = "$archiveHash";
    }
}
"@
[System.IO.File]::WriteAllText($generated, $generatedSource, [System.Text.UTF8Encoding]::new($false))

$sources = @(Get-ChildItem -LiteralPath $sourceDirectory -Filter "*.cs" -File | ForEach-Object { $_.FullName })
$sources += $generated
& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
    /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll `
    /out:$output @sources
if ($LASTEXITCODE -ne 0) { throw "D22 线刷工具编译失败" }

$process = Start-Process -FilePath $output -ArgumentList @("--self-test", $report, $packageRoot) -Wait -PassThru
if ($process.ExitCode -ne 0) {
    throw "D22 线刷工具离线自检失败：`n$(Get-Content -Raw $report)"
}

[PSCustomObject]@{
    工具 = $output
    字节数 = (Get-Item $output).Length
    SHA256 = (Get-FileHash $output -Algorithm SHA256).Hash
    内置固件SHA256 = $archiveHash
    自检 = (Get-Content -Tail 1 $report)
}
