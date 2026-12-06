using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using Microsoft.Win32;
using XboxToDualSense.App;
using XboxToDualSense.Bridge;
using XboxToDualSense.Mapping;
using XboxToDualSense.Viiper;
using XboxToDualSense.Xbox;

namespace XboxToDualSense.Tray;

/// <summary>Sistem tepsisinde yaşayan uygulama: PS kolu modunu açar/kapatır ve durumu gösterir.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(3);

    private readonly string _host;
    private readonly int _port;
    private readonly string _settingsPath = AppSettings.DefaultPath;
    private readonly Autostart _autostart = new(Autostart.RunKey, "XboxToDualSense", Environment.ProcessPath!);
    private readonly LogFile _log = new(LogFile.DefaultPath);
    private readonly SynchronizationContext _ui;
    private readonly TrayIcons _icons = new();
    private readonly NotifyIcon _tray;
    private readonly BridgeController _bridge;
    private readonly CloseWatcher _closeWatcher;

    private readonly ToolStripMenuItem _statusItem, _toggleItem, _edgeItem, _dsItem, _autostartItem;

    private AppSettings _settings;
    private BridgeStatus _status = BridgeStatus.Off;
    private int _generation;
    private bool _viiperHintShown, _exiting;

    public TrayApp(string host, int port)
    {
        _host = host;
        _port = port;
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _settings = AppSettings.Load(_settingsPath);
        _bridge = new BridgeController(RunBridgeAsync);

        var title = new ToolStripMenuItem("Xbox → PS Kolu") { Enabled = false, Image = _icons.AppIcon.ToBitmap() };
        title.Font = new Font(title.Font, FontStyle.Bold);
        _statusItem = new ToolStripMenuItem("") { Enabled = false };
        _toggleItem = new ToolStripMenuItem("PS kolu modu", null, async (_, _) => await SetEnabledAsync(!_settings.Enabled));
        _toggleItem.Font = new Font(_toggleItem.Font, FontStyle.Bold);
        _edgeItem = new ToolStripMenuItem("DualSense Edge (önerilen)", null, async (_, _) => await SetDeviceAsync(DeviceTypes.DualSenseEdge));
        _dsItem = new ToolStripMenuItem("DualSense", null, async (_, _) => await SetDeviceAsync(DeviceTypes.DualSense));
        var deviceMenu = new ToolStripMenuItem("Kol tipi", null, _edgeItem, _dsItem);
        _autostartItem = new ToolStripMenuItem("Windows açılışında başlat", null, (_, _) => ToggleAutostart());
        var logItem = new ToolStripMenuItem("Günlüğü aç", null, (_, _) => OpenLog());
        var exitItem = new ToolStripMenuItem("Çıkış", null, async (_, _) => await ExitAsync());

        var menu = new ContextMenuStrip();
        menu.Items.AddRange([
            title, _statusItem, new ToolStripSeparator(),
            _toggleItem, deviceMenu, new ToolStripSeparator(),
            _autostartItem, logItem, new ToolStripSeparator(),
            exitItem,
        ]);
        menu.Opening += (_, _) => _autostartItem.Checked = SafeAutostartEnabled();

        _tray = new NotifyIcon { ContextMenuStrip = menu, Visible = true };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(_tray, null);
        };

        SystemEvents.SessionEnding += OnSessionEnding;
        _closeWatcher = new CloseWatcher(async () => await ExitAsync());

        _log.Write($"Program açıldı. VIIPER: {_host}:{_port}");
        if (_settings.Enabled) StartBridge();
        Refresh();
        _tray.ShowBalloonTip(3000, "Xbox → PS Kolu",
            _settings.Enabled ? "Çalışıyor. Açıp kapatmak için saatin yanındaki simgeye tıkla."
                              : "PS kolu modu kapalı. Açmak için saatin yanındaki simgeye tıkla.",
            ToolTipIcon.Info);
    }

    private async Task RunBridgeAsync(CancellationToken ct)
    {
        var gen = Volatile.Read(ref _generation);
        using var writer = new LineWriter();
        writer.Line += line => OnBridgeLine(gen, line);
        var pad = new XInputPad(new XInputNativeApi(), () => Environment.TickCount64);
        var connector = new ViiperConnector(new ViiperClient(_host, _port), writer);
        var host = new BridgeHost(connector, pad, new PadMapper(), _settings.DeviceType, () => Environment.TickCount64, writer);
        TimerResolution.Begin1Ms();
        try { await host.RunAsync(ct); }
        finally { TimerResolution.End1Ms(); }
    }

    private void OnBridgeLine(int gen, string line)
    {
        _log.Write(line);
        _ui.Post(_ =>
        {
            if (gen != _generation || !_settings.Enabled) return;   // eski oturumdan kalan satır
            var before = _status;
            _status = StatusTracker.Apply(_status, line);
            if (before.Level != StatusLevel.Ready && _status.Level == StatusLevel.Ready)
                Balloon("PS kolu hazır", "Xbox kolun artık PlayStation kolu olarak görünüyor. PS Remote Play'i açabilirsin.");
            if (_status.LastError is not null && !_status.DeviceAttached && !_viiperHintShown)
            {
                _viiperHintShown = true;
                Balloon("VIIPER'a ulaşılamıyor",
                    "VIIPER sunucusu çalışmıyor olabilir. Program 2 sn'de bir yeniden deniyor. Ayrıntı için: Günlüğü aç.",
                    ToolTipIcon.Warning);
            }
            Refresh();
        }, null);
    }

    private void StartBridge()
    {
        _generation++;
        _viiperHintShown = false;
        _status = BridgeStatus.Off with { Enabled = true };
        _bridge.Start();
    }

    private async Task StopBridgeAsync()
    {
        _generation++;
        await _bridge.StopAsync(StopTimeout);
        _status = BridgeStatus.Off;
    }

    private async Task SetEnabledAsync(bool enabled)
    {
        if (_exiting) return;
        _settings = _settings with { Enabled = enabled };
        SaveSettings();
        if (enabled)
        {
            StartBridge();
        }
        else
        {
            _toggleItem.Enabled = false;
            await StopBridgeAsync();
            _toggleItem.Enabled = true;
            Balloon("PS kolu modu kapandı", "Kol yeniden normal Xbox kolu olarak çalışıyor.");
        }
        _log.Write(enabled ? "PS kolu modu açıldı." : "PS kolu modu kapatıldı.");
        Refresh();
    }

    private async Task SetDeviceAsync(string device)
    {
        if (_exiting || _settings.DeviceType == device) return;
        _settings = _settings with { DeviceType = device };
        SaveSettings();
        _log.Write($"Kol tipi: {DeviceTypes.DisplayName(device)}");
        if (_bridge.IsRunning)
        {
            await StopBridgeAsync();
            StartBridge();
        }
        Refresh();
    }

    private void Refresh()
    {
        var level = _status.Level;
        _tray.Icon = _icons.For(level);
        var shortText = level switch
        {
            StatusLevel.Off => "Kapalı",
            StatusLevel.Ready => "Hazır",
            _ => _status.DeviceAttached ? "Xbox kolu bekleniyor" : "VIIPER bekleniyor",
        };
        _tray.Text = $"Xbox → PS Kolu: {shortText}";
        _statusItem.Text = _status.Summary;
        _toggleItem.Checked = _settings.Enabled;
        _toggleItem.Text = _settings.Enabled ? "PS kolu modu: AÇIK" : "PS kolu modu: KAPALI";
        _edgeItem.Checked = _settings.DeviceType == DeviceTypes.DualSenseEdge;
        _dsItem.Checked = _settings.DeviceType == DeviceTypes.DualSense;
    }

    private void Balloon(string title, string text, ToolTipIcon icon = ToolTipIcon.Info)
        => _tray.ShowBalloonTip(3000, title, text, icon);

    private void SaveSettings()
    {
        try { _settings.Save(_settingsPath); }
        catch (Exception ex) { _log.Write($"Ayarlar kaydedilemedi: {ex.Message}"); }
    }

    private bool SafeAutostartEnabled()
    {
        try { return _autostart.IsEnabled; }
        catch { return false; }
    }

    private void ToggleAutostart()
    {
        try
        {
            _autostart.IsEnabled = !_autostart.IsEnabled;
            _log.Write(_autostart.IsEnabled ? "Windows açılışında başlatma açıldı." : "Windows açılışında başlatma kapatıldı.");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ayar değiştirilemedi: {ex.Message}", "Xbox → PS Kolu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenLog()
    {
        try { Process.Start(new ProcessStartInfo(_log.Path) { UseShellExecute = true }); }
        catch (Exception ex)
        {
            MessageBox.Show($"Günlük açılamadı: {ex.Message}", "Xbox → PS Kolu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnSessionEnding(object? sender, SessionEndingEventArgs e)
    {
        _generation++;
        _bridge.StopAsync(TimeSpan.FromSeconds(2)).GetAwaiter().GetResult();
    }

    private async Task ExitAsync()
    {
        if (_exiting) return;
        _exiting = true;
        _tray.Visible = false;
        await StopBridgeAsync();
        _log.Write("Program kapandı.");
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.SessionEnding -= OnSessionEnding;
            _closeWatcher.DestroyHandle();
            _tray.Dispose();
            _icons.Dispose();
        }
        base.Dispose(disposing);
    }
}

/// <summary>Gizli pencere: dışarıdan gelen kapatma isteğini (taskkill, Görev Yöneticisi) yakalayıp düzgün kapanış yapar.</summary>
internal sealed class CloseWatcher : NativeWindow
{
    private const int WmClose = 0x0010;
    private readonly Action _onClose;

    public CloseWatcher(Action onClose)
    {
        _onClose = onClose;
        CreateHandle(new CreateParams { Caption = "XboxToDualSense" });
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmClose)
        {
            _onClose();
            return;
        }
        base.WndProc(ref m);
    }
}
