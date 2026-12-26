using System.Diagnostics;

namespace DeXLauncher;

internal sealed class MainForm : Form
{
    private readonly AppConfig _config;
    private ToolPaths? _tools;
    private bool _loadingConfig;
    private bool _busy;

    private readonly StatusPill _statusPill;
    private readonly RoundedTextBox _txtIp;
    private readonly RoundedButton _btnScan;
    private readonly RoundedButton _btnUsbRefresh;
    private readonly RoundedTextBox _txtPairEndpoint;
    private readonly RoundedTextBox _txtPairCode;
    private readonly RoundedButton _btnPair;
    private readonly Label _lblPairFeedback;
    private readonly DarkDropdown _cmbResolution;
    private readonly Label _lblAutoMatchHint;
    private readonly ToggleSwitch _tglH265;
    private readonly ToggleSwitch _tglScreenOff;
    private readonly ToggleSwitch _tglAudio;
    private readonly ToggleSwitch _tglAutoWake;
    private readonly RoundedButton _btnLaunch;
    private readonly RoundedButton _btnShortcut;
    private readonly Label _lblActionMessage;
    private readonly Label _lblFooterStatus;

    public MainForm()
    {
        _config = AppConfig.Load();

        Text = "Samsung DeX Launcher v2.1.0";
        ClientSize = new Size(600, 770);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.BgMain;
        ForeColor = Theme.TextPrimary;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        DoubleBuffered = true;

        try
        {
            Icon? assoc = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (assoc is not null)
            {
                Icon = assoc;
            }
        }
        catch
        {
            // Ignore icon extraction errors on restricted environments.
        }

        // ----- Header -----
        HeaderIconBadge iconBadge = new()
        {
            BadgeIcon = Icon,
            Location = new Point(24, 19),
            Size = new Size(42, 42)
        };
        Controls.Add(iconBadge);

        Label lblTitle = new()
        {
            Text = "Samsung DeX Launcher",
            Font = new Font("Segoe UI Semibold", 15.5f, FontStyle.Bold),
            ForeColor = Theme.TextPrimary,
            BackColor = Theme.BgMain,
            UseMnemonic = false,
            AutoSize = true,
            Location = new Point(78, 16)
        };
        Controls.Add(lblTitle);

        Label lblSubtitle = new()
        {
            Text = "v2.1.0  ·  Wireless Desktop for One UI 8 & 9+",
            Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
            ForeColor = Theme.TextSecondary,
            BackColor = Theme.BgMain,
            UseMnemonic = false,
            AutoSize = true,
            Location = new Point(79, 46)
        };
        Controls.Add(lblSubtitle);

        _statusPill = new StatusPill
        {
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(400, 26)
        };
        _statusPill.UpdateStatus("Ready to Connect", BadgeTone.Neutral);
        _statusPill.Left = ClientSize.Width - 24 - _statusPill.Width;
        Controls.Add(_statusPill);

        // ----- Card 1: Device & Connection -----
        RoundedCard cardConn = new()
        {
            Location = new Point(24, 84),
            Size = new Size(552, 218)
        };
        Controls.Add(cardConn);

        cardConn.Controls.Add(MakeSectionLabel("DEVICE & CONNECTION", 18, 14));

        cardConn.Controls.Add(MakeFieldLabel("Phone IP Address (or IP:Port)", 18, 38));

        _txtIp = new RoundedTextBox
        {
            Location = new Point(18, 60),
            Size = new Size(304, 36),
            PlaceholderText = "192.168.1.42  or  192.168.1.42:41235"
        };
        _txtIp.TextChanged += (_, _) =>
        {
            if (_loadingConfig) return;
            _config.LastIp = _txtIp.Text.Trim();
            _config.Save();
        };
        cardConn.Controls.Add(_txtIp);

        _btnScan = new RoundedButton
        {
            Text = "Auto-Scan Wi-Fi",
            Font = new Font("Segoe UI Semibold", 8.8f, FontStyle.Bold),
            Location = new Point(330, 60),
            Size = new Size(134, 36),
            NormalColor = Theme.BgControl,
            HoverColor = Theme.BgControlHover,
            PressedColor = Theme.PrimaryPressed,
            BorderColor = Theme.BorderSubtle
        };
        _btnScan.Click += async (_, _) => await RunSubnetScanAsync();
        cardConn.Controls.Add(_btnScan);

        _btnUsbRefresh = new RoundedButton
        {
            Text = "USB",
            Font = new Font("Segoe UI Semibold", 8.8f, FontStyle.Bold),
            Location = new Point(472, 60),
            Size = new Size(62, 36),
            NormalColor = Theme.BgControl,
            HoverColor = Theme.BgControlHover,
            PressedColor = Theme.PrimaryPressed,
            BorderColor = Theme.BorderSubtle
        };
        _btnUsbRefresh.Click += async (_, _) => await DetectUsbAsync(announceMissing: true);
        cardConn.Controls.Add(_btnUsbRefresh);

        Panel divider1 = new()
        {
            BackColor = Theme.Border,
            Location = new Point(18, 112),
            Size = new Size(516, 1)
        };
        cardConn.Controls.Add(divider1);

        Label lblPairTitle = new()
        {
            Text = "Pair Without USB  (6-Digit Wireless Debugging Code)",
            Font = new Font("Segoe UI Semibold", 8.8f, FontStyle.Bold),
            ForeColor = Theme.TextPrimary,
            BackColor = Theme.BgCard,
            UseMnemonic = false,
            AutoSize = true,
            Location = new Point(18, 124)
        };
        cardConn.Controls.Add(lblPairTitle);

        _txtPairEndpoint = new RoundedTextBox
        {
            Location = new Point(18, 149),
            Size = new Size(256, 34),
            PlaceholderText = "Pairing IP:Port  (e.g. 192.168.1.42:37123)"
        };
        cardConn.Controls.Add(_txtPairEndpoint);

        _txtPairCode = new RoundedTextBox
        {
            Location = new Point(282, 149),
            Size = new Size(154, 34),
            PlaceholderText = "6-digit code",
            MaxLength = 10
        };
        cardConn.Controls.Add(_txtPairCode);

        _btnPair = new RoundedButton
        {
            Text = "Pair",
            Font = new Font("Segoe UI Semibold", 8.8f, FontStyle.Bold),
            Location = new Point(444, 149),
            Size = new Size(90, 34),
            NormalColor = Theme.BgControl,
            HoverColor = Theme.BgControlHover,
            PressedColor = Theme.PrimaryPressed,
            BorderColor = Theme.BorderSubtle
        };
        _btnPair.Click += async (_, _) => await PairDeviceAsync();
        cardConn.Controls.Add(_btnPair);

        _lblPairFeedback = new Label
        {
            Text = "Use this after a phone reboot if you don't have a USB cable nearby.",
            Font = new Font("Segoe UI", 8.1f),
            ForeColor = Theme.TextMuted,
            BackColor = Theme.BgCard,
            UseMnemonic = false,
            AutoSize = false,
            Location = new Point(18, 190),
            Size = new Size(516, 18)
        };
        cardConn.Controls.Add(_lblPairFeedback);

        // ----- Card 2: Display & Performance -----
        RoundedCard cardDisplay = new()
        {
            Location = new Point(24, 316),
            Size = new Size(552, 294)
        };
        Controls.Add(cardDisplay);

        cardDisplay.Controls.Add(MakeSectionLabel("DISPLAY & PERFORMANCE", 18, 14));

        cardDisplay.Controls.Add(MakeFieldLabel("Resolution & DPI", 18, 38));

        _lblAutoMatchHint = new Label
        {
            Text = string.Empty,
            Font = new Font("Segoe UI Semibold", 8.3f, FontStyle.Bold),
            ForeColor = Theme.Primary,
            BackColor = Theme.BgCard,
            TextAlign = ContentAlignment.MiddleRight,
            UseMnemonic = false,
            AutoSize = false,
            Location = new Point(240, 37),
            Size = new Size(294, 19)
        };
        cardDisplay.Controls.Add(_lblAutoMatchHint);

        _cmbResolution = new DarkDropdown
        {
            Location = new Point(18, 60),
            Size = new Size(516, 36)
        };
        _cmbResolution.SetItems([
            "Auto-Match PC Screen (Recommended)",
            "1080p Standard (1920x1080 @ 160 DPI)",
            "2K QHD Sharp (2560x1440 @ 240 DPI)",
            "16:10 WQXGA Large UI (2560x1600 @ 280 DPI)"
        ], _config.ResolutionPresetIndex);
        _cmbResolution.SelectedIndexChanged += (_, _) =>
        {
            UpdateAutoMatchHint();
            if (_loadingConfig) return;
            _config.ResolutionPresetIndex = _cmbResolution.SelectedIndex;
            _config.Save();
        };
        cardDisplay.Controls.Add(_cmbResolution);

        Panel divider2 = new()
        {
            BackColor = Theme.Border,
            Location = new Point(18, 110),
            Size = new Size(516, 1)
        };
        cardDisplay.Controls.Add(divider2);

        _tglH265 = AddToggleRow(
            cardDisplay,
            122,
            "Sharp H.265 + High Bitrate (25 Mbps)",
            "Adds --video-codec=h265 --video-bit-rate=25M for crisp text");
        _tglH265.CheckedChanged += (_, _) => SaveToggles();

        _tglScreenOff = AddToggleRow(
            cardDisplay,
            164,
            "Turn Off Phone Screen While in DeX",
            "Saves battery and keeps your Galaxy cool (--turn-screen-off)");
        _tglScreenOff.CheckedChanged += (_, _) => SaveToggles();

        _tglAudio = AddToggleRow(
            cardDisplay,
            206,
            "Route Phone Audio to PC",
            "Streams phone sound to Windows (off adds --no-audio)");
        _tglAudio.CheckedChanged += (_, _) => SaveToggles();

        _tglAutoWake = AddToggleRow(
            cardDisplay,
            248,
            "Auto-Wake Display on Launch",
            "Sends KEYCODE_WAKEUP so DeX never starts on a blank screen");
        _tglAutoWake.CheckedChanged += (_, _) => SaveToggles();

        // ----- Action Buttons -----
        _btnLaunch = new RoundedButton
        {
            Text = "Launch Samsung DeX",
            Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold),
            Location = new Point(24, 624),
            Size = new Size(552, 46),
            CornerRadius = 10,
            NormalColor = Theme.Primary,
            HoverColor = Theme.PrimaryHover,
            PressedColor = Theme.PrimaryPressed
        };
        _btnLaunch.Click += async (_, _) => await LaunchDeXAsync();
        Controls.Add(_btnLaunch);

