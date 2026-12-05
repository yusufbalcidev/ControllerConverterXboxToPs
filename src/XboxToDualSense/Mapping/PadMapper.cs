using XboxToDualSense.DualSense;
using XboxToDualSense.Xbox;

namespace XboxToDualSense.Mapping;

/// <summary>Xbox kol durumunu DualSense giriş durumuna çevirir.</summary>
public sealed class PadMapper(int chordWindowMs = 50)
{
    public const byte TriggerDigitalThreshold = 30;

    private static readonly (ushort Xbox, uint Ds)[] ButtonMap =
    [
        (XButtons.A, DsButtons.Cross),
        (XButtons.B, DsButtons.Circle),
        (XButtons.X, DsButtons.Square),
        (XButtons.Y, DsButtons.Triangle),
        (XButtons.LB, DsButtons.L1),
        (XButtons.RB, DsButtons.R1),
        (XButtons.LeftThumb, DsButtons.L3),
        (XButtons.RightThumb, DsButtons.R3),
        (XButtons.Guide, DsButtons.PS),
    ];

    private readonly int _chordWindowMs = chordWindowMs;

    public static sbyte AxisX(short v) => (sbyte)(v >> 8);

    // Xbox'ta yukarı pozitif, DualSense'te yukarı negatif.
    public static sbyte AxisY(short v) => (sbyte)Math.Clamp(-(int)v >> 8, -128, 127);

    public DsInput Map(XboxPadState pad, long nowMs)
    {
        uint buttons = 0;
        foreach (var (x, d) in ButtonMap)
            if ((pad.Buttons & x) != 0)
                buttons |= d;

        if (pad.LeftTrigger >= TriggerDigitalThreshold) buttons |= DsButtons.L2;
        if (pad.RightTrigger >= TriggerDigitalThreshold) buttons |= DsButtons.R2;

        return new DsInput(
            AxisX(pad.LX), AxisY(pad.LY), AxisX(pad.RX), AxisY(pad.RY),
            buttons, (byte)(pad.Buttons & 0x000F), pad.LeftTrigger, pad.RightTrigger);
    }

    public void Reset()
    {
    }
}
