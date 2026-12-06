using System.Text;

namespace XboxToDualSense.App;

public enum StatusLevel { Off, Waiting, Ready }

/// <summary>Tepsi simgesinde gösterilen köprü durumu.</summary>
public sealed record BridgeStatus(bool Enabled, bool DeviceAttached, bool PadConnected, string? LastError)
{
    public static readonly BridgeStatus Off = new(false, false, false, null);

    public StatusLevel Level =>
        !Enabled ? StatusLevel.Off
        : DeviceAttached && PadConnected ? StatusLevel.Ready
        : StatusLevel.Waiting;

    public string Summary => Level switch
    {
        StatusLevel.Off => "Kapalı — kol normal Xbox kolu olarak çalışıyor",
        StatusLevel.Ready => "Hazır — kol PS Remote Play'e PlayStation kolu olarak görünüyor",
        _ when !DeviceAttached => "VIIPER bekleniyor — VIIPER sunucusu çalışıyor mu?",
        _ => "Xbox kolu bekleniyor — kolu tak ya da aç",
    };
}

/// <summary>Köprünün günlük satırlarından durumu çıkarır.</summary>
public static class StatusTracker
{
    public static BridgeStatus Apply(BridgeStatus s, string line)
    {
        if (line.StartsWith("Sanal ", StringComparison.Ordinal) && line.Contains("takıldı", StringComparison.Ordinal))
            return s with { DeviceAttached = true, LastError = null };
        if (line.StartsWith("Xbox kolu bağlandı", StringComparison.Ordinal))
            return s with { PadConnected = true };
        if (line.StartsWith("Xbox kolu bulunamadı", StringComparison.Ordinal))
            return s with { PadConnected = false };
        if (line.StartsWith("VIIPER bağlantısı koptu", StringComparison.Ordinal))
            return s with { DeviceAttached = false, PadConnected = false };
        if (line.StartsWith("VIIPER bağlantı hatası", StringComparison.Ordinal))
            return s with { DeviceAttached = false, PadConnected = false, LastError = line };
        return s;
    }
}

/// <summary>Yazılan her tam satır için <see cref="Line"/> olayını tetikleyen, iş parçacığı güvenli yazıcı.</summary>
public sealed class LineWriter : TextWriter
{
    private readonly StringBuilder _buf = new();
    private readonly Lock _lock = new();

    public event Action<string>? Line;

    public override Encoding Encoding => Encoding.UTF8;

    public override void Write(char value)
    {
        string? done = null;
        lock (_lock)
        {
            if (value == '\n')
            {
                done = _buf.ToString().TrimEnd('\r');
                _buf.Clear();
            }
            else
            {
                _buf.Append(value);
            }
        }
        if (done is not null) Line?.Invoke(done);
    }

    public override void Write(string? value)
    {
        if (value is null) return;
        foreach (var c in value) Write(c);
    }

    public override void WriteLine(string? value)
    {
        Write(value);
        Write('\n');
    }
}
