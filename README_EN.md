# China Mobile HeDuiJiang D22 Universal Full Firmware

[中文说明](README.md)

![Official China Mobile HeDuiJiang D22 product image](images/d22-official-brochure.png)

## Overview

This project provides a customized full Android 8.1 firmware for the China Mobile HeDuiJiang D22 PoC radio. It targets the non-touch D22 interface and its physical directional keys, integrating Zello, a customized Linphone client, dual-camera support, hardware-key controls, and D22 Settings.

- Product: China Mobile HeDuiJiang D22
- Official website: [https://poc.10086.cn/](https://poc.10086.cn/)
- Official support: [https://poc.10086.cn/common_problem/dataz](https://poc.10086.cn/common_problem/dataz)
- Android model: `B5`
- Android: `8.1.0`
- Security patch: `2019-06-05`
- Platform: MediaTek `MT6739`
- Memory: approximately 2 GB
- Display: `240 x 320`, `120 dpi`
- Build fingerprint: `Ruiven/full_k39tv1_64_bsp/k39tv1_64_bsp:8.1.0/O11019/1568120768:user/dev-keys`
- Product identifier: `zn175_xrk_d22_63_128g16g_qvga_bom3_O1`

Official documents in Chinese:

- [D22 User Manual](docs/01.%E5%92%8C%E5%AF%B9%E8%AE%B2_%E4%B8%93%E4%B8%9A%E7%89%88D22%E4%BD%BF%E7%94%A8%E8%AF%B4%E6%98%8E.PDF)
- [D22 Product Brochure](docs/02.%E5%92%8C%E5%AF%B9%E8%AE%B2_%E4%B8%93%E4%B8%9A%E7%89%88D22%E5%AE%A3%E4%BC%A0%E5%BD%A9%E9%A1%B5.PDF)

## Standalone APKs

Original and modified firmware APKs are published separately under the [app directory](app/), with independent [Chinese](app/README.md) and [English](app/README_EN.md) descriptions. It includes final APKs, SHA-256 values, original-application source, and the upstream baseline, GPLv3 license, and modification patch for customized Linphone.

## Firmware Contents

- Official Zello with physical PTT support;
- A customized SIP audio/video client based on Linphone Android 5.3.1;
- D22 Settings v16 with directional-key navigation, foreground-app controls, incoming-call allowlist management, and direct Wi-Fi/Bluetooth entries;
- A portrait D22 keyboard with directional-key navigation, Camera-key confirmation, alphabetic letter ordering, and common symbols;
- AFWall+;
- Stock telephony, SMS, IMS, VoLTE, WebView, location, camera, gallery, and Android Settings;
- Hardware-key, instant-wake, call answer/reject/hang-up, and foreground-guard services;
- Camera directional-key navigation, front/rear switching, photo, and video modes;
- Automatic support for native `GC8034/GC5035` and `OV8858` rear-camera variants;
- A clean Big Launcher home-screen layout;
- Developer options and USB debugging enabled after first boot.

Duplicate Linphone packages, the high-CPU stock PTT client, the stock keyboard, CTS test packages, printing services, NFC applications, the engineering camera, and selected factory-test tools have been removed. The D22 keyboard requests no network, microphone, storage, phone, or location permissions. See `镜像构建记录.txt` inside the archive for the detailed list.

## D22 Settings

Use Up/Down to select an item, Left/Right to change its value, and the Camera key to confirm.

- Foreground application: **Not fixed** by default;
- Zello background service: enabled without forcing Zello to the foreground;
- Automatic return delay: 5, 10, or 30 seconds;
- Direct entries for Wi-Fi, Bluetooth, Big Launcher, and Android system settings;
- Incoming-call allowlist entry uses separate country-code and phone-number fields with a directional-key number pad;
- First boot enables the D22 keyboard and grants AFWall+ root access using its actual application UID.

## Camera And Physical Keys

| Key | Default action |
| --- | --- |
| Side PTT | Hold to talk in Zello |
| Directional keys | Move focus; hold Left/Right in Camera for about two seconds to select photo/video mode |
| Camera key | Confirm or capture; answer Linphone or cellular calls |
| Body Power key | Back/exit; reject an incoming call or hang up an active call |
| Hidden top dispatch key | Short press toggles the display; long press opens the power/reboot menu |
| Top rotary control | Adjust media or call volume |

Hold the body Power key to boot a powered-off D22. Camera focus remains on the switch control after changing cameras.

## Downloads

The full archive is approximately 1 GiB and exceeds GitHub's 100 MiB normal Git object limit. It is published through [GitHub Releases](../../releases/latest) and Cloudflare R2 rather than committed to Git history.

Download one copy of the flash tool and one copy of the full firmware. Both mirrors provide identical artifacts:

| File | GitHub Release | Cloudflare R2 | SHA-256 |
| --- | --- | --- | --- |
| `D22_Windows_Flash_Tool_v4.6.0.zip` | [Download](https://github.com/VK7KSM/ChinaMobile-D22/releases/download/v4.6.0/D22_Windows_Flash_Tool_v4.6.0.zip) | [Download](https://cdn.elfradio.net/D22/D22_Windows_Flash_Tool_v4.6.0.zip) | `B21F3A532639C0D4B3EC3E831A48E6A6A2742BC8A721EFB8322249140FDCE4FE` |
| `D22-universal-full-v4.5-20260902.tar.gz` | [Download](https://github.com/VK7KSM/ChinaMobile-D22/releases/download/v4.5.0/D22-universal-full-v4.5-20260902.tar.gz) | [Download](https://cdn.elfradio.net/D22/D22-universal-full-v4.5-20260902.tar.gz) | `09D27CD494DC702C1A0CDB6EAFBDE706E14C1760780AF9ACD018FA39488495B4` |

The GUI asks the user to select only the `.tar.gz`, not a second checksum file. It verifies the approved archive hash and then all 18 images listed in `固件清单.tsv`. The hashes in the table are only for independent manual verification. Advanced users can also run:

```powershell
Get-FileHash .\D22-universal-full-v4.5-20260902.tar.gz -Algorithm SHA256
```

## Requirements

1. The target must match the listed build fingerprint, product identifier, and partition sizes.
2. Windows must have a working D22 ADB driver.
3. The D22 must be rooted with USB debugging enabled.
4. Connect exactly one D22 using a reliable USB data cable. Wireless ADB flashing is rejected.
5. Keep stable power connected. Do not disconnect USB, remove power, close the tool, or suspend the computer during writes.
6. Flashing wipes `userdata`, including accounts, application data, contacts, messages, call history, Wi-Fi networks, and SIP accounts.

## Flashing With The GUI

![D22 Flash Tool v4.6.0](images/d22-flash-tool-v4.6.0.png)

1. Fully extract `D22_Windows_Flash_Tool_v4.6.0.zip`, then start `D22-Flash-Tool-v4.6.0.exe`. Do not run the EXE by itself outside the extracted tool directory.
2. Connect exactly one rooted D22 with USB debugging enabled.
3. Click Detect D22, then Read-only Check. These actions work without selecting or downloading firmware first.
4. Click Select Firmware and choose the official `.tar.gz`, or use GitHub High-speed Download or Cloudflare High-speed Download.
5. Wait for the archive and all 18 images to pass verification.
6. Leave Create a per-device recovery backup before flashing selected by default. If a valid backup already exists, choose it with Select Existing Backup. The option can also be cleared to flash without creating a backup.
7. Confirm the data wipe and click Start Flash. Disconnect only after all verification finishes.

Firmware and backup selection are always explicit. The tool does not search local files or access the network at startup. GitHub downloads use up to 8 connections and Cloudflare downloads use up to 16 connections. Both support resuming and automatically fall back to one connection when parallel downloads are unavailable.

The tool discovers existing local ADB servers and reuses the port that owns the USB-connected D22. It first performs a targeted reconnect for an `offline` USB transport. Automatic server restarts are limited to idle `5037`, `5038`, and dedicated `5042` instances; ADB servers on other ports are not stopped. ADB mDNS discovery, which is unnecessary for USB flashing, is disabled.

## Backup Layout

GUI text is Chinese, but every generated directory and file name is ASCII:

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

Backups do not contain `userdata`. The `private` directory contains this device's recovery and `proinfo`; never upload, share, or use it on another device.

## PC Recovery

If Android still boots with root USB ADB, click Restore Backup in the GUI. The backend verifies the completion marker, device binding, partition sizes, and every SHA-256 hash, and rejects cross-device recovery. It creates an insurance backup first and wipes `userdata` after recovery.

Command-line entry:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\restore_d22_from_backup.ps1 `
  -BackupPath .\D22_BACKUPS\D22_preflash_YYYYMMDD_HHMMSS `
  -InsuranceBackupBase .\D22_BACKUPS -WipeData
```

## TF Card Rescue

When a per-device backup is created, the tool derives a project recovery from that device's own recovery image. It retains the OEM public key and adds the project recovery key. Backup creation only saves this image on the PC; recovery is written and read back only when flashing starts. Clearing the backup option leaves recovery unchanged.

If Android and ADB are unavailable but recovery still starts:

1. Format a TF card as FAT32.
2. Copy every file from that device's `rescue-card` directory into one directory on the card without renaming files.
3. Enter D22 recovery and choose `Apply update from SD card`.
4. Run `D22_RESCUE_TEST.zip` first. TEST verifies the device binding, partition sizes, and every payload without writing a partition or erasing data.
5. Run `D22_RESCUE_UPDATE.zip` only after TEST reports PASS.
6. UPDATE restores that device's original `system/vendor/boot`, reads back each SHA-256, and then wipes `userdata`.
7. Select `Reboot system now`. The first boot may take longer than usual.

`ERROR 22` means all three system partitions were restored but the automatic `userdata` wipe failed. Run `Wipe data/factory reset` manually in recovery and reboot. Any other error means binding or payload verification failed; stop and inspect the TF card files.

Run the rescue ZIP files only from an external FAT32 TF card. Do not place `rescue-card` under Android `/data` and command-reboot into recovery: the stock D22 recovery cannot mount the current userdata filesystem and will attempt to format `/data`.

## Rescue Limits

- A rescue directory works only on the D22 that created it.
- It can restore `system/vendor/boot` when Android and ADB are unavailable.
- It cannot repair a damaged preloader, bootloader, recovery, partition table, storage device, or hardware.
- It is not a generic SP Flash Tool or BROM hard-brick package.
- Never write another device's `private`, `proinfo`, NVRAM, IMEI, or RF calibration data.

## Privacy

The public firmware does not contain existing-device accounts, passwords, contacts, messages, Wi-Fi or SIP configuration, device names, serial numbers, IMEI, NVRAM, RF calibration, or `userdata`.
