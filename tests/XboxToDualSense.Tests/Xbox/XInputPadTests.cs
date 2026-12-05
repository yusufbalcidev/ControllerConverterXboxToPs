using XboxToDualSense.Tests.Fakes;
using XboxToDualSense.Xbox;

namespace XboxToDualSense.Tests.Xbox;

public class XInputPadTests
{
    long now;
    readonly FakeXInputApi api = new();
    XInputPad Pad() => new(api, () => now);

    [Fact]
    public void TryRead_PicksFirstConnectedSlot_ThenPollsOnlyIt()
    {
        api.Connected.Add(2); api.States[2] = new XboxPadState(XButtons.A, 0, 0, 0, 0, 0, 0);
        var pad = Pad();
        Assert.True(pad.TryRead(out var s));
        Assert.Equal(XButtons.A, s.Buttons);
        Assert.Equal(new uint[] { 0, 1, 2 }, api.GetCalls);
        api.GetCalls.Clear();
        pad.TryRead(out _);
        Assert.Equal(new uint[] { 2 }, api.GetCalls);
    }

    [Fact]
    public void TryRead_NothingConnected_RescansAtMostOncePerSecond()
    {
        var pad = Pad();
        Assert.False(pad.TryRead(out _)); Assert.Equal(new uint[] { 0, 1, 2, 3 }, api.GetCalls);
        api.GetCalls.Clear(); now = 999;
        Assert.False(pad.TryRead(out _)); Assert.Empty(api.GetCalls);
        now = 1000;
        Assert.False(pad.TryRead(out _)); Assert.Equal(new uint[] { 0, 1, 2, 3 }, api.GetCalls);
    }

    [Fact]
    public void TryRead_CurrentSlotDisconnects_ReturnsFalseAndWaitsForRescan()
    {
        api.Connected.Add(0); api.States[0] = default;
        var pad = Pad();
        Assert.True(pad.TryRead(out _));
        api.Connected.Clear(); now = 10;
        Assert.False(pad.TryRead(out _));
        api.GetCalls.Clear(); now = 500;
        Assert.False(pad.TryRead(out _)); Assert.Empty(api.GetCalls);
        now = 1010;
        pad.TryRead(out _); Assert.Equal(new uint[] { 0, 1, 2, 3 }, api.GetCalls);
    }

    [Fact]
    public void SetRumble_ScalesBy257OnCurrentSlot()
    {
        api.Connected.Add(1); api.States[1] = default;
        var pad = Pad(); pad.TryRead(out _);
        pad.SetRumble(large: 255, small: 1);
        Assert.Equal(new[] { (1u, (ushort)65535, (ushort)257) }, api.SetCalls);
    }

    [Fact]
    public void SetRumble_WithoutController_DoesNothing()
    {
        Pad().SetRumble(255, 255);
        Assert.Empty(api.SetCalls);
    }
}
