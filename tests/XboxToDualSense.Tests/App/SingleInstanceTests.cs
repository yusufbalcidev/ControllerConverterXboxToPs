using XboxToDualSense.App;

namespace XboxToDualSense.Tests.App;

public class SingleInstanceTests
{
    [Fact]
    public void TryAcquire_SecondTime_ReturnsNull()
    {
        var name = "XboxToDualSense-test-" + Guid.NewGuid();
        var first = SingleInstance.TryAcquire(name);
        Assert.NotNull(first);
        Assert.Null(SingleInstance.TryAcquire(name));
        first!.Dispose();
        using var third = SingleInstance.TryAcquire(name);
        Assert.NotNull(third);
    }
}
