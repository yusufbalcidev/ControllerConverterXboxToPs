namespace XboxToDualSense.Xbox;

/// <summary>XInput tuş bitleri (XInputGetStateEx ile Guide dahil).</summary>
public static class XButtons
{
    public const ushort DPadUp = 0x0001, DPadDown = 0x0002, DPadLeft = 0x0004, DPadRight = 0x0008,
        Menu = 0x0010, View = 0x0020, LeftThumb = 0x0040, RightThumb = 0x0080,
        LB = 0x0100, RB = 0x0200, Guide = 0x0400, A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000;
}

/// <summary>Bir Xbox kolunun anlık durumu.</summary>
public readonly record struct XboxPadState(ushort Buttons, byte LeftTrigger, byte RightTrigger, short LX, short LY, short RX, short RY);
