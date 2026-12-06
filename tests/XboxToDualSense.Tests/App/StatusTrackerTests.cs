using XboxToDualSense.App;

namespace XboxToDualSense.Tests.App;

public class StatusTrackerTests
{
    static BridgeStatus Feed(params string[] lines)
    {
        var s = BridgeStatus.Off with { Enabled = true };
        foreach (var l in lines) s = StatusTracker.Apply(s, l);
        return s;
    }

    [Fact] public void Off_IsNotReady() => Assert.Equal(StatusLevel.Off, BridgeStatus.Off.Level);

    [Fact] public void Enabled_WithoutViiper_IsWaiting()
    {
        var s = Feed("VIIPER bağlantı hatası: reddedildi (VIIPER sunucusu çalışıyor mu?) 2 sn sonra yeniden denenecek.");
        Assert.Equal(StatusLevel.Waiting, s.Level);
        Assert.False(s.DeviceAttached);
        Assert.Contains("VIIPER", s.Summary);
    }

    [Fact] public void Attached_ButNoPad_IsWaitingForPad()
    {
        var s = Feed("VIIPER 0.9.0 bulundu.", "Sanal DualSense Edge takıldı (bus 1, cihaz 1). Şimdi PS Remote Play'i açabilirsin.");
        Assert.True(s.DeviceAttached);
        Assert.Equal(StatusLevel.Waiting, s.Level);
        Assert.Contains("Xbox kolu", s.Summary);
    }

    [Fact] public void Attached_AndPad_IsReady()
    {
        var s = Feed("VIIPER 0.9.0 bulundu.", "Sanal DualSense Edge takıldı (bus 1, cihaz 1).", "Xbox kolu bağlandı.");
        Assert.Equal(StatusLevel.Ready, s.Level);
    }

    [Fact] public void PadLost_GoesBackToWaiting()
    {
        var s = Feed("Sanal DualSense Edge takıldı (bus 1, cihaz 1).", "Xbox kolu bağlandı.",
                     "Xbox kolu bulunamadı ya da bağlantısı koptu; bekleniyor...");
        Assert.Equal(StatusLevel.Waiting, s.Level);
        Assert.False(s.PadConnected);
    }

    [Fact] public void ViiperLost_ClearsDeviceAndPad()
    {
        var s = Feed("Sanal DualSense Edge takıldı (bus 1, cihaz 1).", "Xbox kolu bağlandı.",
                     "VIIPER bağlantısı koptu; yeniden bağlanılıyor...");
        Assert.False(s.DeviceAttached);
        Assert.False(s.PadConnected);
        Assert.Equal(StatusLevel.Waiting, s.Level);
    }

    [Fact] public void UnknownLine_KeepsState()
    {
        var before = Feed("Sanal DualSense Edge takıldı (bus 1, cihaz 1).");
        Assert.Equal(before, StatusTracker.Apply(before, "Titreşim geri bildirimi: büyük=1, küçük=2"));
    }

    [Fact] public void LineWriter_RaisesOneEventPerLine()
    {
        var lines = new List<string>();
        using var w = new LineWriter();
        w.Line += lines.Add;
        w.WriteLine("bir");
        w.Write("iki ");
        w.WriteLine("parça");
        Assert.Equal(["bir", "iki parça"], lines);
    }
}
