namespace XboxToDualSense.App;

/// <summary>Zaman damgalı günlük dosyası. 1 MB'ı aşarsa açılışta sıfırlanır.</summary>
public sealed class LogFile
{
    private const long MaxBytes = 1024 * 1024;
    private readonly Lock _lock = new();

    public LogFile(string path)
    {
        Path = path;
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            if (File.Exists(path) && new FileInfo(path).Length > MaxBytes) File.Delete(path);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static string DefaultPath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "XboxToDualSense", "gunluk.txt");

    public string Path { get; }

    public void Write(string line)
    {
        lock (_lock)
        {
            try { File.AppendAllText(Path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {line}{Environment.NewLine}"); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
