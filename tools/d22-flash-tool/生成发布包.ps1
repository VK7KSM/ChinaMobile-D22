param(
    [string]$项目目录 = "C:\Dev\H13_D22",
    [string]$固件目录名 = "firmware_D22_universal_full_v4_5_20260902",
    [string]$输出文件名 = "D22-universal-full-v4.5-20260902.tar.gz"
)

$ErrorActionPreference = "Stop"
$固件目录 = Join-Path $项目目录 $固件目录名
$输出路径 = Join-Path $项目目录 $输出文件名
$校验路径 = "$输出路径.sha256"
$tar = Join-Path $env:SystemRoot "System32\tar.exe"

if (-not (Test-Path -LiteralPath $固件目录 -PathType Container)) {
    throw "固件目录不存在：$固件目录"
}
if (-not (Test-Path -LiteralPath $tar -PathType Leaf)) {
    throw "未找到 Windows tar.exe：$tar"
}
if (Test-Path -LiteralPath $输出路径) {
    throw "输出文件已存在，拒绝覆盖：$输出路径"
}
if (Test-Path -LiteralPath $校验路径) {
    throw "校验文件已存在，拒绝覆盖：$校验路径"
}

$必须文件 = @(
    "D22线刷工具使用说明.md",
    "flash_d22_full.ps1",
    "backup_d22_system.ps1",
    "restore_d22_from_backup.ps1",
    "一键刷入完整固件.cmd",
    "刷机说明.md",
    "固件清单.tsv",
    "镜像构建记录.txt"
)
foreach ($名称 in $必须文件) {
    $路径 = Join-Path $固件目录 $名称
    if (-not (Test-Path -LiteralPath $路径 -PathType Leaf)) {
        throw "发布包缺少文件：$名称"
    }
}
foreach ($名称 in @("partitions", "tools", "rescue")) {
    $路径 = Join-Path $固件目录 $名称
    if (-not (Test-Path -LiteralPath $路径 -PathType Container)) {
        throw "发布包缺少目录：$名称"
    }
}

$清单 = @($必须文件 + @("partitions", "tools", "rescue"))
$tar参数 = @(
    "-czf",
    $输出路径,
    "--exclude=${固件目录名}/backups",
    "--exclude=${固件目录名}/research",
    "--exclude=${固件目录名}/D22线刷工具.exe",
    "--exclude=${固件目录名}/D22-Flash-Tool-v4.5.0.exe",
    "-C",
    $项目目录,
    $固件目录名
)
& $tar @tar参数
if ($LASTEXITCODE -ne 0) { throw "tar 归档失败，退出码：$LASTEXITCODE" }

$归档条目 = @(& $tar -tzf $输出路径)
if ($LASTEXITCODE -ne 0) { throw "无法读取新归档目录" }
$中文目录条目 = @($归档条目 | Where-Object {
    $组件 = @($_.TrimEnd('/') -split '/')
    if ($组件.Count -le 1) { return $false }
    $目录组件 = if ($_.EndsWith('/')) { $组件 } else { $组件[0..($组件.Count - 2)] }
    return @($目录组件 | Where-Object { $_ -match '[\u3400-\u9FFF]' }).Count -gt 0
})
if ($中文目录条目.Count -gt 0) {
    throw "归档目录名称包含中文：`n$($中文目录条目 -join [Environment]::NewLine)"
}
$禁止模式 = '(?i)(^|/)(backups|research|docs|images)(/|$)|README|\.pdf$|D22线刷工具\.exe$'
$禁止条目 = @($归档条目 | Where-Object { $_ -match $禁止模式 })
if ($禁止条目.Count -gt 0) {
    throw "归档包含禁止条目：`n$($禁止条目 -join [Environment]::NewLine)"
}
foreach ($名称 in $清单) {
    $前缀 = "$固件目录名/$名称"
    if (-not ($归档条目 | Where-Object { $_ -eq $前缀 -or $_ -like "$前缀/*" })) {
        throw "归档缺少：$名称"
    }
}

& $tar -tzf $输出路径 | Out-Null
if ($LASTEXITCODE -ne 0) { throw "gzip/tar 完整性检查失败" }

$项目 = Get-Item -LiteralPath $输出路径
$哈希 = (Get-FileHash -LiteralPath $输出路径 -Algorithm SHA256).Hash
$校验行 = "$哈希  $($项目.Name)"
[System.IO.File]::WriteAllText($校验路径, $校验行 + [Environment]::NewLine, [System.Text.UTF8Encoding]::new($false))

[PSCustomObject]@{
    发布包 = $输出路径
    字节数 = $项目.Length
    SHA256 = $哈希
    条目数 = $归档条目.Count
    中文目录条目数 = $中文目录条目.Count
    禁止条目数 = $禁止条目.Count
    校验文件 = $校验路径
}
