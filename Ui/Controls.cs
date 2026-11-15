namespace Nightcap;

// Windows 11 (Fluent) style controls drawn with GDI+. Colors come from Theme; BackColor = parent surface.

/// <summary>Rounded surface that groups content (like a Settings card).</summary>
class Card : Panel
{
    public Card()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Padding = new Padding(16, 12, 16, 12);
        Margin = new Padding(0, 0, 0, 6);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
    }

    // Panel applies Padding only to docked children; place the (single) content control explicitly.
    protected override void OnLayout(LayoutEventArgs levent)
    {
        foreach (Control c in Controls)
            if (c.Location != new Point(Padding.Left, Padding.Top))
                c.Location = new Point(Padding.Left, Padding.Top);
        base.OnLayout(levent);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        int w = 0, h = 0;
        foreach (Control c in Controls)
        {
            if (!c.Visible && IsHandleCreated) continue;
            var p = c.GetPreferredSize(Size.Empty);
            w = Math.Max(w, p.Width + c.Margin.Horizontal);
            h = Math.Max(h, p.Height + c.Margin.Vertical);
        }
        var size = new Size(w + Padding.Horizontal, h + Padding.Vertical);
        if (MinimumSize.Width > 0) size.Width = Math.Max(size.Width, MinimumSize.Width);
        if (MaximumSize.Width > 0) size.Width = Math.Min(size.Width, MaximumSize.Width);
        return size;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Gfx.Prepare(g);
        float s = Gfx.Scale(this);
        var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        Gfx.FillRound(g, Theme.CardBg, r, 6 * s);
        Gfx.DrawRound(g, Theme.CardBorder, r, 6 * s);
    }
}

/// <summary>Secondary (gray) text.</summary>
class Caption : Label
{
    public Caption()
    {
        AutoSize = true;
        Margin = Padding.Empty;
        Font = Gfx.Ui(9f);
    }
}

/// <summary>Bold heading above a group of cards.</summary>
class SectionLabel : Label
{
    public SectionLabel()
    {
        AutoSize = true;
        Font = Gfx.Semibold(10.5f);
        Margin = new Padding(2, 12, 0, 6);
    }
}

/// <summary>Icon from Segoe Fluent Icons.</summary>
class GlyphLabel : Label
{
    public GlyphLabel(string glyph, float pt = 14f)
    {
        AutoSize = true;
        Font = Gfx.Icon(pt);
        Text = glyph;
        UseMnemonic = false;
    }
}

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

/// <summary>Segmented selector; with <see cref="Pivot"/> = true it looks like tabs with an accent underline.</summary>
sealed class Segmented : Control
{
    string[] items = [];
    int selected = -1, hoverIndex = -1;
    Font? semibold;

    public bool Pivot { get; init; }
    public event EventHandler? SelectedIndexChanged;

    public Segmented()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        AutoSize = true;
        Margin = Padding.Empty;
    }

    public string[] Items
    {
        get => items;
        set { items = value; UpdateSize(); Invalidate(); }
    }

    public int SelectedIndex
    {
        get => selected;
        set
        {
            if (value == selected) return;
            selected = value;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    Font Semi => semibold ??= Gfx.Semibold(Font.SizeInPoints);
    float S => Gfx.Scale(this);
    int Inset => Pivot ? 0 : (int)(3 * S);

    int[] Widths()
    {
        int pad = (int)((Pivot ? 24 : 28) * S);
        var w = items.Select(t => TextRenderer.MeasureText(t, Semi, Size.Empty, Gfx.Center).Width + pad).ToArray();
        if (!Pivot && w.Length > 0)
        {
            int max = w.Max();
            Array.Fill(w, max);
        }
        return w;
    }

    public override Size GetPreferredSize(Size proposedSize) =>
        new(Widths().Sum() + Inset * 2, (int)((Pivot ? 40 : 32) * S));

    void UpdateSize()
    {
        if (AutoSize) Size = GetPreferredSize(Size.Empty);
    }

    protected override void OnFontChanged(EventArgs e)
    {
        semibold?.Dispose();
        semibold = null;
        base.OnFontChanged(e);
        UpdateSize();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateSize();
    }

    Rectangle[] Segments()
    {
        var w = Widths();
        var rects = new Rectangle[w.Length];
        int x = Inset;
        for (int i = 0; i < w.Length; i++)
        {
            rects[i] = new Rectangle(x, Inset, w[i], Height - Inset * 2);
            x += w[i];
        }
        return rects;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Gfx.Prepare(g);
        float s = S;
        var segs = Segments();

        if (!Pivot)
        {
            var outer = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Gfx.FillRound(g, Theme.ControlFill, outer, 5 * s);
            Gfx.DrawRound(g, Theme.ControlBorder, outer, 5 * s);
        }

        for (int i = 0; i < segs.Length; i++)
        {
            var r = segs[i];
            bool sel = i == selected, hov = i == hoverIndex && Enabled;
            if (Pivot)
            {
                var color = sel || hov ? Theme.Fg : Theme.FgSecondary;
                TextRenderer.DrawText(g, items[i], sel ? Semi : Font, r, color, Gfx.Center);
                if (sel)
                {
                    float lw = 16 * s, lh = 3 * s;
                    Gfx.FillRound(g, Theme.Accent,
                        new RectangleF(r.X + (r.Width - lw) / 2, r.Bottom - lh - 3 * s, lw, lh), lh / 2);
                }
            }
            else
            {
                if (sel) Gfx.FillRound(g, Enabled ? Theme.Accent : Theme.AccentDisabled, r, 4 * s);
                else if (hov) Gfx.FillRound(g, Theme.SubtleHover, r, 4 * s);
                var color = !Enabled ? Theme.FgDisabled : sel ? Theme.OnAccent : Theme.Fg;
                TextRenderer.DrawText(g, items[i], Font, r, color, Gfx.Center);
            }
        }

        if (Focused && ShowFocusCues) Gfx.FocusRing(g, this, 5 * s);
    }

    int IndexAt(Point p) => Array.FindIndex(Segments(), r => r.Contains(p));

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int i = IndexAt(e.Location);
        if (i != hoverIndex) { hoverIndex = i; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { hoverIndex = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            Focus();
            int i = IndexAt(e.Location);
            if (i >= 0) SelectedIndex = i;
        }
        base.OnMouseDown(e);
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left && selected > 0) SelectedIndex = selected - 1;
        else if (e.KeyCode == Keys.Right && selected < items.Length - 1) SelectedIndex = selected + 1;
        base.OnKeyDown(e);
    }

    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void Dispose(bool disposing)
    {
        if (disposing) semibold?.Dispose();
        base.Dispose(disposing);
    }
}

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

