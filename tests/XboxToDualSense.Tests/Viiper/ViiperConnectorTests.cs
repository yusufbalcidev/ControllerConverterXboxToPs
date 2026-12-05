using XboxToDualSense.Tests.Fakes;
using XboxToDualSense.Viiper;

namespace XboxToDualSense.Tests.Viiper;

public class ViiperConnectorTests
{
    static string? Respond(string p, string buses = "[]", string version = "0.9.0") => p switch {
        "ping" => $"{{\"server\":\"VIIPER\",\"version\":\"{version}\"}}",
        "bus/list" => $"{{\"buses\":{buses}}}",
        "bus/create" => "{\"busId\":1}",
        _ when p.Contains("/add ") => $"{{\"busId\":{p.Split('/')[1]},\"devId\":\"1\",\"vid\":\"0x054c\",\"pid\":\"0x0df2\",\"type\":\"dualsenseedge\",\"deviceSpecific\":null}}",
        _ when p.Contains("/remove ") => "{\"busId\":1,\"devId\":\"1\"}",
        _ => null,   // akış
    };

    [Fact]
    public async Task NoBus_CreatesBusAddsDeviceOpensStream()
    {
        await using var srv = new FakeViiperServer(p => Respond(p));
        var log = new StringWriter();
        await using var s = await new ViiperConnector(new ViiperClient("127.0.0.1", srv.Port), log).ConnectAsync("dualsenseedge", default);
        await TestUtil.WaitUntil(() => srv.Requests.Count >= 5);
        Assert.Equal(new[] { "ping", "bus/list", "bus/create", "bus/1/add {\"type\":\"dualsenseedge\"}", "bus/1/1" }, srv.Requests);
        Assert.Contains("Sanal DualSense Edge takıldı (bus 1, cihaz 1)", log.ToString());
    }

    [Fact]
    public async Task ExistingBus_IsReused()
    {
        await using var srv = new FakeViiperServer(p => Respond(p, buses: "[4,6]"));
        await using var s = await new ViiperConnector(new ViiperClient("127.0.0.1", srv.Port), TextWriter.Null).ConnectAsync("dualsenseedge", default);
        Assert.Contains("bus/4/add {\"type\":\"dualsenseedge\"}", srv.Requests);
        Assert.DoesNotContain("bus/create", srv.Requests);
    }

    [Fact]
    public async Task OtherVersion_LogsWarning()
    {
        await using var srv = new FakeViiperServer(p => Respond(p, version: "0.10.0"));
        var log = new StringWriter();
        await using var s = await new ViiperConnector(new ViiperClient("127.0.0.1", srv.Port), log).ConnectAsync("dualsenseedge", default);
        Assert.Contains("Uyarı", log.ToString());
    }

    [Fact]
    public async Task DisposingSession_RemovesDevice()
    {
        await using var srv = new FakeViiperServer(p => Respond(p));
        var s = await new ViiperConnector(new ViiperClient("127.0.0.1", srv.Port), TextWriter.Null).ConnectAsync("dualsenseedge", default);
        await s.DisposeAsync();
        Assert.Contains("bus/1/remove 1", srv.Requests);
    }
}
