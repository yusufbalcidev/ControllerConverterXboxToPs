namespace XboxToDualSense.Viiper;

/// <summary>VIIPER API'sinin döndürdüğü hata yanıtı.</summary>
public sealed class ViiperException(int status, string title, string detail) : Exception($"{status} {title}: {detail}")
{
    public int Status { get; } = status;
    public string Title { get; } = title;
    public string Detail { get; } = detail;
}
