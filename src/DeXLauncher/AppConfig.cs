using System.Text.Json;

namespace DeXLauncher;

internal sealed class AppConfig
{
    public string LastIp { get; set; } = string.Empty;
    public int ResolutionPresetIndex { get; set; } = 0;
    public bool HighBitrateH265 { get; set; } = true;
    public bool TurnOffPhoneScreen { get; set; } = false;
    public bool RouteAudioToPc { get; set; } = true;
    public bool AutoWakeDisplay { get; set; } = true;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static string ConfigPath =>
        Path.Combine(AppContext.BaseDirectory, "config.json");

    public static string LegacyLastIpPath =>
        Path.Combine(AppContext.BaseDirectory, "last_ip.txt");

    public static AppConfig Load()
    {
        AppConfig config = new();

        try
        {
            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                AppConfig? parsed = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
                if (parsed is not null)
                {
                    config = parsed;
                }
            }
        }
        catch
        {
            // Fall back to defaults if config.json is unreadable or corrupted.
        }

        if (string.IsNullOrWhiteSpace(config.LastIp) && File.Exists(LegacyLastIpPath))
        {
            try
            {
                string legacy = File.ReadAllText(LegacyLastIpPath).Trim();
                if (!string.IsNullOrWhiteSpace(legacy))
                {
                    config.LastIp = legacy;
                }
            }
            catch
            {
                // Ignore legacy file read errors.
            }
        }

        config.ResolutionPresetIndex = Math.Clamp(config.ResolutionPresetIndex, 0, 3);
        return config;
    }

    public void Save()
    {
        try
        {
            string json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(ConfigPath, json);

            if (!string.IsNullOrWhiteSpace(LastIp))
            {
                File.WriteAllText(LegacyLastIpPath, LastIp.Trim() + Environment.NewLine);
            }
        }
        catch
        {
            // Ignore write errors in read-only directories.
        }
    }
}
