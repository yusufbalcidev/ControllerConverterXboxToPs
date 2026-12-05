using System.Diagnostics;

namespace XboxToDualSense.Tests.Fakes;

public static class TestUtil
{
    /// <summary>10 ms aralıkla koşulu yoklar; süre dolarsa testi düşürür.</summary>
    public static async Task WaitUntil(Func<bool> cond, int timeoutMs = 2000)
    {
        var sw = Stopwatch.StartNew();
        while (!cond())
        {
            if (sw.ElapsedMilliseconds > timeoutMs)
                Assert.Fail($"Koşul {timeoutMs} ms içinde sağlanmadı.");
            await Task.Delay(10);
        }
    }
}
