using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Nightcap;

static class Icons
{
    static Stream Resource() =>
        typeof(Icons).Assembly.GetManifestResourceStream("app.ico")
        ?? throw new InvalidOperationException("app.ico resource is missing");

    /// <summary>Window icon.</summary>
    public static Icon App { get; } = new(Resource());

    /// <summary>Tray icons: plain moon when idle, moon with an amber dot when something is scheduled.</summary>
    public static (Icon Idle, Icon Active) CreateTrayIcons()
    {
        var size = SystemInformation.SmallIconSize;
        var idle = new Icon(Resource(), size);

        using var bmp = new Bitmap(size.Width, size.Height);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawIcon(idle, new Rectangle(Point.Empty, size));
            float d = size.Width * 0.5f;
            var r = new RectangleF(size.Width - d - 0.5f, size.Height - d - 0.5f, d, d);
            using var fill = new SolidBrush(Color.FromArgb(255, 140, 0));
            using var ring = new Pen(Color.FromArgb(30, 42, 74), Math.Max(1f, size.Width / 16f));
            g.FillEllipse(fill, r);
            g.DrawEllipse(ring, r);
        }

        IntPtr h = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(h);
            return (idle, (Icon)tmp.Clone());
        }
        finally
        {
            DestroyIcon(h);
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool DestroyIcon(IntPtr hIcon);
}
