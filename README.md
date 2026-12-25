# Samsung DeX Wireless Launcher

A zero-setup, plug-and-play **Samsung DeX for PC replacement** for Windows 10/11 — built for Galaxy phones running **One UI 8 & 9+** and powered by [**Genymobile/scrcpy 5.2+**](https://github.com/Genymobile/scrcpy).

Simply download `Launch_DeX.bat` and double-click it. It automatically downloads `scrcpy` if missing, bridges USB to wireless ADB, detects your phone's IP (or scans your local network), lets you choose a display/battery preset, and creates a Desktop shortcut with the `scrcpy` icon.

---

## Features

- **Zero-Setup Auto-Downloader (`scrcpy 5.2+`)**
  - Automatically searches the launcher folder, `scrcpy\`, `scrcpy-win*\`, and your system `PATH`.
  - If missing, offers to download and extract the latest official `scrcpy-win64-*.zip` release from GitHub directly into `scrcpy\`, flattens nested folders, and cleans up the `.zip`.
- **Plug-and-Play USB-to-Wi-Fi Bridge & IP Auto-Detection**
  - Plug your Galaxy phone in via USB and run `Launch_DeX.bat`.
  - Automatically enables `adb tcpip 5555`, parses your phone's Wi-Fi IPv4 address from `adb shell ip route`, saves it to `last_ip.txt`, tells you when it is safe to unplug, and launches DeX wirelessly.
- **Smart IP Prompt & Auto-Subnet Scan (`scan`)**
  - Remembers your last connected address in `last_ip.txt` — just press **Enter** to reconnect.
  - Accepts plain IP (`192.168.1.42`), Android Wireless Debugging `IP:Port` (`192.168.1.42:41235`), or `scan` to probe your PC's local `/24` subnet on port `5555` and auto-select your Galaxy device.
- **Display, FPS & Battery Presets**
  - Press **Enter** to launch the default `1080p` preset or pick from four tuned modes.
- **Auto Desktop Shortcut & Clean Error Recovery**
  - Creates `Desktop\Samsung DeX.lnk` on first run using `scrcpy.exe` as its icon.
  - Clears stale ADB sessions before connecting, handles both `IP:Port` and `--tcpip=<IP>`, and prints actionable troubleshooting steps if `scrcpy` exits with an error.

---

## Display & Battery Presets

| Preset | Mode | `scrcpy` Flags |
| :---: | :--- | :--- |
| **`[1]`** *(default)* | **Standard 1080p Wireless** | `--new-display=1920x1080/160 --vd-desktop-mode --stay-awake` |
| **`[2]`** | **Crisp 2K / QHD** | `--new-display=2560x1440/213 --vd-desktop-mode --stay-awake` |
| **`[3]`** | **Battery Saver (Phone Screen Off)** | `--new-display=1920x1080/160 --vd-desktop-mode --stay-awake --turn-screen-off` |
| **`[4]`** | **Low-Latency / Weak Wi-Fi** | `--new-display=1920x1080/160 --vd-desktop-mode --stay-awake -b 8M --max-fps 60` |

---

## Quick Start

1. Download **`Launch_DeX.bat`** from the [Releases](../../releases) page (or clone this repository).
2. Double-click **`Launch_DeX.bat`**.
3. If prompted, type **`Y`** to automatically download the latest `scrcpy 5.2+` Windows x64 release.
4. Connect your Galaxy phone via **USB** (recommended on first use or after a phone reboot) **or** enter its Wi-Fi `IP` / `IP:Port` / type `scan`.
5. Pick a preset (`1`–`4`, or press **Enter** for `1080p`). Enjoy wireless Samsung DeX!

---

## One-Time Phone Setup (Samsung One UI 8 & 9+)

1. Open **Settings → About phone → Software information**.
2. Tap **Build number** 7 times to unlock **Developer options**.
3. Go back to **Settings → Developer options**.
4. Enable **USB debugging** (required for automatic USB-to-Wi-Fi setup).
5. *(Optional, cable-free)* Enable **Wireless debugging** if you prefer connecting with an `IP:Port` without ever plugging in a USB cable.
6. Connect your PC and Galaxy phone to the **same Wi-Fi network** (5 GHz or Wi-Fi 6 recommended for lowest latency).
7. When you first plug in your phone or connect over Wi-Fi, tap **Allow** on the *"Allow USB debugging?"* prompt (check **Always allow from this computer**).

> **Note:** On Android, `adb tcpip 5555` resets whenever your phone restarts. After a reboot, simply plug in via USB once and run `Launch_DeX.bat` — it will re-enable wireless mode automatically.

---

## Keyboard Shortcuts

While the DeX window is focused (`MOD` defaults to **Left Alt**):

| Shortcut | Action |
| :--- | :--- |
| **`Alt + F`** | Toggle fullscreen mode |
| **`Alt + O`** | Turn your phone's physical screen **OFF** (keeps DeX running) |
| **`Alt + Shift + O`** | Turn your phone's physical screen **ON** |

---

## Troubleshooting

- **`scrcpy` exits immediately or cannot connect:**
  - Verify both your PC and Galaxy phone are on the **same Wi-Fi network**.
  - Disable VPNs and check that your router does not have **AP / Client Isolation** enabled.
  - If your phone restarted recently, plug in a USB cable once and re-run `Launch_DeX.bat`, or enter the current **Wireless Debugging `IP:Port`**.
- **Desktop mode does not start / unknown option `--vd-desktop-mode`:**
  - You have an older version of `scrcpy`. Delete your old `scrcpy\` folder (or update your `PATH` copy) and let `Launch_DeX.bat` download **scrcpy 5.2+**.
- **`scan` finds no devices:**
  - `scan` probes TCP port `5555`. It only finds phones where `adb tcpip 5555` is already active. If you use Android's **Wireless debugging** toggle instead, enter the `IP:Port` shown on your phone.
- **Unauthorized device:**
  - Unlock your phone and accept the **"Allow USB debugging?"** dialog.
- **Lag, stutter, or disconnects on weak Wi-Fi:**
  - Choose preset **`[4] Low-Latency / Weak Wi-Fi`** (`-b 8M --max-fps 60`) or connect to a 5 GHz band.

---

## Credits & License

- Powered by [**Genymobile/scrcpy**](https://github.com/Genymobile/scrcpy), licensed under the **Apache License 2.0**. All credit for `scrcpy`, virtual displays, and `--vd-desktop-mode` goes to Romain Vimont and the `scrcpy` contributors.
- `samsung-dex-wireless-launcher` is licensed under the **MIT License** — see [LICENSE](LICENSE).
