namespace Nightcap;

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
