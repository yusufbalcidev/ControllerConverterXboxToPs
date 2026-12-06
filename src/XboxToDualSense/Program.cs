using System.Runtime.InteropServices;
using System.Text;
using XboxToDualSense.App;
using XboxToDualSense.Bridge;
using XboxToDualSense.Mapping;
using XboxToDualSense.Tray;
using XboxToDualSense.Viiper;
using XboxToDualSense.Xbox;

namespace XboxToDualSense;

internal static class Program
{
    private const string AppTitle = "Xbox → PS Kolu";

    [STAThread]
    private static int Main(string[] args)
    {
        var wantsConsole = args.Contains("--console") || args.Contains("--selftest");
        if (wantsConsole) AttachToConsole();

        CliOptions options;
        try
        {
            options = CliOptions.Parse(args);
        }
        catch (ArgumentException ex)
        {
            if (wantsConsole)
            {
                Console.Error.WriteLine(ex.Message);
                Console.Error.WriteLine(CliOptions.Usage);
            }
            else
            {
                MessageBox.Show($"{ex.Message}\n\n{CliOptions.Usage}", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return 2;
        }

        using var instance = SingleInstance.TryAcquire("XboxToDualSense");
        if (instance is null)
        {
            if (wantsConsole) Console.WriteLine("Program zaten çalışıyor.");
            else MessageBox.Show("Program zaten çalışıyor. Simgesi saatin yanında (gizli simgeler okunda olabilir).",
                                 AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 1;
        }

        if (wantsConsole) return RunConsoleAsync(options).GetAwaiter().GetResult();

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show($"Beklenmeyen hata: {e.Exception.Message}", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        using var app = new TrayApp(options.Host, options.Port);
        Application.Run(app);
        return 0;
    }

    private static async Task<int> RunConsoleAsync(CliOptions options)
    {
        Console.WriteLine($"XboxToDualSense — Xbox kolunu PS Remote Play'e {DeviceTypes.DisplayName(options.DeviceType)} olarak gösterir. Çıkmak için Ctrl+C.");

        TimerResolution.Begin1Ms();
        using var cts = new CancellationTokenSource();

        IXboxPad pad;
        if (options.SelfTest)
        {
            Console.WriteLine("Kendi kendine test modu: Xbox kolu yerine her 500 ms'de bir sıradaki tuş gönderiliyor (A, B, X, Y, D-pad sağ, sol çubuk sağ/yukarı, LT, Xbox, View+Menu).");
            pad = new ScriptedPad(() => Environment.TickCount64, Console.Out);
        }
        else
        {
            pad = new XInputPad(new XInputNativeApi(), () => Environment.TickCount64);
        }
        var connector = new ViiperConnector(new ViiperClient(options.Host, options.Port), Console.Out);
        var host = new BridgeHost(connector, pad, new PadMapper(), options.DeviceType, () => Environment.TickCount64, Console.Out);
        var run = host.RunAsync(cts.Token);

        void OnSignal(PosixSignalContext ctx)
        {
            ctx.Cancel = true;
            try { cts.Cancel(); } catch (ObjectDisposedException) { }
            try { run.Wait(TimeSpan.FromSeconds(2)); } catch { /* kapanışta önemsiz */ }
        }

        using var sigInt = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnSignal);
        using var sigTerm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnSignal);
        using var sigHup = PosixSignalRegistration.Create(PosixSignal.SIGHUP, OnSignal);   // pencere kapatma

        await run;
        TimerResolution.End1Ms();
        Console.WriteLine("Çıkılıyor.");
        return 0;
    }

    /// <summary>Pencereli (WinExe) program konsoldan çalıştırılınca çıktıyı o konsola yazar; yoksa yeni konsol açar.</summary>
    private static void AttachToConsole()
    {
        if (!AttachConsole(AttachParentProcess)) AllocConsole();
        Console.OutputEncoding = Encoding.UTF8;
    }

    private const int AttachParentProcess = -1;

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int processId);

    [DllImport("kernel32.dll")]
    private static extern bool AllocConsole();
}
