using XboxToDualSense.DualSense;

namespace XboxToDualSense.Tests.DualSense;

public class DsWireTests
{
    [Fact]
    public void ToWire_Neutral_IsZerosWithRestingAccel()
    {
        var b = DsInput.Neutral.ToWire();
        Assert.Equal(33, b.Length);
        Assert.All(b[..31], x => Assert.Equal((byte)0, x));
        Assert.Equal(new byte[] { 0x00, 0xE0 }, b[31..33]);          // AccelZ = -8192, little-endian
    }

    [Fact]
    public void ToWire_PlacesFieldsAtViiper090Offsets()
    {
        var b = new DsInput(-128, 127, 1, -1, DsButtons.Cross | DsButtons.PS, 0x09, 200, 30).ToWire();
        Assert.Equal(new byte[] { 0x80, 0x7F, 0x01, 0xFF }, b[0..4]);  // çubuklar
        Assert.Equal(new byte[] { 0x20, 0x00, 0x01, 0x00 }, b[4..8]);  // tuşlar, uint32 LE
        Assert.Equal(new byte[] { 0x09, 200, 30 }, b[8..11]);          // DPad, L2, R2
        Assert.All(b[11..31], x => Assert.Equal((byte)0, x));          // dokunmatik pasif, gyro 0, ivme X/Y 0
        Assert.Equal(new byte[] { 0x00, 0xE0 }, b[31..33]);
    }

    [Fact]
    public void FromWire_ReadsSixBytesInOrder()
        => Assert.Equal(new DsFeedback(10, 20, 30, 40, 50, 60), DsFeedback.FromWire(new byte[] { 10, 20, 30, 40, 50, 60 }));

    [Fact]
    public void FromWire_ShortData_Throws()
        => Assert.Throws<ArgumentException>(() => DsFeedback.FromWire(new byte[5]));
}
