@echo off
setlocal EnableExtensions DisableDelayedExpansion
title Samsung DeX Wireless Launcher

:: ============================================================
::  Samsung DeX Wireless Launcher (One UI 8 & 9+)
::  Powered by Genymobile/scrcpy 5.2+
:: ============================================================

set "APP_DIR=%~dp0"
set "BAT_PATH=%~f0"
set "LAST_IP_FILE=%APP_DIR%last_ip.txt"
set "SHORTCUT_PATH=%USERPROFILE%\Desktop\Samsung DeX.lnk"
set "SCRCPY_EXE="
set "ADB_EXE="
set "USB_SERIAL="
set "TARGET="
set "LAST_IP="
set "PRESET_CHOICE="
set "PRESET_ARGS="
set "PRESET_NAME="
set "IS_IP_PORT=0"

cls
echo ============================================================
echo   Samsung DeX Wireless Launcher  (v1.1.0)
echo   One UI 8 ^& 9+  ^|  Plug ^& Play  ^|  Powered by scrcpy 5.2+
echo ============================================================
echo.

:: ------------------------------------------------------------
::  1. Locate scrcpy.exe (or offer auto-download)
:: ------------------------------------------------------------
call :find_scrcpy
if defined SCRCPY_EXE goto :scrcpy_ready

echo [!] scrcpy.exe was not found in this folder or on your PATH.
echo.
set "DL_CHOICE="
set /p "DL_CHOICE=scrcpy 5.2+ not found. Download latest Windows x64 release automatically? [Y/N]: "
if /i not "%DL_CHOICE%"=="Y" goto :scrcpy_missing

echo.
echo [*] Fetching latest Genymobile/scrcpy Windows x64 release...
set "DEX_APP_DIR=%APP_DIR%"
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference = 'Stop';" ^
  "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12;" ^
  "$appDir = $env:DEX_APP_DIR.TrimEnd('\');" ^
  "$destDir = Join-Path $appDir 'scrcpy';" ^
  "$apiUrl = 'https://api.github.com/repos/Genymobile/scrcpy/releases/latest';" ^
  "$release = Invoke-RestMethod -Uri $apiUrl -Headers @{ 'User-Agent' = 'samsung-dex-wireless-launcher' };" ^
  "$asset = $release.assets | Where-Object { $_.name -match '^scrcpy-win64-.*\.zip$' } | Select-Object -First 1;" ^
  "if (-not $asset) { throw 'Could not find a scrcpy-win64-*.zip asset in the latest GitHub release.' }" ^
  "$zipPath = Join-Path $appDir $asset.name;" ^
  "Write-Host ('[*] Downloading ' + $asset.name + ' (' + $release.tag_name + ')...');" ^
  "Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zipPath -UseBasicParsing;" ^
  "if (-not (Test-Path $destDir)) { New-Item -ItemType Directory -Path $destDir -Force | Out-Null }" ^
  "Write-Host '[*] Extracting archive into scrcpy\...';" ^
  "Expand-Archive -Path $zipPath -DestinationPath $destDir -Force;" ^
  "if (-not (Test-Path (Join-Path $destDir 'scrcpy.exe'))) {" ^
  "  $nested = Get-ChildItem -Path $destDir -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'scrcpy.exe') } | Select-Object -First 1;" ^
  "  if ($nested) {" ^
  "    Get-ChildItem -Path $nested.FullName -Force | Move-Item -Destination $destDir -Force;" ^
  "    Remove-Item -Path $nested.FullName -Recurse -Force;" ^
  "  }" ^
  "}" ^
  "Remove-Item -Path $zipPath -Force -ErrorAction SilentlyContinue;" ^
  "Write-Host '[+] scrcpy installed successfully.'"

if errorlevel 1 (
    echo.
    echo [ERROR] Automatic download failed.
    goto :scrcpy_missing
)

