# Samsung DeX Wireless Launcher

A **true 1-click, zero-prompt Samsung DeX for PC replacement** for Windows 10/11 — built for Galaxy phones running **One UI 8 & 9+** and powered by [**Genymobile/scrcpy 5.2+**](https://github.com/Genymobile/scrcpy).

**Double-click `Launch_DeX.bat` → automatic setup → automatic connection → Samsung DeX opens.** No menus, no `Y/N` prompts, no typing commands.

---

## How It Works (1-Click Zero-Prompt Flow)

1. **Silent Auto-Download (~5 seconds on first run)**
   - Searches the launcher folder, `scrcpy\`, `scrcpy-win*\`, and your system `PATH` for `scrcpy.exe`.
   - If missing, immediately downloads and extracts the latest official `scrcpy-win64-*.zip` release from GitHub into `scrcpy\`, flattens nested folders, and cleans up the `.zip` — with no confirmation prompt.
2. **Automatic Desktop Shortcut**
   - Creates `Desktop\Samsung DeX.lnk` on first run using `scrcpy.exe` as its icon.
3. **Fully Automatic Device Discovery**
   - **Priority 1 — USB Plugged In:** Detects an authorized USB Galaxy phone, enables `adb tcpip 5555`, extracts its Wi-Fi IP from `adb shell ip route`, saves it to `last_ip.txt`, tells you when it is safe to unplug, and launches DeX wirelessly.
   - **Priority 2 — Saved Wi-Fi IP:** If no USB cable is plugged in, automatically tries your last connected address from `last_ip.txt`.
   - **Priority 3 — Automatic Subnet Scan:** If the saved IP is missing or unreachable, runs a fast parallel `/24` TCP port `5555` scan in the background to find your Samsung Galaxy device automatically.
   - **Priority 4 — Manual Fallback (Only If Everything Above Fails):** Prompts you to plug in USB once or enter your phone's IP / `IP:Port`.
4. **Instant Launch & Wake-Up Fix**
   - Sends `adb shell input keyevent KEYCODE_WAKEUP` right before launch so the Galaxy virtual display wakes immediately instead of sitting on a blank grey/black screen.
   - Launches straight into `1080p` desktop mode (`--new-display=1920x1080/160 --vd-desktop-mode --stay-awake`).

---

## Quick Start

1. Download **`Launch_DeX.bat`** from the [Releases](../../releases) page (or clone this repository).
2. Double-click **`Launch_DeX.bat`** — that's it!
3. On your very first use (or after a phone reboot), plug in your Galaxy phone via USB once so wireless mode enables automatically. Next time, just double-click **`Samsung DeX`** on your Desktop with no cables needed.

---

## Optional Power-User Flags

Normal double-clicking launches **1080p Wireless** immediately. Power users can also pass optional arguments (or create a second shortcut):

| Command | Mode | Added Flags |
| :--- | :--- | :--- |
| `Launch_DeX.bat` | **Standard 1080p Wireless** *(default)* | `--new-display=1920x1080/160 --vd-desktop-mode --stay-awake` |
| `Launch_DeX.bat 2k` | **Crisp 2K / QHD** | `--new-display=2560x1440/213` |
| `Launch_DeX.bat screenoff` | **Battery Saver (Phone Screen Off)** | `--turn-screen-off` |
| `Launch_DeX.bat lowlatency` | **Weak Wi-Fi / Low-Latency** | `-b 8M --max-fps 60` |

Flags can be combined, for example: `Launch_DeX.bat 2k screenoff`.

---

## One-Time Phone Setup (Samsung One UI 8 & 9+)

1. Open **Settings → About phone → Software information**.
2. Tap **Build number** 7 times to unlock **Developer options**.
3. Go to **Settings → Developer options** and enable **USB debugging**.
4. *(Optional, cable-free)* Enable **Wireless debugging** if you prefer entering an `IP:Port` manually when USB isn't handy.
5. Connect your PC and Galaxy phone to the **same Wi-Fi network** (5 GHz or Wi-Fi 6 recommended).
6. When prompted *"Allow USB debugging?"*, check **Always allow from this computer** and tap **Allow**.

> **Tip:** Android resets `adb tcpip 5555` after a phone restart. If your phone rebooted, plug in via USB once and double-click `Launch_DeX.bat` — wireless mode re-enables automatically.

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

- **Blank grey/black window:**
  - `v1.2.0` automatically sends `KEYCODE_WAKEUP` before launching `scrcpy`. If your phone is locked or showing a prompt, unlock it once and tap **Allow**.
- **Cannot auto-detect phone:**
  - Ensure PC and Galaxy phone are on the **same Wi-Fi network** (disable VPNs and router AP/client isolation).
  - Plug in via USB once after rebooting your phone so port `5555` is re-enabled.
- **Unknown option `--vd-desktop-mode`:**
  - Delete any old `scrcpy\` folder (or update your `PATH` copy) and double-click `Launch_DeX.bat` to auto-download **scrcpy 5.2+**.
- **Lag or stutter on weak Wi-Fi:**
  - Run `Launch_DeX.bat lowlatency` (`-b 8M --max-fps 60`) or connect to a 5 GHz Wi-Fi band.

---

## Credits & License

- Powered by [**Genymobile/scrcpy**](https://github.com/Genymobile/scrcpy), licensed under the **Apache License 2.0**. All credit for `scrcpy`, virtual displays, and `--vd-desktop-mode` goes to Romain Vimont and the `scrcpy` contributors.
- `samsung-dex-wireless-launcher` is licensed under the **MIT License** — see [LICENSE](LICENSE).
