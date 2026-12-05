using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XboxToDualSense.Tests.Fakes;

/// <summary>VIIPER TCP API'sini taklit eden test sunucusu.</summary>
public sealed class FakeViiperServer : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly Func<string, string?> _respond;
    private readonly List<string> _requests = [];
    private readonly List<TcpClient> _clients = [];
    private readonly TaskCompletionSource<NetworkStream> _streamAccepted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _acceptLoop;

    /// <param name="respond">İstek metnine yanıt; null dönerse bağlantı akış modunda açık tutulur.</param>
    public FakeViiperServer(Func<string, string?> respond)
    {
        _respond = respond;
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _acceptLoop = AcceptLoopAsync();
    }

    public int Port { get; }

    public IReadOnlyList<string> Requests
    {
        get { lock (_requests) return _requests.ToArray(); }
    }

    public Task<NetworkStream> StreamAccepted => _streamAccepted.Task;

    private async Task AcceptLoopAsync()
    {
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(_cts.Token);
                lock (_clients) _clients.Add(client);
                _ = Task.Run(() => HandleAsync(client));
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (SocketException) { }
    }

    private async Task HandleAsync(TcpClient client)
    {
        try
        {
            var stream = client.GetStream();
            var bytes = new List<byte>();
            var one = new byte[1];
            // Bayt bayt '\0'a kadar oku: el sıkışmasıyla aynı pakette gelen giriş baytları yutulmaz.
            while (true)
            {
                var n = await stream.ReadAsync(one, _cts.Token);
                if (n == 0) return;
                if (one[0] == 0) break;
                bytes.Add(one[0]);
            }
            var request = Encoding.UTF8.GetString(bytes.ToArray());
            lock (_requests) _requests.Add(request);

            var response = _respond(request);
            if (response is null)
            {
                _streamAccepted.TrySetResult(stream);
                return;   // akış modu: bağlantı açık kalır, test sunucu ucunu kullanır
            }
            await stream.WriteAsync(Encoding.UTF8.GetBytes(response), _cts.Token);
            client.Close();
        }
        catch (Exception) when (_cts.IsCancellationRequested) { }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
    }

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        _listener.Stop();
        lock (_clients)
            foreach (var c in _clients) c.Dispose();
        try { await _acceptLoop; } catch { }
        _cts.Dispose();
    }
}
