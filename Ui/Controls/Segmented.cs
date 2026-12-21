namespace Nightcap;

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
