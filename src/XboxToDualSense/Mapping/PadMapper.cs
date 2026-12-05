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

    private enum ChordState { Idle, Pending, Single, Chord, Pulse }

    private readonly int _chordWindowMs = chordWindowMs;
    private ChordState _state = ChordState.Idle;
    private ushort _pending;   // Pending/Single/Pulse durumundaki tek tuş (View ya da Menu)
    private long _t0;          // Pending başlangıcı
    private long _until;       // Pulse bitişi

    public static sbyte AxisX(short v) => (sbyte)(v >> 8);

    // Xbox'ta yukarı pozitif, DualSense'te yukarı negatif.
    public static sbyte AxisY(short v) => (sbyte)Math.Clamp(-(int)v >> 8, -128, 127);

    public DsInput Map(XboxPadState pad, long nowMs)
    {
        uint buttons = 0;
        foreach (var (x, d) in ButtonMap)
            if ((pad.Buttons & x) != 0)
                buttons |= d;

        buttons |= MapViewMenu(pad.Buttons, nowMs);

        if (pad.LeftTrigger >= TriggerDigitalThreshold) buttons |= DsButtons.L2;
        if (pad.RightTrigger >= TriggerDigitalThreshold) buttons |= DsButtons.R2;

        return new DsInput(
            AxisX(pad.LX), AxisY(pad.LY), AxisX(pad.RX), AxisY(pad.RY),
            buttons, (byte)(pad.Buttons & 0x000F), pad.LeftTrigger, pad.RightTrigger);
    }

    public void Reset() => _state = ChordState.Idle;

    private static uint SingleOutput(ushort b) => b == XButtons.View ? DsButtons.Touchpad : DsButtons.Options;

    /// <summary>
    /// View → Touchpad, Menu → Options, ikisi birlikte → Create. Tek başına basılan tuş en fazla
    /// <c>chordWindowMs</c> bekletilir; bu sürede bırakılırsa aynı uzunlukta bir basış olarak iletilir.
    /// </summary>
    private uint MapViewMenu(ushort raw, long t)
    {
        bool v = (raw & XButtons.View) != 0, m = (raw & XButtons.Menu) != 0;
        switch (_state)
        {
            case ChordState.Idle:
                if (v && m) { _state = ChordState.Chord; return DsButtons.Create; }
                if (v || m)
                {
                    _state = ChordState.Pending;
                    _pending = v ? XButtons.View : XButtons.Menu;
                    _t0 = t;
                }
                return 0;

            case ChordState.Pending:
                if (v && m) { _state = ChordState.Chord; return DsButtons.Create; }
                if ((raw & _pending) != 0)
                {
                    if (t - _t0 < _chordWindowMs) return 0;
                    _state = ChordState.Single;
                    return SingleOutput(_pending);
                }
                _state = ChordState.Pulse;
                _until = t + _chordWindowMs;
                return SingleOutput(_pending);

            case ChordState.Single:
                if ((raw & _pending) != 0) return SingleOutput(_pending);
                _state = ChordState.Idle;
                return 0;

            case ChordState.Chord:
                if (v || m) return DsButtons.Create;
                _state = ChordState.Idle;
                return 0;

            case ChordState.Pulse:
                if (t < _until) return SingleOutput(_pending);
                _state = ChordState.Idle;
                return 0;

            default:
                return 0;
        }
    }
}
