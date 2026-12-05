using System.Runtime.InteropServices;

namespace XboxToDualSense.App;

/// <summary>4 ms'lik yoklama aralığının tutması için Windows zamanlayıcısını 1 ms'ye ayarlar.</summary>
public static class TimerResolution
{
    [DllImport("winmm.dll")]
    private static extern uint timeBeginPeriod(uint uPeriod);

    [DllImport("winmm.dll")]
    private static extern uint timeEndPeriod(uint uPeriod);

    public static void Begin1Ms() => timeBeginPeriod(1);

    public static void End1Ms() => timeEndPeriod(1);
}
