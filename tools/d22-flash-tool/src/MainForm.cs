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
        private readonly Label packagePathValue;
        private readonly Label adbValue;
        private readonly Label deviceValue;
        private readonly Label buildValue;
        private readonly Label powerValue;
        private readonly Button selectPackageButton;
        private readonly Button githubDownloadButton;
        private readonly Button cloudflareDownloadButton;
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
        private bool toolReady;
        private bool preflightPassed;
        private bool writingPartitions;
        private string currentOperation;
        private string selectedBackupPath;
        private int lastPackageLogPercent = -10;

        internal MainForm()
        {
            toolRoot = AppDomain.CurrentDomain.BaseDirectory;
            backupRoot = Path.Combine(toolRoot, "D22_BACKUPS");
            Text = "中国移动“和对讲”D22 线刷与备份工具 v4.6.0";
            Icon = LoadBrandIcon();
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(900, 760);
            ClientSize = new Size(1000, 870);
            BackColor = Color.FromArgb(246, 248, 250);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            AutoScaleMode = AutoScaleMode.Dpi;

            Panel header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.White };
            Controls.Add(header);
            PictureBox logo = new PictureBox
            {
                Image = LoadBrandImage(),
                SizeMode = PictureBoxSizeMode.Zoom
            };
            logo.SetBounds(18, 13, 50, 50);
            header.Controls.Add(logo);

            LinkLabel title = new LinkLabel
            {
                Text = "中国移动“和对讲”D22 线刷与备份工具 v4.6.0",
                Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold),
                ForeColor = Color.Black,
                LinkColor = Color.FromArgb(23, 92, 211),
                ActiveLinkColor = Color.FromArgb(180, 35, 24),
                VisitedLinkColor = Color.FromArgb(23, 92, 211),
                LinkBehavior = LinkBehavior.HoverUnderline,
                AutoSize = true,
                Location = new Point(78, 14)
            };
            int versionLinkStart = title.Text.LastIndexOf("v4.6.0", StringComparison.Ordinal);
            title.Links.Add(versionLinkStart, "v4.6.0".Length,
                "https://github.com/VK7KSM/ChinaMobile-D22");
            title.LinkClicked += OpenLink;
            header.Controls.Add(title);

            LinkLabel subtitle = new LinkLabel
            {
                Text = "作者：VK7KSM  电台精灵官网：https://www.elfradio.net",
                ForeColor = Color.FromArgb(71, 84, 103),
                LinkColor = Color.FromArgb(23, 92, 211),
                ActiveLinkColor = Color.FromArgb(180, 35, 24),
                VisitedLinkColor = Color.FromArgb(23, 92, 211),
                LinkBehavior = LinkBehavior.HoverUnderline,
                AutoSize = true,
                Location = new Point(80, 48)
            };
            int authorLinkStart = subtitle.Text.IndexOf("VK7KSM", StringComparison.Ordinal);
            int websiteLinkStart = subtitle.Text.IndexOf("https://www.elfradio.net", StringComparison.Ordinal);
            subtitle.Links.Add(authorLinkStart, "VK7KSM".Length, "https://github.com/VK7KSM");
            subtitle.Links.Add(websiteLinkStart, "https://www.elfradio.net".Length,
                "https://www.elfradio.net");
            subtitle.LinkClicked += OpenLink;
            header.Controls.Add(subtitle);

            statusMark = new Panel();
            statusMark.SetBounds(24, 98, 8, 22);
            Controls.Add(statusMark);
            statusLabel = new Label
            {
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            statusLabel.SetBounds(42, 97, 930, 26);
            Controls.Add(statusLabel);

            selectPackageButton = CreateButton("选择刷机包", "\uE8E5", Color.FromArgb(23, 92, 211), 20, 132, 150);
            selectPackageButton.Click += async delegate { await SelectPackageAsync(); };
            Controls.Add(selectPackageButton);
            githubDownloadButton = CreateButton("GitHub高速下载", "\uE896", Color.FromArgb(23, 92, 211), 182, 132, 178);
            githubDownloadButton.Click += async delegate { await DownloadPackageAsync(FirmwareDownloadSource.GitHub); };
            Controls.Add(githubDownloadButton);
            cloudflareDownloadButton = CreateButton("Cloudflare高速下载", "\uE896", Color.FromArgb(210, 87, 24), 372, 132, 202);
            cloudflareDownloadButton.Click += async delegate { await DownloadPackageAsync(FirmwareDownloadSource.Cloudflare); };
            Controls.Add(cloudflareDownloadButton);

            Label packagePathName = new Label { Text = "刷机包位置", TextAlign = ContentAlignment.MiddleLeft };
            packagePathName.SetBounds(20, 178, 84, 24);
            Controls.Add(packagePathName);
            packagePathValue = new Label
            {
                Text = "如未下载，请点击上方下载按钮",
                ForeColor = Color.FromArgb(71, 84, 103),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            packagePathValue.SetBounds(112, 178, 868, 24);
            Controls.Add(packagePathValue);

            Panel adbPanel = CreateInfoPanel(20, 212, 960, 48);
            Controls.Add(adbPanel);
            AddInfoRow(adbPanel, "USB ADB", 26, out adbValue);
            adbValue.Text = "未检测；连接一台 D22 并开启 USB 调试后即可检测，无需刷机包";

            Panel devicePanel = CreateInfoPanel(20, 272, 960, 76);
            Controls.Add(devicePanel);
            AddInfoRow(devicePanel, "设备", 14, out deviceValue);
            AddInfoRow(devicePanel, "构建", 38, out buildValue);
            AddInfoRow(devicePanel, "电源", 62, out powerValue);

            detectButton = CreateButton("检测D22", "\uE721", Color.FromArgb(23, 92, 211), 20, 360, 122);
            detectButton.Click += async delegate { await DetectAsync(); };
            Controls.Add(detectButton);
            preflightButton = CreateButton("只读检查", "\uE73E", Color.FromArgb(0, 112, 122), 152, 360, 126);
            preflightButton.Click += async delegate { await StartPreflightAsync(); };
            Controls.Add(preflightButton);
            flashButton = CreateButton("开始刷机", "\uE768", Color.FromArgb(2, 122, 72), 288, 360, 132);
            flashButton.BackColor = Color.FromArgb(228, 245, 233);
            flashButton.ForeColor = Color.FromArgb(0, 92, 54);
            flashButton.FlatAppearance.BorderColor = Color.FromArgb(2, 122, 72);
            flashButton.Click += delegate { StartFlash(); };
            Controls.Add(flashButton);
            openBackupsButton = CreateButton("打开备份目录", "\uE8B7", Color.FromArgb(158, 92, 0), 430, 360, 156);
            openBackupsButton.Click += delegate { OpenBackups(); };
            Controls.Add(openBackupsButton);

            backupButton = CreateButton("备份系统", "\uE74E", Color.FromArgb(23, 92, 211), 20, 406, 132);
            backupButton.Click += delegate { StartBackup(); };
            Controls.Add(backupButton);
            selectBackupButton = CreateButton("选择已有备份", "\uE8B7", Color.FromArgb(158, 92, 0), 162, 406, 160);
            selectBackupButton.Click += delegate { ChooseExistingBackup(); };
            Controls.Add(selectBackupButton);
            restoreButton = CreateButton("恢复备份", "\uE777", Color.FromArgb(180, 35, 24), 332, 406, 132);
            restoreButton.Click += delegate { ChooseAndStartRestore(); };
            Controls.Add(restoreButton);

            selectedBackupValue = new Label
            {
                Text = "已有备份：未选择",
                ForeColor = Color.FromArgb(71, 84, 103),
                AutoEllipsis = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            selectedBackupValue.SetBounds(22, 450, 930, 22);
            Controls.Add(selectedBackupValue);

            backupCheck = new CheckBox
            {
                Text = "刷机前创建本机恢复备份（推荐，默认勾选，可取消）",
                Checked = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            backupCheck.SetBounds(22, 474, 930, 26);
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
            eraseCheck.SetBounds(22, 502, 930, 28);
            eraseCheck.CheckedChanged += delegate { UpdateControls(); };
            Controls.Add(eraseCheck);

            progress = new ProgressBar
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Minimum = 0,
                Maximum = 100,
                Style = ProgressBarStyle.Continuous
            };
            progress.SetBounds(22, 538, 956, 18);
            Controls.Add(progress);

            Label logTitle = new Label
            {
                Text = "运行日志",
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 568)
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
            log.SetBounds(20, 594, 960, 238);
            Controls.Add(log);

            Label footer = new Label
            {
                Text = "写入阶段请勿拔线、断电、关闭窗口或让电脑休眠。系统备份不包含 userdata。",
                ForeColor = Color.FromArgb(180, 35, 24),
                AutoSize = true,
                Location = new Point(22, 848),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            Controls.Add(footer);

            FormClosing += OnFormClosing;
            ResetDevice();
            try
            {
                using (StringWriter writer = new StringWriter(CultureInfo.InvariantCulture))
                {
                    PackageValidator.ValidateToolRoot(toolRoot, writer);
                }
                toolReady = true;
                SetStatus("可先用 USB 检测并只读检查 D22，也可先选择或下载刷机包。",
                    Color.FromArgb(102, 112, 133));
            }
            catch (Exception exception)
            {
                toolReady = false;
                SetStatus(exception.Message, Color.FromArgb(180, 35, 24));
                AppendLog("工具包不完整：" + exception.Message);
            }
            UpdateControls();
        }

        private static Image LoadBrandImage()
        {
            using (Stream stream = typeof(MainForm).Assembly.GetManifestResourceStream("D22FlashTool.Logo.png"))
            {
                if (stream == null) { throw new InvalidOperationException("工具内置 Logo 缺失"); }
                using (Image image = Image.FromStream(stream)) { return new Bitmap(image); }
            }
        }

        private static Icon LoadBrandIcon()
        {
            using (Stream stream = typeof(MainForm).Assembly.GetManifestResourceStream("D22FlashTool.AppIcon.ico"))
            {
                if (stream == null) { throw new InvalidOperationException("工具内置图标缺失"); }
                using (Icon icon = new Icon(stream)) { return (Icon)icon.Clone(); }
            }
        }

        private void OpenLink(object sender, LinkLabelLinkClickedEventArgs eventArgs)
        {
            try { Process.Start((string)eventArgs.Link.LinkData); }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, "无法打开链接", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
            key.SetBounds(14, y - 10, 64, 21);
            parent.Controls.Add(key);
            value = new Label
            {
                Text = "-",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AutoEllipsis = true
            };
            value.SetBounds(84, y - 10, parent.Width - 100, 21);
            parent.Controls.Add(value);
        }

        private static Image CreateGlyphIcon(string glyph, Color color)
        {
            Bitmap image = new Bitmap(18, 18);
            using (Graphics graphics = Graphics.FromImage(image))
            using (Font glyphFont = new Font("Segoe MDL2 Assets", 11F, FontStyle.Regular, GraphicsUnit.Point))
            {
                graphics.Clear(Color.Transparent);
                TextRenderer.DrawText(graphics, glyph, glyphFont,
                    new Rectangle(0, 0, image.Width, image.Height), color,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding | TextFormatFlags.NoClipping);
            }
            return image;
        }

        private Button CreateButton(string text, string glyph, Color iconColor, int x, int y, int width)
        {
            Button button = new Button
            {
                Text = text,
                Image = CreateGlyphIcon(glyph, iconColor),
                Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold, GraphicsUnit.Point),
                TextImageRelation = TextImageRelation.ImageBeforeText,
                ImageAlign = ContentAlignment.MiddleCenter,
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(208, 213, 221);
            button.SetBounds(x, y, width, 36);
            return button;
        }

        private async Task SelectPackageAsync()
        {
            if (IsBusy() || !toolReady) { return; }
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择 D22 官方刷机包";
                dialog.Filter = "D22 刷机包 (*.tar.gz)|*.tar.gz";
                dialog.Multiselect = false;
                dialog.CheckFileExists = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) { return; }
                await LoadFirmwareAsync(delegate
                {
                    return FirmwareManager.SelectArchiveAsync(dialog.FileName, toolRoot, ReportPackageProgress);
                });
            }
        }

        private async Task DownloadPackageAsync(FirmwareDownloadSource source)
        {
            if (IsBusy() || !toolReady) { return; }
            await LoadFirmwareAsync(delegate
            {
                return FirmwareManager.DownloadAsync(toolRoot, source, ReportPackageProgress);
            });
        }

        private async Task LoadFirmwareAsync(Func<Task<FirmwareSelection>> loader)
        {
            packageBusy = true;
            firmware = null;
            progress.Value = 0;
            lastPackageLogPercent = -10;
            UpdateControls();
            try
            {
                firmware = await loader();
                packagePathValue.Text = firmware.ArchivePath;
                AppendLog("刷机包已通过长度、SHA-256 和包内 18 个镜像校验：" + firmware.ArchivePath);
                SetStatus(preflightPassed
                    ? "刷机包和设备只读检查均已通过。确认清空数据后即可开始刷机。"
                    : "刷机包已就绪。可继续检测 D22 并执行只读检查。",
                    Color.FromArgb(2, 122, 72));
                progress.Value = 100;
            }
            catch (Exception exception)
            {
                packagePathValue.Text = "加载失败";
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

        private void ReportAdbRecovery(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate { ReportAdbRecovery(text); });
                return;
            }
            AppendLog(text);
            adbValue.Text = text;
        }

        private async Task DetectAsync()
        {
            if (IsBusy() || !toolReady) { return; }
            string expectedSerial = device == null ? null : device.Serial;
            preflightPassed = false;
            eraseCheck.Checked = false;
            packageBusy = true;
            progress.Value = 0;
            UpdateControls();
            SetStatus("正在查找 USB D22，并自动修复可安全处理的旧 ADB 占用。", Color.FromArgb(23, 92, 211));
            AppendLog("开始扫描本机 ADB 服务端口和 USB D22。");
            try
            {
                device = await Task.Run(delegate
                {
                    return DeviceDetector.Detect(toolRoot, expectedSerial, ReportAdbRecovery);
                });
                adbValue.Text = "已连接 · USB 序列号 " + MaskSerial(device.Serial) +
                    " · ADB 端口 " + device.AdbPort;
                deviceValue.Text = device.Model + " · " + (device.IsRoot ? "root ADB" : "非 root ADB");
                buildValue.Text = device.Build;
                powerValue.Text = device.Battery;
                if (!device.IsRoot) { throw new InvalidOperationException("设备已连接，但 adb shell 不是 root"); }
                SetStatus("USB D22 已识别。无需刷机包即可点击“只读检查”。", Color.FromArgb(2, 122, 72));
                AppendLog("设备识别完成：ADB 端口 " + device.AdbPort + "，构建 " + device.Build + "。");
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

        private async Task StartPreflightAsync()
        {
            if (device == null || IsBusy() || !toolReady) { return; }
            string expectedSerial = device.Serial;
            preflightPassed = false;
            eraseCheck.Checked = false;
            packageBusy = true;
            progress.Value = 0;
            lastPackageLogPercent = -10;
            UpdateControls();
            SetStatus("正在执行不依赖固件包的设备只读检查。", Color.FromArgb(23, 92, 211));
            AppendLog("启动设备只读检查；不会写分区、修改设置或重启设备。");
            try
            {
                device = await Task.Run(delegate
                {
                    return DeviceDetector.Detect(toolRoot, expectedSerial, ReportAdbRecovery);
                });
                await Task.Run(delegate
                {
                    DeviceDetector.RunReadOnlyPreflight(toolRoot, device, ReportPackageProgress);
                });
                preflightPassed = true;
                progress.Value = 100;
                SetStatus(firmware == null
                    ? "设备只读检查通过。选择或下载刷机包后即可继续。"
                    : "设备只读检查和刷机包校验均已通过。确认清空数据后即可刷机。",
                    Color.FromArgb(2, 122, 72));
                AppendLog("设备只读检查通过；本次检查不依赖本地刷机包。");
            }
            catch (Exception exception)
            {
                preflightPassed = false;
                SetStatus("只读检查未通过：" + exception.Message, Color.FromArgb(180, 35, 24));
                AppendLog("只读检查失败：" + exception.Message);
            }
            finally
            {
                packageBusy = false;
                UpdateControls();
            }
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
                dialog.Description = "选择包含 backup-status.txt、backup-manifest.tsv、images 和 rescue-card 的 D22 本机备份";
                dialog.SelectedPath = Directory.Exists(backupRoot) ? backupRoot : toolRoot;
                if (dialog.ShowDialog(this) != DialogResult.OK) { return; }
                string root = dialog.SelectedPath;
                string[] required = new string[]
                {
                    "backup-status.txt", "backup-info.txt", "backup-manifest.tsv",
                    Path.Combine("images", "boot.img"), Path.Combine("images", "vendor.img"),
                    Path.Combine("images", "system.img"), Path.Combine("private", "recovery-patched.img"),
                    Path.Combine("rescue-card", "D22_RESCUE_MANIFEST.txt"),
                    Path.Combine("rescue-card", "D22_RESCUE_TEST.zip"),
                    Path.Combine("rescue-card", "D22_RESCUE_UPDATE.zip"),
                    Path.Combine("rescue-card", "SHA256SUMS.txt")
                };
                foreach (string relative in required)
                {
                    if (!File.Exists(Path.Combine(root, relative)))
                    {
                        MessageBox.Show("所选目录不是完整的 D22 本机备份，缺少：" + relative,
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
                dialog.Description = "选择包含 backup-manifest.tsv 和 images 目录的 D22 本机备份";
                dialog.SelectedPath = Directory.Exists(backupRoot) ? backupRoot : toolRoot;
                if (dialog.ShowDialog(this) != DialogResult.OK) { return; }
                DialogResult answer = MessageBox.Show(
                    "恢复前会先制作当前系统的保险备份，然后写入所选 boot/system/vendor，并清空 userdata。\r\n\r\n" +
                    "备份目录：" + dialog.SelectedPath + "\r\n\r\n确认开始恢复吗？",
                    "确认恢复系统备份", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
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
                ? "将先创建新的本机恢复备份和 TF 卡恢复目录。"
                : (selectedBackupPath != null
                    ? "将复用已选择的本机备份，后端会核对设备绑定和全部哈希。"
                    : "你已取消备份，本次刷机不会创建可供救援的本机恢复目录。");
            DialogResult answer = MessageBox.Show(
                "目标设备：" + device.Model + " / " + MaskSerial(device.Serial) + "\r\n\r\n" +
                backupMode + "\r\n刷机将覆盖系统并清空 userdata。\r\n" +
                "确认使用 USB 对这台设备开始刷机吗？",
                "确认开始刷机", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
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
            start.FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
                "WindowsPowerShell", "v1.0", "powershell.exe");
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
            runningProcess.OutputDataReceived += delegate(object sender, DataReceivedEventArgs eventArgs)
            {
                ReceiveLine(eventArgs.Data);
            };
            runningProcess.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs eventArgs)
            {
                ReceiveLine(eventArgs.Data);
            };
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
            if (exitCode == 0)
            {
                progress.Value = 100;
                SetStatus(completedOperation + "已完成。", Color.FromArgb(2, 122, 72));
                AppendLog(completedOperation + "成功完成。备份目录：" + backupRoot);
                if (completedOperation == "完整刷机" || completedOperation == "恢复备份")
                {
                    ResetDevice();
                }
            }
            else
            {
                SetStatus(completedOperation + "失败，请保留窗口和日志，不要盲目重试。",
                    Color.FromArgb(180, 35, 24));
                AppendLog(completedOperation + "退出码：" + exitCode);
                if ((completedOperation == "完整刷机" || completedOperation == "恢复备份") && progress.Value >= 65)
                {
                    MessageBox.Show("失败发生在分区写入阶段或之后。请勿断电，先根据日志和 D22_BACKUPS 目录判断恢复路径。",
                        "操作未完成", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            UpdateControls();
        }

        private void OpenBackups()
        {
            Directory.CreateDirectory(backupRoot);
            try { Process.Start("explorer.exe", DeviceDetector.Quote(backupRoot)); }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, "无法打开备份目录", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ResetDevice()
        {
            device = null;
            preflightPassed = false;
            eraseCheck.Checked = false;
            adbValue.Text = "未检测；连接一台 D22 并开启 USB 调试后即可检测，无需刷机包";
            deviceValue.Text = "未检测";
            buildValue.Text = "-";
            powerValue.Text = "-";
        }

        private void UpdateControls()
        {
            bool busy = IsBusy();
            selectPackageButton.Enabled = !busy && toolReady;
            githubDownloadButton.Enabled = !busy && toolReady;
            cloudflareDownloadButton.Enabled = !busy && toolReady;
            detectButton.Enabled = !busy && toolReady;
            preflightButton.Enabled = !busy && toolReady && device != null;
            backupButton.Enabled = !busy && firmware != null && device != null;
            selectBackupButton.Enabled = !busy;
            restoreButton.Enabled = !busy && firmware != null && device != null;
            openBackupsButton.Enabled = !busy;
            backupCheck.Enabled = !busy;
            eraseCheck.Enabled = !busy && firmware != null && device != null && preflightPassed;
            flashButton.Enabled = !busy && firmware != null && device != null &&
                preflightPassed && eraseCheck.Checked;
        }

        private bool IsBusy()
        {
            return packageBusy || (runningProcess != null && !runningProcess.HasExited);
        }

        private void SetStatus(string text, Color color)
        {
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
            statusMark.BackColor = color;
        }

        private void AppendLog(string line)
        {
            log.AppendText(DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) +
                "  " + line + Environment.NewLine);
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
                writingPartitions ? "正在写入或校验分区，禁止关闭窗口。" :
                    "当前校验、下载、检查或传输尚未结束，请等待完成。",
                "操作进行中", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