        _btnShortcut = new RoundedButton
        {
            Text = "Create Desktop Shortcut",
            Font = new Font("Segoe UI Semibold", 9.2f, FontStyle.Bold),
            Location = new Point(24, 678),
            Size = new Size(552, 36),
            CornerRadius = 8,
            NormalColor = Theme.BgControl,
            HoverColor = Theme.BgControlHover,
            PressedColor = Theme.PrimaryPressed,
            BorderColor = Theme.BorderSubtle
        };
        _btnShortcut.Click += (_, _) => CreateShortcut();
        Controls.Add(_btnShortcut);

        _lblActionMessage = new Label
        {
            Text = string.Empty,
            Font = new Font("Segoe UI", 8.2f),
            ForeColor = Theme.TextSecondary,
            BackColor = Theme.BgMain,
            TextAlign = ContentAlignment.MiddleCenter,
            UseMnemonic = false,
            AutoSize = false,
            Location = new Point(24, 718),
            Size = new Size(552, 18)
        };
        Controls.Add(_lblActionMessage);

        // ----- Footer (tight fit, zero dead space) -----
        _lblFooterStatus = new Label
        {
            Text = "Checking scrcpy installation...",
            Font = new Font("Segoe UI", 8.3f),
            ForeColor = Theme.TextMuted,
            BackColor = Theme.BgMain,
            UseMnemonic = false,
            AutoSize = true,
            Location = new Point(26, 742)
        };
        Controls.Add(_lblFooterStatus);

