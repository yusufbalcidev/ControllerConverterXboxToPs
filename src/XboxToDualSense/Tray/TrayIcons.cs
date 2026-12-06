using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using XboxToDualSense.App;

namespace XboxToDualSense.Tray;

/// <summary>Uygulama simgesinin üzerine durum noktası (gri/sarı/yeşil) çizilmiş tepsi simgeleri.</summary>
internal sealed class TrayIcons : IDisposable
{
    private readonly Dictionary<StatusLevel, Icon> _icons = [];

    public TrayIcons()
    {
        using var stream = typeof(TrayIcons).Assembly.GetManifestResourceStream("app.ico")!;
        using var app = new Icon(stream, 32, 32);
        _icons[StatusLevel.Off] = Compose(app, Color.FromArgb(0x9A, 0xA0, 0xA6), grayscale: true);
        _icons[StatusLevel.Waiting] = Compose(app, Color.FromArgb(0xF5, 0xA6, 0x23), grayscale: false);
        _icons[StatusLevel.Ready] = Compose(app, Color.FromArgb(0x2E, 0xCC, 0x71), grayscale: false);
        AppIcon = (Icon)app.Clone();
    }

    public Icon AppIcon { get; }

    public Icon For(StatusLevel level) => _icons[level];

    private static Icon Compose(Icon app, Color dot, bool grayscale)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            if (grayscale)
            {
                using var attrs = new System.Drawing.Imaging.ImageAttributes();
                attrs.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix(
                [
                    [0.30f, 0.30f, 0.30f, 0, 0],
                    [0.59f, 0.59f, 0.59f, 0, 0],
                    [0.11f, 0.11f, 0.11f, 0, 0],
                    [0, 0, 0, 1, 0],
                    [0, 0, 0, 0, 1],
                ]));
                using var src = app.ToBitmap();
                g.DrawImage(src, new Rectangle(0, 0, 32, 32), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, attrs);
            }
            else
            {
                g.DrawIcon(app, new Rectangle(0, 0, 32, 32));
            }
            using var ring = new SolidBrush(Color.White);
            using var fill = new SolidBrush(dot);
            g.FillEllipse(ring, 17, 17, 15, 15);
            g.FillEllipse(fill, 19, 19, 11, 11);
        }
        var h = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(h).Clone(); }
        finally { DestroyIcon(h); }
    }

    public void Dispose()
    {
        foreach (var i in _icons.Values) i.Dispose();
        AppIcon.Dispose();
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
