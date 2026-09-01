using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace D22FlashTool
{
    internal sealed class FirmwareSelection
    {
        public string ArchivePath;
        public string PackageRoot;
        public string Sha256;
    }

    internal static class FirmwareManager
    {
        internal const string ArchiveName = "D22-universal-full-v4.5-20260902.tar.gz";
        internal const string FirmwareFolderName = "firmware_D22_universal_full_v4_5_20260902";
        private const string DownloadUrl = "https://github.com/VK7KSM/ChinaMobile-D22/releases/download/v4.5.0/" + ArchiveName;

        internal static async Task<FirmwareSelection> SelectArchiveAsync(
            string archivePath,
            string toolRoot,
            Action<int, string> report)
        {
            if (!File.Exists(archivePath)) { throw new FileNotFoundException("刷机包不存在", archivePath); }
            report(0, "正在校验所选刷机包。");
            string actualHash = await Task.Run(delegate { return ComputeSha256(archivePath, report); });
            if (!actualHash.Equals(BuildConstants.OfficialArchiveSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    "所选文件不是本工具批准的官方 D22 刷机包，或文件已经损坏。\r\n" +
                    "实际 SHA-256：" + actualHash);
            }
            return await ExtractAndValidateAsync(archivePath, toolRoot, actualHash, report);
        }

        internal static async Task<FirmwareSelection> DownloadAsync(string toolRoot, Action<int, string> report)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            string archivePath = Path.Combine(toolRoot, ArchiveName);
            if (File.Exists(archivePath))
            {
                report(0, "同目录已有同名文件，正在核对是否可直接使用。");
                string existingHash = await Task.Run(delegate { return ComputeSha256(archivePath, report); });
                if (existingHash.Equals(BuildConstants.OfficialArchiveSha256, StringComparison.OrdinalIgnoreCase))
                {
                    report(100, "同目录刷机包校验通过，无需重复下载。");
                    return await ExtractAndValidateAsync(archivePath, toolRoot, existingHash, report);
                }
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
                archivePath = Path.Combine(toolRoot, "D22-universal-full-v4.5-20260902_" + timestamp + ".tar.gz");
                report(0, "现有同名文件校验不匹配，将保留原文件并下载到新文件。");
            }

            string partialPath = archivePath + ".partial-" + Guid.NewGuid().ToString("N");
            using (WebClient client = new WebClient())
            {
                client.Headers.Add(HttpRequestHeader.UserAgent, "D22-Flash-Tool/4.4");
                client.DownloadProgressChanged += delegate(object sender, DownloadProgressChangedEventArgs eventArgs)
                {
                    report(eventArgs.ProgressPercentage,
                        "正在下载固件：" + FormatBytes(eventArgs.BytesReceived) + " / " + FormatBytes(eventArgs.TotalBytesToReceive));
                };
                try
                {
                    await client.DownloadFileTaskAsync(new Uri(DownloadUrl), partialPath);
                    string downloadedHash = await Task.Run(delegate { return ComputeSha256(partialPath, report); });
                    if (!downloadedHash.Equals(BuildConstants.OfficialArchiveSha256, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException("下载完成，但刷机包 SHA-256 不匹配");
                    }
                    File.Move(partialPath, archivePath);
                }
                catch
                {
                    PreserveFailedDownload(partialPath);
                    throw;
                }
            }
            return await ExtractAndValidateAsync(archivePath, toolRoot, BuildConstants.OfficialArchiveSha256, report);
        }

        private static async Task<FirmwareSelection> ExtractAndValidateAsync(
            string archivePath,
            string toolRoot,
            string hash,
            Action<int, string> report)
        {
            string cacheBase = Path.Combine(toolRoot, "D22_FIRMWARE_CACHE");
            string cacheRoot = Path.Combine(cacheBase, hash.Substring(0, 16));
            string packageRoot = Path.Combine(cacheRoot, FirmwareFolderName);
            if (!PackageValidator.IsPackageRoot(packageRoot))
            {
                if (Directory.Exists(cacheRoot))
                {
                    cacheRoot += "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
                    packageRoot = Path.Combine(cacheRoot, FirmwareFolderName);
                }
                Directory.CreateDirectory(cacheRoot);
                report(0, "外层校验通过，正在解压刷机包。");
                await Task.Run(delegate
                {
                    string tar = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "tar.exe");
                    if (!File.Exists(tar)) { throw new FileNotFoundException("未找到 Windows tar.exe", tar); }
                    ProcessRunner.Run(tar,
                        "-xzf " + DeviceDetector.Quote(archivePath) + " -C " + DeviceDetector.Quote(cacheRoot),
                        1800000);
                });
            }
            if (!PackageValidator.IsPackageRoot(packageRoot))
            {
                throw new InvalidDataException("解压后没有找到完整 D22 固件目录");
            }

            report(0, "正在校验包内 18 个分区镜像。");
            string validationLog = await Task.Run(delegate
            {
                using (StringWriter writer = new StringWriter(CultureInfo.InvariantCulture))
                {
                    PackageValidator.Validate(packageRoot, writer);
                    return writer.ToString();
                }
            });
            if (!validationLog.Contains("SELFTEST PASS")) { throw new InvalidDataException("包内镜像校验未完成"); }
            report(100, "刷机包和 18 个分区镜像全部校验通过。");
            return new FirmwareSelection { ArchivePath = archivePath, PackageRoot = packageRoot, Sha256 = hash };
        }

        private static string ComputeSha256(string path, Action<int, string> report)
        {
            FileInfo item = new FileInfo(path);
            long processed = 0;
            int lastPercent = -1;
            using (SHA256 sha256 = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] buffer = new byte[8 * 1024 * 1024];
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    sha256.TransformBlock(buffer, 0, read, null, 0);
                    processed += read;
                    int percent = item.Length == 0 ? 100 : (int)(processed * 100L / item.Length);
                    if (percent != lastPercent)
                    {
                        lastPercent = percent;
                        report(percent, "正在校验刷机包 SHA-256：" + percent + "%");
                    }
                }
                sha256.TransformFinalBlock(new byte[0], 0, 0);
                return BitConverter.ToString(sha256.Hash).Replace("-", "");
            }
        }

        private static void PreserveFailedDownload(string partialPath)
        {
            if (!File.Exists(partialPath)) { return; }
            try { File.Move(partialPath, partialPath + ".download-failed"); } catch { }
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes < 0) { return "未知"; }
            if (bytes >= 1024L * 1024L * 1024L)
            {
                return (bytes / (1024d * 1024d * 1024d)).ToString("0.00", CultureInfo.InvariantCulture) + " GB";
            }
            if (bytes >= 1024L * 1024L)
            {
                return (bytes / (1024d * 1024d)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
            }
            return (bytes / 1024d).ToString("0", CultureInfo.InvariantCulture) + " KB";
        }
    }
}
