using System.Runtime.InteropServices;
using System.Text;
using XboxToDualSense.App;
using XboxToDualSense.Bridge;
using XboxToDualSense.Mapping;
using XboxToDualSense.Viiper;
using XboxToDualSense.Xbox;

Console.OutputEncoding = Encoding.UTF8;

CliOptions options;
try
{
    options = CliOptions.Parse(args);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine(ex.Message);
    Console.Error.WriteLine(CliOptions.Usage);
    return 2;
}

using var instance = SingleInstance.TryAcquire("XboxToDualSense");
if (instance is null)
{
    Console.WriteLine("Program zaten çalışıyor.");
    return 1;
}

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
