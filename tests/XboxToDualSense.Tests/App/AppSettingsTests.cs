using XboxToDualSense.App;

namespace XboxToDualSense.Tests.App;

public sealed class AppSettingsTests : IDisposable
{
    readonly string dir = Path.Combine(Path.GetTempPath(), "x2ds-test-" + Guid.NewGuid().ToString("N"));
    string File => Path.Combine(dir, "ayarlar.json");

    public void Dispose()
    {
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
    }

    [Fact] public void Missing_ReturnsDefaults()
    {
        var s = AppSettings.Load(File);
        Assert.Equal(new AppSettings(), s);
        Assert.True(s.Enabled);
        Assert.Equal("dualsenseedge", s.DeviceType);
    }

    [Fact] public void SaveThenLoad_RoundTrips()
    {
        var s = new AppSettings { Enabled = false, DeviceType = "dualsense" };
        s.Save(File);
        Assert.Equal(s, AppSettings.Load(File));
    }

    [Fact] public void Corrupt_ReturnsDefaults()
    {
        Directory.CreateDirectory(dir);
        System.IO.File.WriteAllText(File, "{bozuk");
        Assert.Equal(new AppSettings(), AppSettings.Load(File));
    }

    [Fact] public void UnknownDevice_FallsBackToEdge()
    {
        Directory.CreateDirectory(dir);
        System.IO.File.WriteAllText(File, """{"Enabled":true,"DeviceType":"ds4"}""");
        Assert.Equal("dualsenseedge", AppSettings.Load(File).DeviceType);
    }
}
