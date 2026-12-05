using System.Net.Sockets;
using XboxToDualSense.Bridge;
using XboxToDualSense.DualSense;

namespace XboxToDualSense.Viiper;

/// <summary>
/// VIIPER cihaz akışı: 33 baytlık giriş paketleri yazılır, 6 baytlık geri bildirim çerçeveleri okunur.
/// </summary>
public sealed class DeviceStream : IDeviceSession
{
    private readonly TcpClient _client;
    private readonly NetworkStream _stream;
    private readonly Func<Task>? _onDispose;
    private readonly Lock _sendLock = new();
    private int _disposed;

    internal DeviceStream(TcpClient client, Func<Task>? onDispose)
    {
        _client = client;
        _stream = client.GetStream();
        _onDispose = onDispose;
        Completion = Task.Run(ReceiveLoopAsync);
    }

    public event Action<DsFeedback>? Feedback;

    public Task Completion { get; }

    public void Send(DsInput input)
    {
        var wire = input.ToWire();
        lock (_sendLock)
            _stream.Write(wire);
    }

    private async Task ReceiveLoopAsync()
    {
        var buf = new byte[DsFeedback.WireSize];
        try
        {
            while (true)
            {
                await _stream.ReadExactlyAsync(buf);
                Feedback?.Invoke(DsFeedback.FromWire(buf));
            }
        }
        catch (EndOfStreamException)
        {
            // Sunucu akışı kapattı: normal bitiş.
        }
        catch (Exception) when (Volatile.Read(ref _disposed) != 0)
        {
            // Akışı biz kapattık: normal bitiş.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _client.Dispose();
        try { await Completion; } catch { /* kapanışta önemsiz */ }
        if (_onDispose is not null)
        {
            try { await _onDispose(); } catch { /* cihaz kaldırma hatası yutulur */ }
        }
    }
}
