using Microsoft.Win32;
using XboxToDualSense.App;

namespace XboxToDualSense.Tests.App;

public sealed class AutostartTests : IDisposable
{
    readonly string keyPath = @"Software\XboxToDualSenseTest\" + Guid.NewGuid().ToString("N");
    Autostart Sut => new(keyPath, "XboxToDualSense", @"C:\Uygulama Klasörü\XboxToDualSense.exe");

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(@"Software\XboxToDualSenseTest", throwOnMissingSubKey: false);

    [Fact] public void Default_IsDisabled() => Assert.False(Sut.IsEnabled);

    [Fact] public void Enable_WritesQuotedPath()
    {
        Sut.IsEnabled = true;
        Assert.True(Sut.IsEnabled);
        using var key = Registry.CurrentUser.OpenSubKey(keyPath);
        Assert.Equal("\"C:\\Uygulama Klasörü\\XboxToDualSense.exe\"", key!.GetValue("XboxToDualSense"));
    }

    [Fact] public void Disable_RemovesValue()
    {
        Sut.IsEnabled = true;
        Sut.IsEnabled = false;
        Assert.False(Sut.IsEnabled);
        Sut.IsEnabled = false;   // ikinci kez kapatmak hata vermez
    }

    [Fact] public void OtherExePath_IsNotEnabled()
    {
        Sut.IsEnabled = true;
        Assert.False(new Autostart(keyPath, "XboxToDualSense", @"D:\baska\XboxToDualSense.exe").IsEnabled);
    }
}