/// <summary>Numeric input with inline up/down buttons, mouse wheel and arrow keys.</summary>
sealed class NumberBox : UserControl
{
    const string Up = "", Down = "";
    static Font? chevronFont;

    readonly TextBox box = new() { BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Center };
    int value;
    int hoverButton; // 0 none, 1 up, -1 down

    public int Minimum { get; set; }
    public int Maximum { get; set; } = 100;
    public int Step { get; set; } = 1;
    public bool Wrap { get; set; }
    public string Format { get; set; } = "0";
    public event EventHandler? ValueChanged;

    public NumberBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Size = new Size(96, 32);
        Margin = Padding.Empty;
        Controls.Add(box);

        box.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Up) { Add(Step); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Down) { Add(-Step); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Enter) Commit();
        };
        box.KeyPress += (_, e) =>
        {
            if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true;
        };
        box.MouseWheel += (_, e) => Add(e.Delta > 0 ? Step : -Step);
        box.GotFocus += (_, _) => { ApplyTheme(); BeginInvoke(box.SelectAll); };
        box.LostFocus += (_, _) => { Commit(); ApplyTheme(); };
        UpdateText();
    }

    public int Value
    {
        get => value;
        set
        {
            int v = Normalize(value);
            if (v != this.value)
            {
                this.value = v;
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
            UpdateText();
        }
    }

    int Normalize(int v)
    {
        if (!Wrap) return Math.Clamp(v, Minimum, Maximum);
        int range = Maximum - Minimum + 1;
        return Minimum + (((v - Minimum) % range) + range) % range;
    }

    void Add(int delta)
    {
        Commit();
        Value = value + delta;
    }

    void Commit()
    {
        if (int.TryParse(box.Text, out int v)) Value = v;
        else UpdateText();
    }

    void UpdateText() => box.Text = value.ToString(Format);

    public void ApplyTheme()
    {
        box.BackColor = box.Focused ? Theme.InputFocused : Theme.ControlFill;
        box.ForeColor = Theme.Fg;
        Invalidate();
    }

    float S => Gfx.Scale(this);
    int ButtonWidth => (int)(22 * S);
    Rectangle UpRect => new(Width - 2 * ButtonWidth - (int)(3 * S), (int)(4 * S), ButtonWidth, Height - (int)(8 * S));
    Rectangle DownRect => new(Width - ButtonWidth - (int)(3 * S), (int)(4 * S), ButtonWidth, Height - (int)(8 * S));

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int left = (int)(8 * S);
        int h = box.PreferredHeight;
        box.SetBounds(left, (Height - h) / 2, Math.Max(10, UpRect.Left - left - (int)(2 * S)), h);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        chevronFont ??= Gfx.Icon(7f);
        var g = e.Graphics;
        g.Clear(BackColor);
        Gfx.Prepare(g);
        float s = S;
        bool focused = box.Focused;
        var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);

        Gfx.FillRound(g, focused ? Theme.InputFocused : Theme.ControlFill, r, 4 * s);
        Gfx.DrawRound(g, Theme.ControlBorder, r, 4 * s);

        // Bottom edge: accent when focused, slightly stronger line otherwise (Windows 11 text box).
        float lh = focused ? 2 * s : s;
        g.SetClip(new RectangleF(0, Height - lh, Width, lh));
        Gfx.FillRound(g, focused ? Theme.Accent : Theme.Mix(Theme.ControlBorder, Theme.ControlStrong, 0.5), r, 4 * s);
        g.ResetClip();

        foreach (var (rect, glyph, id) in new[] { (UpRect, Up, 1), (DownRect, Down, -1) })
        {
            if (hoverButton == id) Gfx.FillRound(g, Theme.SubtleHover, rect, 3 * s);
            TextRenderer.DrawText(g, glyph, chevronFont, rect, Theme.FgSecondary, Gfx.Center);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int h = UpRect.Contains(e.Location) ? 1 : DownRect.Contains(e.Location) ? -1 : 0;
        if (h != hoverButton) { hoverButton = h; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { hoverButton = 0; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            if (UpRect.Contains(e.Location)) Add(Step);
            else if (DownRect.Contains(e.Location)) Add(-Step);
            else box.Focus();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        Add(e.Delta > 0 ? Step : -Step);
        base.OnMouseWheel(e);
    }
}
