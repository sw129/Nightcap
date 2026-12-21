namespace Nightcap;

/// <summary>On/off pill switch.</summary>
sealed class ToggleSwitch : CheckBox
{
    bool hover;

    public ToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AutoSize = false;
        Size = new Size(44, 24);
        Text = "";
        Margin = new Padding(8, 0, 0, 0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Gfx.Prepare(g);
        float s = Gfx.Scale(this);
        var pill = new RectangleF(2 * s, (Height - 20 * s) / 2f, 40 * s, 20 * s);
        float rad = pill.Height / 2f;
        bool on = Checked;
        float knob = (hover && Enabled ? 14 : 12) * s;
        Color knobColor;

        if (on)
        {
            Gfx.FillRound(g, !Enabled ? Theme.AccentDisabled : hover ? Theme.AccentHover : Theme.Accent, pill, rad);
            knobColor = Enabled ? Theme.OnAccent : Theme.OnAccentDisabled;
        }
        else
        {
            if (hover && Enabled) Gfx.FillRound(g, Theme.SubtleHover, pill, rad);
            Gfx.DrawRound(g, Enabled ? Theme.ControlStrong : Theme.FgDisabled, pill, rad);
            knobColor = Enabled ? Theme.FgSecondary : Theme.FgDisabled;
        }

        float cx = on ? pill.Right - rad : pill.Left + rad, cy = pill.Top + rad;
        using (var b = new SolidBrush(knobColor))
            g.FillEllipse(b, cx - knob / 2, cy - knob / 2, knob, knob);

        if (Focused && ShowFocusCues)
            Gfx.DrawRound(g, Theme.Fg, RectangleF.Inflate(pill, 1.5f * s, 1.5f * s), rad + 1.5f * s, 1.2f * s);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
}
