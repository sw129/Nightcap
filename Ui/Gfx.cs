using System.Drawing.Drawing2D;

namespace Nightcap;

static class Gfx
{
    public static readonly string IconFamily =
        FontExists("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

    static readonly string UiFamily =
        FontExists("Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";

    static readonly string SemiboldFamily =
        FontExists("Segoe UI Semibold") ? "Segoe UI Semibold" : "Segoe UI";

    static bool FontExists(string name)
    {
        using var f = new Font(name, 10f);
        return f.Name.Equals(name, StringComparison.OrdinalIgnoreCase);
    }

    public static Font Ui(float pt) => new(UiFamily, pt);
    public static Font Semibold(float pt) => new(SemiboldFamily, pt);
    public static Font Icon(float pt) => new(IconFamily, pt);

    public static float Scale(Control c) => c.DeviceDpi / 96f;

    public static void Prepare(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    }

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0)
        {
            p.AddRectangle(r);
            return p;
        }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRound(Graphics g, Color color, RectangleF r, float radius)
    {
        using var b = new SolidBrush(color);
        using var p = RoundRect(r, radius);
        g.FillPath(b, p);
    }

    public static void DrawRound(Graphics g, Color color, RectangleF r, float radius, float width = 1f)
    {
        using var pen = new Pen(color, width);
        using var p = RoundRect(r, radius);
        g.DrawPath(pen, p);
    }

    public static void FocusRing(Graphics g, Control c, float radius)
    {
        float s = Scale(c);
        var r = new RectangleF(s, s, c.Width - 2 * s - 1, c.Height - 2 * s - 1);
        DrawRound(g, Theme.Fg, r, radius, 1.5f * s);
    }

    public const TextFormatFlags Center =
        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
}
