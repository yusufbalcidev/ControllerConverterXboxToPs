using System.Globalization;
using XboxToDualSense.Viiper;

namespace XboxToDualSense.App;

/// <summary>Komut satırı seçenekleri.</summary>
public sealed record CliOptions(string DeviceType, string Host, int Port, bool SelfTest = false, bool Console = false)
{
    public const string Usage =
        "Kullanım: XboxToDualSense.exe [--device dualsenseedge|dualsense] [--viiper host:port] [--selftest] [--console]\n" +
        "  --device    PS Remote Play'e gösterilecek kol (varsayılan: dualsenseedge)\n" +
        "  --viiper    VIIPER adresi (varsayılan: 127.0.0.1:3242)\n" +
        "  --selftest  Xbox kolu yerine hazır tuş dizisi gönderir (doğrulama için; konsol modunda çalışır)\n" +
        "  --console   Sistem tepsisi yerine konsol penceresinde çalışır";

    /// <summary>Hata durumunda Türkçe mesajlı <see cref="ArgumentException"/> fırlatır.</summary>
    public static CliOptions Parse(string[] args)
    {
        var device = DeviceTypes.DualSenseEdge;
        var host = "127.0.0.1";
        var port = 3242;
        var selfTest = false;
        var console = false;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "--device":
                    device = Value(args, ref i, arg).ToLowerInvariant();
                    if (!DeviceTypes.All.Contains(device))
                        throw new ArgumentException(
                            $"Geçersiz --device değeri: '{device}'. Kullanılabilir: {string.Join(", ", DeviceTypes.All)}");
                    break;

                case "--viiper":
                    (host, port) = ParseEndpoint(Value(args, ref i, arg));
                    break;

                case "--selftest":
                    selfTest = true;
                    break;

                case "--console":
                    console = true;
                    break;

                default:
                    throw new ArgumentException($"Bilinmeyen argüman: '{arg}'");
            }
        }

        return new CliOptions(device, host, port, selfTest, console);
    }

    private static string Value(string[] args, ref int i, string name)
    {
        if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            throw new ArgumentException($"{name} için değer eksik.");
        return args[++i];
    }

    private static (string Host, int Port) ParseEndpoint(string value)
    {
        var sep = value.LastIndexOf(':');
        if (sep <= 0 || sep == value.Length - 1)
            throw new ArgumentException($"Geçersiz --viiper değeri: '{value}'. Beklenen biçim: host:port");
        var host = value[..sep];
        if (!int.TryParse(value[(sep + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port is < 1 or > 65535)
            throw new ArgumentException($"Geçersiz port: '{value[(sep + 1)..]}'. Port 1-65535 arasında olmalı.");
        return (host, port);
    }
}
