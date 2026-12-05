using XboxToDualSense.Bridge;
using XboxToDualSense.DualSense;

namespace XboxToDualSense.Tests.Fakes;

public sealed class FakeSession : IDeviceSession
{
    private readonly List<DsInput> _sent = [];
    private volatile bool _disposed;

    public List<DsInput> Sent
    {
        get { lock (_sent) return [.. _sent]; }
    }

    public TaskCompletionSource Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task Completion => Done.Task;
    public bool Disposed => _disposed;
    public Exception? ThrowOnSend { get; init; }

    public event Action<DsFeedback>? Feedback;

    public void Send(DsInput input)
    {
        if (ThrowOnSend is not null) throw ThrowOnSend;
        lock (_sent) _sent.Add(input);
    }

    public void Raise(DsFeedback f) => Feedback?.Invoke(f);

    public ValueTask DisposeAsync()
    {
        _disposed = true;
        return ValueTask.CompletedTask;
    }
}
