@echo off
setlocal enabledelayedexpansion
title Samsung DeX Wireless Launcher (One UI 8 / 9+)

set "SCRIPT_DIR=%~dp0"
if "%SCRIPT_DIR:~-1%"=="\" set "SCRIPT_DIR=%SCRIPT_DIR:~0,-1%"
set "SCRCPY_DIR="
set "SCRCPY_EXE="
set "ADB_EXE="
set "TARGET_IP="
set "PRESET_FLAGS="
set "USB_SERIAL="
set "USB_IP="

echo.
echo ================================================================
echo   Samsung DeX Wireless Launcher  -  One UI 8 / One UI 9+
echo ================================================================
echo.

REM --- 1. Locate scrcpy.exe (script folder, scrcpy\, scrcpy-win*\, or PATH) ---
if exist "%SCRIPT_DIR%\scrcpy.exe" (
    set "SCRCPY_EXE=%SCRIPT_DIR%\scrcpy.exe"
    set "SCRCPY_DIR=%SCRIPT_DIR%"
    goto :found_scrcpy
)
if exist "%SCRIPT_DIR%\scrcpy\scrcpy.exe" (
    set "SCRCPY_EXE=%SCRIPT_DIR%\scrcpy\scrcpy.exe"
    set "SCRCPY_DIR=%SCRIPT_DIR%\scrcpy"
    goto :found_scrcpy
)
for /d %%D in ("%SCRIPT_DIR%\scrcpy-win*") do (
    if not defined SCRCPY_EXE if exist "%%~D\scrcpy.exe" (
        set "SCRCPY_EXE=%%~D\scrcpy.exe"
        set "SCRCPY_DIR=%%~D"
    )
)
if defined SCRCPY_EXE goto :found_scrcpy
for /f "delims=" %%P in ('where scrcpy.exe 2^>nul') do (
    if not defined SCRCPY_EXE (
        set "SCRCPY_EXE=%%~P"
        for %%F in ("%%~P") do set "SCRCPY_DIR=%%~dpF"
        if "!SCRCPY_DIR:~-1!"=="\" set "SCRCPY_DIR=!SCRCPY_DIR:~0,-1!"
    )
)
if not defined SCRCPY_EXE goto :download_scrcpy

:found_scrcpy
echo [OK] scrcpy found: !SCRCPY_EXE!
goto :after_scrcpy

:download_scrcpy
echo [!] scrcpy 5.2+ was not found on this PC.
set "DL_ANSWER="
set /p "DL_ANSWER=scrcpy 5.2+ not found. Download latest Windows x64 release automatically? [Y/N]: "
if /i not "!DL_ANSWER!"=="Y" (
    echo.
    echo Download cancelled. Please install scrcpy 5.2+ manually from:
    echo   https://github.com/Genymobile/scrcpy/releases
    echo and place scrcpy.exe in this folder (or in a scrcpy\ subfolder), then run again.
    pause
    exit /b 1
)

set "SCRCPY_DIR=%SCRIPT_DIR%\scrcpy"
if not exist "!SCRCPY_DIR!" mkdir "!SCRCPY_DIR!"
set "ZIP_PATH=%TEMP%\scrcpy-win64-latest.zip"
echo.
echo Downloading the latest scrcpy Windows x64 release from GitHub...
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; ^
   $ErrorActionPreference='Stop'; ^
   $rel=Invoke-RestMethod -Uri 'https://api.github.com/repos/Genymobile/scrcpy/releases/latest' -Headers @{'User-Agent'='samsung-dex-wireless-launcher'}; ^
   $asset=$rel.assets | Where-Object { $_.name -like 'scrcpy-win64-*.zip' } | Select-Object -First 1; ^
   if (-not $asset) { throw 'No scrcpy-win64-*.zip asset found in the latest release.' }; ^
   Invoke-WebRequest -Uri $asset.browser_download_url -OutFile '%ZIP_PATH%' -UseBasicParsing; ^
   Write-Host ('Downloaded ' + $asset.name)"
