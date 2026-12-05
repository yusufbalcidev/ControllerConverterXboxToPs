namespace XboxToDualSense.Xbox;

/// <summary>Bir Xbox kolu soyutlaması.</summary>
public interface IXboxPad
{
    /// <summary>false: bağlı Xbox kolu yok.</summary>
    bool TryRead(out XboxPadState state);

    /// <summary>Kol yoksa hiçbir şey yapmaz.</summary>
    void SetRumble(byte large, byte small);
}
