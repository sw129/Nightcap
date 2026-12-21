namespace Nightcap;

class FluentButton : Button
{
    bool hover, pressed, accent;
    string? glyph;
    static Font? glyphFont;

    public bool Accent { get => accent; set { accent = value; Invalidate(); } }
    public string? Glyph { get => glyph; set { glyph = value; Invalidate(); } }
    public int MinWidth { get; set; } = 80;

    public FluentButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Margin = new Padding(0, 0, 8, 0);
        UseMnemonic = false;
    }

    static Font GlyphFont => glyphFont ??= Gfx.Icon(10f);

    public override Size GetPreferredSize(Size proposedSize)
    {
        float s = Gfx.Scale(this);
        int w = TextRenderer.MeasureText(Text, Font, Size.Empty, Gfx.Center).Width + (int)(24 * s);
        if (glyph is not null) w += (int)(22 * s);
        return new Size(Math.Max(w, (int)(MinWidth * s)), (int)(32 * s));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Gfx.Prepare(g);
        float s = Gfx.Scale(this);
        var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);

        Color fill, border, fore;
        if (!Enabled)
        {
            if (accent) { fill = border = Theme.AccentDisabled; fore = Theme.OnAccentDisabled; }
            else { fill = Theme.ControlFill; border = Theme.ControlBorder; fore = Theme.FgDisabled; }
        }
        else if (accent)
        {
            fill = border = pressed ? Theme.AccentPressed : hover ? Theme.AccentHover : Theme.Accent;
            fore = Theme.OnAccent;
        }
        else
        {
            fill = pressed ? Theme.ControlFillPressed : hover ? Theme.ControlFillHover : Theme.ControlFill;
            border = Theme.ControlBorder;
            fore = pressed ? Theme.FgSecondary : Theme.Fg;
        }

        Gfx.FillRound(g, fill, r, 4 * s);
        Gfx.DrawRound(g, border, r, 4 * s);
        if (Focused && ShowFocusCues) Gfx.FocusRing(g, this, 4 * s);

        if (glyph is null)
        {
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fore, Gfx.Center);
        }
        else
        {
            var tw = TextRenderer.MeasureText(g, Text, Font, Size.Empty, Gfx.Center).Width;
            int gw = (int)(16 * s), gap = (int)(6 * s);
            int x = (Width - (gw + gap + tw)) / 2;
            TextRenderer.DrawText(g, glyph, GlyphFont, new Rectangle(x, 0, gw, Height), fore, Gfx.Center);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x + gw + gap, 0, tw + 2, Height), fore, Gfx.Center);
        }
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); }
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
}
