namespace XboxToDualSense.DualSense;

/// <summary>VIIPER 0.9.0 DualSense giriş paketindeki tuş bitleri.</summary>
/// <remarks>D-pad ayrı bir baytta taşınır: Up 0x01, Down 0x02, Left 0x04, Right 0x08 (XInput'un alt 4 biti ile aynı).</remarks>
public static class DsButtons
{
    public const uint Square = 0x10, Cross = 0x20, Circle = 0x40, Triangle = 0x80,
        L1 = 0x100, R1 = 0x200, L2 = 0x400, R2 = 0x800, Create = 0x1000, Options = 0x2000,
        L3 = 0x4000, R3 = 0x8000, PS = 0x10000, Touchpad = 0x20000;
}
