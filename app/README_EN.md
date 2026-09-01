# D22 Original And Modified APKs

[中文说明](README.md)

This directory publishes the original and modified APKs included in the D22 v4.4 full firmware. The files are byte-for-byte identical to the firmware artifacts and contain no SIP accounts, passwords, contacts, Wi-Fi configuration, device identifiers, or per-device data.

Zello, AFWall+, and Big Launcher are not included because their APKs were not modified. Incoming-call, foreground, hardware-key, camera-driver selection, and first-boot behavior is primarily implemented by system scripts rather than standalone APKs.

## Inventory

| Application | Classification | Package | Version | Bytes | SHA-256 |
| --- | --- | --- | --- | ---: | --- |
| [D22 Settings](d22-settings/) | Original | `net.elfradio.d22settings` | `1.7.0-d22-keyboard` | 32826 | `45946C66A224F044A59D2BFC9CB45C041B10D2425B588D49029D02D183FE43E5` |
| [D22 Keyboard](d22-keyboard/) | Original | `net.elfradio.d22keyboard` | `1.3.0-alphabetical` | 21885 | `AB6F9FD67AFD659E8597E39FC05BF410903530A88196B9D4C9DB1DB23E1F20E4` |
| [D22 Camera D-pad Overlay](d22-camera-dpad-overlay/) | Stock-camera resource adaptation | `com.codex.d22.camera.dpad.overlay` | `1.5-stable-visible-focus` | 12998 | `0DB9EFA07B112ABF54C8A7CD23B7144307AAA39E01FF9C0A1AA07D24F48D1113` |
| [Linphone D22](linphone-d22/) | Modified Linphone | `org.linphone.debug` | `5.3.1` | 171486900 | `8C86FF5B48FFCE2C27F91B863B869918041EF021FB0B33D2D3782727034EEFCD` |

The same values are available in [SHA256SUMS.txt](SHA256SUMS.txt). The Linphone APK exceeds GitHub's normal 100 MiB Git object limit and is stored using Git LFS. Git LFS is required for a full clone; browser downloads work normally.

## Installation Boundaries

These files are system-image artifacts and are not guaranteed to work through the normal package installer or `adb install`:

- D22 Settings runs as the privileged application `/system/priv-app/D22Settings` and needs system-settings write access.
- D22 Keyboard is stored under `/system/app/D22Keyboard`; its input method and accessibility key-filter service must also be enabled by the system.
- The camera package is a code-free static RRO. It must be placed under `/vendor/overlay` followed by a reboot; opening the APK does nothing.
- Linphone D22 is built as a system application for `/system/app/LinphoneD22`; direct installation may conflict with an existing package or signature.

Ordinary users should install these applications through the complete firmware. Back up any original file before a manual system replacement and restore `root:root`, mode `0644`, and the correct SELinux label.

## D22 Settings

APK: [D22Settings-v1.7.0.apk](d22-settings/D22Settings-v1.7.0.apk)

This is an original application designed for the D22's `240 x 320` portrait display and physical direction keys:

- Selects a fixed foreground application, with Not fixed as the default;
- Controls foreground guarding and Zello background availability, including 5, 10, or 30-second return delays;
- Opens Wi-Fi, Bluetooth, Big Launcher, and Android system settings directly;
- Manages the cellular incoming-call allowlist;
- Uses separate country-code and phone-number fields with a direction-key number pad;
- Switches between Chinese and English with the Android system language;
- Checks and selects the D22 keyboard before opening Wi-Fi settings.

It is not a decompiled modification of a stock Settings APK. Source is under [d22-settings/source](d22-settings/source/) and is licensed under the repository MIT license.

## D22 Keyboard

APK: [D22Keyboard-v1.3.0.apk](d22-keyboard/D22Keyboard-v1.3.0.apk)

This original portrait input method replaces the stock keyboard behavior that could not select characters using the D22 direction keys:

- Letters are ordered `A-Z`, avoiding an incomplete QWERTY layout;
- Supports case switching, digits, common symbols, a three-unit space key, and delete;
- Direction keys move the highlight and the Camera/confirm key enters a character;
- An accessibility key-filter service receives the D22 hardware keys;
- The filter only intercepts keys while this input method is visible, leaving Zello, Linphone, Camera, and system menus unaffected;
- The APK requests no network, microphone, storage, phone, or location permission.

