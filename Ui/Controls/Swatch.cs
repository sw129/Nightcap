namespace Nightcap;

/// <summary>Round color sample for the accent picker.</summary>
sealed class Swatch : Control
{
    static Font? glyphFont;
    bool hover, selected;
    Color color = Color.Empty;

    /// <summary>Shown when <see cref="Color"/> is empty (the "custom color" swatch).</summary>
    public string? Glyph { get; set; }
    public Color Color { get => color; set { color = value; Invalidate(); } }
    public bool Selected { get => selected; set { selected = value; Invalidate(); } }

    public Swatch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Size = new Size(30, 30);
        Margin = new Padding(0, 0, 5, 0);
        TabStop = true;
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        glyphFont ??= Gfx.Icon(9f);
        var g = e.Graphics;
        g.Clear(BackColor);
        Gfx.Prepare(g);
        float s = Gfx.Scale(this);
        var outer = new RectangleF(s, s, Width - 2 * s - 1, Height - 2 * s - 1);

        if (selected || (Focused && ShowFocusCues))
        {
            using var pen = new Pen(Theme.Fg, 2 * s);
            g.DrawEllipse(pen, outer);
        }

        float inset = (hover ? 3.5f : 4.5f) * s;
        var inner = RectangleF.Inflate(outer, -inset, -inset);
        if (color.IsEmpty)
        {
            using var pen = new Pen(Theme.ControlStrong, s) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
            g.DrawEllipse(pen, inner);
            if (Glyph is not null)
                TextRenderer.DrawText(g, Glyph, glyphFont, Rectangle.Round(inner), Theme.Fg, Gfx.Center);
        }
        else
        {
            using var b = new SolidBrush(color);
            g.FillEllipse(b, inner);
        }
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); base.OnMouseDown(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter) OnClick(EventArgs.Empty);
        base.OnKeyDown(e);
    }
}