call :find_scrcpy
if not defined SCRCPY_EXE (
    echo.
    echo [ERROR] Extraction completed, but scrcpy.exe could not be found.
    goto :scrcpy_missing
)

:scrcpy_ready
echo [+] Using scrcpy: %SCRCPY_EXE%
echo [+] Using adb:    %ADB_EXE%
echo.

if not exist "%ADB_EXE%" (
    where "%ADB_EXE%" >nul 2>&1
    if errorlevel 1 (
        echo [ERROR] adb.exe was not found next to scrcpy.exe or in PATH.
        echo         Please install Android Platform-Tools or use the official scrcpy zip.
        pause
        exit /b 1
    )
)

:: ------------------------------------------------------------
::  2. Auto-create Desktop Shortcut on first run
:: ------------------------------------------------------------
if not exist "%SHORTCUT_PATH%" (
    if exist "%USERPROFILE%\Desktop" (
        set "DEX_APP_DIR=%APP_DIR%"
        set "DEX_BAT_PATH=%BAT_PATH%"
        set "DEX_SCRCPY_EXE=%SCRCPY_EXE%"
        set "DEX_SHORTCUT_PATH=%SHORTCUT_PATH%"
        powershell -NoProfile -ExecutionPolicy Bypass -Command ^
          "$wsh = New-Object -ComObject WScript.Shell;" ^
          "$sc = $wsh.CreateShortcut($env:DEX_SHORTCUT_PATH);" ^
          "$sc.TargetPath = $env:DEX_BAT_PATH;" ^
          "$sc.WorkingDirectory = $env:DEX_APP_DIR.TrimEnd('\');" ^
          "$sc.IconLocation = ($env:DEX_SCRCPY_EXE + ',0');" ^
          "$sc.Description = 'Launch Samsung DeX Wirelessly via scrcpy';" ^
          "$sc.Save()" >nul 2>&1
        if not errorlevel 1 (
            echo [+] Created Desktop shortcut: Samsung DeX.lnk
            echo.
        )
    )
)

:: ------------------------------------------------------------
::  3. Automatic USB-to-Wi-Fi Bridge & IP Detection
:: ------------------------------------------------------------
echo [*] Checking for USB-connected Galaxy device...
"%ADB_EXE%" start-server >nul 2>&1

