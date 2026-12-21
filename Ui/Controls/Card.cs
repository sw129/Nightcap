namespace Nightcap;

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
