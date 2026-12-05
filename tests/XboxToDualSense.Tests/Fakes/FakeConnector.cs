using XboxToDualSense.Bridge;

namespace XboxToDualSense.Tests.Fakes;

/// <summary>Her çağrıda sıradaki öğe Exception ise fırlatır, FakeSession ise döndürür.</summary>
public sealed class FakeConnector(params object[] results) : IDeviceConnector
{
    private int _calls;

    public int Calls => Volatile.Read(ref _calls);

    public Task<IDeviceSession> ConnectAsync(string deviceType, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var i = Interlocked.Increment(ref _calls) - 1;
        if (i >= results.Length)
            return WaitForeverAsync(ct);   // sonuçlar bitti: iptale kadar bekle
        return results[i] switch
        {
            Exception ex => Task.FromException<IDeviceSession>(ex),
            FakeSession s => Task.FromResult<IDeviceSession>(s),
            var other => throw new InvalidOperationException($"Beklenmeyen öğe: {other}"),
        };
    }

    private static async Task<IDeviceSession> WaitForeverAsync(CancellationToken ct)
    {
        await Task.Delay(Timeout.Infinite, ct);
        throw new InvalidOperationException();
    }
}
