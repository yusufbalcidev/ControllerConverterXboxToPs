namespace XboxToDualSense.Viiper;

/// <summary>VIIPER cihaz tipi adları.</summary>
public static class DeviceTypes
{
    public const string DualSenseEdge = "dualsenseedge", DualSense = "dualsense";

    public static readonly IReadOnlyList<string> All = [DualSenseEdge, DualSense];

    public static string DisplayName(string type) => type switch
    {
        DualSenseEdge => "DualSense Edge",
        DualSense => "DualSense",
        _ => throw new ArgumentException($"Bilinmeyen cihaz tipi: '{type}'", nameof(type)),
    };
}
