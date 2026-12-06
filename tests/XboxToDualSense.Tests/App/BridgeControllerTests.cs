using XboxToDualSense.App;
using static XboxToDualSense.Tests.Fakes.TestUtil;

namespace XboxToDualSense.Tests.App;

public class BridgeControllerTests
{
    int started, stopped;

    Task Runner(CancellationToken ct)
    {
        Interlocked.Increment(ref started);
        return Task.Delay(Timeout.Infinite, ct).ContinueWith(_ => Interlocked.Increment(ref stopped), TaskScheduler.Default);
    }

    [Fact] public async Task Start_RunsOnce_EvenIfCalledTwice()
    {
        var c = new BridgeController(Runner);
        c.Start(); c.Start();
        await WaitUntil(() => Volatile.Read(ref started) == 1);
        Assert.True(c.IsRunning);
        await c.StopAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(1, started);
    }

    [Fact] public async Task Stop_CancelsAndWaits()
    {
        var c = new BridgeController(Runner);
        c.Start();
        await WaitUntil(() => Volatile.Read(ref started) == 1);
        await c.StopAsync(TimeSpan.FromSeconds(2));
        Assert.False(c.IsRunning);
        Assert.Equal(1, stopped);
    }

    [Fact] public async Task Stop_WhenNotRunning_DoesNothing()
        => await new BridgeController(Runner).StopAsync(TimeSpan.FromSeconds(1));

    [Fact] public async Task CanRestartAfterStop()
    {
        var c = new BridgeController(Runner);
        c.Start(); await c.StopAsync(TimeSpan.FromSeconds(2));
        c.Start();
        await WaitUntil(() => Volatile.Read(ref started) == 2);
        await c.StopAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(2, stopped);
    }

    [Fact] public async Task Stop_ReturnsAfterTimeout_IfRunnerHangs()
    {
        var c = new BridgeController(_ => Task.Delay(Timeout.Infinite));
        c.Start();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        await c.StopAsync(TimeSpan.FromMilliseconds(200));
        Assert.InRange(sw.ElapsedMilliseconds, 150, 2000);
        Assert.False(c.IsRunning);
    }
}
