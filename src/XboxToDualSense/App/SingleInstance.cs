namespace XboxToDualSense.App;

/// <summary>Aynı anda tek kopya çalışmasını sağlayan adlandırılmış mutex kilidi.</summary>
public sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;
    private bool _disposed;

    private SingleInstance(Mutex mutex) => _mutex = mutex;

    /// <summary>Başka bir kopya kilidi tutuyorsa null döner.</summary>
    public static SingleInstance? TryAcquire(string name)
    {
        var mutex = new Mutex(true, $"Local\\{name}", out var createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            return null;
        }
        return new SingleInstance(mutex);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _mutex.ReleaseMutex(); }
        catch (ApplicationException) { /* başka iş parçacığından bırakılamaz; süreç bitince işletim sistemi bırakır */ }
        _mutex.Dispose();
    }
}
