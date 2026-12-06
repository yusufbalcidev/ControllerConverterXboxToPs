using XboxToDualSense.App;

namespace XboxToDualSense.Tests.App;

public class CliOptionsTests
{
    [Fact] public void Defaults() => Assert.Equal(new CliOptions("dualsenseedge", "127.0.0.1", 3242), CliOptions.Parse([]));
    [Fact] public void Device_IsLowercased() => Assert.Equal("dualsense", CliOptions.Parse(["--device", "DualSense"]).DeviceType);
    [Fact] public void Viiper_HostAndPort()
    {
        var o = CliOptions.Parse(["--viiper", "192.168.1.5:4000"]);
        Assert.Equal(("192.168.1.5", 4000), (o.Host, o.Port));
    }
    [Fact] public void InvalidDevice_ListsChoices()
        => Assert.Contains("dualsenseedge, dualsense", Assert.Throws<ArgumentException>(() => CliOptions.Parse(["--device", "ds4"])).Message);
    [Theory]
    [InlineData("--viiper", "localhost")] [InlineData("--viiper", "h:70000")] [InlineData("--foo", "x")]
    public void BadArgs_Throw(string a, string b) => Assert.Throws<ArgumentException>(() => CliOptions.Parse([a, b]));
    [Fact] public void SelfTest_DefaultsToFalse() => Assert.False(CliOptions.Parse([]).SelfTest);
    [Fact] public void SelfTest_Flag() => Assert.True(CliOptions.Parse(["--selftest"]).SelfTest);
    [Fact] public void SelfTest_WithOtherOptions()
    {
        var o = CliOptions.Parse(["--selftest", "--device", "dualsense"]);
        Assert.Equal((true, "dualsense"), (o.SelfTest, o.DeviceType));
    }
    [Fact] public void Console_DefaultsToFalse() => Assert.False(CliOptions.Parse([]).Console);
    [Fact] public void Console_Flag() => Assert.True(CliOptions.Parse(["--console"]).Console);
    [Fact] public void MissingValue_Throws() => Assert.Throws<ArgumentException>(() => CliOptions.Parse(["--device"]));
}
