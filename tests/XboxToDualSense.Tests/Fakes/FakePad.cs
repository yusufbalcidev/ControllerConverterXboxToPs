using XboxToDualSense.Xbox;

namespace XboxToDualSense.Tests.Fakes;

public sealed class FakePad : IXboxPad
{
    private readonly List<(byte large, byte small)> _rumble = [];

    /// <summary>null = bağlı değil.</summary>
    private volatile StateBox? Box;

    public XboxPadState? State
    {
        get => Box?.Value;
        set => Box = value is { } v ? new StateBox(v) : null;
    }

    public List<(byte large, byte small)> Rumble
    {
        get { lock (_rumble) return [.. _rumble]; }
    }

    public bool TryRead(out XboxPadState state)
    {
        var box = Box;
        state = box?.Value ?? default;
        return box is not null;
    }

    public void SetRumble(byte large, byte small)
    {
        lock (_rumble) _rumble.Add((large, small));
    }

    private sealed record StateBox(XboxPadState Value);
}
