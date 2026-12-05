using XboxToDualSense.DualSense;
using XboxToDualSense.Mapping;
using XboxToDualSense.Xbox;

namespace XboxToDualSense.Bridge;

/// <summary>Tek tick: Xbox kolunu oku → DualSense'e eşle → değiştiyse gönder.</summary>
public sealed class BridgeLoop(IXboxPad pad, PadMapper mapper, IDsSink sink, Func<long> nowMs, TextWriter log)
{
    private DsInput? _last;
    private bool? _connected;

    public void Tick()
    {
        DsInput input;
        bool connected = pad.TryRead(out var state);
        if (connected)
        {
            input = mapper.Map(state, nowMs());
        }
        else
        {
            input = DsInput.Neutral;
            mapper.Reset();
        }

        if (_connected != connected)
        {
            _connected = connected;
            log.WriteLine(connected
                ? "Xbox kolu bağlandı."
                : "Xbox kolu bulunamadı ya da bağlantısı koptu; bekleniyor...");
        }

        if (_last != input)
        {
            sink.Send(input);
            _last = input;
        }
    }

    public void OnFeedback(DsFeedback fb) => pad.SetRumble(fb.RumbleLarge, fb.RumbleSmall);
}
