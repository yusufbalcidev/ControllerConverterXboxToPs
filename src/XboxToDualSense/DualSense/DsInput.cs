using System.Buffers.Binary;

namespace XboxToDualSense.DualSense;

/// <summary>VIIPER 0.9.0'a gönderilen 33 baytlık DualSense giriş durumu.</summary>
public readonly record struct DsInput(sbyte LX, sbyte LY, sbyte RX, sbyte RY, uint Buttons, byte DPad, byte L2, byte R2)
{
    public const int WireSize = 33;
    public const short RestingAccelZ = -8192;

    public static DsInput Neutral => default;

    public byte[] ToWire()
    {
        var b = new byte[WireSize];
        b[0] = (byte)LX;
        b[1] = (byte)LY;
        b[2] = (byte)RX;
        b[3] = (byte)RY;
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(4), Buttons);
        b[8] = DPad;
        b[9] = L2;
        b[10] = R2;
        // 11..30: dokunmatik (pasif), gyro ve ivme X/Y sıfır kalır.
        BinaryPrimitives.WriteInt16LittleEndian(b.AsSpan(31), RestingAccelZ);
        return b;
    }
}