set "TMP_DEVICES=%TEMP%\dex_adb_devices_%RANDOM%.txt"
"%ADB_EXE%" devices > "%TMP_DEVICES%" 2>nul
for /f "usebackq tokens=1,2" %%A in ("%TMP_DEVICES%") do (
    if /i "%%B"=="device" (
        echo(%%A| findstr /c:":" /c:"_adb-tls-connect" /c:"emulator-" >nul
        if errorlevel 1 (
            if not defined USB_SERIAL set "USB_SERIAL=%%A"
        )
    )
)
if exist "%TMP_DEVICES%" del /q "%TMP_DEVICES%" >nul 2>&1

if not defined USB_SERIAL goto :no_usb

echo [*] USB device detected: %USB_SERIAL%
echo [*] Enabling wireless ADB on port 5555...
"%ADB_EXE%" -s "%USB_SERIAL%" tcpip 5555 >nul 2>&1
if errorlevel 1 (
    echo [!] Failed to enable TCP/IP mode over USB. Continuing to manual IP prompt...
    echo.
    goto :ip_prompt
)

:: Wait briefly for adbd to restart in TCP/IP mode, then extract Wi-Fi IPv4 via ip route
set "TMP_IP=%TEMP%\dex_usb_ip_%RANDOM%.txt"
if exist "%TMP_IP%" del /q "%TMP_IP%" >nul 2>&1
set "DEX_ADB_EXE=%ADB_EXE%"
set "DEX_USB_SERIAL=%USB_SERIAL%"
set "DEX_IP_OUT=%TMP_IP%"

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference = 'SilentlyContinue';" ^
  "$adb = $env:DEX_ADB_EXE;" ^
  "$ser = $env:DEX_USB_SERIAL;" ^
  "$foundIp = $null;" ^
  "for ($attempt = 0; $attempt -lt 4; $attempt++) {" ^
  "  Start-Sleep -Milliseconds 700;" ^
  "  $out = & $adb -s $ser shell ip route 2>$null;" ^
  "  if ($out) {" ^
  "    $wlan = $out | Where-Object { $_ -match 'wlan' -and $_ -match '\bsrc\s+(\d{1,3}(?:\.\d{1,3}){3})' } | Select-Object -First 1;" ^
  "    if ($wlan -and ($wlan -match '\bsrc\s+(\d{1,3}(?:\.\d{1,3}){3})')) { $foundIp = $Matches[1]; break }" ^
  "    $any = $out | Where-Object { $_ -match '\bsrc\s+(\d{1,3}(?:\.\d{1,3}){3})' -and $_ -notmatch '\bsrc\s+127\.' } | Select-Object -First 1;" ^
  "    if ($any -and ($any -match '\bsrc\s+(\d{1,3}(?:\.\d{1,3}){3})')) { $foundIp = $Matches[1]; break }" ^
  "  }" ^
  "}" ^
  "if ($foundIp) { Set-Content -Path $env:DEX_IP_OUT -Value $foundIp -NoNewline }"

if exist "%TMP_IP%" (
    for /f "usebackq delims=" %%I in ("%TMP_IP%") do (
        if not defined TARGET set "TARGET=%%I"
    )
    del /q "%TMP_IP%" >nul 2>&1
)

if defined TARGET (
    >"%LAST_IP_FILE%" echo(%TARGET%
    echo.
    echo ============================================================
    echo   USB detected! Wireless mode enabled for %TARGET%.
    echo   You can unplug your USB cable now.
    echo ============================================================
    echo.
    timeout /t 2 /nobreak >nul
    goto :preset_menu
)

echo [!] USB wireless mode enabled, but could not detect a Wi-Fi IP.
echo     Make sure your phone is connected to Wi-Fi, then enter its IP below.
echo.

:no_usb
echo [*] No authorized USB device detected. Switching to wireless connect.
echo.

:: ------------------------------------------------------------
::  4. Smart IP Prompt & Auto-Subnet Scan
:: ------------------------------------------------------------
:ip_prompt
set "LAST_IP="
if exist "%LAST_IP_FILE%" (
    for /f "usebackq tokens=* delims=" %%L in ("%LAST_IP_FILE%") do (
        if not defined LAST_IP set "LAST_IP=%%L"
    )
)

echo Enter your Galaxy phone's address:
echo   - Plain IP:          192.168.1.42        (uses port 5555)
echo   - Wireless Debug:    192.168.1.42:41235  (Android 11+ IP:Port)
echo   - Auto-discover:     scan                (probes local /24 for port 5555)
if defined LAST_IP (
    echo   - Quick reconnect:   press Enter for %LAST_IP%
)
echo.

set "USER_INPUT="
if defined LAST_IP (
    set /p "USER_INPUT=Phone IP / IP:Port / scan [%LAST_IP%]: "
) else (
    set /p "USER_INPUT=Phone IP / IP:Port / scan: "
)

call :trim_input

if not defined USER_INPUT (
    if defined LAST_IP (
        set "TARGET=%LAST_IP%"
        goto :save_and_continue
    )
    echo.
    echo [!] Please enter an IP address, IP:Port, or type scan.
    echo.
    goto :ip_prompt
)

if /i "%USER_INPUT%"=="scan" goto :subnet_scan

set "TARGET=%USER_INPUT%"
goto :save_and_continue

:subnet_scan
echo.
echo [*] Scanning your local /24 network for Android devices on port 5555...
set "SCAN_RESULT="
set "TMP_SCAN=%TEMP%\dex_scan_%RANDOM%.txt"
if exist "%TMP_SCAN%" del /q "%TMP_SCAN%" >nul 2>&1
set "DEX_SCAN_OUT=%TMP_SCAN%"
set "DEX_ADB_EXE=%ADB_EXE%"

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference = 'SilentlyContinue';" ^
  "$route = Get-NetRoute -DestinationPrefix '0.0.0.0/0' | Sort-Object RouteMetric, InterfaceMetric | Select-Object -First 1;" ^
  "$myIp = $null;" ^
  "if ($route) {" ^
  "  $myIp = (Get-NetIPAddress -InterfaceIndex $route.InterfaceIndex -AddressFamily IPv4 | Where-Object { $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' } | Select-Object -First 1).IPAddress;" ^
  "}" ^
  "if (-not $myIp) {" ^
  "  $myIp = (Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' } | Select-Object -First 1).IPAddress;" ^
  "}" ^
  "if (-not $myIp) { Write-Host '[!] Could not determine local IPv4 address.'; exit 2 }" ^
  "$parts = $myIp -split '\.';" ^
  "$prefix = ($parts[0..2] -join '.');" ^
  "$myLast = [int]$parts[3];" ^
  "Write-Host ('[*] PC IP: ' + $myIp + '  |  Probing ' + $prefix + '.1-254:5555...');" ^
  "$probes = @();" ^
  "1..254 | ForEach-Object {" ^
  "  if ($_ -ne $myLast) {" ^
  "    $ip = $prefix + '.' + $_;" ^
  "    $client = New-Object System.Net.Sockets.TcpClient;" ^
  "    try {" ^
  "      $ar = $client.BeginConnect($ip, 5555, $null, $null);" ^
  "      $probes += [pscustomobject]@{ IP = $ip; Octet = $_; Client = $client; AR = $ar };" ^
  "    } catch { $client.Close() }" ^
  "  }" ^
  "};" ^
  "$deadline = (Get-Date).AddMilliseconds(1200);" ^
  "while ((Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 100 }" ^
  "$found = @();" ^
  "foreach ($p in $probes) {" ^
  "  try {" ^
  "    if ($p.AR.IsCompleted -and $p.Client.Connected) {" ^
  "      $p.Client.EndConnect($p.AR);" ^
  "      $found += $p.IP;" ^
  "    }" ^
  "  } catch {}" ^
  "  finally { $p.Client.Close() }" ^
  "}" ^
  "if ($found.Count -eq 0) { exit 1 }" ^
  "$adb = $env:DEX_ADB_EXE;" ^
  "$samsung = @();" ^
  "foreach ($ip in $found) {" ^
  "  $tag = 'ADB port 5555 open';" ^
  "  if ($adb) {" ^
  "    & $adb connect ($ip + ':5555') 2>&1 | Out-Null;" ^
  "    $mfg = (& $adb -s ($ip + ':5555') shell getprop ro.product.manufacturer 2>$null);" ^
  "    $model = (& $adb -s ($ip + ':5555') shell getprop ro.product.model 2>$null);" ^
  "    if ($mfg) { $mfg = $mfg.Trim() }" ^
  "    if ($model) { $model = $model.Trim() }" ^
  "    if ($mfg -match 'samsung') { $tag = ('Samsung Galaxy ' + $model).Trim(); $samsung += $ip }" ^
  "    elseif ($mfg -or $model) { $tag = ($mfg + ' ' + $model).Trim() }" ^
  "  }" ^
  "  Write-Host ('    [FOUND] ' + $ip + '  (' + $tag + ')');" ^
  "}" ^
  "if ($samsung.Count -eq 1) { Set-Content -Path $env:DEX_SCAN_OUT -Value $samsung[0] -NoNewline; exit 0 }" ^
  "if ($found.Count -eq 1) { Set-Content -Path $env:DEX_SCAN_OUT -Value $found[0] -NoNewline; exit 0 }" ^
  "Write-Host '';" ^
  "for ($i = 0; $i -lt $found.Count; $i++) { Write-Host ('    [' + ($i + 1) + '] ' + $found[$i]) }" ^
  "$pick = Read-Host 'Select device number (or press Enter to cancel)';" ^
  "if ($pick -match '^\d+$' -and [int]$pick -ge 1 -and [int]$pick -le $found.Count) {" ^
  "  Set-Content -Path $env:DEX_SCAN_OUT -Value $found[[int]$pick - 1] -NoNewline; exit 0" ^
  "}" ^
  "exit 3"

if exist "%TMP_SCAN%" (
    for /f "usebackq delims=" %%S in ("%TMP_SCAN%") do set "SCAN_RESULT=%%S"
    del /q "%TMP_SCAN%" >nul 2>&1
)

if defined SCAN_RESULT (
    set "TARGET=%SCAN_RESULT%"
    echo.
    echo [+] Auto-selected device: %TARGET%
    echo.
    goto :save_and_continue
)

echo.
echo [!] No devices responded on port 5555.
echo     Tip: Connect via USB once, or enter Wireless Debugging IP:Port manually.
echo.
goto :ip_prompt

:save_and_continue
>"%LAST_IP_FILE%" echo(%TARGET%

:: ------------------------------------------------------------
::  5. Display, FPS & Battery Presets Menu
:: ------------------------------------------------------------
:preset_menu
echo ============================================================
echo   Select Display / Performance Preset  (Target: %TARGET%)
echo ============================================================
echo   [1] Standard 1080p Wireless       - 1920x1080 / 160 dpi
echo   [2] Crisp 2K / QHD                - 2560x1440 / 213 dpi
echo   [3] Battery Saver (Screen Off)    - 1080p, phone screen off
echo   [4] Low-Latency / Weak Wi-Fi      - 1080p, 8 Mbps, 60 fps
echo.
set "PRESET_CHOICE="
set /p "PRESET_CHOICE=Choose preset [1-4] (default 1): "

if not defined PRESET_CHOICE set "PRESET_CHOICE=1"
if "%PRESET_CHOICE%"=="1" (
    set "PRESET_NAME=Standard 1080p Wireless"
    set "PRESET_ARGS=--new-display=1920x1080/160 --vd-desktop-mode --stay-awake"
    goto :launch_dex
)
if "%PRESET_CHOICE%"=="2" (
    set "PRESET_NAME=Crisp 2K / QHD"
    set "PRESET_ARGS=--new-display=2560x1440/213 --vd-desktop-mode --stay-awake"
    goto :launch_dex
)
if "%PRESET_CHOICE%"=="3" (
    set "PRESET_NAME=Battery Saver (Phone Screen Off)"
    set "PRESET_ARGS=--new-display=1920x1080/160 --vd-desktop-mode --stay-awake --turn-screen-off"
    goto :launch_dex
)
if "%PRESET_CHOICE%"=="4" (
    set "PRESET_NAME=Low-Latency / Weak Wi-Fi"
    set "PRESET_ARGS=--new-display=1920x1080/160 --vd-desktop-mode --stay-awake -b 8M --max-fps 60"
    goto :launch_dex
)

echo.
echo [!] Invalid choice "%PRESET_CHOICE%". Please enter 1, 2, 3, or 4.
echo.
goto :preset_menu

:: ------------------------------------------------------------
::  6. Clean Connect & Launch scrcpy
:: ------------------------------------------------------------
:launch_dex
echo.
echo [*] Clearing stale wireless ADB sessions...
"%ADB_EXE%" disconnect >nul 2>&1

set "IS_IP_PORT=0"
echo(%TARGET%| findstr /c:":" >nul
if not errorlevel 1 set "IS_IP_PORT=1"

echo [*] Launching %PRESET_NAME%...
echo     Shortcuts: Alt+F = Fullscreen  ^|  Alt+O = Screen Off  ^|  Alt+Shift+O = Screen On
echo.

if "%IS_IP_PORT%"=="1" (
    echo [*] Connecting to %TARGET%...
    "%ADB_EXE%" connect "%TARGET%"
    echo.
    "%SCRCPY_EXE%" -s "%TARGET%" %PRESET_ARGS%
) else (
    "%SCRCPY_EXE%" "--tcpip=%TARGET%" %PRESET_ARGS%
)

set "SCRCPY_RC=%ERRORLEVEL%"
if "%SCRCPY_RC%"=="0" goto :done_ok

echo.
echo ============================================================
echo   [ERROR] scrcpy exited with code %SCRCPY_RC%
echo ============================================================
echo   Troubleshooting checklist:
echo     1. Confirm PC and Galaxy phone are on the SAME Wi-Fi network
echo        (turn off VPNs and router AP/client isolation).
echo     2. If the phone restarted, connect via USB once and re-run
echo        this script (Android resets tcpip 5555 on reboot), or enter
echo        the current Wireless Debugging IP:Port from Developer options.
echo     3. Unlock your phone and tap "Allow" if prompted for debugging.
echo     4. Ensure scrcpy is v5.2 or newer (--vd-desktop-mode support).
echo     5. Try preset [4] Low-Latency / Weak Wi-Fi if stream drops.
echo ============================================================
echo.
pause
exit /b %SCRCPY_RC%

:done_ok
echo.
echo [+] Samsung DeX session closed cleanly.
exit /b 0

:scrcpy_missing
echo.
echo Download scrcpy 5.2+ for Windows x64 manually from:
echo   https://github.com/Genymobile/scrcpy/releases/latest
echo Extract it next to Launch_DeX.bat (or into a "scrcpy" subfolder),
echo then run this script again.
echo.
pause
exit /b 1

:: ------------------------------------------------------------
::  Helper: Trim leading and trailing spaces from USER_INPUT
:: ------------------------------------------------------------
:trim_input
if not defined USER_INPUT exit /b 0
for /f "tokens=* delims= " %%T in ("%USER_INPUT%") do set "USER_INPUT=%%T"
if not defined USER_INPUT exit /b 0
:trim_input_right
if "%USER_INPUT:~-1%"==" " (
    set "USER_INPUT=%USER_INPUT:~0,-1%"
    goto :trim_input_right
)
exit /b 0

:: ------------------------------------------------------------
::  Helper: Search for scrcpy.exe and matching adb.exe
:: ------------------------------------------------------------
:find_scrcpy
set "SCRCPY_EXE="
set "ADB_EXE="

if exist "%APP_DIR%scrcpy.exe" (
    set "SCRCPY_EXE=%APP_DIR%scrcpy.exe"
    goto :resolve_adb
)
if exist "%APP_DIR%scrcpy\scrcpy.exe" (
    set "SCRCPY_EXE=%APP_DIR%scrcpy\scrcpy.exe"
    goto :resolve_adb
)
for /d %%D in ("%APP_DIR%scrcpy-win*") do (
    if not defined SCRCPY_EXE (
        if exist "%%~fD\scrcpy.exe" set "SCRCPY_EXE=%%~fD\scrcpy.exe"
    )
)
if defined SCRCPY_EXE goto :resolve_adb

for /f "usebackq delims=" %%P in (`where scrcpy.exe 2^>nul`) do (
    if not defined SCRCPY_EXE set "SCRCPY_EXE=%%~fP"
)
if not defined SCRCPY_EXE exit /b 1

:resolve_adb
for %%F in ("%SCRCPY_EXE%") do (
    if exist "%%~dpFadb.exe" set "ADB_EXE=%%~dpFadb.exe"
)
if not defined ADB_EXE (
    for /f "usebackq delims=" %%A in (`where adb.exe 2^>nul`) do (
        if not defined ADB_EXE set "ADB_EXE=%%~fA"
    )
)
if not defined ADB_EXE set "ADB_EXE=adb.exe"
exit /b 0
