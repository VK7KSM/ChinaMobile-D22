$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$sourceDirectory = Join-Path $projectRoot "src"
$outputDirectory = Join-Path $projectRoot "dist"
$output = Join-Path $outputDirectory "D22线刷工具.exe"
$report = Join-Path $outputDirectory "离线自检结果.txt"
$generated = Join-Path $outputDirectory "BuildConstants.g.cs"
$packageRoot = (Resolve-Path (Join-Path $projectRoot "..\..\firmware_D22_universal_full_v2_20260830")).Path
$archive = (Resolve-Path (Join-Path $projectRoot "..\..\D22-universal-full-v2-20260830.tar.gz")).Path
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
