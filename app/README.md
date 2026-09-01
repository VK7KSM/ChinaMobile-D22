# D22 原创和二次开发 APK

[English README](README_EN.md)

本目录单独发布 D22 v4.5 完整固件中的原创应用和二次开发 APK。这里的当前版 APK 与正式固件中的文件逐字节一致，不包含 SIP 账号、密码、联系人、WiFi 配置、设备标识或其他单机数据。旧版 APK 仅作为历史制品保留。

Zello、AFWall+ 和 Big Launcher 没有修改 APK 本体，因此不列入本目录。固件中的来电守护、前台守护、实体按键守护、摄像头驱动选择和首启配置主要由系统脚本完成，也不是独立 APK。

## 文件清单

| 应用 | 类型 | 包名 | 版本 | 字节数 | SHA-256 |
| --- | --- | --- | --- | ---: | --- |
| [D22 设置](d22-settings/) | 原创 | `net.elfradio.d22settings` | `1.7.0-d22-keyboard` | 32826 | `45946C66A224F044A59D2BFC9CB45C041B10D2425B588D49029D02D183FE43E5` |
| [D22 键盘](d22-keyboard/) | 原创 | `net.elfradio.d22keyboard` | `1.5.0-system-app-overlay-navigation` | 26070 | `DDF8306AFF6B7F3493EDCA7B6C4C65707FC09DACB3CE8F7C130D570174981F20` |
| [D22 相机方向键适配](d22-camera-dpad-overlay/) | 原厂相机资源适配 | `com.codex.d22.camera.dpad.overlay` | `1.5-stable-visible-focus` | 12998 | `0DB9EFA07B112ABF54C8A7CD23B7144307AAA39E01FF9C0A1AA07D24F48D1113` |
| [Linphone D22](linphone-d22/) | Linphone 二次开发 | `org.linphone.debug` | `5.3.1` | 171486900 | `8C86FF5B48FFCE2C27F91B863B869918041EF021FB0B33D2D3782727034EEFCD` |

也可以使用 [SHA256SUMS.txt](SHA256SUMS.txt) 统一校验。Linphone APK 超过 GitHub 普通 Git 的 100 MiB 限制，因此由 Git LFS 保存；克隆时需要安装 Git LFS，网页下载不受影响。

## 安装边界

这些文件是系统镜像制品，不保证可以通过普通安装界面或 `adb install` 安装：

- `D22 设置` 需要系统级设置写入能力，并作为 `/system/priv-app/D22Settings` 中的特权应用运行。
- `D22 键盘` 位于 `/system/app/D22Keyboard`，还需要系统启用输入法和无障碍按键过滤服务。
- 相机适配包是无代码静态 RRO，必须放入 `/vendor/overlay` 并重启，单独点击 APK 没有作用。
- Linphone D22 是系统应用构建，目标路径为 `/system/app/LinphoneD22`；直接安装还可能与现有签名或包名冲突。

普通用户应通过项目完整固件安装。手工替换系统文件前必须备份原文件，并恢复 `root:root`、`0644` 和正确的 SELinux 标签。

## D22 设置

APK：[D22Settings-v1.7.0.apk](d22-settings/D22Settings-v1.7.0.apk)

这是项目原创应用，专门面向 D22 的 `240 x 320` 竖屏和实体方向键：

- 选择固定前台应用，默认值为“不固定”；
- 开关前台守护和 Zello 后台保活，并设置 5、10 或 30 秒自动返回时间；
- 直接打开 WiFi、蓝牙、Big Launcher 和 Android 系统设置；
- 管理蜂窝来电白名单；
- 使用分开的国家号和电话号码输入框，以及两行数字加保存/删除的方向键键盘；
- 中文和英文界面跟随系统语言切换；
- 打开 WiFi 设置前检查并选择 D22 专用输入法。

它不是对原厂设置 APK 的反编译修改，而是独立原创包。源码位于 [d22-settings/source](d22-settings/source/)，采用仓库 MIT 许可证。

## D22 键盘

当前 APK：[D22Keyboard-v1.5.0.apk](d22-keyboard/D22Keyboard-v1.5.0.apk)

这是项目原创的竖屏输入法，解决原厂输入法无法用实体方向键选择字符的问题：

- 字母页按 `A-Z` 顺序排列，不要求用户记忆不完整的 QWERTY 布局；
- 支持大小写、数字、常用符号、三格宽空格和删除；
- 方向键移动高亮，相机键或确认键输入；
- 通过无障碍按键过滤服务接收 D22 实体键；
- 输入法显示时，过滤服务把实体方向键用于移动字符焦点，不影响 Zello、Linphone、相机或系统菜单；
- 在电话 `com.android.dialer` 和短信 `com.android.mms` 前台界面中提供实体方向键焦点导航，解决原厂页面无法使用上下左右键的问题；
- 电话和短信导航属于系统应用覆盖能力，必须由系统启用无障碍按键过滤服务，普通 `adb install` 不足以完成全部配置；
- APK 不申请联网、录音、存储、电话或位置权限。

它不是原厂输入法的修改版，输入法服务、布局和方向键逻辑均为项目原创；大写和删除键沿用了原厂输入法中的两个位图图标，说明与代码中没有把这两个图标声明为项目原创资产。源码位于 [d22-keyboard/source](d22-keyboard/source/)，项目原创代码采用仓库 MIT 许可证。

