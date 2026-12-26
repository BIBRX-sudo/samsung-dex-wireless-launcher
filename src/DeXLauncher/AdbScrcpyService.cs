using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DeXLauncher;

internal sealed record ToolPaths(string ScrcpyExe, string AdbExe);
internal sealed record DetectedDevice(string Ip, string Endpoint, string Model, bool IsSamsung, bool ViaUsb);
internal sealed record CommandResult(int ExitCode, string StdOut, string StdErr);

internal static class AdbScrcpyService
{
    private const string ScrcpyLatestApiUrl = "https://api.github.com/repos/Genymobile/scrcpy/releases/latest";
    private static readonly Regex Ipv4SrcRegex = new(@"\bsrc\s+(\d{1,3}(?:\.\d{1,3}){3})\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex VersionRegex = new(@"scrcpy\s+([0-9]+\.[0-9]+(?:\.[0-9]+)?)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static ToolPaths? FindTools()
    {
        string baseDir = AppContext.BaseDirectory;
        List<string> candidates =
        [
            Path.Combine(baseDir, "scrcpy.exe"),
            Path.Combine(baseDir, "scrcpy", "scrcpy.exe")
        ];

        try
        {
            foreach (string dir in Directory.GetDirectories(baseDir, "scrcpy-win*"))
            {
                candidates.Add(Path.Combine(dir, "scrcpy.exe"));
            }
        }
        catch
        {
            // Ignore directory enumeration errors.
        }

        string? foundInPath = FindExecutableOnPath("scrcpy.exe");
        if (foundInPath is not null)
        {
            candidates.Add(foundInPath);
        }

        string? scrcpyExe = candidates.FirstOrDefault(File.Exists);
        if (scrcpyExe is null)
        {
            return null;
        }

        string? scrcpyDir = Path.GetDirectoryName(scrcpyExe);
        string adbNextToScrcpy = scrcpyDir is not null ? Path.Combine(scrcpyDir, "adb.exe") : string.Empty;
        string? adbExe = File.Exists(adbNextToScrcpy)
            ? adbNextToScrcpy
            : FindExecutableOnPath("adb.exe");

        if (adbExe is null)
        {
            return null;
        }

        return new ToolPaths(scrcpyExe, adbExe);
    }

    private static string? FindExecutableOnPath(string fileName)
    {
        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathEnv)) return null;