        LinkLabel lnkGithub = new()
        {
            Text = "GitHub: BIBRX-sudo",
            Font = new Font("Segoe UI", 8.3f),
            LinkColor = Theme.TextSecondary,
            ActiveLinkColor = Theme.Primary,
            VisitedLinkColor = Theme.TextSecondary,
            BackColor = Theme.BgMain,
            UseMnemonic = false,
            AutoSize = true,
            Location = new Point(460, 742)
        };
        lnkGithub.LinkClicked += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://github.com/BIBRX-sudo/samsung-dex-wireless-launcher")
                {
                    UseShellExecute = true
                });
            }
            catch
            {
                // Ignore browser launch errors.
            }
        };
        lnkGithub.Left = ClientSize.Width - 24 - lnkGithub.PreferredWidth;
        Controls.Add(lnkGithub);

        // Fit bottom tightly to footer controls.
        int footerBottom = Math.Max(_lblFooterStatus.Bottom, lnkGithub.Bottom);
        ClientSize = new Size(600, footerBottom + 14);

        LoadConfigIntoUi();
        Shown += async (_, _) => await InitializeAsync();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyWindows11DarkFrame(Handle, roundedCorners: true);
    }

    private static Label MakeSectionLabel(string text, int x, int y) => new()
    {
        Text = text,
        Font = new Font("Segoe UI Semibold", 7.8f, FontStyle.Bold),
        ForeColor = Theme.Primary,
        BackColor = Theme.BgCard,
        UseMnemonic = false,
        AutoSize = true,
        Location = new Point(x, y)
    };

    private static Label MakeFieldLabel(string text, int x, int y) => new()
    {
        Text = text,
        Font = new Font("Segoe UI", 8.8f),
        ForeColor = Theme.TextSecondary,
        BackColor = Theme.BgCard,
        UseMnemonic = false,
        AutoSize = true,
        Location = new Point(x, y)
    };

    private ToggleSwitch AddToggleRow(RoundedCard card, int y, string title, string subtitle)
    {
        Label lblTitle = new()
        {
            Text = title,
            Font = new Font("Segoe UI Semibold", 9.1f, FontStyle.Bold),
            ForeColor = Theme.TextPrimary,
            BackColor = Theme.BgCard,
            UseMnemonic = false,
            AutoSize = true,
            Location = new Point(18, y)
        };
        card.Controls.Add(lblTitle);

        Label lblSub = new()
        {
            Text = subtitle,
            Font = new Font("Segoe UI", 7.9f),
            ForeColor = Theme.TextMuted,
            BackColor = Theme.BgCard,
            UseMnemonic = false,
            AutoSize = true,
            Location = new Point(18, y + 18)
        };
        card.Controls.Add(lblSub);

        ToggleSwitch toggle = new()
        {
            Location = new Point(490, y + 7)
        };
        card.Controls.Add(toggle);
        return toggle;
    }

    private void LoadConfigIntoUi()
    {
        _loadingConfig = true;
        _txtIp.Text = _config.LastIp;
        _cmbResolution.SelectedIndex = Math.Clamp(_config.ResolutionPresetIndex, 0, 3);
        _tglH265.Checked = _config.HighBitrateH265;
        _tglScreenOff.Checked = _config.TurnOffPhoneScreen;
        _tglAudio.Checked = _config.RouteAudioToPc;
        _tglAutoWake.Checked = _config.AutoWakeDisplay;
        _loadingConfig = false;
        UpdateAutoMatchHint();
    }

    private void SaveToggles()
    {
        if (_loadingConfig) return;
        _config.HighBitrateH265 = _tglH265.Checked;
        _config.TurnOffPhoneScreen = _tglScreenOff.Checked;
        _config.RouteAudioToPc = _tglAudio.Checked;
        _config.AutoWakeDisplay = _tglAutoWake.Checked;
        _config.Save();
    }

    private void UpdateAutoMatchHint()
    {
        (_, string label) = AdbScrcpyService.ResolveDisplayPreset(_cmbResolution.SelectedIndex);
        _lblAutoMatchHint.Text = label;
    }

    private void SetStatus(string text, BadgeTone tone)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => SetStatus(text, tone));
            return;
        }
        _statusPill.UpdateStatus(text, tone);
        _statusPill.Left = ClientSize.Width - 24 - _statusPill.Width;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _btnLaunch.Enabled = !busy;
        _btnScan.Enabled = !busy;
        _btnUsbRefresh.Enabled = !busy;
        _btnPair.Enabled = !busy;
        _btnShortcut.Enabled = !busy;
    }

    private async Task InitializeAsync()
    {
        try
        {
            SetBusy(true);
            SetStatus("Setting up...", BadgeTone.Warning);

            Progress<string> progress = new(msg => _lblFooterStatus.Text = msg);
            _tools = await AdbScrcpyService.EnsureScrcpyAsync(progress);
            string versionLabel = await AdbScrcpyService.GetScrcpyVersionLabelAsync(_tools.ScrcpyExe);
            _lblFooterStatus.Text = versionLabel;

            await DetectUsbAsync(announceMissing: false);
        }
        catch (Exception ex)
        {
            _lblFooterStatus.Text = "scrcpy setup failed";
            SetStatus("Setup Error", BadgeTone.Error);
            _lblActionMessage.ForeColor = Theme.Error;
            _lblActionMessage.Text = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task DetectUsbAsync(bool announceMissing)
    {
        if (_tools is null) return;

        bool prevBusy = _busy;
        if (!prevBusy) SetBusy(true);

        try
        {
            Progress<string> progress = new(msg => _lblActionMessage.Text = msg);
            DetectedDevice? usb = await AdbScrcpyService.DetectUsbAndEnableWirelessAsync(_tools.AdbExe, progress);
            if (usb is not null)
            {
                _txtIp.Text = usb.Ip;
                _config.LastIp = usb.Ip;
                _config.Save();
                SetStatus($"Connected: {usb.Model} ({usb.Ip})", BadgeTone.Success);
                _lblActionMessage.ForeColor = Theme.Success;
                _lblActionMessage.Text = "USB wireless mode enabled! Safe to unplug USB cable.";
                return;
            }

            if (!string.IsNullOrWhiteSpace(_txtIp.Text))
            {
                (bool ok, string model) = await AdbScrcpyService.TryConnectWirelessAsync(_tools.AdbExe, _txtIp.Text, disconnectFirst: false);
                if (ok)
                {
                    string displayIp = _txtIp.Text.Trim();
                    SetStatus($"Connected: {model} ({displayIp})", BadgeTone.Success);
                    _lblActionMessage.ForeColor = Theme.TextSecondary;
                    _lblActionMessage.Text = "Saved Galaxy device is online and ready.";
                    return;
                }
            }

            SetStatus("Ready to Connect", BadgeTone.Neutral);
            if (announceMissing)
            {
                _lblActionMessage.ForeColor = Theme.Warning;
                _lblActionMessage.Text = "No USB phone found. Enable USB debugging or click Auto-Scan Wi-Fi.";
            }
            else
            {
                _lblActionMessage.Text = string.Empty;
            }
        }
        catch (Exception ex)
        {
            SetStatus("Detection Failed", BadgeTone.Error);
            _lblActionMessage.ForeColor = Theme.Error;
            _lblActionMessage.Text = ex.Message;
        }
        finally
        {
            if (!prevBusy) SetBusy(false);
        }
    }

    private async Task RunSubnetScanAsync()
    {
        if (_tools is null)
        {
            _tools = await AdbScrcpyService.EnsureScrcpyAsync(new Progress<string>(m => _lblFooterStatus.Text = m));
        }

        SetBusy(true);
        SetStatus("Scanning Wi-Fi...", BadgeTone.Warning);
        _lblActionMessage.ForeColor = Theme.TextSecondary;

        try
        {
            Progress<string> progress = new(m => _lblActionMessage.Text = m);
            List<DetectedDevice> found = await AdbScrcpyService.ScanSubnetAsync(_tools.AdbExe, progress);

            if (found.Count == 0)
            {
                SetStatus("No Device Found", BadgeTone.Warning);
                _lblActionMessage.ForeColor = Theme.Warning;
                _lblActionMessage.Text = "No port 5555 devices found. Plug in USB once or use Wireless Pairing.";
                return;
            }

            DetectedDevice best = found[0];
            _txtIp.Text = best.Ip;
            _config.LastIp = best.Ip;
            _config.Save();

            foreach (DetectedDevice other in found.Skip(1))
            {
                await AdbScrcpyService.RunProcessAsync(_tools.AdbExe, ["disconnect", other.Endpoint], 3000);
            }

            SetStatus($"Connected: {best.Model} ({best.Ip})", BadgeTone.Success);
            _lblActionMessage.ForeColor = Theme.Success;
            _lblActionMessage.Text = found.Count == 1
                ? $"Found {best.Model} at {best.Ip}."
                : $"Found {found.Count} devices; selected {best.Model} ({best.Ip}).";
        }
        catch (Exception ex)
        {
            SetStatus("Scan Error", BadgeTone.Error);
            _lblActionMessage.ForeColor = Theme.Error;
            _lblActionMessage.Text = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task PairDeviceAsync()
    {
        if (_tools is null)
        {
            _lblPairFeedback.ForeColor = Theme.Error;
            _lblPairFeedback.Text = "Wait for scrcpy setup to finish before pairing.";
            return;
        }

        SetBusy(true);
        _lblPairFeedback.ForeColor = Theme.TextSecondary;
        _lblPairFeedback.Text = "Pairing with Galaxy phone...";

        try
        {
            (bool ok, string message) = await AdbScrcpyService.PairWirelessAsync(
                _tools.AdbExe,
                _txtPairEndpoint.Text,
                _txtPairCode.Text);

            _lblPairFeedback.ForeColor = ok ? Theme.Success : Theme.Error;
            _lblPairFeedback.Text = message.Replace('\r', ' ').Replace('\n', ' ');

            if (ok)
            {
                string host = _txtPairEndpoint.Text.Trim().Split(':')[0];
                if (string.IsNullOrWhiteSpace(_txtIp.Text) && !string.IsNullOrWhiteSpace(host))
                {
                    _txtIp.Text = host;
                }
                SetStatus("Paired Successfully", BadgeTone.Success);
            }
        }
        catch (Exception ex)
        {
            _lblPairFeedback.ForeColor = Theme.Error;
            _lblPairFeedback.Text = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task LaunchDeXAsync()
    {
        if (_busy) return;

        SetBusy(true);
        _lblActionMessage.ForeColor = Theme.TextSecondary;

        try
        {
            if (_tools is null)
            {
                SetStatus("Downloading scrcpy...", BadgeTone.Warning);
                _tools = await AdbScrcpyService.EnsureScrcpyAsync(new Progress<string>(m => _lblFooterStatus.Text = m));
                _lblFooterStatus.Text = await AdbScrcpyService.GetScrcpyVersionLabelAsync(_tools.ScrcpyExe);
            }

            string rawTarget = _txtIp.Text.Trim();
            if (string.IsNullOrWhiteSpace(rawTarget))
            {
                _lblActionMessage.Text = "No IP entered — checking USB and Wi-Fi automatically...";
                DetectedDevice? usb = await AdbScrcpyService.DetectUsbAndEnableWirelessAsync(_tools.AdbExe);
                if (usb is not null)
                {
                    rawTarget = usb.Ip;
                    _txtIp.Text = rawTarget;
                }
                else
                {
                    List<DetectedDevice> scanned = await AdbScrcpyService.ScanSubnetAsync(_tools.AdbExe);
                    if (scanned.Count > 0)
                    {
                        rawTarget = scanned[0].Ip;
                        _txtIp.Text = rawTarget;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(rawTarget))
            {
                SetStatus("Device Not Found", BadgeTone.Warning);
                _lblActionMessage.ForeColor = Theme.Warning;
                _lblActionMessage.Text = "Plug in USB once, run Auto-Scan Wi-Fi, or type your phone's IP.";
                return;
            }

            _config.LastIp = rawTarget;
            _config.Save();

            bool hasExplicitPort = rawTarget.Contains(':');
            string endpoint = AdbScrcpyService.NormalizeEndpoint(rawTarget);

            SetStatus("Connecting...", BadgeTone.Warning);
            _lblActionMessage.Text = $"Connecting to {endpoint}...";

            (bool connected, string model) = await AdbScrcpyService.TryConnectWirelessAsync(
                _tools.AdbExe,
                endpoint,
                disconnectFirst: true);

            if (!connected)
            {
                SetStatus("Connection Failed", BadgeTone.Error);
                _lblActionMessage.ForeColor = Theme.Error;
                _lblActionMessage.Text = $"Could not reach {endpoint}. Check Wi-Fi, reboot USB reset, or Wireless Debugging port.";
                return;
            }

            if (_config.AutoWakeDisplay)
            {
                _lblActionMessage.Text = "Waking Galaxy display...";
                await AdbScrcpyService.WakeDisplayAsync(_tools.AdbExe, endpoint);
            }

            string displayIp = hasExplicitPort ? endpoint : rawTarget;
            SetStatus($"Connected: {model} ({displayIp})", BadgeTone.Success);
            _lblActionMessage.ForeColor = Theme.Success;
            _lblActionMessage.Text = "Launching Samsung DeX...";

            Process proc = AdbScrcpyService.StartScrcpyHidden(
                _tools.ScrcpyExe,
                endpoint,
                useTcpIpFlag: false,
                _config);

            _ = MonitorScrcpyExitAsync(proc);
        }
        catch (Exception ex)
        {
            SetStatus("Launch Error", BadgeTone.Error);
            _lblActionMessage.ForeColor = Theme.Error;
            _lblActionMessage.Text = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task MonitorScrcpyExitAsync(Process proc)
    {
        try
        {
            // Drain both pipes concurrently so scrcpy never deadlocks on a full stdout buffer.
            Task<string> outTask = proc.StandardOutput.ReadToEndAsync();
            Task<string> errTask = proc.StandardError.ReadToEndAsync();
            await proc.WaitForExitAsync().ConfigureAwait(false);
            _ = await outTask.ConfigureAwait(false);
            string err = await errTask.ConfigureAwait(false);

            if (proc.ExitCode != 0 && !IsDisposed)
            {
                string firstLine = err.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).LastOrDefault()
                    ?? $"scrcpy exited with code {proc.ExitCode}.";
                BeginInvoke(() =>
                {
                    SetStatus("DeX Exited", BadgeTone.Error);
                    _lblActionMessage.ForeColor = Theme.Error;
                    _lblActionMessage.Text = firstLine;
                });
            }
            else if (!IsDisposed)
            {
                BeginInvoke(() =>
                {
                    _lblActionMessage.ForeColor = Theme.TextSecondary;
                    _lblActionMessage.Text = "Samsung DeX session ended cleanly.";
                });
            }
        }
        catch
        {
            // Ignore shutdown races.
        }
        finally
        {
            proc.Dispose();
        }
    }

    private void CreateShortcut()
    {
        try
        {
            string path = AdbScrcpyService.CreateDesktopShortcut();
            _lblActionMessage.ForeColor = Theme.Success;
            _lblActionMessage.Text = $"Created Desktop shortcut: {Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            _lblActionMessage.ForeColor = Theme.Error;
            _lblActionMessage.Text = $"Shortcut failed: {ex.Message}";
        }
    }
}
