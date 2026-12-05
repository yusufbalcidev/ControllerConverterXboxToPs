using XboxToDualSense.Bridge;
using XboxToDualSense.DualSense;

namespace XboxToDualSense.Tests.Fakes;

public sealed class FakeSink : IDsSink
{
    public List<DsInput> Sent { get; } = [];

    public void Send(DsInput input) => Sent.Add(input);
}
