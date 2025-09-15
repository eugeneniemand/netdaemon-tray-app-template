using System;
using System.IO;
using System.Text.Json;

namespace NetDaemonTrayApp;

internal sealed class UserSettings
{
    private static readonly string SettingsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NetDaemonTrayApp");
    private static readonly string SettingsPath = Path.Combine(SettingsDir, "user-settings.json");

    public static UserSettings Current { get; private set; } = Load();

    public bool AutoStartDaemon { get; set; } = false;

    public void Save()
    {
        Directory.CreateDirectory(SettingsDir);
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SettingsPath, json);
    }

    private static UserSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var settings = JsonSerializer.Deserialize<UserSettings>(json);
                if (settings != null)
                    return settings;
            }
        }
        catch
        {
            // Ignore corrupt settings and fall back to defaults
        }
        return new UserSettings();
    }
}

