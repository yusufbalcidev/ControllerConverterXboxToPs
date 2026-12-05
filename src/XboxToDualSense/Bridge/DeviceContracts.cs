using XboxToDualSense.DualSense;

namespace XboxToDualSense.Bridge;

/// <summary>DualSense giriş durumlarının gönderildiği hedef.</summary>
public interface IDsSink
{
    void Send(DsInput input);
}

/// <summary>Takılı bir sanal kolla açık oturum.</summary>
public interface IDeviceSession : IDsSink, IAsyncDisposable
{
    event Action<DsFeedback>? Feedback;

    /// <summary>Sunucu akışı kapatınca tamamlanır; G/Ç hatasında hatalı tamamlanır.</summary>
    Task Completion { get; }
}

/// <summary>Sanal kolu takıp oturum açar.</summary>
public interface IDeviceConnector
{
    Task<IDeviceSession> ConnectAsync(string deviceType, CancellationToken ct);
}
