using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace D22FlashTool
{
    internal sealed class MainForm : Form
    {
        private readonly string toolRoot;
        private readonly string backupRoot;
        private readonly Label statusLabel;
        private readonly Panel statusMark;
        private readonly Label packageValue;
        private readonly Label packagePathValue;
        private readonly Label deviceValue;
        private readonly Label buildValue;
        private readonly Label powerValue;
        private readonly Button selectPackageButton;
        private readonly Button downloadPackageButton;
        private readonly Button detectButton;
        private readonly Button preflightButton;
        private readonly Button backupButton;
        private readonly Button selectBackupButton;
        private readonly Button restoreButton;
        private readonly Button flashButton;
        private readonly Button openBackupsButton;
        private readonly CheckBox backupCheck;
        private readonly CheckBox eraseCheck;
        private readonly Label selectedBackupValue;
        private readonly ProgressBar progress;
        private readonly TextBox log;
        private FirmwareSelection firmware;
        private DeviceInfo device;
        private Process runningProcess;
        private bool packageBusy;
        private bool preflightPassed;
        private bool writingPartitions;
        private string currentOperation;
        private string selectedBackupPath;
        private int lastPackageLogPercent = -10;

        internal MainForm()
        {
            toolRoot = AppDomain.CurrentDomain.BaseDirectory;
            backupRoot = Path.Combine(toolRoot, "D22_BACKUPS");
            Text = "中国移动“和对讲”D22 线刷工具";
            Icon = SystemIcons.Shield;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(900, 700);
            ClientSize = new Size(1000, 812);
            BackColor = Color.FromArgb(246, 248, 250);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            Panel header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.White };
            Controls.Add(header);
            PictureBox logo = new PictureBox
            {
                Image = SystemIcons.Shield.ToBitmap(),
                SizeMode = PictureBoxSizeMode.StretchImage
            };
            logo.SetBounds(22, 19, 38, 38);
            header.Controls.Add(logo);
            Label title = new Label
            {
                Text = "中国移动“和对讲”D22 线刷工具",
                Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(72, 14)
            };
            header.Controls.Add(title);
            Label subtitle = new Label
            {
                Text = "手动选择固件 · USB ADB · 系统备份与恢复 · 写后校验",
                ForeColor = Color.FromArgb(71, 84, 103),
                AutoSize = true,
                Location = new Point(74, 48)
            };
            header.Controls.Add(subtitle);

            statusMark = new Panel();
            statusMark.SetBounds(24, 98, 8, 22);
            Controls.Add(statusMark);
            statusLabel = new Label
            {
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                Text = "第一步：请选择刷机包，或点击从 GitHub 下载。",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            statusLabel.SetBounds(42, 97, 930, 26);
            Controls.Add(statusLabel);

            Panel packagePanel = CreateInfoPanel(20, 132, 960, 68);
            Controls.Add(packagePanel);
            AddInfoRow(packagePanel, "刷机包", 14, out packageValue);
            AddInfoRow(packagePanel, "位置", 42, out packagePathValue);
            packageValue.Text = "尚未选择";
            packagePathValue.Text = "工具不会自动搜索固件";

            selectPackageButton = CreateButton("选择刷机包", SystemIcons.Application.ToBitmap(), 20, 212, 150);
            selectPackageButton.Click += async delegate { await SelectPackageAsync(); };
            Controls.Add(selectPackageButton);
            downloadPackageButton = CreateButton("从 GitHub 下载", SystemIcons.Information.ToBitmap(), 182, 212, 178);
            downloadPackageButton.Click += async delegate { await DownloadPackageAsync(); };
            Controls.Add(downloadPackageButton);

            Panel devicePanel = CreateInfoPanel(20, 260, 960, 76);
            Controls.Add(devicePanel);
            AddInfoRow(devicePanel, "设备", 14, out deviceValue);
            AddInfoRow(devicePanel, "版本", 38, out buildValue);
            AddInfoRow(devicePanel, "电源", 62, out powerValue);

            detectButton = CreateButton("检测 D22", SystemIcons.Information.ToBitmap(), 20, 348, 104);
            detectButton.Click += async delegate { await DetectAsync(); };
            Controls.Add(detectButton);
            preflightButton = CreateButton("只读检查", SystemIcons.Shield.ToBitmap(), 134, 348, 104);
            preflightButton.Click += delegate { StartPreflight(); };
            Controls.Add(preflightButton);
            backupButton = CreateButton("备份系统", SystemIcons.Application.ToBitmap(), 248, 348, 112);
            backupButton.Click += delegate { StartBackup(); };
            Controls.Add(backupButton);
            selectBackupButton = CreateButton("选择已有备份", SystemIcons.Application.ToBitmap(), 370, 348, 136);
            selectBackupButton.Click += delegate { ChooseExistingBackup(); };
            Controls.Add(selectBackupButton);
            restoreButton = CreateButton("恢复备份", SystemIcons.Application.ToBitmap(), 516, 348, 112);
            restoreButton.Click += delegate { ChooseAndStartRestore(); };
            Controls.Add(restoreButton);
            flashButton = CreateButton("开始刷机", SystemIcons.Warning.ToBitmap(), 638, 348, 112);
            flashButton.BackColor = Color.FromArgb(180, 35, 24);
            flashButton.ForeColor = Color.White;
            flashButton.FlatAppearance.BorderColor = Color.FromArgb(180, 35, 24);
            flashButton.Click += delegate { StartFlash(); };
            Controls.Add(flashButton);
            openBackupsButton = CreateButton("打开备份目录", SystemIcons.Application.ToBitmap(), 760, 348, 150);
            openBackupsButton.Click += delegate { OpenBackups(); };
            Controls.Add(openBackupsButton);

            selectedBackupValue = new Label
            {
                Text = "已有备份：未选择",
                ForeColor = Color.FromArgb(71, 84, 103),
                AutoEllipsis = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            selectedBackupValue.SetBounds(22, 390, 930, 22);
            Controls.Add(selectedBackupValue);

            backupCheck = new CheckBox
            {
                Text = "刷机前创建本机恢复备份（推荐，默认勾选，可取消）",
                Checked = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            backupCheck.SetBounds(22, 414, 930, 26);
            backupCheck.CheckedChanged += delegate
            {
                if (backupCheck.Checked && selectedBackupPath != null)
                {
                    selectedBackupPath = null;
                    selectedBackupValue.Text = "已有备份：未选择";
                }
                UpdateControls();
            };
            Controls.Add(backupCheck);

            eraseCheck = new CheckBox
            {
                Text = "我已确认：刷机会清空这台 D22 的账号、应用数据、通信录、短信、Wi-Fi 和 SIP 配置",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            eraseCheck.SetBounds(22, 442, 930, 28);
            eraseCheck.CheckedChanged += delegate { UpdateControls(); };
            Controls.Add(eraseCheck);

            progress = new ProgressBar
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Minimum = 0,
                Maximum = 100,
                Style = ProgressBarStyle.Continuous
            };
            progress.SetBounds(22, 478, 956, 18);
            Controls.Add(progress);

            Label logTitle = new Label
            {
                Text = "运行日志",
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 508)
            };
            Controls.Add(logTitle);
            log = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(17, 24, 39),
                ForeColor = Color.FromArgb(229, 231, 235),
                Font = new Font("Consolas", 9F),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            log.SetBounds(20, 534, 960, 236);
            Controls.Add(log);
            Label footer = new Label
            {
                Text = "写入阶段请勿拔线、断电、关闭窗口或让电脑休眠。系统备份不包含 userdata。",
                ForeColor = Color.FromArgb(180, 35, 24),
                AutoSize = true,
                Location = new Point(22, 786),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            Controls.Add(footer);

            FormClosing += OnFormClosing;
            SetStatus("第一步：请选择刷机包，或点击从 GitHub 下载。", Color.FromArgb(102, 112, 133));
            ResetDevice();
            UpdateControls();
        }

        private Panel CreateInfoPanel(int x, int y, int width, int height)
        {
            Panel panel = new Panel
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            panel.SetBounds(x, y, width, height);
            return panel;
        }

        private void AddInfoRow(Panel parent, string name, int y, out Label value)
        {
            Label key = new Label { Text = name, ForeColor = Color.FromArgb(71, 84, 103) };
            key.SetBounds(14, y - 10, 58, 21);
            parent.Controls.Add(key);
            value = new Label { Text = "-", Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, AutoEllipsis = true };
            value.SetBounds(78, y - 10, parent.Width - 94, 21);
            parent.Controls.Add(value);
        }

        private Button CreateButton(string text, Image image, int x, int y, int width)
        {
            Button button = new Button
            {
                Text = text,
                Image = new Bitmap(image, new Size(16, 16)),
                TextImageRelation = TextImageRelation.ImageBeforeText,
                ImageAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(208, 213, 221);
            button.SetBounds(x, y, width, 36);
            return button;
        }

        private async Task SelectPackageAsync()
        {
            if (IsBusy()) { return; }
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择 D22 官方刷机包";
                dialog.Filter = "D22 刷机包 (*.tar.gz)|*.tar.gz";
                dialog.Multiselect = false;
                dialog.CheckFileExists = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) { return; }
                await LoadFirmwareAsync(delegate { return FirmwareManager.SelectArchiveAsync(dialog.FileName, toolRoot, ReportPackageProgress); });
            }
        }

        private async Task DownloadPackageAsync()
        {
            if (IsBusy()) { return; }
            await LoadFirmwareAsync(delegate { return FirmwareManager.DownloadAsync(toolRoot, ReportPackageProgress); });
        }

        private async Task LoadFirmwareAsync(Func<Task<FirmwareSelection>> loader)
        {
            packageBusy = true;
            firmware = null;
            ResetDevice();
            progress.Value = 0;
            lastPackageLogPercent = -10;
            UpdateControls();
            try
            {
                firmware = await loader();
                packageValue.Text = Path.GetFileName(firmware.ArchivePath) + " · SHA-256 " + firmware.Sha256.Substring(0, 16) + "…";
                packagePathValue.Text = firmware.ArchivePath;
                AppendLog("刷机包已由用户明确选择并通过双重校验：" + firmware.ArchivePath);
                SetStatus("刷机包已就绪。下一步：点击“检测 D22”。", Color.FromArgb(2, 122, 72));
                progress.Value = 100;
            }
            catch (Exception exception)
            {
                packageValue.Text = "加载失败";
                packagePathValue.Text = "-";
                SetStatus(exception.Message, Color.FromArgb(180, 35, 24));
                AppendLog("刷机包加载失败：" + exception.Message);
            }
            finally
            {
                packageBusy = false;
                UpdateControls();
            }
        }

        private void ReportPackageProgress(int percent, string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate { ReportPackageProgress(percent, text); });
                return;
            }
            progress.Value = Math.Max(0, Math.Min(100, percent));
            SetStatus(text, Color.FromArgb(23, 92, 211));
            if (percent == 0 || percent == 100 || percent >= lastPackageLogPercent + 10)
            {
                lastPackageLogPercent = percent;
                AppendLog(text);
            }
        }

        private async Task DetectAsync()
        {
            if (firmware == null || IsBusy()) { return; }
            ResetDevice();
            packageBusy = true;
            UpdateControls();
            SetStatus("正在检测唯一一台 USB D22。", Color.FromArgb(23, 92, 211));
            AppendLog("开始检测 USB ADB 设备。");
            try
            {
                device = await Task.Run(delegate { return DeviceDetector.Detect(firmware.PackageRoot); });
                deviceValue.Text = device.Model + " · USB 序列号 " + MaskSerial(device.Serial) + " · ADB 端口 " + device.AdbPort;
                buildValue.Text = device.Build;
                powerValue.Text = device.Battery + (device.IsRoot ? " · root ADB" : " · 非 root ADB");
                if (!device.IsRoot) { throw new InvalidOperationException("设备已连接，但 adb shell 不是 root，不能操作系统分区。"); }
                SetStatus("USB D22 已识别。下一步：点击“只读检查”。", Color.FromArgb(2, 122, 72));
                AppendLog("设备识别完成：" + device.Model + "，ADB 端口 " + device.AdbPort + "。");
            }
            catch (Exception exception)
            {
                ResetDevice();
                SetStatus(exception.Message, Color.FromArgb(180, 35, 24));
                AppendLog("设备检测失败：" + exception.Message);
            }
            finally
            {
                packageBusy = false;
                UpdateControls();
            }
        }

        private void StartPreflight()
        {
            if (device == null || firmware == null || IsBusy()) { return; }
            preflightPassed = false;
            eraseCheck.Checked = false;
            progress.Value = 0;
            currentOperation = "只读检查";
            SetStatus("正在校验固件、设备型号和低层分区。", Color.FromArgb(23, 92, 211));
            AppendLog("启动只读准入检查。");
            StartPowerShell(Path.Combine(firmware.PackageRoot, "flash_d22_full.ps1"), CommonArguments() + " -PreflightOnly");
        }

        private void StartBackup()
        {
            if (device == null || firmware == null || IsBusy()) { return; }
            progress.Value = 0;
            currentOperation = "系统备份";
            SetStatus("正在备份 boot、system 和 vendor。", Color.FromArgb(23, 92, 211));
            AppendLog("启动手动系统备份；不包含 userdata。");
            StartPowerShell(Path.Combine(firmware.PackageRoot, "backup_d22_system.ps1"),
                CommonArguments() + " -BackupBase " + DeviceDetector.Quote(backupRoot) + " -Reason manual");
        }

        private void ChooseExistingBackup()
        {
            if (IsBusy()) { return; }
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择包含backup-status.txt、backup-manifest.tsv、images和rescue-card的D22本机备份";
                dialog.SelectedPath = Directory.Exists(backupRoot) ? backupRoot : toolRoot;
                if (dialog.ShowDialog(this) != DialogResult.OK) { return; }
                string root = dialog.SelectedPath;
                string[] required = new string[]
                {
                    "backup-status.txt", "backup-info.txt", "backup-manifest.tsv",
                    Path.Combine("images", "boot.img"), Path.Combine("images", "vendor.img"), Path.Combine("images", "system.img"),
                    Path.Combine("private", "recovery-patched.img"),
                    Path.Combine("rescue-card", "D22_RESCUE_MANIFEST.txt"), Path.Combine("rescue-card", "D22_RESCUE_TEST.zip"),
                    Path.Combine("rescue-card", "D22_RESCUE_UPDATE.zip"), Path.Combine("rescue-card", "SHA256SUMS.txt")
                };
                foreach (string relative in required)
                {
                    if (!File.Exists(Path.Combine(root, relative)))
                    {
                        MessageBox.Show("所选目录不是完整的D22本机备份，缺少：" + relative,
                            "备份不完整", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
                selectedBackupPath = root;
                selectedBackupValue.Text = "已有备份：" + root;
                backupCheck.Checked = false;
                AppendLog("已选择已有本机备份，刷机后端仍会再次核对设备绑定和全部哈希。");
                UpdateControls();
            }
        }

        private void ChooseAndStartRestore()
        {
            if (device == null || firmware == null || IsBusy()) { return; }
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择包含backup-manifest.tsv和images目录的D22本机备份";
                dialog.SelectedPath = Directory.Exists(backupRoot) ? backupRoot : toolRoot;
                if (dialog.ShowDialog(this) != DialogResult.OK) { return; }
                DialogResult answer = MessageBox.Show(
                    "恢复前会先制作当前系统的保险备份，然后写入所选boot/system/vendor，并清空userdata。\r\n\r\n" +
                    "备份目录：" + dialog.SelectedPath + "\r\n\r\n确认开始恢复吗？",
                    "确认恢复系统备份", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes) { return; }
                StartRestore(dialog.SelectedPath);
            }
        }

        private void StartRestore(string selectedBackup)
        {
            progress.Value = 0;
            writingPartitions = false;
            currentOperation = "恢复备份";
            SetStatus("系统恢复已开始，请勿拔线或关闭电脑。", Color.FromArgb(180, 35, 24));
            AppendLog("用户确认恢复系统备份并清空 userdata。");
            StartPowerShell(Path.Combine(firmware.PackageRoot, "restore_d22_from_backup.ps1"),
                CommonArguments() + " -BackupPath " + DeviceDetector.Quote(selectedBackup) +
                " -InsuranceBackupBase " + DeviceDetector.Quote(backupRoot) + " -WipeData");
        }

        private void StartFlash()
        {
            if (device == null || firmware == null || !preflightPassed || !eraseCheck.Checked || IsBusy()) { return; }
            string backupMode = backupCheck.Checked
                ? "将先创建新的本机恢复备份和TF卡恢复目录。"
                : (selectedBackupPath != null
                    ? "将复用已选择的本机备份，后端会核对设备绑定和全部哈希。"
                    : "你已取消备份，本次刷机不会创建可供救援的本机恢复目录。");
            DialogResult answer = MessageBox.Show(
                "目标设备：" + device.Model + " / " + MaskSerial(device.Serial) + "\r\n\r\n" +
                backupMode + "\r\n刷机将覆盖系统并清空userdata。\r\n" +
                "确认使用 USB 对这台设备开始刷机吗？",
                "确认开始刷机", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) { return; }
            progress.Value = 0;
            writingPartitions = false;
            currentOperation = "完整刷机";
            SetStatus("完整刷机已开始，请勿拔线或关闭电脑。", Color.FromArgb(180, 35, 24));
            AppendLog("用户确认清空数据，启动完整刷机。" + backupMode);
            string backupArguments;
            if (backupCheck.Checked)
            {
                backupArguments = " -BackupBase " + DeviceDetector.Quote(backupRoot);
            }
            else if (selectedBackupPath != null)
            {
                backupArguments = " -ExistingBackupRoot " + DeviceDetector.Quote(selectedBackupPath);
            }
            else
            {
                backupArguments = " -SkipBackup";
            }
            StartPowerShell(Path.Combine(firmware.PackageRoot, "flash_d22_full.ps1"),
                CommonArguments() + backupArguments);
        }

        private string CommonArguments()
        {
            return "-Serial " + DeviceDetector.Quote(device.Serial) + " -AdbPort " + device.AdbPort;
        }

        private void StartPowerShell(string script, string arguments)
        {
            if (!File.Exists(script))
            {
                SetStatus("缺少脚本：" + Path.GetFileName(script), Color.FromArgb(180, 35, 24));
                return;
            }
            ProcessStartInfo start = new ProcessStartInfo();
            start.FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe");
            if (!File.Exists(start.FileName)) { start.FileName = "powershell.exe"; }
            start.Arguments = "-NoProfile -ExecutionPolicy Bypass -File " + DeviceDetector.Quote(script) + " " + arguments;
            start.WorkingDirectory = firmware.PackageRoot;
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            start.RedirectStandardOutput = true;
            start.RedirectStandardError = true;
            start.StandardOutputEncoding = Encoding.UTF8;
            start.StandardErrorEncoding = Encoding.UTF8;
            runningProcess = new Process { StartInfo = start, EnableRaisingEvents = true };
            runningProcess.OutputDataReceived += delegate(object sender, DataReceivedEventArgs eventArgs) { ReceiveLine(eventArgs.Data); };
            runningProcess.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs eventArgs) { ReceiveLine(eventArgs.Data); };
            runningProcess.Exited += delegate(object sender, EventArgs eventArgs)
            {
                Process completedProcess = (Process)sender;
                completedProcess.WaitForExit();
                int exitCode = completedProcess.ExitCode;
                BeginInvoke((MethodInvoker)delegate { ProcessFinished(exitCode); });
            };
            try
            {
                runningProcess.Start();
                runningProcess.BeginOutputReadLine();
                runningProcess.BeginErrorReadLine();
                UpdateControls();
            }
            catch (Exception exception)
            {
                AppendLog("无法启动 PowerShell：" + exception.Message);
                SetStatus("无法启动操作后端。", Color.FromArgb(180, 35, 24));
                runningProcess.Dispose();
                runningProcess = null;
                UpdateControls();
            }
        }

        private void ReceiveLine(string line)
        {
            if (String.IsNullOrWhiteSpace(line)) { return; }
            BeginInvoke((MethodInvoker)delegate
            {
                AppendLog(line);
                Match step = Regex.Match(line, @"\[(\d+)/(\d+)\]");
                if (step.Success)
                {
                    int number = Int32.Parse(step.Groups[1].Value, CultureInfo.InvariantCulture);
                    int total = Int32.Parse(step.Groups[2].Value, CultureInfo.InvariantCulture);
                    progress.Value = total == 0 ? 0 : Math.Min(100, number * 100 / total);
                    if ((currentOperation == "完整刷机" || currentOperation == "恢复备份") && progress.Value >= 65)
                    {
                        writingPartitions = true;
                    }
                }
                if (line.Contains("只读准入检查通过")) { preflightPassed = true; }
                if (line.StartsWith("D22_BACKUP_COMPLETE:", StringComparison.Ordinal))
                {
                    selectedBackupPath = line.Substring("D22_BACKUP_COMPLETE:".Length).Trim();
                    selectedBackupValue.Text = "已有备份：" + selectedBackupPath;
                    backupCheck.Checked = false;
                }
            });
        }

        private void ProcessFinished(int exitCode)
        {
            string completedOperation = currentOperation;
            if (runningProcess != null) { runningProcess.Dispose(); runningProcess = null; }
            writingPartitions = false;
            if (exitCode == 0 && completedOperation == "只读检查" && preflightPassed)
            {
                progress.Value = 100;
                SetStatus("只读准入检查通过，可以备份、恢复或开始刷机。", Color.FromArgb(2, 122, 72));
                AppendLog("只读准入检查通过。");
            }
            else if (exitCode == 0)
            {
                progress.Value = 100;
                SetStatus(completedOperation + "已完成。", Color.FromArgb(2, 122, 72));
                AppendLog(completedOperation + "成功完成。备份目录：" + backupRoot);
                if (completedOperation == "完整刷机" || completedOperation == "恢复备份")
                {
                    preflightPassed = false;
                    eraseCheck.Checked = false;
                    device = null;
                    deviceValue.Text = "操作完成后请重新检测";
                    buildValue.Text = "-";
                    powerValue.Text = "-";
                }
            }
            else
            {
                SetStatus(completedOperation + "失败，请保留窗口和日志，不要盲目重试。", Color.FromArgb(180, 35, 24));
                AppendLog(completedOperation + "退出码：" + exitCode);
                if ((completedOperation == "完整刷机" || completedOperation == "恢复备份") && progress.Value >= 65)
                {
                    MessageBox.Show("失败发生在分区写入阶段或之后。请勿断电，先根据日志和D22_BACKUPS目录判断恢复路径。",
                        "操作未完成", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            UpdateControls();
        }

        private void OpenBackups()
        {
            Directory.CreateDirectory(backupRoot);
            try { Process.Start("explorer.exe", DeviceDetector.Quote(backupRoot)); }
            catch (Exception exception) { MessageBox.Show(exception.Message, "无法打开备份目录", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ResetDevice()
        {
            device = null;
            preflightPassed = false;
            eraseCheck.Checked = false;
            deviceValue.Text = "未检测";
            buildValue.Text = "-";
            powerValue.Text = "-";
        }

        private void UpdateControls()
        {
            bool busy = IsBusy();
            selectPackageButton.Enabled = !busy;
            downloadPackageButton.Enabled = !busy;
            detectButton.Enabled = !busy && firmware != null;
            preflightButton.Enabled = !busy && device != null;
            backupButton.Enabled = !busy && device != null;
            selectBackupButton.Enabled = !busy;
            restoreButton.Enabled = !busy && device != null;
            openBackupsButton.Enabled = !busy;
            eraseCheck.Enabled = !busy && preflightPassed;
            backupCheck.Enabled = !busy;
            flashButton.Enabled = !busy && device != null && preflightPassed && eraseCheck.Checked;
        }

        private bool IsBusy() { return packageBusy || (runningProcess != null && !runningProcess.HasExited); }

        private void SetStatus(string text, Color color)
        {
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
            statusMark.BackColor = color;
        }

        private void AppendLog(string line)
        {
            log.AppendText(DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + line + Environment.NewLine);
        }

        private static string MaskSerial(string serial)
        {
            if (String.IsNullOrEmpty(serial) || serial.Length <= 4) { return "****"; }
            return new string('*', Math.Min(8, serial.Length - 4)) + serial.Substring(serial.Length - 4);
        }

        private void OnFormClosing(object sender, FormClosingEventArgs eventArgs)
        {
            if (!IsBusy()) { return; }
            eventArgs.Cancel = true;
            MessageBox.Show(
                writingPartitions ? "正在写入或校验分区，禁止关闭窗口。" : "当前操作尚未结束，请等待完成。",
                "操作进行中", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
