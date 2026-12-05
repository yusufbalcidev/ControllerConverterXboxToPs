using XboxToDualSense.Xbox;

namespace XboxToDualSense.App;

/// <summary>
/// <c>--selftest</c> için sahte Xbox kolu: ilk okumadan itibaren her <c>stepMs</c>'de bir
/// <see cref="Sequence"/>'teki sıradaki duruma geçer, sonra başa döner. Titreşim komutlarını konsola yazar.
/// </summary>
public sealed class ScriptedPad(Func<long> nowMs, TextWriter log, int stepMs = 500) : IXboxPad
{
    public static IReadOnlyList<XboxPadState> Sequence { get; } =
    [
        new(XButtons.A, 0, 0, 0, 0, 0, 0),
        new(XButtons.B, 0, 0, 0, 0, 0, 0),
        new(XButtons.X, 0, 0, 0, 0, 0, 0),
        new(XButtons.Y, 0, 0, 0, 0, 0, 0),
        new(XButtons.DPadRight, 0, 0, 0, 0, 0, 0),
        new(0, 0, 0, 32767, 0, 0, 0),                    // sol çubuk sağ
        new(0, 0, 0, 0, 32767, 0, 0),                    // sol çubuk yukarı
        new(0, 255, 0, 0, 0, 0, 0),                      // LT tam
        new(XButtons.Guide, 0, 0, 0, 0, 0, 0),
        new(XButtons.View | XButtons.Menu, 0, 0, 0, 0, 0, 0),   // Create
        default,
    ];

    private readonly Lock _lock = new();
    private long? _start;
    private (byte Large, byte Small) _lastRumble = (0, 0);   // başlangıçta motorlar durgun

    public bool TryRead(out XboxPadState state)
    {
        var now = nowMs();
        long start;
        lock (_lock) start = _start ??= now;
        var index = (int)(Math.Max(0, now - start) / stepMs % Sequence.Count);
        state = Sequence[index];
        return true;
    }

    public void SetRumble(byte large, byte small)
    {
        lock (_lock)
        {
            if (_lastRumble == (large, small)) return;
            _lastRumble = (large, small);
        }
        log.WriteLine($"Titreşim geri bildirimi: büyük={large}, küçük={small}");
    }
}