if errorlevel 1 (
    echo [ERROR] Could not download scrcpy. Check your internet connection and try again.
    pause
    exit /b 1
)

echo Extracting into "!SCRCPY_DIR!" ...
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference='Stop'; ^
   $dest='%SCRCPY_DIR%'; ^
   $tmp=Join-Path $env:TEMP ('scrcpy-extract-' + [guid]::NewGuid().ToString('N')); ^
   Expand-Archive -Path '%ZIP_PATH%' -DestinationPath $tmp -Force; ^
   $exe=Get-ChildItem -Path $tmp -Filter 'scrcpy.exe' -Recurse -File | Select-Object -First 1; ^
   if (-not $exe) { throw 'scrcpy.exe was not found in the downloaded archive.' }; ^
   Get-ChildItem -Path $exe.DirectoryName -Force | Copy-Item -Destination $dest -Recurse -Force; ^
   Remove-Item -Path $tmp -Recurse -Force; ^
   Remove-Item -Path '%ZIP_PATH%' -Force -ErrorAction SilentlyContinue"
if errorlevel 1 (
    echo [ERROR] Could not extract scrcpy. Delete "%SCRCPY_DIR%" and try again.
    pause
    exit /b 1
)
set "SCRCPY_EXE=%SCRCPY_DIR%\scrcpy.exe"
if not exist "!SCRCPY_EXE!" (
    echo [ERROR] scrcpy.exe is missing after extraction. Please install it manually.
    pause
    exit /b 1
)
echo [OK] scrcpy installed to !SCRCPY_DIR!

:after_scrcpy
if exist "%SCRCPY_DIR%\adb.exe" (
    set "ADB_EXE=%SCRCPY_DIR%\adb.exe"
) else (
    for /f "delims=" %%A in ('where adb.exe 2^>nul') do (
        if not defined ADB_EXE set "ADB_EXE=%%~A"
    )
)
if not defined ADB_EXE set "ADB_EXE=adb"

REM --- 2. Auto-create a Desktop shortcut on first run ---
set "SHORTCUT=%USERPROFILE%\Desktop\Samsung DeX.lnk"
if not exist "!SHORTCUT!" (
    echo Creating Desktop shortcut "Samsung DeX.lnk" ...
    powershell -NoProfile -ExecutionPolicy Bypass -Command ^
      "$ws=New-Object -ComObject WScript.Shell; ^
       $sc=$ws.CreateShortcut('%SHORTCUT%'); ^
       $sc.TargetPath='%~f0'; ^
       $sc.WorkingDirectory='%SCRCPY_DIR%'; ^
       $sc.IconLocation='%SCRCPY_EXE%,0'; ^
       $sc.Description='Wireless Samsung DeX Launcher (One UI 8/9+)'; ^
       $sc.Save()" >nul 2>&1
)

