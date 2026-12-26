@echo off
setlocal EnableExtensions DisableDelayedExpansion
title Samsung DeX Wireless Launcher

:: ============================================================
::  Samsung DeX Wireless Launcher  (v2.0.0)
::  1-Click Zero-Prompt Mode  |  One UI 8 & 9+  |  scrcpy 5.2+
:: ============================================================

set "APP_DIR=%~dp0"
set "BAT_PATH=%~f0"
set "LAST_IP_FILE=%APP_DIR%last_ip.txt"
set "SHORTCUT_PATH=%USERPROFILE%\Desktop\Samsung DeX.lnk"
set "SCRCPY_EXE="
set "ADB_EXE="
set "USB_SERIAL="
set "TARGET="
set "ADB_TARGET="
set "LAST_IP="
set "TRY_TARGET="
set "RES=1920x1080/160"
set "VIDEO_ARGS=--video-codec=h265 --video-bit-rate=25M"
set "EXTRA_ARGS="
set "MODE_LABEL=1080p H.265 Wireless"

:: Parse optional power-user CLI flags (e.g. Launch_DeX.bat 2k screenoff)
call :parse_args %*

cls
echo ============================================================
echo   Samsung DeX Wireless Launcher  (v2.0.0)
echo   1-Click Zero-Prompt Mode  ^|  Powered by scrcpy 5.2+
echo ============================================================
echo.

:: ------------------------------------------------------------
::  1. Locate scrcpy.exe (or silent auto-download)
:: ------------------------------------------------------------
call :find_scrcpy
if defined SCRCPY_EXE goto :scrcpy_ready

echo [*] First-time setup: Downloading scrcpy automatically (takes ~5 seconds)...
set "DEX_APP_DIR=%APP_DIR%"
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference = 'Stop';" ^
  "$ProgressPreference = 'SilentlyContinue';" ^
  "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12;" ^
  "$appDir = $env:DEX_APP_DIR.TrimEnd('\');" ^
  "$destDir = Join-Path $appDir 'scrcpy';" ^
  "$apiUrl = 'https://api.github.com/repos/Genymobile/scrcpy/releases/latest';" ^
  "$release = Invoke-RestMethod -Uri $apiUrl -Headers @{ 'User-Agent' = 'samsung-dex-wireless-launcher' };" ^
  "$asset = $release.assets | Where-Object { $_.name -match '^scrcpy-win64-.*\.zip$' } | Select-Object -First 1;" ^
  "if (-not $asset) { throw 'Could not find a scrcpy-win64-*.zip asset in the latest GitHub release.' }" ^
  "$zipPath = Join-Path $appDir $asset.name;" ^
  "Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zipPath -UseBasicParsing;" ^
  "if (-not (Test-Path $destDir)) { New-Item -ItemType Directory -Path $destDir -Force | Out-Null }" ^
  "Expand-Archive -Path $zipPath -DestinationPath $destDir -Force;" ^
  "if (-not (Test-Path (Join-Path $destDir 'scrcpy.exe'))) {" ^
  "  $nested = Get-ChildItem -Path $destDir -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'scrcpy.exe') } | Select-Object -First 1;" ^
  "  if ($nested) {" ^
  "    Get-ChildItem -Path $nested.FullName -Force | Move-Item -Destination $destDir -Force;" ^
  "    Remove-Item -Path $nested.FullName -Recurse -Force;" ^
  "  }" ^
  "}" ^
  "Remove-Item -Path $zipPath -Force -ErrorAction SilentlyContinue;" ^
  "Write-Host ('[+] Installed scrcpy ' + $release.tag_name + '.')"

if errorlevel 1 (
    echo.
    echo [ERROR] Automatic scrcpy download failed.
    goto :scrcpy_missing
)

call :find_scrcpy
if not defined SCRCPY_EXE (
    echo.
    echo [ERROR] Download finished, but scrcpy.exe was not found.
    goto :scrcpy_missing
)

:scrcpy_ready
if not exist "%ADB_EXE%" (
    where "%ADB_EXE%" >nul 2>&1
    if errorlevel 1 (
        echo [ERROR] adb.exe was not found next to scrcpy.exe or in PATH.
        echo         Please check your scrcpy installation and try again.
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
        )
    )
)

"%ADB_EXE%" start-server >nul 2>&1

:: ------------------------------------------------------------
::  3. Automatic Device Discovery Chain (Zero Prompts)
:: ------------------------------------------------------------
:discovery_start
set "USB_SERIAL="
set "TARGET="
set "ADB_TARGET="
set "LAST_IP="
set "TRY_TARGET="

:: --- Priority 1: Authorized USB device plugged in ---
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

if not defined USB_SERIAL goto :try_saved_ip