        foreach (string part in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            try
            {
                string full = Path.Combine(part, fileName);
                if (File.Exists(full)) return full;
            }
            catch
            {
                // Skip invalid PATH entries.
            }
        }
        return null;
    }

    public static async Task<ToolPaths> EnsureScrcpyAsync(IProgress<string>? progress = null, CancellationToken ct = default)
    {
        ToolPaths? existing = FindTools();
        if (existing is not null)
        {
            return existing;
        }

        progress?.Report("Downloading latest scrcpy for Windows x64...");

        using HttpClient http = new() { Timeout = TimeSpan.FromMinutes(3) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("samsung-dex-wireless-launcher/2.0");

        string releaseJson = await http.GetStringAsync(ScrcpyLatestApiUrl, ct).ConfigureAwait(false);
        string? downloadUrl = null;
        string? assetName = null;
        string? tagName = null;

        using (JsonDocument doc = JsonDocument.Parse(releaseJson))
        {
            JsonElement root = doc.RootElement;
            tagName = root.TryGetProperty("tag_name", out JsonElement tagEl) ? tagEl.GetString() : "latest";

            if (root.TryGetProperty("assets", out JsonElement assets))
            {
                foreach (JsonElement asset in assets.EnumerateArray())
                {
                    string? name = asset.TryGetProperty("name", out JsonElement nameEl) ? nameEl.GetString() : null;
                    if (name is not null && name.StartsWith("scrcpy-win64-", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        assetName = name;
                        downloadUrl = asset.TryGetProperty("browser_download_url", out JsonElement urlEl) ? urlEl.GetString() : null;
                        break;
                    }
                }
            }
        }

        if (string.IsNullOrWhiteSpace(downloadUrl) || string.IsNullOrWhiteSpace(assetName))
        {
            throw new InvalidOperationException("Could not locate scrcpy-win64-*.zip in the latest GitHub release.");
        }

        string baseDir = AppContext.BaseDirectory;
        string destDir = Path.Combine(baseDir, "scrcpy");
        string zipPath = Path.Combine(baseDir, assetName);

        progress?.Report($"Downloading {assetName} ({tagName})...");
        using (Stream remoteStream = await http.GetStreamAsync(downloadUrl, ct).ConfigureAwait(false))
        using (FileStream localFile = new(zipPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await remoteStream.CopyToAsync(localFile, ct).ConfigureAwait(false);
        }

        progress?.Report("Extracting scrcpy...");
        Directory.CreateDirectory(destDir);
        ZipFile.ExtractToDirectory(zipPath, destDir, overwriteFiles: true);

        // Flatten nested subfolder (e.g. scrcpy\scrcpy-win64-v5.2\scrcpy.exe -> scrcpy\scrcpy.exe)
        if (!File.Exists(Path.Combine(destDir, "scrcpy.exe")))
        {
            string? nestedDir = Directory.GetDirectories(destDir)
                .FirstOrDefault(d => File.Exists(Path.Combine(d, "scrcpy.exe")));

            if (nestedDir is not null)
            {
                foreach (string entry in Directory.GetFileSystemEntries(nestedDir))
                {
                    string target = Path.Combine(destDir, Path.GetFileName(entry));
                    if (Directory.Exists(entry))
                    {
                        if (Directory.Exists(target)) Directory.Delete(target, recursive: true);
                        Directory.Move(entry, target);
                    }
                    else
                    {
                        File.Move(entry, target, overwrite: true);
                    }
                }
                Directory.Delete(nestedDir, recursive: true);
            }
        }

        try
        {
            File.Delete(zipPath);
        }
        catch
        {
            // Non-fatal cleanup error.
        }

        ToolPaths? installed = FindTools();
        if (installed is null)
        {
            throw new InvalidOperationException("scrcpy extracted, but scrcpy.exe or adb.exe could not be found.");
        }

        return installed;
    }

    public static async Task<string> GetScrcpyVersionLabelAsync(string scrcpyExe)
    {
        try
        {
            CommandResult result = await RunProcessAsync(scrcpyExe, ["--version"], 4000).ConfigureAwait(false);
            Match m = VersionRegex.Match(result.StdOut + "\n" + result.StdErr);
            if (m.Success)
            {
                return $"scrcpy {m.Groups[1].Value} Ready";
            }
        }
        catch
        {
            // Fall back to generic label.
        }
        return "scrcpy Ready";
    }

    public static async Task<DetectedDevice?> DetectUsbAndEnableWirelessAsync(string adbExe, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        await RunProcessAsync(adbExe, ["start-server"], 6000, ct).ConfigureAwait(false);
        CommandResult devRes = await RunProcessAsync(adbExe, ["devices"], 5000, ct).ConfigureAwait(false);

        string? usbSerial = null;
        foreach (string rawLine in devRes.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = rawLine.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && parts[1].Equals("device", StringComparison.OrdinalIgnoreCase))
            {
                string serial = parts[0];
                if (!serial.Contains(':') &&
                    !serial.Contains("_adb-tls-connect", StringComparison.OrdinalIgnoreCase) &&
                    !serial.StartsWith("emulator-", StringComparison.OrdinalIgnoreCase))
                {
                    usbSerial = serial;
                    break;
                }
            }
        }

        if (usbSerial is null) return null;

        progress?.Report("USB device found! Enabling wireless ADB...");
        await RunProcessAsync(adbExe, ["-s", usbSerial, "tcpip", "5555"], 7000, ct).ConfigureAwait(false);

        string? ip = null;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            await Task.Delay(650, ct).ConfigureAwait(false);
            CommandResult routeRes = await RunProcessAsync(adbExe, ["-s", usbSerial, "shell", "ip", "route"], 4000, ct).ConfigureAwait(false);
            ip = ParseWifiIpFromRoute(routeRes.StdOut);
            if (ip is not null) break;
        }

        if (ip is null) return null;

        string model = await GetDeviceModelAsync(adbExe, usbSerial, ct).ConfigureAwait(false);
        string endpoint = $"{ip}:5555";

        // Ensure wireless endpoint is ready so the user can unplug immediately.
        await RunProcessAsync(adbExe, ["disconnect"], 4000, ct).ConfigureAwait(false);
        for (int attempt = 0; attempt < 4; attempt++)
        {
            await RunProcessAsync(adbExe, ["connect", endpoint], 4000, ct).ConfigureAwait(false);
            if (await IsEndpointConnectedAsync(adbExe, endpoint, ct).ConfigureAwait(false))
            {
                break;
            }
            await Task.Delay(500, ct).ConfigureAwait(false);
        }

        bool isSamsung = model.Contains("Galaxy", StringComparison.OrdinalIgnoreCase) ||
                         model.Contains("Samsung", StringComparison.OrdinalIgnoreCase) ||
                         model.StartsWith("SM-", StringComparison.OrdinalIgnoreCase);

        return new DetectedDevice(ip, endpoint, model, isSamsung, ViaUsb: true);
    }

    private static string? ParseWifiIpFromRoute(string output)
    {
        string? fallback = null;
        foreach (string line in output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            Match m = Ipv4SrcRegex.Match(line);
            if (!m.Success) continue;

            string ip = m.Groups[1].Value;
            if (ip.StartsWith("127.", StringComparison.Ordinal)) continue;

            if (line.Contains("wlan", StringComparison.OrdinalIgnoreCase))
            {
                return ip;
            }
            fallback ??= ip;
        }
        return fallback;
    }

    public static string NormalizeEndpoint(string rawInput)
    {
        string trimmed = rawInput.Trim();
        if (string.IsNullOrEmpty(trimmed)) return string.Empty;
        return trimmed.Contains(':') ? trimmed : $"{trimmed}:5555";
    }

    public static async Task<bool> IsEndpointConnectedAsync(string adbExe, string endpoint, CancellationToken ct = default)
    {
        CommandResult res = await RunProcessAsync(adbExe, ["devices"], 4000, ct).ConfigureAwait(false);
        foreach (string line in res.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 &&
                parts[0].Equals(endpoint, StringComparison.OrdinalIgnoreCase) &&
                parts[1].Equals("device", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    public static async Task<(bool Connected, string Model)> TryConnectWirelessAsync(
        string adbExe,
        string rawTarget,
        bool disconnectFirst,
        CancellationToken ct = default)
    {
        string endpoint = NormalizeEndpoint(rawTarget);
        if (string.IsNullOrEmpty(endpoint))
        {
            return (false, string.Empty);
        }

        if (disconnectFirst)
        {
            await RunProcessAsync(adbExe, ["disconnect"], 4000, ct).ConfigureAwait(false);
        }

        await RunProcessAsync(adbExe, ["connect", endpoint], 6000, ct).ConfigureAwait(false);
        bool connected = await IsEndpointConnectedAsync(adbExe, endpoint, ct).ConfigureAwait(false);
        if (!connected)
        {
            return (false, string.Empty);
        }

        string model = await GetDeviceModelAsync(adbExe, endpoint, ct).ConfigureAwait(false);
        return (true, model);
    }

    public static async Task<string> GetDeviceModelAsync(string adbExe, string target, CancellationToken ct = default)
    {
        CommandResult mfgRes = await RunProcessAsync(adbExe, ["-s", target, "shell", "getprop", "ro.product.manufacturer"], 3500, ct).ConfigureAwait(false);
        CommandResult mdlRes = await RunProcessAsync(adbExe, ["-s", target, "shell", "getprop", "ro.product.model"], 3500, ct).ConfigureAwait(false);

        string mfg = mfgRes.StdOut.Trim();
        string model = mdlRes.StdOut.Trim();

        if (mfg.Contains("samsung", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(model) ? "Galaxy Device" : $"Galaxy {model}";
        }
        string combined = $"{mfg} {model}".Trim();
        return string.IsNullOrWhiteSpace(combined) ? "Android Device" : combined;
    }

    public static async Task<(bool Success, string Message)> PairWirelessAsync(
        string adbExe,
        string ipPort,
        string code,
        CancellationToken ct = default)
    {
        string target = ipPort.Trim();
        string cleanCode = code.Trim();

        if (!target.Contains(':'))
        {
            return (false, "Enter the full IP:Port shown under Wireless debugging (e.g. 192.168.1.42:37123).");
        }
        if (cleanCode.Length < 6)
        {
            return (false, "Enter the 6-digit pairing code shown on your phone.");
        }

        await RunProcessAsync(adbExe, ["start-server"], 5000, ct).ConfigureAwait(false);
        CommandResult res = await RunProcessAsync(adbExe, ["pair", target, cleanCode], 15000, ct).ConfigureAwait(false);
        string combined = (res.StdOut + "\n" + res.StdErr).Trim();

        bool ok = res.ExitCode == 0 && combined.Contains("Successfully paired", StringComparison.OrdinalIgnoreCase);
        return (ok, string.IsNullOrWhiteSpace(combined) ? (ok ? "Paired successfully." : "Pairing failed.") : combined);
    }

    public static async Task<List<DetectedDevice>> ScanSubnetAsync(
        string adbExe,
        IProgress<string>? progress = null,
        CancellationToken ct = default)
    {
        string? localIp = GetActiveLocalIpv4();
        if (localIp is null) return [];

        string[] octets = localIp.Split('.');
        if (octets.Length != 4) return [];

        string prefix = $"{octets[0]}.{octets[1]}.{octets[2]}";
        int myLast = int.Parse(octets[3]);

        progress?.Report($"Scanning {prefix}.1-254 on port 5555...");

        List<Task<string?>> probeTasks = new(254);
        for (int i = 1; i <= 254; i++)
        {
            if (i == myLast) continue;
            string ip = $"{prefix}.{i}";
            probeTasks.Add(ProbePort5555Async(ip, 900, ct));
        }

        string?[] probeResults = await Task.WhenAll(probeTasks).ConfigureAwait(false);
        List<string> openIps = probeResults.Where(x => x is not null).Cast<string>().ToList();

        List<DetectedDevice> devices = [];
        foreach (string ip in openIps)
        {
            ct.ThrowIfCancellationRequested();
            string endpoint = $"{ip}:5555";
            await RunProcessAsync(adbExe, ["connect", endpoint], 3500, ct).ConfigureAwait(false);
            string model = await GetDeviceModelAsync(adbExe, endpoint, ct).ConfigureAwait(false);
            bool isSamsung = model.Contains("Galaxy", StringComparison.OrdinalIgnoreCase) ||
                             model.Contains("Samsung", StringComparison.OrdinalIgnoreCase) ||
                             model.StartsWith("SM-", StringComparison.OrdinalIgnoreCase);
            devices.Add(new DetectedDevice(ip, endpoint, model, isSamsung, ViaUsb: false));
        }

        return devices
            .OrderByDescending(d => d.IsSamsung)
            .ThenBy(d => d.Ip, StringComparer.Ordinal)
            .ToList();
    }

    private static async Task<string?> ProbePort5555Async(string ip, int timeoutMs, CancellationToken outerCt)
    {
        using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(outerCt);
        timeoutCts.CancelAfter(timeoutMs);

        using TcpClient client = new();
        try
        {
            await client.ConnectAsync(ip, 5555, timeoutCts.Token).ConfigureAwait(false);
            return client.Connected ? ip : null;
        }
        catch
        {
            return null;
        }
    }

    private static string? GetActiveLocalIpv4()
    {
        string? fallback = null;
        try
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;

                IPInterfaceProperties props = ni.GetIPProperties();
                bool hasGateway = props.GatewayAddresses.Any(g =>
                    g.Address.AddressFamily == AddressFamily.InterNetwork &&
                    !IPAddress.Any.Equals(g.Address));

                foreach (UnicastIPAddressInformation ua in props.UnicastAddresses)
                {
                    if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    string ip = ua.Address.ToString();
                    if (ip.StartsWith("127.", StringComparison.Ordinal) || ip.StartsWith("169.254.", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (hasGateway) return ip;
                    fallback ??= ip;
                }
            }
        }
        catch
        {
            // Ignore interface enumeration issues.
        }
        return fallback;
    }

    public static async Task WakeDisplayAsync(string adbExe, string endpoint, CancellationToken ct = default)
    {
        await RunProcessAsync(adbExe, ["-s", endpoint, "shell", "input", "keyevent", "KEYCODE_WAKEUP"], 3500, ct).ConfigureAwait(false);
    }

    public static (string Spec, string Label) ResolveDisplayPreset(int presetIndex)
    {
        return presetIndex switch
        {
            1 => ("1920x1080/160", "1920x1080 @ 160 DPI"),
            2 => ("2560x1440/240", "2560x1440 @ 240 DPI"),
            3 => ("2560x1600/280", "2560x1600 @ 280 DPI"),
            _ => ComputeAutoMatchDisplay()
        };
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODEW
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel;
        public int dmPelsWidth;
        public int dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;
    }

    private const int ENUM_CURRENT_SETTINGS = -1;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettingsW(string? lpszDeviceName, int iModeNum, ref DEVMODEW lpDevMode);

    private static (int Width, int Height) GetPhysicalPrimaryResolution()
    {
        try
        {
            DEVMODEW dm = new()
            {
                dmSize = (short)Marshal.SizeOf<DEVMODEW>()
            };

            string? deviceName = Screen.PrimaryScreen?.DeviceName;
            if (EnumDisplaySettingsW(deviceName, ENUM_CURRENT_SETTINGS, ref dm) && dm.dmPelsWidth > 0 && dm.dmPelsHeight > 0)
            {
                return (dm.dmPelsWidth, dm.dmPelsHeight);
            }

            if (EnumDisplaySettingsW(null, ENUM_CURRENT_SETTINGS, ref dm) && dm.dmPelsWidth > 0 && dm.dmPelsHeight > 0)
            {
                return (dm.dmPelsWidth, dm.dmPelsHeight);
            }
        }
        catch
        {
            // Fall back to Screen.PrimaryScreen.Bounds if P/Invoke fails.
        }

        Rectangle bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
        return (bounds.Width, bounds.Height);
    }

    public static (string Spec, string Label) ComputeAutoMatchDisplay()
    {
        (int w, int h) = GetPhysicalPrimaryResolution();

        if (w == 2560 && h == 1600) return ("2560x1600/280", "Auto: 2560x1600 @ 280 DPI");
        if (w == 2560 && h == 1440) return ("2560x1440/240", "Auto: 2560x1440 @ 240 DPI");
        if (w >= 3840 && h >= 2160) return ("2560x1440/240", "Auto: 2560x1440 @ 240 DPI");
        if (w == 1920 && h == 1200) return ("1920x1200/180", "Auto: 1920x1200 @ 180 DPI");
        if (w == 1920 && h == 1080) return ("1920x1080/160", "Auto: 1920x1080 @ 160 DPI");
        if (w <= 1600) return ("1920x1080/160", "Auto: 1920x1080 @ 160 DPI");

        int cappedW = Math.Min(w, 2560);
        int cappedH = (int)Math.Round(h * (cappedW / (double)w) / 2.0) * 2;
        int dpi = Math.Clamp((int)Math.Round(cappedW / 10.67 / 20.0) * 20, 160, 280);
        return ($"{cappedW}x{cappedH}/{dpi}", $"Auto: {cappedW}x{cappedH} @ {dpi} DPI");
    }

    public static Process StartScrcpyHidden(
        string scrcpyExe,
        string endpoint,
        bool useTcpIpFlag,
        AppConfig config)
    {
        (string displaySpec, _) = ResolveDisplayPreset(config.ResolutionPresetIndex);

        ProcessStartInfo psi = new()
        {
            FileName = scrcpyExe,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            WorkingDirectory = Path.GetDirectoryName(scrcpyExe) ?? AppContext.BaseDirectory
        };

        if (useTcpIpFlag)
        {
            psi.ArgumentList.Add($"--tcpip={endpoint}");
        }
        else
        {
            psi.ArgumentList.Add("-s");
            psi.ArgumentList.Add(endpoint);
        }

        psi.ArgumentList.Add($"--new-display={displaySpec}");
        psi.ArgumentList.Add("--vd-desktop-mode");
        psi.ArgumentList.Add("--stay-awake");

        if (config.HighBitrateH265)
        {
            psi.ArgumentList.Add("--video-codec=h265");
            psi.ArgumentList.Add("--video-bit-rate=25M");
        }

        if (config.TurnOffPhoneScreen)
        {
            psi.ArgumentList.Add("--turn-screen-off");
        }

        if (!config.RouteAudioToPc)
        {
            psi.ArgumentList.Add("--no-audio");
        }

        return Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start scrcpy.exe.");
    }

    public static string CreateDesktopShortcut()
    {
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        string shortcutPath = Path.Combine(desktop, "Samsung DeX.lnk");
        string exePath = Environment.ProcessPath
            ?? Path.Combine(AppContext.BaseDirectory, "DeXLauncher.exe");
        string workDir = Path.GetDirectoryName(exePath) ?? AppContext.BaseDirectory;

        Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null)
        {
            throw new PlatformNotSupportedException("Windows Script Host is not available.");
        }

        object? shell = Activator.CreateInstance(shellType);
        if (shell is null)
        {
            throw new InvalidOperationException("Unable to initialize WScript.Shell.");
        }

        object? shortcut = shellType.InvokeMember(
            "CreateShortcut",
            System.Reflection.BindingFlags.InvokeMethod,
            binder: null,
            target: shell,
            args: [shortcutPath]);

        if (shortcut is null)
        {
            throw new InvalidOperationException("Unable to create shortcut object.");
        }

        Type scType = shortcut.GetType();
        scType.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, shortcut, [exePath]);
        scType.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, shortcut, [workDir]);
        scType.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, shortcut, [$"{exePath},0"]);
        scType.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, shortcut, ["Launch Samsung DeX Wirelessly via scrcpy 5.2+"]);
        scType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, shortcut, null);

        return shortcutPath;
    }

    public static async Task<CommandResult> RunProcessAsync(
        string fileName,
        IEnumerable<string> arguments,
        int timeoutMs = 8000,
        CancellationToken ct = default)
    {
        ProcessStartInfo psi = new()
        {
            FileName = fileName,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        foreach (string arg in arguments)
        {
            psi.ArgumentList.Add(arg);
        }

        using Process proc = Process.Start(psi)
            ?? throw new InvalidOperationException($"Could not start process: {fileName}");

        Task<string> stdOutTask = proc.StandardOutput.ReadToEndAsync(ct);
        Task<string> stdErrTask = proc.StandardError.ReadToEndAsync(ct);

        using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeoutMs);

        try
        {
            await proc.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try
            {
                proc.Kill(entireProcessTree: true);
            }
            catch
            {
                // Ignore kill failures on already-exited process.
            }
            return new CommandResult(-1, string.Empty, "Timed out.");
        }

        string stdOut = await stdOutTask.ConfigureAwait(false);
        string stdErr = await stdErrTask.ConfigureAwait(false);
        return new CommandResult(proc.ExitCode, stdOut, stdErr);
    }
}

