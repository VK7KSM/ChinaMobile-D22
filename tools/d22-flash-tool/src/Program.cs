using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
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
            // 线刷只使用 USB；在创建任何 ADB 子进程前关闭网络发现。
            Environment.SetEnvironmentVariable("ADB_MDNS", "0", EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable("ADB_MDNS_AUTO_CONNECT", "0", EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable("ADB_MDNS_OPENSCREEN", "0", EnvironmentVariableTarget.Process);

            if (args.Length >= 3 && args[0] == "--self-test")
            {
                using (StreamWriter writer = new StreamWriter(args[1], false, new UTF8Encoding(false)))
                {
                    return PackageValidator.Run(AppDomain.CurrentDomain.BaseDirectory, args[2], writer);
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

            if (args.Length >= 2 && args[0] == "--test-download-progress")
            {
                using (StreamWriter writer = new StreamWriter(args[1], false, new UTF8Encoding(false)))
                {
                    try
                    {
                        FirmwareManager.RunProgressParserTests(writer);
                        return 0;
                    }
                    catch (Exception exception)
                    {
                        writer.WriteLine("ARIA2 PROGRESS PARSER TEST FAIL\t" + exception);
                        return 1;
                    }
                }
            }

            if (args.Length >= 2 && args[0] == "--test-device-hash-parser")
            {
                using (StreamWriter writer = new StreamWriter(args[1], false, new UTF8Encoding(false)))
                {
                    try
                    {
                        DeviceDetector.RunPartitionHashParserTests(writer);
                        return 0;
                    }
                    catch (Exception exception)
                    {
                        writer.WriteLine("设备分区哈希解析测试失败：" + exception);
                        return 1;
                    }
                }
            }

            if (args.Length >= 2 && args[0] == "--device-read-only")
            {
                using (StreamWriter writer = new StreamWriter(args[1], false, new UTF8Encoding(false)))
                {
                    try
                    {
                        string expectedSerial = args.Length >= 3 ? args[2] : String.Empty;
                        DeviceInfo device = DeviceDetector.Detect(
                            AppDomain.CurrentDomain.BaseDirectory,
                            expectedSerial,
                            message => { writer.WriteLine(message); writer.Flush(); });
                        writer.WriteLine("检测到 USB D22：{0}，ADB 端口：{1}", device.Serial, device.AdbPort);
                        DeviceDetector.RunReadOnlyPreflight(
                            AppDomain.CurrentDomain.BaseDirectory,
                            device,
                            delegate(int percent, string message)
                            {
                                writer.WriteLine("{0}%\t{1}", percent, message);
                                writer.Flush();
                            });
                        writer.WriteLine("DEVICE READ-ONLY PASS");
                        return 0;
                    }
                    catch (Exception exception)
                    {
                        writer.WriteLine("DEVICE READ-ONLY FAIL\t" + exception);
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
        public string Fingerprint;
        public string Product;
        public string Battery;
        public bool IsRoot;
    }

    internal sealed class PartitionInfo
    {
        public string Name;
        public long Bytes;
        public string Sha256;
    }

    internal static class PackageValidator
    {
        internal static readonly string[] ExpectedPartitions = new string[]
        {
            "boot", "vendor", "system", "md1img", "md1dsp", "spmfw", "mcupmfw",
            "gz1", "gz2", "lk", "lk2", "loader_ext1", "loader_ext2", "logo",
            "odmdtbo", "tee1", "tee2", "recovery"
        };

        internal static readonly string[] BasePartitions = new string[]
        {
            "md1img", "md1dsp", "spmfw", "mcupmfw", "gz1", "gz2",
            "lk", "lk2", "loader_ext1", "loader_ext2", "logo", "odmdtbo", "tee1", "tee2"
        };

        internal static bool IsToolRoot(string root)
        {
            return !String.IsNullOrWhiteSpace(root) &&
                File.Exists(Path.Combine(root, "tools", "adb.exe")) &&
                File.Exists(Path.Combine(root, "tools", "AdbWinApi.dll")) &&
                File.Exists(Path.Combine(root, "tools", "AdbWinUsbApi.dll")) &&
                File.Exists(Path.Combine(root, "tools", "aria2c.exe")) &&
                File.Exists(Path.Combine(root, "tools", "aria2-COPYING.txt")) &&
                File.Exists(Path.Combine(root, "device-baseline.tsv"));
        }

        internal static void ValidateToolRoot(string root, TextWriter output)
        {
            if (!IsToolRoot(root)) { throw new InvalidDataException("D22 工具包不完整"); }
            string aria2 = ComputeSha256(Path.Combine(root, "tools", "aria2c.exe"));
            if (!aria2.Equals(BuildConstants.Aria2Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("高速下载组件 aria2c.exe 的 SHA-256 不匹配");
            }
            string baseline = ComputeSha256(Path.Combine(root, "device-baseline.tsv"));
            if (!baseline.Equals(BuildConstants.DeviceBaselineSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("D22 设备基准清单的 SHA-256 不匹配");
            }
            output.WriteLine("通过：ADB、高速下载组件和设备基准清单完整。");
        }

        internal static Dictionary<string, PartitionInfo> LoadDeviceBaseline(string toolRoot)
        {
            string path = Path.Combine(toolRoot, "device-baseline.tsv");
            if (!File.Exists(path)) { throw new FileNotFoundException("缺少 D22 设备基准清单", path); }
            if (!ComputeSha256(path).Equals(BuildConstants.DeviceBaselineSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("D22 设备基准清单已损坏或被修改");
            }
            return ParseManifest(File.ReadAllLines(path, Encoding.UTF8));
        }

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

            Dictionary<string, PartitionInfo> records = ParseManifest(
                File.ReadAllLines(Path.Combine(root, "固件清单.tsv"), Encoding.UTF8));
            Dictionary<string, string[]> rows = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, PartitionInfo> item in records)
            {
                rows[item.Key] = new string[]
                {
                    item.Value.Name,
                    item.Value.Bytes.ToString(CultureInfo.InvariantCulture),
                    item.Value.Sha256
                };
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

        private static Dictionary<string, PartitionInfo> ParseManifest(string[] lines)
        {
            Dictionary<string, PartitionInfo> rows =
                new Dictionary<string, PartitionInfo>(StringComparer.OrdinalIgnoreCase);
            for (int index = 1; index < lines.Length; index++)
            {
                if (String.IsNullOrWhiteSpace(lines[index])) { continue; }
                string[] columns = lines[index].Split('\t');
                if (columns.Length < 3) { throw new InvalidDataException("固件清单格式错误"); }
                for (int column = 0; column < columns.Length; column++)
                {
                    columns[column] = columns[column].Trim().Trim('"').TrimStart('\uFEFF');
                }
                long bytes;
                if (!Int64.TryParse(columns[1], NumberStyles.None, CultureInfo.InvariantCulture, out bytes))
                {
                    throw new InvalidDataException("固件清单分区长度无效：" + columns[0]);
                }
                rows[columns[0]] = new PartitionInfo
                {
                    Name = columns[0],
                    Bytes = bytes,
                    Sha256 = columns[2]
                };
            }
            if (rows.Count != ExpectedPartitions.Length)
            {
                throw new InvalidDataException("固件清单分区数量不是 18");
            }
            return rows;
        }

        private static string ComputeSha256(string path)
        {
            using (SHA256 sha256 = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                return BitConverter.ToString(sha256.ComputeHash(stream)).Replace("-", "");
            }
        }

        internal static int Run(string toolRoot, string packageRoot, TextWriter output)
        {
            try
            {
                ValidateToolRoot(toolRoot, output);
                Validate(packageRoot, output);
                return 0;
            }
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

    internal sealed class AdbTransport
    {
        public string Serial;
        public string State;
        public string Product;
        public string Model;

        public bool IsUsb { get { return !String.IsNullOrWhiteSpace(Serial) && !Serial.Contains(":"); } }
        public bool IsD22
        {
            get
            {
                return IsUsb && State == "device" && Product == "full_k39tv1_64_bsp" && Model == "B5";
            }
        }
    }

    internal sealed class AdbServerSnapshot
    {
        public int Port;
        public string Output;
        public readonly List<AdbTransport> Transports = new List<AdbTransport>();
        public int OnlineCount { get { return Transports.Count(item => item.State == "device"); } }
    }

    internal static class DeviceDetector
    {
        private const int DedicatedAdbPort = 5042;
        private static readonly HashSet<int> SafeRestartPorts = new HashSet<int>
        {
            5037, 5038, DedicatedAdbPort
        };
        private const string ExpectedFingerprint =
            "Ruiven/full_k39tv1_64_bsp/k39tv1_64_bsp:8.1.0/O11019/1568120768:user/dev-keys";
        private const string ExpectedProduct = "zn175_xrk_d22_63_128g16g_qvga_bom3_O1";
        private const string ByName = "/dev/block/platform/bootdevice/by-name";
        private static readonly Regex TransportLine = new Regex(
            @"(?m)^(?<serial>\S+)\s+(?<state>device|offline|unauthorized)\b(?<details>[^\r\n]*)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        internal static DeviceInfo Detect(string toolRoot, string expectedSerial, Action<string> report)
        {
            string adb = Path.Combine(toolRoot, "tools", "adb.exe");
            if (!File.Exists(adb)) { throw new FileNotFoundException("工具包缺少 adb.exe", adb); }

            DeviceInfo location = ResolveTransport(adb, expectedSerial, report);
            DeviceInfo info = Inspect(adb, location.AdbPort, location.Serial);
            if (!String.IsNullOrWhiteSpace(expectedSerial) &&
                !String.Equals(info.Serial, expectedSerial, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("重新连接后的 USB 设备不是此前检测的 D22，已停止操作。");
            }
            return info;
        }

        internal static void RunReadOnlyPreflight(
            string toolRoot,
            DeviceInfo device,
            Action<int, string> report)
        {
            if (device == null) { throw new InvalidOperationException("尚未检测 D22"); }
            string adb = Path.Combine(toolRoot, "tools", "adb.exe");
            Dictionary<string, PartitionInfo> baseline = PackageValidator.LoadDeviceBaseline(toolRoot);

            report(3, "正在确认 USB D22、构建指纹、root 和供电状态。");
            DeviceInfo current = Inspect(adb, device.AdbPort, device.Serial);
            if (!current.Fingerprint.Equals(ExpectedFingerprint, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("构建指纹不匹配，禁止刷机：" + current.Fingerprint);
            }
            if (!current.Product.Equals(ExpectedProduct, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("产品标识不匹配，禁止刷机：" + current.Product);
            }
            if (!current.IsRoot) { throw new InvalidOperationException("adb shell 不是 root，不能操作系统分区"); }

            string battery = RunAdb(adb, current.AdbPort, current.Serial, "shell dumpsys battery", 30000);
            Match levelMatch = Regex.Match(battery, @"(?m)^\s*level:\s*(\d+)");
            int level = levelMatch.Success
                ? Int32.Parse(levelMatch.Groups[1].Value, CultureInfo.InvariantCulture) : -1;
            bool powered = Regex.IsMatch(battery, @"(?m)^\s*(USB|AC) powered:\s*true");
            if (level >= 0 && level < 50 && !powered)
            {
                throw new InvalidOperationException("电量低于 50% 且未接电源，拒绝刷机");
            }

            for (int index = 0; index < PackageValidator.ExpectedPartitions.Length; ++index)
            {
                string name = PackageValidator.ExpectedPartitions[index];
                PartitionInfo expected;
                if (!baseline.TryGetValue(name, out expected))
                {
                    throw new InvalidDataException("设备基准清单缺少分区：" + name);
                }
                string actualText = RunShell(adb, current.AdbPort, current.Serial,
                    "blockdev --getsize64 " + ByName + "/" + name, 30000).Trim();
                long actual;
                if (!Int64.TryParse(actualText, NumberStyles.None, CultureInfo.InvariantCulture, out actual) ||
                    actual != expected.Bytes)
                {
                    throw new InvalidOperationException(name + " 分区大小与已验证基准不同");
                }
                int percent = 5 + ((index + 1) * 40 / PackageValidator.ExpectedPartitions.Length);
                report(percent, "只读核对分区尺寸：" + name);
            }

            report(50, "正在只读计算 14 个同构低层分区的 SHA-256。");
            string hashCommand = String.Join("; ", PackageValidator.BasePartitions.Select(
                name => "sha256sum " + ByName + "/" + name).ToArray());
            string hashes = RunShell(adb, current.AdbPort, current.Serial, hashCommand, 600000);
            Dictionary<string, string> actualHashes = ParsePartitionHashes(hashes);
            for (int index = 0; index < PackageValidator.BasePartitions.Length; ++index)
            {
                string name = PackageValidator.BasePartitions[index];
                string expected = baseline[name].Sha256.ToLowerInvariant();
                string actual;
                if (!actualHashes.TryGetValue(name, out actual))
                {
                    throw new InvalidOperationException(name + " 的 SHA-256 输出缺失，写入前停止");
                }
                if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(name + " 与已验证同构底座不同，写入前停止。实际：" + actual);
                }
                int percent = 50 + ((index + 1) * 50 / PackageValidator.BasePartitions.Length);
                report(percent, "低层分区哈希通过：" + name);
            }
            report(100, "设备只读检查通过：型号、root、供电、18 个分区尺寸和 14 个低层分区全部匹配。");
        }

        internal static Dictionary<string, string> ParsePartitionHashes(string output)
        {
            Dictionary<string, string> hashes =
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] lines = (output ?? String.Empty).Split(
                new string[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);
            Regex linePattern = new Regex(
                @"^\s*(?<hash>[0-9A-Fa-f]{64})\s+\*?(?<path>\S+)\s*$",
                RegexOptions.CultureInvariant);
            foreach (string line in lines)
            {
                Match match = linePattern.Match(line);
                if (!match.Success) { continue; }
                string path = match.Groups["path"].Value;
                string prefix = ByName + "/";
                if (!path.StartsWith(prefix, StringComparison.Ordinal)) { continue; }
                string name = path.Substring(prefix.Length);
                if (name.Length == 0 || name.Contains("/")) { continue; }
                if (hashes.ContainsKey(name))
                {
                    throw new InvalidDataException("设备返回重复的分区哈希：" + name);
                }
                hashes.Add(name, match.Groups["hash"].Value.ToLowerInvariant());
            }
            return hashes;
        }

        internal static void RunPartitionHashParserTests(TextWriter output)
        {
            string md1 = new string('a', 64);
            string tee2 = new string('f', 64);
            string lf = md1 + "  " + ByName + "/md1img\n" +
                tee2 + "  " + ByName + "/tee2\n";
            string crlf = lf.Replace("\n", "\r\n");
            foreach (string sample in new string[] { lf, crlf })
            {
                Dictionary<string, string> parsed = ParsePartitionHashes(sample);
                if (parsed.Count != 2 || parsed["md1img"] != md1 || parsed["tee2"] != tee2)
                {
                    throw new InvalidDataException("无法正确解析 sha256sum 输出");
                }
            }
            bool duplicateRejected = false;
            try { ParsePartitionHashes(lf + md1 + "  " + ByName + "/md1img\n"); }
            catch (InvalidDataException) { duplicateRejected = true; }
            if (!duplicateRejected) { throw new InvalidDataException("未拒绝重复分区哈希"); }
            output.WriteLine("通过：LF、CRLF 和重复记录拒绝测试。");
        }

        private static DeviceInfo ResolveTransport(string adb, string expectedSerial, Action<string> report)
        {
            List<AdbServerSnapshot> snapshots = ScanServers(adb);
            DeviceInfo found = FindOnlineD22(snapshots, expectedSerial);
            if (found != null) { return found; }

            bool reconnectAttempted = false;
            foreach (AdbServerSnapshot snapshot in snapshots)
            {
                List<AdbTransport> offline = snapshot.Transports.Where(item =>
                    item.IsUsb && item.State == "offline" &&
                    (String.IsNullOrWhiteSpace(expectedSerial) || item.Serial == expectedSerial)).ToList();
                if (offline.Count == 0) { continue; }
                reconnectAttempted = true;
                report("ADB 端口 " + snapshot.Port + " 存在离线 USB 传输，正在定向重连。");
                foreach (AdbTransport transport in offline)
                {
                    RunOptional(adb, "-P " + snapshot.Port + " -s " + Quote(transport.Serial) + " reconnect device", 15000);
                }
            }
            if (reconnectAttempted)
            {
                Thread.Sleep(1200);
                snapshots = ScanServers(adb);
                found = FindOnlineD22(snapshots, expectedSerial);
                if (found != null) { return found; }
            }

            List<AdbServerSnapshot> restartable = snapshots.Where(item =>
                SafeRestartPorts.Contains(item.Port) && item.OnlineCount == 0).ToList();
            foreach (AdbServerSnapshot snapshot in restartable)
            {
                report("ADB 端口 " + snapshot.Port + " 没有在线设备，正在清理旧服务占用。");
                RestartServer(adb, snapshot.Port);
            }
            if (restartable.Count > 0)
            {
                Thread.Sleep(1200);
                snapshots = ScanServers(adb);
                found = FindOnlineD22(snapshots, expectedSerial);
                if (found != null) { return found; }
            }

            if (snapshots.Count == 0)
            {
                report("正在启动 D22 工具专用 ADB 服务端口 " + DedicatedAdbPort + "。");
                ProcessRunner.Run(adb, "-P " + DedicatedAdbPort + " start-server", 20000);
                Thread.Sleep(1200);
                snapshots = ScanServers(adb);
                found = FindOnlineD22(snapshots, expectedSerial);
                if (found != null) { return found; }
            }

            List<AdbTransport> unauthorized = snapshots.SelectMany(item => item.Transports)
                .Where(item => item.IsUsb && item.State == "unauthorized").ToList();
            if (unauthorized.Count > 0)
            {
                throw new InvalidOperationException("检测到未授权的 USB ADB 设备，请在 D22 屏幕上允许 USB 调试后重试。");
            }

            string detail = String.Join("；", snapshots.Select(item =>
                item.Port + "=" + (item.Transports.Count == 0 ? "无设备" :
                    String.Join(",", item.Transports.Select(transport =>
                        transport.Serial + "/" + transport.State).ToArray()))).ToArray());
            throw new InvalidOperationException(
                "没有检测到 USB D22。已检查并修复可安全重启的旧 ADB 服务。" +
                (String.IsNullOrWhiteSpace(detail) ? String.Empty : " 当前状态：" + detail));
        }

        private static DeviceInfo FindOnlineD22(List<AdbServerSnapshot> snapshots, string expectedSerial)
        {
            List<DeviceInfo> found = new List<DeviceInfo>();
            foreach (AdbServerSnapshot snapshot in snapshots)
            {
                foreach (AdbTransport transport in snapshot.Transports.Where(item => item.IsD22))
                {
                    if (!String.IsNullOrWhiteSpace(expectedSerial) && transport.Serial != expectedSerial) { continue; }
                    found.Add(new DeviceInfo { Serial = transport.Serial, AdbPort = snapshot.Port });
                }
            }
            found = found.GroupBy(item => item.Serial).Select(group => group.First()).ToList();
            if (found.Count > 1) { throw new InvalidOperationException("检测到多台 USB D22。刷机时只能连接一台。"); }
            return found.Count == 1 ? found[0] : null;
        }

        private static List<AdbServerSnapshot> ScanServers(string adb)
        {
            List<int> ports = GetListeningAdbCandidatePorts();
            List<AdbServerSnapshot> snapshots = new List<AdbServerSnapshot>();
            foreach (int port in ports)
            {
                string output;
                try { output = ProcessRunner.Run(adb, "-P " + port + " devices -l", 5000); }
                catch { continue; }
                AdbServerSnapshot snapshot = new AdbServerSnapshot { Port = port, Output = output };
                foreach (Match match in TransportLine.Matches(output))
                {
                    string details = match.Groups["details"].Value;
                    Match product = Regex.Match(details, @"\bproduct:(\S+)");
                    Match model = Regex.Match(details, @"\bmodel:(\S+)");
                    snapshot.Transports.Add(new AdbTransport
                    {
                        Serial = match.Groups["serial"].Value,
                        State = match.Groups["state"].Value,
                        Product = product.Success ? product.Groups[1].Value : String.Empty,
                        Model = model.Success ? model.Groups[1].Value : String.Empty
                    });
                }
                snapshots.Add(snapshot);
            }
            return snapshots;
        }

        private static List<int> GetListeningAdbCandidatePorts()
        {
            HashSet<int> ports = new HashSet<int>();
            try
            {
                foreach (IPEndPoint endpoint in IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners())
                {
                    if (endpoint.Port >= 5037 && endpoint.Port <= 5099 &&
                        (IPAddress.IsLoopback(endpoint.Address) || endpoint.Address.Equals(IPAddress.Any) ||
                         endpoint.Address.Equals(IPAddress.IPv6Any)))
                    {
                        ports.Add(endpoint.Port);
                    }
                }
            }
            catch { }
            return ports.OrderBy(PortPriority).ThenBy(port => port).ToList();
        }

        private static int PortPriority(int port)
        {
            if (port == 5038) { return 0; }
            if (port == 5037) { return 1; }
            if (port == 5041) { return 2; }
            if (port == DedicatedAdbPort) { return 3; }
            return 4;
        }

        private static void RestartServer(string adb, int port)
        {
            RunOptional(adb, "-P " + port + " kill-server", 15000);
            Thread.Sleep(350);
            ProcessRunner.Run(adb, "-P " + port + " start-server", 20000);
        }

        private static DeviceInfo Inspect(string adb, int port, string serial)
        {
            if (String.IsNullOrWhiteSpace(serial) || serial.Contains(":"))
            {
                throw new InvalidOperationException("拒绝无线 ADB；D22 刷机只允许 USB 连接");
            }
            string state = RunAdb(adb, port, serial, "get-state", 15000).Trim();
            if (state != "device") { throw new InvalidOperationException("ADB 状态不是 device：" + state); }

            DeviceInfo info = new DeviceInfo
            {
                Serial = serial,
                AdbPort = port,
                Model = RunAdb(adb, port, serial, "shell getprop ro.product.model", 30000).Trim(),
                Build = RunAdb(adb, port, serial, "shell getprop ro.build.display.id", 30000).Trim(),
                Fingerprint = RunAdb(adb, port, serial, "shell getprop ro.build.fingerprint", 30000).Trim(),
                Product = RunAdb(adb, port, serial, "shell getprop ro.custom.build.product", 30000).Trim()
            };
            if (info.Model != "B5") { throw new InvalidOperationException("USB 设备不是 D22：" + info.Model); }
            info.IsRoot = RunAdb(adb, port, serial, "shell id", 30000).Contains("uid=0(root)");
            string battery = RunAdb(adb, port, serial, "shell dumpsys battery", 30000);
            Match level = Regex.Match(battery, @"(?m)^\s*level:\s*(\d+)");
            bool usb = Regex.IsMatch(battery, @"(?m)^\s*USB powered:\s*true");
            bool ac = Regex.IsMatch(battery, @"(?m)^\s*AC powered:\s*true");
            info.Battery = (level.Success ? level.Groups[1].Value + "%" : "未知") +
                (usb ? "，USB 供电" : (ac ? "，充电器供电" : "，未检测到外部供电"));
            return info;
        }

        private static string RunShell(string adb, int port, string serial, string command, int timeout)
        {
            return RunAdb(adb, port, serial, "shell " + Quote(command), timeout);
        }

        private static string RunAdb(string adb, int port, string serial, string arguments, int timeout)
        {
            return ProcessRunner.Run(adb,
                "-P " + port + " -s " + Quote(serial) + " " + arguments, timeout);
        }

        private static string RunOptional(string adb, string arguments, int timeout)
        {
            try { return ProcessRunner.Run(adb, arguments, timeout); }
            catch (Exception exception) { return "可忽略的 ADB 恢复结果：" + exception.Message; }
        }

        internal static string Quote(string value) { return "\"" + value.Replace("\"", "\\\"") + "\""; }
    }
}
