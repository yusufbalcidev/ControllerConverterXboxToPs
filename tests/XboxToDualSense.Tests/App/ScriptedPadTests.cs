using XboxToDualSense.App;
using XboxToDualSense.Xbox;

namespace XboxToDualSense.Tests.App;

public class ScriptedPadTests
{
    long now;
    readonly StringWriter log = new();
    ScriptedPad Pad() => new(() => now, log, stepMs: 500);

    XboxPadState ReadAt(ScriptedPad pad, long t)
    {
        now = t;
        Assert.True(pad.TryRead(out var s));
        return s;
    }

    [Fact]
    public void Sequence_StepsEvery500ms_InDocumentedOrder()
    {
        var pad = Pad();
        Assert.Equal(XButtons.A, ReadAt(pad, 0).Buttons);
        Assert.Equal(XButtons.A, ReadAt(pad, 499).Buttons);
        Assert.Equal(XButtons.B, ReadAt(pad, 500).Buttons);
        Assert.Equal(XButtons.X, ReadAt(pad, 1000).Buttons);
        Assert.Equal(XButtons.Y, ReadAt(pad, 1500).Buttons);
        Assert.Equal(XButtons.DPadRight, ReadAt(pad, 2000).Buttons);
        Assert.Equal(new XboxPadState(0, 0, 0, 32767, 0, 0, 0), ReadAt(pad, 2500));
        Assert.Equal(new XboxPadState(0, 0, 0, 0, 32767, 0, 0), ReadAt(pad, 3000));
        Assert.Equal(new XboxPadState(0, 255, 0, 0, 0, 0, 0), ReadAt(pad, 3500));
        Assert.Equal(XButtons.Guide, ReadAt(pad, 4000).Buttons);
        Assert.Equal(XButtons.View | XButtons.Menu, ReadAt(pad, 4500).Buttons);
        Assert.Equal(default, ReadAt(pad, 5000));
    }

    [Fact]
    public void Sequence_WrapsAround()
    {
        var pad = Pad();
        Assert.Equal(11, ScriptedPad.Sequence.Count);
        Assert.Equal(XButtons.A, ReadAt(pad, 5500).Buttons);
        Assert.Equal(XButtons.B, ReadAt(pad, 6000).Buttons);
    }

    [Fact]
    public void Sequence_StartsFromFirstRead()
    {
        now = 12345;
        var pad = Pad();
        Assert.Equal(XButtons.A, ReadAt(pad, 12345).Buttons);
        Assert.Equal(XButtons.B, ReadAt(pad, 12845).Buttons);
    }

    [Fact]
    public void SetRumble_InitialZero_IsNotLogged()
    {
        Pad().SetRumble(0, 0);
        Assert.Equal("", log.ToString());
    }

    [Fact]
    public void SetRumble_LogsWhenValueChanges()
    {
        var pad = Pad();
        pad.SetRumble(128, 64);
        pad.SetRumble(128, 64);
        pad.SetRumble(0, 0);
        var lines = log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(new[] { "Titreşim geri bildirimi: büyük=128, küçük=64", "Titreşim geri bildirimi: büyük=0, küçük=0" }, lines);
    }
}
