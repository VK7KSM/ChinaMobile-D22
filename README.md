# 中国移动“和对讲”D22 通用完整固件

[English README](README_EN.md)

![中国移动“和对讲”D22 官方产品图](images/d22-official-brochure.png)

## 项目简介

本项目提供中国移动“和对讲”D22 公网对讲机的定制 Android 8.1 完整固件。它面向无触摸屏、主要依靠实体方向键操作的 D22，集成 Zello、定制 Linphone、双摄兼容、实体按键控制和 `D22 设置`。

- 产品全称：中国移动“和对讲”D22
- 官方服务网站：[https://poc.10086.cn/](https://poc.10086.cn/)
- 官方服务支持：[https://poc.10086.cn/common_problem/dataz](https://poc.10086.cn/common_problem/dataz)
- Android 内部型号：`B5`
- Android：`8.1.0`
- 安全补丁：`2019-06-05`
- 平台：MediaTek `MT6739`
- 内存：约 2 GB
- 屏幕：`240 x 320`，`120 dpi`
- 构建指纹：`Ruiven/full_k39tv1_64_bsp/k39tv1_64_bsp:8.1.0/O11019/1568120768:user/dev-keys`
- 产品标识：`zn175_xrk_d22_63_128g16g_qvga_bom3_O1`

官方资料：

- [《和对讲专业版 D22 使用说明》](docs/01.%E5%92%8C%E5%AF%B9%E8%AE%B2_%E4%B8%93%E4%B8%9A%E7%89%88D22%E4%BD%BF%E7%94%A8%E8%AF%B4%E6%98%8E.PDF)
- [《和对讲专业版 D22 宣传彩页》](docs/02.%E5%92%8C%E5%AF%B9%E8%AE%B2_%E4%B8%93%E4%B8%9A%E7%89%88D22%E5%AE%A3%E4%BC%A0%E5%BD%A9%E9%A1%B5.PDF)

## 独立 APK

固件中的原创和二次开发 APK 已在 [app 目录](app/) 单独发布，并提供[中文功能与修改说明](app/README.md)和[英文说明](app/README_EN.md)。该目录包含最终 APK、SHA-256、原创应用源码，以及定制 Linphone 的上游基线、GPLv3 许可证和修改补丁。

## 固件内容

- Zello 官方版及实体 PTT 对讲；
- 基于 Linphone Android 5.3.1 定制的 SIP 音视频客户端；
- `D22 设置` v16，支持实体方向键、前台应用管理、来电白名单及 WiFi/蓝牙直达入口；
- D22 专用竖屏输入法 v8，支持实体方向键、相机键确认、字母表顺序字母和常用符号输入，并修复原生电话与短信界面的方向键导航；
- AFWall+；
- 原生电话、短信、IMS、VoLTE、WebView、定位、相机、图库和系统设置；
- 实体按键、快速亮屏、电话接听/拒接/挂断和前台守护脚本；
- 相机方向键适配、前后摄切换、拍照和录像模式切换；
- 自动识别原生 `GC8034/GC5035` 和 `OV8858` 两种后摄方案；
- 干净的 Big Launcher 桌面布局；
- 刷机首启验收期间临时启用开发者选项和 USB 调试，全部验证通过后自动恢复为默认关闭。

固件已删除重复 Linphone、原厂高耗电 PTT、原厂输入法、CTS 测试组件、打印服务、NFC 应用、工程相机、工厂测试、旧备份、DRM、日历导入、文字转语音和数据保护等无用组件。D22 专用输入法不申请联网、录音、存储、电话或位置权限。详细清单见固件包内 `镜像构建记录.txt`。

## D22 设置

桌面中的 `D22 设置` 使用上下方向键选择项目、左右方向键修改选项、相机键确认。

- 前台应用默认 **不固定**；
- Zello 后台在线默认开启，但不会强制回到前台；
- 自动返回时间可选 5、10 或 30 秒；
- 可直接进入 WiFi、蓝牙、Big Launcher 和 Android 系统设置；
- 来电白名单使用独立的国家号和电话号码输入框，并提供适合方向键操作的数字键盘；
- 首次启动自动启用 D22 输入法，并按 AFWall+ 的实际应用 UID 配置 root 授权。

## 相机和实体按键

| 按键 | 默认功能 |
| --- | --- |
| 左侧 PTT | Zello 按住说话 |
| 方向键 | 移动焦点；相机内长按左/右约 2 秒切换拍照/录像 |
| 相机键 | 确认、拍照；来电时接听 Linphone 或蜂窝电话 |
| 机身电源键 | 返回/退出；来电时拒接，通话中挂断 |
| 顶部隐藏调度键 | 短按亮屏/息屏，长按打开关机/重启菜单 |
| 顶部旋钮 | 调节媒体或通话音量 |

关机状态下长按机身电源键开机。相机切换前后摄后，焦点会保留在切换按钮。

## 下载

完整固件约 1 GiB，超过 GitHub 普通 Git 单文件 100 MiB 限制，因此发布在 [GitHub Releases](../../releases/latest) 和 Cloudflare R2，不直接提交到 Git 历史。

普通用户下载刷机工具和完整固件各一个文件。两个镜像地址提供完全相同的制品：

| 文件 | GitHub Release | Cloudflare R2 | SHA-256 |
| --- | --- | --- | --- |
| `D22_Windows_Flash_Tool_v4.6.0.zip` | [下载](https://github.com/VK7KSM/ChinaMobile-D22/releases/download/v4.6.0/D22_Windows_Flash_Tool_v4.6.0.zip) | [下载](https://cdn.elfradio.net/D22/D22_Windows_Flash_Tool_v4.6.0.zip) | `B21F3A532639C0D4B3EC3E831A48E6A6A2742BC8A721EFB8322249140FDCE4FE` |
| `D22-universal-full-v4.5-20260902.tar.gz` | [下载](https://github.com/VK7KSM/ChinaMobile-D22/releases/download/v4.5.0/D22-universal-full-v4.5-20260902.tar.gz) | [下载](https://cdn.elfradio.net/D22/D22-universal-full-v4.5-20260902.tar.gz) | `09D27CD494DC702C1A0CDB6EAFBDE706E14C1760780AF9ACD018FA39488495B4` |

工具只要求选择一个 `.tar.gz`，不要求用户再选择 `.sha256`。它内置正式固件哈希，先校验整个压缩包，再按包内 `固件清单.tsv` 校验 18 个镜像。上表中的哈希仅供人工复核。高级用户可独立执行：

```powershell
Get-FileHash .\D22-universal-full-v4.5-20260902.tar.gz -Algorithm SHA256
```

## 刷机前提

1. 仅适用于构建指纹、产品标识和分区尺寸完全匹配的 D22。
2. Windows 已安装 D22 ADB 驱动。
3. 设备已经 root，USB 调试已打开。
4. 只能连接一台 D22，并使用可靠的 USB 数据线；工具拒绝无线 ADB 刷机。
5. 保持稳定供电，写入期间不得拔线、断电、关闭工具或让电脑休眠。
6. 刷机会清空 `userdata`，删除账号、应用数据、通信录、短信、通话记录、Wi-Fi 和 SIP 配置。

## 图形工具刷机

![D22 线刷工具 v4.6.0 界面](images/d22-flash-tool-v4.6.0.png)

1. 完整解压 `D22_Windows_Flash_Tool_v4.6.0.zip`，启动其中的 `D22-Flash-Tool-v4.6.0.exe`；不能只取出 EXE 单独运行。
2. USB 只连接一台已经 root、开启 USB 调试的 D22。
3. 依次点击“检测D22”和“只读检查”。这两步不需要预先选择或下载固件。
4. 点击“选择刷机包”，只选择官方 `.tar.gz`；也可以点击“GitHub高速下载”或“Cloudflare高速下载”。
5. 等待压缩包和 18 个镜像全部校验通过。
6. 默认保持“刷机前创建本机恢复备份”勾选。已经有同机备份时，可点击“选择已有备份”；不需要备份时也可取消勾选。
7. 勾选清空数据确认，点击“开始刷机”。全部验证完成后才能拔线；验收结束约 5 秒后，USB 调试会恢复为默认关闭。

“选择刷机包”和“选择已有备份”都由用户手动操作。工具启动时不会自动搜索电脑文件，也不会自动联网。GitHub 下载最多使用 8 个连接，Cloudflare 下载最多使用 16 个连接；两者均支持断点续传，并在多连接不可用时自动回退为单连接。

工具会寻找本机现有 ADB 服务并沿用实际持有 USB D22 的端口。`offline` USB 传输优先定向重连；自动重启只限没有在线设备的 `5037`、`5038` 和工具专用 `5042`，不会关闭其它端口上的 ADB 服务。USB 线刷不需要的 ADB mDNS 网络发现默认关闭。

## 备份目录

界面使用中文，但工具创建的目录和文件名全部为 ASCII：

```text
D22_BACKUPS/
  D22_preflash_YYYYMMDD_HHMMSS/
    backup-status.txt
    backup-info.txt
    backup-manifest.tsv
    images/
      boot.img
      vendor.img
      system.img
    private/
      recovery-original.img
      recovery-patched.img
      proinfo-original.img
    rescue-card/
      D22_RESCUE_SYSTEM.img.gz
      D22_RESCUE_VENDOR.img.gz
      D22_RESCUE_BOOT.img
      D22_RESCUE_MANIFEST.txt
      D22_RESCUE_TEST.zip
      D22_RESCUE_UPDATE.zip
      SHA256SUMS.txt
D22_FIRMWARE_CACHE/
```

备份不包含 `userdata`。`private` 包含本机 recovery 和 `proinfo`，禁止上传、分享或用于另一台设备。

## 电脑端恢复

Android 仍能启动并提供 root USB ADB 时，在工具中点击“恢复备份”。后端会核对完成标记、设备绑定、分区尺寸和全部 SHA-256，并拒绝跨设备恢复。恢复前还会创建保险备份，恢复后清空 `userdata`。

命令行入口：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\restore_d22_from_backup.ps1 `
  -BackupPath .\D22_BACKUPS\D22_preflash_YYYYMMDD_HHMMSS `
  -InsuranceBackupBase .\D22_BACKUPS -WipeData
```

## TF 卡救援

创建本机备份时，工具会基于目标机自己的 recovery 生成项目 recovery：保留原厂公钥，同时加入项目恢复公钥。备份阶段只在电脑生成镜像，不写 recovery；正式刷机时才写入并整分区回读验证。用户取消备份时不会修改 recovery。

当 Android 或 ADB 无法启动、但 recovery 仍可进入时：

1. 把 TF 卡格式化为 FAT32。
2. 把该机备份中 `rescue-card` 的全部文件原样复制到 TF 卡同一目录，不要改名。
3. 进入 D22 recovery，选择 `Apply update from SD card`。
4. 先执行 `D22_RESCUE_TEST.zip`。TEST 只读取并验证设备绑定、分区尺寸和全部载荷，不写分区、不清数据。
5. 只有 TEST 显示 PASS 后，才执行 `D22_RESCUE_UPDATE.zip`。
6. UPDATE 会恢复该机备份的 `system/vendor/boot`，每个分区写后回读 SHA-256，随后清空 `userdata`。
7. 完成后选择 `Reboot system now`，首次启动会较慢。

如果显示 `ERROR 22`，三个系统分区已经恢复，但自动清除 `userdata` 失败；请在 recovery 中手动执行 `Wipe data/factory reset` 后重启。其他错误表示绑定或文件校验未通过，应停止并检查 TF 卡文件，不能强制继续。

恢复 ZIP 只能从外置 FAT32 TF 卡执行。不要把 `rescue-card` 放到 Android 的 `/data` 后命令重启 recovery；D22 原厂 recovery 无法挂载当前 userdata，并会尝试格式化 `/data`。

## 救援边界

- TF 卡恢复目录只适用于创建它的同一台 D22。
- 它可以在 Android 和 ADB 不可用时恢复 `system/vendor/boot`。
- 它不能修复损坏的 preloader、bootloader、recovery、分区表、存储芯片或硬件。
- 它不是 SP Flash Tool、BROM 或任意 D22 通用硬砖包。
- 不要把另一台设备的 `private`、`proinfo`、NVRAM、IMEI 或射频校准分区写入本机。

## 隐私

公开固件不包含现有设备的账号、密码、联系人、短信、Wi-Fi、SIP 配置、设备名、序列号、IMEI、NVRAM、射频校准或 `userdata`。
