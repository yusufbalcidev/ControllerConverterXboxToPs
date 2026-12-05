using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace XboxToDualSense.Viiper;

/// <summary>
/// VIIPER v0.9.0 TCP API istemcisi. Her istek yeni bir bağlantıdır:
/// <c>path[ payload]\0</c> yazılır, yanıt bağlantı kapanana kadar okunur.
/// </summary>
public sealed class ViiperClient(string host, int port, int timeoutMs = 5000)
{
    public string Host { get; } = host;
    public int Port { get; } = port;

    public async Task<string> PingAsync(CancellationToken ct)
    {
        using var doc = await RequestAsync("ping", null, ct);
        return doc.RootElement.GetProperty("version").GetString() ?? "";
    }

    public async Task<IReadOnlyList<uint>> ListBusesAsync(CancellationToken ct)
    {
        using var doc = await RequestAsync("bus/list", null, ct);
        if (!doc.RootElement.TryGetProperty("buses", out var buses) || buses.ValueKind != JsonValueKind.Array)
            return [];
        return buses.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
    }

    public async Task<uint> CreateBusAsync(CancellationToken ct)
    {
        using var doc = await RequestAsync("bus/create", null, ct);
        return doc.RootElement.GetProperty("busId").GetUInt32();
    }

    public async Task<string> AddDeviceAsync(uint busId, string deviceType, CancellationToken ct)
    {
        using var doc = await RequestAsync($"bus/{busId}/add", JsonSerializer.Serialize(new { type = deviceType }), ct);
        var dev = doc.RootElement.GetProperty("devId");
        return dev.ValueKind == JsonValueKind.String ? dev.GetString()! : dev.GetRawText();
    }

    public async Task RemoveDeviceAsync(uint busId, string devId, CancellationToken ct)
    {
        using var doc = await RequestAsync($"bus/{busId}/remove", devId, ct);
    }

    public async Task<DeviceStream> OpenStreamAsync(uint busId, string devId, Func<Task>? onDispose, CancellationToken ct)
    {
        var client = new TcpClient { NoDelay = true };
        try
        {
            await WithTimeout(ct, async t =>
            {
                await client.ConnectAsync(Host, Port, t);
                await client.GetStream().WriteAsync(Encoding.UTF8.GetBytes($"bus/{busId}/{devId}\0"), t);
            });
            return new DeviceStream(client, onDispose);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    private async Task<JsonDocument> RequestAsync(string path, string? payload, CancellationToken ct)
    {
        var line = payload is null ? path : $"{path} {payload}";
        byte[] raw = [];
        await WithTimeout(ct, async t =>
        {
            using var client = new TcpClient { NoDelay = true };
            await client.ConnectAsync(Host, Port, t);
            var stream = client.GetStream();
            await stream.WriteAsync(Encoding.UTF8.GetBytes(line + "\0"), t);
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms, t);
            raw = ms.ToArray();
        });

        var text = Encoding.UTF8.GetString(raw).TrimEnd('\n', '\0', '\r');
        var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("status", out var status))
        {
            var title = root.TryGetProperty("title", out var ti) ? ti.GetString() ?? "" : "";
            var detail = root.TryGetProperty("detail", out var de) ? de.GetString() ?? "" : "";
            var code = status.ValueKind == JsonValueKind.Number ? status.GetInt32() : 0;
            doc.Dispose();
            throw new ViiperException(code, title, detail);
        }
        return doc;
    }

    private async Task WithTimeout(CancellationToken ct, Func<CancellationToken, Task> action)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeoutMs);
        try
        {
            await action(cts.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException($"VIIPER {timeoutMs} ms içinde yanıt vermedi ({Host}:{Port}).");
        }
    }
}
