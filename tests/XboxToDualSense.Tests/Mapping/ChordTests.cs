using XboxToDualSense.DualSense;
using XboxToDualSense.Mapping;
using XboxToDualSense.Xbox;

namespace XboxToDualSense.Tests.Mapping;

public class ChordTests
{
    const int V = XButtons.View, M = XButtons.Menu;
    const uint Mask = DsButtons.Touchpad | DsButtons.Options | DsButtons.Create;
    static XboxPadState P(int b) => new((ushort)b, 0, 0, 0, 0, 0, 0);
    static uint S(PadMapper m, int b, long t) => m.Map(P(b), t).Buttons & Mask;

    [Fact]
    public void ViewHeld_EmitsTouchpadAfterWindow()
    {
        var m = new PadMapper(50);
        Assert.Equal(0u, S(m, V, 0));
        Assert.Equal(0u, S(m, V, 40));
        Assert.Equal(DsButtons.Touchpad, S(m, V, 50));
        Assert.Equal(DsButtons.Touchpad, S(m, V, 100));
        Assert.Equal(0u, S(m, 0, 120));
    }

    [Fact]
    public void MenuHeld_EmitsOptionsAfterWindow()
    {
        var m = new PadMapper(50);
        Assert.Equal(0u, S(m, M, 0));
        Assert.Equal(DsButtons.Options, S(m, M, 50));
    }

    [Fact]
    public void ViewThenMenuInsideWindow_EmitsOnlyCreate()
    {
        var m = new PadMapper(50);
        Assert.Equal(0u, S(m, V, 0));
        Assert.Equal(DsButtons.Create, S(m, V | M, 20));
        Assert.Equal(DsButtons.Create, S(m, V | M, 80));
        Assert.Equal(DsButtons.Create, S(m, M, 90));
        Assert.Equal(0u, S(m, 0, 100));
    }

    [Fact]
    public void BothSameTick_EmitsCreateImmediately() => Assert.Equal(DsButtons.Create, S(new PadMapper(50), V | M, 0));

    [Fact]
    public void QuickTap_IsDeliveredAsPulseOfWindowLength()
    {
        var m = new PadMapper(50);
        S(m, V, 0);
        Assert.Equal(DsButtons.Touchpad, S(m, 0, 20));
        Assert.Equal(DsButtons.Touchpad, S(m, 0, 69));
        Assert.Equal(0u, S(m, 0, 70));
    }

    [Fact]
    public void SingleView_IgnoresLateMenu()
    {
        var m = new PadMapper(50);
        S(m, V, 0);
        S(m, V, 50);
        Assert.Equal(DsButtons.Touchpad, S(m, V | M, 60));
    }

    [Fact]
    public void Reset_ClearsPending()
    {
        var m = new PadMapper(50);
        S(m, V, 0);
        m.Reset();
        Assert.Equal(0u, S(m, 0, 10));
    }

    [Fact]
    public void OtherButtons_AreNotDelayed() => Assert.Equal(DsButtons.Cross, new PadMapper(50).Map(P(V | XButtons.A), 0).Buttons);
}