## D22 相机方向键适配

APK：[D22CameraDpadOverlay-v1.5.apk](d22-camera-dpad-overlay/D22CameraDpadOverlay-v1.5.apk)

这是针对 D22 原厂 `com.mediatek.camera` 的静态资源覆盖包，不包含 `classes.dex`、摄像头驱动或原厂相机代码。相对于原厂相机界面，它做了以下适配：

- 把前后摄切换、模式、闪光灯、HDR、效果、缩略图和快门等控件设为可聚焦；
- 为四向键建立明确的 `nextFocusLeft/Right/Up/Down` 路径；
- 添加可见的选中背景，解决无触摸屏设备不知道当前焦点位置的问题；
- 摄像头切换后让焦点继续停留在切换控件；
- 修正焦点跑到不可见区域或在上下边缘消失的问题。

长按左右键切换拍照/录像模式由固件实体按键脚本实现，不属于这个 APK。资源源码和无私钥构建脚本位于 [d22-camera-dpad-overlay/source](d22-camera-dpad-overlay/source/)。原厂 MediaTek Camera 及其资源不因本项目而重新授权；本目录只说明项目的兼容修改。

## Linphone D22

APK：[Linphone-D22-v5.3.1.apk](linphone-d22/Linphone-D22-v5.3.1.apk)

上游项目是 [Belledonne Communications 的 Linphone Android](https://github.com/BelledonneCommunications/linphone-android)，基线为正式版 `5.3.1`、提交 `baa79d99825ea65f770978d94fc32c29bfd6ae24`，应用使用 Linphone SDK `5.4.33`。本项目没有把它描述成原创软件。

相对于官方 5.3.1，本版主要修改如下：

- 增加适合 `240 x 320` 非触摸屏的四向焦点移动、青色焦点框和底部标签左右直接切换；
- 相机/确认键接听，机身电源/返回键拒接或挂断；
- 长按相机键接听时消费后续重复事件，避免误开通话统计界面；
- 来电时直接拉起全屏通话界面并压到 Zello 前台之上；
- 禁用 Android PiP，并在厂商音量事件触发离开提示时恢复全屏，避免通话卡在不可操作小窗；
- 修复来电和外呼未接通就开始计时，响铃阶段固定显示 `00:00`；
- 默认进入联系人页，不再默认进入拨号页；
- 缩小数字拨号键和本机视频预览，使本机画面约占右下角四分之一，不大面积遮挡远端视频；
- 禁用通话质量图标的统计页面点击和焦点；
- 加入受 `android.permission.DUMP` 保护的 D22 通话控制与音频诊断接收器；
- 支持强制 `MSWebRTCAEC` 软件回声消除、120 ms 延迟参数和只读诊断广播；
- Debug 构建显示名称改为 `Linphone`，不显示额外的 `(debug)`。

修改补丁位于 [linphone-d22-5.3.1.patch](linphone-d22/linphone-d22-5.3.1.patch)，新增文件位于 [source-overlay](linphone-d22/source-overlay/)。补丁没有包含 SIP 账号或设备配置。Linphone D22 继续遵循 GPLv3，许可证全文见 [LICENSE-GPL-3.0.txt](linphone-d22/LICENSE-GPL-3.0.txt)。

## 构建说明

### D22 设置和 D22 键盘

需要 JDK 17、Android SDK 34 和兼容 Android Gradle Plugin 8.7.3 的 Gradle：

```powershell
cd app\d22-settings\source
gradle :app:testDebugUnitTest :app:lintDebug :app:assembleDebug

cd ..\..\d22-keyboard\source
gradle :keyboard:testDebugUnitTest :keyboard:lintDebug :keyboard:assembleDebug
```

### 相机资源覆盖包

需要 Android SDK platform 26 或更高版本、对应的 build-tools，以及从同型号 D22 原固件提取的 `Camera.apk`。原厂相机 APK 只作为私有资源 ID 编译依赖，不上传到本目录：

```powershell
cd app\d22-camera-dpad-overlay\source
.\build.ps1 -AndroidSdk C:\path\to\android-sdk -CameraApk C:\path\to\Camera.apk
```

不提供签名参数时只生成对齐后的未签名 APK。正式 APK 已在父目录提供；项目签名私钥不会上传 GitHub。

### Linphone D22

```powershell
git clone https://github.com/BelledonneCommunications/linphone-android.git
cd linphone-android
git checkout baa79d99825ea65f770978d94fc32c29bfd6ae24
git apply C:\path\to\ChinaMobile-D22\app\linphone-d22\linphone-d22-5.3.1.patch
Copy-Item C:\path\to\ChinaMobile-D22\app\linphone-d22\source-overlay\app\src\main\java\org\linphone\notifications\D22CallControlReceiver.kt `
  .\app\src\main\java\org\linphone\notifications\D22CallControlReceiver.kt
.\gradlew.bat :app:assembleDebug
```

构建需要 JDK 17、Android SDK 34 和 Linphone SDK 5.4.33。不同 Gradle、SDK 或签名环境生成的 APK 哈希可能不同。
