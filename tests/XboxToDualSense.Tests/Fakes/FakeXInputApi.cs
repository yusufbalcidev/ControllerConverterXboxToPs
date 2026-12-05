using XboxToDualSense.Xbox;

namespace XboxToDualSense.Tests.Fakes;

public sealed class FakeXInputApi : IXInputApi
{
    public HashSet<uint> Connected { get; } = [];
    public Dictionary<uint, XboxPadState> States { get; } = [];
    public List<uint> GetCalls { get; } = [];
    public List<(uint slot, ushort left, ushort right)> SetCalls { get; } = [];

    public uint GetStateEx(uint slot, out XboxPadState state)
    {
        GetCalls.Add(slot);
        if (Connected.Contains(slot))
        {
            state = States.GetValueOrDefault(slot);
            return 0;
        }
        state = default;
        return 1167;
    }

    public void SetState(uint slot, ushort leftMotor, ushort rightMotor) => SetCalls.Add((slot, leftMotor, rightMotor));
}
