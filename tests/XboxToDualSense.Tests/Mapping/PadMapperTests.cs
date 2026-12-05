using XboxToDualSense.DualSense;
using XboxToDualSense.Mapping;
using XboxToDualSense.Xbox;

namespace XboxToDualSense.Tests.Mapping;

public class PadMapperTests
{
    static DsInput Map(XboxPadState s) => new PadMapper().Map(s, 0);
    static XboxPadState Buttons(int b) => new((ushort)b, 0, 0, 0, 0, 0, 0);

    [Theory]
    [InlineData(XButtons.A, DsButtons.Cross)]
    [InlineData(XButtons.B, DsButtons.Circle)]
    [InlineData(XButtons.X, DsButtons.Square)]
    [InlineData(XButtons.Y, DsButtons.Triangle)]
    [InlineData(XButtons.LB, DsButtons.L1)]
    [InlineData(XButtons.RB, DsButtons.R1)]
    [InlineData(XButtons.LeftThumb, DsButtons.L3)]
    [InlineData(XButtons.RightThumb, DsButtons.R3)]
    [InlineData(XButtons.Guide, DsButtons.PS)]
    public void Map_Button(ushort xbox, uint ds) => Assert.Equal(ds, Map(Buttons(xbox)).Buttons);

    [Fact]
    public void Map_DPadDiagonal_PassesThroughWithoutButtonBits()
    {
        var r = Map(Buttons(XButtons.DPadUp | XButtons.DPadRight));
        Assert.Equal((byte)0x09, r.DPad);
        Assert.Equal(0u, r.Buttons);
    }

    [Fact]
    public void Map_Triggers_AreAnalogWithDigitalBitFrom30()
    {
        var below = Map(new XboxPadState(0, 29, 0, 0, 0, 0, 0));
        Assert.Equal((byte)29, below.L2);
        Assert.Equal(0u, below.Buttons);
        var at = Map(new XboxPadState(0, 30, 255, 0, 0, 0, 0));
        Assert.Equal(DsButtons.L2 | DsButtons.R2, at.Buttons);
        Assert.Equal((byte)255, at.R2);
    }

    [Fact]
    public void Map_Sticks_UseAxisHelpers()
        => Assert.Equal(new DsInput(127, -128, -128, 127, 0, 0, 0, 0),
                        Map(new XboxPadState(0, 0, 0, 32767, 32767, -32768, -32768)));

    [Theory]
    [InlineData(0, 0)] [InlineData(32767, 127)] [InlineData(-32768, -128)] [InlineData(16384, 64)]
    public void AxisX_ScalesAndKeepsCenter(int v, int expected) => Assert.Equal((sbyte)expected, PadMapper.AxisX((short)v));

    [Theory]
    [InlineData(0, 0)] [InlineData(32767, -128)] [InlineData(-32768, 127)] [InlineData(16384, -64)]
    public void AxisY_InvertsAndClamps(int v, int expected) => Assert.Equal((sbyte)expected, PadMapper.AxisY((short)v));
}