REM --- 3. Automatic USB-to-Wi-Fi bridge & phone IP detection ---
for /f "tokens=1,2" %%A in ('"%ADB_EXE%" devices 2^>nul') do (
    if /i "%%B"=="device" (
        echo(%%A | findstr /c:":" >nul
        if errorlevel 1 if not defined USB_SERIAL set "USB_SERIAL=%%A"
    )
)

if defined USB_SERIAL (
    echo [USB] Authorized USB device detected: !USB_SERIAL!
    echo [USB] Switching ADB to TCP/IP mode on port 5555 ...
    "%ADB_EXE%" -s !USB_SERIAL! tcpip 5555 >nul 2>&1
    if errorlevel 1 "%ADB_EXE%" tcpip 5555 >nul 2>&1

    for /f "tokens=*" %%L in ('"%ADB_EXE%" -s !USB_SERIAL! shell ip route 2^>nul') do (
        if not defined USB_IP (
            set "ROUTE=%%L"
            if "!ROUTE:src =!" neq "!ROUTE!" (
                for /f "tokens=1" %%I in ("!ROUTE:*src =!") do (
                    echo(%%I | findstr /r "^[0-9][0-9]*\.[0-9][0-9]*\.[0-9][0-9]*\.[0-9][0-9]*$" >nul
                    if not errorlevel 1 set "USB_IP=%%I"
                )
            )
        )
    )

    if defined USB_IP (
        >"%SCRCPY_DIR%\last_ip.txt" echo !USB_IP!
        set "TARGET_IP=!USB_IP!"
        echo.
        echo USB detected! Wireless mode enabled for !USB_IP!. You can unplug your USB cable now.
        timeout /t 2 /nobreak >nul
        goto :choose_preset
    )
    echo [WARN] Could not read the phone Wi-Fi IP from "ip route"; falling back to manual entry.
)

REM --- 4. Smart IP prompt, saved IP reuse, and local /24 subnet scan ---
:ip_prompt
set "SAVED_IP="
if exist "%SCRCPY_DIR%\last_ip.txt" (
    set /p "SAVED_IP=" < "%SCRCPY_DIR%\last_ip.txt"
)
echo.
echo Enter a phone IP (192.168.x.x), a Wireless Debugging IP:Port (192.168.x.x:port),
echo or type "scan" to auto-detect Galaxy devices on your local network.
if defined SAVED_IP (
    echo Last saved device: !SAVED_IP!
    set "TARGET_IP="
    set /p "TARGET_IP=IP / IP:Port / scan [Enter = !SAVED_IP!]: "
    if not defined TARGET_IP set "TARGET_IP=!SAVED_IP!"
) else (
    set "TARGET_IP="
    set /p "TARGET_IP=IP / IP:Port / scan: "
)
if not defined TARGET_IP goto :ip_prompt
if /i "!TARGET_IP!"=="scan" goto :do_scan

set "IP_ONLY=!TARGET_IP::=!"
echo(!IP_ONLY! | findstr /r "^[0-9][0-9]*\.[0-9][0-9]*\.[0-9][0-9]*\.[0-9][0-9]*$" >nul
if errorlevel 1 (
    echo [ERROR] Invalid IP address. Use 192.168.x.x, 192.168.x.x:port, or "scan".
    goto :ip_prompt
)
if "!TARGET_IP!" neq "!IP_ONLY!" (
    for /f "tokens=2 delims=:" %%P in ("!TARGET_IP!") do (
        echo(%%P | findstr /r "^[0-9][0-9]*$" >nul
        if errorlevel 1 (
            echo [ERROR] Invalid port number after the colon.
            goto :ip_prompt
        )
    )
)
>"%SCRCPY_DIR%\last_ip.txt" echo !TARGET_IP!
goto :choose_preset

:do_scan
echo.
echo Scanning the active local /24 subnet for devices listening on TCP port 5555 ...
set "SCAN_FILE=%SCRCPY_DIR%\scan_results.txt"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference='SilentlyContinue'; $ip=(Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' -and $_.PrefixLength -ge 16 -and $_.PrefixLength -le 24 } | Sort-Object SkipAsSource | Select-Object -First 1).IPAddress; if (-not $ip) { 'NO_SUBNET'; exit 0 }; $p=$ip.Split('.'); $prefix=$p[0]+'.'+$p[1]+'.'+$p[2]; $tasks=@(); for ($i=1; $i -le 254; $i++) { $c=New-Object System.Net.Sockets.TcpClient; $ar=$c.BeginConnect($prefix+'.'+$i,5555,$null,$null); $tasks += [PSCustomObject]@{C=$c;A=$ar;H=($prefix+'.'+$i)} }; $found=@(); foreach ($t in $tasks) { $ok=$t.A.AsyncWaitHandle.WaitOne(120); if ($ok -and $t.C.Connected) { $found += $t.H }; $t.C.Close() }; if ($found.Count -eq 0) { 'NONE' } else { $found }" > "!SCAN_FILE!"

set "FOUND_IP="
for /f "usebackq tokens=*" %%R in ("!SCAN_FILE!") do (
    if not defined FOUND_IP (
        if /i not "%%R"=="NONE" if /i not "%%R"=="NO_SUBNET" set "FOUND_IP=%%R"
    )
)
if not defined FOUND_IP (
    echo [WARN] No device answered on port 5555. Make sure Wireless debugging / adb tcpip 5555
    echo        is enabled on your phone, then try again or enter the IP manually.
    del "!SCAN_FILE!" >nul 2>&1
    goto :ip_prompt
)
echo [OK] Device(s) listening on port 5555:
type "!SCAN_FILE!"
del "!SCAN_FILE!" >nul 2>&1
set "TARGET_IP=!FOUND_IP!"
>"%SCRCPY_DIR%\last_ip.txt" echo !TARGET_IP!
echo Using !TARGET_IP! (enter a specific IP at the prompt to pick a different one).

REM --- 5. Display, FPS & Battery Presets Menu ---
:choose_preset
echo.
echo ----------------------------------------------------------------
echo   Display, FPS ^& Battery Presets
echo ----------------------------------------------------------------
echo   [1] Standard 1080p Wireless
echo   [2] Crisp 2K / QHD
echo   [3] Battery Saver (Phone Screen Off)
echo   [4] Low-Latency / Weak Wi-Fi
echo.
set "PRESET="
set /p "PRESET=Choose preset [1]: "
if not defined PRESET set "PRESET=1"
if "!PRESET!"=="1" set "PRESET_FLAGS=--new-display=1920x1080/160 --vd-desktop-mode --stay-awake"
if "!PRESET!"=="2" set "PRESET_FLAGS=--new-display=2560x1440/213 --vd-desktop-mode --stay-awake"
if "!PRESET!"=="3" set "PRESET_FLAGS=--new-display=1920x1080/160 --vd-desktop-mode --stay-awake --turn-screen-off"
if "!PRESET!"=="4" set "PRESET_FLAGS=--new-display=1920x1080/160 --vd-desktop-mode --stay-awake -b 8M --max-fps 60"
if not defined PRESET_FLAGS (
    echo [WARN] Invalid choice; using [1] Standard 1080p Wireless.
    set "PRESET_FLAGS=--new-display=1920x1080/160 --vd-desktop-mode --stay-awake"
)

REM --- 6. Connect & launch wireless DeX ---
:launch
echo.
echo Connecting to !TARGET_IP! ...
"%ADB_EXE%" disconnect >nul 2>&1
echo(!TARGET_IP! | findstr /c:":" >nul
if not errorlevel 1 (
    set "CONN_OUT="
    for /f "tokens=*" %%C in ('"%ADB_EXE%" connect !TARGET_IP! 2^>nul') do (
        set "CONN_OUT=%%C"
        echo %%C
    )
    echo(!CONN_OUT! | findstr /i /c:"failed" >nul
    if not errorlevel 1 goto :error_troubleshoot
    "!SCRCPY_EXE!" -s !TARGET_IP! !PRESET_FLAGS!
) else (
    "!SCRCPY_EXE!" --tcpip=!TARGET_IP! !PRESET_FLAGS!
)
if errorlevel 1 goto :error_troubleshoot
echo.
echo DeX session closed.
pause
exit /b 0

:error_troubleshoot
echo.
echo ================================================================
echo   Could not start wireless DeX - troubleshooting checklist
echo ================================================================
echo   1. Phone and PC must be on the SAME Wi-Fi (no Guest Wi-Fi / AP
echo      isolation, no PC VPN, and avoid Mobile Data while connecting).
echo   2. On the phone: Settings ^> Developer options ^> enable USB debugging
echo      (or Wireless debugging), "Enable freeform windows on secondary
echo      display", and "Force desktop mode". Reboot once after enabling.
echo   3. Allow the USB debugging RSA authorization prompt on the phone.
echo   4. Plug in USB once so this launcher can re-run "adb tcpip 5555".
echo   5. Check Windows Firewall is not blocking adb / port 5555.
echo   6. One UI resets TCP/IP mode on reboot; reserving a static IP for
echo      your phone in the router prevents IP changes.
echo   7. Run "scan" to re-discover the phone IP, or verify it under
echo      Settings ^> Connections ^> Wi-Fi ^> IP address on the phone.
echo ================================================================
pause
exit /b 1
