using System.Net;
using System.Net.Sockets;
using XboxToDualSense.DualSense;
using XboxToDualSense.Tests.Fakes;
using XboxToDualSense.Viiper;

namespace XboxToDualSense.Tests.Viiper;

public class ViiperClientTests
{
    static readonly CancellationToken Ct = CancellationToken.None;
    const string AddOk = "{\"busId\":1,\"devId\":\"3\",\"vid\":\"0x054c\",\"pid\":\"0x0df2\",\"type\":\"dualsenseedge\",\"deviceSpecific\":null}";

    [Fact]
    public async Task PingAsync_SendsPingAndReturnsVersion()
    {
        await using var srv = new FakeViiperServer(_ => "{\"server\":\"VIIPER\",\"version\":\"0.9.0\"}\n");
        Assert.Equal("0.9.0", await new ViiperClient("127.0.0.1", srv.Port).PingAsync(Ct));
        Assert.Equal(new[] { "ping" }, srv.Requests);
    }

    [Fact]
    public async Task BusCalls_UseExactPathsAndParse()
    {
        await using var srv = new FakeViiperServer(p => p == "bus/list" ? "{\"buses\":[2,5]}" : "{\"busId\":7}");
        var c = new ViiperClient("127.0.0.1", srv.Port);
        Assert.Equal(new uint[] { 2, 5 }, await c.ListBusesAsync(Ct));
        Assert.Equal(7u, await c.CreateBusAsync(Ct));
        Assert.Equal(new[] { "bus/list", "bus/create" }, srv.Requests);
    }

    [Fact]
    public async Task AddDeviceAsync_SendsTypePayloadAndReturnsDevId()
    {
        await using var srv = new FakeViiperServer(_ => AddOk);
        Assert.Equal("3", await new ViiperClient("127.0.0.1", srv.Port).AddDeviceAsync(1, "dualsenseedge", Ct));
        Assert.Equal("bus/1/add {\"type\":\"dualsenseedge\"}", srv.Requests[0]);
    }

    [Fact]
    public async Task RemoveDeviceAsync_SendsDevIdPayload()
    {
        await using var srv = new FakeViiperServer(_ => "{\"busId\":1,\"devId\":\"3\"}");
        await new ViiperClient("127.0.0.1", srv.Port).RemoveDeviceAsync(1, "3", Ct);
        Assert.Equal("bus/1/remove 3", srv.Requests[0]);
    }

    [Fact]
    public async Task ErrorResponse_ThrowsViiperException()
    {
        await using var srv = new FakeViiperServer(_ => "{\"status\":409,\"title\":\"Conflict\",\"detail\":\"Failed to auto-attach device: x\"}");
        var ex = await Assert.ThrowsAsync<ViiperException>(() => new ViiperClient("127.0.0.1", srv.Port).AddDeviceAsync(1, "dualsense", Ct));
        Assert.Equal(409, ex.Status);
    }

    [Fact]
    public async Task PingAsync_NoServer_ThrowsSocketException()
    {
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop();
        await Assert.ThrowsAnyAsync<SocketException>(() => new ViiperClient("127.0.0.1", port).PingAsync(Ct));
    }

    [Fact]
    public async Task Stream_SendsHandshakeThenInputs_RaisesFeedback_CompletesOnClose()
    {
        await using var srv = new FakeViiperServer(_ => null);
        var removed = false;
        var s = await new ViiperClient("127.0.0.1", srv.Port).OpenStreamAsync(1, "3", () => { removed = true; return Task.CompletedTask; }, Ct);
        var server = await srv.StreamAccepted;
        Assert.Equal("bus/1/3", srv.Requests[0]);

        var input = new DsInput(0, 0, 0, 0, DsButtons.Cross, 0, 0, 0);
        s.Send(input);
        var buf = new byte[33];
        await server.ReadExactlyAsync(buf, Ct);
        Assert.Equal(input.ToWire(), buf);

        var got = new TaskCompletionSource<DsFeedback>();
        s.Feedback += f => got.TrySetResult(f);
        await server.WriteAsync(new byte[] { 10, 20, 0, 0, 0, 0 }, Ct);
        Assert.Equal(new DsFeedback(10, 20, 0, 0, 0, 0), await got.Task.WaitAsync(TimeSpan.FromSeconds(2)));

        server.Close();
        await s.Completion.WaitAsync(TimeSpan.FromSeconds(2));
        await s.DisposeAsync();
        Assert.True(removed);
    }
}
