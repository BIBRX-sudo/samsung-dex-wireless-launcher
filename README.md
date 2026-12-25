# Samsung DeX Wireless Launcher

**A Samsung DeX for PC replacement for One UI 8 & One UI 9+** — plug in your Galaxy once (or not at all) and launch a full desktop-style Samsung DeX session wirelessly on Windows using [scrcpy 5.2+](https://github.com/Genymobile/scrcpy).

> Samsung removed official Samsung DeX for PC support on newer One UI releases. This launcher brings the desktop experience back over Wi-Fi using scrcpy's virtual display and desktop-mode flags — no Samsung DeX for PC install, no cables after the first run.

## Why This Exists

Starting with One UI 8, Samsung discontinued the classic **Samsung DeX for PC** desktop application. Newer Galaxy phones still expose a desktop-mode secondary display over ADB, but enabling it manually means typing long `scrcpy` commands, switching `adb` to TCP/IP mode, and hunting down the phone's IP address every time you reconnect.

`Launch_DeX.bat` automates all of it:

- Finds (or automatically downloads) `scrcpy 5.2+` for Windows x64.
- Bridges USB-to-Wi-Fi automatically when your phone is plugged in, reads its IP from `adb shell ip route`, and tells you when you can unplug.
- Remembers your last IP in `last_ip.txt` so a single `Enter` reconnects.
- Can scan your local `/24` subnet for a phone already listening on ADB port `5555`.
- Offers one-click display / FPS / battery presets tuned for DeX desktop mode.

## Features

- **Zero-config first run** — automatic download and extraction of the latest `scrcpy-win64-*.zip` from GitHub (TLS 1.2).
- **Automatic Desktop shortcut** — creates `Samsung DeX.lnk` on your Desktop on first run, complete with the scrcpy icon.
- **Automatic USB-to-Wi-Fi bridge** — detects an authorized USB device, runs `adb tcpip 5555`, extracts the phone's Wi-Fi IPv4 address from `adb shell ip route`, saves it, and launches wirelessly.
- **Smart IP prompt** — accepts `192.168.x.x`, Wireless Debugging `192.168.x.x:port`, or `scan` to probe TCP port `5555` across the active local `/24` subnet.
- **Saved IP reuse** — press `Enter` at the prompt to reuse the last connected address.
- **Four DeX presets** — 1080p, 2K/QHD, battery saver (phone screen off), and low-latency / weak Wi-Fi.
- **Helpful error handling** — prints a targeted troubleshooting checklist if connection or scrcpy fails.

## Requirements

| Component | Requirement |
| --- | --- |
| OS | **Windows 10 / 11** (x64) |
| scrcpy | **scrcpy 5.2+** (auto-downloaded if missing; includes `adb.exe`) |
| Phone | **Samsung Galaxy on One UI 8 / One UI 9+** with Wi-Fi and USB-C cable (first-time setup only) |
| Network | Phone and PC on the **same Wi-Fi network** (no Guest Wi-Fi / AP isolation, no VPN) |

## One-Time Phone Setup

1. Open **Settings → About phone → Software information** and tap **Build number** 7 times to unlock **Developer options**.
2. Go to **Settings → Developer options** and enable:
   - **USB debugging**
   - **Enable freeform windows on secondary display**
   - **Force desktop mode**
3. **Reboot your phone once** so the desktop-mode flags take effect.
4. (Optional, recommended) In your router settings, reserve a **static / DHCP-reserved IP** for your Galaxy. One UI can reset ADB TCP/IP mode after a reboot, and a stable IP keeps reconnects effortless.

> If you prefer to stay completely cable-free after setup, enable **Wireless debugging** in Developer options and enter the `IP:Port` it shows when prompted by the launcher (or just type `scan`).

## Step-by-Step Quick Start

1. Download `Launch_DeX.bat` from the [latest release](../../releases/latest) (or clone this repository) and put it in any folder, e.g. `C:\DeX\`.
2. Connect your Galaxy to your PC via USB and unlock the phone. Accept the **Allow USB debugging?** RSA prompt (tick *Always allow*).
3. Double-click **`Launch_DeX.bat`**.
   - If scrcpy is missing, type `Y` to download it automatically into `scrcpy\`.
   - A `Samsung DeX.lnk` shortcut is created on your Desktop for future launches.
4. With USB connected, the script runs `adb tcpip 5555`, detects your phone's Wi-Fi IP, prints:
   `USB detected! Wireless mode enabled for <IP>. You can unplug your USB cable now.`
   and jumps straight to the preset menu. **You can now unplug the cable.**
5. Pick a preset (`1`–`4`, or press `Enter` for `[1]`). Your DeX desktop window opens wirelessly.
6. Next time, just double-click the Desktop shortcut. If no USB cable is attached, press `Enter` to reuse the saved IP, or type `scan` to auto-detect your phone.

### Presets

| # | Name | scrcpy flags |
| --- | --- | --- |
| `[1]` | Standard 1080p Wireless (default) | `--new-display=1920x1080/160 --vd-desktop-mode --stay-awake` |
| `[2]` | Crisp 2K / QHD | `--new-display=2560x1440/213 --vd-desktop-mode --stay-awake` |
| `[3]` | Battery Saver (Phone Screen Off) | `--new-display=1920x1080/160 --vd-desktop-mode --stay-awake --turn-screen-off` |
| `[4]` | Low-Latency / Weak Wi-Fi | `--new-display=1920x1080/160 --vd-desktop-mode --stay-awake -b 8M --max-fps 60` |

### Manual IP / Subnet Scan

- `192.168.1.42` — standard ADB over TCP/IP (`scrcpy --tcpip=192.168.1.42 ...`).
- `192.168.1.42:37589` — Wireless Debugging port (`adb connect` + `scrcpy -s ...`).
- `scan` — asynchronously probes TCP port `5555` on every address in your active local `/24` subnet and uses the first responding device.

## Keyboard Shortcuts

While the DeX window is focused (scrcpy shortcuts):

| Shortcut | Action |
| --- | --- |
| `Alt+F` | Toggle fullscreen |
| `Alt+O` | Turn the phone's physical screen off |
| `Alt+Shift+O` | Turn the phone's physical screen back on |

Press `Ctrl` (or `Alt`) to see scrcpy's on-screen shortcut overlay for the full list.

## Troubleshooting

- **"failed to connect" / blank or frozen window:** Confirm both devices are on the same Wi-Fi (not Guest Wi-Fi, no AP/client isolation, no VPN on the PC). Disable Mobile Data on the phone during setup.
- **Phone reboots and wireless DeX stops working:** One UI resets `adb tcpip 5555` on reboot. Plug in USB once and re-run `Launch_DeX.bat` to re-enable wireless mode, or enable **Wireless debugging** in Developer options and use its `IP:Port`.
- **IP address keeps changing:** Set a **static IP / DHCP reservation** for your phone in your router, then press `Enter` at the prompt to reuse it every time.
- **`scan` finds nothing:** Make sure USB debugging is authorized and `adb tcpip 5555` has been run (plug in USB once), or that Wireless debugging is enabled. Windows Firewall may also be blocking port `5555`.
- **`device unauthorized` / no device in `adb devices`:** Unlock the phone and accept the RSA debugging prompt; revoke USB debugging authorizations in Developer options if needed and reconnect.
- **Need to reset the saved address:** Delete `last_ip.txt` inside the `scrcpy\` folder (or next to `Launch_DeX.bat`).
- **Old scrcpy version:** Delete the `scrcpy\` folder and re-run `Launch_DeX.bat`, choosing `Y` to fetch the latest Windows x64 release.

## Attribution

This launcher is a wrapper around **[scrcpy](https://github.com/Genymobile/scrcpy)** by **Romain Vimont** and the Genymobile team, licensed under the **Apache License 2.0**. All screen mirroring, virtual display, ADB transport, and desktop-mode functionality is provided by scrcpy — please star and support their project.

## License

MIT License — see [LICENSE](LICENSE). Copyright (c) 2026 Bishwajit Bag.