It is not a modification of the stock keyboard APK. The input-method service, layout, and directional-key logic are original project code. The Caps Lock and Delete bitmap icons were retained from the stock keyboard and are not claimed as original project artwork. Source is under [d22-keyboard/source](d22-keyboard/source/); original project code is licensed under the repository MIT license.

## D22 Camera D-pad Overlay

APK: [D22CameraDpadOverlay-v1.5.apk](d22-camera-dpad-overlay/D22CameraDpadOverlay-v1.5.apk)

This is a static resource overlay for the D22 stock `com.mediatek.camera` package. It contains no `classes.dex`, camera driver, or stock camera code. Compared with the stock camera UI, it:

- Makes camera switching, mode, flash, HDR, effect, thumbnail, and shutter controls focusable;
- Defines explicit `nextFocusLeft/Right/Up/Down` routes;
- Adds a visible selected background for a non-touch user interface;
- Keeps focus on the camera-switch control after switching cameras;
- Prevents focus from disappearing into invisible areas or beyond the vertical edges.

Holding Left or Right to switch between photo and video mode is implemented by a firmware hardware-key script, not this APK. Resource source and a private-key-free build script are under [d22-camera-dpad-overlay/source](d22-camera-dpad-overlay/source/). The stock MediaTek Camera and its resources are not relicensed by this project; this directory documents only the compatibility changes.

## Linphone D22

APK: [Linphone-D22-v5.3.1.apk](linphone-d22/Linphone-D22-v5.3.1.apk)

The upstream project is [Linphone Android by Belledonne Communications](https://github.com/BelledonneCommunications/linphone-android). The baseline is release `5.3.1`, commit `baa79d99825ea65f770978d94fc32c29bfd6ae24`, using Linphone SDK `5.4.33`. This project does not claim Linphone as original software.

Compared with upstream 5.3.1, this build:

- Adds four-direction focus navigation, a cyan focus ring, and direct Left/Right switching between bottom tabs for the `240 x 320` non-touch display;
- Answers with the Camera/confirm key and rejects or hangs up with the body Power/Back key;
- Consumes repeated events when the Camera key is held during answer, preventing the call-statistics screen from opening accidentally;
- Brings incoming calls directly to a full-screen activity above Zello;
- Disables Android PiP and restores the full-screen call UI when vendor volume events trigger a user-leave hint;
- Keeps incoming and outgoing ringing timers at `00:00` until the call is connected;
- Opens Contacts instead of the dialer by default;
- Shrinks the dial pad and local video preview so local video occupies roughly the lower-right quarter rather than obscuring remote video;
- Makes the call-quality statistics control non-clickable and non-focusable;
- Adds a D22 control and audio-diagnostics receiver protected by `android.permission.DUMP`;
- Supports forced `MSWebRTCAEC`, a 120 ms echo delay, and read-only diagnostic broadcasts;
- Removes the `(debug)` suffix from the displayed application name.

The tracked modifications are in [linphone-d22-5.3.1.patch](linphone-d22/linphone-d22-5.3.1.patch), with the new source file under [source-overlay](linphone-d22/source-overlay/). Neither contains SIP credentials or device configuration. Linphone D22 remains GPLv3 software; see [LICENSE-GPL-3.0.txt](linphone-d22/LICENSE-GPL-3.0.txt).

## Building

### D22 Settings And D22 Keyboard

JDK 17, Android SDK 34, and a Gradle version compatible with Android Gradle Plugin 8.7.3 are required:

```powershell
cd app\d22-settings\source
gradle :app:testDebugUnitTest :app:lintDebug :app:assembleDebug

cd ..\..\d22-keyboard\source
gradle :keyboard:testDebugUnitTest :keyboard:lintDebug :keyboard:assembleDebug
```

### Camera Resource Overlay

Android platform 26 or newer, Android build-tools, and `Camera.apk` extracted from the same D22 firmware are required. The stock camera APK is only a private-resource-ID compile dependency and is not published in this directory:

```powershell
cd app\d22-camera-dpad-overlay\source
.\build.ps1 -AndroidSdk C:\path\to\android-sdk -CameraApk C:\path\to\Camera.apk
```

Without signing arguments, the script produces an aligned unsigned APK. The final signed APK is provided in the parent directory; project signing private keys are not published.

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

The build requires JDK 17, Android SDK 34, and Linphone SDK 5.4.33. Different Gradle, SDK, or signing environments can produce a different APK hash.
