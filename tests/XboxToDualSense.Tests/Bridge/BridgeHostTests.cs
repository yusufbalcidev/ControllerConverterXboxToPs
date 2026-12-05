using System.Net.Sockets;
using XboxToDualSense.Bridge;
using XboxToDualSense.DualSense;
using XboxToDualSense.Mapping;
using XboxToDualSense.Tests.Fakes;
using static XboxToDualSense.Tests.Fakes.TestUtil;

namespace XboxToDualSense.Tests.Bridge;

public class BridgeHostTests
{
    readonly FakePad pad = new();
    readonly SyncStringWriter log = new();
    BridgeHost Host(FakeConnector c) => new(c, pad, new PadMapper(), "dualsenseedge", () => 0, log, pollIntervalMs: 1, retryDelayMs: 10);

    [Fact]
    public async Task RunAsync_WhenConnectFails_RetriesUntilConnected()
    {
        var s = new FakeSession();
        var c = new FakeConnector(new SocketException(10061), new SocketException(10061), s);
        using var cts = new CancellationTokenSource();
        var run = Host(c).RunAsync(cts.Token);
        await WaitUntil(() => s.Sent.Count > 0);
        cts.Cancel(); await run;
        Assert.Equal(3, c.Calls);
        Assert.Contains("yeniden denenecek", log.ToString());
        Assert.Contains("(VIIPER sunucusu çalışıyor mu?)", log.ToString());
    }

    [Fact]
    public async Task RunAsync_WhenSessionEnds_Reconnects()
    {
        var s1 = new FakeSession(); var s2 = new FakeSession();
        var c = new FakeConnector(s1, s2);
        using var cts = new CancellationTokenSource();
        var run = Host(c).RunAsync(cts.Token);
        await WaitUntil(() => s1.Sent.Count > 0);
        s1.Done.SetResult();
        await WaitUntil(() => s2.Sent.Count > 0);
        cts.Cancel(); await run;
        Assert.True(s1.Disposed);
        Assert.Contains("koptu", log.ToString());
    }

    [Fact]
    public async Task RunAsync_WhenSendThrows_Reconnects()
    {
        var s1 = new FakeSession { ThrowOnSend = new IOException("kırık") }; var s2 = new FakeSession();
        var c = new FakeConnector(s1, s2);
        using var cts = new CancellationTokenSource();
        var run = Host(c).RunAsync(cts.Token);
        await WaitUntil(() => s2.Sent.Count > 0);
        cts.Cancel(); await run;
        Assert.True(s1.Disposed);
        Assert.Contains("VIIPER bağlantı hatası: kırık", log.ToString());
    }

    [Fact]
    public async Task RunAsync_OnCancel_StopsRumbleAndDisposesSession()
    {
        var s = new FakeSession();
        using var cts = new CancellationTokenSource();
        var run = Host(new FakeConnector(s)).RunAsync(cts.Token);
        await WaitUntil(() => s.Sent.Count > 0);
        s.Raise(new DsFeedback(100, 200, 0, 0, 0, 0));
        Assert.Contains(((byte)200, (byte)100), pad.Rumble);
        cts.Cancel(); await run.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(((byte)0, (byte)0), pad.Rumble[^1]);
        Assert.True(s.Disposed);
    }

    /// <summary>Arka plan iş parçacığından yazılan log'u güvenle okumak için.</summary>
    public sealed class SyncStringWriter : StringWriter
    {
        public override void Write(char value) { lock (this) base.Write(value); }
        public override void Write(string? value) { lock (this) base.Write(value); }
        public override void WriteLine(string? value) { lock (this) base.WriteLine(value); }
        public override string ToString() { lock (this) return base.ToString(); }
    }
}
