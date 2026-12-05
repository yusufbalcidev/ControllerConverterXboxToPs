using XboxToDualSense.Bridge;
using XboxToDualSense.DualSense;
using XboxToDualSense.Mapping;
using XboxToDualSense.Tests.Fakes;
using XboxToDualSense.Xbox;

namespace XboxToDualSense.Tests.Bridge;

public class BridgeLoopTests
{
    readonly FakePad pad = new();
    readonly FakeSink sink = new();
    readonly StringWriter log = new();
    BridgeLoop Loop() => new(pad, new PadMapper(), sink, () => 0, log);

    [Fact]
    public void FirstTick_SendsNeutralEvenWithoutController()
    {
        Loop().Tick();
        Assert.Equal(new[] { DsInput.Neutral }, sink.Sent);
        Assert.Contains("bekleniyor", log.ToString());
    }

    [Fact]
    public void UnchangedState_IsSentOnce()
    {
        pad.State = new XboxPadState(XButtons.A, 0, 0, 0, 0, 0, 0);
        var l = Loop(); l.Tick(); l.Tick();
        Assert.Single(sink.Sent);
        Assert.Contains("Xbox kolu bağlandı.", log.ToString());
    }

    [Fact]
    public void ChangedState_IsSentAgain()
    {
        pad.State = new XboxPadState(XButtons.A, 0, 0, 0, 0, 0, 0);
        var l = Loop(); l.Tick();
        pad.State = new XboxPadState(XButtons.B, 0, 0, 0, 0, 0, 0); l.Tick();
        Assert.Equal(DsButtons.Circle, sink.Sent[1].Buttons);
    }

    [Fact]
    public void Tick_WhenPadDisconnects_SendsNeutralOnce()
    {
        pad.State = new XboxPadState(XButtons.A, 255, 0, 0, 0, 0, 0);
        var l = Loop(); l.Tick();
        pad.State = null; l.Tick(); l.Tick();
        Assert.Equal(2, sink.Sent.Count);
        Assert.Equal(DsInput.Neutral, sink.Sent[1]);
        Assert.Contains("koptu", log.ToString());
    }

    [Fact]
    public void OnFeedback_ForwardsLargeAndSmallRumble()
    {
        Loop().OnFeedback(new DsFeedback(RumbleSmall: 100, RumbleLarge: 200, 0, 0, 0, 0));
        Assert.Equal(new[] { ((byte)200, (byte)100) }, pad.Rumble);
    }
}
