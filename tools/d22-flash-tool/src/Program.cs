using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace D22FlashTool
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length >= 3 && args[0] == "--self-test")
            {
                using (StreamWriter writer = new StreamWriter(args[1], false, new UTF8Encoding(false)))
                {
                    return PackageValidator.Run(args[2], writer);
                }
            }

            if (args.Length >= 4 && args[0] == "--verify-archive")
            {
                using (StreamWriter writer = new StreamWriter(args[3], false, new UTF8Encoding(false)))
                {
                    try
                    {
                        FirmwareSelection selection = FirmwareManager.SelectArchiveAsync(
                            args[1],
                            args[2],
                            delegate(int percent, string message)
                            {
                                writer.WriteLine("{0}%\t{1}", percent, message);
                                writer.Flush();
                            }).GetAwaiter().GetResult();
                        writer.WriteLine("VERIFY ARCHIVE PASS\t{0}\t{1}", selection.Sha256, selection.PackageRoot);
                        return 0;
                    }
                    catch (Exception exception)
                    {
                        writer.WriteLine("VERIFY ARCHIVE FAIL\t{0}", exception);
                        return 1;
                    }
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }
    }

    internal sealed class DeviceInfo
    {
        public string Serial;
        public int AdbPort;
        public string Model;
        public string Build;
        public string Battery;
        public bool IsRoot;
    }

    internal static class PackageValidator
    {
        private static readonly string[] ExpectedPartitions = new string[]
        {
            "boot", "vendor", "system", "md1img", "md1dsp", "spmfw", "mcupmfw",
            "gz1", "gz2", "lk", "lk2", "loader_ext1", "loader_ext2", "logo",
            "odmdtbo", "tee1", "tee2", "recovery"
        };

        internal static bool IsPackageRoot(string root)
        {
            return !String.IsNullOrWhiteSpace(root) &&
                File.Exists(Path.Combine(root, "固件清单.tsv")) &&
                File.Exists(Path.Combine(root, "flash_d22_full.ps1")) &&
                File.Exists(Path.Combine(root, "backup_d22_system.ps1")) &&
                File.Exists(Path.Combine(root, "restore_d22_from_backup.ps1")) &&
                Directory.Exists(Path.Combine(root, "partitions")) &&
                File.Exists(Path.Combine(root, "tools", "adb.exe"));
        }

        internal static void Validate(string root, TextWriter output)
        {
            string[] required = new string[]
            {
                "flash_d22_full.ps1", "backup_d22_system.ps1", "restore_d22_from_backup.ps1",
                "固件清单.tsv", "刷机说明.md", "D22线刷工具使用说明.md", "一键刷入完整固件.cmd",
                Path.Combine("tools", "adb.exe"), Path.Combine("tools", "AdbWinApi.dll"),
                Path.Combine("tools", "AdbWinUsbApi.dll"),
                Path.Combine("rescue", "magiskboot"), Path.Combine("rescue", "testkey_recovery_key"),
                Path.Combine("rescue", "D22_RESCUE_TEST.zip"), Path.Combine("rescue", "D22_RESCUE_UPDATE.zip")
            };
            foreach (string relative in required)
            {
                if (!File.Exists(Path.Combine(root, relative)))
                {
                    throw new InvalidDataException("缺少文件：" + relative);
                }
            }

            Dictionary<string, string> rescueHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { Path.Combine("rescue", "D22_RESCUE_TEST.zip"), "D14F938FACBB9607392B0688DF64D993B660AA5A8F0092294B6394EE3339B45C" },
                { Path.Combine("rescue", "D22_RESCUE_UPDATE.zip"), "91FF025DB5BEA6FB016F8CF2477DEF0A4DDF81C02DF0E8FFACFD9B8DF3AD5AB9" },
                { Path.Combine("rescue", "magiskboot"), "4B202EBB26D1201CC55CAFCAC0FD4B503ADA7E1B60513A7331BA4591E5C2CFBC" },
                { Path.Combine("rescue", "testkey_recovery_key"), "CD0788004CFA998C7BBEDE4811B791187139504A01415B9D30DF5609458398DF" }
            };
            using (SHA256 rescueSha = SHA256.Create())
            {
                foreach (KeyValuePair<string, string> item in rescueHashes)
                {
                    string path = Path.Combine(root, item.Key);
                    string actual;
                    using (FileStream stream = File.OpenRead(path))
                    {
                        actual = BitConverter.ToString(rescueSha.ComputeHash(stream)).Replace("-", "");
                    }
                    if (!actual.Equals(item.Value, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException("救援文件SHA-256不匹配：" + item.Key);
                    }
                }
            }

            string flashScript = File.ReadAllText(Path.Combine(root, "flash_d22_full.ps1"), Encoding.UTF8);
            string restoreScript = File.ReadAllText(Path.Combine(root, "restore_d22_from_backup.ps1"), Encoding.UTF8);
            if (!flashScript.Contains("Invoke-AdbOptional") || !flashScript.Contains("$exitCode") ||
                !flashScript.Contains("Invoke-AdbOptionalAtPort") || !flashScript.Contains("5037, 5038") ||
                !flashScript.Contains("[switch]$SkipBackup") || !flashScript.Contains("D22_BACKUP_V2") ||
                !restoreScript.Contains("Invoke-AdbOptionalAtPort") || !restoreScript.Contains("5037, 5038") ||
                !restoreScript.Contains("backup-manifest.tsv"))
            {
                throw new InvalidDataException("刷机或恢复脚本缺少 PowerShell 5.1 / ADB 端口漂移兼容修正");
            }

            string[] lines = File.ReadAllLines(Path.Combine(root, "固件清单.tsv"), Encoding.UTF8);
            Dictionary<string, string[]> rows = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            for (int index = 1; index < lines.Length; index++)
            {
                if (String.IsNullOrWhiteSpace(lines[index])) { continue; }
                string[] columns = lines[index].Split('\t');
                if (columns.Length < 3) { throw new InvalidDataException("固件清单格式错误"); }
                for (int column = 0; column < columns.Length; column++)
                {
                    columns[column] = columns[column].Trim().Trim('"').TrimStart('\uFEFF');
                }
                rows[columns[0]] = columns;
            }
            if (rows.Count != ExpectedPartitions.Length) { throw new InvalidDataException("固件清单分区数量不是 18"); }

            using (SHA256 sha256 = SHA256.Create())
            {
                foreach (string name in ExpectedPartitions)
                {
                    if (!rows.ContainsKey(name)) { throw new InvalidDataException("固件清单缺少：" + name); }
                    string image = Path.Combine(root, "partitions", name + ".img");
                    if (!File.Exists(image)) { throw new InvalidDataException("缺少镜像：" + name); }
                    FileInfo item = new FileInfo(image);
                    long expectedSize = Int64.Parse(rows[name][1], CultureInfo.InvariantCulture);
                    if (item.Length != expectedSize) { throw new InvalidDataException(name + " 镜像大小不匹配"); }
                    string actualHash;
                    using (FileStream stream = File.OpenRead(image))
                    {
                        actualHash = BitConverter.ToString(sha256.ComputeHash(stream)).Replace("-", "");
                    }
                    if (!actualHash.Equals(rows[name][2], StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException(name + " 镜像 SHA-256 不匹配");
                    }
                    output.WriteLine("通过：{0}，{1} 字节", name, item.Length);
                }
            }
            output.WriteLine("SELFTEST PASS：18 个镜像、脚本和 ADB 工具均通过离线检查。");
        }

        internal static int Run(string root, TextWriter output)
        {
            try { Validate(root, output); return 0; }
            catch (Exception exception) { output.WriteLine("SELFTEST FAIL：" + exception.Message); return 1; }
        }
    }

    internal static class ProcessRunner
    {
        internal static string Run(string fileName, string arguments, int timeoutMilliseconds)
        {
            ProcessStartInfo start = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using (Process process = new Process())
            using (ManualResetEvent stdoutClosed = new ManualResetEvent(false))
            using (ManualResetEvent stderrClosed = new ManualResetEvent(false))
            {
                StringBuilder stdout = new StringBuilder();
                StringBuilder stderr = new StringBuilder();
                process.StartInfo = start;
                process.OutputDataReceived += delegate(object sender, DataReceivedEventArgs eventArgs)
                {
                    if (eventArgs.Data == null) { stdoutClosed.Set(); } else { stdout.AppendLine(eventArgs.Data); }
                };
                process.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs eventArgs)
                {
                    if (eventArgs.Data == null) { stderrClosed.Set(); } else { stderr.AppendLine(eventArgs.Data); }
                };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                if (!process.WaitForExit(timeoutMilliseconds))
                {
                    try { process.Kill(); } catch { }
                    process.WaitForExit();
                    throw new TimeoutException("命令超时：" + fileName);
                }
                if (!stdoutClosed.WaitOne(5000) || !stderrClosed.WaitOne(5000))
                {
                    throw new IOException("命令结束后未能完整读取输出：" + fileName);
                }
                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException((stdout.ToString() + Environment.NewLine + stderr.ToString()).Trim());
                }
                return stdout.ToString() + Environment.NewLine + stderr.ToString();
            }
        }
    }

    internal static class DeviceDetector
    {
        private static readonly Regex DeviceLine = new Regex(
            @"^([^\s:]+)\s+device\s+.*product:full_k39tv1_64_bsp\s+model:B5\b",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);

        internal static DeviceInfo Detect(string packageRoot)
        {
            string adb = Path.Combine(packageRoot, "tools", "adb.exe");
            if (!File.Exists(adb)) { throw new FileNotFoundException("刷机包缺少 adb.exe", adb); }
            List<DeviceInfo> found = new List<DeviceInfo>();
            FindOnPort(adb, 5038, found);
            if (found.Count == 0) { FindOnPort(adb, 5037, found); }
            found = found.GroupBy(item => item.Serial).Select(group => group.First()).ToList();
            if (found.Count == 0)
            {
                throw new InvalidOperationException("没有检测到 USB D22。请确认驱动、USB 调试和数据线，并关闭其它 ADB/scrcpy 后重试。");
            }
            if (found.Count != 1) { throw new InvalidOperationException("检测到多台 USB D22。刷机时只能连接一台。"); }

            DeviceInfo info = found[0];
            info.Model = RunAdb(adb, info.AdbPort, info.Serial, "shell getprop ro.product.model").Trim();
            info.Build = RunAdb(adb, info.AdbPort, info.Serial, "shell getprop ro.build.display.id").Trim();
            info.IsRoot = RunAdb(adb, info.AdbPort, info.Serial, "shell id").Contains("uid=0(root)");
            string battery = RunAdb(adb, info.AdbPort, info.Serial, "shell dumpsys battery");
            Match level = Regex.Match(battery, @"(?m)^\s*level:\s*(\d+)");
            bool usb = Regex.IsMatch(battery, @"(?m)^\s*USB powered:\s*true");
            bool ac = Regex.IsMatch(battery, @"(?m)^\s*AC powered:\s*true");
            info.Battery = (level.Success ? level.Groups[1].Value + "%" : "未知") +
                (usb ? "，USB 供电" : (ac ? "，充电器供电" : "，未检测到外部供电"));
            return info;
        }

        private static void FindOnPort(string adb, int port, List<DeviceInfo> found)
        {
            string output;
            try { output = ProcessRunner.Run(adb, "-P " + port + " devices -l", 15000); }
            catch { return; }
            foreach (Match match in DeviceLine.Matches(output))
            {
                found.Add(new DeviceInfo { Serial = match.Groups[1].Value, AdbPort = port });
            }
        }

        private static string RunAdb(string adb, int port, string serial, string arguments)
        {
            return ProcessRunner.Run(adb, "-P " + port + " -s " + Quote(serial) + " " + arguments, 30000);
        }

        internal static string Quote(string value) { return "\"" + value.Replace("\"", "\\\"") + "\""; }
    }
}
