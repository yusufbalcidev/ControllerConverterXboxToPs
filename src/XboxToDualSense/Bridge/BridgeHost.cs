using System.Net.Sockets;
using XboxToDualSense.Mapping;
using XboxToDualSense.Viiper;
using XboxToDualSense.Xbox;

namespace XboxToDualSense.Bridge;

/// <summary>Bağlan → köprüyü çalıştır → koparsa yeniden bağlan döngüsü.</summary>
public sealed class BridgeHost(IDeviceConnector connector, IXboxPad pad, PadMapper mapper, string deviceType,
                               Func<long> nowMs, TextWriter log, int pollIntervalMs = 4, int retryDelayMs = 2000)
{
    /// <summary>İptal edilince istisnasız tamamlanır.</summary>
    public async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            IDeviceSession? session = null;
            BridgeLoop? loop = null;
            try
            {
                session = await connector.ConnectAsync(deviceType, ct);
                mapper.Reset();
                loop = new BridgeLoop(pad, mapper, session, nowMs, log);
                session.Feedback += loop.OnFeedback;

                var s = session;
                var l = loop;
                await Task.Run(() =>
                {
                    while (!ct.IsCancellationRequested && !s.Completion.IsCompleted)
                    {
                        l.Tick();
                        Thread.Sleep(pollIntervalMs);
                    }
                }, CancellationToken.None);

                if (!ct.IsCancellationRequested)
                    log.WriteLine("VIIPER bağlantısı koptu; yeniden bağlanılıyor...");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Kapanıyoruz.
            }
            catch (Exception ex)
            {
                log.WriteLine($"VIIPER bağlantı hatası: {ex.Message}{Hint(ex)} {retryDelayMs / 1000} sn sonra yeniden denenecek.");
            }
            finally
            {
                if (session is not null)
                {
                    if (loop is not null) session.Feedback -= loop.OnFeedback;
                    try { await session.DisposeAsync(); } catch { /* kapanışta önemsiz */ }
                }
                pad.SetRumble(0, 0);
            }

            if (ct.IsCancellationRequested) break;
            try { await Task.Delay(retryDelayMs, ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    private static string Hint(Exception ex) => ex switch
    {
        SocketException => " (VIIPER sunucusu çalışıyor mu?)",
        ViiperException { Status: 409 } => " (usbip-win2 kurulu mu? Kurulumdan sonra bilgisayarı yeniden başlattın mı?)",
        _ => "",
    };
}