echo [*] USB Galaxy device detected (%USB_SERIAL%). Enabling wireless mode...
"%ADB_EXE%" -s "%USB_SERIAL%" tcpip 5555 >nul 2>&1
if errorlevel 1 (
    echo [!] Could not switch USB device to TCP/IP mode. Trying wireless fallback...
    goto :try_saved_ip
)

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
    echo [+] Wireless mode enabled! You can unplug your USB cable now.
    echo [*] Connecting wirelessly to %TARGET%:5555...
    "%ADB_EXE%" disconnect >nul 2>&1
    set "ADB_TARGET=%TARGET%:5555"
    call :connect_adb_retry
    goto :launch_dex
)

echo [!] USB wireless mode enabled, but no Wi-Fi IP found. Make sure Wi-Fi is ON.

:: --- Priority 2: Saved Wi-Fi IP from last_ip.txt ---
:try_saved_ip
if not exist "%LAST_IP_FILE%" goto :try_auto_scan

for /f "usebackq tokens=* delims=" %%L in ("%LAST_IP_FILE%") do (
    if not defined LAST_IP set "LAST_IP=%%L"
)
if not defined LAST_IP goto :try_auto_scan

set "USER_INPUT=%LAST_IP%"
call :trim_input
set "LAST_IP=%USER_INPUT%"
if not defined LAST_IP goto :try_auto_scan

call :normalize_target "%LAST_IP%"
echo [*] Connecting to saved Galaxy IP (%TRY_TARGET%)...
"%ADB_EXE%" disconnect >nul 2>&1
"%ADB_EXE%" connect "%TRY_TARGET%" >nul 2>&1

call :check_adb_connected "%TRY_TARGET%"
if not errorlevel 1 (
    set "ADB_TARGET=%TRY_TARGET%"
    goto :launch_dex
)

:: --- Priority 3: Automatic parallel /24 subnet scan (port 5555) ---
:try_auto_scan
echo [*] Auto-scanning your Wi-Fi network for your Galaxy phone...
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
  "if (-not $myIp) { exit 2 }" ^
  "$parts = $myIp -split '\.';" ^
  "$prefix = ($parts[0..2] -join '.');" ^
  "$myLast = [int]$parts[3];" ^
  "$probes = @();" ^
  "1..254 | ForEach-Object {" ^
  "  if ($_ -ne $myLast) {" ^
  "    $ip = $prefix + '.' + $_;" ^
  "    $client = New-Object System.Net.Sockets.TcpClient;" ^
  "    try {" ^
  "      $ar = $client.BeginConnect($ip, 5555, $null, $null);" ^
  "      $probes += [pscustomobject]@{ IP = $ip; Client = $client; AR = $ar };" ^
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
  "  $endpoint = $ip + ':5555';" ^
  "  & $adb connect $endpoint 2>&1 | Out-Null;" ^
  "  $mfg = (& $adb -s $endpoint shell getprop ro.product.manufacturer 2>$null);" ^
  "  if ($mfg -and ($mfg.Trim() -match 'samsung')) { $samsung += $ip }" ^
  "}" ^
  "$picked = $null;" ^
  "if ($samsung.Count -ge 1) { $picked = $samsung[0] }" ^
  "elseif ($found.Count -eq 1) { $picked = $found[0] }" ^
  "foreach ($ip in $found) {" ^
  "  if ($ip -ne $picked) { & $adb disconnect ($ip + ':5555') 2>&1 | Out-Null }" ^
  "}" ^
  "if ($picked) { Set-Content -Path $env:DEX_SCAN_OUT -Value $picked -NoNewline; exit 0 }" ^
  "exit 1"

set "TARGET="
if exist "%TMP_SCAN%" (
    for /f "usebackq delims=" %%S in ("%TMP_SCAN%") do set "TARGET=%%S"
    del /q "%TMP_SCAN%" >nul 2>&1
)

