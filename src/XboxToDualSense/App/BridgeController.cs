namespace XboxToDualSense.App;

/// <summary>Köprüyü açıp kapatır. Yalnızca tek bir iş parçacığından (arayüz) çağrılmalı.</summary>
public sealed class BridgeController(Func<CancellationToken, Task> runner)
{
    private CancellationTokenSource? _cts;
    private Task? _run;

    public bool IsRunning => _run is not null;

    public void Start()
    {
        if (_run is not null) return;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        _run = Task.Run(() => runner(token), CancellationToken.None);
    }

    /// <summary>İptal eder ve köprünün sanal kolu sökmesini en fazla <paramref name="timeout"/> kadar bekler.</summary>
    public async Task StopAsync(TimeSpan timeout)
    {
        if (_run is not { } run) return;
        var cts = _cts!;
        _run = null;
        _cts = null;
        cts.Cancel();
        try { await run.WaitAsync(timeout).ConfigureAwait(false); }
        catch { /* zaman aşımı ya da kapanış hatası: yine de durmuş sayılır */ }
        if (run.IsCompleted) cts.Dispose();
    }
}
