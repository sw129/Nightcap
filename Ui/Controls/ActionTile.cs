namespace Nightcap;

/// <summary>Large selectable tile with an icon (radio-button behavior).</summary>
sealed class ActionTile : RadioButton
{
    static Font? glyphFont, textFont;
    bool hover;

    public string Glyph { get; set; } = "";

    public ActionTile()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AutoSize = false;
        Size = new Size(91, 80);
        Margin = new Padding(0, 0, 8, 0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        glyphFont ??= Gfx.Icon(16f);
        textFont ??= Gfx.Ui(9f);
        var g = e.Graphics;
        g.Clear(BackColor);
        Gfx.Prepare(g);
        float s = Gfx.Scale(this);

        if (Checked)
        {
            var r = new RectangleF(s, s, Width - 2 * s - 1, Height - 2 * s - 1);
            Gfx.FillRound(g, Theme.AccentSubtle, r, 6 * s);
            Gfx.DrawRound(g, Theme.Accent, r, 6 * s, 2 * s);
        }
        else
        {
            var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Gfx.FillRound(g, hover ? Theme.ControlFillHover : Theme.ControlFill, r, 6 * s);
            Gfx.DrawRound(g, Theme.ControlBorder, r, 6 * s);
        }

        var glyphRect = new Rectangle(0, (int)(10 * s), Width, (int)(30 * s));
        TextRenderer.DrawText(g, Glyph, glyphFont, glyphRect, Checked ? Theme.Accent : Theme.Fg, Gfx.Center);

        var textRect = new Rectangle((int)(4 * s), (int)(42 * s), Width - (int)(8 * s), Height - (int)(44 * s));
        TextRenderer.DrawText(g, Text, textFont, textRect, Theme.Fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak |
            TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

        if (Focused && ShowFocusCues) Gfx.FocusRing(g, this, 6 * s);
    }

    protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
}
