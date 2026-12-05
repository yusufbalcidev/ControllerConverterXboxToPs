using XboxToDualSense.Bridge;

namespace XboxToDualSense.Viiper;

/// <summary>VIIPER'a bağlanır, sanal kolu takar ve cihaz akışını açar.</summary>
public sealed class ViiperConnector(ViiperClient client, TextWriter log) : IDeviceConnector
{
    private const int RemoveTimeoutMs = 1000;

    public async Task<IDeviceSession> ConnectAsync(string deviceType, CancellationToken ct)
    {
        var version = await client.PingAsync(ct);
        log.WriteLine($"VIIPER {version} bulundu.");
        if (!version.StartsWith("0.9.", StringComparison.Ordinal))
            log.WriteLine($"Uyarı: bu program VIIPER 0.9.x ile test edildi; sunucu sürümü {version}. Veri biçimi farklı olabilir.");

        var buses = await client.ListBusesAsync(ct);
        var busId = buses.Count == 0 ? await client.CreateBusAsync(ct) : buses[0];
        var devId = await client.AddDeviceAsync(busId, deviceType, ct);

        DeviceStream stream;
        try
        {
            stream = await client.OpenStreamAsync(busId, devId, () => RemoveQuietlyAsync(busId, devId), ct);
        }
        catch
        {
            await RemoveQuietlyAsync(busId, devId);
            throw;
        }

        log.WriteLine($"Sanal {DeviceTypes.DisplayName(deviceType)} takıldı (bus {busId}, cihaz {devId}). Şimdi PS Remote Play'i açabilirsin.");
        return stream;
    }

    private async Task RemoveQuietlyAsync(uint busId, string devId)
    {
        using var cts = new CancellationTokenSource(RemoveTimeoutMs);
        try { await client.RemoveDeviceAsync(busId, devId, cts.Token); }
        catch { /* sunucu yoksa ya da cihaz zaten silindiyse önemsiz */ }
    }
}
