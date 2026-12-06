using Microsoft.Win32;

namespace XboxToDualSense.App;

/// <summary>Windows oturum açılışında başlatma (HKCU\...\Run). Yönetici izni gerekmez.</summary>
public sealed class Autostart(string keyPath, string valueName, string exePath)
{
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private string Command => $"\"{exePath}\"";

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(keyPath);
            return string.Equals(key?.GetValue(valueName) as string, Command, StringComparison.OrdinalIgnoreCase);
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(keyPath);
            if (value) key.SetValue(valueName, Command);
            else key.DeleteValue(valueName, throwOnMissingValue: false);
        }
    }
}
