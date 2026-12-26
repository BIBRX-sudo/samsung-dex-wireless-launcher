# Samsung DeX Wireless Launcher

A **plug-and-play Samsung DeX for PC replacement** for Windows 10/11 — built for Galaxy phones running **One UI 8 & 9+** and powered by [**Genymobile/scrcpy 5.2+**](https://github.com/Genymobile/scrcpy).

---

## Download Options

Choose the version that fits you best from the [**Releases**](https://github.com/BIBRX-sudo/samsung-dex-wireless-launcher/releases/latest) page:

- **Option 1 (Recommended for Most Users): Download `DeXLauncher.exe`**
  - Lightweight **~3 MB** native C# (.NET 8) dark-mode Windows GUI app — zero installation required on Windows 10/11 with the .NET 8 Desktop Runtime.
  - Features live connection status badge, USB auto-detect, 1-click Wi-Fi auto-scan, **zero-cable 6-digit pairing**, automatic PC monitor resolution matching, toggle switches saved to `config.json`, hidden launch (no black CMD window), and Desktop shortcut creation.
- **Option 2 (Zero-Install Script): Download `Launch_DeX.bat`**
  - **~15 KB** transparent, zero-prompt Windows batch script.
  - Double-click to silently download `scrcpy 5.2+` (~5 seconds), auto-enable wireless ADB over USB, detect/scan your phone, wake its display, and launch sharp H.265 25 Mbps DeX immediately.

---

## GUI App Features (`DeXLauncher.exe` v2.0.0)

- **Modern Dark Slate Interface** — Live green status badge (e.g., `Connected: Galaxy S23 (192.168.1.42)` or `Ready to Connect`), rounded cards, and custom toggle switches.
- **Automatic USB-to-Wi-Fi & Auto-Scan Wi-Fi** — Automatically enables `adb tcpip 5555` and reads your phone's IP when plugged in via USB, or asynchronously scans port `5555` across your local `/24` subnet with one click.
- **Pair Without USB (6-Digit Code)** — Enter the `IP:Port` and 6-digit code from **Developer options → Wireless debugging** to pair after a phone reboot with no USB cable needed.
- **Auto-Match PC Screen & Saved Settings (`config.json`)**
  - `Auto-Match PC Screen (Recommended)` — Detects your primary monitor resolution and selects optimal DPI (e.g., `2560x1600/280` for 16:10 WQXGA or `1920x1080/160` for FHD).
  - `1080p Standard (1920x1080 @ 160 DPI)`
  - `2K QHD Sharp (2560x1440 @ 240 DPI)`
  - `16:10 WQXGA Large UI (2560x1600 @ 280 DPI)`
- **Performance & Convenience Toggles**
  - **Sharp H.265 + High Bitrate (25 Mbps)** (`--video-codec=h265 --video-bit-rate=25M`) — *ON by default*
  - **Turn Off Phone Screen While in DeX** (`--turn-screen-off`) — *OFF by default*
  - **Route Phone Audio to PC** (off adds `--no-audio`) — *ON by default*
  - **Auto-Wake Display on Launch** (`KEYCODE_WAKEUP`) — *ON by default*
- **Zero-Setup `scrcpy 5.2+` Downloader & Hidden Launch** — Automatically downloads and extracts the latest `scrcpy-win64-*.zip` into `scrcpy\` if missing, launches `scrcpy` with no CMD window, and includes a **Create Desktop Shortcut** button.

---

## Script Power-User Flags (`Launch_DeX.bat` v2.0.0)

Normal double-clicking launches **1080p H.265 (25 Mbps) Wireless** immediately. You can also pass optional arguments (combinable):

| Command | Effect |
| :--- | :--- |
| `Launch_DeX.bat` | Default: `1920x1080/160 --vd-desktop-mode --video-codec=h265 --video-bit-rate=25M --stay-awake` |
| `Launch_DeX.bat 2k` | Crisp 2K / QHD (`2560x1440/213`) |
| `Launch_DeX.bat screenoff` | Turns off phone screen (`--turn-screen-off`) |
| `Launch_DeX.bat lowlatency` | Weak Wi-Fi mode (`-b 8M --max-fps 60`) |

---

## One-Time Phone Setup (Samsung One UI 8 & 9+)

1. Open **Settings → About phone → Software information**.
2. Tap **Build number** 7 times to unlock **Developer options**.
3. Open **Settings → Developer options** and enable **USB debugging**.
4. *(Optional, cable-free)* Enable **Wireless debugging** to pair using the **6-digit pairing code** directly inside `DeXLauncher.exe`.
5. Connect your PC and Galaxy phone to the **same Wi-Fi network** (5 GHz or Wi-Fi 6 recommended).
6. Tap **Allow** on the *"Allow USB debugging?"* prompt (check **Always allow from this computer**).

> **Note:** Android resets `adb tcpip 5555` on phone reboot. Either plug in via USB once, or use the **Pair Without USB** section in `DeXLauncher.exe`.

---

## Keyboard Shortcuts

While the DeX window is focused (`MOD` defaults to **Left Alt**):

| Shortcut | Action |
| :--- | :--- |
| **`Alt + F`** | Toggle fullscreen mode |
| **`Alt + O`** | Turn your phone's physical screen **OFF** (keeps DeX running) |
| **`Alt + Shift + O`** | Turn your phone's physical screen **ON** |

---

## Building `DeXLauncher.exe` from Source

With the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) installed on Windows:

```powershell
dotnet publish src/DeXLauncher/DeXLauncher.csproj -c Release -r win-x64 -o publish
```

The single-file executable is written to `publish/DeXLauncher.exe`. Releases are built and attached automatically via GitHub Actions (`.github/workflows/release.yml`) whenever a `v*` tag is pushed.

---

## Troubleshooting

- **Blank grey/black window:** Both `DeXLauncher.exe` and `Launch_DeX.bat` send `KEYCODE_WAKEUP` before launching. Unlock your phone once and accept any debugging prompt.
- **Cannot connect / scan finds nothing:** Verify PC and phone are on the **same Wi-Fi** (disable VPNs and AP/client isolation). After a reboot, plug in USB once or use **Pair Without USB**.
- **Lag or stutter on weak Wi-Fi:** Turn off **Sharp H.265 + High Bitrate (25 Mbps)** in `DeXLauncher.exe`, or run `Launch_DeX.bat lowlatency`.
- **Unknown option `--vd-desktop-mode`:** Delete any outdated `scrcpy\` folder (or update your `PATH` copy) and relaunch to auto-download **scrcpy 5.2+**.

---

## Credits & License

- Powered by [**Genymobile/scrcpy**](https://github.com/Genymobile/scrcpy), licensed under the **Apache License 2.0**. All credit for `scrcpy`, virtual displays, and `--vd-desktop-mode` goes to Romain Vimont and the `scrcpy` contributors.
- `samsung-dex-wireless-launcher` is licensed under the **MIT License** — see [LICENSE](LICENSE).
