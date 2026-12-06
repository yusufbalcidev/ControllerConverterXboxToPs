using System.Text.Json;
using XboxToDualSense.Viiper;

namespace XboxToDualSense.App;

/// <summary>Tepsi uygulamasının kalıcı ayarları.</summary>
public sealed record AppSettings
{
    /// <summary>PS kolu modu açık mı (program açılınca sanal kol takılsın mı).</summary>
    public bool Enabled { get; init; } = true;

    public string DeviceType { get; init; } = DeviceTypes.DualSenseEdge;

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XboxToDualSense", "ayarlar.json");

    /// <summary>Dosya yoksa ya da bozuksa varsayılanları döndürür.</summary>
    public static AppSettings Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return new AppSettings();
            var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path)) ?? new AppSettings();
            return DeviceTypes.All.Contains(s.DeviceType) ? s : s with { DeviceType = DeviceTypes.DualSenseEdge };
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, path, overwrite: true);
    }
}
