namespace XboxToDualSense.Xbox;

/// <summary>
/// İlk bağlı XInput yuvasını bulur ve yalnızca onu okur. Kol yokken en fazla
/// <see cref="RescanIntervalMs"/>'de bir yeniden tarar.
/// </summary>
public sealed class XInputPad(IXInputApi api, Func<long> nowMs) : IXboxPad
{
    public const int RescanIntervalMs = 1000;
    private const uint SlotCount = 4;

    private readonly Lock _lock = new();
    private uint? _slot;
    private long _lastScan;
    private bool _scanned;

    public bool TryRead(out XboxPadState state)
    {
        lock (_lock)
        {
            if (_slot is uint current)
            {
                if (api.GetStateEx(current, out state) == 0)
                    return true;
                _slot = null;
                _lastScan = nowMs();
                _scanned = true;
                state = default;
                return false;
            }

            var now = nowMs();
            if (_scanned && now - _lastScan < RescanIntervalMs)
            {
                state = default;
                return false;
            }

            _scanned = true;
            _lastScan = now;
            for (uint slot = 0; slot < SlotCount; slot++)
            {
                if (api.GetStateEx(slot, out state) == 0)
                {
                    _slot = slot;
                    return true;
                }
            }
            state = default;
            return false;
        }
    }

    public void SetRumble(byte large, byte small)
    {
        lock (_lock)
        {
            if (_slot is uint current)
                api.SetState(current, (ushort)(large * 257), (ushort)(small * 257));
        }
    }
}
