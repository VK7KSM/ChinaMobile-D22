# 中国移动“和对讲”D22 通用完整固件 / China Mobile HeDuiJiang D22 Universal Full Firmware

[中文说明](#中文说明) | [English](#english)

![中国移动“和对讲”D22 官方产品图](images/d22-official-brochure.png)

## 中文说明

### 项目简介

本项目提供中国移动“和对讲”D22 公网对讲机的定制 Android 8.1 完整固件。它面向无触摸屏、主要依靠实体方向键操作的 D22，集成 Zello、定制 Linphone、双摄像头兼容、实体按键控制和 D22 设置。

- 产品全称：中国移动“和对讲”D22
- 官方服务网站：[https://poc.10086.cn/](https://poc.10086.cn/)
- 官方服务支持：[https://poc.10086.cn/common_problem/dataz](https://poc.10086.cn/common_problem/dataz)
- 机型：D22，Android 内部型号 `B5`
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

### 固件内容

当前完整固件包含：

- Zello 官方版，保留实体 PTT 对讲；
- 基于 Linphone Android 5.3.1 定制的 SIP 音视频电话客户端；
- `D22 设置` v6，完整支持实体方向键；
- AFWall+；
- 原生电话、短信、IMS、VoLTE、WebView、定位、相机、图库和系统设置；
- D22 实体按键、快速亮屏、电话接听/拒接/挂断和前台守护脚本；
- 相机方向键适配、前后摄切换、拍照和录像模式切换；
- 两种后摄硬件方案自动识别：原生 `GC8034/GC5035`，以及 `OV8858` 驱动和兼容库；
- 干净的 Big Launcher 桌面布局；
- 首次启动自动启用开发者选项和 USB 调试。

固件已经删除重复 Linphone、原厂高耗电 PTT、CTS 测试组件、打印服务、NFC 应用、工程相机和部分工厂测试工具。详细清单位于固件压缩包内的 `镜像构建记录.txt`。

### D22 设置

桌面中的 `D22 设置` 可以使用上下方向键选择项目、左右方向键修改选项、相机键确认。

- 前台应用：默认是 **不固定**；
- Zello 后台在线：默认开启，但不会强制把 Zello 拉到前台；
- 自动返回时间：可选 5、10 或 30 秒；
- 可直接进入 Big Launcher 设置和 Android 系统设置。

用户可以稍后选择 Zello、Linphone 或其它应用作为固定前台应用。固件首次启动时不会固定任何应用。

### 相机操作

- 方向键：移动相机界面焦点；
- 相机键：确认当前控件或拍照；
- 前后摄切换后，焦点保留在切换按钮；
- 在相机界面长按右方向键约 2 秒：进入录像模式；
- 在相机界面长按左方向键约 2 秒：返回拍照模式；
- 闪光灯默认关闭，可在相机界面手动选择补光。

### 实体按键

| 按键 | 默认功能 |
| --- | --- |
| 左侧 PTT | Zello 按住说话 |
| 上、下、左、右方向键 | 移动焦点；相机界面长按左右键切换拍照/录像 |
| 相机键 | 确认、拍照；来电时接听 Linphone 或蜂窝电话 |
| 机身电源键 | 返回/退出；来电时拒接，通话中挂断 |
| 顶部隐藏调度键 | 短按亮屏/息屏，长按打开关机/重启菜单 |
| 顶部旋钮 | 调节媒体或通话音量 |

关机状态下仍使用机身电源键长按开机。

### 下载完整固件

完整固件和线刷工具同时发布到 Cloudflare R2 镜像与本项目的 [GitHub Releases](../../releases/latest)。完整固件不直接提交到 Git 历史，因为 GitHub 普通 Git 对单文件有 100 MiB 限制，而完整固件压缩包约 1 GiB。

普通用户下载以下两个文件：

1. [D22-Flash-Tool.exe](https://cdn.elfradio.net/D22/D22-Flash-Tool.exe)（启动后的程序名称为“D22 线刷工具”）
2. [D22-universal-full-v2-20260830.tar.gz](https://cdn.elfradio.net/D22/D22-universal-full-v2-20260830.tar.gz)

以上 R2 公开文件已经完成长度和 SHA-256 全量回读校验；GitHub Releases 保留为备用下载入口。

启动工具后点击“选择刷机包”，只选择上述 `.tar.gz` 即可。用户不需要选择第二个校验文件；工具内置官方固件 SHA-256，会先校验整个压缩包，再按包内 `固件清单.tsv` 校验 18 个镜像。也可以只下载 EXE，再由用户明确点击“从 GitHub 下载”。工具启动时不会自动联网或搜索电脑上的固件。

Release 同时提供 `.sha256` 供高级用户独立复核，但图形工具不要求选择它。

在 PowerShell 中校验：

```powershell
Get-FileHash .\D22-universal-full-v2-20260830.tar.gz -Algorithm SHA256
```

### 刷机前提

1. 仅适用于上述构建指纹、产品标识和分区尺寸完全匹配的 D22。
2. Windows 已安装 D22 ADB 驱动。
3. 设备已经取得 root，USB 调试已打开。
4. 只能连接一台 D22，并使用可靠的 USB 数据线；刷机脚本拒绝无线 ADB。
5. 设备需要稳定供电，刷写期间不得拔线或断电。
6. 刷机会清空 `userdata`，删除目标机全部账号、应用数据、通信录、短信、通话记录、Wi-Fi 和 SIP 配置。

### 刷机方法

普通用户直接运行独立的 `D22-Flash-Tool.exe`，不需要预先解压 `.tar.gz`：

![D22 线刷工具初始界面](images/d22-flash-tool.png)

1. 点击“选择刷机包”，只选择一个官方 `.tar.gz`；或者明确点击“从 GitHub 下载”。
2. 等待整个压缩包和包内 18 个镜像全部校验通过。
3. USB 只连接一台已经 root、开启 USB 调试的 D22。
4. 依次点击“检测 D22”和“只读检查”。
5. 可先点击“备份系统”；工具只备份 `boot/system/vendor`，不包含 `userdata`。
6. 勾选清空数据确认后点击“开始刷机”，等待全部验证完成后再拔线。

工具还提供“恢复备份”和“打开备份目录”。恢复严格限制为创建备份的同一台设备，恢复前会再做保险备份，恢复后同样清空 `userdata`。

脚本会自动完成：

1. 校验 18 个分区镜像的大小和 SHA-256；
2. 核对型号、构建指纹、root、供电和分区尺寸；
3. 逐字校验 14 个同构低层分区；
4. 备份目标机自己的 `boot/system/vendor`；
5. 只写入经过修改的 `boot/system/vendor`；
6. 写入后回读校验；
7. 使用目标机自己的 stock recovery 清空 `userdata`；
8. 首次启动后验证系统应用、双摄像头选择、USB 调试和“不固定”默认值。

包内虽然保存了 18 个通用分区镜像，但脚本不会无意义重写 modem、TEE、bootloader、设备树或 recovery。设备专属的 IMEI、NVRAM、射频校准、锁状态和用户数据不在固件包中。

### 回滚和边界

图形工具会在 EXE 同目录的 `D22备份` 中保存目标机原始三分区备份。设备仍能启动并提供 root USB ADB 时，可在工具中点击“恢复备份”。恢复功能会核对完整状态、镜像哈希和匿名设备匹配值，拒绝跨设备恢复。

命令行高级入口仍可使用包内脚本：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\restore_d22_from_backup.ps1 -BackupPath .\backups\对应备份目录
```

本包不是 BROM/SP Flash Tool 级硬砖救援包。没有经过验证的 scatter、DA 和授权文件时，不能保证恢复 bootloader 损坏、刷写中断或完全无法枚举 USB 的设备。

### 隐私

固件不包含现有设备的账号、密码、联系人、短信、Wi-Fi、SIP 配置、设备名、序列号、IMEI、NVRAM、射频校准或 `userdata`。

---

## English

### Overview

This project provides a customized full Android 8.1 firmware package for the China Mobile HeDuiJiang D22 PoC radio. It is designed for the non-touch D22 interface and its physical directional keys. The firmware integrates Zello, a customized Linphone client, dual-camera compatibility, hardware-key controls, and a dedicated D22 Settings application.

- Full product name: China Mobile “HeDuiJiang” D22
- Official service website: [https://poc.10086.cn/](https://poc.10086.cn/)
- Official support page: [https://poc.10086.cn/common_problem/dataz](https://poc.10086.cn/common_problem/dataz)
- Product: D22; Android model name: `B5`
- Android version: `8.1.0`
- Security patch: `2019-06-05`
- Platform: MediaTek `MT6739`
- Memory: approximately 2 GB
- Display: `240 x 320`, `120 dpi`
- Build fingerprint: `Ruiven/full_k39tv1_64_bsp/k39tv1_64_bsp:8.1.0/O11019/1568120768:user/dev-keys`
- Product identifier: `zn175_xrk_d22_63_128g16g_qvga_bom3_O1`

Official documents:

- [HeDuiJiang Professional D22 User Manual, Chinese](docs/01.%E5%92%8C%E5%AF%B9%E8%AE%B2_%E4%B8%93%E4%B8%9A%E7%89%88D22%E4%BD%BF%E7%94%A8%E8%AF%B4%E6%98%8E.PDF)
- [HeDuiJiang Professional D22 Product Brochure, Chinese](docs/02.%E5%92%8C%E5%AF%B9%E8%AE%B2_%E4%B8%93%E4%B8%9A%E7%89%88D22%E5%AE%A3%E4%BC%A0%E5%BD%A9%E9%A1%B5.PDF)

### Firmware contents

The full firmware includes:

- Official Zello with physical PTT support;
- A customized SIP audio/video client based on Linphone Android 5.3.1;
- D22 Settings v6 with complete directional-key navigation;
- AFWall+;
- Stock telephony, SMS, IMS, VoLTE, WebView, location, camera, gallery, and Android Settings components;
- D22 hardware-key, instant-wake, call answer/reject/hang-up, and foreground-guard services;
- Camera directional-key navigation, front/rear switching, photo capture, and video recording;
- Automatic support for two rear-camera variants: native `GC8034/GC5035`, or the included `OV8858` driver and compatibility library;
- A clean Big Launcher home-screen layout;
- Developer options and USB debugging enabled automatically after first boot.

Duplicate Linphone packages, the high-CPU stock PTT client, CTS test packages, printing services, NFC applications, the engineering camera, and selected factory-test tools have been removed. See `镜像构建记录.txt` inside the firmware archive for the complete list.

### D22 Settings

Use Up/Down to select an item, Left/Right to change its value, and the Camera key to confirm.

- Foreground application: **Not fixed** by default;
- Zello background service: enabled by default, without forcing Zello to the foreground;
- Automatic return delay: 5, 10, or 30 seconds;
- Direct entries for Big Launcher settings and Android system settings.

Zello, Linphone, or another application can be selected later. A freshly flashed device does not force any application to remain in the foreground.

### Camera controls

- Directional keys move focus between camera controls;
- The Camera key confirms the selected control or takes a photo;
- Focus remains on the camera-switch control after switching cameras;
- Hold Right for about two seconds in the camera application to enter video mode;
- Hold Left for about two seconds to return to photo mode;
- Flash is disabled by default and can be enabled manually in the camera interface.

### Physical keys

| Key | Default action |
| --- | --- |
| Side PTT | Hold to talk in Zello |
| Up, Down, Left, Right | Move focus; hold Left/Right in Camera to switch photo/video mode |
| Camera key | Confirm or capture; answer Linphone or cellular calls |
| Body Power key | Back/exit; reject an incoming call or hang up an active call |
| Hidden top dispatch key | Short press toggles the display; long press opens the power/reboot menu |
| Top rotary control | Adjust media or call volume |

When the D22 is powered off, hold the body Power key to boot it.

### Download

The full firmware is published under [GitHub Releases](../../releases/latest), not committed to Git history. GitHub rejects normal Git objects larger than 100 MiB, while the compressed full firmware is approximately 1 GiB.

Download:

1. `D22-universal-full-v2-20260830.tar.gz`
2. `D22-universal-full-v2-20260830.tar.gz.sha256`

Verify the archive in PowerShell:

```powershell
Get-FileHash .\D22-universal-full-v2-20260830.tar.gz -Algorithm SHA256
```

### Requirements

1. The target must match the build fingerprint, product identifier, and partition sizes listed above.
2. The Windows computer must have a working D22 ADB driver.
3. The D22 must be rooted with USB debugging enabled.
4. Connect exactly one D22 with a reliable USB data cable. The flashing script rejects wireless ADB.
5. Keep the device on stable power and do not disconnect it during flashing.
6. Flashing wipes `userdata`, including accounts, installed-app data, contacts, messages, call history, Wi-Fi networks, and SIP accounts.

### Flashing

Extract the full firmware and run the read-only preflight check first:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\flash_d22_full.ps1 -PreflightOnly
```

After it passes, double-click:

```text
一键刷入完整固件.cmd
```

The script verifies all 18 image sizes and hashes, checks the target model and low-level partition baseline, backs up the target's original `boot/system/vendor`, flashes only the modified `boot/system/vendor`, verifies them again, wipes `userdata` through the target's own stock recovery, and performs first-boot checks.

The package stores 18 generic partition images for completeness, but it does not unnecessarily overwrite the modem, TEE, bootloader, device tree, or recovery. Device-specific IMEI, NVRAM, RF calibration, lock state, and user data are not included.

### Recovery limits

The flasher creates a backup under `backups`. If Android still boots and provides root USB ADB, restore it with:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\restore_d22_from_backup.ps1 -BackupPath .\backups\your_backup_directory
```

This is not a BROM/SP Flash Tool hard-brick recovery package. Without a validated scatter file, DA, and authorization material, recovery from a damaged bootloader, interrupted low-level write, or a device that no longer enumerates over USB is not guaranteed.

### Privacy

The firmware does not contain existing-device accounts, passwords, contacts, messages, Wi-Fi or SIP configuration, device names, serial numbers, IMEI, NVRAM, RF calibration, or `userdata`.