if defined TARGET (
    >"%LAST_IP_FILE%" echo(%TARGET%
    set "ADB_TARGET=%TARGET%:5555"
    echo [+] Found Galaxy phone at %TARGET%!
    goto :launch_dex
)

:: --- Priority 4: Manual fallback (only if USB, saved IP, and scan all failed) ---
:manual_fallback
echo.
echo Could not auto-detect your Galaxy phone. Plug in USB once OR type your phone's IP:
echo   (Or plug in USB now and just press Enter to retry automatically.)
echo.
set "USER_INPUT="
set /p "USER_INPUT=Phone IP (or IP:Port): "
call :trim_input

if not defined USER_INPUT (
    echo.
    goto :discovery_start
)

>"%LAST_IP_FILE%" echo(%USER_INPUT%
call :normalize_target "%USER_INPUT%"
set "ADB_TARGET=%TRY_TARGET%"
echo [*] Connecting to %ADB_TARGET%...
"%ADB_EXE%" disconnect >nul 2>&1
"%ADB_EXE%" connect "%ADB_TARGET%"

:: ------------------------------------------------------------
::  4. Wake Virtual Display & Launch Samsung DeX
:: ------------------------------------------------------------
:launch_dex
echo [*] Waking Galaxy display to prevent blank screen...
"%ADB_EXE%" -s "%ADB_TARGET%" shell input keyevent KEYCODE_WAKEUP >nul 2>&1

echo [+] Launching Samsung DeX (%MODE_LABEL%) on %ADB_TARGET%...
echo     Shortcuts: Alt+F = Fullscreen  ^|  Alt+O = Phone Screen Off  ^|  Alt+Shift+O = On
echo.

"%SCRCPY_EXE%" -s "%ADB_TARGET%" --new-display=%RES% --vd-desktop-mode %VIDEO_ARGS% --stay-awake%EXTRA_ARGS%
set "SCRCPY_RC=%ERRORLEVEL%"

if "%SCRCPY_RC%"=="0" (
    echo.
    echo [+] Samsung DeX session closed cleanly.
    exit /b 0
)

echo.
echo ============================================================
echo   [ERROR] scrcpy exited with code %SCRCPY_RC%
echo ============================================================
echo   Quick troubleshooting:
echo     1. Confirm your PC and Galaxy phone are on the SAME Wi-Fi
echo        (turn off VPNs and router AP/client isolation).
echo     2. After a phone reboot, plug in USB once and double-click
echo        Launch_DeX.bat (Android resets wireless port 5555 on reboot).
echo     3. Unlock your phone and tap "Allow" on the debugging prompt.
echo     4. Ensure scrcpy is v5.2 or newer (--vd-desktop-mode support).
echo     5. On weak Wi-Fi, run: Launch_DeX.bat lowlatency
echo ============================================================
echo.
pause
exit /b %SCRCPY_RC%

:scrcpy_missing
echo.
echo Download scrcpy 5.2+ for Windows x64 manually from:
echo   https://github.com/Genymobile/scrcpy/releases/latest
echo Extract it next to Launch_DeX.bat (or into a "scrcpy" subfolder),
echo then double-click Launch_DeX.bat again.
echo.
pause
exit /b 1

:: ------------------------------------------------------------
::  Helper: Parse optional power-user CLI flags
:: ------------------------------------------------------------
:parse_args
if "%~1"=="" exit /b 0
if /i "%~1"=="2k" (
    set "RES=2560x1440/213"
    set "MODE_LABEL=2K / QHD Wireless"
)
if /i "%~1"=="qhd" (
    set "RES=2560x1440/213"
    set "MODE_LABEL=2K / QHD Wireless"
)
if /i "%~1"=="screenoff" (
    set "EXTRA_ARGS=%EXTRA_ARGS% --turn-screen-off"
    set "MODE_LABEL=%MODE_LABEL% + Screen Off"
)
if /i "%~1"=="battery" (
    set "EXTRA_ARGS=%EXTRA_ARGS% --turn-screen-off"
    set "MODE_LABEL=%MODE_LABEL% + Screen Off"
)
if /i "%~1"=="lowlatency" (
    set "VIDEO_ARGS=-b 8M --max-fps 60"
    set "MODE_LABEL=%MODE_LABEL% + Low-Latency"
)
if /i "%~1"=="weakwifi" (
    set "VIDEO_ARGS=-b 8M --max-fps 60"
    set "MODE_LABEL=%MODE_LABEL% + Low-Latency"
)
if /i "%~1"=="8m" (
    set "VIDEO_ARGS=-b 8M --max-fps 60"
    set "MODE_LABEL=%MODE_LABEL% + Low-Latency"
)
shift
goto :parse_args

:: ------------------------------------------------------------
::  Helper: Retry adb connect right after adb tcpip 5555
:: ------------------------------------------------------------
:connect_adb_retry
set "RETRY_COUNT=0"
:connect_adb_loop
set /a RETRY_COUNT+=1
"%ADB_EXE%" connect "%ADB_TARGET%" >nul 2>&1
call :check_adb_connected "%ADB_TARGET%"
if not errorlevel 1 exit /b 0
if %RETRY_COUNT% geq 4 exit /b 1
powershell -NoProfile -Command "Start-Sleep -Milliseconds 700" >nul 2>&1
goto :connect_adb_loop

:: ------------------------------------------------------------
::  Helper: Verify ADB target shows state "device"
:: ------------------------------------------------------------
:check_adb_connected
set "CHK_TARGET=%~1"
set "CHK_OK=0"
set "TMP_CHK=%TEMP%\dex_chk_%RANDOM%.txt"
"%ADB_EXE%" devices > "%TMP_CHK%" 2>nul
for /f "usebackq tokens=1,2" %%A in ("%TMP_CHK%") do (
    if /i "%%A"=="%CHK_TARGET%" (
        if /i "%%B"=="device" set "CHK_OK=1"
    )
)
if exist "%TMP_CHK%" del /q "%TMP_CHK%" >nul 2>&1
if "%CHK_OK%"=="1" exit /b 0
exit /b 1

:: ------------------------------------------------------------
::  Helper: Normalize IP to IP:5555 if no port provided
:: ------------------------------------------------------------
:normalize_target
set "RAW_T=%~1"
echo(%RAW_T%| findstr /c:":" >nul
if errorlevel 1 (
    set "TRY_TARGET=%RAW_T%:5555"
) else (
    set "TRY_TARGET=%RAW_T%"
)
exit /b 0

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
