namespace XboxToDualSense.DualSense;

/// <summary>VIIPER 0.9.0'dan gelen 6 baytlık geri bildirim (titreşim ve LED'ler).</summary>
public readonly record struct DsFeedback(byte RumbleSmall, byte RumbleLarge, byte LedRed, byte LedGreen, byte LedBlue, byte PlayerLeds)
{
    public const int WireSize = 6;

    public static DsFeedback FromWire(ReadOnlySpan<byte> data)
    {
        if (data.Length < WireSize)
            throw new ArgumentException($"Geri bildirim en az {WireSize} bayt olmalı; {data.Length} bayt geldi.", nameof(data));
        return new DsFeedback(data[0], data[1], data[2], data[3], data[4], data[5]);
    }
}
