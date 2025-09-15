using Microsoft.Win32;
using System.Diagnostics;

namespace NetDaemonTrayApp;

internal static class StartupManager
{
    private const string RunKeyPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
    private const string AppName = "NetDaemonTrayApp";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            if (key == null) return false;
            var value = key.GetValue(AppName) as string;
            if (string.IsNullOrWhiteSpace(value)) return false;
            return value.Contains(GetExePath(), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static void Enable()
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        key.SetValue(AppName, '"' + GetExePath() + '"');
    }

    public static void Disable()
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        key.DeleteValue(AppName, throwOnMissingValue: false);
    }

    private static string GetExePath()
    {
        // Environment.ProcessPath returns the real path in single-file publish
        var path = Environment.ProcessPath;
        if (!string.IsNullOrEmpty(path)) return path!;
        // Avoid Assembly.Location to prevent IL3000 warnings in single-file scenarios
        return Process.GetCurrentProcess().MainModule?.FileName
               ?? AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
    }
}
